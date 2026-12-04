# 古剑奇谭三：北洛与原版遗迹场景

入口：`Scenes/古剑奇谭三·遗迹与北洛.unity`。Unity 菜单：`游戏样例 > 古剑奇谭三 > 打开遗迹与北洛`。只在 Editor 查看，不打包。

按 Play 后，按住鼠标右键观察：WASD 平移、Q/E 升降、Shift 加速；F 回到北洛，Tab 查看地图全景，Home 回到开局镜头。相机是资源观察工具，角色保留原始绑定姿态，不提供角色移动或战斗。

## 本次内容

- 北洛默认身体、皮肤、脸部、头发四个原版蒙皮部件，合并为 185 个原名骨骼的 prefab：`Prefabs/北洛·原版角色.prefab`。四个原模型各自的骨骼索引与 bindpose 都保留；另提取原版佩剑／匕首共四个模型。
- 原版地图 **m02**：62 个场景模型，按 `asset/maps/m02/elems.xxx` 恢复 1488 个静态实例。正式关卡中文名尚未确认，所以入口使用描述性名称“遗迹”。原地图的破碎、倾斜和悬浮建筑均来自源布局。
- 70 个模型共生成 191 个 Mesh 资产，保留原始 LOD 分组，避免同时显示重叠的不同精度网格。场景布局采用厘米到米、Z-up 到 Y-up 的统一转换，并减去源坐标 `(9000,-2000,43000)` 作为原点。
- 109 张原版 DDS 转换纹理，包含角色和场景的颜色、法线、原始 mask，以及贴花和眼睛依赖。恢复 442 个贴花投影位置、28 盏局部灯、5 处反射探针；原始环境纹理为 R11G11B10_FLOAT，保留 HDR 解码结果。
- 独立 `Gujian3` URP/Renderer，场景后期为 `Rendering/古剑三·遗迹后期.asset`。已接入 `游戏渲染` 切换工具，打开入口场景会自动切换全部质量档与 Graphics 管线。

## 验证及差异

已进行模型顶点数／索引范围／原始边界／权重和检查，修复了 BGRA 顶点法线排列、换轴后的三角面绕序、骨骼共轭四元数、BC5 法线 Z 通道，以及编辑器重写 Mesh 后的 GPU 缓存刷新。角色绑定姿态的蒙皮顶点误差最大约 0.165 毫米。场景重载后无丢失脚本，渲染器无缺失或不支持的材质；后台 Play 检查无 Console 错误。详细结果见 `Documentation/validation.json`。

**这是一份原资源场景与角色研究版本，尚未达到画面 1:1 验收。**

- 没有完成原版同位置、同镜头的画面对照。灯光强度单位、曝光、雾和 Bloom 使用 URP 适配值；原版 Yebis 的曝光值没有直接当作 Unity EV 使用。
- PopcornFX 的 67 个特效实例仅保留源位置，位于禁用的“原版特效位置”节点，尚未转换。原版多层高度雾、体积光、动态天空、完整的原版渲染管线和运行逻辑未恢复。
- 角色目前为原始绑定姿态。原版 `combat_idle.hka`、动作配置、Havok 骨架和脸部 morph 原文件已保留，但尚未转换为可播放的 Unity AnimationClip 或 BlendShape。
- 430 个模型材质使用古剑三专用 Shader。皮肤、衣料、头发、眼球、眼周、武器和石材分别处理，保留 3 个贴花材质。补入原版发丝细节和眼球湿润法线；按原模型恢复面部 UV。部分旧 s/m 贴图在本机包目录中缺失，仍使用默认值。原版证据、URP 近似与画面对比见 [材质还原说明](Documentation/shader-restore.md)，本轮后台验证见 [Shader 验证](Documentation/shader-validation.json)。
- 贴花的投影和混合为 URP 适配，尚未逐项校准原版旋转顺序、色调与法线混合。碰撞使用原模型最高精度网格，不代表已经恢复原版行走网格和玩法边界。

## 来源和重建

本机源：`D:\game\steam\steamapps\common\Gujian3`，ZFS 包 `data000` 至 `data037`，目录 `data/_index/303.idx`。源安装只读。

- 原文件：`RecoveredArt/Gujian3/Original/`（工程根目录，被 Git 忽略）。
- 提取／格式转换：`Reconstruction/Gujian3/`。ZFS/XXX 格式参考 GuJian3Manager，MIT 许可保留在同目录；Vision 模型解码器根据本机文件结构独立实现。
- 提取清单、源文件 SHA256、DDS 映射和未解析依赖：`Reconstruction/Gujian3/Work/`。此目录是可重建缓存，已加入 `.gitignore`；不使用会被 Unity 启动清理的 Temp。
- 使用 Python 3.12 安装 `Reconstruction/Gujian3/requirements.txt`，在工程根运行 `python -B Reconstruction/Gujian3/recover.py`。首次运行需要从 GuJian3Manager 的公开源码取得 XXX 键表，并调用原安装自带的 Oodle 解压库。
- Unity 导入顺序：`Gujian3Importer.ConfigureTextures()` → 分批 `ImportModels(offset,count)` → `MakeModelPrefabs()` → `MakeCharacter()` → `BuildScene()` → `Gujian3Environment.Apply()`。`BuildScene()` 会拒绝覆盖当前未保存的场景编辑。重新生成此研究场景前，请先备份自己做过的修改。

本轮没有打包、提交或推送。
