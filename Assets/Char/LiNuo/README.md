# 梨诺 · URP 角色渲染

## 刘海在面部的投影

打开[刘海投影对照页](../Renders~/FaceShadows.html)，拖动分界线查看同一机位的优化前后效果。可切换两位角色、放大眉眼或打开游戏参考原图。

[正面](Renders~/Unity/LiNuo-Shadow-Front.png) · [斜侧面](Renders~/Unity/LiNuo-Shadow-Angle.png) · [反向侧光](Renders~/Unity/LiNuo-Shadow-Reverse.png) · [逆光](Renders~/Unity/LiNuo-Shadow-Rim.png)

每张图左侧重建旧材质设置，右侧使用当前材质。同一张图的两侧使用相同光照和机位。先在斜侧面比较眉峰上方的发尖与眼角，再看逆光下发束交界处有没有堆成黑边。转光视频还对比发丝和高光，这四组图只切换脸部、眼白及固定发影面片的设置。

- [M00_Face](Materials/M00_Face.mat) 的 `_HairShadowStrength` 从 0.335 降到 0.235，控制随主光移动的发影。[M08_HairShadow](Materials/M08_HairShadow.mat) 的 `_Opacity` 从 0.195 降到 0.105，减轻固定面片与动态投影的叠色。
- 在脸和 [M03_Sclera](Materials/M03_Sclera.mat) 的 **Fringe shadow on face** 分别设置贴着发梢的短影。两者的 `_FringeCast` 为 0.68 和 0.38，`_FringeOffsetMM` 为 3.53 和 3.40，`_FringePenumbra` 为 0.80 和 0.82。先调偏移确定浅影宽度，再调柔度，最后调整暖棕色与强度。
- 只看新增短影的作用时，将 M00 与 M03 的 `_FringeCast` 同时置零再恢复。眉睫透色仍调 M05，眼前发片透色仍调 M07 的 `_FringeFade`。拆分三层阴影的练习见 [参数手册](ShaderParameters.md) 第六节。

用 `Tools → LiNuo → Compare shadows on face` 单独复拍梨诺。Unity 处于编辑模式时，在项目根目录运行 `Tools/LiNuo/RequestPreview.ps1 -Motion FaceShadows` 会同时更新两名角色的四组对比图。

## 头发转光对比

直接播放 [LiNuo-Hair-Compare.mp4](Renders~/Unity/LiNuo-Hair-Compare.mp4)，左为优化前，右为优化后。1920 × 1080，10 秒，30 fps。镜头、表情、补光、轮廓灯固定，主光左右摆动。每帧用同一台相机拍两次，旧材质见 [HairBaseline](Editor/HairBaseline)。新版头发也已用于两段表情片、眉眼环绕和转光演示。

在 [HairCompare.html](Renders~/Unity/HairCompare.html) 拖动分隔线。第 0、48 帧可单独关局部发影或关发丝细节。先看星形发夹下方的发束间隙，再看刘海投到额头上的细影和眉毛的显色。帧号从 0 开始，48 帧是 1.6 秒。

| Tools → LiNuo | RequestPreview.ps1 参数 | 结果 |
| --- | --- | --- |
| Compare hair lighting | `-Motion HairChecks` | 7 组同灯位前后对比，4 张单独关效果的检查图及马尾侧面 |
| Compare shadows on face | `-Motion FaceShadows` | 菜单复拍梨诺，脚本复拍两人，输出各自目录下的四张面部发影对比图 |
| Record hair comparison | `-Motion HairFilm` | 录制左右同帧对比，标签来自 [HairLabels.png](../../../Tools/LiNuo/HairLabels.png) |

## 表情与光照特写

[常规光](Renders~/Unity/LiNuo-Expressions.mp4) 和 [左蓝右红](Renders~/Unity/LiNuo-BlueRed.mp4) 使用同一套 28 秒表演，两段均采用新版发丝与头部局部投影。前 12 秒保留原有表情，后 16 秒加入左右单眼笑、两组转头、俏皮表情与口型。

直接打开 [Expressions.html](Renders~/Unity/Expressions.html) 可同步播放两段视频、定位关键帧，再拖动滑块对照眉睫显色、脸红和单灯受光。页面从同一目录读取本地素材，移动时保留整个 `Renders~/Unity` 文件夹。

在 Unity 打开 [LiNuoExpressions.unity](LiNuoExpressions.unity) 后按 Play。这个场景默认启用画面左蓝右红两盏侧灯，配有独立 Animator。场景内可调光强、颜色与方向。若要还原棚拍光，关闭 L - Blue、R - Red，打开 Fill - cool、Rim - pearl，再将 Key - warm 强度设回 1.12。原始预制体仍是中性表情。

| 关键帧，从 0 起算 | 动作 | 观察重点 |
| --- | --- | --- |
| 25、26 | 首次自然眨眼 | 眼睑闭合，虹膜和星点被遮住，眉尾随眉骨下移 |
| 74、94 | 微笑、笑弯眼 | 嘴角先抬起，再闭眼。比较两次闭眼的睫毛曲线 |
| 143 | 惊讶 | 抬眉、张口、收瞳。对照左蓝、右红及两灯同时打开 |
| 176、188 | 短促双眨 | 先撤回睁眼权重，再把闭眼权重推到 100 |
| 246、268、300 | 害羞低头、脸红、回望 | 脸红略晚于转头，重新看向镜头后逐渐消退 |
| 390、422、465 | 嘴角挑起、俏皮眨眼、反向单眼笑 | 先看刘海下的眉弓，再看随转头移动的外眼角 |
| 515、558、605 | 不悦、生气、认真 | 眉头收紧与眼皮下压分开控制。远眼一侧应随视角自然减弱 |
| 648、665、685、701 | 口型练习 | 嘴唇随元音开合，留意嘴角宽度和牙齿位置 |
| 735、773、805 | 俏皮笑、歪头、放松闭眼 | 舌形与开口有先后，闭眼后两侧星点都应被遮住 |

选择场景中最外层的 LiNuo，在 Animation 窗口编辑 [LiNuoExpressions.anim](Animation/LiNuoExpressions.anim)。本例取 40 个形态键中的 38 个，避开会将虹膜或星点收起的「恐ろしい子！」与「ハイライト消」，另有头骨和两只眼球的旋转、`FieldCharacterRig.blush` 曲线。脸红取自原 PMX 的「照れ」表情图集，直接在 M00 面部混色。用 `_BlushGain` 调动画强度，`_Blush` 加常驻红晕，`_BlushTint` 调红晕色。M20 保持关闭。

[ShaderParameters.md](ShaderParameters.md) 收录梨诺与阿达希尔共用的角色 Shader 的全部 95 个属性及用到的材质、范围、示例和调试顺序。想学实现可从工程下 `Knowledge/梨诺角色渲染/梨诺角色渲染.md` 开始。

### 重新拍摄

选择 **Tools → LiNuo → Expressions** 下的菜单，或用下面的命令逐条发起。每次复拍使用已保存的动画与材质，在临时场景重新布灯。编辑演示场景中的灯只影响该场景，要改变复拍的灯位可改 [LiNuoExpressions.cs](Editor/LiNuoExpressions.cs) 的 `RunExpressions`。已有动画、控制器与展示场景保留。

| 菜单 | RequestPreview.ps1 参数 | 输出 |
| --- | --- | --- |
| Create demo and render stills | `-Motion ExpressionDraft` | `Renders~/Unity/Expressions` 下 20 张 PNG，包含开关对照图 |
| Record studio light | `-Motion Expressions` | [LiNuo-Expressions.mp4](Renders~/Unity/LiNuo-Expressions.mp4) |
| Record blue and red | `-Motion SideLights` | [LiNuo-BlueRed.mp4](Renders~/Unity/LiNuo-BlueRed.mp4) |

两段 MP4 都由 Unity 相机以 1440 × 1080、30 fps 渲染，每段长 28 秒，采样第 0 至 839 帧，第 840 帧为回环姿势。编辑器离线连拍时，用 `BakeMesh` 按当前时刻更新几何再用原材质绘制，播放场景保持正常的 SkinnedMeshRenderer。以 25、94、143、268 帧检查控制器，分别读到眨眼 100、笑眼 100、惊讶 87.2、脸红 1。两个视频都已回读核对帧数、时间戳和关键帧。

## 阿达希尔与共用材质

同一 Shader 也用于 [阿达希尔](../Ada/README.md)。梨诺和阿达希尔均已启用局部发影，梨诺的投影来源是第 7 号头发子网格。换角窗口可勾选“局部发影（场景 Sun）”，指定发束 ST、刘海 sw_M、发色 RD 和发丝细线 M。分属多个渲染器的发片只自动选择首个，请核对投影来源和槽号。场景没有 Sun 时，可在 FieldHairShadow 上指定平行光。 组件从主光方向和相机方向各绘制一次选中的发片。若只需要主光发影，把所有接收材质的 `_FringeCast` 设为 0。禁用组件会一起关闭这两层动态发影。

## 从这里开始

在 Char 工程选择 **Tools → LiNuo → Open studio**。如果是首次检出，先等 Unity 完成资源导入。工程已包含角色预制体和展示场景。打开场景前请留意 Unity 的保存提示。

| 内容 | 入口 |
| --- | --- |
| 角色预制体 | `Assets/Char/LiNuo/LiNuo.prefab`，Unity 首次生成，保留模型原姿势 |
| 展示场景 | `Assets/Char/LiNuo/LiNuoStudio.unity`，Unity 首次生成，收臂 24°，暖主光、冷补光及后方轮廓光 |
| 实拍对照 | 用浏览器打开 `Renders~/Unity/Compare.html`。左栏引用游戏截图，中栏是中性表情修复后的初始材质，右栏是该轮抓图。保留原目录结构 |
| Unity 转光测试 | `Renders~/Unity/LiNuo-Unity.mp4`，1080 × 1080，30 fps，8 秒。相机和灯光变化，角色保持原位 |
| 只复拍九张图 | **Tools → LiNuo → Render previews** 在临时隔离场景实例化预制体，使用内置机位和灯光，覆盖同名 PNG。保留当前场景、调色前的 Before 目录及视频 |
| 在编辑器重新生成并抓图 | 先关掉展示场景，选择 **Tools → LiNuo → Build and verify**。会重建本例预制体和展示场景，生成的相机图写入 `Renders~/Unity` |
| 早期独立预检 | `Renders~/D3D11` 保留教学笔记引用的五张 PNG。用资源管理器查看，Unity 会忽略以波浪号结尾的目录 |
| 换用其他角色 | **Tools → Field Character → Create variant** |
| 原作者说明 | `Model/OriginalReadMe.txt`。模型作者茶叶味香皂，个人非商业展示和交流使用，请勿二次配布 |

Unity 2022.3.62f3，线性颜色空间。项目清单指定 URP 14.0.11，本机缓存头文件为 14.0.12。无需改动全局渲染管线。展示相机的远裁面较近，便于把主光阴影精度集中到角色身上。若把相机搬到大场景，请按场景尺寸重新调整。

## 在已打开的 Unity 中发起复拍

本工程的 `Editor/LiNuoPreviewQueue.cs` 仅在编辑器内运行。首次加入工程时，切回已开启 Auto Refresh 的 Char 编辑器，或执行一次 **Assets → Refresh**，等脚本编译结束。之后无需为每轮复拍手动刷新。

从项目根目录的 PowerShell 发起一次请求。助手可直接运行下列命令，用户不必在 Unity 里重复操作。

```powershell
& .\Tools\LiNuo\RequestPreview.ps1
```

编辑器空闲时执行一次项目资源刷新，导入待处理的更改，随后用 **Render previews** 拍摄九张静态图。它会覆盖 `Renders~/Unity` 的九张同名 PNG，保留 Before、视频、展示场景和预制体。只有接到请求时才会触发。编译、导入、播放和构建期间会等待。需要单独复拍时仍可用菜单。

脚本只接收 `Library/LiNuoPreview/request` 内的随机编号，进度写入同目录下的 `status`。同一时间处理一个请求。可加 `-NoWait` 仅提交。等待超时后可查看状态，十分钟内未被处理的请求在编辑器恢复后过期。若显示 ERROR，请先处理 Console 中的报错。

## 刘海下的眉睫

- 梨诺 M05 用 `_BrowUVRect` 指明眉毛的独立 UV 岛，闭眼后降低的眉尾仍按眉毛处理。换角色会将矩形清零，先按头部空间高度区分。若能找到独立眉岛，填入 U、V 的最小值和最大值即可切回 UV 分类。

打开 `Renders~/Unity/Compare.html`，拖动白线对照原半透和眉睫叠色，点击“只看调整后”查看完整画面。九张静帧中的 `Fringe.png` 专门检查左眉弓与外眼角。旧机位保存在 `Before/Fringe.png`。

- M07_Hair 在 2501 队列写入深度和模板位 8。眼睛贴近发尖时保留弱透色，`_FringeFade` 为 0.115。M05_BrowLash 在 2510 队列使用原位网格混合，正常露出的部分保留本色。
- M05 上的 `_BrowReveal` 和 `_LashReveal` 分别控制眉毛和睫毛的显色，本例为 0.35 和 0.135。用 `_BrowTop` 调上边界、`_LashReach` 调外眼角范围、`_SideLimit` 调侧面消退。`_InkReach` 限定允许的遮挡距离，为半瞳距的 1.62 倍，梨诺约 5.7 厘米。
- 仅混合实际眉睫网格。首个通道只沿视线调整深度比较，原位屏幕轮廓不变，不写深度。命中时清除该模板位，避免不同眉睫面重复混色。常规前向通道仍测试原深度。角度过侧或远处的遮挡会减弱或阻断叠色。
- 需要带模板缓冲的渲染目标和可用的 0x08 位。已在当前 URP Forward 的 24 位深度目标复拍。两个头部紧贴或同一个模板位被其他效果占用可能串色。换角时仅给实际眉睫槽勾选“被刘海遮挡时显色”。合并到脸部底图的眉毛需要另外提供眉睫几何。
- 视频由 Unity 编辑器生成。菜单 **Tools → LiNuo → Record brow close-up** 输出 `Fringe.mp4`，**Record lighting test** 输出 `LiNuo-Unity.mp4`。两者均为 8 秒、30 fps。PowerShell 可在复拍命令末尾加 `-Motion Eyes` 或 `-Motion Studio`。静帧复拍不会更新视频。录制时有可取消的进度条。

## 调整梨诺

- 转动 **Key - warm** 看脸颊分界和鼻影。脸部材质中 `_SDFBias` 控制阴影面积，`_SDFFeather` 控制边界宽度，`_ReceiveShadow` 调整URP 场景投影强度。SDF 以头骨为参照，顶光方向趋于垂直时，自动淡出左右判断。仅在 B 通道确实有平滑阈值场时启用 `_SDFSmooth`。
- 手动调整头骨时，保持 `FieldCharacterRig` 开启。它在动画更新后按角色写入头部坐标和眼窗，避免多个实例共用头部方向。修改模型朝向或眼心后，回绑定姿势，执行组件菜单 **Bind head in rest pose**。
- `M07_Hair` 以 2501 队列、SrcAlpha / OneMinusSrcAlpha 和深度写入绘制。眼眶周边的前发轻微降低覆盖率，眉睫通过独立几何叠色。光带由 `_BandWidth`、`_BandShift` 和 `_Specular` 控制。`_RootShade` 依据头骨坐标和半瞳距调整发顶与发梢的明暗。
- `M01_Iris` 的 `_Parallax` 调视差，`_EyeLight` 调星形及亮弧。独立的 `M02_IrisHL` 保持表层位置。`M04_EyeShadow` 和 `M08_HairShadow` 使用专用接触影网格，先于头发绘制，关闭深度写入和投影。丝袜保持不透明。`M20_Emotion` 默认隐藏。
- `_InkWidth` 控制背面外壳宽度。可按材质单独关闭。白缎 `M13` 和薄纱 `M18` 可调 `_Pearl`，薄纱低覆盖区另用 `_Iridescence`。皮肤的 `_UnderChin` 补充颈部遮蔽。
- 材质中 `_Sheen` 调整附加的条形反光，布面偏宽，金属偏窄。反射探针、MatCap 和额外灯可分别通过 `_Reflection`、`_Studio`、`_Fill` 调节。模型须有正确切线，主光和 URP 管线须启用阴影。

## 更换角色

1. 为新模型准备分开的脸、眉睫、虹膜、头发及服装材质槽，确认切线、UV 和头骨。底色 D 与发色渐变 RD 使用 sRGB。RD 关闭 mipmap，其他数据图按 Default、线性导入并保留 Alpha。局部遮罩要与新角色 UV 对齐。
2. 在换角窗口选择模型和贴图文件夹。按材质名及 `face`、`body`、`iris`、`hair`、`cloth` 等关键词匹配。多套服装贴图、表情或特殊材质需逐槽确认，必要时单独指定贴图。原模型及原贴图不会被重写。
3. 填入头骨名、根节点空间的正面向量、双眼中点和瞳距。根节点以 Y 向上，下面的距离以角色局部单位表示。梨诺正面为 −Z，眼心约 (0, 1.508, −0.057)，瞳距 0.07。眼窗大小按瞳距换算，生成后可调。
4. 选择保存位置，生成新的材质文件夹和预制体。若阴影左右反了，切换 `_FlipSDF`。若头发整体消失，检查 D 的 A、P 的 R 及眼窗位置。只有一张基础色贴图的角色需要补绘面部 SDF 和分区遮罩。

| 贴图 | 当前着色器采用的通道约定 |
| --- | --- |
| 服装 P | R 金属度，G 非金属反射强度，B AO，A 光滑度 |
| 服装及皮肤 N | RG 保存切线空间法线 XY，Z 在着色器重建 |
| 头发 HN 与 P | HN.rg 细法线、ba 大面法线。P.r 区分前后发，g 高光遮罩，b 遮蔽，a 参与发束明暗和反光位置。D.a 调节发片淡化 |
| 发束 ST、细线 M 和发色 RD | ST.r 衰减发缝反光，M.r 切开窄亮带，RD 给主光染色。梨诺没有单独的 sw_M，沿用 D.a 与 P.r |
| 面部 SDF | 左右镜像采样，阈值为 (R+G)/2。其他打包方式需转换，单通道距离场可以复制到 R 和 G |
| 脸部可选遮罩 | cm_M 的 R 调整脸颊，B 控制下颌，A 控制鼻尖。hl_M 的 R 为唇面亮点。没有对应贴图时保持为空 |
| 眼影和发影可选遮罩 | eyeshadow 和 hairshadow 的 R 提供局部渐变，仅用于独立接触影面片 |
| 虹膜 D | RGB 是图案，A 是附加亮弧遮罩。不能按透明度裁切 |

## 验证范围

已在 Unity 编辑器中对照本地游戏截图进行五轮材质调整。没有读取游戏进程。每轮以同一预制体和相机参数复拍 Studio、Portrait、SideLight、ThreeQuarter、Full、Costume、Close、Warm。最后以 Unity 相机逐帧输出并编码为 H.264，回读 240 帧。其后按用户圈出的眉弓和外眼角，新增眉眼近景、局部叠色及两种视频复拍入口。D3D11 文件夹仅供查看早期着色预检，使用不同的相机和环境采样。

展示场景采用纯色背景和三盏方向光。原游戏的环境反射、景深与后处理不包含在展示场景中。同一套 Shader 已用于阿达希尔，尚未验证其他平台。

FBX 由 Blender 后台转换并回读，对应 81,843 个三角形、846 根骨骼、21 个材质槽及 40 个顶点表情。导出和回读均校验 40 个表情默认权重为零。Unity 记录 66,977 个渲染顶点。未移植 PMX 物理和 IK 求解器。「照れ」的视觉效果由面部 Shader 重建，SDEF 按线性蒙皮处理。换角功能只依赖着色器、材质模板和绑定组件。

转换和回读脚本位于工程根目录 `Tools/LiNuo/Model`。知识笔记位于 `Knowledge/梨诺角色渲染`。在本机双击 `Knowledge/ImportNotes.cmd` 可先校验并备份，再合并至指定 Obsidian 库。源库发生冲突时工具会停止。
