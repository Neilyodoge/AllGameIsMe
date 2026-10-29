# REA 对照记录：3C 与渲染

研究构建：Raiders of Blackveil Build 24202833。此次交付是 Unity Editor 工程更新，不生成 EXE。

## 证据范围

REA 6.8.0 通过 `inspect-managed-members` 读取原版与本项目程序集的元数据、字段、调用及 CIL。未执行原版程序集，也没有把静态读取描述为原游戏运行观测。镜头和角色参数另外用 UnityPy 与 TypeTreeGenerator 解码原版 `resources.assets`；材质表面公式来自原版 Shader DXBC。证据包位于工程根目录 `RecoveredCode/REAComparison/`。

- 原版程序集 SHA-256：`be19e0e836a0f12dc57edf7cd6f5ad2bdfe9a4e3a50a6be298006c9add00cab9`。
- 原版 3C：`original_3c.evidence.json`，`ev_f68855c64174466dbaeed415999584ef5d6f79aad3ded16f5728215f02bad630`。
- 修改前 Editor：`editor_start.evidence.json`，`ev_09c614635818875f5662f9e8b6d531f1cab94bc3b6c8f733adb3d0c2afacaa99`。
- 原版渲染代码：`original_rendering.evidence.json`，`ev_a48fadfcf1bccb682e26e581eec030291a4744be14c0384c6679b005611537dc`。
- 修改后 Editor：`editor_restored.evidence.json`，`ev_8f8c45cebec2ed7ee36f9ca941086e4e7d925f980bc97e028be50671d49f0709`；对应程序集 SHA-256 为 `3eb2743e14fe98627bf10ab1f011808ca45f9be48071fc791c7b8c620c3f5237`。

## 已定位并修正

1. 原型输入没有匹配原版斜向镜头坐标。现在移动输入旋转 45°；鼠标射线与角色脚底平面相交，技能按施法者位置限制距离，不再使用旧竞技场的世界原点边界。
2. 移速与朝向响应不符。六名英雄的原版 prefab 为移速 9（Shameleon 为 10）、移动转向 2000、技能转向 3000、技能后的朝向保持 3 秒。现在按这些参数工作。
3. 闪避采用了简化时长和单次冷却。现在按原版 64 Hz、每动画帧 2 tick、10 帧得到 0.3125 秒，速度 30，两层充能，动作结束扣除，每层 4 秒恢复。冲刺期间阻止启动普攻及 Q/E/R；完整动画状态机和穿缝行为仍待恢复。
4. 跟随时重新 LookAt 改变俯角，大厅也没有切换专用镜头。现在使用原版固定旋转 `(52.582°,45°,0°)`、偏移 `(-27,50.71,-27)` 和 Cinemachine 的 0.75 秒 99% 阻尼。战斗镜头 FOV 30°/裁剪 0.3–600，大厅 FOV 28°/裁剪 20–2300，运行与审阅共用参数。
5. 地形混合遮罩被当作颜色，导致地面颜色失真。现在读取原版四层颜色、法线及粗糙度/金属/AO/高度纹理数组，并恢复表面混合公式。
6. 合批网格已带光照图 atlas 坐标，再套 Renderer 的 LightmapST 会重复变换。现在逆变换切片 UV2，保留原 Renderer 参数。源数据审计覆盖 23,006 个静态 renderer、591 个网格文件，float32 往返最大误差 5.96e-8；不改变原有 GUID。
7. 环境主材质误读未使用的 `_BaseColor`。现在采用原 Shader 的 `_Color`，并恢复无属性贴图时的粗糙度和金属度默认计算。

详细参数与来源 ID 见 [source_3c_reference.json](source_3c_reference.json)；材质、DXBC 程序编号和 UV 修复依据见 [rendering_source_evidence.md](rendering_source_evidence.md)。

## 在 Editor 查看

打开 `Assets/_BlackveilStudy/Scenes/黑纱掠袭demo.unity`，按 Play 并选择英雄开始新一局。旧检查点含旧移速，不能用继续旧存档检验新默认值。审阅总览在 `Documentation/SceneAudit/`。

后台验证入口 `BlackveilStudy.ValidateReaComparison.RestoreAndValidate` 只刷新 Editor 资产、检查操作及镜头、用 D3D11 渲染 73 个场景。它会拒绝无图形设备、Shader 错误和验证过程中的异常。结果写入 `rea_editor_validation.json`、`controls_validation.json` 与 `original_scene_visual_audit.json`；两条完整路线另由 `ValidateRaidCampaignPlayMode.Run` 验证，记录于 `campaign_play_validation.json`。

2026-10-28 验证通过：30 项操作断言、镜头参数/固定朝向/阻尼检查、73 个 D3D11 场景截图、2 局战役和 114 个房间。23,006 个静态网格的 UV2 修复成功，72 个主网格名称映射成功，无未解释缺失。已检查所有场景总览图，并对比修复前的大厅、教学区及 Harvest 总览；这是本项目修复前后的对比。1665 个同步条目通过检查，220 个有变化的文件已回写主工程并校验 SHA-256。

旧冒烟入口在本轮首次运行时写入了默认存档目录并留下测试进度。现已改为每次独立的 `Logs/SmokeTestSaves/<id>`，结束后恢复此前的存档路径设置；第二次运行已确认默认存档修改时间未变化。测试报告改写至 `Logs/campaign_play_validation_latest.json`，避免随 Unity 的 Temp 目录清理而消失。

## 验收边界

这些修改修复了原版文件能够明确证明的差异。原版骨骼动画、完整技能状态机、碰撞行为、震屏、大招镜头、2 秒镜头切换混合、角色补光、反射探针、部分自定义 Shader、后期、烟雾和其他动态效果仍不完整。还没有在原游戏中逐关采集同状态、同视角的运行画面与行走轨迹，因此场景截图与流程测试通过都不能标记为 1:1 完成。
