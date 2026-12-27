using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Char.Rendering.Editor
{
    /// <summary>按材质槽建立独立实例。只读原 FBX 和贴图，避免覆盖源角色及原贴图的导入配置。</summary>
    public sealed class FieldCharacterVariant : EditorWindow
    {
        const string Samples = "Assets/Char/LiNuo/Materials/";
        static readonly string[] Template = { "M10_Cloth1", "M09_Skin", "M00_Face", "M07_Hair",
            "M01_Iris", "M05_BrowLash", "M02_IrisHL", "M03_Sclera" };
        class Slot
        {
            public string label;
            public FieldSurfaceKind kind;
            public Texture2D color, detail, packed, sdf, cheek, lip, blush;
            public Texture2D strands, fringe, ramp, lines;
            public bool smoothSdf, fringeInk;
            public int contact;
            public bool clip, blend;
        }

        static readonly string[] Contacts = { "常规线色", "眼影接触面", "发影接触面" };
        bool localHair;
        GameObject model;
        DefaultAsset folder;
        readonly List<Slot> slots = new List<Slot>();
        Vector2 scroll;
        string headName = "頭";
        Vector3 forward = Vector3.back, eyes = new Vector3(0,1.508f,-.057f);
        float separation = .07f;
        Texture2D[] textures = Array.Empty<Texture2D>();

        [MenuItem("Tools/Field Character/Create variant")]
        static void Open() => GetWindow<FieldCharacterVariant>("Field Character");

        static bool Has(string s, params string[] keys) => keys.Any(s.Contains);
        static FieldSurfaceKind Guess(string name)
        {
            string s = name.ToLowerInvariant();
            if (Has(s,"eyeshadow","hairshadow","眼影","目影","发影","髪影")) return FieldSurfaceKind.Ink;
            if (Has(s,"brow","lash","mouth","睫","眉","口")) return FieldSurfaceKind.Ink;
            if (Has(s,"iris_hl","irishl","glint","目hl")) return FieldSurfaceKind.Glint;
            if (Has(s,"sclera","眼白","目白")) return FieldSurfaceKind.Sclera;
            if (Has(s,"iris","eye","瞳","目","眼")) return FieldSurfaceKind.Iris;
            if (Has(s,"hair","髪","发")) return FieldSurfaceKind.Hair;
            if (Has(s,"skin","body","肌","皮肤")) return FieldSurfaceKind.Skin;
            if (Has(s,"face","面","脸")) return FieldSurfaceKind.Face;
            return FieldSurfaceKind.Cloth;
        }

        Texture2D Find(string part,string suffix) => textures.FirstOrDefault(t =>
            t.name.IndexOf(part,StringComparison.OrdinalIgnoreCase)>=0 &&
            t.name.EndsWith("_"+suffix,StringComparison.OrdinalIgnoreCase));

        void Match(Slot s)
        {
            var k=s.kind;
            string part = k==FieldSurfaceKind.Cloth ? "cloth" : k==FieldSurfaceKind.Hair ? "hair" :
                k==FieldSurfaceKind.Skin ? "body" : k==FieldSurfaceKind.Iris || k==FieldSurfaceKind.Glint ? "iris" : "face";
            s.color = Find(part,"D");
            s.detail = Find(part,k==FieldSurfaceKind.Hair ? "HN" : "N");
            s.packed = Find(part,"P");
            s.sdf = k==FieldSurfaceKind.Face ? Find("","SDF") : null;
            s.cheek = s.sdf ? Find("face","cm_M") : null;
            s.lip = s.sdf ? Find("face","hl_M") : null;
            s.smoothSdf = s.sdf && s.sdf.name=="T_actor_common_female_face_03_SDF";
            if(k==FieldSurfaceKind.Hair)
            {
                s.strands=Find("hair_","ST");
                s.fringe=Find("hair","sw_M");
                s.ramp=Find("hair","RD");
                s.lines=Find("hairline","M");
            }
            s.fringeInk=k==FieldSurfaceKind.Ink && Has(s.label.ToLowerInvariant(),"brow","lash","眉","睫");
            s.contact=0;
            if (k==FieldSurfaceKind.Ink)
            {
                string label=s.label.ToLowerInvariant();
                s.contact=Has(label,"eyeshadow","眼影","目影") ? 1 :
                    Has(label,"hairshadow","发影","髪影") ? 2 : 0;
                if (s.contact>0) s.color=Find(s.contact==1 ? "eyeshadow" : "hairshadow","M");
            }
            s.clip = s.blend = false;
        }

        void Scan()
        {
            slots.Clear();
            string dir = AssetDatabase.GetAssetPath(folder);
            if (!model || !AssetDatabase.IsValidFolder(dir)) return;
            textures = AssetDatabase.FindAssets("t:Texture2D",new[]{dir}).Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path=>path).Select(AssetDatabase.LoadAssetAtPath<Texture2D>).ToArray();
            var nodes = model.GetComponentsInChildren<Transform>(true);
            var head = nodes.FirstOrDefault(n=>n.name=="頭" || n.name.Equals("Head",StringComparison.OrdinalIgnoreCase));
            if (head) headName = head.name;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            foreach (var mat in renderer.sharedMaterials)
            {
                string label = mat ? mat.name : renderer.name;
                var slot = new Slot { label=label, kind=Guess(label) };
                Match(slot);
                if (!slot.color && mat && mat.mainTexture is Texture2D tex) slot.color=tex;
                slots.Add(slot);
            }
        }

        static Texture2D TextureField(string label,Texture2D t,bool color=false)
        {
            t = (Texture2D)EditorGUILayout.ObjectField(label,t,typeof(Texture2D),false);
            if (t && AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) is TextureImporter imp &&
                (imp.sRGBTexture!=color || imp.textureType!=TextureImporterType.Default))
                EditorGUILayout.HelpBox(color ? "底色建议 Default + sRGB。" : "数据图建议 Default，关闭 sRGB，保留原通道。", MessageType.Warning);
            return t;
        }

        void OnGUI()
        {
            EditorGUILayout.HelpBox("选择 FBX 或预制体和贴图文件夹。请检查自动匹配的贴图、面朝方向和眼位。生成结果放在新文件夹内。",MessageType.Info);
            EditorGUI.BeginChangeCheck();
            model=(GameObject)EditorGUILayout.ObjectField("模型",model,typeof(GameObject),false);
            folder=(DefaultAsset)EditorGUILayout.ObjectField("贴图文件夹",folder,typeof(DefaultAsset),false);
            if (EditorGUI.EndChangeCheck()) slots.Clear();
            if (GUILayout.Button("按材质名和贴图后缀匹配")) Scan();
            if (slots.Count==0) return;
            headName=EditorGUILayout.TextField("头骨名",headName);
            forward=EditorGUILayout.Vector3Field("根节点局部正面",forward);
            eyes=EditorGUILayout.Vector3Field("双眼中点（根节点局部）",eyes);
            separation=EditorGUILayout.FloatField("瞳距",separation);
            localHair=EditorGUILayout.Toggle("局部发影（场景 Sun）",localHair);
            scroll=EditorGUILayout.BeginScrollView(scroll);
            foreach (var slot in slots)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                var next = (FieldSurfaceKind)EditorGUILayout.EnumPopup(slot.label,slot.kind);
                if (slot.kind!=next) { slot.kind=next; Match(slot); }
                if (slot.kind==FieldSurfaceKind.Ink)
                {
                    int contact=EditorGUILayout.Popup("用途",slot.contact,Contacts);
                    if (contact==0) slot.fringeInk=EditorGUILayout.Toggle("被刘海遮挡时显色",slot.fringeInk);
                    if (slot.contact!=contact)
                    {
                        slot.contact=contact;
                        slot.color=contact==0 ? Find("face","D") : Find(contact==1 ? "eyeshadow" : "hairshadow","M");
                    }
                }
                slot.color=slot.contact==0 ? TextureField("底色 D",slot.color,true) : TextureField("接触影遮罩 R",slot.color);
                if (slot.kind==FieldSurfaceKind.Face)
                {
                    var nextSdf=TextureField("面部 SDF",slot.sdf);
                    if (slot.sdf!=nextSdf) slot.smoothSdf=false;
                    slot.sdf=nextSdf;
                    slot.smoothSdf=EditorGUILayout.Toggle("B 是平滑阈值场",slot.smoothSdf);
                    slot.cheek=TextureField("可选 脸颊与鼻尖 cm_M",slot.cheek);
                    slot.lip=TextureField("可选 唇部高光 hl_M",slot.lip);
                    slot.blush=TextureField("可选 脸红 RGBA（默认脸部 UV）",slot.blush);
                }
                bool cloth=slot.kind==FieldSurfaceKind.Cloth, hair=slot.kind==FieldSurfaceKind.Hair;
                if (cloth || hair || slot.kind==FieldSurfaceKind.Skin) slot.detail=TextureField("细节 N / HN",slot.detail);
                if (cloth || hair) slot.packed=TextureField("分区 P",slot.packed);
                if(hair)
                {
                    slot.strands=TextureField("可选 发束 ST",slot.strands);
                    slot.fringe=TextureField("可选 刘海 sw_M",slot.fringe);
                    slot.ramp=TextureField("可选 发色 RD",slot.ramp,true);
                    slot.lines=TextureField("可选 发丝细线 M",slot.lines);
                }
                if (cloth)
                {
                    slot.blend=EditorGUILayout.Toggle("半透明",slot.blend);
                    if (!slot.blend) slot.clip=EditorGUILayout.Toggle("镂空裁剪",slot.clip);
                }
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndScrollView();
            bool ready = model && separation>.0001f && Vector3.Cross(forward,Vector3.up).sqrMagnitude>.001f &&
                model.GetComponentsInChildren<Transform>(true).Count(t=>t.name==headName)==1 &&
                slots.All(s=>s.color && (s.kind!=FieldSurfaceKind.Face || s.sdf));
            if (!ready) EditorGUILayout.HelpBox("请核对唯一头骨、正面、瞳距、各槽底色和面部 SDF。",MessageType.Warning);
            using (new EditorGUI.DisabledScope(!ready))
                if (GUILayout.Button("生成独立材质和角色预制体")) Generate();
        }

        Material Make(Slot slot)
        {
            string name = slot.contact==1 ? "M04_EyeShadow" : slot.contact==2 ? "M08_HairShadow" : Template[(int)slot.kind];
            if (slot.kind==FieldSurfaceKind.Ink && slot.contact==0 && !slot.fringeInk) name="M06_Mouth";
            // 新角色沿用中性起点，避免继承梨诺专用的发色、P.r 分区和局部发影参数。
            var folder = (name=="M07_Hair" || name=="M00_Face" || name=="M08_HairShadow")
                ? "Assets/Char/LiNuo/Editor/HairBaseline/" : Samples;
            var source = AssetDatabase.LoadAssetAtPath<Material>(folder+name+".mat");
            var m = new Material(source);
            m.SetTexture("_BaseMap",slot.color);
            m.SetTexture("_DetailMap",slot.detail);
            m.SetTexture("_PackedMap",slot.packed);
            m.SetTexture("_FaceSDF",slot.sdf);
            m.SetTexture("_FaceMask",slot.cheek);
            m.SetTexture("_LipMask",slot.lip);
            // 新模型的图集分区可能完全不同，避免把梨诺的坐标当作通用约定。
            m.SetVector("_BrowUVRect",Vector4.zero);
            if (slot.kind==FieldSurfaceKind.Face)
            {
                m.SetTexture("_BlushMap",slot.blush);
                m.SetVector("_BlushUV",new Vector4(1,1,0,0));
                m.SetColor("_BlushTint",Color.white);
                m.SetFloat("_BlushGain",slot.blush ? 1 : 0);
            }
            if(slot.kind==FieldSurfaceKind.Hair)
            {
                m.SetTexture("_StrandMap",slot.strands);
                m.SetTexture("_TransmissionMap",slot.fringe);
                m.SetTexture("_HairRamp",slot.ramp);
                m.SetTexture("_StrandLines",slot.lines);
                m.SetFloat("_StrandDetail",slot.strands || slot.fringe ? .85f : 0);
                m.SetFloat("_LineDensity",slot.lines ? .4f : 0);
                m.SetFloat("_HairRampWeight",slot.ramp ? .18f : 0);
            }
            if(localHair && (slot.kind==FieldSurfaceKind.Hair || slot.kind==FieldSurfaceKind.Face))
            {
                m.SetFloat("_HairShadowStrength",.52f);
                if(slot.kind==FieldSurfaceKind.Face) m.SetColor("_HairShadowColor",new Color(.77f,.7f,.66f));
            }
            if(slot.kind==FieldSurfaceKind.Face || slot.kind==FieldSurfaceKind.Sclera)
            {
                bool onFace=slot.kind==FieldSurfaceKind.Face;
                m.SetFloat("_FringeCast",localHair ? (onFace ? .52f : .30f) : 0f);
                m.SetFloat("_FringeOffsetMM",3.5f);
                m.SetFloat("_FringePenumbra",.55f);
                m.SetColor("_FringeCastTint",new Color(.77f,.68f,.64f));
                if(onFace && localHair)m.SetFloat("_HairShadowStrength",.30f);
            }
            if (!slot.cheek) m.SetFloat("_FaceDetail",0);
            if (!slot.smoothSdf) m.SetFloat("_SDFSmooth",0);
            if (!slot.detail) m.SetFloat("_NormalStrength",0);
            if (!slot.packed)
            {
                m.SetFloat("_Metallic",0);
                m.SetFloat("_Gloss",.48f);
                if (slot.kind==FieldSurfaceKind.Hair)
                {
                    m.SetTexture("_PackedMap",Texture2D.blackTexture);
                    m.SetFloat("_Occlusion",0);
                }
            }
            if (slot.kind==FieldSurfaceKind.Cloth && (slot.clip || slot.blend))
            {
                m.SetFloat("_UseAlpha",1);
                m.SetFloat("_Cutoff",slot.blend ? 0 : .4f);
                m.renderQueue=slot.blend ? 3020 : 2450;
                m.SetOverrideTag("RenderType",slot.blend ? "Transparent" : "TransparentCutout");
                if (slot.blend)
                {
                    m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_ZWrite",0);
                }
            }
            return m;
        }

        void Generate()
        {
            var path=EditorUtility.SaveFilePanelInProject("保存新角色",model.name+"_Field","prefab","选择新的预制体路径");
            if (string.IsNullOrEmpty(path)) return;
            path=AssetDatabase.GenerateUniqueAssetPath(path);
            string name=Path.GetFileNameWithoutExtension(path);
            string parent=Path.GetDirectoryName(path).Replace('\\','/');
            string folderPath=AssetDatabase.GenerateUniqueAssetPath(parent+"/"+name+"_Materials");
            var instance=Instantiate(model);
            try
            {
                instance.name=name;
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent,Path.GetFileName(folderPath))))
                    throw new IOException(folderPath);
                int i=0;
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var mats=renderer.sharedMaterials;
                    for (int j=0;j<mats.Length;++j,++i)
                    {
                        mats[j]=Make(slots[i]);
                        AssetDatabase.CreateAsset(mats[j],$"{folderPath}/{i:00}_{slots[i].kind}.mat");
                    }
                    renderer.sharedMaterials=mats;
                }
                var rig=instance.GetComponent<FieldCharacterRig>();
                if (!rig) rig=instance.AddComponent<FieldCharacterRig>();
                rig.head=instance.GetComponentsInChildren<Transform>(true).Single(t=>t.name==headName);
                rig.targets=instance.GetComponentsInChildren<Renderer>(true);
                rig.modelForward=forward.normalized;
                rig.eyeCenter=eyes;
                rig.eyeSeparation=separation;
                rig.eyeRadius=new Vector2(.034f,.029f)*(separation/.07f);
                rig.Bind();
                if(localHair)
                {
                    var hairRenderers=rig.targets.Where(r=>r.sharedMaterials.Any(m=>m && m.GetFloat("_Part")==3)).ToArray();
                    if(hairRenderers.Length>0)
                    {
                        var hair=instance.GetComponent<FieldHairShadow>();
                        if(!hair) hair=instance.AddComponent<FieldHairShadow>();
                        hair.source=hairRenderers[0];
                        var mats=hair.source.sharedMaterials;
                        hair.slots=Enumerable.Range(0,mats.Length).Where(j=>mats[j] && mats[j].GetFloat("_Part")==3).ToArray();
                        hair.span=Mathf.Max(.18f,separation*6.4f);
                        hair.centerOffset=rig.head.InverseTransformDirection(instance.transform.up*(separation*1.2f));
                        if(hairRenderers.Length>1) Debug.LogWarning("发现多个头发 Renderer，局部发影默认只投射第一组，可在组件上切换。");
                    }
                }
                Selection.activeObject=PrefabUtility.SaveAsPrefabAsset(instance,path);
            }
            finally { DestroyImmediate(instance); }
        }
    }
}