using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Char.Rendering.Editor
{
    public static partial class LiNuoBuilder
    {
        const string Demo = Root+"LiNuoExpressions.unity";
        const string AnimDir = Root+"Animation";
        const string ClipFile = AnimDir+"/LiNuoExpressions.anim";
        const string ControlFile = AnimDir+"/LiNuoExpressions.controller";
        const int FPS = 30, Last = 840;

        // 时间均按帧记。键点两侧零切线，眨眼下落比抬起快，停留时完整闭合。
        static AnimationCurve Track(params float[] pairs)
        {
            var c = new AnimationCurve();
            for (int i=0; i<pairs.Length; i+=2)
                c.AddKey(new Keyframe(pairs[i]/FPS,pairs[i+1],0,0));
            return c;
        }

        static AnimationClip MakeExpressionClip(FieldCharacterRig rig, SkinnedMeshRenderer skin)
        {
            var clip=new AnimationClip { name="LiNuoExpressions",frameRate=FPS };
            var root=rig.transform;
            string meshPath=AnimationUtility.CalculateTransformPath(skin.transform,root);
            var mesh=skin.sharedMesh;
            string[] names=Enumerable.Range(0,mesh.blendShapeCount).Select(mesh.GetBlendShapeName).ToArray();
            void Shape(string shape, params float[] key)
            {
                string actual=names.SingleOrDefault(n=>n==shape || n.EndsWith("."+shape,StringComparison.Ordinal));
                if (actual==null) throw new InvalidOperationException("Missing blend shape "+shape);
                clip.SetCurve(meshPath,typeof(SkinnedMeshRenderer),"blendShape."+actual,Track(key));
            }

            // 0–1.6s 注视，1.6–4.3s 从嘴角带起笑意，4.3–6.8s 突然抬眉吸气，
            // 然后目光移开、脸颊渐红、低头闭眼，最后看回来。闭眼前先撤掉睁大的权重。
            Shape("まばたき",0,0, 22,0,25,100,26,100,31,0, 123,0,126,100,127,100,131,0,
                173,0,176,100,177,100,181,0, 185,0,188,100,189,100,194,0,
                239,0,243,100,248,100,255,0, 316,0,319,100,320,100,325,0, 360,0,
                485,0,488,100,489,100,495,0, 575,0,578,100,579,100,584,0, 626,0,630,100,631,100,637,0, 710,0,713,100,714,100,719,0,Last,0);
            Shape("笑い",0,0, 48,0,72,22,82,32,88,100,100,100,110,26,122,0, 266,0,285,19,307,7,315,0,360,0,
                726,0,740,24,752,9,757,0,Last,0);
            Shape("にこり",0,0, 48,0,76,57,89,29,100,29,111,44,128,0, 285,0,307,24,319,7,335,20,360,0,
                394,0,416,46,439,19,464,42,482,0, 717,0,738,46,760,38,778,42,789,31,806,32,829,12,Last,0);
            Shape("にっこり",0,0, 45,0,75,76,90,96,101,90,118,60,134,0, 225,0,255,30,284,57,311,48,340,18,360,0,
                398,0,414,34,435,31,446,0, 748,0,764,28,781,28,794,0,813,22,825,12,Last,0);
            Shape("あ",0,0, 60,0,83,26,100,20,123,0,360,0,
                637,0,648,41,659,0,Last,0);
            Shape("びっくり",0,0, 131,0,139,96,148,75,163,69,173,0,181,38,185,0,195,20,210,0,360,0,
                648,0,665,24,685,8,701,0,Last,0);
            Shape("瞳小",0,0, 133,0,140,21,156,16,182,7,207,0,360,0,
                533,0,558,12,575,0,Last,0);
            Shape("上",0,0, 131,0,139,88,152,64,170,47,180,25,201,0,360,0,
                391,41,405,0, 640,0,651,32,676,18,698,0,Last,0);
            Shape("お",0,0, 134,0,144,87,158,68,180,42,202,0,360,0,
                628,0,635,21,646,0,Last,0);
            Shape("口横狭め",0,0, 135,0,143,18,170,12,196,0,360,0,
                497,0,519,18,543,0, 651,0,667,12,680,0,Last,0);
            Shape("困る",0,0, 193,0,224,58,237,44,243,3,248,3,258,56,276,48,306,0,360,0,
                499,0,513,43,527,30,538,0,Last,0);
            Shape("じと目",0,0, 210,0,229,17,239,0, 255,0,262,12,276,0,360,0,
                372,0,390,21,407,0, 495,0,515,59,531,42,541,0,Last,0);
            Shape("口角上げ",0,0, 51,0,74,16,109,12,132,0, 246,0,269,14,301,21,360,0,
                365,0,391,19,404,0,454,12,478,0, 719,0,735,16,751,0, 794,0,809,25,826,8,Last,0);
            // 后半段左右单眼闭合按同侧总量 100 混合。两种舌形分开，先微张口再伸舌。
            Shape("ウィンク",0,0, 410,0,417,61,427,61,437,0, 448,0,463,10,475,0, 751,0,769,21,777,19,791,0,Last,0);
            Shape("ウィンク２",0,0, 410,0,417,39,427,39,437,0,Last,0);
            Shape("ウィンク右",0,0, 406,0,419,14,431,10,441,0, 454,0,460,32,470,32,478,0, 756,0,767,60,778,60,788,0,Last,0);
            Shape("ｳｨﾝｸ２右",0,0, 454,0,460,68,470,68,478,0, 756,0,767,40,778,40,788,0,Last,0);
            Shape("なごみ",0,0, 791,0,800,100,810,100,821,0,Last,0);
            Shape("ｷﾘｯ",0,0, 541,0,557,46,567,37,575,0, 584,0,605,43,616,26,626,0,Last,0);
            Shape("い",0,0, 675,0,685,54,697,0,Last,0);
            Shape("う",0,0, 655,0,666,43,677,0,Last,0);
            Shape("え",0,0, 597,0,608,23,621,0, 694,0,701,36,710,0,Last,0);
            Shape("あ２",0,0, 401,0,411,18,433,18,444,0,Last,0);
            Shape("ん",0,0, 491,0,510,75,529,0, 706,0,716,81,726,0,Last,0);
            Shape("▲",0,0, 541,0,554,44,562,36,576,0,Last,0);
            Shape("∧",0,0, 496,0,514,69,526,53,540,0,Last,0);
            Shape("ワ",0,0, 749,0,762,23,784,23,794,0,Last,0);
            Shape("ω",0,0, 718,0,729,56,736,0, 787,0,803,66,811,44,824,0,Last,0);
            Shape("ω□",0,0, 728,0,740,51,750,28,758,0,Last,0);
            Shape("にやり",0,0, 443,0,462,67,472,59,489,0,Last,0);
            Shape("にやり２",0,0, 363,0,388,74,397,63,411,0,Last,0);
            Shape("ぺろっ",0,0, 409,0,418,83,426,83,436,0,Last,0);
            Shape("てへぺろ",0,0, 759,0,769,100,777,100,787,0,Last,0);
            Shape("口角下げ",0,0, 493,0,516,21,534,13,548,0,572,18,586,0,Last,0);
            Shape("口横広げ",0,0, 443,0,467,16,488,0, 674,0,685,12,701,0,Last,0);
            Shape("真面目",0,0, 581,0,603,61,616,47,630,0,Last,0);
            Shape("怒り",0,0, 538,0,556,56,566,43,577,0,Last,0);
            Shape("下",0,0, 364,0,374,13,383,0, 512,0,528,19,540,0,590,0,606,10,626,0,Last,0);
            clip.SetCurve("",typeof(FieldCharacterRig),nameof(FieldCharacterRig.blush),
                Track(0,0, 188,0,213,.23f,242,.71f,267,1,282,.97f,316,.58f,341,.20f,
                    360,0,401,.05f,424,.40f,454,.16f,483,0, 534,0,558,.23f,587,0, 742,0,775,.48f,801,.27f,Last,0));

            // 第 360 帧回到中性表情，后半段加大左右转头幅度。末帧与开头重合。
            // 只在生成曲线时从静止姿势换算骨轴。运行时 Animator 在骨骼局部空间播放。
            void Look(Transform bone, AnimationCurve pitch, AnimationCurve yaw, AnimationCurve roll)
            {
                string path=AnimationUtility.CalculateTransformPath(bone,root);
                var keys=Enumerable.Range(0,4).Select(_=>new AnimationCurve()).ToArray();
                for (int i=0;i<=Last;i++)
                {
                    float t=i/(float)FPS;
                    Quaternion offset=Quaternion.Euler(pitch.Evaluate(t),yaw.Evaluate(t),roll.Evaluate(t));
                    Quaternion q=Quaternion.Inverse(bone.parent.rotation)*offset*bone.rotation;
                    for(int axis=0;axis<4;axis++) keys[axis].AddKey(t,q[axis]);
                }
                for(int axis=0;axis<4;axis++)
                    clip.SetCurve(path,typeof(Transform),"m_LocalRotation."+"xyzw"[axis],keys[axis]);
            }
            Look(rig.head,
                Track(0,0,28,-1,54,1,77,-1,95,-4,119,1,131,-1,142,6,154,3,174,4,198,0,232,-4,249,-10,268,-8,289,-5,311,0,323,-1,344,1,
                    360,0,384,-2,408,2,423,-1,445,1,462,-3,489,1,513,-2,542,1,558,-5,578,-2,607,-4,625,-3,644,2,670,0,688,1,710,-2,739,3,758,0,773,-3,790,1,806,-4,825,0,Last,0),
                Track(0,0,34,3,75,9,106,7,131,5,142,-2,157,0,192,2,220,-7,248,-11,274,-8,309,5,332,4,
                    360,0,390,9,424,15,442,3,465,-13,489,-7,516,-19,538,-12,560,2,579,9,605,17,633,5,655,1,683,-7,705,3,735,-6,755,1,774,10,797,-3,819,3,Last,0),
                Track(0,0,29,-1,74,5,96,7,123,4,141,-3,155,-2,179,-3,210,1,252,-7,277,-9,311,-3,338,1,
                    360,0,391,4,422,9,443,0,465,-8,490,-1,515,-5,536,-3,559,2,577,0,608,4,633,2,655,-2,690,4,717,1,737,6,774,-8,791,-6,810,3,Last,0));
            foreach (var eye in root.GetComponentsInChildren<Transform>(true).Where(b=>b.name=="左目" || b.name=="右目"))
                Look(eye,Track(0,0,54,1,82,0,124,0,135,2,156,0,200,0,208,-5,230,-4,248,-2,274,-4,284,2,326,1,
                    360,0,383,1,401,0,423,-1,443,2,466,0,487,0,499,-3,520,-2,539,2,560,4,577,0,603,3,619,2,643,1,688,0,715,-2,729,1,755,0,774,2,793,0,Last,0),
                    Track(0,6,24,6,29,9,73,3,103,3,129,4,134,10,163,9,200,8,207,-6,229,-5,251,0,274,0,281,12,310,6,
                    360,6,374,2,390,4,424,-1,437,12,463,10,482,7,499,-5,516,-3,535,8,557,6,580,0,605,-3,625,6,658,7,685,10,699,3,736,9,753,5,774,2,799,6,Last,6),Track(0,0,Last,0));
            clip.EnsureQuaternionContinuity();
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            return clip;
        }

        [MenuItem("Tools/LiNuo/Expressions/Create demo and render stills")]
        public static void ExpressionDraft() => Render(false,null,"Draft");
        [MenuItem("Tools/LiNuo/Expressions/Record studio light")]
        public static void RecordExpressions() => Render(false,null,"Studio");
        [MenuItem("Tools/LiNuo/Expressions/Record blue and red")]
        public static void RecordSideLights() => Render(false,null,"Sides");

        // 两个角色使用相同的屏幕相对灯位与颜色，保持已有方向主光控制 SDF 和发影。
        internal static void SidePair(Camera cam,out Light blue,out Light red)
        {
            blue=Lamp("L - Blue",cam.transform.TransformDirection(new Vector3(-1,.18f,-.33f)),new Color(.10f,.50f,1),3.38f);
            red=Lamp("R - Red",cam.transform.TransformDirection(new Vector3(1,.08f,-.19f)),new Color(1,.16f,.20f),2.12f);
        }

        static void RunExpressions(Scene scene, Camera cam, Light sun, string mode)
        {
            var roots=scene.GetRootGameObjects();
            var rig=roots.Select(g=>g.GetComponent<FieldCharacterRig>()).Single(r=>r);
            var actor=rig.gameObject;
            var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();
            if (!AssetDatabase.IsValidFolder(AnimDir)) AssetDatabase.CreateFolder(Root.TrimEnd('/'),"Animation");
            // 首次生成后沿用项目内曲线，不覆盖手调的动画、控制器或展示场景。
            if (!File.Exists(ClipFile)) AssetDatabase.CreateAsset(MakeExpressionClip(rig,skin),ClipFile);
            var clip=Asset<AnimationClip>(ClipFile);
            if (!File.Exists(ControlFile))
            {
                var ctrl=AnimatorController.CreateAnimatorControllerAtPath(ControlFile);
                ctrl.AddMotion(clip);
                EditorUtility.SetDirty(ctrl);
                AssetDatabase.SaveAssetIfDirty(ctrl);
            }
            var animator=actor.GetComponent<Animator>();
            if (!animator) animator=actor.AddComponent<Animator>();
            animator.runtimeAnimatorController=Asset<AnimatorController>(ControlFile);
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion=false;
            foreach (var a in actor.GetComponentsInChildren<Animator>(true))
                if (a!=animator)
                {
                    a.enabled=false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(a);
                }

            Frame(cam,-14,-1,1.50f,.238f,1.52f);
            cam.transform.position+=Vector3.back*.057f;
            var fill=roots.Single(g=>g.name=="Fill - cool");
            var rim=roots.Single(g=>g.name=="Rim - pearl");
            // 方向以屏幕为准。仍显式指定主光给 SDF，避免高强度侧灯被选作主光。
            SidePair(cam,out var blue,out var red);
            void Lighting(bool studio,bool left=false,bool right=false)
            {
                fill.SetActive(studio);
                rim.SetActive(studio);
                sun.intensity=studio ? 1.12f : .71f;
                blue.gameObject.SetActive(left);
                red.gameObject.SetActive(right);
            }
            Lighting(false,true,true);
            if (!File.Exists(Demo) && !EditorSceneManager.SaveScene(scene,Demo)) throw new IOException(Demo);

            Isolate(scene,cam);
            Directory.CreateDirectory(Output+"Expressions");
            // 同一次编辑器回调内连续 Render 时，GPU 蒙皮可能仍是上一帧。
            // 使用 Unity 按当前权重和骨骼烘焙的网格拍摄，不修改 FBX 或运行时场景。
            var baked = new Mesh { name="LiNuo capture",indexFormat=skin.sharedMesh.indexFormat };
            baked.MarkDynamic();
            var tmp=new GameObject("Frame geometry") { layer=skin.gameObject.layer };
            tmp.transform.SetParent(skin.transform,false);
            var mf=tmp.AddComponent<MeshFilter>();
            var mr=tmp.AddComponent<MeshRenderer>();
            mr.sharedMaterials=skin.sharedMaterials;
            mr.shadowCastingMode=skin.shadowCastingMode;
            mr.receiveShadows=skin.receiveShadows;
            rig.targets=new Renderer[] {mr};
            var hair=actor.GetComponent<FieldHairShadow>();
            if (hair) hair.source=mr;
            skin.enabled=false;
            try { Sample(); }
            finally { UnityEngine.Object.DestroyImmediate(tmp); UnityEngine.Object.DestroyImmediate(baked); }

            void Sample()
            {
                void Pose(int frame)
                {
                    clip.SampleAnimation(actor,frame/(float)FPS);
                    skin.BakeMesh(baked,false);
                    mf.sharedMesh=baked;
                    mr.localBounds=baked.bounds;
                    rig.Apply();
                }
                int length=Mathf.RoundToInt(clip.length*FPS);
                if (length<=0) throw new InvalidDataException(ClipFile);
                if (mode!="Draft")
                {
                    Lighting(mode=="Studio",mode=="Sides",mode=="Sides");
                    Record(cam,sun,false,Pose,mode=="Sides" ? "LiNuo-BlueRed.mp4" : "LiNuo-Expressions.mp4",length);
                    return;
                }
                void Still(string name,int frame)
                {
                    Pose(frame);
                    Capture(cam,"Expressions/"+name,1440,1080);
                    // 相同机位、表情、光源，仅关闭遮挡显色。验证眉睫不会在动作中意外消失。
                    if (name=="Neutral" || name=="Blink" || name=="Laugh" || name=="Surprise" || name=="Shy" || name=="BothShy")
                    {
                        var check=new MaterialPropertyBlock();
                        mr.GetPropertyBlock(check);
                        check.SetFloat("_BrowReveal",0);
                        check.SetFloat("_LashReveal",0);
                        mr.SetPropertyBlock(check,5);
                        Capture(cam,"Expressions/"+name+"NoInk",1440,1080);
                        mr.SetPropertyBlock(null,5);
                    }
                }
                Lighting(true);
                // 独立检查运行时 Animator 的默认状态也能驱动形变、骨骼与组件。
                animator.Rebind();
                animator.Update(0);
                foreach(int f in new int[]{25,94,143,268})
                {
                    animator.Play(0,0,f/(float)length);
                    animator.Update(0);
                    Debug.Log($"LiNuo controller {f}: blink={skin.GetBlendShapeWeight(0):F1} laugh={skin.GetBlendShapeWeight(1):F1} surprise={skin.GetBlendShapeWeight(7):F1} blush={rig.blush:F3} head={rig.head.eulerAngles:F1}");
                }
                Still("Neutral",0);
                Still("Blink",25);
                Still("Smile",74);
                Still("Laugh",94);
                Still("Surprise",143);
                Still("ShyBlink",246);
                Still("Shy",268);
                float blush=rig.blush;
                rig.blush=0;
                rig.Apply();
                Capture(cam,"Expressions/ShyNoBlush",1440,1080);
                Debug.Log($"LiNuo expression test: {length} frames, blush={blush:F3}, head pivot={rig.head.position:F4}, curves={AnimationUtility.GetCurveBindings(clip).Length}");
                Lighting(false);
                Still("Key",143);
                Lighting(false,true,false);
                Still("Blue",143);
                Lighting(false,false,true);
                Still("Red",143);
                Lighting(false,true,true);
                Still("Both",143);
                Still("BothShy",268);
                Still("BothSmile",74);
            }
        }
    }
}