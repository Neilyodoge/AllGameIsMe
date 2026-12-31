# AllGameIsMe / 本地游戏美术学习工程

这是一个用于**本地美术研究**的 Unity 工程。当前分别研究 *Raiders of Blackveil*、*Wayfinder*、*Escape from Duckov*、*Cult of the Lamb*、*Granblue Fantasy Relink* 、*Risk of Rain 2*、*古剑奇谭三*、*极乐迪斯科*、*乐高地平线大冒险* 与 *Direland*。提取出的第三方资源与反编译代码仅用于个人学习、对照和实验；请勿将其当作自有素材发布或分发。

**复刻目标：**每个纳入范围的游戏场景都使用该游戏的原版美术资源，按参考游戏逐场景 1:1 还原布局、物件与机关、材质、烘焙光照、雾和后期、镜头、遮挡及可走区域。只有同视角画面和实际行走、碰撞对照通过，才算该场景完成；导出场景 prefab 或通过流程测试只是中间结果。视频与过场动画除外。持续规则见 `.cursor/rules/original-art-1to1.mdc`。

## 沉星之序：材质与纹理展厅

在 Unity 打开 [沉星之序·材质展厅](Assets/_SinkingStarStudy/Scenes/沉星之序·材质展厅.unity)。一个连续展区按材质合并成 560 组，收录 3,412 张原版贴图和 1,630 个可切换的材质变体。左侧看着色效果，右侧对照基础色、混合遮罩、法线及染色图。在 **工具 → 沉星之序 → 材质展厅导航** 切换或搜索；选中输入图可查看原尺寸。[展台实拍](Reconstruction/OrderOfTheSinkingStar/材质同组展台.jpg) · [颜色来源和浏览说明](Assets/_SinkingStarStudy/README.md)。

## 沉星之序：世界地图城门

打开 [沉星之序·世界地图城门.unity](Assets/_SinkingStarStudy/Scenes/沉星之序·世界地图城门.unity)，可检查原版地图的局部摆放、围栏、木桥和门符。[早期固定视角对照](Reconstruction/OrderOfTheSinkingStar/compare.jpg) · [来源及还原范围](Assets/_SinkingStarStudy/README.md)。

## 一键切换游戏渲染配置

Unity 菜单 `游戏渲染 > 打开切换窗口` 提供十个游戏的按钮；也可直接用 `游戏渲染 > 切换/...`。窗口另有“切换并打开场景”按钮。各游戏的独立 URP 管线和 Renderer 位于 `Assets/_RenderingProfiles/<游戏>/`；咩咩启示录使用内置管线与 Gamma；极乐迪斯科使用独立 URP 与 Gamma。切换时同时更新 Graphics 默认管线和全部质量档。直接打开已登记的游戏场景也会自动应用对应配置。切换游戏无需手改 Project Settings。独立配置仍需按各自原版画面对照调校。

## Direland：林间木屋（官方实机近似）

打开 [荒境·林间木屋](Assets/_DirelandStudy/Scenes/荒境·林间木屋.unity)。依据公开的木屋画面在 Unity 内重新搭建，使用自制模型与独立 RenderData，可走动、上下楼梯、开门和与旅商交谈。此项按要求制作近似版，非原版资产提取。详见 [操作与配置](Assets/_DirelandStudy/README.md)。

## 乐高地平线大冒险：序章森林与宽头兽

打开 [乐高地平线大冒险·序章森林](Assets/_LegoHorizonStudy/Scenes/乐高地平线大冒险·序章森林.unity)。原版序章第三个房间包含雪林、积木桥、水面、远景和宽头兽。Play 后按 **1 / 2 / 3** 切换动作，**Tab** 切换观察机位。独立 URP、逐砖改色、源数据和还原边界见 [关卡说明](Assets/_LegoHorizonStudy/README.md)。

## 极乐迪斯科：褴褛飞旋二楼客房与哈里

打开 [极乐迪斯科·褴褛飞旋客房.unity](Assets/_DiscoElysiumStudy/Scenes/极乐迪斯科·褴褛飞旋客房.unity)，按 Play 看哈里的原版待机。客房使用从游戏虚拟纹理恢复的四块原画、逐像素高度和室内光场；前景窗玻璃、吊扇与散落衣物按二楼布局摆放。独立渲染配置随场景切换。可查看 [Editor 预览](Reconstruction/DiscoElysium/Preview/褴褛飞旋客房.jpg) 或 [角色与来源说明](Assets/_DiscoElysiumStudy/README.md)。这是固定开局时段的场景展示，不含对话或行走，尚未做原版同镜头 1:1 对照。

## 古剑奇谭三：北洛与原版遗迹场景（2026-11-18）

打开 [古剑奇谭三·遗迹与北洛.unity](Assets/_Gujian3Study/Scenes/古剑奇谭三·遗迹与北洛.unity)。本轮恢复北洛默认原版角色、骨骼与蒙皮，以及 m02 地图的 1488 个静态实例、原 LOD、贴图、28 盏灯和 5 处 HDR 反射探针。独立渲染配置已接入“游戏渲染”工具。Play 后按住右键使用 WASD/Q/E 观察，F 看角色，Tab 看全景，Home 回到初始镜头。

北洛与遗迹的 430 个模型材质已使用[古剑三专用 Shader](Assets/_Gujian3Study/Documentation/shader-restore.md)，可查看[同镜头材质对比](Reconstruction/Gujian3/Preview/材质还原对比.jpg)。当前为原资源研究场景；角色尚未播放原版 Havok 动作，PopcornFX 和 Yebis 后期仍未完整转换，未通过原版同镜头 1:1 验收。入口、来源和具体差异见 [古剑三说明](Assets/_Gujian3Study/README.md)。后台验证，仅 Editor 查看。

## 雨中冒险2：突击队员射击训练（2026-11-08）

打开 [雨中冒险2·突击队员射击训练.unity](Assets/_RiskOfRain2Study/Scenes/雨中冒险2·突击队员射击训练.unity)，按 Play 后点击 Game 画面。使用原版突击队员、双枪、18 段动作和远方栖木地图；前方甲虫作为固定木桩，有枪口／弹道／命中特效、受击闪光、伤害数字和击倒后自动重置。WASD 移动，鼠标转向，左键连射，空格跳跃，左 Ctrl 奔跑，左 Shift 翻滚，R 重置，Esc 释放鼠标。

18 段动作完成 90 次原生 AssetBundle 与重建曲线采样对照，位置最大误差约 `2.4e-7` 米，旋转误差为 0；后台 Play 的 14 项移动、跳跃、翻滚、射击、木桩重置和遮挡检查通过。原生粒子／纹理已恢复，特效着色器为 URP 适配；未接入 Wwise 音效、完整技能、装备和多人系统。当前是可玩的 3C 射击训练，未进行原版同镜头画面 1:1 验收。入口、来源与重建说明见 [雨中冒险2说明](Assets/_RiskOfRain2Study/README.md)。

## 雨中冒险2：地图随机与三种小怪（2026-11-02）

打开 [雨中冒险2·地图随机与小怪展示.unity](Assets/_RiskOfRain2Study/Scenes/雨中冒险2·地图随机与小怪展示.unity)，或菜单 `雨中冒险2 > 打开展示场景`，按 Play。中文面板可以换布局种子、跳到桥梁／下层门观察位，以及切换甲虫、蜥蜴、小精灵的出场、移动、攻击、受击、死亡和重置。按住右键用 WASD 飞行，Q/E 升降，Shift 加速，Tab 隐藏面板。只在 Editor 查看，不打包。

选取原版 `blackbeach`（远方栖木），保留 4,706 个源物件的层级与变换，恢复 2,346 个静态渲染器、330 个碰撞体和 1,722 个 LODGroup。地图使用原版预设开关组合，包括柱体、桥梁、下层门与祭坛；桥梁的 OnEnableEvent 外部引用也已恢复。**原游戏先选择手工场景，再随机布局开关和 Director 节点布置，不是逐块拼接地形。**本展示实现开关随机，保留 737 个地面节点和 1,578 个空中节点供研究；没有实现完整 Director 刷怪与宝箱投放。

三种小怪均使用原版蒙皮和默认皮肤，提取了甲虫 19、蜥蜴 24、小精灵 8 个骨骼动画片段，共 51 个；独立 prefab 位于 `Assets/_RiskOfRain2Study/Prefabs/`，重建的展示 Animator 位于 `Generated/Animations/`。1024 个种子与原版 RNG 程序集核对通过，覆盖 64 种开关组合；51 段动画完成 459 次蒙皮采样，运行模式下 29 项状态切换检查通过。

独立 `RiskOfRain2` 渲染配置已接入切换工具，保留源灯光、贴图、法线和三向地形纹理，另有原关卡 RampFog 参数的 URP 适配。**当前交付是地图随机与动画研究场景，尚未完成原版视觉 1:1 对照。**原版分层动画混合、Root Motion／命中曲线、粒子和小精灵火焰、部分自定义材质及场景动态角色仍未恢复。来源、重建命令、具体差异见 [雨中冒险2说明](Assets/_RiskOfRain2Study/README.md)。

## 碧蓝幻想 Relink：初始甲板与弗尔卡主城

中文场景位于 `Assets/_GranblueFantasyRelinkStudy/Scenes/`：`碧蓝幻想Relink·初始甲板.unity` 与 `碧蓝幻想Relink·弗尔卡主城.unity`。主城入口为菜单 `碧蓝幻想 > 打开弗尔卡主城`；打开任意 Relink 场景都会应用独立 Relink 管线。人物使用原版模型、独立面部和骨骼动作，主城相机使用原版格兰城镇的 3.4 米距离、1.15 米目标高度和约 50° 视野。

弗尔卡的 8,653 个原版布局物件已生成保存。已修复骨骼道具碰撞、人物面部绑定、默认法线导入与主要地面/建筑材质参数，并通过后台 Play 基础检查。当前属于原版资源还原与视觉校准阶段，尚未通过 1:1 对照验收。局部光照、自定义材质、剧情居民状态、相机平滑和碰撞仍有差异。资源依据、后台重建步骤及限制见 [主城还原说明](Assets/_GranblueFantasyRelinkStudy/Documentation/主城还原说明.md)。仅 Editor 查看，不打包。

弗尔卡当前以用户对齐的 Game 镜头为准。菜单 `碧蓝幻想 > 对照 > 保存当前 Game 视角渲染` 输出 1920×1080 离屏图与镜头记录；也保留 Scene 视角截图菜单。已用 Steam 原生截图修正日照方向，接入源雾曲线、色调映射、53 组原版烘焙局部环境光、原版 BRDF 查找表和树皮／苔藓混合。头发、皮肤与护甲同步使用局部环境光，减少受光单位不一致造成的发白。自动曝光、区域补光、植被透光、居民状态与精确构图仍有差异，不能标记为 1:1 完成。

**独立调色与后处理：**菜单 `碧蓝幻想 > 调色与后处理 > 打开调色面板`，或 `游戏渲染 > 碧蓝幻想调色与后处理`。中文面板可调曝光、近远景对比度／色相／饱和度／亮度、距离过渡、Bloom 和可选暗角，并可一键关闭调色对比、恢复参数；修改自动保存。配置单独保存在 `Assets/_GranblueFantasyRelinkStudy/Rendering/弗尔卡·调色与后处理.asset`，近远景曲线来自原版 `redtown_00.ccomp.json`。旧 `弗尔卡·独立后期.asset` 继续负责雾，旧色调映射与 Bloom 已停用，避免重复叠加。固定曝光为当前镜头校准值，Bloom 使用 URP 近似，尚未恢复原版自动曝光。后台 Play、开关对比和配置保存检查见 `Logs/Granblue/folca_post_processing_validation.json`。

**原版草地：**已补入独立植被文件中的 9 种草丛、8,509 个启用实例，保留原版位置、旋转、缩放与颜色记录。草叶直接读取原始网格流，使用分批实例绘制；场景节点为 `弗尔卡·原版草地（8509 个源实例）`，9 个样本 prefab 位于 `Assets/_GranblueFantasyRelinkStudy/Prefabs/Grass/`。菜单 `碧蓝幻想 > 植被 > 恢复原版弗尔卡草地` 可重建，完整主城重建也已接入。最新对照改用用户对齐的 Scene 视角，结果图 `Logs/Granblue/草地恢复·最终.png`；本轮全程后台，未操作原版窗口。草地颜色混合和风摆尚未与原版运行时逐像素核对，整体渲染仍未达到 1:1。

## 咩咩启示录：家园与黑暗森林首领战

直接在 Editor 打开 `Assets/_CultOfTheLambStudy/Scenes/咩咩启示录·家园.unity` 或 `咩咩启示录·黑暗森林战斗.unity`；不打包。两张场景由原版层级数据和原版 Sprite 重建，圣羊、敌人与森林蠕虫首领使用提取的 Spine 动画，游戏内界面使用原版简体中文字体。原版资源来源、CAB 和 pathID 映射保存在 `Assets/_CultOfTheLambStudy/Documentation/Source/`；静默检查报告和截图位于 `Logs/CultBuild/`。

当前场景中未恢复原版材质与 Shader 的 964 个源网格渲染器暂时关闭，以免产生粉色缺材质网格；这些网格、部分动态物件与特效、原版镜头和玩法运行时行为仍需恢复及对照。Editor 静态截图与资源引用检查通过，并不代表视觉或玩法已经 1:1 完成。

## 逃离鸭科夫：教学关卡、角色与战斗

在已有 `Level_Guide_1`（level23）与 `Level_Guide_Main`（level25）上补充角色、战斗和独立渲染。本机来源是 `D:\game\steam\steamapps\common\Escape from Duckov\Duckov_Data`，版本 2.3.30；保持原地图层级和资源映射，直接 Editor 查看，不打包。

- 入口：`Assets/_DuckovStudy/Scenes/逃离鸭科夫·教学关卡.unity`，打开后按 Play。
- 操作：WASD 移动，Shift 奔跑，空格翻滚，左键射击，右键瞄准，R 换弹，1/2 切枪，E 开门或搜索倒下的守卫，回车重新开始。
- 原版玩家骨架与鸭身、脸部组件、武器、白大褂和眼镜已组装为 prefab；恢复 10 段动作资产，接入四向移动、翻滚、右臂持枪和近战动画。场景增加 5 名原教学守卫（2 持枪、2 近战、1 武装守卫）。
- 战斗按原版参数重写移动、体力、射速、伤害、弹容、换弹、散布、子弹飞行和敌人警戒；包含碰撞、寻路、受伤死亡、门交互与简化尸体补给。原剧情区域在运行时变为触发器的初始化也已恢复。
- 原地图统计仍为 1,948 个网格渲染器、27 盏灯、2,319 个碰撞体和 1 块地形；角色另在 `鸭科夫·角色与战斗` 根节点下，不混入地图数量审计。
- 独立 Deferred URP、原版早晨室内参数、20° 镜头、LUT、Bloom、ACES、调色与景深；镜头跟随角色并跟焦。`SodaSurface` 重写原材质输入，补齐 DepthNormalsOnly，使 Deferred 下的景深与遮蔽取得正确深度。使用“游戏渲染”菜单切换对应游戏配置。

重新选择性提取角色资源：先安装 `Reconstruction/Duckov/requirements.txt` 到 `Temp/DuckovWork/PythonDeps`，再运行 `python Reconstruction/Duckov/export_combat.py`。该脚本直接读取原版文件，不依赖临时 probe 数据；Unity 菜单 `鸭科夫/恢复角色、战斗与专用渲染` 生成资源并保存场景。现有地图沿用已导出的 Manifests 和 SourceData，旧 Tools 脚本本轮不恢复。来源原始数据留在被忽略的 `Art/CombatSource`，生成资产在 `Combat/`。

验证入口是运行模式下 `鸭科夫/静默验证角色与战斗（运行模式）`，会临时移动测试角色，结束后退出 Play 恢复站位。结果在 `Documentation/combat_playmode_audit.json`。资源来源、还原差异和渲染细节见 `Assets/_DuckovStudy/Documentation/combat_restore.md` 与 `render_source.md`。

**尚未通过 1:1 验收：**没有原版同镜头截图对照；MagicBlend 的持枪叠加、死亡表现和 HUD 为简化实现，未接入完整背包、任务、装备词条和原版音效。43 个原光体已接入 SodaSurface，其他材质尚未覆盖；CloudShadow、FogOfWar 和部分自定义渲染通道仍缺，HBAO 用 SSAO 近似。当前是原版资源支持的教学战斗研究版本，不代表完整游戏已复刻。

## Wayfinder 局部提取

本轮只处理 **温格瑞夫（Wingrave）、妮丝（Niss）的基础外观与全套动作，以及初期 Highlands 的 OL01 地图区域**。原版目录为 `D:\game\steam\steamapps\common\Wayfinder`；数据来自 `Atlas/Content/Paks/Atlas-WindowsNoEditor.pak` 和补丁 `Atlas-WindowsNoEditor_0_P.pak`。补丁含 219 条删除标记，现有 repak 0.2.3 读取其索引时会崩溃；`Tools/wayfinder_pak.py` 会跳过这些标记并优先使用补丁覆盖的文件。

原始 Unreal 文件保存在 `RecoveredArt/Wayfinder/Raw/`，不直接进入 Unity 的导入管线。`wayfinder_source_manifest.csv` 记录每个文件的原始 PAK 路径、来源包、大小和 SHA-256；本轮共选择性导出 6,113 个文件，约 2.47 GB。`RecoveredArt/Wayfinder/Index/character_meshes.txt`、`animations.txt`、`highlands_ol01.txt` 分别列出待转换的 11 个基础角色网格包、2,312 个角色专属与共享动作包，以及 10 个 OL01 地图子关卡包。共享动作包含原版的近战、双持、弓、移动、跳跃和受击等武器与通用动作，不扩展提取其他角色和地图。

转换脚本位于 `Tools/WayfinderExport/`、`Tools/wayfinder_usd_to_fbx.py` 和特殊动作回退脚本 `Tools/wayfinder_psa_to_fbx.py`；Unity 内容放在独立的 `Assets/_WayfinderStudy/` 中。游戏内文字使用简体中文，直接开局的 `.unity` 使用中文文件名。仅以 Unity Editor 查看，不打包。网格或动画导出成功不等于场景达到 1:1；完成前仍需对照原版运行画面、关卡层级、材质、灯光、镜头及可走区域。

### 当前 Unity 内容

- `Assets/_WayfinderStudy/Prefabs/Characters/温格瑞夫.prefab` 与 `妮丝.prefab`：分别组合 5 件和 6 件原版基础外观网格，使用同一原版动作骨架。妮丝的头盔部件默认关闭，保留在 prefab 中供查看。两名角色放在 OL01 原版 `PlayerStart_From_Skyhold` 标记的位置。
- `Assets/_WayfinderStudy/Prefabs/Maps/Highlands_OL01.prefab`：组合地形、Art、Design、Interior、Encounters、Events、Quests、Lighting 和 Collision 九个原版子关卡。`Highlands_OL01_Interior` 引用的原版 `BC_Light_ExteriorHighlands` 灯光关卡已补齐。原版地形范围内的 145,061 个植被实例保留原位置、旋转和缩放，以 199 种共享原版网格渲染，避免生成同数量的 GameObject。36 块地形使用从原版关卡提取的 65 张权重贴图和 `MI_Highland_Terrain_01` 引用的原版颜色贴图烘焙地表颜色；导入灯光强度已换算到 Unity 范围。
- 直接打开 `Assets/_WayfinderStudy/Scenes/寻路者·初期高地.unity` 在 Editor 查看；`Wayfinder Study > 原版动作浏览器` 可在 Scene 视图中筛选并预览动作。源素材、逐项映射和植被数据在 `Assets/_WayfinderStudy/Documentation/Source/`。Unity 生成报告 `editor_build_complete.json` 记录了 11 件角色网格、9 个子关卡、278 组植被和 0 个缺失的植被原型。

现有 2,127 个直接动作 FBX，其中包括补齐原版 BlendSpace 引用的两段样本。165 个原版 BlendSpace 的轴和样本位于 `blendspaces.json`；两名角色的控制器现已生成 313 棵 Unity BlendTree，链接 1,690 个样本，缺失 0 项，结果见 `Documentation/Source/blendtree_build_report.txt`。CUE4Parse 数组越界的三段特殊动作已通过 ActorX PSA 和 Blender 回退转换补齐；隔离 Unity 工程验证三段均能驱动温格瑞夫骨架，0 个错误，报告见 `Documentation/Source/psa_import_validation.json`。PSA 导入器提示角色基础骨架缺少源动作中的 53 根面部骨骼，表情精度尚未验证。Unity 内的 `Art/` 文件与 `RecoveredArt/Wayfinder/Converted*` 使用本地硬链接以节约磁盘空间，且被 `.gitignore` 排除；换机器后需要从该机器的原版 PAK 重新提取并执行 `Tools/prepare_wayfinder_unity.py`。

**当前视觉差异：**地形颜色已按原版权重与贴图恢复，来源与烘焙清单见 `Art/TerrainBaked/terrain_bake_report.json`；原版地形 Shader 的法线、湿度、雪和图层高度混合仍未完整重建。其他场景材质的分层、染色、透明，以及原版天空、后期效果、植被显示和镜头仍需对照原版运行画面修正。后台场景审阅已核对 3,450 个可见渲染器、36 块地形、11 件角色网格、145,061 个植被实例和 0 个结构错误，截图与报告在 `Logs/WayfinderAudit/`。当前场景适合在 Editor 检查资源与布局，不能标记为 1:1 完成，也还不是 Wayfinder 的可玩版。

## Raiders of Blackveil 工程与原版信息

- Unity 编辑器：`2022.3.62f3c1`；Universal Render Pipeline：`14.0.12`。
- 原版标识：`0.1.0_WIN_2026-07-14_154514_c663002b33`。
- 原版数据目录约 8.15 GB，主要内容位于 `RoB_Data/*.assets`、`*.resS` 和 `level*`。
- 该构建是 **Mono** 版：存在 `RoB_Data/Managed/Assembly-CSharp.dll`，不存在 `GameAssembly.dll` 与 `global-metadata.dat`。因此 [Il2CppDumper](https://github.com/Perfare/Il2CppDumper) 不能用于这个构建。`RecoveredCode/` 中的参考代码使用 ILSpy 9.1 从 Mono 程序集生成。

## 目录规划

```text
AllGame/
├─ Assets/_BlackveilStudy/
│  ├─ Art/
│  │  ├─ Meshes/             # 角色、敌人、场景与特效的原版导出网格
│  │  ├─ Textures/           # 原版颜色贴图、法线贴图与特效贴图
│  │  ├─ Materials/          # Unity 生成的 URP/Lit 学习材质
│  │  └─ UI/                 # 原版职业图标、面板、按钮和界面样本
│  ├─ OriginalScenes/             # 原版关卡清单、合批网格与 73 个场景 prefab
│  ├─ Prefabs/
│  │  ├─ Characters/Champions/ # 六名冠军角色的静态美术 prefab
│  │  ├─ Characters/Summons/   # Beatrice 的食人植物与莲花
│  │  ├─ Enemies/              # 敌人与 Boss
│  │  ├─ Environment/          # 场景静态物件
│  │  ├─ Props/                # 可复用道具与装饰
│  │  ├─ Traps/                # 陷阱与机关
│  │  ├─ Destructibles/        # 可破坏物件
│  │  └─ VFX/                 # 特效预制体
│  ├─ Scenes/PrefabGallery.unity
│  ├─ Scenes/RaidPrototype.unity  # 可玩的三房间单人战斗切片
│  ├─ Scenes/黑纱掠袭demo.unity   # 三生物群系单人战役
│  ├─ Scripts/Runtime/           # 玩家、敌人、投射物、镜头及房间流程
│  ├─ Editor/                     # prefab 与玩法场景生成器
│  ├─ Resources/RaidVisualCatalog.asset # 战役人物与敌人网格引用
│  └─ Documentation/import_manifest.json
├─ Tools/                      # 可重复运行的提取脚本
├─ RecoveredArt/               # 全量网格、贴图、精灵导出；不进入 Unity 导入管线
└─ RecoveredCode/              # Mono 程序集反编译参考代码；不进入 Unity 导入管线
```

工程内按游戏内容划分 `Champions / Enemies / Environment / Props / Traps / Destructibles / VFX`，共用的网格、贴图和材质放在 `Art`。游戏的 UI、Perk、装备和关卡系统名称可在 `RecoveredCode/Assembly-CSharp` 中查阅。`RecoveredArt/manifest.csv` 保留每个导出文件对应的原版资源文件和 `path_id`，避免同名素材混淆。

## 已制作的 prefab

`Assets/_BlackveilStudy/Prefabs/` 中有 8 个可放入场景的静态学习 prefab：

- `Destructibles/BarrelDestructable`
- `Traps/BarrelExplosive`、`PressurePlate`
- `Environment/PipeBarrier`、`FirepitCauldron`
- `Props/Cannon_A`、`Vase1`、`Vase2`

打开 `Assets/_BlackveilStudy/Scenes/PrefabGallery.unity` 可在同一场景查看它们。prefab 保留原版对象的缩放与旋转；材质由原版网格、颜色贴图、法线贴图和基础颜色重建为 URP/Lit。原游戏的自定义 Shader、脚本、动画、粒子效果及复杂 prefab 层级没有在这些静态样本中复原。BoxCollider 依据导入网格边界生成，碰撞形状只适合观察和简单摆放。

另有 6 个英雄、13 个敌人及 Beatrice 食人植物与莲花的静态美术 prefab，分别位于 `Prefabs/Characters/Champions/*Art.prefab`、`Prefabs/Enemies/*Art.prefab` 和 `Prefabs/Characters/Summons/*Art.prefab`。这 21 个 prefab 使用从本机构建导出的 OBJ 网格和颜色贴图，不包含原版骨骼动画或脚本。来源映射见 `Documentation/campaign_art_manifest.json`。

游戏内菜单、HUD、商店、背包与结算使用简体中文；字体来自原版 `sharedassets0.assets/2113` 的 `NotoSansSC-Regular`。直接开局场景采用用户指定的中文文件名，后续约定见 `.cursor/rules/chinese-game-presentation.mdc`。

## 单人核心玩法原型

打开 `Assets/_BlackveilStudy/Scenes/RaidPrototype.unity` 并按 Play，可体验一局三房间的俯视角战斗。每房间两波敌人，清空前两房后在三项奖励中选一项，走到北侧出口按 `F` 进入下一房；第三房击败 Boss 通关。失败或通关后按 `R` 重开。当前场景中的可见角色、敌人、地面、墙体、出口与战斗特效已接入原版导出资源；基础几何体只作为不可见的碰撞边界。

- `WASD` 或方向键移动；鼠标瞄准，按住左键或 `J` 连续三连发。
- `Shift` 或空格闪避，闪避期间短暂无敌。
- `Q` 在鼠标位置发动范围打击；`E` 在身边发动冲击波。
- 奖励界面可点选或按 `1`、`2`、`3`：生命、伤害、攻速与移速。

技能、敌人生命和波次均采用可调的原型数值。玩法结构参考 `RecoveredCode/Assembly-CSharp/` 中的攻击、闪避、技能、敌人波次、奖励与出口逻辑；该场景是供学习和验证的单人实现，不依赖原版网络、动画与服务端系统。`Prefabs/Characters/Champions/BlazePrototype.prefab` 是原型玩家 prefab。

需要重新生成时，点击 Unity 菜单 `Blackveil Study > Build Playable Solo Raid`。批处理入口为 `-executeMethod BlackveilStudy.BuildRaidPrototype.Build`。生成器将场景设为 Build Settings 的第一个场景，并在 `Documentation/raid_validation.json` 写入引用和场景验证结果。

## 三生物群系单人战役

打开 `Assets/_BlackveilStudy/Scenes/黑纱掠袭demo.unity` 并按 Play。战役按照参考代码中的配置范围，提供 **Meat Factory、Harvest Operation、Ghoulag 三个生物群系，每个 19 层，共 57 层**。从大厅选择六名英雄之一与难度，逐层清除敌人、选择奖励，并在房间北侧选择两个出口之一。路线包含普通、精英、迷你 Boss、中途 Boss、生物群系 Boss、走私商人、商店、治疗和谜题房。第 5、16 层是走私商人，第 6、17 层可选择挑战迷你 Boss 或进入普通房；商店、治疗与谜题房也有普通房分支。不同生物群系有各自的敌人组合、Boss 外形与地面危险区。

- 六名英雄使用不同的基础生命、移速、攻击节奏和 Q/E/R 技能。Shameleon 与 Angelle 的普攻是近战连击；Shameleon 从敌人背后命中有额外伤害，Angelle 的最后一击命中会少量回血。Beatrice 的 `Q` 可缠绕敌人，`E` 会放置短暂延迟绽放的护甲莲花，`R` 会召唤食人植物攻击附近敌人。
- 战斗后从三项不重复的属性或 Perk 奖励中选一项；击败敌人获得金币，商店从不重复的库存中购买装备加成。单局效果包括穿透弹、近身反伤、一次濒死复起、击杀赏金和闪避冲击，并随检查点存档。已达到上限或不适用英雄的奖励不会进入随机池。
- 三个生物群系 Boss 分别使用火区、植物增援与扇形弹幕；生命降至一半时进入更快、更强的狂暴阶段。
- 死亡和通关结算会累积传承货币；在大厅可购买永久生命、伤害和初始金币提升。
- 每次进入房间会写入离线检查点，返回大厅后可以继续；存档位于 Unity 的 `Application.persistentDataPath/BlackveilStudy`。
- `WASD` 移动，鼠标瞄准，左键或 `J` 攻击，`Shift`/空格闪避，`Q`/`E` 施放技能，`R` 施放终极技能，`F` 交互，`I` 查看背包，`Esc` 暂停。

本战役是依据已反编译逻辑和导出美术制作的**可完整通关的单人玩法版**。当前战役场景逐房加载按原版关卡文件重建的场景 prefab，原型竞技场会隐藏，玩家、敌人和出口使用原版出生点标记；六名英雄、13 类敌人、两个召唤物、弹体、危险区、敌人血条和菜单面板也引用原版导出的网格或图片。资源来源记录在 `Documentation/campaign_art_manifest.json` 与 `OriginalScenes/Manifests/catalog.json`，项目复刻标准见 `.cursor/rules/original-art-1to1.mdc`。

**当前仍未达到 1:1 的部分：**场景层级、位置、静态网格、部分原版烘焙光照、环境参数、灯光和碰撞体已批量恢复，但原版自定义 Shader Graph、后期效果、程序化烟雾、动态摆设、骨骼动画、粒子/VFX、原版门和精确的选图规则尚未全部复原；场景画面及可走区域也尚未逐关与原版同视角核对。菜单布局、音频、全部装备与 Perk、数值和技能细节同样尚未逐项对照。完成这些差异前，不应将当前版本称为原版 1:1 还原。

## 原版场景逐关恢复（进行中）

项目规则 `.cursor/rules/original-art-1to1.mdc` 要求大厅、教学及每种战斗和服务房间逐场景还原原版实际画面与可走区域。原版 `BuildSettings` 列出 74 个场景；片头过场 `level23` 按规则排除，其余 73 个场景的物件层级、局部变换、网格/材质引用、静态合批子网格范围、灯光、碰撞体、出生点和环境参数已提取到 `Assets/_BlackveilStudy/OriginalScenes/Manifests/`。`catalog.json` 保留原版资源文件与 `path_id`，记录 1,798 个可导出网格、200 张场景材质引用贴图、533 个材质和 4 个纹理数组，0 项读取失败；101 个无静态几何的网格另行标记。原始顶点数据、UV2 和 BC6H/BC7 光照压缩数据用于恢复 815 个合批网格及 396 张烘焙光照图。对应 OBJ 和 PNG 位于 `Art/OriginalScenes/`。

使用下列命令重新提取场景数据，再在 Unity 菜单执行 `Blackveil Study > Original Scenes > Build All Source Scenes`，生成 `OriginalScenes/Resources/OriginalScenes/level*.prefab`。`Build Sow Scene Sample` 只生成 `level1`，用于先检查导入器。构建报告位于 `Documentation/original_scene_build_report.json`。

场景截图审阅可运行 `Blackveil Study > Original Scenes > Audit All Views`；后台运行必须使用 `-batchmode -force-d3d11`，无图形模式生成的灰屏无效。截图与报告生成于验证工程的 `Logs/OriginalSceneAudit/`，可用 `python Tools/build_scene_audit_contact_sheets.py --audit <审阅目录> --output Assets/_BlackveilStudy/Documentation/SceneAudit` 更新总览图。

```powershell
$data = 'D:\BaiduNetdiskDownload\Raiders.of.Blackveil.Build.24202833\Raiders.of.Blackveil.Build.24202833\RoB_Data'
& 'C:\Users\admin\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe' Tools/extract_original_scenes.py --data $data --project .
```

当前 `黑纱掠袭demo.unity` 已按房间类型装载相应原版场景 prefab，并使用原版玩家、敌人和出口标记；在出口按 `F` 选左路线、按 `G` 选右路线。后台构建报告记录 73 个场景 prefab、153,977 个物件层级、56,877/57,036 个网格渲染器、1,426/1,426 盏灯和 23,355/23,355 个碰撞体；159 个无可导出网格的渲染器及一处原版网格/材质槽数量差异记录在报告中。`Documentation/original_scene_visual_audit.json` 与 `Documentation/SceneAudit/` 保存了本轮修正后的 73 个场景 D3D11 审阅数据和预览图，验证过程错误为 0。Harvest 地形不再显示红绿混合遮罩，大厅与教学区的烘焙光照有所恢复；Ghoulag 的暗部、部分装饰遮挡和动态效果仍待与原版运行画面核对。两条路线的无窗口测试走访了 114 个房间并两次通关，每个房间都核对了原版场景加载，结果见 `Documentation/campaign_play_validation.json`。**这些结果只是场景恢复和流程验证，不是 1:1 完成证明；**尚需逐场景对照原版画面、动态效果和实际游玩中的可走区域。

先运行 `python Tools/prepare_campaign_art.py --project .`，再点击 Unity 菜单 `Blackveil Study > Build Full Solo Campaign` 重新生成美术 prefab、运行时图集、原版场景美术和战役场景。提取脚本会将 30 个用于当前可玩场景的原版网格、贴图及 UI 图片复制到工程，并记录来源文件与 `path_id`。批处理入口为 `-executeMethod BlackveilStudy.BuildRaidCampaign.Build`。`Documentation/campaign_validation.json` 记录生成与引用检查结果；战役场景是 Build Settings 中唯一启用的场景。

可点击 `Blackveil Study > Run Campaign Play Mode Smoke Test` 运行无操作冒烟测试。测试分别走两条出口路线，验证存档继续、两次通关和全部 114 个房间访问，并检查英雄攻击、召唤物、护甲、单局效果、Boss 阶段及大厅/战斗镜头切换。测试现在使用每次独立的 `Logs/SmokeTestSaves/` 目录，结束后恢复此前的存档路径设置；结果持久写入 `Logs/campaign_play_validation_latest.json`，本轮通过的副本保存于 `Documentation/campaign_play_validation.json`。此测试验证流程状态，不替代人工游玩和战斗手感检查。

本轮直接在 **Unity Editor** 中查看和验收，不生成 Windows 包。打开 `Assets/_BlackveilStudy/Scenes/黑纱掠袭demo.unity`，按 Play 后选择英雄并开始新一局。旧检查点保存了旧版本移速，因此对照本轮操作修正时请使用 **新开一局**。`Builds/` 中已有的 EXE 是历史结果，不包含本轮修改。

## REA 对照：3C 与渲染修正

使用 [REA 6.8.0](https://github.com/morluto/rea) 对本机原版 Mono 程序集与修正前的 Editor 程序集进行了静态对照，再结合原版 prefab 序列化参数、Fusion 配置、材质和 Shader DXBC 核对。REA 证据保存在 `RecoveredCode/REAComparison/`；相机、控制参数及来源 ID 在 `Assets/_BlackveilStudy/Documentation/source_3c_reference.json`。这些是原版文件证据，尚不等于原游戏运行画面的逐场景对比。

- **角色与操作：**移动输入按原版绕 Y 轴旋转 45°；鼠标瞄准采用角色脚底平面；技能范围、召唤、敌人和危险区保留房间的真实坐标与高度。移速为 9，Shameleon 为 10；转向参数恢复为移动 2000、技能 3000，攻击后瞄准朝向保持 3 秒。冲刺速度为 30，按原版 64 Hz、每动画帧 2 tick、10 帧换算为 0.3125 秒；两层充能，在结束时扣除并每 4 秒恢复一层。
- **镜头：**固定俯角约 52.582°、偏航 45°，偏移 `(-27, 50.71, -27)`；按原版 Cinemachine 阻尼在 0.75 秒消除 99% 跟随偏差。战斗视野角 30°、裁剪 0.3–600；大厅视野角 28°、裁剪 20–2300。预览和运行时共用这套设置，避免镜头跟随时改变俯角。
- **渲染：**地形 `_SplatMap` 是混合遮罩，已改为采样原版四层颜色、法线和材质属性数组；修正静态合批网格 UV2 与 Renderer 光照变换重复应用；环境主材质改读原版实际使用的 `_Color`。详细来源、恢复公式和范围见 `Assets/_BlackveilStudy/Documentation/rendering_source_evidence.md`。

后台验证只运行独立的 Editor 工程。`BlackveilStudy.ValidateReaComparison.RestoreAndValidate` 刷新材质、恢复静态光照 UV、检查控制与镜头并渲染全部 73 个场景；需要 `-batchmode -force-d3d11`。菜单也可分别运行 `Blackveil Study > Validate Original Control Coordinates`、`Blackveil Study > Validation > Validate Source Camera` 和 `Blackveil Study > Original Scenes > Audit All Views`。

本轮 30 项操作断言、镜头参数及阻尼检查、73 个 GPU 场景渲染均已通过；23,006 个静态网格的 UV2 已修复，72 个 Unity 主网格资产名称映射已核对。验证记录见 `Documentation/rea_editor_validation.json`、`controls_validation.json`、`original_lightmap_uv_restore_report.json`；完整 REA 证据索引见 [rea_comparison.md](Assets/_BlackveilStudy/Documentation/rea_comparison.md)。

**剩余差异：**除下述三种小怪外，原版骨骼动画及完整技能状态机、冲刺穿缝行为、震屏与大招镜头、2 秒镜头切换混合、反射探针、角色补光、部分自定义材质、后期和动态特效尚未全部复原。场景切换关系、碰撞与同状态同视角画面仍需逐关对照，当前不能标记为 1:1 完成。

## 黑纱掠袭：三种小怪动作与行为（2026-10-30）

独立展示入口：[黑纱掠袭·小怪展示.unity](Assets/_BlackveilStudy/Scenes/黑纱掠袭·小怪展示.unity)。也可在菜单 `黑纱掠袭 > 小怪 > 打开小怪展示关卡` 打开，直接按 Play。默认在原版小型工厂中并排展示树液螨、副厨师、诅咒魔书；`1–5` 切换待机、移动、攻击、受控、死亡，`Tab` 切换三怪对战，`Backspace` 重置。对战使用布莱兹，支持 WASD、左键/J、Q/E 与空格/Shift；默认开启自动回血，可点击关闭。场景自动切换黑纱掠袭独立渲染，不读写战役存档，不需要打包。

树液螨、副厨师和诅咒魔书已从静态网格升级为原版蒙皮、27 段动作及三套 Animator，并自动接入 `黑纱掠袭demo.unity` 的战役刷怪。恢复树液螨的锁向攻击、副厨师的旋转追击、魔书的双旋转扩散弹幕，以及各自的生成、移速、命中体、收招和死亡状态。REA 对原版 NPC、能力和弹幕 CIL 的读取与 prefab 参数共同作为依据。

在 Editor 打开原启动场景并开始新一局即可查看，无需打包。可视 prefab 在 `Assets/_BlackveilStudy/Prefabs/Enemies/`，数值在 `Resources/BlackveilEnemies/`；菜单 `黑纱掠袭 > 小怪` 提供重建、骨骼验证和后台战斗测试。43 项资产检查和 26 项战斗检查通过，测试不写入正式存档。完整来源、再生成步骤与差异见 [小怪3C还原说明](Assets/_BlackveilStudy/Documentation/小怪3C还原说明.md)。原版导航、完整异常状态、角色受力及自定义特效着色仍待恢复，尚未逐帧对照原游戏，不能标记为 1:1 完成。

## 重新提取与生成

安装 Python 依赖：

```powershell
python -m pip install UnityPy
```

将下例中的游戏目录改为本机路径，然后运行：

```powershell
$data = 'D:\BaiduNetdiskDownload\Raiders.of.Blackveil.Build.24202833\Raiders.of.Blackveil.Build.24202833\RoB_Data'
python Tools/extract_blackveil_art.py --data $data --output RecoveredArt
python Tools/prepare_blackveil_prefabs.py --data $data --project .
```

最后用 Unity 打开工程并点击 `Blackveil Study > Rebuild Prefabs And Gallery`。批处理调用也可使用 `-executeMethod BlackveilStudy.BuildStudyPrefabs.Rebuild`。脚本会更新材质、prefab 和预览场景，并在 `Assets/_BlackveilStudy/Documentation/validation_result.json` 写入验证结果。

Mono 代码参考文件可用 ILSpy CLI 重新生成：

```powershell
dotnet tool install ilspycmd --tool-path Temp/ILSpy --version 9.1.0.7988
$managed = Join-Path $data 'Managed'
& Temp/ILSpy/ilspycmd.exe -p -o RecoveredCode/Assembly-CSharp -r $managed --disable-updatecheck (Join-Path $managed 'Assembly-CSharp.dll')
& Temp/ILSpy/ilspycmd.exe -p -o RecoveredCode/Assembly-CSharp-firstpass -r $managed --disable-updatecheck (Join-Path $managed 'Assembly-CSharp-firstpass.dll')
```

`RecoveredArt/summary.json` 记录全量导出结果：2,494 张 `Texture2D`、1,141 张 `Sprite`、2,159 个 `Mesh`，失败 0 项；另有 11 个零尺寸动态字体纹理和 34 个无可导出几何的运行时网格被跳过。全量导出不是原始 Unity 工程的完整还原，不能恢复原项目文件结构、Shader Graph、FMOD 音频工程或所有 prefab 的行为。`RecoveredArt/` 和 `RecoveredCode/` 已被 Git 忽略，仅保留在本机。

## Git 获取工程资源

源码、ProjectSettings、Packages、场景、Prefab 及其引用的原始模型、贴图、动画和独立渲染资源保留在仓库。超大模型、动画和源数据使用 Git LFS；克隆后请运行 `git lfs install` 和 `git lfs pull`，再用 Unity 打开 AllGame。

Library、Temp、Logs、UserSettings、工具 bin/obj、打包输出及本地完整提取缓存不上传。未被场景或 Prefab 引用的巨型导出副本继续留在本机；实际引用的美术资产及 .meta 已纳入版本控制。
