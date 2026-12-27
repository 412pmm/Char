using System;
using System.Collections.Generic;
using System.Text;

namespace Char.Rendering.Editor
{
    // key 只描述动作，不依赖导入次序。面板保存权重时仍使用网格上的原始名称。
    internal static class ExpressionVocabulary
    {
        const string Eyes = "眼睛", Brows = "眉毛", Mouth = "嘴部", Other = "其他";
        static readonly Dictionary<string, (string label, string group, string key)> names =
            new Dictionary<string, (string, string, string)>(StringComparer.OrdinalIgnoreCase);

        internal static readonly string[] Presets =
        {
            "微笑", "大笑", "眨眼", "左眨眼", "右眨眼", "惊讶", "害羞", "生气", "委屈"
        };

        // 用于给命名无规律的模型手工指定动作。下拉框用 Describe 取得中文显示名。
        internal static readonly string[] BindingExamples =
        {
            "まばたき", "笑い", "ウィンク", "ウィンク右", "ウィンク２", "ｳｨﾝｸ２右",
            "びっくり", "瞳小", "じと目", "ｷﾘｯ", "eyeWideLeft", "eyeWideRight", "eyeSquintLeft", "eyeSquintRight",
            "にこり", "困る", "怒り", "真面目", "上", "browInnerUp", "browDownLeft", "browDownRight",
            "にっこり", "口角上げ", "口角下げ", "口横狭め", "あ", "い", "う", "え", "お",
            "jawOpen", "mouthSmileLeft", "mouthSmileRight", "mouthFrownLeft", "mouthFrownRight",
            "mouthFunnel", "mouthPucker", "cheekSquintLeft", "cheekSquintRight", "照れ", "▲",
            "happy", "surprised", "angry", "sad"
        };

        static ExpressionVocabulary()
        {
            void Add(string group, string key, string label, params string[] aliases)
            {
                var entry = (label, group, key);
                names[key] = names[Normalize(label)] = entry;
                foreach (var alias in aliases) names[Normalize(alias)] = entry;
            }

            // 日文模型的笑眉与笑嘴只差一个促音，两者控制不同区域。
            Add(Eyes, "blink", "双眼闭合", "まばたき", "瞬き", "眨眼", "闭眼", "eyeBlink", "eyesClosed", "eyeClose", "eyeCloseBoth", "Fcl_EYE_Close");
            Add(Eyes, "smileEyes", "笑眼", "笑い", "笑眯眼", "eyeSmile", "eyesSmile", "happyEyes", "Fcl_EYE_Joy");
            Add(Eyes, "winkLeft", "左眼笑眨", "ウィンク", "ウインク", "ウィンク左", "左眨眼", "wink", "winkL");
            Add(Eyes, "winkRight", "右眼笑眨", "ウィンク右", "ウインク右", "右眨眼", "winkR");
            Add(Eyes, "blinkLeft", "左眼闭合", "ウィンク２", "ウィンク2左", "左闭眼", "wink2", "wink2L", "blinkL", "eyeBlinkL", "eyeBlinkLeft", "eyeCloseLeft", "Fcl_EYE_Close_L");
            Add(Eyes, "blinkRight", "右眼闭合", "ｳｨﾝｸ２右", "ウィンク右2", "右闭眼", "wink2R", "blinkR", "eyeBlinkR", "eyeBlinkRight", "eyeCloseRight", "Fcl_EYE_Close_R");
            Add(Eyes, "relaxedEyes", "放松眯眼", "なごみ", "和み", "relaxEyes");
            Add(Eyes, "wide", "睁大双眼", "びっくり", "瞪眼", "睁大眼睛", "eyeWide", "eyesWide", "wideEyes", "eyeSurprised", "Fcl_EYE_Surprised");
            Add(Eyes, "halfOpen", "半睁眼", "じと目", "ジト目", "嫌弃眼", "halfClosed", "jitoMe");
            Add(Eyes, "sharpEyes", "锐利眼神", "ｷﾘｯ", "キリ", "sharp");
            Add(Eyes, "pupilSmall", "缩小瞳孔", "瞳小", "瞳孔缩小", "smallPupils", "irisSmall");
            Add(Eyes, "hideIris", "隐藏虹膜", "恐ろしい子！", "恐ろしい子");
            Add(Eyes, "hideGlint", "隐藏眼睛高光", "ハイライト消", "ハイライト消し", "消除高光", "highlightOff");
            Add(Eyes, "flatIris", "纵向压扁瞳孔", "瞳縦潰れ");
            Add(Eyes, "dotEyes", "豆豆眼", "はちゅ目");
            Add(Eyes, "squeezeEyes", "用力闭眼", "はぅ");

            Add(Brows, "serious", "严肃眉", "真面目", "认真眉", "browSerious");
            Add(Brows, "worried", "为难眉", "困る", "困惑眉", "委屈眉", "browSad", "browWorried", "troubled", "Fcl_BRW_Sorrow");
            Add(Brows, "smileBrow", "笑眉", "にこり", "browSmile", "happyBrows", "Fcl_BRW_Joy");
            Add(Brows, "angryBrow", "生气眉", "怒り", "愤怒眉", "browAngry", "angryBrows", "Fcl_BRW_Angry");
            Add(Brows, "browUp", "抬眉", "上", "眉上", "眉毛上抬", "eyebrowUp", "browsUp");
            Add(Brows, "browDown", "压眉", "下", "眉下", "眉毛下压", "eyebrowDown", "browsDown");

            Add(Mouth, "vowelA", "啊口型", "あ", "啊", "A", "aa", "vrc.v_aa", "mouthA");
            Add(Mouth, "vowelI", "咿口型", "い", "咿", "I", "ih", "vrc.v_ih", "mouthI");
            Add(Mouth, "vowelU", "呜口型", "う", "呜", "U", "ou", "vrc.v_ou", "mouthU");
            Add(Mouth, "vowelE", "诶口型", "え", "诶", "E", "ee", "vrc.v_e", "mouthE");
            Add(Mouth, "vowelO", "哦口型", "お", "哦", "O", "oh", "vrc.v_oh", "mouthO");
            Add(Mouth, "vowelA2", "啊口型（大）", "あ２", "A2");
            Add(Mouth, "vowelN", "嗯口型", "ん", "嗯", "mouthN");
            Add(Mouth, "triangle", "三角张嘴", "▲");
            Add(Mouth, "pout", "抿嘴撇唇", "∧");
            Add(Mouth, "openSmile", "张嘴笑", "ワ");
            Add(Mouth, "cat", "猫嘴", "ω");
            Add(Mouth, "catOpen", "猫嘴张开", "ω□");
            Add(Mouth, "smirk", "坏笑", "にやり");
            Add(Mouth, "smirkSide", "单侧坏笑", "にやり２", "smirk2");
            Add(Mouth, "smile", "微笑嘴型", "にっこり", "微笑", "微笑嘴", "mouthSmile", "Fcl_MTH_Joy");
            Add(Mouth, "tongueOut", "吐舌", "ぺろっ", "ぺろ", "吐舌头");
            Add(Mouth, "playfulTongue", "俏皮吐舌", "てへぺろ");
            Add(Mouth, "cornerUp", "嘴角上扬", "口角上げ", "嘴角上提", "mouthCornerUp");
            Add(Mouth, "cornerDown", "嘴角下垂", "口角下げ", "嘴角下压", "mouthCornerDown", "mouthFrown");
            Add(Mouth, "mouthWiden", "加宽嘴型", "口横広げ", "mouthWide");
            Add(Mouth, "mouthNarrow", "收窄嘴型", "口横狭め", "口横缩げ", "mouthThin");
            Add(Mouth, "mouthUp", "嘴巴上移", "口上");
            Add(Mouth, "mouthDown", "嘴巴下移", "口下");
            Add(Mouth, "boxMouth", "方形嘴", "□");
            Add(Mouth, "loopMouth", "双环嘴", "∞");

            // ARKit 左右分开的通道按人物自身的左右命名，兼容后缀 Left、_L 和 .L。
            void Pair(string group, string stem, string label)
            {
                Add(group, stem+"Left", "左"+label, stem+"L");
                Add(group, stem+"Right", "右"+label, stem+"R");
            }
            Pair(Eyes, "eyeWide", "眼睁大");
            Pair(Eyes, "eyeSquint", "眼眯起");
            Pair(Eyes, "eyeLookDown", "眼下视");
            Pair(Eyes, "eyeLookUp", "眼上视");
            Pair(Eyes, "eyeLookIn", "眼内视");
            Pair(Eyes, "eyeLookOut", "眼外视");
            Pair(Brows, "browDown", "眉下压");
            Pair(Brows, "browOuterUp", "眉尾上挑");
            Add(Brows, "browInnerUp", "眉头上提");
            Add(Mouth, "jawOpen", "张嘴", "张口", "嘴巴张开", "mouthOpen", "openMouth");
            Add(Mouth, "jawForward", "下颌前伸");
            Add(Mouth, "jawLeft", "下颌左移");
            Add(Mouth, "jawRight", "下颌右移");
            Add(Mouth, "mouthLeft", "嘴向左偏");
            Add(Mouth, "mouthRight", "嘴向右偏");
            Add(Mouth, "mouthClose", "合唇", "闭嘴");
            Add(Mouth, "mouthPucker", "噘嘴", "嘟嘴");
            Add(Mouth, "mouthFunnel", "圆唇前伸");
            Add(Mouth, "mouthRollLower", "下唇内卷");
            Add(Mouth, "mouthRollUpper", "上唇内卷");
            Add(Mouth, "mouthShrugLower", "下唇上抬");
            Add(Mouth, "mouthShrugUpper", "上唇上抬");
            Pair(Mouth, "mouthSmile", "嘴角上扬");
            Pair(Mouth, "mouthFrown", "嘴角下垂");
            Pair(Mouth, "mouthPress", "侧抿嘴");
            Pair(Mouth, "mouthDimple", "侧酒窝");
            Pair(Mouth, "mouthStretch", "嘴角拉伸");
            Pair(Mouth, "mouthUpperUp", "上唇抬起");
            Pair(Mouth, "mouthLowerDown", "下唇下拉");
            Pair(Other, "cheekSquint", "脸颊上提");
            Pair(Other, "noseSneer", "鼻翼上提");
            Add(Other, "cheekPuff", "鼓腮", "ぷくー", "鼓脸");
            Add(Other, "blush", "脸颊泛红", "照れ", "脸红");
            Add(Other, "happy", "开心全脸", "开心", "joy", "fclAllJoy");
            Add(Other, "angry", "生气全脸", "生气", "fclAllAngry");
            Add(Other, "sad", "难过全脸", "伤心", "sorrow", "fclAllSorrow");
            Add(Other, "surprised", "惊讶全脸", "惊讶", "surprise", "fclAllSurprised");
        }

        // 先统一全半角，再做全名匹配。不能用 Contains("eye") 之类的规则驱动任意修正键。
        static string Normalize(string value) => value.Normalize(NormalizationForm.FormKC)
            .Replace(" ", "").Replace("_", "").Replace("-", "").Replace(".", "");

        static readonly string[] Prefixes =
            { "blendShape.", "blendShape_", "ARKIT_", "ARKit.", "Face_", "Face.", "bs_", "bs.", "Fcl_MTH_" };

        internal static (string label, string group, string key) Describe(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return ("", Other, "");
            string name = raw.Trim();
            for (;;)
            {
                string token = Normalize(name);
                if (names.TryGetValue(token, out var hit)) return hit;
                // 编号变体可单独调节。只翻译显示名，预设不把同系列的数十个修正键一起推满。
                for (int end = token.Length - 1; end > 0 && char.IsDigit(token[end]); --end)
                    if (names.TryGetValue(token.Substring(0, end), out hit))
                        return ($"{hit.label} · 变体 {token.Substring(end)}", hit.group, "");
                int prefix = Array.FindIndex(Prefixes, p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase));
                if (prefix < 0) return ("", Other, "");
                name = name.Substring(Prefixes[prefix].Length);
            }
        }

        internal static float Blush(string preset) => preset == "害羞" ? .9f : 0f;

        // 整脸预设优先，双眼键与左右拆分键也只使用一套。available 仅含本次调节的网格。
        internal static bool SkipRedundant(string preset, string key, ISet<string> available)
        {
            string whole = preset switch
            {
                "微笑" or "大笑" => "happy", "生气" => "angry", "惊讶" => "surprised", "委屈" => "sad", _ => null
            };
            if (whole != null && available.Contains(whole)) return key != whole;
            if (preset == "眨眼" && available.Contains("blink")) return key != "blink";
            if (key == "winkLeft") return available.Contains("blinkLeft");
            if (key == "winkRight") return available.Contains("blinkRight");
            if (key == "eyeWideLeft" || key == "eyeWideRight") return available.Contains("wide");
            if (key == "mouthSmileLeft" || key == "mouthSmileRight") return available.Contains("smile") || available.Contains("cornerUp");
            if (key == "mouthFrownLeft" || key == "mouthFrownRight") return available.Contains("cornerDown");
            if (key == "jawOpen") return available.Contains(preset == "惊讶" ? "vowelO" : "vowelA");
            return false;
        }

        // 初值参考两套现有表情片。缺少睁大眼睛的模型改用提眉与圆口，笑眼与闭眼合计不超过 100。
        internal static float Weight(string preset, string key, bool hasWideEyes)
        {
            bool wide = hasWideEyes;
            switch (preset)
            {
                case "眨眼": return key is "blink" or "blinkLeft" or "blinkRight" or "winkLeft" or "winkRight" ? 100 : 0;
                case "左眨眼": return key is "winkLeft" or "blinkLeft" ? 100 : 0;
                case "右眨眼": return key is "winkRight" or "blinkRight" ? 100 : 0;
                case "微笑": return key switch
                {
                    "happy" => 58, "smileEyes" => 17, "smileBrow" => 50, "smile" => 72,
                    "cornerUp" => wide ? 15 : 80, "vowelI" => wide ? 0 : 15,
                    "mouthSmileLeft" or "mouthSmileRight" => 68, "cheekSquintLeft" or "cheekSquintRight" => 22, _ => 0
                };
                case "大笑": return key switch
                {
                    "happy" => 100, "smileEyes" => wide ? 100 : 58, "blink" => wide ? 0 : 42,
                    "smileBrow" => 29, "smile" => 92, "cornerUp" => wide ? 12 : 95,
                    "vowelA" => wide ? 32 : 35, "vowelE" => wide ? 0 : 10, "jawOpen" => 43,
                    "mouthSmileLeft" or "mouthSmileRight" => 95, "eyeSquintLeft" or "eyeSquintRight" => 65,
                    "cheekSquintLeft" or "cheekSquintRight" => 55, _ => 0
                };
                case "惊讶": return key switch
                {
                    "surprised" => 95, "wide" or "eyeWideLeft" or "eyeWideRight" => 87,
                    "pupilSmall" => 19, "browUp" => 75, "browInnerUp" => 52,
                    "worried" => wide ? 0 : 52, "vowelO" => wide ? 85 : 43, "mouthNarrow" => 17,
                    "vowelA" => wide ? 0 : 10, "jawOpen" => 52, "mouthFunnel" => 38, _ => 0
                };
                case "害羞": return key switch
                {
                    "blush" => 90, "worried" => 50, "halfOpen" => 10, "smile" => 45, "cornerUp" => wide ? 14 : 38,
                    "smileEyes" => wide ? 0 : 14, "browInnerUp" => 32,
                    "mouthSmileLeft" or "mouthSmileRight" => 32, "cheekSquintLeft" or "cheekSquintRight" => 27, _ => 0
                };
                case "生气": return key switch
                {
                    "angry" => 95, "angryBrow" => 60, "serious" => wide ? 0 : 82, "sharpEyes" => 46,
                    "triangle" => 40, "vowelU" => wide ? 0 : 14, "browDownLeft" or "browDownRight" => 74,
                    "eyeSquintLeft" or "eyeSquintRight" => 33, "mouthFrownLeft" or "mouthFrownRight" => 43, _ => 0
                };
                case "委屈": return key switch
                {
                    "sad" => 78, "worried" => 72, "cornerDown" => 46, "halfOpen" => 17,
                    "vowelU" => wide ? 0 : 24, "mouthPucker" => 18, "browInnerUp" => 62,
                    "mouthFrownLeft" or "mouthFrownRight" => 58, _ => 0
                };
                default: return 0;
            }
        }
    }
}
