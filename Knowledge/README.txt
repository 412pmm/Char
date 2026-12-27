角色渲染学习笔记 · 梨诺与阿达希尔

阅读
工程内的笔记与同步工具已整体移至 E:\UnityProject\Char\Knowledge，Obsidian 中的原有标题、目录和链接保持不变。
从「梨诺角色渲染\梨诺角色渲染.md」进入。先看“换角色先查哪些条件”，再读「发丝高光与服装材质分区.md」中的阿达希尔案例。复现实验请看「梨诺渲染迭代日志.md」。原有六篇笔记继续共用，文内短链接合并到 Obsidian 后可跳转。

合并
双击 E:\UnityProject\Char\Knowledge\ImportNotes.cmd。目标为 E:\Data\ObsidianData\ObsidianData\Notion\Unity Shader\05-案例\综合案例\梨诺角色渲染。
如只想在副本预演，请在本目录运行 python SyncNotes.py。工具使用 Python 3.9 以上版本及 PowerShell，均无需第三方包。

仅首次导入时检查 AGENTS.md、主页、两级目录与五篇原有相关文章的 SHA-256 及唯一文本锚点，具体改动见 Changes.json。
六篇新稿在临时副本执行附录 B 校验。通过后先将九个待更新文件备份到笔记库同级的 ObsidianData_LiNuo_时间.zip，再写入并复查。
首次导入时，若笔记总数、待改文件版本已变或存在同名笔记，程序停止，避免覆盖新的编辑。

已导入首版、眉睫显色版、表情动画版、阿达希尔初版、梨诺发影版或完整表情版的库可再次双击 ImportNotes.cmd，更新两位角色的面部发影原理、调色方法与对照实测。Changes.json 的 caseBaselines 列出这六版笔记的指纹文件。工具逐篇核对旧版指纹，仅将有差异且匹配已知版本的案例笔记备份到库外再更新。若遇到未识别的手工改动，程序会在写入前停止。全部一致时再次运行不会重复写入。
该工具不执行 Git 提交或上传，不复制参考图、模型或贴图到笔记库。