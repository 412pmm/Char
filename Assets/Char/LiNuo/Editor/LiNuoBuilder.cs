using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Char.Rendering.Editor
{
    /// <summary>只生成梨诺案例的预制体和展示场景。不会改动现有 URP 资产或保存当前场景。</summary>
    public static partial class LiNuoBuilder
    {
        const string Root = "Assets/Char/LiNuo/";
        const string Model = Root + "Model/LiNuo.fbx";
        const string Prefab = Root + "LiNuo.prefab";
        const string Stage = Root + "LiNuoStudio.unity";
        const string Output = Root + "Renders~/Unity/";
        static readonly Vector3 Sun = new Vector3(-.45f,.65f,-.72f);
        static readonly string[] Slots = ("Face Iris IrisHL Sclera EyeShadow BrowLash Mouth Hair HairShadow Skin " +
            "Cloth1 Cloth2 Cloth3 Cloth4 Cloth5 Cloth6 Cloth7 ClothAlpha ClothAlpha2 Stocking Emotion").Split(' ');

        // 新拷入整个文件夹时，等导入器与脚本编译完再生成。已编辑过的资产不自动覆盖。
        [InitializeOnLoadMethod]
        static void Register()
        {
            if (Application.isBatchMode || AssetDatabase.IsAssetImportWorkerProcess()) return;
            EditorApplication.delayCall += FirstImport;
        }

        static void FirstImport()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(Prefab) || File.Exists(Stage) ||
                !File.Exists(Model) || !File.Exists(Root+"Materials/M20_Emotion.mat")) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += FirstImport;
                return;
            }
            if (EditorSceneManager.GetActiveScene().isLoaded && !EditorSceneManager.IsPreviewScene(SceneManager.GetActiveScene()))
                Build();
        }

        static T Asset<T>(string path) where T : Object
        {
            var obj = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!obj) throw new InvalidOperationException("LiNuo missing asset " + path);
            return obj;
        }

        static void MakePrefab()
        {
            var root = new GameObject("LiNuo");
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>(Model));
                model.transform.SetParent(root.transform, false);
                var nodes = model.GetComponentsInChildren<Transform>(true);
                var head = nodes.First(t=>t.name=="頭");
                var eye = nodes.First(t=>t.name=="左目");
                if (head.position.y < .001f) throw new InvalidOperationException("FBX head axis changed");
                model.transform.localScale *= 1.47012f / head.position.y;
                if (eye.position.z > head.position.z)
                    model.transform.localRotation = Quaternion.Euler(0,180,0) * model.transform.localRotation;
                if (eye.position.x < 0 || Mathf.Abs(eye.position.y-1.51446f)>.01f)
                    throw new InvalidOperationException("Unexpected eye orientation " + eye.position);
                var skin = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
                var mesh = skin.sharedMesh;
                if (mesh.subMeshCount != Slots.Length || mesh.blendShapeCount != 40)
                    throw new InvalidOperationException($"FBX import: {mesh.subMeshCount} submeshes, {mesh.blendShapeCount} shapes");
                var src = skin.sharedMaterials;
                if (src.Length != Slots.Length) throw new InvalidOperationException("Unexpected material count " + src.Length);
                var mats = new Material[Slots.Length];
                for (int i=0; i<mats.Length; ++i)
                {
                    string slot = $"M{i:00}_{Slots[i]}";
                    // 部分 FBX 导入器重新排列材质，以嵌入材质名为准。
                    if (src[i] && src[i].name.StartsWith("M") && src[i].name.Length>4 && src[i].name[3]=='_')
                        slot = src[i].name;
                    mats[i] = Asset<Material>(Root+"Materials/"+slot+".mat");
                    if (!mats[i].GetTexture("_BaseMap") || !mats[i].shader.isSupported)
                        throw new InvalidOperationException("Check shader or base map on " + slot);
                }
                skin.sharedMaterials = mats;
                skin.shadowCastingMode = ShadowCastingMode.On;
                skin.receiveShadows = true;
                skin.updateWhenOffscreen = true;
                skin.lightProbeUsage = LightProbeUsage.BlendProbes;
                skin.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                PrefabUtility.RecordPrefabInstancePropertyModifications(skin);
                PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
                var rig = root.AddComponent<FieldCharacterRig>();
                rig.head = head;
                rig.Bind();
                AttachHair(rig,skin);
                if (!PrefabUtility.SaveAsPrefabAsset(root, Prefab))
                    throw new InvalidOperationException("Could not save "+Prefab);
                Debug.Log($"LiNuo: {mesh.vertexCount} vertices, {mesh.blendShapeCount} shapes, {mats.Length} slots, eye {eye.position:F4}");
            }
            finally { Object.DestroyImmediate(root); }
        }

        internal static Light Lamp(string name, Vector3 dir, Color tint, float intensity, bool shadows=false)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.type = LightType.Directional;
            l.transform.SetPositionAndRotation(Vector3.up + dir.normalized*2, Quaternion.LookRotation(-dir));
            l.intensity = intensity;
            l.color = tint;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowBias = .23f;
            l.shadowNormalBias = .14f;
            l.shadowNearPlane = .05f;
            l.GetUniversalAdditionalLightData().usePipelineSettings = false;
            return l;
        }

        internal static void Frame(Camera cam, float yaw, float pitch, float y, float height, float distance)
        {
            var rot = Quaternion.Euler(pitch,-yaw,0);
            var target = new Vector3(0,y,0);
            cam.transform.SetPositionAndRotation(target-rot*Vector3.forward*distance,rot);
            cam.fieldOfView = Mathf.Rad2Deg * 2f * Mathf.Atan(height*.5f/distance);
            cam.farClipPlane = distance + 1.6f;
        }

        static Camera CreateStage(out Light sun)
        {
            var actor = (GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>(Prefab));
            var rig = actor.GetComponent<FieldCharacterRig>();
            var skin = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
            var mesh = skin.sharedMesh;
            int active = Enumerable.Range(0,mesh.blendShapeCount).Count(i=>Mathf.Abs(skin.GetBlendShapeWeight(i))>.001f);
            Debug.Log($"LiNuo capture: {mesh.vertexCount} vertices, {active}/{mesh.blendShapeCount} active shapes, {skin.sharedMaterials.Length} materials");
            if (mesh.blendShapeCount != 40 || active == 40 || !rig.head || skin.sharedMaterials.Length != Slots.Length)
                throw new InvalidOperationException("Recheck FBX, expression weights and material mapping.");
            // 仅在展示场景收拢双臂，预制体保持导出时的绑定姿势。
            foreach (var bone in actor.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name=="左腕" || bone.name=="右腕")
                {
                    bone.Rotate(Vector3.forward, bone.name=="左腕" ? -24 : 24, Space.World);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(bone);
                }
            }
            rig.Apply();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.54f,.58f,.66f);
            RenderSettings.ambientEquatorColor = new Color(.42f,.46f,.53f);
            RenderSettings.ambientGroundColor = new Color(.38f,.32f,.36f);
            RenderSettings.reflectionIntensity = .6f;
            RenderSettings.fog = false;
            sun = Lamp("Key - warm",Sun,new Color(1,.975f,.948f),1.12f,true);
            RenderSettings.sun = sun;
            Lamp("Fill - cool",new Vector3(.75f,.18f,-.5f),new Color(.72f,.84f,1),.19f);
            Lamp("Rim - pearl",new Vector3(.4f,.6f,1),new Color(.92f,.88f,1),.49f);
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.218f,.253f,.31f);
            cam.nearClipPlane = .035f;
            cam.allowHDR = cam.allowMSAA = true;
            cam.GetUniversalAdditionalCameraData().renderShadows = true;
            Frame(cam,13,3,1.37f,.73f,1.98f);
            return cam;
        }

        internal static void Capture(Camera cam, string name, int w, int h, string destination=Output)
        {
            var tex = RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
            var pixels = new Texture2D(w,h,TextureFormat.RGB24,false);
            var prev = RenderTexture.active;
            try
            {
                cam.targetTexture = tex;
                cam.Render();
                RenderTexture.active = tex;
                pixels.ReadPixels(new Rect(0,0,w,h),0,0);
                pixels.Apply();
                // 检出常见的编译失败、相机空帧和纯黑结果。
                int magenta=0, foreground=0;
                var data = pixels.GetPixels32();
                var bg = data[0];
                for (int i=0; i<data.Length; i+=31)
                {
                    var c=data[i];
                    if (c.r>240 && c.g<16 && c.b>240) ++magenta;
                    if (Mathf.Abs(c.r-bg.r)+Mathf.Abs(c.g-bg.g)+Mathf.Abs(c.b-bg.b)>20) ++foreground;
                }
                if (magenta > data.Length/3100 || foreground < data.Length/1000)
                    throw new InvalidOperationException($"Check {name}: sampled magenta={magenta}, subject={foreground}");
                File.WriteAllBytes(destination+name+".png",pixels.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(tex);
                Object.DestroyImmediate(pixels);
            }
        }

        // Camera.scene 只对预览场景有隔离保证。临时场景的独立剔除掩码同时排除外部角色和光源。
        internal static void Isolate(Scene scene, Camera camera)
        {
            ulong mask = EditorSceneManager.CalculateAvailableSceneCullingMask();
            if (mask == 0) throw new InvalidOperationException("No scene culling mask available");
            EditorSceneManager.SetSceneCullingMask(scene, mask);
            camera.overrideSceneCullingMask = mask;
            // 另设空闲图层，避免其他 RendererFeature 忽略场景过滤。只处理即将销毁的拍摄副本。
            int used = 0;
            for (int i=0;i<SceneManager.sceneCount;i++)
            {
                var loaded = SceneManager.GetSceneAt(i);
                if (!loaded.isLoaded || loaded == scene) continue;
                foreach (var go in loaded.GetRootGameObjects())
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    used |= 1 << r.gameObject.layer;
            }
            int layer=30;
            while (layer>=8 && (used & (1<<layer))!=0) --layer;
            if (layer >= 8)
            {
                foreach (var go in scene.GetRootGameObjects())
                {
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                        r.gameObject.layer = layer;
                    foreach (var l in go.GetComponentsInChildren<Light>(true))
                        l.cullingMask = 1 << layer;
                }
                camera.cullingMask = 1 << layer;
            }
            Debug.Log($"LiNuo capture isolation: scene {mask:X}, layer {layer}");
        }

        [MenuItem("Tools/LiNuo/Render previews")]
        public static void RenderPreviews() => Render(false);

        [MenuItem("Tools/LiNuo/Build and verify")]
        public static void Build() => Render(true);

        // 按固定步长离线采样。在临时目录完成编码后才替换预览，用户取消时保留原视频。
        internal static void Record(Camera cam, Light sun, bool eyes, Action<int> pose=null, string movie=null, int count=240, string destination=Output, int width=1440, int height=1080, Action<bool> comparison=null)
        {
            int w=eyes ? 1440 : 1080, h=eyes ? 864 : 1080;
            string name=eyes ? "Fringe.mp4" : "LiNuo-Unity.mp4";
            if (pose!=null) { w=width; h=height; name=movie; }
            Directory.CreateDirectory("Library/LiNuoPreview");
            string tmp=Path.GetFullPath("Library/LiNuoPreview/"+Guid.NewGuid().ToString("N")+".mp4");
            var attr=new VideoTrackAttributes {
                width=(uint)w, height=(uint)h, frameRate=new MediaRational(30),
                bitRateMode=VideoBitrateMode.High, includeAlpha=false
            };
            var prev=RenderTexture.active;
            int views=comparison==null ? 1 : 2, viewWidth=w/views;
            var rt=RenderTexture.GetTemporary(viewWidth,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
            var pixels=new Texture2D(w,h,TextureFormat.RGBA32,false);
            try
            {
                cam.targetTexture=rt;
                var tags=comparison!=null ? new CompareLabels() : null;
                using (var encoder=new MediaEncoder(tmp,attr))
                {
                    for(int i=0;i<count;i++)
                    {
                        if (i%6==0 && EditorUtility.DisplayCancelableProgressBar(
                            "LiNuo", name+"   "+i+" / "+count,i/(float)count))
                            throw new OperationCanceledException("录制已取消，原文件未变动。");
                        float t=2*Mathf.PI*i/count;
                        if (pose!=null) pose(i);
                        else if (eyes)
                        {
                            // 固定眼心与主光，单独检查眉睫被不同发片遮挡时是否闪断。
                            Frame(cam,-43*Mathf.Cos(t+.68f),-2+3*Mathf.Sin(t),1.51f,.146f,1.45f);
                            cam.transform.position+=Vector3.back*.057f;
                        }
                        else
                        {
                            float z=.5f-.5f*Mathf.Cos(t);
                            float light=Mathf.Sin(t+.5f);
                            Frame(cam,Mathf.Sin(t)*43,1+z*3,1.485f-.182f*z,.445f+.48f*z,1.65f+.72f*z);
                            sun.transform.rotation=Quaternion.LookRotation(new Vector3(.05f+light*.95f,-.48f,.68f-.41f*light*light));
                            sun.color=Color.Lerp(new Color(.89f,.935f,1),new Color(1,.92f,.84f),.5f+.5f*light);
                        }
                        // 两侧共用这一帧的光源、相机与姿势，分别渲染，直接读回同一帧的左右两半。
                        for(int side=0;side<views;side++)
                        {
                            comparison?.Invoke(side==1);
                            cam.Render();
                            RenderTexture.active=rt;
                            pixels.ReadPixels(new Rect(0,0,viewWidth,h),side*viewWidth,0,false);
                        }
                        tags?.Draw(pixels);
                        if (!encoder.AddFrame(pixels)) throw new IOException("Video frame failed: "+i);
                    }
                }
                if (!File.Exists(tmp) || new FileInfo(tmp).Length < 4096) throw new IOException("Empty recording");
                File.Copy(tmp, destination+name, true);
                Debug.Log($"Character recorded {count} frames: {destination}{name}");
            }
            finally
            {
                cam.targetTexture=null;
                RenderTexture.active=prev;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(pixels);
                EditorUtility.ClearProgressBar();
                if(File.Exists(tmp)) File.Delete(tmp);
            }
        }

        [MenuItem("Tools/LiNuo/Record brow close-up")]
        public static void RecordEyes() => Render(false,true);

        [MenuItem("Tools/LiNuo/Record lighting test")]
        public static void RecordStudio() => Render(false,false);

        static void Render(bool rebuild, bool? eyesOnly=null, string expressionMode=null)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (rebuild && SceneManager.GetSceneByPath(Stage).isLoaded)
            {
                Debug.LogWarning("请先关闭 LiNuoStudio 场景再重新生成，避免覆盖正在编辑的内容。");
                return;
            }
            var previous = SceneManager.GetActiveScene();
            bool wasAsync = ShaderUtil.allowAsyncCompilation;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                if (rebuild) MakePrefab();
                bool hairTest=expressionMode=="HairChecks" || expressionMode=="HairFilm";
                if (hairTest) EnsureHair();
                var cam = CreateStage(out var sun);
                if (expressionMode!=null)
                {
                    ShaderUtil.allowAsyncCompilation=false;
                    if (expressionMode=="FaceChecks") StudyShadows(scene,cam,sun,false);
                    else if (hairTest) RunHair(scene,cam,sun,expressionMode);
                    else RunExpressions(scene,cam,sun,expressionMode);
                    return;
                }
                if (rebuild && !EditorSceneManager.SaveScene(scene,Stage)) throw new IOException(Stage);
                Isolate(scene,cam);
                Directory.CreateDirectory(Output);
                ShaderUtil.allowAsyncCompilation = false;
                if (eyesOnly.HasValue)
                {
                    Record(cam,sun,eyesOnly.Value);
                    return;
                }
                Capture(cam,"Studio",1616,1920);
                Frame(cam,0,0,1.49f,.435f,1.6f);
                Capture(cam,"Portrait",1440,1440);
                sun.transform.rotation = Quaternion.LookRotation(new Vector3(-.97f,-.24f,.08f));
                Capture(cam,"SideLight",1440,1440);
                sun.transform.rotation = Quaternion.LookRotation(-Sun);
                Frame(cam,36,3,1.43f,.65f,1.9f);
                Capture(cam,"ThreeQuarter",1200,1400);
                Frame(cam,-12,0,.85f,1.85f,4.4f);
                Capture(cam,"Full",1200,1800);
                Frame(cam,22,1,1.04f,.72f,2.24f);
                Capture(cam,"Costume",1400,1500);
                Frame(cam,-29,-4,1.49f,.384f,1.45f);
                Capture(cam,"Close",1480,1350);
                Frame(cam,-29,-3,1.51f,.137f,1.45f);
                cam.transform.position+=Vector3.back*.057f;
                Capture(cam,"Fringe",1680,1024);
                Frame(cam,52,2,1.44f,.57f,1.68f);
                sun.color = new Color(1,.84f,.70f);
                sun.transform.rotation = Quaternion.LookRotation(new Vector3(.90f,-.35f,.3f));
                RenderSettings.ambientSkyColor = new Color(.46f,.58f,.8f);
                Capture(cam,"Warm",1400,1536);
                Debug.Log("LiNuo verification complete: "+Output);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = wasAsync;
                if (previous.isLoaded) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene,true);
            }
        }

        [MenuItem("Tools/LiNuo/Open studio")]
        static void Open()
        {
            if (!File.Exists(Stage)) Build();
            if (File.Exists(Stage) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Stage);
        }
    }
}