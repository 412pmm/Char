using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Char.Rendering.Editor
{
    public static partial class LiNuoBuilder
    {
        [MenuItem("Tools/LiNuo/Compare shadows on face")]
        public static void FaceChecks()=>Render(false,null,"FaceChecks");

        // 仅在临时摄影棚对比。切换三份接收材质，灯位、发色、相机和骨架全部相同。
        internal static void StudyShadows(Scene scene,Camera cam,Light sun,bool ada)
        {
            var rig=scene.GetRootGameObjects().Select(g=>g.GetComponent<FieldCharacterRig>()).Single(r=>r);
            var skin=rig.GetComponent<FieldHairShadow>().source;
            var after=skin.sharedMaterials;
            var before=(Material[])after.Clone();
            int face=Array.FindIndex(after,m=>m && m.name.EndsWith("_Face"));
            int eye=Array.FindIndex(after,m=>m && m.name.EndsWith("_Sclera"));
            int mesh=Array.FindIndex(after,m=>m && m.name.EndsWith("_HairShadow"));
            if(Math.Min(face,Math.Min(eye,mesh))<0) throw new InvalidOperationException("Face slots");
            string folder=ada ? "Assets/Char/Ada/Renders~/Unity/" : Output;
            Directory.CreateDirectory(folder);
            Isolate(scene,cam);
            const int width=1280, height=790;
            var labels=new CompareLabels();
            var prev=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
            var both=new Texture2D(width*2,height,TextureFormat.RGBA32,false);
            var slots=new[]{face,eye,mesh};
            try
            {
                foreach(int slot in slots)before[slot]=new Material(after[slot]);
                before[face].SetFloat("_FringeCast",0);
                before[eye].SetFloat("_FringeCast",0);
                before[face].SetFloat("_HairShadowStrength",ada?.50f:.335f);
                before[mesh].SetFloat("_Opacity",ada?.225f:.195f);
                cam.targetTexture=rt;
                void Pair(string shot,float yaw,float pitch,float size,float y)
                {
                    Frame(cam,yaw,pitch,(ada?1.622f:1.508f)+y,size,1.55f);
                    cam.transform.position+=Vector3.back*(ada?.083f:.080f);
                    for(int i=0;i<2;i++)
                    {
                        skin.sharedMaterials=i==0 ? before : after;
                        rig.Apply();
                        cam.Render();
                        RenderTexture.active=rt;
                        both.ReadPixels(new Rect(0,0,width,height),width*i,0,false);
                    }
                    labels.Draw(both);
                    both.Apply(false);
                    File.WriteAllBytes(folder+(ada?"Ada":"LiNuo")+"-Shadow-"+shot+".png",both.EncodeToPNG());
                }
                Pair("Front",ada?7:-14,-1,ada?.147f:.153f,.018f);
                Pair("Angle",ada?25:34,ada?7:11,ada?.135f:.131f,.017f);
                sun.transform.rotation=Quaternion.LookRotation(new Vector3(-.76f,-.45f,.65f));
                Pair("Reverse",ada?-26:-24,6,.160f,.016f);
                sun.transform.rotation=Quaternion.LookRotation(new Vector3(.88f,-.21f,-.51f));
                Pair("Rim",ada?15:22,1,.192f,0);
            }
            finally
            {
                skin.sharedMaterials=after;
                foreach(int slot in slots)if(before[slot]!=after[slot])Object.DestroyImmediate(before[slot]);
                cam.targetTexture=null;
                RenderTexture.active=prev;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(both);
            }
        }
    }
}