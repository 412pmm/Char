# 阿达希尔 · Unity URP

在 Unity 里打开 [AdaStudio.unity](AdaStudio.unity) 查看布光与当前材质，或把 [Ada.prefab](Ada.prefab) 拖入已有 URP 场景。模型与原始说明保存在 [Model](Model)。参考图保留于 [AdaXier](AdaXier)。展示场景收拢双臂，预制体保留原始绑定姿势。

直接打开 [Compare.html](Renders~/Unity/Compare.html) 可播放 [Ada-Lighting.mp4](Renders~/Unity/Ada-Lighting.mp4)、拖动滑块看五组同机位对比，并与七张游戏截图并排查看。移动文件时保留 `AdaXier` 和 `Renders~/Unity` 的相对位置。录像由 Unity 相机生成，包含三次眨眼、轻微嘴角变化与转光。脚本只在录制时驱动这些动作，打开静态展示场景不会自动播放。

## 刘海在面部的投影

打开[刘海投影对照页](../Renders~/FaceShadows.html)，拖动分界线查看同一机位的优化前后效果。可切换两位角色、放大眉眼或打开游戏参考原图。

[正面](Renders~/Unity/Ada-Shadow-Front.png) · [斜侧面](Renders~/Unity/Ada-Shadow-Angle.png) · [反向侧光](Renders~/Unity/Ada-Shadow-Reverse.png) · [逆光](Renders~/Unity/Ada-Shadow-Rim.png)

每张图左侧重建旧材质设置，右侧使用当前材质。只比较同一张图的左右两侧，灯光和机位在组间会变化。斜侧面看细发梢下的窄影，反向侧光看较长的主光发影如何移动，逆光看眼角与眉骨能否保留层次。

在 M00 脸和 M02 眼白的 **Fringe shadow on face** 中，分别将 `_FringeCast` 设为 0.72 和 0.44，`_FringeOffsetMM` 设为 4.40 和 4.18，`_FringePenumbra` 设为 0.75 和 0.77。先让浅影跟住发尖，再转头检查柔度，最后调暖灰色和强度。为减轻叠色，M00 主光发影强度从 0.50 降到 0.325，M11 固定发影不透明度从 0.225 降到 0.134。单独验证短影时只把脸和眼白的 `_FringeCast` 置零，保留其他参数。

## 表情特写

[常规光](Renders~/Unity/Ada-Expressions.mp4) 与 [左蓝右红](Renders~/Unity/Ada-BlueRed.mp4) 的表情特写均为 18 秒、1440 × 1200、30 fps。打开 [Expressions.html](Renders~/Unity/Expressions.html) 可同步慢放、逐帧检查与跳转表情。双色版保留主光，关闭原来的补光和轮廓灯，再使用与梨诺相同的侧灯位置、颜色和强度。要亲自改动作，在 Unity 中打开 [AdaExpressions.unity](AdaExpressions.unity)，选择最外层角色，在 Animation 窗口里打开 [AdaExpressions.anim](Animation/AdaExpressions.anim)。按 Play 可循环播放。原有转光展示与静态预制体保留。

| 帧号 | 表情 | 观察部位 |
| --- | --- | --- |
| 0、25 | 平视、自然眨眼 | 眼睑闭合，长刘海处留有睫毛和眉形 |
| 69、95 | 微笑、闭眼笑 | 嘴角上扬后眼睑形状改变，笑眼 58 与自然闭眼 42 叠加 |
| 144、177 | 惊讶、歪头疑惑 | 用抬头、口型与眉形传达惊讶，随后视线先动，头部跟随 |
| 225、292 | 蹙眉、单眼笑 | 眉头收紧后放松，画面右眼闭合，另一侧保留视线 |
| 330、360 | 回望、回到起点 | 第 360 帧回到原来的中性姿势，接着向反方向转头 |
| 395、431、478 | 转头、迟疑、回望 | 检查刘海交叠处的眉毛、眼角与视线方向 |
| 503、540 | 反向单眼笑、回到平视 | 画面左眼闭合。第 540 帧与第 0 帧姿势相同，视频止于第 539 帧 |

这套 FBX 的 14 个形态键均有曲线，另驱动头骨与两只眼骨。模型没有独立的瞪眼键，惊讶时以张口、眉形与抬头为主。录制时先对同一帧采样并烘焙网格，再将网格交给可见表面和局部发影，防止发影滞后。重拍直接使用保存的动画，不覆盖手调曲线。动作初始值见 [AdaExpressionClip.cs](Editor/AdaExpressionClip.cs)，场景与采样入口见 [AdaExpressionStudio.cs](Editor/AdaExpressionStudio.cs)。

## 从哪里调

角色的 12 个材质共用梨诺的 [FieldCharacter.shader](../LiNuo/Shaders/FieldCharacter.shader)，沿用原 GUID 和文件路径。参数查阅 [ShaderParameters.md](../LiNuo/ShaderParameters.md)。展示背景使用 URP 自带的 Unlit，不参与角色光照。

| 要调的部分 | 位置 | 对照方法 |
| --- | --- | --- |
| 发束互相投影 | [M10_Hair](Materials/M10_Hair.mat) 的 Hair cast tint、Local hair shadow | 只将 M10 的 Local hair shadow 调到 0，观察头顶分缝和耳侧暗沟 |
| 主光方向的额头发影 | [M00_Face](Materials/M00_Face.mat) 的同名控制项 | 阿达希尔的皮肤影偏暖，滤波半径 1.05 mm。发束上是 0.43 mm，转动 Key 比较 |
| 贴着发梢的短影 | M00 与 [M02_Sclera](Materials/M02_Sclera.mat) 的 Fringe contact strength、Fringe offset in mm、Fringe edge softness、Fringe contact tint | 脸上先定宽度和颜色，再单调眼白。虹膜、眼面高光与眉睫不接收短影 |
| 固定接触影 | [M11_HairShadow](Materials/M11_HairShadow.mat) | 将 Opacity 调到 0 可单看动态发影。眼影是独立的 M04 |
| 细发丝、额前窄带和逆光色 | M10 的 Hair line contrast、Bangs glint、Backlit hair tint | 将逆光色设为白色排除背光染色，再转动光源看受光变化 |
| 眉毛、睫毛与虹膜 | [M05_BrowLash](Materials/M05_BrowLash.mat)、[M01_Iris](Materials/M01_Iris.mat) 和 M10 | 眉睫显色独立于发片透色。先调 Brow under bangs 和 Eyeliner under bangs，再调 Bangs over iris |
| 外套、金属和水晶 | [M08_Cloth1](Materials/M08_Cloth1.mat)、[M09_Cloth2](Materials/M09_Cloth2.mat) | Secondary reflection 控制遮罩反光。Matcap weight 控制原有球面反射，均归零时保留 GGX 与探针 |

[FieldHairShadow.cs](../LiNuo/Runtime/FieldHairShadow.cs) 读取场景 Sun 或指定的平行光。预制体默认用场景 Sun，演示场景指定 Key。禁用组件会同时关掉主光发影与发梢短影。每个实例的主光深度图默认覆盖边长 0.42 米，1024 × 1024 的 RFloat 约 4 MiB，接收时做 3 × 3 次深度比较。短影图随观察方向更新，边长覆盖主光图的 82%，默认 1536 × 1536 的 RHalf 约 4.5 MiB，脸和眼白近眼区域用 4 × 4 次深度比较。每台参与渲染的相机为两张图各画一次指定的头发子网格。将所有接收材质的 `_FringeCast` 置零可跳过第二次绘制。未以移动端为目标做帧率测试。没有支持的浮点混合格式或没有平行光时，固定接触影仍可用。

## 两套贴图怎样配合

以茶叶味香皂版为几何基准，阿达希尔的 68,688 个基础三角在杏子酱版中都有对应 UV。后者的重复高光层用着色器采样替代。两版同名的发、虹膜、脸、第一套衣料底色 RGB 一致，使用带更多 Alpha 信息的版本。以上结论可从工程根目录运行 `python Tools/Ada/Textures/probe.py` 复算，`python Tools/Ada/Textures/prepare.py --check` 检查文件及导入设置。

32 张工程贴图中 28 张已绑定。通用波形图 `hairst_01_ST`、二维高光表 `hair_15_RS`、彩色球面图 `matcap_09_D` 和 `cloth_01_ST` 作为分析原图保留。当前已用对应角色专用 ST、金属反光遮罩和球面图，不重复叠加来源不明的通道。

## 复拍

| Unity 菜单 Tools → Ada | 结果 |
| --- | --- |
| Render portraits | 复拍固定机位及逆光图，保留对照图与视频 |
| Compare hair and lighting | 复拍全部 16 张 PNG，包括关发影、关细节、反转主光、关眉睫显色、关球面反射 |
| Compare shadows on face | 仅复拍阿达希尔的四组面部发影对比，输出到 `Renders~/Unity` |
| Record lighting study | 录制 10 秒、30 fps 的转光演示 |
| Preview expressions | 抽拍 10 帧至 `Renders~/Unity/Expressions`，含第 0 与 360 帧的中性姿势对照 |
| Record expressions | 录制常规光表情片段，默认 540 帧 |
| Record blue and red | 录制画面左蓝、右红的同一段表演，默认 540 帧 |
| Rebuild prefab and studio | 从 FBX 和现有材质重新生成预制体及展示场景，会覆盖这两个文件的自定义修改 |

也可在 Unity 编辑模式运行 `Tools/LiNuo/RequestPreview.ps1`，参数 `-Motion Ada`、`-Motion AdaChecks`、`-Motion AdaFilm` 依次复拍定妆图、发丝与受光对比、转光录像。`-Motion FaceShadows` 同时复拍梨诺与阿达希尔的面部发影对比。表情检查、常规光与双色录制依次用 `-Motion AdaExpressionChecks`、`-Motion AdaExpressions` 和 `-Motion AdaBlueRed`。复拍会在临时场景使用已保存材质和 [AdaBuilder.cs](Editor/AdaBuilder.cs) 的布光，保持当前场景不变。

教学笔记在 [Knowledge](../../../Knowledge)，原来的六篇笔记保留原名。以“阿达希尔”检索新增内容，可找到 UV 验证、发束染色、接收面深度补偿与同帧实验。

## 素材范围

第一套模型附 [OriginalReadMe.txt](Model/OriginalReadMe.txt)，注明仅供 MikuMikuDance 使用和禁止商用，第二套也有限制。此工程用于本地技术测试，请在其他用途、发布或分发前向原作者确认授权。
