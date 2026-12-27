using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Shot = Char.Rendering.Editor.LiNuoBuilder;

namespace Char.Rendering.Editor
{
    /// <summary>阿达希尔的槽位、骨架和摄影设置。复用 Field Character 着色器、录制器和场景隔离。</summary>
    public static partial class AdaBuilder
    {
        const string Root="Assets/Char/Ada/";
        const string Prefab=Root+"Ada.prefab", Stage=Root+"AdaStudio.unity", Out=Root+"Renders~/Unity/";
        static readonly string[] Slots="Face Iris Sclera IrisHL EyeShadow BrowLash Mouth Skin Cloth1 Cloth2 Hair HairShadow".Split(' ');
        static readonly Vector3 MainDir=new Vector3(-.42f,.71f,-.74f);
        static readonly Color KeyColor=new Color(1,.98f,.96f);
        static T Load<T>(string path) where T:Object
        {
            T obj=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!obj) throw new InvalidOperationException("Missing asset "+path);
            return obj;
        }
        static void BuildPrefab()
        {
            var actor=new GameObject("Ada");
            try
            {
                var model=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Root+"Model/Ada.fbx"));
                model.transform.SetParent(actor.transform,false);
                var bones=model.GetComponentsInChildren<Transform>(true);
                var head=bones.First(t=>t.name=="頭");
                var eye=bones.First(t=>t.name=="左目");
                if(head.position.y<.001f) throw new InvalidDataException("Check FBX axis");
                model.transform.localScale*=1.55812f/head.position.y;
                if(eye.position.z>head.position.z)
                    model.transform.localRotation=Quaternion.Euler(0,180,0)*model.transform.localRotation;
                if(eye.position.x<=0 || Mathf.Abs(eye.position.y-1.62453f)>.01f)
                    throw new InvalidDataException("Check Ada eye "+eye.position.ToString("F5"));
                var skin=model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
                var mesh=skin.sharedMesh;
                var mats=skin.sharedMaterials;
                if(mats.Length!=Slots.Length || mesh.subMeshCount!=Slots.Length || mesh.blendShapeCount!=14)
                    throw new InvalidDataException($"Check Ada slots {mats.Length}, shapes {mesh.blendShapeCount}");
                for(int s=0;s<mesh.blendShapeCount;s++) skin.SetBlendShapeWeight(s,0);
                for(int i=0;i<mats.Length;i++)
                {
                    var key=$"M{i:00}_{Slots[i]}";
                    if(mats[i] && mats[i].name.StartsWith("M") && mats[i].name.Length>4 && mats[i].name[3]=='_')
                        key=mats[i].name;
                    mats[i]=Load<Material>(Root+"Materials/"+key+".mat");
                    if(!mats[i].shader.isSupported || ShaderUtil.ShaderHasError(mats[i].shader) || !mats[i].GetTexture("_BaseMap"))
                        throw new InvalidOperationException("Check shader/texture "+key);
                }
                int index=Array.FindIndex(mats,m=>m.name=="M10_Hair");
                if(index<0 || mats.Distinct().Count()!=Slots.Length) throw new InvalidDataException("Check Ada material order");
                skin.updateWhenOffscreen=true;
                skin.sharedMaterials=mats;
                skin.shadowCastingMode=ShadowCastingMode.On;
                skin.receiveShadows=true;
                PrefabUtility.RecordPrefabInstancePropertyModifications(skin);
                PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
                var rig=actor.AddComponent<FieldCharacterRig>();
                rig.head=head;
                rig.eyeCenter=new Vector3(0,1.62205f,-.07765f);
                rig.eyeSeparation=.06766f;
                rig.eyeRadius=new Vector2(.028f,.021f);
                rig.Bind();
                var hair=actor.AddComponent<FieldHairShadow>();
                hair.source=skin;
                hair.slots=new int[]{index};
                hair.centerOffset=head.InverseTransformDirection(Vector3.up*.09f);
                if(!PrefabUtility.SaveAsPrefabAsset(actor,Prefab)) throw new IOException(Prefab);
                Debug.Log($"Ada imported: {mesh.vertexCount} vertices, {mesh.blendShapeCount} shapes. Eye {eye.position:F5}, hair {index}");
            }
            finally { Object.DestroyImmediate(actor); }
        }

        sealed class PortraitPose : IDisposable
        {
            readonly SkinnedMeshRenderer skin;
            readonly FieldCharacterRig rig;
            readonly GameObject obj;
            readonly Mesh geometry;
            readonly MeshFilter filter;
            readonly MeshRenderer mr;
            readonly int blink,smile;
            public PortraitPose(SkinnedMeshRenderer skin,FieldCharacterRig rig,FieldHairShadow shadow)
            {
                this.skin=skin;
                this.rig=rig;
                var mesh=skin.sharedMesh;
                int Index(string label)=>Enumerable.Range(0,mesh.blendShapeCount).First(k=>
                    mesh.GetBlendShapeName(k)==label || mesh.GetBlendShapeName(k).EndsWith("."+label,StringComparison.Ordinal));
                blink=Index("まばたき");
                smile=Index("口角上げ");
                geometry=new Mesh { indexFormat=mesh.indexFormat, name="Ada film frame" };
                geometry.MarkDynamic();
                obj=new GameObject("Ada frame"){layer=skin.gameObject.layer};
                obj.transform.SetParent(skin.transform,false);
                filter=obj.AddComponent<MeshFilter>();
                mr=obj.AddComponent<MeshRenderer>();
                mr.sharedMaterials=skin.sharedMaterials;
                skin.enabled=false;
                rig.targets=new Renderer[]{mr};
                shadow.source=mr;
            }
            public void Sample(int i)
            {
                float Blink(int start)=>Mathf.SmoothStep(0,1,(i-start)/3f)*(1-Mathf.SmoothStep(0,1,(i-start-4)/5f));
                skin.SetBlendShapeWeight(blink,100*(Blink(32)+Blink(136)+Blink(224)));
                skin.SetBlendShapeWeight(smile,24*Mathf.SmoothStep(0,1,(i-208)/36f)*(1-Mathf.SmoothStep(0,1,(i-263)/34f)));
                Bake();
            }
            public void SampleClip(AnimationClip clip,float seconds)
            {
                clip.SampleAnimation(rig.gameObject,seconds);
                Bake();
            }
            void Bake()
            {
                skin.BakeMesh(geometry,false);
                filter.sharedMesh=geometry;
                mr.localBounds=geometry.bounds;
                rig.Apply();
            }
            public void Dispose()
            {
                Object.DestroyImmediate(obj);
                Object.DestroyImmediate(geometry);
            }
        }

        // 只用于展示场景的哑光背景，URP 内置 Unlit 不参与角色布光与投影。
        static Transform Backdrop(Camera camera)
        {
            const string backdrop=Root+"StudioBackdrop.mat";
            if (!File.Exists(backdrop))
            {
                const int w=768,h=384;
                var texture=new Texture2D(w,h,TextureFormat.RGB24,false,false) {name="Soft teal",wrapMode=TextureWrapMode.Clamp};
                var pix=new Color32[w*h];
                for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    float u=(float)x/w-.50f,v=(float)y/h-.50f;
                    float light=Mathf.Exp(-10f*(u+.12f)*(u+.12f)-6f*(v-.12f)*(v-.12f));
                    float mist=.12f*Mathf.PerlinNoise(4*u+10,5*v+4)+.045f*Mathf.PerlinNoise(10*u+8,13*v+5);
                    float falloff=Mathf.SmoothStep(.12f,1,Mathf.Clamp01(.65f+v*1.29f));
                    pix[y*w+x]=Color.Lerp(new Color(.054f,.108f,.154f),new Color(.395f,.54f,.595f),
                        (.08f+.77f*light+mist)*falloff);
                }
                texture.SetPixels32(pix);
                texture.Apply(false,false);
                var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mat,backdrop);
                AssetDatabase.AddObjectToAsset(texture,mat);
                mat.SetTexture("_BaseMap",texture);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
            }
            var panel=GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name="Studio backdrop";
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.transform.SetParent(camera.transform,false);
            var renderer=panel.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=Load<Material>(backdrop);
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            return panel.transform;
        }

        [MenuItem("Tools/Ada/Render portraits")]
        public static void Preview()=>Render("Preview");
        [MenuItem("Tools/Ada/Compare hair and lighting")]
        public static void Checks()=>Render("Checks");
        [MenuItem("Tools/Ada/Record lighting study")]
        public static void Film()=>Render("Film");
        [MenuItem("Tools/Ada/Compare shadows on face")]
        public static void FaceChecks()=>Render("FaceChecks");
        [MenuItem("Tools/Ada/Rebuild prefab and studio")]
        static void Build()=>Render("Rebuild");

        static void Render(string mode)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            bool build=mode=="Rebuild";
            if(build && SceneManager.GetSceneByPath(Stage).isLoaded)
                throw new InvalidOperationException("Close AdaStudio before rebuilding.");
            var previous=SceneManager.GetActiveScene();
            bool async=ShaderUtil.allowAsyncCompilation;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                ShaderUtil.allowAsyncCompilation=false;
                SceneManager.SetActiveScene(scene);
                if(build || !File.Exists(Prefab)) BuildPrefab();
                var actor=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Prefab));
                var rig=actor.GetComponent<FieldCharacterRig>();
                var hair=actor.GetComponent<FieldHairShadow>();
                var skin=(SkinnedMeshRenderer)hair.source;
                foreach(var b in actor.GetComponentsInChildren<Transform>(true))
                {
                    if(b.name!="左腕" && b.name!="右腕") continue;
                    b.Rotate(Vector3.forward,b.name=="左腕" ? -42f : 42f,Space.World);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(b);
                }
                rig.Apply();
                RenderSettings.ambientMode=AmbientMode.Trilight;
                RenderSettings.ambientSkyColor=new Color(.51f,.59f,.68f);
                RenderSettings.ambientEquatorColor=new Color(.43f,.51f,.57f);
                RenderSettings.ambientGroundColor=new Color(.38f,.33f,.33f);
                RenderSettings.reflectionIntensity=.53f;
                RenderSettings.fog=false;
                var sun=Shot.Lamp("Key - overcast",MainDir,KeyColor,1.10f,true);
                RenderSettings.sun=sun;
                hair.key=sun;
                PrefabUtility.RecordPrefabInstancePropertyModifications(hair);
                var fill=Shot.Lamp("Fill - sky",new Vector3(.79f,.27f,-.52f),new Color(.66f,.80f,1),.39f);
                var rim=Shot.Lamp("Rim - silver",new Vector3(.83f,.65f,.87f),new Color(.72f,.88f,1),.72f);
                var cam=new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag="MainCamera";
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=new Color(.192f,.285f,.315f);
                cam.nearClipPlane=.035f;
                cam.allowHDR=cam.allowMSAA=true;
                cam.GetUniversalAdditionalCameraData().renderShadows=true;
                var panel=Backdrop(cam);
                void Frame(float yaw,float pitch,float y,float height,float distance=1.68f)
                {
                    Shot.Frame(cam,yaw,pitch,y,height,distance);
                    float z=distance+1.27f;
                    panel.localPosition=Vector3.forward*z;
                    panel.localScale=new Vector3(2.64f,1.32f,1)*height*z/distance;
                    if(height<.90f) cam.transform.position+=Vector3.back*(height<.245f?.077f:.029f);
                }
                void Snap(string name,int width=1440,int height=1440) => Shot.Capture(cam,name,width,height,Out);
                if(mode=="ExpressionChecks" || mode=="Expressions" || mode=="Sides")
                {
                    Frame(7,0,1.622f,.317f,1.58f);
                    RunActing(scene,cam,sun,rig,hair,skin,mode,fill,rim);
                    return;
                }
                if(mode=="FaceChecks")
                {
                    panel.gameObject.SetActive(false);
                    Shot.StudyShadows(scene,cam,sun,true);
                    return;
                }
                Frame(13,1,1.536f,.565f);
                if((build || !File.Exists(Stage)) && !EditorSceneManager.SaveScene(scene,Stage)) throw new IOException(Stage);
                Shot.Isolate(scene,cam);
                Directory.CreateDirectory(Out);
                Debug.Log($"Ada scene: {skin.sharedMesh.vertexCount} vertices, {skin.sharedMesh.blendShapeCount} shapes, {string.Join(",",skin.sharedMaterials.Select(m=>m.name))}");
                void LightPose(Vector3 dir,float power,Color tint)
                {
                    sun.transform.rotation=Quaternion.LookRotation(-dir);
                    sun.intensity=power;
                    sun.color=tint;
                }
                void Dusk()
                {
                    LightPose(new Vector3(.67f,.42f,.62f),.78f,new Color(.82f,.94f,1));
                    fill.transform.rotation=Quaternion.LookRotation(new Vector3(.11f,-.14f,1));
                    fill.color=new Color(1,.93f,.89f);
                    fill.intensity=1.27f;
                    rim.transform.rotation=Quaternion.LookRotation(-new Vector3(1,.32f,.32f));
                    rim.color=new Color(.93f,.96f,1);
                    rim.intensity=1.94f;
                    cam.backgroundColor=new Color(.11f,.18f,.205f);
                }
                if(mode=="Film")
                {
                    const int length=300;
                    // 连拍时向绘制与发影两个通道提供同一帧姿势，避免 GPU 蒙皮更新滞后。
                    using(var pose=new PortraitPose(skin,rig,hair))
                    Shot.Record(cam,sun,false,i=>
                    {
                        float t=i*2*Mathf.PI/length;
                        float far=.5f-.5f*Mathf.Cos(t);
                        float zoom=Mathf.SmoothStep(0,1,far);
                        pose.Sample(i);
                        Frame(-49*Mathf.Sin(t-.29f),-2+4*Mathf.Sin(2*t),1.631f-.255f*zoom,.345f+.628f*zoom,1.48f+.6f*zoom);
                        float keyAngle=1.43f*Mathf.Sin(t-.34f);
                        float dusk=Mathf.SmoothStep(0,1,Mathf.Clamp01((-Mathf.Sin(t)-.1f)*1.25f));
                        LightPose(new Vector3(Mathf.Sin(keyAngle),.7f-.42f*dusk,-Mathf.Cos(keyAngle)),1.10f-.32f*dusk,Color.Lerp(KeyColor,new Color(.79f,.91f,1f),dusk));
                        fill.intensity=.39f+.82f*dusk;
                        fill.transform.rotation=Quaternion.LookRotation(Vector3.Lerp(new Vector3(-.79f,-.27f,.52f),new Vector3(.1f,-.14f,1),dusk));
                        fill.color=Color.Lerp(new Color(.66f,.80f,1),new Color(1,.93f,.89f),dusk);
                        rim.intensity=.72f+1.22f*dusk;
                        rim.transform.rotation=Quaternion.LookRotation(-Vector3.Lerp(new Vector3(.83f,.65f,.87f),new Vector3(1,.32f,.32f),dusk));
                        rim.color=Color.Lerp(new Color(.72f,.88f,1),new Color(.93f,.96f,1),dusk);
                    },"Ada-Lighting.mp4",length,Out,1600,1200);
                    return;
                }
                Snap("Studio",1440,1680);
                Frame(0,-4,1.596f,.442f); Snap("Front");
                Frame(24,-2,1.637f,.313f); Snap("Hair",1540,1320);
                Frame(15,-2,1.625f,.112f,1.30f); Snap("Eyes",1800,1000);
                if(mode=="Checks")
                {
                    var eyes=new MaterialPropertyBlock();
                    skin.GetPropertyBlock(eyes);
                    eyes.SetFloat("_BrowReveal",0);
                    eyes.SetFloat("_LashReveal",0);
                    skin.SetPropertyBlock(eyes);
                    Snap("NoInk",1800,1000);
                    skin.SetPropertyBlock(null);
                    rig.Apply();
                    Frame(24,-2,1.637f,.313f);
                    LightPose(new Vector3(.92f,.36f,-.47f),1.10f,KeyColor);
                    Snap("Reverse",1540,1320);
                    LightPose(MainDir,1.10f,KeyColor);
                    hair.enabled=false;
                    Snap("NoLocalShadow",1540,1320);
                    hair.enabled=true;
                    var p=new MaterialPropertyBlock();
                    skin.GetPropertyBlock(p);
                    p.SetFloat("_StrandDetail",0);
                    p.SetFloat("_CrownBand",0);
                    p.SetFloat("_HairRampWeight",0);
                    p.SetFloat("_SphereGain",0);
                    skin.SetPropertyBlock(p);
                    Snap("NoDetail",1540,1320);
                    skin.SetPropertyBlock(null);
                    rig.Apply();
                    Frame(0,0,1.393f,.53f);
                    Snap("Costume",1540,1320);
                    skin.GetPropertyBlock(p);
                    p.SetFloat("_SphereGain",0);p.SetFloat("_Studio",0);
                    skin.SetPropertyBlock(p);
                    Snap("NoSphere",1540,1320);
                    skin.SetPropertyBlock(null);
                    rig.Apply();
                }
                Frame(37,-8,1.614f,.375f);
                Snap("Portrait",1540,1440);
                Frame(77,-2,1.56f,.487f); Snap("Profile",1152,1300);
                Frame(5,1,.894f,1.97f,3.2f); Snap("Full",1152,1920);
                Frame(-23,0,1.352f,.973f,2.02f); Snap("Coat",1440,1770);
                Frame(-18,2,1.63f,.339f);
                LightPose(new Vector3(-.95f,.29f,-.07f),1.06f,KeyColor);
                Snap("Side",1440,1200);
                Frame(-26,-1,1.621f,.266f);
                Dusk();
                panel.gameObject.SetActive(false);
                Snap("Dusk",1600,1100);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation=async;
                if(previous.isLoaded) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}