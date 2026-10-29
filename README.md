# AllGameIsMe

这是一个用于本地学习 *Raiders of Blackveil*、*Wayfinder* 与 *Escape from Duckov* 美术资源的 Unity 2022.3.62f3c1 工程。Unity 项目实际位于 [`AllGame/`](AllGame/README.md)；请在 Unity Hub 中打开该子目录。

*Raiders of Blackveil* 已导出原版纹理、精灵和网格，并制作场景与静态美术 prefab。*Wayfinder* 本轮只提取温格瑞夫、妮丝的基础外观与动作，以及初期 Highlands OL01 地图；中文开局场景为 [`AllGame/Assets/_WayfinderStudy/Scenes/寻路者·初期高地.unity`](AllGame/Assets/_WayfinderStudy/Scenes/寻路者·初期高地.unity)。动作与场景已在隔离 Unity 工程中静默验证，当前画面仍需与原版逐项对照，不能标记为 1:1 完成。详细资源来源、进度和限制见 [`AllGame/README.md`](AllGame/README.md)。本工程仅供 Unity Editor 查看，不打包。

*Escape from Duckov* 本轮选择性恢复初始教学关卡，不制作角色。中文场景为 [`AllGame/Assets/_DuckovStudy/Scenes/逃离鸭科夫·教学关卡.unity`](AllGame/Assets/_DuckovStudy/Scenes/逃离鸭科夫·教学关卡.unity)；原版布局与素材已在隔离 Unity 工程中静默重建，程序化光效、天气和原版镜头仍需继续对照。

*Raiders of Blackveil* 构建采用 Mono，缺少 Il2CppDumper 所需的 `GameAssembly.dll` 和 `global-metadata.dat`；程序集改用 ILSpy 反编译。原版导出资源和反编译代码仅保存在本机，未纳入 Git。

第三方资源仅供个人学习，请勿发布或分发。
