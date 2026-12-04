# 逃离鸭科夫教学关卡渲染来源

范围：本机原版 `D:\game\steam\steamapps\common\Escape from Duckov\Duckov_Data` 的 `level23`、`level25` 及其引用资产。解码方式：UnityPy 和原版 `Managed` 程序集 TypeTree（`Reconstruction/Duckov/original_typetree.py`）。记录是参数来源，不代表画面已经通过 1:1 对照。

- `level25` 的 `MainVirtualCamera`（path_id 262、263）：透视 FOV 20°、裁切 0.3–300；其 `TopDownVolume`（275、276）引用 `resources.assets/76340`，镜头臂控制为俯角 80°、方位角 -30°、距离 53。原镜头运行时还由 Cinemachine 跟随玩家及对焦。Editor 镜头以 `StartPoint_1` 为初始目标，运行时由 `DuckovCombatWorld` 跟随玩家与瞄准方向，更新景深焦距。
- `level25` 的 `TimeOfDayConfig`（271）强制时间 8、天气 0；`LookDevVolume`（284）处于启用状态，引用 `resources.assets/76415`（早晨室内）。天空、地平线、地面环境色依次约为 `(0.682,0.768,0.887)`、`(0.887,0.774,0.749)`、`(0.679,0.395,0.266)`；太阳颜色 `(1,0.902,0.797)`、强度 2.5、旋转 `(59,121,0)`。原版此配置关闭自定义 SunFogTD。
- `level25` 的 `Global Volume`（230、231）引用 `sharedassets0.assets/178`。已恢复 ACES Tonemapping、Bloom（阈值 1.2、强度 1、散射 0.7）、Lift/Gamma/Gain、对比度 10、Vignette（0.23、0.621）、Shadows/Midtones/Highlights、景深、胶片颗粒、运动模糊，以及 `sharedassets0.assets/36` 的原版 `LUT_VisionX`（贡献 0.5）。原版 `CinemachineVolumeSettings` 跟焦，在 Editor 预览中以目标距离更新焦距。
- 原版 `globalgamemanagers.assets/5150` 的 URP 资产采用 Deferred、渲染比例 1、MSAA 1、深度与不透明纹理、阴影距离 90、单级级联、每物件附加灯数 6；这些参数已纳入独立鸭科夫管线。原版 Renderer `5149` 有 HBAO（强度 1.2、半径 2），当前以同数值的 URP SSAO 作近似。本轮已重写 SodaPointLight 补光贡献（仅 SodaSurface 表面）；EdgeLight、Decal、FogOfWar、完整 Outline 等 Feature 尚无等价实现。

本轮新增：`DuckovStudy/SodaSurface` 使用原贴图、染色、法线、金属度/光滑度输入，重写 URP 材质；`UniversalForwardOnly` 与 `DepthNormalsOnly` 适配 Deferred。角色受击变色和遮挡后轮廓已接入，枪口、子弹、命中和死亡粒子使用原版序列化参数。当前镜头使用 SMAA，运动模糊强度设 0，与原版仍有差异。

未完成的视觉对照：`SodaSurface` 与原版 `SodaLit` 并非逐指令等价，光体贡献对其他材质/地形的覆盖、两处 CloudShadow 材质和自定义 Renderer Feature；也缺少同位置、同天气、同时间、同分辨率的原版运行画面。当前截图只能用于 Editor 可读性检查，不能标记 1:1。

补光依据：globalgamemanagers.assets/89 的 SodaPointLight D3D11 shader，经 LZ4 解压与 D3DDisassemble 取得 10 个程序，未运行或注入游戏进程。43 个原 lightRenderer 的 worldToLocal、HDR 颜色、Hardness、FallOff、EnvironmentTint 参数来自 level23；环境染色来自 resources.assets/76298，为白色。原渲染过程读取 GBuffer0/1/2，本工程在 SodaSurface 表面直接求同一贡献，因此仍需图像对照，不能仅凭公式认定完全等价。可运行 `Reconstruction/Duckov/disassemble_soda_light.py` 重现证据。
