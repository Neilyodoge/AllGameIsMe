# 雨中冒险2 · 地图随机、小怪动画与突击队员射击训练

地图展示入口保留为 `Scenes/雨中冒险2·地图随机与小怪展示.unity`。新增训练入口为 `Scenes/雨中冒险2·突击队员射击训练.unity`；菜单 `雨中冒险2 > 打开突击队员射击训练` 可直接打开。仅在 Unity Editor 查看，后台测试，不打包。

## 突击队员 3C 射击训练（2026-11-08）

在已有远方栖木地图、原地面节点 180 附近增加玩家与一只固定甲虫木桩，保留原地图布局。使用突击队员原默认皮肤、78 骨骼蒙皮、两把原枪、129 节点模型层级和 18 段原始动作；角色 prefab 为 `Prefabs/突击队员·双枪控制.prefab`。三层训练 Animator 包含四向移动混合、跳跃／空中／奔跑／四向翻滚，以及独立左右臂开火。所有数值和引用可在 Inspector 调整。

| 操作 | 按键 |
| --- | --- |
| 开始控制 | Play 后点击 Game 画面 |
| 移动、镜头 | WASD、鼠标 |
| 双枪交替连射 | 按住左键 |
| 跳跃、奔跑、翻滚 | 空格、左 Ctrl、左 Shift |
| 重置训练、释放鼠标 | R、Esc |

射击有原版枪口、命中粒子和示踪线，木桩有受击动作、闪光、飘字、血条、累计伤害、死亡动作及 2 秒自动重置。先由镜头求瞄准点，再从枪口检查遮挡，避免镜头绕过掩体后穿墙开火。镜头使用球体检测避墙，角色跌出地图后返回训练位。HUD 是中文训练面板，使用原游戏中文字体。

来源参数：移动速度 7、加速度 80、奔跑倍率 1.45、跳跃初速度 15、基础伤害 12、左右交替每发 0.15 秒、子弹半径 0.1；翻滚持续 0.4 秒，速度系数从 5 降至 2.5。镜头源距离 8.18、俯仰范围 ±70°。原 `ccpStandard.pivotVerticalOffset=1.37` 从 Body 计量，而 `ModelBase.y=-0.898`；本训练以脚底为根节点，因此镜头支点是 `1.37+0.898=2.268`。这项偏移不能直接省略，否则人物会遮住准星和目标。

动作导入修复了压缩欧拉曲线的旋转顺序：原版使用 XYZ（四元数 `qZ*qY*qX`），Editor 新曲线默认 ZXY。导入器显式写入 `m_RotationOrder=0`，保留原关键帧和切线，不重采样。原生 bundle 直接采样与重建动画在 18 段动作、每段 5 个时间点、90 次采样中旋转一致，最大位置偏差 `2.384e-7` 米。报告为 `Logs/RiskOfRain2/commando-animation-validation.json`。

后台运行 14 项检查通过：3.4 秒发射 21 次、有效命中 20 次击倒木桩，240 血自动恢复；移动、奔跑、跳跃（约 3.72 米最高点并落地）、翻滚（约 9.83 米及冷却）、墙体挡弹、镜头避墙／恢复距离、跌落复位与特效调用。报告为 `Logs/RiskOfRain2/commando-play-validation.json`；截图保存在同目录。检测通过说明本训练可运行，不代表原版完整战斗或画面已 1:1。

### 本轮来源与重建

- `Reconstruction/RiskOfRain2/ror_source.py`：UnityFS 的 CAB 索引和按需加载，避免提取整款游戏。
- `Reconstruction/RiskOfRain2/export_commando.py`：默认 SkinDefParams 指向的网格／材质、动作和 FirePistol2 指向的三种特效。CAB 与 64 位 pathId 保留，引用键使用字符串。
- `Source/Commando/manifest.json`：129 节点角色、枪口／命中／示踪线层级及源纹理、网格、动画曲线。
- `Documentation/commando_source.json`：读取的 13 个 bundle 的 SHA256、原版状态参数、镜头支点和动作来源。
- `Commando/`：派生网格、材质、动画控制器、特效 prefab，按本工程惯例忽略大体积可再生成数据。
- `Editor/BuildRorCommando*.cs`：训练资产及场景生成器；`Editor/ValidateRorCommando.cs`：原动作对照和后台玩法验证。

本机依赖复用 `Temp/DuckovWork/PythonDeps` 内的 UnityPy 1.25.4、TypeTreeGeneratorAPI 0.0.10、Pillow，以及 `Reconstruction/Duckov` 中通用的类型树／曲线解码代码；所有导出美术均来自 RoR2。执行 `python Reconstruction/RiskOfRain2/export_commando.py`，等待 Unity 导入后使用 `雨中冒险2 > 生成突击队员射击训练`。这一步依赖已存在的旧地图场景，不重建旧地图。未保存场景会阻止生成。

训练使用 CharacterController 与简化混合图重新实现控制。原完整叠加层、瞄准混合、惯性、散布、相机震动和 KinematicCharacterMotor 并未逐项移植；重力、60° 常态 FOV、翻滚冷却 4 秒和木桩血量是本训练配置。无限基础射击，没有本机构建的换弹系统、全技能、道具成长、AI 或联机。粒子保留原始序列化参数、mesh、贴图和渐变图，Cloud Remap／Deferred 材质为 URP 适配，畸变和 Wwise 声音未接入。不能据此宣称完整玩法或视觉 1:1。

## 已实现

- 原版 `blackbeach` 主场景（远方栖木）的层级、局部位置／旋转／缩放、静态合批网格拆分、LOD 与碰撞。没有选取同包内的 `blackbeachTest`。
- 四组原版布局开关及桥梁 `OnEnableEvent → SetActive` 引用。输入布局种子可以重复生成相同组合，切换种子不会累积位移。
- 甲虫、蜥蜴、小精灵的原版网格、骨骼、蒙皮权重与默认皮肤。默认材质／网格通过 SkinDefParams 和 Addressables GUID 解析，不使用导入模型中的 Default-Material。
- 51 个原始骨骼动画片段与三套便于观察的 AnimatorController。每种怪物有单独 prefab，可拖入场景。控制界面使用原游戏 `NotoSansCJKsc-Regular` 字体。
- `RiskOfRain2` 独立管线、Renderer、地形着色器与后期；打开场景自动同步 Graphics、所有质量档和 Linear 色彩空间。

## 地图怎样随机

1. **选关：**`SceneCollection` / `Run` 从候选手工场景中按权重选择，权重字段为 `weightMinusOne + 1`，并处理内容资格和回退条件。当前只导出远方栖木，没有制作全地图轮换。
2. **布局变化：**`SceneObjectToggleGroup.Generate` 先随机启用数量，再对组内索引做 Fisher–Yates 洗牌，启用前 N 项。不是每件物体独立投硬币。远方栖木的两根柱子启用 0–2 根；桥梁完整／断裂二选一；下层门开启／关闭二选一；三个祭坛位置启用 0–1 个。
3. **导演布置：**`SceneDirector` / `DirectorCore` 使用节点图、权重、预算、人数、难度、Hull、Gate 和占用限制放置传送门、交互物与怪物。地面和空中节点分别有 737、1578 个；原始链接、flags、gateNames 等保留在 `Source/scene.json`。选中地图根物体并开启 `showNodes`，可在 Scene Gizmos 查看节点。展示目前不执行完整 Director。

四组开关有 64 种可见选择，概率不等。例如柱子数量 0、1、2 各占 1/3，单根柱子的两个选择各占 1/6。桥梁选择本身是两个无网格逻辑对象，事件实际控制 646、498、4554、4556 四个源 GameObject；只开关逻辑对象不会改变桥面。

演示使用与本机构建相同的 SplitMix64 初始化、xoroshiro128+ 24/16/37 运算与拒绝采样整数随机。这里输入的是**局部布局种子**。原版 `Run` 在布局生成前还有 stageRngGenerator、奖励、宝藏、刷怪等随机调用，不能把本面板数字当作原版整局种子来逐局比较。

## 怪物状态

- **甲虫：**出场 → 待机；移动；顶撞 → 待机；受击；死亡。源 EntityStateConfiguration 覆盖的出场时间为 5 秒，顶撞为 1.5 秒。
- **蜥蜴：**出场 → 待机；移动；蓄力 → 火球发射 → 待机；撕咬；受击；死亡。出场 1.2 秒，蓄力 0.6 秒，发射 0.5 秒，撕咬 1 秒。
- **小精灵：**出场 → 待机；移动；蓄力 → 发射 → 待机；受击。出场 1 秒，蓄力 1.6 秒，发射 2 秒。原状态通过死亡效果与销毁结束，没有专用死亡骨骼片段；展示的死亡操作隐藏模型，重置恢复。

这些时间是当前构建资源中的覆盖值，以基础攻击速度计算。Animator 的状态速度按原 clip 长度除以目标时长设置；原始 clip 不拉伸重采样。播放速度滑条用于观察。原始 controller 完整数据保留在 `Source/Enemies/*_controller.json`，展示图不是对原控制器所有层和 BlendTree 的完整移植。

## 来源与目录

- 游戏：`D:/game/steam/steamapps/common/Risk of Rain 2/Risk of Rain 2_Data`，源 Unity `2021.3.45f2`，Mono 构建。本工程 Unity `2022.3.62f3c1`。
- 主场景：`ror2-base-blackbeach_scenes_all_1f49370de85713e98a4f227b6c1d0332.bundle`，`CAB-78b71a2f0f06b8112b9f48ee65ca9660`。
- `Source/catalog.json`：网格／材质／贴图 CAB 和字符串 pathId、骨骼与蒙皮引用、动画曲线来源。
- `Source/scene.json`：原场景节点、LOD、灯光、碰撞、开关、启动禁用对象、事件、节点图和场景后期。
- `Source/Enemies/`：原始压缩动画解码后的曲线、保留但未接入的 Animator scalar channels、源 controller。
- `Art/`、`OriginalScenes/SourceData/`：从本机游戏提取的贴图、字体、BVM1 网格。
- `Generated/`：Unity Mesh、Material、AnimationClip、AnimatorController。
- `Prefabs/`：`甲虫·原版动画.prefab`、`蜥蜴·原版动画.prefab`、`小精灵·原版动画.prefab`。
- 工程根 `RecoveredCode/RiskOfRain2/`：ILSpy 反编译参考，未参与 Unity 编译。
- 工程根 `RecoveredArt/RiskOfRain2/extracted_bundles.json`：实际加载 bundle 的 SHA256 与大小。

`Art`、`Source`、`OriginalScenes`、`Generated` 与 Recovered 目录按工程惯例作为本地可再生成数据忽略。新检出工程需执行提取与重建，以恢复场景／prefab 引用。

## 重建与验证

旧地图提取脚本 `Tools/RiskOfRain2/extract.py` 在清理 Tools 后已不在当前工作区；以下是历史命令，不可作为当前可执行入口。本轮使用上述选择性 Commando 提取器，保留已有地图与来源数据。

```powershell
python -m pip install --target Temp/PythonDeps UnityPy==1.25.4 TypeTreeGeneratorAPI==0.0.10
python Tools/RiskOfRain2/extract.py
```

然后在 AllGame Editor 等待导入完成，使用 `雨中冒险2 > 生成地图随机与小怪展示`。生成器会保护未保存场景；重新提取不同源版本后，应在备份自己的编辑后重新生成该游戏的派生资产。当前 BVM1 网格缓存针对本次源版本。

反编译使用 `Temp/ILSpy/ilspycmd.exe` 9.1.0.7988：

```powershell
$managed = 'D:\game\steam\steamapps\common\Risk of Rain 2\Risk of Rain 2_Data\Managed'
& Temp/ILSpy/ilspycmd.exe -p -o RecoveredCode/RiskOfRain2/RoR2 -r $managed --disable-updatecheck (Join-Path $managed 'RoR2.dll')
& Temp/ILSpy/ilspycmd.exe -t Xoroshiro128Plus --disable-updatecheck (Join-Path $managed 'HGCSharpUtils.dll')
```

`雨中冒险2 > 验证来源随机与动画` 读取本机原版 HGCSharpUtils 程序集，核对 1024 个种子共 9216 个开关结果、同种子重复性、桥梁事件，以及 51 个片段的 16660 个骨骼绑定和 459 次蒙皮采样。当前全部通过，生成材质的缺失／错误 Shader 计数为 0；实际运行模式 29 项状态检查通过。证据在工程根 `Logs/RiskOfRain2/build.json`、`validation.json`、`runtime-validation.json`。这些检查不能代替原版同视角画面对照。

## 当前差异

- 源 4706 个物件层级均保留；2525 个源渲染器中创建 2346 个，36 个非本轮怪物的场景蒙皮角色未创建，143 个缺少材质或依赖投影／特殊脚本的表面未作为普通 MeshRenderer 绘制。330 个碰撞体和1722 个 LODGroup 已导入。
- 不包含完整 AI、刷怪预算、传送门／宝箱实际投放与寻路。新增训练的双枪伤害仅作用于固定木桩。导航 Gate 语义保留在源 JSON，未实现原版导航系统。
- 原版分层／叠加混合、Root Motion、命中框曲线、IK、死亡解体、粒子和音效未完整移植。小精灵只有原版骨骼头部，没有火焰主体与发射特效。
- HG Deferred / SpeedTree 等自定义着色器转为 URP 适配；风、双面法线、部分雪顶／苔藓混合、贴花、动态水、环境角色仍有差异。三向地形及 RampFog 采用原纹理／参数重新实现，未逐指令复现原 shader；展示镜头使用 1000 米远裁剪，尚未按原相机标定雾深度。
- 中文面板、自由观察镜头及并排怪物站位是学习工具，不是原版玩家 UI 或原版刷怪位置。没有进行 Steam 原版同状态、同视角对照，因此不标为 1:1 完成。
