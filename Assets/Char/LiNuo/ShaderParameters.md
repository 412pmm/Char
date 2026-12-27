# 梨诺与阿达希尔 · Field Character 着色器参数手册

**先选角色，再选材质。** 在 Unity 的 Project 窗口打开 [梨诺的 Materials](Materials) 或 [阿达希尔的 Materials](../Ada/Materials)。选中对应的 `.mat`，在 Inspector 用英文标签找滑杆，在本文用下划线开头的属性名检索。建议复制一份材质并指派给角色副本的同名槽，再做文末练习。

梨诺的 21 个材质槽和阿达希尔的 12 个材质槽共享一个 URP Shader [Char/Field Character](Shaders/FieldCharacter.shader)。本手册覆盖它的 **95 个属性**，包括组件自动写入的隐藏项。`Surface` 选择不同算法。比如脸和衣服都能看到 `Gloss scale`，但只有衣服会把它用于高光。表中「默认」来自 ShaderLab，「梨诺」取自 [Materials](Materials) 中的材质文件，颜色按文件里的 RGBA 数值记录。动画和演示灯光可能在实例上覆盖这些值。本文对应 Unity 2022.3、URP 14、线性颜色空间。

**不同模型的槽号会变。** 下文原有表格和练习里的 M 编号均按梨诺标注。给阿达希尔调参时，先查下面的表，尤其留意 M07 与 M10。第六节汇总了 26 个扩展属性，便于把头发细节、鼻唇、球面反光与局部投影分开检查。

| 要改的部位 | 梨诺 | 阿达希尔 | 在阿达希尔上先看 |
| --- | --- | --- | --- |
| 面部 | M00 | [M00_Face](../Ada/Materials/M00_Face.mat) | SDF 主明暗、`_FaceAccent` 鼻唇、`_HairShadowColor` 皮肤上的主光发影、`_FringeCast` 发梢短影 |
| 虹膜、眼白、独立眼面高光 | M01、M03、M02 | [M01_Iris](../Ada/Materials/M01_Iris.mat)、[M02_Sclera](../Ada/Materials/M02_Sclera.mat)、[M03_IrisHL](../Ada/Materials/M03_IrisHL.mat) | 虹膜的 `_SphereGain` 控制球面反光，阿达希尔 M02 眼白用 `_FringeCast`，M03 可另调 `_EyeLight` |
| 眼影、眉睫、口内 | M04、M05、M06 | [M04_EyeShadow](../Ada/Materials/M04_EyeShadow.mat)、[M05_BrowLash](../Ada/Materials/M05_BrowLash.mat)、[M06_Mouth](../Ada/Materials/M06_Mouth.mat) | 根据新模型的眉毛 UV 岛设置 `_BrowUVRect` |
| 皮肤 | M09 | [M07_Skin](../Ada/Materials/M07_Skin.mat) | 颈部遮蔽和皮肤法线 |
| 衣装与金属件 | M10 至 M19 | [M08_Cloth1](../Ada/Materials/M08_Cloth1.mat)、[M09_Cloth2](../Ada/Materials/M09_Cloth2.mat) | `_SpecMask`、`_SphereGain`、`_Studio` |
| 头发 | M07 | [M10_Hair](../Ada/Materials/M10_Hair.mat) | 发束明暗、色阶、局部发影、窄高光 |
| 接触发影面片 | M08 | [M11_HairShadow](../Ada/Materials/M11_HairShadow.mat) | `_ContactRange`、`_BaseColor` 和 `_Opacity` |

### 梨诺材质速查

| 想调整的效果 | 材质 | Surface | 先试这些参数 |
| --- | --- | --- | --- |
| 鼻翼、脸颊的明暗分界，害羞脸红 | [M00_Face](Materials/M00_Face.mat) | 2 Face | `_SDFBias`、`_SDFFeather`、`_Blush` |
| 眼内深度、表层反光、眼白 | [M01_Iris](Materials/M01_Iris.mat) / [M02_IrisHL](Materials/M02_IrisHL.mat) / [M03_Sclera](Materials/M03_Sclera.mat) | 4 Iris / 6 Glint / 7 Sclera | 虹膜调 `_Parallax`，前两者分别调 `_EyeLight`，眼白调 `_BaseColor` |
| 眼皮投影、原模型的固定发影 | M04_EyeShadow / M08_HairShadow | 5 Ink + Contact | `_Opacity`、`_BaseColor` |
| 贴着发梢的动态短影 | M00_Face / M03_Sclera | 2 Face / 7 Sclera | `_FringeCast`、`_FringeOffsetMM`、`_FringePenumbra`、`_FringeCastTint` |
| 眉眼透过刘海的显色 | [M05_BrowLash](Materials/M05_BrowLash.mat) | 5 Ink | `_BrowReveal`、`_LashReveal`、`_BrowTop` |
| 嘴部线条 | M06_Mouth | 5 Ink | `_BaseColor` |
| 动态发丝高光、眼前发片弱透色 | [M07_Hair](Materials/M07_Hair.mat) | 3 Hair | `_BandShift`、`_BandWidth`、`_FringeFade` |
| 颈部、身体皮肤 | M09_Skin | 1 Skin | `_UnderChin`、`_Softness` |
| 衣料、金属、白缎、镂空、薄纱、丝袜 | M10 至 M19 | 0 Cloth | [M13](Materials/M13_Cloth4.mat) 调 `_Pearl`，[M17](Materials/M17_ClothAlpha.mat) 调 `_Cutoff`，[M18](Materials/M18_ClothAlpha2.mat) 调 `_Iridescence` |
| 模型原有的表情面片 | M20_Emotion | 5 Ink | `_Opacity = 0`，保留关闭。脸红由 M00 的脸部着色完成 |

## 一、先理解像素如何变成画面

1. **建立坐标。** [FieldCharacterRig.cs](Runtime/FieldCharacterRig.cs) 把头骨朝向、两眼中点和眼窗大小写到各 Renderer。[FieldSurface.hlsl](Shaders/FieldSurface.hlsl) 的 `FieldVert` 再输出世界位置、法线、切线和 UV。表情形态键改变的是几何位置，眉睫用变化后的顶点做测试。
2. **判定像素是否保留。** [FieldLighting.hlsl](Shaders/FieldLighting.hlsl) 的 `FieldFrag` 先给虹膜偏移 UV，再取底图，通过 `Coverage` 裁剪。接触影在此处直接返回。其他分区继续算底色、法线、前发局部透明度等。脸红在漫反射受光前混到底色里。
3. **计算明暗。** 主光按分区选法线明暗带、脸部 SDF 或双眼受光近似。主光阴影衰减影响明暗带与部分高光。再合入环境球谐光及遮蔽，按分区添加服装反射、头发光带、面部修饰或眼内亮弧。Glint 会重写此时的基础颜色。Face 与 Hair 在轮廓和附加灯之前乘入主光方向的局部发影色。
4. **加上边缘与侧光。** 先压暗掠射角，再加边缘光、额外灯。Face 与 Sclera 在此时乘入贴着刘海的短影，最后混雾并输出颜色和 Alpha。材质的混合状态决定屏幕上能看到多少背景。
5. **区分各绘制通道。** 上面描述的是 `FieldForward` 的像素计算。普通描边使用同一材质前向绘制前的 `FieldOutline`，眉睫复用这个通道做模板叠色。`ShadowCaster`、`DepthOnly`、`DepthNormals` 分别供投影、预深度和法线纹理使用。URP 按需要调度这些通道。启用局部发影时，另由组件调用 `FieldHairDepth` 记录主光方向的头发深度。开启短影后再用 `FieldFringeDepth` 记录相机方向的头发深度。两次均只绘制指定的头发子网格。

下表的 Range 是浮点滑杆，Toggle 和 Enum 存成 Float。2D 是贴图，Color 是 RGBA，Vector 是四分量。文中的 `saturate` 把值限制到 0 至 1，`lerp(a,b,t)` 随权重从 a 混向 b，`smoothstep(a,b,x)` 在区间两端平滑过渡。

## 二、分区、底色与通道约定

[梨诺导入器](Editor/LiNuoImport.cs) 只处理梨诺目录，用 `_D.png` 后缀识别 sRGB 图。阿达希尔采用独立的 [贴图导入配置](../../../Tools/Ada/Textures/prepare.py)，为 D、RD、RS 开启 sRGB，三张球面反光 BMP 以线性数据读取。表格中省略贴图文件名前缀和 `.png` 后缀。所有数据图按 **Default、关闭 sRGB、保留有效 Alpha** 导入。法线图由本 Shader 自行解码，导入器改成 Normal Map 可能重排通道。底色图、表情彩图和梨诺的颜色型 MatCap 采用 sRGB，Alpha 单独作数据用。贴图简称 D、N、HN、P 分别指底色、双通道法线、头发双层法线、打包参数图。

| Inspector 英文名与属性 | 类型与默认值 | 梨诺示例 | 用途与调节 |
| --- | --- | --- | --- |
| Surface `_Part` | Float，`0` | M00 `2`，M07 `3`，M13 `0` | Enum。决定当前像素走哪一套算法，按第一节前的速查表选择。换分区时一并检查贴图通道和队列，其他属性不会自动跟着换。 |
| Base RGB + authored A `_BaseMap` | 2D，`white` | M00 `face_01_D`，M07 `hair_01_D` | 一般取 RGB，A 的含义按分区变化。虹膜 A 标出亮弧，头发 A 调节眼前透色，薄纱 A 影响虹彩。M04、M08 改用线性遮罩图的 R。 |
| Tint `_BaseColor` | Color，`(1,1,1,1)` | M00 `1.012,1.086,1.1,1` | RGB 逐通道乘底色，调亮或改变色调，A 乘基础覆盖率。接触影直接使用这里的 RGB 作阴影色。 |
| Linear RG normal / HN `_DetailMap` | 2D，`gray` | M07 `hair_01_HN`，M13 `cloth_01_N` | 线性。衣服和皮肤用 RG 存切线法线 XY，Z 由着色器重建。头发 HN 的 RG 是细法线，BA 是大面法线。中性 XY 接近 (0.5,0.5)。 |
| Linear metal, spec, AO, gloss / hair P `_PackedMap` | 2D，`white` | M07 `hair_01_P`，M13 `cloth_01_P` | 线性。衣服按 RGBA 依次存金属度、非金属反射系数、AO、光滑度。梨诺头发 R 越亮越偏后发，G 越亮光带越强，B 越暗遮蔽越重，启用发束细节后 A 参与明暗与高光位置。阿达希尔的 P.r 接近零，不能按同一方式划分前后发，见第六节。 |
| Linear SDF (R+G)/2 `_FaceSDF` | 2D，`white` | M00 `female_face_03_SDF` | Face，线性。RG 平均存主光转角阈值，B 可另存平滑场，A 未用。单通道阈值图可复制到 RG 并关闭平滑 B。缺图时纯白无法画出手绘鼻影。 |
| Linear face mask (R cheek, B jaw, A nose) `_FaceMask` | 2D，`black` | M00 `female_face_03_cm_M` | Face，线性。R 调脸颊暗色，B 参与下颌遮蔽与侧面亮边，A 调鼻尖亮点，G 未用。换脸后检查局部 UV。 |
| Linear lip gloss (R) `_LipMask` | 2D，`black` | M00 `face_01_hl_M` | Face，线性。R 越白，主光下唇部亮点越明显。独立于 Face mask influence，想去掉亮点可换成黑图。 |
| Studio reflection `_MatCap` | 2D，`black` | M13 `matcap_08_D` | 梨诺 Cloth，sRGB。将视空间法线 XY 乘 0.49 再加 0.5 采样 RGB，用 Matcap weight 控制强度。反射图案与镜头相关。阿达希尔的 Cloth、Hair 和 Iris 复用此槽读取各自的球面反光图，见第六节。 |

`_BaseMap_ST` 由 Unity 依据底图的 Tiling 和 Offset 生成，类型为 float4，默认 `(1,1,0,0)`。前两项乘以模型 UV0，后两项加到结果上。改底图缩放也会移动多张数据图。脸红在这个 UV 上再做一次图集变换，MatCap 另用相机空间法线。贴图旁没有单独缩放栏的槽使用了 `NoScaleOffset`。

## 三、衣料与头发共用的表面参数

看金属扣和白缎时，先分开观察三种亮斑。主光的 GGX 镜面高光随灯位和视角变化。环境反射取反射探针及 MatCap。美术补光用视空间反射方向生成条带，补足金属直线反光和绸缎褶线。只把 `_Specular` 拉到零，后两种仍能发亮。

| Inspector 英文名与属性 | 类型与默认值 | 梨诺示例 | 用途与调节 |
| --- | --- | --- | --- |
| Normal strength `_NormalStrength` | Range(0,2)，`0.6` | M07 `0.52`，M09 `0.34`，M13 `0.68` | Cloth、Skin、Hair。缩放解码后的切线法线 XY。越大起伏越明显，过强使高光破碎。置零仍保留 HN 对光带以及 N 对虹彩的直接调制。 |
| Metallic scale `_Metallic` | Range(0,1)，`0` | M13 `0.95`，M19 `0` | Cloth。乘 P.r，越大反射越接近底色、漫反射减弱。金属度在 0.48 到 0.86 之间时，条带从织物样式过渡到较窄的硬件反光。 |
| Gloss scale `_Gloss` | Range(0,1.3)，`0.6` | M13 `1.06`，M19 `0.6` | Cloth。乘 P.a 后转换成粗糙度。推高让镜面集中、探针反射变清晰，降低可得宽而柔和的高光。 |
| Specular scale `_Specular` | Range(0,3)，`0.75` | M07 `0.83`，M13 `1.14`，M19 `0.29` | Cloth 控制主光及逐像素额外灯的 GGX 高光，Hair 控制主光发丝光带。过曝时先降低，光带位置不由它控制。 |
| AO strength `_Occlusion` | Range(0,1)，`0.65` | M07 `0.515`，M13 `0.65` | Cloth、Hair。在 1 和 P.b 之间插值。推高使暗缝更深，会压暗漫反射、额外灯和部分反射。主光 GGX 另行相加。 |
| Probe weight `_Reflection` | Range(0,2)，`0.75` | M11 `0.95`，M13 `1.32` | Cloth。提高反射探针与环境反射贡献，降低可压住强环境染色。环境本身很暗、表面粗糙或反射率低时变化较小。 |
| Matcap weight `_Studio` | Range(0,2)，`0.5` | M11 `0.75`，M13 `1.07` | Cloth。控制 MatCap 图片的亮度。升高会强化随视角移动的棚拍感，图片为空时不产生亮斑。 |
| Satin and hardware highlights `_Sheen` | Range(0,2)，`0.5` | M13 `0.65`，M16 `1.39`，M19 `0.28` | Cloth。提高条形补光，布料得到柔亮带，金属得到硬边条纹。太强会在大面积布料上出现白条。 |
| Pearlescent satin `_Pearl` | Range(0,1)，`0` | M13 `0.87`，M18 `0.5` | Cloth。额外添加冷暖褶线和边缘光，受底色蓝通道两倍后限幅的权重调制。调低可减轻白缎泛白。 |
| Iridescent veil `_Iridescence` | Range(0,1)，`0` | M18 `0.42` | Cloth。D.a 低于 0.65 的区域充分参与，0.65 到 0.91 逐渐退出。提高会增强随视角与 N.rg 变化的彩色，并使薄纱边缘更实。 |

### 算一次同一片布的响应

以下摘取等价的服装计算。P 是 `_PackedMap` 采样值，base 是已经染色的 RGB。f0 表示正视表面时的反射率。

```hlsl
float metal = P.r * _Metallic;
float rough = clamp(1 - P.a * _Gloss, 0.18, 0.95);
float3 f0 = lerp(0.04 * P.g, base, metal);
float3 diffuse = base * (1 - 0.76 * metal);
```

假设 P.r 为 0.8，P.a 为 0.7，用 M13 的 0.95 和 1.06，金属度是 0.76，粗糙度约 0.258。漫反射只剩底色的约 42%。再推高光滑度，粗糙度最低也到 0.18。若 P.r 是 0，金属度滑杆调到顶也不会把该像素变成金属。

## 四、Lighting · 明暗带、主光、侧光和轮廓

| Inspector 英文名与属性 | 类型与默认值 | 梨诺示例 | 用途与调节 |
| --- | --- | --- | --- |
| Shadow tint `_ShadeColor` | Color，`(0.68,0.68,0.8,1)` | M00 `0.795,0.697,0.705,1`，M13 `0.566,0.59,0.685,1` | 主光暗面的 RGB 乘色，A 未用。越接近白，明暗对比越小。降蓝会让暗面偏暖。接触影和 Glint 的基础色另算。 |
| Ramp center `_Threshold` | Range(-1,1)，`0.04` | M07 `0.035`，M13 `0.035` | Cloth、Skin、Hair。明暗分界中心，升高后要更朝向灯的表面才亮，暗面扩大。脸用 SDF。 |
| Ramp softness `_Softness` | Range(0.002,1)，`0.12` | M07 `0.15`，M09 `0.34`，M13 `0.22` | 同上。分界左右各留这个宽度，调低变成硬色块，升高过渡更平滑。过小容易让细法线形成噪点。 |
| Realtime shadows `_ReceiveShadow` | Range(0,1)，`0.85` | M00 `0.105`，M07 `0.47`，M13 `0.9` | 把主光的实时阴影衰减从 1 混向阴影贴图结果。越高越容易看见投影。不会改变 SDF 阈值、额外灯的阴影和角色投影开关。 |
| Light probe strength `_Ambient` | Range(0,2)，`0.85` | M00 `0.85`，M07 `0.76`，M13 `0.62` | 环境球谐光强度。脸和被遮挡的眉睫按头部正向取样，其他常规表面按法线取样。调高会抬亮暗部、压低视觉对比。 |
| Additional lights `_Fill` | Range(0,2)，`0.6` | M00 `0.16`，M07 `0.34`，M13 `0.49` | 额外灯贡献的倍率。提高可加强红蓝侧光，过大易盖住主光。接触影与眉睫的遮挡叠色通道不使用它。 |
| Rim light `_Rim` | Range(0,1)，`0.22` | M00 `0.055`，M07 `0.16`，M13 `0.12` | 掠射角亮边强度，随主光和环境色变化。头发另有大面法线亮边。增大能分开轮廓和背景，过高会有白边。 |
| Outline width at 1080p `_InkWidth` | Range(0,3)，`0` | M00 `1.53`，M07 `0.9`，M13 `1.06` | 普通反壳描边按 1080 高度标定，受视角和距离衰减。调大线变粗，0 关闭普通外壳。眉睫模板模式跳过外扩。 |
| Contour tint `_Contour` | Range(0,1)，`0.26` | M00 `0.32`，M07 `0.46`，M13 `0.29` | 压暗模型内部接近轮廓的像素，越高越暗，随后仍能叠加亮边和额外灯。它不会改变轮廓线宽度。 |

普通明暗带先用 `N·L` 与 `_Threshold ± _Softness` 比较，再乘 `0.74 + 0.26 × saturate(N·L)`，让亮面保留轻微起伏。N 是表面法线，L 指向主光。脸部换用下一节的阈值，眼白、虹膜及眼面反光按主光对头部的方向和左右位置估算受光。普通 Ink 的明暗系数固定为 0.86。

**蓝红双灯怎么排查。** 固定相机和主光，让两盏彩灯作为 Additional Lights，先分别单开，再一起开。观察靠灯一侧脸颊、头发大面和肩上硬件。把目标材质的 `_Fill` 调到 0，若色偏仍在，检查哪盏灯成了主光、环境色以及实例覆盖。若能去掉色偏，逐渐加回 `_Fill`。脸部 SDF 跟随主光。逐像素附加灯用包裹漫反射 `saturate(0.75 × N·L + 0.25)`，并为服装另算镜面。逐顶点路径只有额外漫反射，细小金属件的亮点会有差别。

## 五、Head · 脸部 SDF、皮肤与接触影

脸部明暗的目标是让鼻影、颧骨和下巴的分界沿着手绘形状移动。每个像素存一个「光从正前方转向后方时，最晚能亮到哪个角度」的阈值。光向量先投影到头部的左右和前后两根轴上。正光对应 0，侧光 0.5，背光 1。多看哪一侧由左右分量决定，另一侧采样镜像坐标 `(1-u,v)`，正中间会做很窄的平滑切换。

| Inspector 英文名与属性 | 类型与默认值 | 梨诺示例 | 用途与调节 |
| --- | --- | --- | --- |
| Soft neck occlusion `_UnderChin` | Range(0,1)，`0` | M09 `0.9` | Skin。根据眼心高度与半瞳距定位颈部暗区，增大使下巴下方更暗。若遮蔽跑到胸前，先核对 Rig 眼心与缩放。 |
| SDF smooth B channel `_SDFSmooth` | Range(0,1)，`0` | M00 `0.78` | Face。在 RG 平均值和 B 之间插值。越高越依赖平滑场。B 为空、常量或另有含义时设 0。 |
| Contact shadow mesh (mask R) `_Contact` | Float，`0` | M04 `1`，M08 `1` | Toggle。开启后前向通道使用 Tint 和底图 R 画接触影，跳过常规光照和后续细节。配合 Alpha 混合、关闭写深度。 |
| Face mask influence `_FaceDetail` | Range(0,1)，`0` | M00 `0.93` | Face。同步增强脸颊色、下颌和鼻尖的遮罩效果。降到 0 仍保留唇光、额头暗化和表情红晕。 |
| SDF offset `_SDFBias` | Range(-0.5,0.5)，`0` | M00 `-0.022` | Face。给阈值差加偏移，正值扩大亮区，负值加深并扩展阴影。每次试 0.01，注意鼻影有没有丢失。 |
| SDF feather `_SDFFeather` | Range(0.001,0.2)，`0.033` | M00 `0.054` | Face。阈值过渡的基础半宽，增大使边缘柔和，降低使鼻影清晰。单位是归一化的角度阈值差。 |
| Reverse SDF side `_FlipSDF` | Float，`0` | M00 `0` | Face，Toggle。切换原图和镜像图的左右挑选规则。先核对头部正向，再用左右斜光决定是否打开。 |

### 判断偏移方向

```hlsl
// field 是按来光方向选好的 SDF 采样值，angle 是归一化的水平角。
float threshold = lerp(0.5 * (field.r + field.g), field.b, _SDFSmooth);
float dist = threshold - angle + _SDFBias;
float width = _SDFFeather + 0.5 * fwidth(dist);
float lit = smoothstep(-width, width, dist);
```

当局部阈值是 0.54、侧光角是 0.50，偏移为 −0.04 时，dist 恰好为 0，明暗权重是 0.5。偏移改为 0，像素就更亮。宽度中 `fwidth` 估计相邻像素上的变化量，以减弱远景锯齿。来光几乎垂直时，水平投影长度从 0.18 降到 0.015，方向逐渐失去意义，权重退到均匀的 0.86。检查左右反转请用斜侧光。

### Blush · 害羞脸红如何跟着表情走

M00 从图集取带透明边缘的脸红贴图，按 Alpha 混入脸部底色。这样表情变化时，红晕依附于脸部 UV，主光、SDF 阴影和侧灯会一起影响它。M20 保持隐藏，避免又盖一张表情面片。

| Inspector 英文名与属性 | 类型与默认值 | 梨诺示例 | 用途与调节 |
| --- | --- | --- | --- |
| Blush RGBA `_BlushMap` | 2D，`black` | M00 `female_emotion_atlas_01_D` | Face，sRGB。RGB 存晕染色，A 存覆盖强度。可用图集或与脸 UV 对齐的独立 RGBA。未配图时保持两个脸红量为零，或将增益设为零。 |
| Blush UV scale XY offset ZW `_BlushUV` | Vector，`(1,1,0,0)` | M00 `0.50803246,0.44369970,-0.00370155,0.52831528` | XY 为缩放，ZW 为偏移。增大 XY 会采样图集中更宽或更高的区域。增加 Z/W 将取样窗口向右或向上移。整张独立贴图从默认值开始。 |
| Blush tint `_BlushTint` | Color，`(1,1,1,1)` | M00 `1.14,0.85,1.02,1` | RGB 乘图集中红晕的颜色，A 乘入强度。红晕偏紫时可适量降 B，过浓时降 A。 |
| Manual blush `_Blush` | Range(0,1)，`0` | M00 `0` | 手动底量，与实例动画量相加后限制在 0 到 1。提高后即使动画退到 0 仍有红晕，做纯动画时设 0。 |
| Blush gain `_BlushGain` | Range(0,2)，`1` | M00 `1` | 对手动和动画的合成值统一缩放。想降低整段峰值可调到 0.7。调得太高会让高 Alpha 区提前饱和。 |
| Animated blush `_ExpressionBlush` | Float，`0` | Rig 0 至 1 | 隐藏。由 FieldCharacterRig.blush 逐实例写入，动画应给组件的 blush 字段打关键帧。升高让红晕浮现，回到 0 保留手动量。 |

```hlsl
// 仅在 Face 且合成强度大于零时采样。
half blush = saturate(_Blush + _ExpressionBlush) * _BlushGain * _BlushTint.a;
float2 atlas = uv * _BlushUV.xy + _BlushUV.zw;
half4 cheek = SAMPLE_TEXTURE2D(_BlushMap, sampler_BlushMap, atlas);
base = lerp(base, cheek.rgb * _BlushTint.rgb, saturate(cheek.a * blush));
```

例子里把手动值设为 0.2，动画值为 0.6，增益为 1，Tint.a 为 1。图集 Alpha 为 0.5 的像素会混入 40% 的红晕颜色。手动值和动画值之和超过 1 后，继续推高动画曲线不会增强红晕。调整颜色时先在中性光下找准图集位置，确认鼻尖和眉心没有采到相邻图块，再开彩灯。

## 六、Head · 发丝、虹膜和高光

| Inspector 英文名与属性 | 类型与默认值 | 梨诺示例 | 用途与调节 |
| --- | --- | --- | --- |
| Hair crown shading `_RootShade` | Range(0,1)，`0` | M07 `1` | Hair。推高会压暗发顶和后发，并提亮靠近眼睛的前发中段。依赖眼心、半瞳距和 P.r，换角时先检查前后是否接反。 |
| Hair band width `_BandWidth` | Range(0.01,0.6)，`0.19` | M07 `0.166` | Hair。增加会同时放宽暖色宽带和偏冷的细带。过低可能在运动时闪烁，过高容易形成整片油亮。 |
| Hair band shift `_BandShift` | Range(-1,1)，`0.04` | M07 `0.006` | Hair。给发丝与半程向量点积加偏移，正负值将峰值推向相反方向。具体朝发根还是发梢取决于 UV 走向。 |
| Iris depth `_Parallax` | Range(0,0.16)，`0.045` | M01 `0.036` | Iris。增大后侧视时内层图案位移加大，0 关闭。若虹膜从眼缘滑出，缩小数值并查切线、镜像 UV 和中心。 |
| Iris sparkle `_EyeLight` | Range(0,3)，`0.86` | M01 `0.29`，M02 `0.45` | Iris 放大由 D.a 和底色构成的亮弧并压缩高亮。Glint 的基础亮度乘以 `1 + _EyeLight`，因此 0 仍能看到表层反光。 |

**光带为什么会滑动。** 光线方向和观察方向相加后归一化得到半程向量 H。把沿 UV 的 V 轴得到的副切线投影到大面法线的切平面，得到发丝方向 strand。宽带峰值靠近 `dot(strand,H) + _BandShift + 0.32 × (HN.g − 0.5) + 0.08 × (P.a − 0.5) × _StrandDetail = 0` 的位置，窄带改用原副切线与 H 的点积，另加 0.075 偏移并由 HN.r 调强度。发梢 UV 旋转了 90°，光带就容易沿错误方向跑。先验证切线和 UV，再调光带。

**虹膜为什么看起来有深度。** M01 把视线投到切线和副切线，按 `_Parallax` 沿相反方向偏移底图采样点。距离 UV 中心 `(0.5,0.5)` 约 0.28 后开始减弱，到 0.47 停止，以固定眼缘。M02 的高光仍在前层。换角时如果左右眼共用一张左右排列的图集，要先确认每只眼的局部 UV 是否围绕这个中心。

### Strand lighting · 发束、发缝与背光

阿达希尔用 [M10_Hair](../Ada/Materials/M10_Hair.mat)，梨诺用 [M07_Hair](Materials/M07_Hair.mat)。两者都能调整光带宽度、偏移和眼前透色。梨诺原来的 HN 与 P 已能区分大束和细丝。阿达希尔的 P.r 几乎全黑，单靠它分不出前后发，因此还要看 ST、发线图和刘海遮罩。

| Inspector 标签与属性 | 类型、范围及默认值 | 生效位置与调节方法 |
| --- | --- | --- |
| Preserve packed hair roots `_RootProfile` | Range(0,1)，`0` | Hair。提高后，启用发束细节时仍然保留头顶、刘海与后发的分区明暗。适用于 P.r 有明确分区的图。仅控制发根的混合路径，`_RootShade` 决定实际压暗强度。 |
| Strand shading `_StrandDetail` | Range(0,1)，`0` | Hair。0 使用原有明暗带和暖宽带、冷细带。升高会把 HN.ba 的大面法线、P.a 的纹理变化和 ST 的暗缝混入受光，并调整发顶压暗范围、亮带颜色与刘海透色。先换好图再增加。 |
| Strand occlusion ST (R) `_StrandMap` | 2D，`white` | Hair，线性 R。使用 `hair_01_ST`。暗区减弱底色、改变明暗分界，并抑制发丝高光。对照灯光转动时，ST 的纹路跟着模型走。启用条件为 `_StrandDetail > 0`。 |
| Fringe exclusion (white blocks) `_TransmissionMap` | 2D，`white` | Hair，线性 R。阿达希尔用 `hair_01_sw_M`。黑色允许眼前透色范围扩展，白色保留原 D.a 和 P.r 的判定。仍受眼窗、`_FringeFade` 和 `_StrandDetail` 控制。误把白区当作开口会使侧发过透。 |
| Fine hair lines (R) `_StrandLines` | 2D，`black` | Hair，线性 R。两人均用 `hairline_03_M`。亮线位置压暗底色，并切开额前亮带。选线条顺着 UV 发丝走向的图，以免形成横向条纹。 |
| Hair line contrast `_LineDensity` | Range(0,1)，`0` | Hair。与细线图 R 相乘，调节线条对比度。它不改变纹理平铺次数。`_StrandDetail` 必须大于 0。远景有闪烁时可先减小这项。 |
| Bangs glint `_CrownBand` | Range(0,1)，`0` | Hair。单独增加额前窄亮带，位置随半程向量、头部坐标和半瞳距变化。P.g 和细线会把连续亮带打散。过高时额头前像横着一条白线。 |
| Hair highlight tint `_HairHighlight` | Color，`(1,1,1,1)` | Hair。RGB 为发丝宽窄光带和额前亮带着色。前者受 `_StrandDetail` 的混合比例影响，后者另由 `_CrownBand` 控制。先调亮度再调色，A 未使用。 |
| Hair color ramp `_HairRamp` | 2D，`white` | Hair，sRGB。两人均用 256 × 1 的 `hair_03_RD`。横轴从暗到亮，纵向采样中线，使用 RGB 给主光染色。选 Clamp 避免亮端绕回暗端。 |
| Hair ramp weight `_HairRampWeight` | Range(0,1)，`0` | Hair。0 保留原来的 `_ShadeColor` 与亮面插值。升高后在此基础上乘入更多渐变色。它能改变大块背光面的色相，不负责移动发片投影。 |
| Backlit hair tint `_HairBackTint` | Color，`(1,1,1,1)` | Hair。主光与视线方向越相反，背光面的染色越明显。白色保持原色，RGB 略降红、绿可得到偏冷的逆光色。对照正光和逆光两帧调节，防止用过重的背光色掩盖发缝。 |

**先判断是哪个因素在变暗。** 用同一台相机，让主光从正面慢慢转到侧后方。若整块暗面一直偏色，查看 `_ShadeColor` 和渐变图。若只有接近逆光时才偏色，查看 `_HairBackTint`。若是贴在 UV 上的小缝，查看 ST 与 P.b。若深色轮廓随主光越过额头或其他发束，继续检查下方的局部发影。

当前头发渐变图的横坐标按 `0.39 + 0.61 × ramp × shadow` 计算。假设主光的明暗系数为 0.5，实时阴影衰减为 0.8，横坐标就是 0.634。整张图最左端的深紫色不会直接覆盖阴影。若另换一张渐变图，应检查真正用到的横段。

#### 梨诺的实测起点

打开 [同机位对照](Renders~/Unity/HairCompare.html)。第 0 帧先看发箍下的深浅，第 48 帧再看左侧发束遮住的区域。两名角色共享算法，各自保留材质参数。

| 接收材质 | 参数与当前值 | 为什么分开调 |
| --- | --- | --- |
| M07 发根与细线 | `_StrandDetail 0.68`、`_RootProfile 0.84`、`_LineDensity 0.86` | 简化发顶的混合权重为 `0.68 × (1 − 0.84) = 0.1088`，其余约 89% 保留原有分区。这样既能增加 ST 的层次，又保留梨诺发箍下的暗部。 |
| M07 亮带 | `_CrownBand 0.32`、`_HairHighlight (1,0.936,0.805)`、`_HairRampWeight 0.085` | 暖白窄带由 P.g 和线纹切开。若出现整片泛黄，先查窄带颜色，再查 RD 是否按 sRGB 导入。 |
| M07 受光 | `_BaseColor (0.921,0.919,0.91)`、`_ShadeColor (0.658,0.545,0.533)`、`_HairBackTint (0.93,0.88,0.9)` | 先按正面光校准杏茶色，再转到侧后方，避免逆光和发影两次乘色让暗部变红。 |
| M07 发束投到发束 | `_HairShadowStrength 0.46`、`_HairShadowColor (0.792,0.65,0.605)`、偏移 1.46 mm、滤波 0.63 mm | 发丝互相投影的边缘要能分开。放大局部若出现交错细纹，先调偏移。 |
| M00 刘海投到皮肤 | `_HairShadowStrength 0.235`、`_HairShadowColor (0.85,0.65,0.59)`、偏移 1.12 mm、滤波 1 mm | 皮肤接收较浅较柔的发影。M08 接触片的 `_Opacity` 先从 0.295 降到 0.195，加入发梢短影后再降到 0.105，避免与移动投影叠得太黑。 |

### Face detail · 鼻翼轮廓与唇部反射

| Inspector 标签与属性 | 类型、范围及默认值 | 生效位置与调节方法 |
| --- | --- | --- |
| Face detail ST (RG) `_FacialMap` | 2D，`white` | Face，线性 RG。阿达希尔用 `male_face_01_ST`。R 与上方邻点之差帮助定位鼻翼，G 参与侧视鼻梁修饰。面部 D.a 限定局部鼻翼和暗纹范围。保持 `_UseAlpha` 关闭以免面部出现透明洞。 |
| Nose contour and lip mask `_FaceAccent` | Range(0,1)，`0` | Face。增强上述鼻部轮廓，同时压低 `_LipMask` 的唇光。0 保留梨诺原来的 SDF、脸颊与唇光效果。换模型时若未确认 ST 和面部 UV 对齐，先留在 0。 |

`_FaceDetail` 负责旧的 cm 贴图，`_FaceAccent` 负责新加的 ST。鼻翼过黑时先关后者，若仍然发黑，再看 SDF 分界和压在脸上的发影。

### Secondary reflection · 金属、头发与虹膜的球面反光

| Inspector 标签与属性 | 类型、范围及默认值 | 生效位置与调节方法 |
| --- | --- | --- |
| Matcap mask (A x 2) `_SpecMask` | 2D，`white` | Cloth。仅在 `_SphereGain > 0` 时读取线性 A，权重为 `saturate(A × 2)`。阿达希尔用 `Kyouko_Cloth01_SpecMask` 和 `Kyouko_Cloth02_SpecMask`。A 为 0 时挡掉该区域的 MatCap，原图 A 为 128/255 时几乎全开。白图默认全开。 |
| Secondary reflection `_SphereGain` | Range(0,2)，`0` | Cloth、Hair、Iris。增加 `_MatCap` 提供的反射。衣料看附加遮罩，头发看大面法线、P.g 和 ST，虹膜将视差后的眼睛 UV 与视空间法线坐标混合。0 关闭这条附加反射，衣料原有 `_Studio` 路径仍可单独工作。 |

阿达希尔的衣装、头发、虹膜分别使用 `Kyouko_Metal_Sphere.bmp`、`Kyouko_Hair_Sphere.bmp` 和 `Kyouko_Eye_Sphere.bmp`。三张图在本工程作为反光强度数据，以线性方式读取。梨诺的 `matcap_08_D` 按 sRGB 颜色图读取。替换时先看导入设置，再调强度。

**做一次可区分来源的测试。** 在阿达希尔 M08 服装材质中先关 `_Studio`，只调 `_SphereGain`，看水晶与金属扣的反光。再将 `_Studio` 恢复，保持 `_SphereGain` 大于 0，比较白遮罩与原遮罩。两条 MatCap 路径都会乘遮罩，反射探针仍由 `_Reflection` 控制。把 `_SphereGain` 切回 0 时遮罩也会停用，因此原有棚拍反射可能重新出现在布面。

### Local hair shadows · 一束头发如何给旁边的发束和额头投影

[FieldHairShadow.cs](Runtime/FieldHairShadow.cs) 在渲染前从主光方向记录头发的最近深度。同一组件还负责下一小节的发梢短影。所需组件和接收位置要同时满足下列条件。

1. 把组件放在带有 `FieldCharacterRig` 的角色根节点。将头发所在 Renderer 赋给 `source`，在 `slots` 里填这个 Renderer 的头发子网格序号，阿达希尔是 10，梨诺是 7。换模型要重新检查序号。
2. 选择方向光作为 `key`，留空时使用场景 Sun。把脸部、眼白与头发所在的 Renderer 放进 Rig 的 `targets`。检查头骨与 `centerOffset`，保证投影范围覆盖刘海和额头。
3. 分别在 Hair 和 Face 上调整接收参数。发丝互相遮挡可试冷灰，皮肤上的发影可试暖灰。Face 只在额头与眼眶附近接收，逆光时渐弱。单改发片的投影颜色不会同步改变脸上的阴影色。

| Inspector 标签与属性 | 类型、范围及默认值 | 生效位置与调节方法 |
| --- | --- | --- |
| Hair cast tint `_HairShadowColor` | Color，`(0.62,0.65,0.74,1)` | Hair、Face。RGB 乘入接收面的现有颜色，A 未用。白色不压暗，值越低投影越深。选择接收面的材质来改色。 |
| Local hair shadow `_HairShadowStrength` | Range(0,1)，`0` | Hair、Face。控制主光方向局部发影的强度，0 跳过接收计算。它与 URP 场景阴影的 `_ReceiveShadow` 分开工作。设为 0 仍可单独看到 `_FringeCast` 控制的短影。 |
| Hair depth bias in mm `_HairBias` | Range(0,6)，`1.5` | Hair、Face。按模型毫米调节深度比较容差。细发束上有自遮挡条纹时小幅加大，影子离开发根或消失时减小。斜面还会额外考虑坡度。 |
| Hair filter radius in mm `_HairSoftness` | Range(0.1,3)，`0.68` | Hair、Face。控制局部 3 × 3 采样的半径。升高能柔化边缘，也可能抹掉细束间的小缝。最小半径受深度图纹素尺寸限制。 |
| Contact R low high (zero keeps R) `_ContactRange` | Vector，`(0,0,0,0)` | 只在 `_Contact` 开启的独立接触影面片生效。Y 大于 X 时用 `smoothstep(X,Y,R)` 重映射遮罩，其他情况保留原 R。Z、W 未用。可调阿达希尔 M11 的窄灰阶发影，避免整块色深一致。 |
| Local hair depth `_HairDepthMap` | 2D，`white` | 隐藏。组件按实例写入线性深度图，每个像素保留主光方向最近的发片。由组件管理，无需给材质手动指定。无有效深度图时局部发影停用。 |

**用像素密度估算细节上限。** 若投影宽度 `span` 为 0.42 米，分辨率 `resolution` 为 1024，角色比例为 1 时，每个纹素覆盖约 0.41 毫米。小于一纹素的发缝很难稳定保留。优先保证投影范围覆盖头顶、刘海和额头，长马尾远端继续使用场景阴影。接收点靠近投影盒的任一面时会逐渐退出局部阴影，过渡范围是盒宽的 0.5% 至 6.7%。盲目减小 `_HairSoftness` 不能恢复已丢失的几何细节。

### Fringe shadow on face · 让刘海下的短影贴住发梢

**为什么再画一张深度图？** 主光从侧面照来时，离额头较远的发束会把影子投到另一侧，发梢下方反而可能很亮。参考图中的浅色窄影仍紧贴可见的刘海轮廓。为保留这种层次，主光图继续负责符合光向的长影，第二张图从相机朝头部看，记录当前轮廓附近最近的发片。这样既能随光转动，又能让发尖压住皮肤的感觉保持稳定。这一层是依赖视角的美术近似。

| Inspector 标签与属性 | 类型、范围及默认值 | 生效位置与调节方法 |
| --- | --- | --- |
| Fringe contact strength `_FringeCast` | Range(0,1)，`0` | Face、Sclera。分别调皮肤和眼白。0 关闭当前材质的短影。眼白先从脸部强度的一半开始，避免压住眼神。 |
| Fringe offset in mm `_FringeOffsetMM` | Range(0,8)，`3` | 用模型毫米缩放采样偏移。发梢下看不到影边时略增，影子与刘海脱节时减小。投影方向和透视会影响最终宽度。 |
| Fringe edge softness `_FringePenumbra` | Range(0,1)，`0.55` | 控制深度比较之后的滤波范围，0 到 1 对应半径 1 到 2 个纹素。增加可减少转头时的碎边，过高会模糊发缝。 |
| Fringe contact tint `_FringeCastTint` | Color，`(0.75,0.60,0.57,1)` | 短影对受光颜色的 RGB 乘数，A 未用。白色保持原样，小幅降低绿、蓝通道可让浅肤色偏暖。 |
| Fringe depth `_FringeDepthMap` | 2D，`white` | 隐藏。组件按相机写入发片深度，透视与正交相机均可用。材质无需手工绑定。 |

**读懂 [FieldLighting.hlsl](Shaders/FieldLighting.hlsl) 的 `FringeContact`。**

1. 沿头部上方、指向主光的方向和脸颊外侧加权偏移采样点，权重依次为 0.58、0.61、最多 0.26。相当于在额头某点向上寻找发片，皮肤上的影子就出现在发梢下方。转光会改变横向偏移。
2. 用接收点深度减去发片深度。间距在 0.35 至 1.55 mm 时逐渐生效，73 至 126 mm 时逐渐淡出，减少远处发束跨脸投影。对周围 4 × 4 个纹素逐个判断遮挡，再按亚像素位置加权，避免发丝边缘的深度与空白背景先混在一起。
3. 以眼睛中心为高度零点、半眼距为单位，从 −0.26 往下逐步减弱，到 −0.92 消失。背光时保留最低 58% 的朝向权重。轮廓光和附加灯算完后，短影权重再乘 `1 − 0.55 × 主光局部发影`，减轻两层投影重叠的黑边。最后混雾。

**两名角色的起点。** 表中 RGB 取自各自材质。两行眼白的强度都小于皮肤。虹膜、眼面高光和眉睫不接收这一层。调整发片透色用 `_FringeFade`，调整眉睫显色见第七节。

| 角色与接收面 | `_FringeCast` | `_FringeOffsetMM` | `_FringePenumbra` | `_FringeCastTint` RGB |
| --- | --- | --- | --- | --- |
| 梨诺 [M00 脸](Materials/M00_Face.mat) | 0.68 | 3.53 | 0.80 | (0.78,0.593,0.53) |
| 梨诺 [M03 眼白](Materials/M03_Sclera.mat) | 0.38 | 3.40 | 0.82 | (0.77,0.65,0.615) |
| 阿达希尔 [M00 脸](../Ada/Materials/M00_Face.mat) | 0.72 | 4.40 | 0.75 | (0.79,0.735,0.70) |
| 阿达希尔 [M02 眼白](../Ada/Materials/M02_Sclera.mat) | 0.44 | 4.18 | 0.77 | (0.78,0.71,0.68) |

**调参时先拆开三层发影。**

1. 暂时关掉原模型发影面片的 `_Opacity`，再将脸和眼白的 `_FringeCast` 置零。只改脸上的 `_HairShadowStrength`，转动主光，找到能读清发束轮廓又不盖住脸部 SDF 的深浅。梨诺用 0.235，阿达希尔用 0.325。
2. 恢复脸的 `_FringeCast`。固定斜侧机位，先调偏移让浅影接住每撮发尖，再缓慢转头调柔度。最后分别检查正光与逆光，调整短影颜色和强度。若暗线延伸到鼻翼，先核对 Rig 的双眼中心和半眼距。
3. 恢复眼白的短影，检查眨眼、抬眉时眼角的亮度。最后补回梨诺 M08 的 `_Opacity` 0.105 或阿达希尔 M11 的 0.134。单独切换脸的 `_ReceiveShadow` 可识别 URP 场景投影，期间保持 SDF 参数不变。

**复拍和比较。** Unity 菜单 `Tools → LiNuo → Compare shadows on face` 或 `Tools → Ada → Compare shadows on face` 分别生成四组图，编辑模式下从项目根目录运行 `Tools/LiNuo/RequestPreview.ps1 -Motion FaceShadows` 可同时复拍两人。先看 [梨诺斜侧](Renders~/Unity/LiNuo-Shadow-Angle.png) 和 [阿达希尔斜侧](../Ada/Renders~/Unity/Ada-Shadow-Angle.png)。同图左侧重建旧设置，关闭脸与眼白短影，梨诺和阿达希尔脸部的主光发影强度分别回到 0.335 和 0.50，固定发影不透明度分别回到 0.195 和 0.225。右侧使用当前材质，同一对内发型、光照、相机与姿势一致。要单独验证短影，按上面的步骤只改 `_FringeCast`。

**换角色与开销。** 在换角窗口勾选「局部发影（场景 Sun）」后，脸与眼白的短影强度分别从 0.52 和 0.30 开始，偏移 3.5 mm。短影图覆盖主光图边长的 82%，分辨率取主光图的 1.5 倍，最高 2048。默认角色比例下，头部中心附近每纹素约覆盖 `420 × 0.82 ÷ 1536 ≈ 0.224 mm`。所有接收材质的 `_FringeCast` 都置零可跳过第二次绘制。禁用 `FieldHairShadow` 会同时停用两张动态发影图，独立接触影面片仍在。

## 七、Fringe and brows · 为什么眉毛能透过刘海

**刘海透色和眉睫显色可以分开调。** 前者露出原本在后方的皮肤、眼白和虹膜，后者只沿眉毛和睫毛的实际几何叠入线色。要保留发片的厚度，先在 M07 关掉透色，让 M05 的眉弓和眼尾清晰，再少量加回前者。

| 先后关系 | 实际发生的事 | 可以观察到什么 |
| --- | --- | --- |
| 脸、眼睛和接触影先画 | M00 至 M04、M06、M08 等先提供底色和局部阴影 | 眼白和虹膜在发片后面有颜色可透出 |
| M07，队列 2501 | 前向通道做 Alpha 混合，同时写深度，在通过测试的发片像素置模板位 8 | 眼窗内少量露出底色，发片仍能挡住正常的眉睫绘制 |
| M05，队列 2510，FieldOutline | 用眉睫本身的顶点，只把深度测试向相机拉近有限距离。模板相等、深度通过且显色量足够时混入线色，清除对应模板位。这个通道不开深度写入 | 屏幕上眉睫轮廓保持原位，同一发片像素只混入一次 |
| M05，FieldForward | 用真实深度照常绘制未被挡住的线条 | 露在外面的眉毛保留完整线色 |

| Inspector 英文名与属性 | 类型与默认值 | 梨诺示例 | 用途与调节 |
| --- | --- | --- | --- |
| Bangs over iris (base transmission) `_FringeFade` | Range(0,1)，`0.12` | M07 `0.115` | M07 的眼前发片透色上限。越高越能看见眼白和皮肤，过高会出现一片透明洞。M07 基础覆盖率为 1，单层最强处仍保留约 88.5% 的发色。 |
| Brow under bangs `_BrowReveal` | Range(0,1)，`0.36` | M05 `0.35` | M05 眉毛在头发上的叠色权重。升高使遮挡段更接近眉毛本色，降低使其隐入发色。露出刘海的部分照常绘制。 |
| Eyeliner under bangs `_LashReveal` | Range(0,1)，`0.14` | M05 `0.135` | M05 睫毛及眼线的叠色权重。靠上眼皮部分最高再乘 1.55。外眼角显得像贴在头发上时降低。 |
| Brow UV min XY max ZW (zero uses height) `_BrowUVRect` | Vector，`(0,0,0,0)` | M05 `0.973,0.084,0.985,0.29` | M05 的眉毛 UV 岛边界，采用底图缩放和偏移之后的坐标。按最小 U、最小 V、最大 U、最大 V 排列。两轴上界均大于下界时启用，矩形外按睫毛处理。范围过大易误收眼线。 |
| Brow reach in eye radii `_BrowTop` | Range(0.6,2)，`1.28` | M05 `1.32` | 眼窗纵半径的倍数。上缘在该值减 0.21 到加 0.11 之间渐隐。抬眉时被削平可调大，过高会延伸至额头。 |
| Outer lash reach in eye radii `_LashReach` | Range(0.5,1.8)，`1.16` | M05 `1.19` | 眼窗横半径的倍数。左右边缘在该值减 0.28 到加 0.10 之间渐隐。调大可留住外眼角，也会放宽眉毛范围。 |
| Max hair gap in half eye spacings `_InkReach` | Range(0.1,2.5)，`1.62` | M05 `1.62` | 允许跨过的遮挡间距，以半瞳距计。调小可减少穿过无关几何，调大可穿过更厚的刘海。过大容易跨角色串色。 |
| Face angle cutoff (cos) `_SideLimit` | Range(0,0.95)，`0.42` | M05 `0.49`，M07 `0.42` | 视线与头部正向点积的下限，增大让效果在转头时更早消失。M05 从下限至下限加 0.39（最大 1）淡入，M07 从下限到 1 淡入。两者分开调。 |

### 看懂三种窗口

- **发片窗口**用 `EyeVisibility` 沿视线把发片投回双眼平面，椭圆中心比眼心高 0.26 个眼窗纵半径。半径从 0.56 到 1.20 渐隐。发片在眼平面后方、位于后发区域或头转到侧面时，透色减弱。梨诺原有透色权重还乘 `saturate((1 − D.a) × 1.65) × (1 − P.r)`。在这条路径中，D.a 或 P.r 全白时，推高滑杆也看不到效果。启用 `_StrandDetail` 后会按强度混入额外开口，黑色 SW 区能扩大可透范围，白色区保持原有判定。
- **线条窗口**用 `FieldOccludedInk` 检查眉睫自己的顶点插值位置。以两眼中点为原点，左右取绝对值减半瞳距，再除以横半径得到 x，垂直距离除以纵半径得到 y。鼻侧、远眼和外缘还会衰减。梨诺用眉毛 UV 岛识别哪些线条属于眉毛，表情切换时身份保持稳定。矩形无效时才按 y 从 0.50 到 0.68 渐变为眉毛权重。无论哪种分类，仍受空间窗口限制。叠色量低于 0.001 会裁去。叠色通道按主光和头部正向的球谐光着色，正常露出的线条另受额外灯影响。
- **深度窗口**只允许穿过距离足够近的发片。梨诺以米为模型单位，比例 1 时，半瞳距 0.035 乘 1.62 约等于 0.0567 米。若发片比眉毛近 8 厘米，仅仅提高眉毛显色也无法跨过这个深度差。

### 模板和外壳状态（隐藏）

| Inspector 英文名与属性 | 类型与默认值 | 梨诺示例 | 用途与调节 |
| --- | --- | --- | --- |
| Hair stencil write bit `_HairWriteBit` | Float，`0` | M07 `8` | M07 前向通道的模板参考值和写掩码，只设置指定的位。0 保留原模板，8 代表十六进制 0x08。改位需同时改读取端。 |
| Eye stencil read bit `_EyeReadBit` | Float，`0` | M05 `8` | M05 设为与头发一致的值，开启眉睫分支，模板相等才混色，成功后清该位。0 切回普通描边模式。 |
| Shell cull `_InkCull` | Float，`1` | M05 `0` | FieldOutline 的剔除方式。1 为 Front，用背面做外壳。M05 用 0 即 Off，保留双面。2 为 Back。 |
| Shell bias `_InkOffset` | Float，`1` | M05 `0` | 同时作为外壳的深度斜率偏移和常量偏移。普通外壳默认 1，M05 设 0，眉睫靠 InkReach 控制深度。数值过大可能让线条断开。 |

模板缓冲需有空闲的 `0x08` 位。与别的效果共用这个位，或两个角色的脸挨得太近，均可能互相影响。该位只说明这里画过发片，不标明角色身份。眉毛若已画进脸部底图，需要先准备独立眉睫几何和对应材质槽。换角时可在 **Tools → Field Character → Create variant** 中给实际眉睫槽开启遮挡显色。

[换角工具](Editor/FieldCharacterVariant.cs) 会重置眉毛矩形为零，脸红 UV 设为整张图、染色恢复白色，未指定脸红贴图时增益为 0。若新角色也用表情图集，生成材质后要重新量取眉毛 UV 岛与红晕图块。注意眉毛矩形使用上下界，脸红向量使用缩放和偏移，二者填法不同。

## 八、Coverage · 裁剪、混合、深度

用三个问题判断一个像素是否可见。第一，像素有没有被裁掉。第二，深度与模板是否通过。第三，留下的颜色与当前背景按什么比例混合。用不透明材质的混合设置时，只改 Alpha 很容易看不出渐隐。

```hlsl
// a 是底图 Alpha。关闭 _UseAlpha 只跳过底图 A 的覆盖率用途。
half alpha = lerp(1.0h, a, _UseAlpha) * _Opacity * _BaseColor.a;
clip(alpha - max(_Cutoff, 0.0001));
```

| Inspector 英文名与属性 | 类型与默认值 | 梨诺示例 | 用途与调节 |
| --- | --- | --- | --- |
| Use base alpha `_UseAlpha` | Float，`0` | M07 `0`，M17 `1`，M18 `1` | Toggle。开启才用底图 A 算基础覆盖率。头发、虹膜要保留 A 的专用含义，通常关闭。 |
| Clip threshold `_Cutoff` | Range(0,1)，`0` | M17 `0.4`，M18 `0` | 基础覆盖率低于阈值就丢弃，升高会扩大镂空。即使填 0，实际下限仍为 0.0001，所以完全透明的 M20 会被丢弃。 |
| Opacity `_Opacity` | Range(0,1)，`1` | M04 `0.415`，M08 `0.105`，M20 `0` | 乘基础覆盖率。配合 Alpha 混合能渐隐，配合 One / Zero 则通常只在跨过裁剪阈值时发生变化。 |
| Cull `_Cull` | Float，`0` | M00 `0`，M07 `0` | Enum。0 Off 双面，1 Front 剔除正面，2 Back 剔除背面。单面发片被某个角度看穿时先查此项。描边另用 InkCull。 |
| Source blend `_SrcBlend` | Float，`1` | M00 `1`，M07 `5` | Enum。前向通道新绘制 RGB 的系数。1 为 One，5 为 SrcAlpha。调透明时要搭配目标系数。 |
| Destination blend `_DstBlend` | Float，`0` | M00 `0`，M07 `10` | Enum。前向通道背景 RGB 的系数。0 为 Zero，10 为 OneMinusSrcAlpha。5 / 10 组合即当前颜色按 Alpha 覆盖背景。 |
| Depth write `_ZWrite` | Float，`1` | M07 `1`，M18 `0` | Toggle。前向通道开启后写入深度，遮挡后方片元。关闭时仍会做深度测试，透明物体还要检查排序。 |

| 材质 | 队列 | 源 / 目标 | 写深度 | 目的 |
| --- | --- | --- | --- | --- |
| M00、M09、M19 | 2000 | One / Zero | 开 | 脸、身体、丝袜稳定遮挡后方 |
| M04 / M08 | 2012 / 2013 | SrcAlpha / OneMinusSrcAlpha | 关 | 面片按 R 遮罩淡入 |
| M17 | 2450 | One / Zero | 开 | 低于 0.4 的像素裁去，余下实心 |
| M07 | 2501 | SrcAlpha / OneMinusSrcAlpha | 开 | 眼前可透色，保留发片深度和模板 |
| M05 | 2510 | One / Zero | 开 | 这里列的是前向通道，眉睫叠色通道另有固定混合 |
| M12 / M18 | 3022 / 3028 | SrcAlpha / OneMinusSrcAlpha | 关 | 保留连续半透明过渡 |

队列由材质的 Render Queue 单独决定。切换混合因子后要核对队列和深度状态。前向通道输出的 Alpha 通道另用 One / OneMinusSrcAlpha 混合。接触影的 R、发片透色和薄纱虹彩对覆盖率的调整都在基础裁剪之后发生。

当 URP 调用 `ShadowCaster`、`DepthOnly`、`DepthNormals` 时，它们共用 `FieldDepth`。这里排除接触影，在基础裁剪后再要求 Alpha 至少为 0.5，写深度固定开启。发片局部淡化与薄纱的边缘增厚不会自动改写这个阈值。投影是否出现还受灯光、Renderer 投影选项和管线调度影响。

## 九、运行时自动写入的头部参数（隐藏）

[FieldCharacterRig](Runtime/FieldCharacterRig.cs) 在启用和 LateUpdate 时通过 MaterialPropertyBlock 把下列值写入目标 Renderer。共用同一张材质的两个角色仍能独立转头。材质文件里看到的是默认值，运行时实际值要看角色实例。动画脸红的隐藏项已列在第五节。

| Inspector 英文名与属性 | 类型与默认值 | 梨诺示例 | 用途与调节 |
| --- | --- | --- | --- |
| Head forward `_HeadForward` | Vector，`(0,0,-1,0)` | 静止时朝 −Z | XYZ 是世界空间面朝方向。影响 SDF、双眼受光、眉睫角度和刘海投影。朝向错误时先改 modelForward 并重新绑定。 |
| Head up `_HeadUp` | Vector，`(0,1,0,0)` | 静止时朝 +Y | XYZ 是世界空间头顶方向。与正向叉乘得到横轴。头发明暗、眉睫和颈部高度都以此为基准。 |
| Eye center `_EyesWS` | Vector，`(0,1.508,-0.057,0)` | 根空间 (0,1.508,−0.057) | XYZ 是双眼中点转换后的世界位置。上移会连同眼窗、头发分区和颈部暗区一起上移。变更 eyeCenter 后重新绑定。 |
| Half spacing, radius XY, scale `_EyeWindow` | Vector，`(0.035,0.034,0.029,1)` | 缩放为 1 时同默认 | X 是半瞳距，Y、Z 为横、纵半径，W 是相对缩放。增加瞳距会拉开眼窗，增大半径会放宽覆盖范围。前三项随缩放一起变化。 |

换角色时在静止绑定姿势选择头骨，填好根节点空间的 `modelForward`、`eyeCenter`、完整瞳距 `eyeSeparation` 和半径 `eyeRadius`，执行组件菜单 **Bind head in rest pose**。方向和眼心会先转换到头骨局部空间，再随动画转换回世界空间。默认工具按 Y 轴比例推算整体缩放，推荐角色根节点均匀缩放。眉毛和发片各有 Renderer 时，两者都要在 `targets` 中。若脚本也要写 MaterialPropertyBlock，先读出现有属性再写回，避免清掉头部数据。

## 十、梨诺的四组可复现练习

固定镜头、曝光和材质以外的条件。每次只改一个变量，记下变化，测试结束还原副本。

1. **把眼前发片和眉睫分开。** 正面近景将 M07 的 `_FringeFade` 置零，把 M05 的两种 Reveal 都置零。先只恢复眉毛，再恢复睫毛，最后恢复透色。慢放眨眼最低点、惊讶抬眉和害羞低头。眉尾忽然消失先查窗口边缘，眉毛移动中突然变成细睫毛的深浅先查 UV 分类，整条线都不见再查模板与深度。侧过头确认远眼先淡出。
2. **让脸红与灯光分开。** 用中性主光，保持手动脸红为 0，单独扫过 Rig 的 blush 从 0 到 1。确认两颊位置稳定、鼻翼阴影没有被整片覆盖。保持同一个值依次打开蓝灯、红灯，检查肤色会接收侧光。若退回中性后仍红，先查手动值、动画最后一帧及额外灯色。
3. **分清贴图阴影和实时阴影。** 将 M08 的 `_Opacity`、M00 和 M03 的 `_FringeCast` 置零，再将 M00 的 `_ReceiveShadow` 和 `_HairShadowStrength` 置零。绕头转主光观察 SDF 控制的主分界。只恢复 `_HairShadowStrength` 至 0.235 看主光下移动的发影。再恢复脸和眼白短影至 0.68 与 0.38、固定面片不透明度至 0.105。将 `_ReceiveShadow` 调回 0.105，在前方放一个能投影的物体，检查场景投影是否叠到脸上。固定侧光再调 `_SDFBias` 和 `_SDFFeather`，分别观察位置与软硬。
4. **区分发丝和衣料反光。** 固定灯光移动镜头，看 M07 的两道光带和 M13 的缎面条纹。把 M13 的 `_Specular`、`_Reflection`、`_Studio`、`_Sheen`、`_Pearl` 依次归零，再分别加回。若压低探针后同一条亮纹依然紧跟视角，优先检查 MatCap、条形补光与珠光。对比 M19 的低高光配置，就能看清为什么丝袜与白缎共用贴图却有不同质感。

## 变更日志

| 日期 | 关联文件 | 教学内容 |
| --- | --- | --- |
| 2026-12-27 | [FieldCharacter.shader](Shaders/FieldCharacter.shader)、[FieldSurface.hlsl](Shaders/FieldSurface.hlsl)、[FieldLighting.hlsl](Shaders/FieldLighting.hlsl)、[FieldCharacterRig.cs](Runtime/FieldCharacterRig.cs) | 按着色路径与梨诺材质整理参数，加入表情脸红、动态眉睫和蓝红侧光检查 |
| 2026-12-27 | [FieldLighting.hlsl](Shaders/FieldLighting.hlsl)、[FieldHairShadow.cs](Runtime/FieldHairShadow.cs)、[阿达希尔材质](../Ada/Materials) | 增补两名角色的材质槽对照、发束与背光、鼻唇、反光遮罩和局部发影。用 [probe.py](../../../Tools/Ada/Textures/probe.py) 复查 PMX 纹理对应关系和数据分布。 |
| 2026-12-27 | [LiNuoHair.cs](Editor/LiNuoHair.cs)、[M07_Hair.mat](Materials/M07_Hair.mat) | 梨诺接入局部发影、ST 与细线，增加发根保留权重和七组定帧。 |
| 2026-12-27 | [FaceShadowStudy.cs](Editor/FaceShadowStudy.cs)、[FieldHairShadow.cs](Runtime/FieldHairShadow.cs)、[FieldLighting.hlsl](Shaders/FieldLighting.hlsl) | 增补相机方向的发梢短影、两名角色的接收参数及同机位复拍练习。 |

更多场景和录制操作见 [梨诺项目说明](README.md)。
