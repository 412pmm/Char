using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Shot = Char.Rendering.Editor.LiNuoBuilder;

namespace Char.Rendering.Editor
{
    public static partial class AdaBuilder
    {
        [MenuItem("Tools/Ada/Preview expressions")]
        public static void ExpressionChecks()=>Render("ExpressionChecks");
        [MenuItem("Tools/Ada/Record expressions")]
        public static void Expressions()=>Render("Expressions");

        [MenuItem("Tools/Ada/Record blue and red")]
        public static void BlueRed()=>Render("Sides");

        static void RunActing(Scene scene, Camera cam, Light sun, FieldCharacterRig rig,
            FieldHairShadow hair, SkinnedMeshRenderer skin, string mode, Light fill, Light rim)
        {
            const string dir=Root+"Animation", path=dir+"/AdaExpressions";
            const string demo=Root+"AdaExpressions.unity";
            const string folder=Out+"Expressions/";
            if(!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Root.TrimEnd('/'),"Animation");
            // 动画、控制器和可播放场景都只在缺失时创建，后续按照项目中的曲线重新采样。
            if(!File.Exists(path+".anim")) AssetDatabase.CreateAsset(AdaExpressionClip.Create(rig,skin),path+".anim");
            var clip=Load<AnimationClip>(path+".anim");
            if(!File.Exists(path+".controller"))
            {
                var ctrl=AnimatorController.CreateAnimatorControllerAtPath(path+".controller");
                ctrl.AddMotion(clip);
                EditorUtility.SetDirty(ctrl);
                AssetDatabase.SaveAssetIfDirty(ctrl);
            }
            var animator=rig.GetComponent<Animator>();
            if(!animator) animator=rig.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController=Load<AnimatorController>(path+".controller");
            animator.applyRootMotion=false;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            foreach(var sub in rig.GetComponentsInChildren<Animator>(true))
            {
                if(sub==animator) continue;
                sub.enabled=false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(sub);
            }
            if(!File.Exists(demo) && !EditorSceneManager.SaveScene(scene,demo)) throw new IOException(demo);
            if(mode=="Sides")
            {
                fill.gameObject.SetActive(false);
                rim.gameObject.SetActive(false);
                sun.intensity=.71f;
                Shot.SidePair(cam,out _,out _);
            }
            Shot.Isolate(scene,cam);
            Directory.CreateDirectory(folder);
            using(var pose=new PortraitPose(skin,rig,hair))
            {
                void Act(int f)=>pose.SampleClip(clip,f/30f);
                if(mode=="Sides" || mode=="Expressions")
                {
                    Shot.Record(cam,sun,false,Act,mode=="Sides"?"Ada-BlueRed.mp4":"Ada-Expressions.mp4",Mathf.RoundToInt(clip.length*30f),Out,1440,1200);
                    return;
                }
                foreach(int f in new[]{0,25,69,95,144,177,225,292,330,360})
                {
                    Act(f);
                    Shot.Capture(cam,$"Frame-{f:D3}",1440,1200,folder);
                }
            }
        }
    }
}