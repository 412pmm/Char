using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Char.Rendering.Editor
{
    public static partial class LiNuoBuilder
    {
        [MenuItem("Tools/LiNuo/Compare hair lighting")]
        public static void HairChecks()=>Render(false,null,"HairChecks");
        [MenuItem("Tools/LiNuo/Record hair comparison")]
        public static void HairFilm()=>Render(false,null,"HairFilm");

        // 只在合成对比视频的两个角落放置小标签。原始定帧保留完整画面。
        sealed class CompareLabels
        {
            readonly Color32[] colors;
            readonly int width,height;
            public CompareLabels()
            {
                const string file="Tools/LiNuo/HairLabels.png";
                if(!File.Exists(file)) return;
                var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
                try
                {
                    if(!tex.LoadImage(File.ReadAllBytes(file))) return;
                    colors=tex.GetPixels32();
                    width=tex.width/2;
                    height=tex.height;
                }
                finally { UnityEngine.Object.DestroyImmediate(tex); }
            }
            public void Draw(Texture2D frame)
            {
                if(colors==null || frame.width/2<width+28 || frame.height<height+28) return;
                var data=frame.GetRawTextureData<Color32>();
                for(int s=0;s<2;s++)
                for(int y=0;y<height;y++)
                for(int x=0;x<width;x++)
                {
                    var src=colors[width*(2*y+s)+x];
                    if(src.a==0) continue;
                    int i=(y+28)*frame.width+28+s*frame.width/2+x;
                    var c=Color32.Lerp(data[i],src,src.a/255f);
                    c.a=255;
                    data[i]=c;
                }
            }
        }

        // 根据导入后的材质名找槽位。只渲染真正的发片，排除贴在脸上的接触影。
        static void AttachHair(FieldCharacterRig rig, SkinnedMeshRenderer skin)
        {
            int slot=Array.FindIndex(skin.sharedMaterials,m=>m && m.name=="M07_Hair");
            if (slot<0 || !rig.head) throw new InvalidOperationException("Missing hair or head");
            var hair=rig.gameObject.AddComponent<FieldHairShadow>();
            hair.slots=new[]{slot};
            hair.source=skin;
            hair.centerOffset=rig.head.InverseTransformDirection(Vector3.up*.052f);
            hair.span=.42f;
        }

        static void EnsureHair()
        {
            if (Asset<GameObject>(Prefab).GetComponent<FieldHairShadow>()) return;
            var root=PrefabUtility.LoadPrefabContents(Prefab);
            try
            {
                AttachHair(root.GetComponent<FieldCharacterRig>(),root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single());
                if (!PrefabUtility.SaveAsPrefabAsset(root,Prefab)) throw new IOException(Prefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void RunHair(Scene scene, Camera cam, Light sun, string mode)
        {
            var rig=scene.GetRootGameObjects().Select(g=>g.GetComponent<FieldCharacterRig>()).Single(r=>r);
            var hair=rig.GetComponent<FieldHairShadow>();
            var skin=hair.source;
            var after=skin.sharedMaterials;
            var before=(Material[])after.Clone();
            foreach (string name in new[]{"M00_Face","M03_Sclera","M07_Hair","M08_HairShadow"})
            {
                int slot=Array.FindIndex(after,m=>m && m.name==name);
                if (slot<0) throw new InvalidOperationException(name);
                before[slot]=Asset<Material>(Root+"Editor/HairBaseline/"+name+".mat");
            }
            Isolate(scene,cam);
            const string folder=Output+"Hair/";
            Directory.CreateDirectory(folder);
            Frame(cam,-16,-1,1.516f,.275f,1.55f);
            cam.transform.position+=Vector3.back*.057f;
            const int count=300;
            void Pose(int f)
            {
                float t=2*Mathf.PI*f/count;
                float angle=1.75f*Mathf.Sin(t-.33f);
                sun.transform.rotation=Quaternion.LookRotation(-new Vector3(Mathf.Sin(angle),.57f-.19f*Mathf.Sin(t),-Mathf.Cos(angle)));
            }
            // 旧材质中局部发影强度为零。共享组件保持启用，消除临时创建阴影图的开销。
            void Switch(bool current)
            {
                skin.sharedMaterials=current ? after : before;
                rig.Apply();
            }
            if (mode=="HairFilm")
            {
                Record(cam,sun,false,Pose,"LiNuo-Hair-Compare.mp4",count,Output,1920,1080,Switch);
                return;
            }
            void Snap(string name)=>Capture(cam,name,1280,1440,folder);
            foreach(int f in new[]{0,16,48,90,143,204,240})
            {
                Pose(f);
                Switch(false); Snap($"{f:D3}-Before");
                Switch(true); Snap($"{f:D3}-After");
                if (f==0 || f==48)
                {
                    hair.enabled=false;
                    Snap($"{f:D3}-NoLocal");
                    hair.enabled=true;
                    var block=new MaterialPropertyBlock();
                    skin.GetPropertyBlock(block);
                    block.SetFloat("_StrandDetail",0);
                    block.SetFloat("_CrownBand",0);
                    block.SetFloat("_HairRampWeight",0);
                    skin.SetPropertyBlock(block);
                    Snap($"{f:D3}-NoStrands");
                    skin.SetPropertyBlock(null);
                    rig.Apply();
                }
            }
            Pose(0);
            Frame(cam,43,-2,1.344f,.875f,2.02f);
            Capture(cam,"Ponytail",1300,1540,folder);
        }
    }
}