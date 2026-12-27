using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Char.Rendering
{
    /// <summary>单角色的主光发影和视角相关刘海短影。只重画头发槽，独立于场景级联阴影的分辨率。</summary>
    [ExecuteAlways,DisallowMultipleComponent,RequireComponent(typeof(FieldCharacterRig))]
    public sealed class FieldHairShadow : MonoBehaviour
    {
        [Tooltip("只填写头发所在的渲染器及子网格序号。接收者取同对象的 FieldCharacterRig.targets。")]
        public Renderer source;
        public int[] slots;
        [Tooltip("未指定时使用当前场景 Sun。")] public Light key;
        [Range(256,2048)] public int resolution=1024;
        [Range(.18f,1)] public float span=.42f;
        public Vector3 centerOffset=Vector3.zero;
        FieldCharacterRig rig;
        RenderTexture map, fringe;
        readonly List<Material> receivers=new List<Material>();
        static readonly int Cast=Shader.PropertyToID("_FringeCast");
        static readonly int FringeMap=Shader.PropertyToID("_FringeDepthMap");
        static readonly int FringeX=Shader.PropertyToID("_FringeX");
        static readonly int FringeY=Shader.PropertyToID("_FringeY");
        static readonly int FringeZ=Shader.PropertyToID("_FringeZ");
        static readonly int Projection=Shader.PropertyToID("_FringeProjection");
        readonly List<Material> materials = new List<Material>();
        MaterialPropertyBlock props;
        static readonly int Map=Shader.PropertyToID("_HairDepthMap");
        static readonly int AxisX=Shader.PropertyToID("_HairDepthX");
        static readonly int AxisY=Shader.PropertyToID("_HairDepthY");
        static readonly int AxisZ=Shader.PropertyToID("_HairDepthZ");
        static readonly int Params=Shader.PropertyToID("_HairDepthParams");

        void OnEnable()
        {
            rig=GetComponent<FieldCharacterRig>();
            props=new MaterialPropertyBlock();
            RenderPipelineManager.beginCameraRendering+=BeforeCamera;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering-=BeforeCamera;
            ResetReceivers();
            ReleaseMap();
        }

        void ResetReceivers()
        {
            if (!rig || rig.targets==null || props==null) return;
            foreach (var r in rig.targets)
            {
                if (!r) continue;
                r.GetPropertyBlock(props);
                props.SetVector(Params,Vector4.zero);
                props.SetVector(Projection,Vector4.zero);
                props.SetTexture(FringeMap,Texture2D.whiteTexture);
                props.SetTexture(Map,Texture2D.whiteTexture);
                r.SetPropertyBlock(props);
            }
        }
        void ReleaseMap()
        {
            Free(ref map);
            Free(ref fringe);
        }

        static void Free(ref RenderTexture texture)
        {
            if(!texture) return;
            texture.Release();
            if(Application.isPlaying) Destroy(texture); else DestroyImmediate(texture);
            texture=null;
        }

        bool UseFringe()
        {
            foreach(var receiver in rig.targets)
            {
                if(!receiver || !receiver.enabled) continue;
                receiver.GetSharedMaterials(receivers);
                foreach(var m in receivers)
                    if(m && m.HasProperty(Cast) && m.GetFloat(Cast)>.0001f) return true;
            }
            return false;
        }

        void DrawHair(CommandBuffer cmd,RenderTexture target,string passName)
        {
            cmd.SetRenderTarget(target);
            cmd.ClearRenderTarget(false,true,Color.white);
            foreach(int idx in slots)
            {
                if(idx<0 || idx>=materials.Count || !materials[idx]) continue;
                int pass=materials[idx].FindPass(passName);
                if(pass>=0)cmd.DrawRenderer(source,materials[idx],idx,pass);
            }
        }

        // xyz 是投影轴，w 把头心平移到 [0,1] 正中。世界空间 1 米换算为 1/span。
        static Vector4 Row(Vector3 axis,Vector3 center,float width)
        {
            axis/=width;
            return new Vector4(axis.x,axis.y,axis.z,.5f-Vector3.Dot(axis,center));
        }

        void BeforeCamera(ScriptableRenderContext context,Camera cam)
        {
            if (!this || !isActiveAndEnabled || !rig || !rig.head || rig.targets==null) return;
            var sun=key ? key : RenderSettings.sun;
            if (!source || !source.enabled || slots==null || slots.Length==0 ||
                !sun || !sun.isActiveAndEnabled || sun.type!=LightType.Directional)
            {
                ResetReceivers();
                return;
            }
            if ((cam.cullingMask & (1<<source.gameObject.layer))==0 ||
                cam.cameraType==CameraType.Preview || cam.cameraType==CameraType.Reflection) return;
            int res=Mathf.Clamp(resolution,256,2048);
            if (!map || map.width!=res)
            {
                ReleaseMap();
                var fmt=RenderTextureFormat.RFloat;
                if (!SystemInfo.SupportsBlendingOnRenderTextureFormat(fmt)) fmt=RenderTextureFormat.RHalf;
                if (!SystemInfo.SupportsBlendingOnRenderTextureFormat(fmt)) { ResetReceivers(); return; }
                map=new RenderTexture(res,res,0,fmt,RenderTextureReadWrite.Linear)
                {
                    name="Field hair shadow "+GetInstanceID(),filterMode=FilterMode.Point,
                    wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave
                };
            }
            if(!map.IsCreated() && !map.Create()) { ResetReceivers();return; }
            float size=Mathf.Max(.001f,Mathf.Abs(transform.lossyScale.y));
            float width=Mathf.Max(.01f,span)*size;
            Vector3 center=rig.head.position+rig.head.TransformDirection(centerOffset)*size;
            Transform lamp=sun.transform;
            var x=Row(lamp.right,center,width);
            var y=Row(lamp.up,center,width);
            var z=Row(lamp.forward,center,width);
            var info=new Vector4(.001f*size/width,1f/res,0,1);

            // 头发自阴影沿主光投影。脸上另取一张跟随观察方向的发片深度，
            // 再由接收材质决定沿光向移动多少毫米，防止长刘海的影子扫过下半张脸。
            var view=cam.transform;
            Vector3 toHead=center-view.position;
            float distance=toHead.magnitude;
            bool active=UseFringe() && (cam.orthographic || distance>.1f*width);
            Vector3 direction=cam.orthographic || !active ? view.forward : toHead/distance;
            Vector3 right=Vector3.Cross(view.up,direction).normalized;
            Vector3 up=Vector3.Cross(direction,right);
            float area=.82f*width;
            // 极近的眉眼特写需要更细的轮廓采样。在 2048 处封顶，仍可通过 resolution 降档。
            int fringeRes=Mathf.Min(2048,res+res/2);
            if(active && !fringe)
            {
                var fmt=SystemInfo.SupportsBlendingOnRenderTextureFormat(RenderTextureFormat.RHalf)
                    ? RenderTextureFormat.RHalf : map.format;
                fringe=new RenderTexture(fringeRes,fringeRes,0,fmt,RenderTextureReadWrite.Linear)
                {
                    name="Field fringe depth "+GetInstanceID(),filterMode=FilterMode.Point,
                    wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave
                };
            }
            if(active && !fringe.IsCreated()) active=fringe.Create();
            var projection=active ? new Vector4(.001f*size/area,cam.orthographic ? 0 : area/distance,1f/fringeRes,1)
                                  : Vector4.zero;
            foreach(var r in rig.targets)
            {
                if (!r) continue;
                r.GetPropertyBlock(props);
                props.SetVector(AxisX,x);
                props.SetVector(AxisY,y);
                props.SetVector(AxisZ,z);
                props.SetVector(Params,info);
                props.SetTexture(Map,map);
                props.SetVector(Projection,projection);
                if(active)
                {
                    props.SetVector(FringeX,Row(right,center,area));
                    props.SetVector(FringeY,Row(up,center,area));
                    props.SetVector(FringeZ,Row(direction,center,area));
                    props.SetTexture(FringeMap,fringe);
                }
                else props.SetTexture(FringeMap,Texture2D.whiteTexture);
                r.SetPropertyBlock(props);
            }
            // 不使用摄像机矩阵，顶点在专用 Pass 内直接投影。每个实例拥有自己的深度图。
            source.GetSharedMaterials(materials);
            var cmd=CommandBufferPool.Get("Field local hair depth");
            try
            {
                DrawHair(cmd,map,"FieldHairDepth");
                if(active)DrawHair(cmd,fringe,"FieldFringeDepth");
                context.ExecuteCommandBuffer(cmd);
            }
            finally { CommandBufferPool.Release(cmd); }
        }
    }
}