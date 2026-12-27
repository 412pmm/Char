using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Char.Rendering.Editor
{
    // 以 30 fps 标记姿势。第 360 帧衔接转头与反向眨眼，第 540 帧回到起点。
    internal static class AdaExpressionClip
    {
        const int Fps=30, End=540;

        // 每对数值是帧号、目标值，零切线让眨眼和注视各自有停顿。
        static AnimationCurve Curve(params float[] pairs)
        {
            var curve=new AnimationCurve();
            for(int i=0;i<pairs.Length;i+=2)
                curve.AddKey(new Keyframe(pairs[i]/Fps,pairs[i+1],0,0));
            return curve;
        }

        internal static AnimationClip Create(FieldCharacterRig rig, SkinnedMeshRenderer skin)
        {
            var clip=new AnimationClip {name="AdaExpressions",frameRate=Fps};
            var root=rig.transform;
            var mesh=skin.sharedMesh;
            var names=Enumerable.Range(0,mesh.blendShapeCount).Select(mesh.GetBlendShapeName).ToArray();
            string meshPath=AnimationUtility.CalculateTransformPath(skin.transform,root);
            void Weight(string name,params float[] keys)
            {
                string channel=names.SingleOrDefault(n=>n==name || n.EndsWith("."+name,StringComparison.Ordinal));
                if(channel==null) throw new InvalidOperationException("Missing Ada blend shape "+name);
                clip.SetCurve(meshPath,typeof(SkinnedMeshRenderer),"blendShape."+channel,Curve(keys));
            }

            // 自然眨眼落得快、睁得慢。笑眼单独推满会露出少量虹膜，改用同侧 58% 笑眼
            // 加 42% 正常闭眼。左右眼分开叠加时，每侧的总闭合量均不超过 100%。
            Weight("まばたき", 0,0, 22,0,25,100,26,100,31,0,
                83,0,89,42,100,42,108,0, 122,0,125,100,126,100,131,0,
                188,0,191,100,192,100,197,0, 254,0,257,100,259,100,265,0,
                337,0,340,100,341,100,346,0, 360,0,
                370,0,373,100,374,100,379,0, 448,0,452,100,453,100,459,0,End,0);
            Weight("笑い", 0,0, 51,0,69,15,83,21,89,58,100,58,108,16,121,0, 360,0,
                464,0,478,12,489,0, 519,0,526,18,535,0,End,0);
            // 认真时两侧上眼皮稍有差别。末尾朝镜头的一侧眨眼，另一侧略带笑意。
            Weight("ウィンク2", 0,0, 199,0,222,11,239,8,253,0,
                285,0,289,42,295,42,302,0, 360,0,
                382,0,395,14,410,0, 422,0,430,8,445,0,End,0);
            Weight("ウィンク2右", 0,0, 201,0,223,16,241,9,253,0, 360,0,
                385,0,395,8,415,0, 494,0,500,42,506,42,514,0,End,0);
            Weight("ウィンク", 0,0, 272,0,285,9,289,58,295,58,302,10,323,0, 360,0,
                490,0,504,17,518,0,End,0);
            Weight("ウィンク右", 0,0, 275,0,290,15,301,10,320,0, 360,0,
                494,0,500,58,506,58,514,0,End,0);

            // 先扬嘴角，短暂露齿。疑惑段用圆口和内眉上提表现吸气，不强拉眼睑。
            // 蹙眉与抬眉错开，两键都作用于同一组眉头顶点。
            Weight("口角上げ", 0,0, 36,0,69,80,94,95,111,61,131,0,
                265,0,285,58,296,77,313,46,330,18,360,0,
                460,0,478,45,494,49,504,88,515,47,532,5,End,0);
            Weight("い", 0,0, 53,0,69,19,83,11,91,0, 277,0,294,10,313,0, 360,0,
                390,0,401,20,411,0, 483,0,504,18,516,0,End,0);
            Weight("え", 0,0, 80,0,94,14,109,6,121,0, 360,0,
                378,0,388,23,397,0, 466,0,479,17,490,0,End,0);
            Weight("お", 0,0, 134,0,144,43,155,29,168,0, 360,0,
                412,0,423,23,435,0,End,0);
            Weight("あ", 0,0, 136,0,146,10,158,0, 360,0,
                405,0,415,42,426,0,End,0);
            Weight("う", 0,0, 158,0,171,14,183,9,196,0, 360,0,
                426,0,435,33,447,0,End,0);
            Weight("困る", 0,0, 131,0,142,54,153,37,177,60,196,0, 360,0,
                410,0,428,72,438,54,450,0,496,0,506,18,520,0,End,0);
            Weight("真面目", 0,0, 196,0,212,57,225,84,239,65,261,0, 360,0,
                376,0,394,77,406,42,410,0,End,0);

            // 对绑定姿势施加角色坐标系内的微小转角，再烘成骨骼局部旋转。
            // 眼睛绕左目、右目骨转动，虹膜和高光均以这些骨骼为祖先。
            void Turn(Transform bone,AnimationCurve pitch,AnimationCurve yaw,AnimationCurve roll)
            {
                string path=AnimationUtility.CalculateTransformPath(bone,root);
                var keys=Enumerable.Range(0,4).Select(_=>new AnimationCurve()).ToArray();
                Quaternion fromRoot=Quaternion.Inverse(bone.parent.rotation)*root.rotation;
                Quaternion toRoot=Quaternion.Inverse(root.rotation)*bone.rotation;
                for(int i=0;i<=End;i++)
                {
                    float t=i/(float)Fps;
                    Quaternion q=fromRoot*Quaternion.Euler(pitch.Evaluate(t),yaw.Evaluate(t),roll.Evaluate(t))*toRoot;
                    for(int a=0;a<4;a++) keys[a].AddKey(t,q[a]);
                }
                for(int a=0;a<4;a++)
                    clip.SetCurve(path,typeof(Transform),"m_LocalRotation."+"xyzw"[a],keys[a]);
            }

            Turn(rig.head,
                Curve(0,0,26,-.7f,49,.7f,70,-.3f,95,-2.8f,115,.5f,130,-.6f,
                    144,3.6f,157,2,178,.7f,192,-.5f,225,-3.9f,244,-3,261,-.7f,
                    280,.9f,293,-1.7f,314,1.1f,342,-.5f,
                    360,0,379,1,396,-3,414,3,432,2,450,-2,475,1,490,0,504,-3,521,1,End,0),
                Curve(0,0,22,.9f,59,-4.7f,86,-5.7f,118,-3.5f,130,-3.8f,
                    146,1.7f,176,3.6f,194,1.6f,220,-4.8f,248,-5.8f,
                    274,-2.7f,295,-5.8f,323,-3.1f,
                    360,0,378,-8,396,-18,416,-10,433,-1,451,4,479,16,490,9,505,-2,522,-6,End,0),
                Curve(0,0,35,-.7f,72,2.8f,96,4,123,1.2f,145,-1.8f,177,-5.8f,
                    207,-1,231,.6f,258,0,285,2.5f,294,4.2f,318,1.3f,
                    360,0,395,4,414,-2,432,-7,451,-3,480,6,504,7,520,1,End,0));
            // 视线比头部先动，转头时逐渐收回，避免整段目光锁死。
            var up=Curve(0,0,23,0,29,.7f,60,0,84,0,94,-.6f,110,0,
                131,0,135,1.5f,157,.5f,180,0,193,1,224,2.2f,245,1.5f,
                258,-1,272,-1,277,.4f,311,0,
                    360,0,385,2,409,1,424,0,432,-2,455,0,471,2,481,0,507,1,520,0,End,0);
            var side=Curve(0,-3,20,-3,25,-4.2f,61,-1.2f,94,0,115,-2,
                131,-2,135,2.2f,151,0,165,-.8f,184,-1.3f,189,-4.1f,
                220,-1.8f,248,-1.4f,259,1.5f,272,1.5f,277,-3.3f,294,-1,
                    360,-3,366,5,395,2,406,-3,430,-4,445,-10,478,-7,487,0,506,-3,523,-2,End,-3);
            var level=Curve(0,0,End,0);
            var bones=rig.head.GetComponentsInChildren<Transform>(true);
            foreach(string name in new[]{"左目","右目"})
                Turn(bones.Single(b=>b.name==name),up,side,level);

            clip.EnsureQuaternionContinuity();
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            return clip;
        }
    }
}