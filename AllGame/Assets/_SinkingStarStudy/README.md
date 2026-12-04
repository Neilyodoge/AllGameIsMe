# 沉星之序 · 材质与纹理展厅

在 Unity Editor 打开 [沉星之序·材质展厅](Scenes/沉星之序·材质展厅.unity)，无需 Play。一个连续展区内有 560 组展台。相同基础色的材质变体共用一组；每组左侧是着色效果，右侧是 Albedo、Mix、Normal、Tint 等实际输入。只有辅助数据的组显示原图，不虚构着色结果。没有角色或光照烘焙。

**原版实物模型：** 通过「工具 → 沉星之序 → 查看荷花与石头模型」可定位 12 件模型，选中后按 F、Alt + 左键拖动可环绕查看。第 346–351 组也在原材质旁显示对应的四款荷叶和两款覆叶跳石；导航可切回平面。B/C/D 荷叶沿用 A 在城门地图中的配色。展座按件缩放以便观察，不代表游戏内相对尺寸。[Editor 实拍](../../Reconstruction/OrderOfTheSinkingStar/荷花与石头模型.jpg) · [模型和材质槽来源](LookDev/Models/Models.json)。

**怎么浏览：** 在 Scene 自由平移；点击展品后打开「工具 → 沉星之序 → 材质展厅导航」，可搜索材质或贴图、切换组内游戏材质变体，以及原位翻看其余关联图。每次最多显示四张输入，同一组内去重。点选输入图查看原尺寸，切换 RGB / R / G / B / Alpha 不影响左边的效果。导航可让 Game 镜头跟随 Scene。

**调色依据：** 左侧结合原材质参数、遮罩选用的通道、法线和粗糙度，在统一的暖主光和冷环境光下显示。能匹配到城门区域实例时，读取其两组颜色；带区域染色的地表按实例世界坐标取样，有源顶点绘制时取该网格上部顶点红通道的代表值。缺少放置坐标时选取原染色图的代表区域。对于既无实例色也无染色参数、且基础色接近灰度的部分材质，按类别估色。导航显示具体来源。展台表现一块代表性表面，未复现每个放置位置的光照、逐顶点绘制或动态特效。

**原尺寸和通道：** 全景使用 54 页图集，每张缩略图为 248 × 248。选中原始贴图 Plane 会自动加载该图的原始最高分辨率，选中别处即释放；无需原版游戏运行，也不用再次运行 Python。RGB、R、G、B、Alpha 可在导航切换。源游戏使用 BC5 双通道法线，预览据 XY 重建蓝通道。对于 `DIFFR`，Alpha 可存粗糙度，默认不当透明度使用。

**覆盖范围：** 从 Build 26825502 的 `data/materials.package` 读取 10,534 条材质定义，按继承关系解析出 3,455 个有源文件的不同贴图引用。展出 3,412 张：基础色 525、法线 296、遮罩与通道 285、区域染色 2,245、水面与特效 27、其他 34。过滤了角色专用资源和烘焙光照图。1,630 个代表材质保留为组内可选变体。

例如 `TER_GRND_Sand_A-DIFFR` 原图为 1024 × 1024，平均 RGB 约为 (215, 206, 188)，本身就是浅米灰色。`ow_terrainblend_skipping_stones_a~overworld` 将其作为 A 层，再叠加岩面 B 层和对应的区域染色。因此原始底图和游戏里的最终沙地颜色不会相同。

[同组展台实拍](../../Reconstruction/OrderOfTheSinkingStar/材质同组展台.jpg) · [沙地样片实拍](../../Reconstruction/OrderOfTheSinkingStar/沙地材质同组.jpg) · [导出统计](../../Reconstruction/OrderOfTheSinkingStar/lookdev_counts.json) · [源材质引用清单](../../Reconstruction/OrderOfTheSinkingStar/lookdev_sources.json)。

从游戏重新提取时，在工程根目录依次运行 `python Reconstruction/OrderOfTheSinkingStar/lookdev_catalogue.py`、`lookdev_originals.py` 与 `lookdev_families.py`（后两个脚本在同目录），再在 Editor 选择「工具 → 沉星之序 → 重新生成材质展厅」。只导出单张原尺寸 PNG 可运行 `python Reconstruction/OrderOfTheSinkingStar/lookdev_catalogue.py --original TER_GRND_Sand_A-DIFFR`。展厅读取的[本地原尺寸纹理库](../../Reconstruction/OrderOfTheSinkingStar/原尺寸纹理库/index.json)保留原游戏最高 mip 的 BC 压缩块或 RGBA8 像素，共 19 卷，约 891 MiB。

## 世界地图城门（独立场景）

在 AllGame 打开 [沉星之序·世界地图城门](Scenes/沉星之序·世界地图城门.unity)，直接看 Game 视图。画幅为 16:9，不同长宽比留黑边。当前镜头按 2026-12-03 原版窗口的实际站位制作；范围是城门前的可见区域，不是整张世界地图。

- **看原始结构：** 在 Scene 视图转动镜头，可以检查可选中的建筑、围栏、栈桥、女王和地形。城门场景研究局部网格和摆放；要隔离查看一张原始贴图或某组材质，请打开上方的独立展厅。
- **对照范围：** 下方的镜头对照是早期固定视角实验记录。原版动态水纹、门符发光、雾及阴影未完成逐项验证；场景未实现移动或解谜。
- **原版来源：** Build 26825502，`data/levels.package → data-common/overworld.entities`。城门拱位于 (80, 73.954, -0.092)，两扇门符在 (78, 73, 0)、(82, 73, 0)，荷叶在 (81, 63, 0)，一段木桥在 (84, 67, -0.04)。括号内是原游戏的 Z 向上坐标。女王由出生格 (80, 71) 调至参考帧中的 (79, 70)。独立基础色贴图来自 `data-pc/*.texture`，材质引用来自 `data/materials.package`。
- **资产与复核：** [范围和数量](../../Reconstruction/OrderOfTheSinkingStar/extraction.json)、[同视角对照](../../Reconstruction/OrderOfTheSinkingStar/compare.jpg)、[Unity Game 视图](../../Reconstruction/OrderOfTheSinkingStar/GameView.png)。`Data/Overworld.json` 按实例保留了原网格名、物体变换、材质及源文件偏移；网格可重复使用。一个仅作标记的球保留数据但不绘制。

在编辑器通过「工具 → 沉星之序 → 重新生成城门场景」从已转换资产重建场景。要重新读取本机构建，运行 `Reconstruction/OrderOfTheSinkingStar/extract_region.py`（Python 3，NumPy、Pillow，可选 lz4），之后在 Editor 重新生成。可用环境变量 `SINKING_STAR_ROOT` 指定含 `sinking_star.exe` 的构建根目录。

