# 逃离鸭科夫：教学关卡角色、战斗与渲染

入口：`Assets/_DuckovStudy/Scenes/逃离鸭科夫·教学关卡.unity`。直接在 AllGame 的 Unity Editor 打开并 Play，无打包产物。玩家、5 名守卫、镜头和战斗管理器在 `鸭科夫·角色与战斗`；地图仍使用原来的 level23/level25 层级。

## 操作

WASD 移动；Shift 奔跑；空格翻滚；鼠标瞄准；左键射击；右键 ADS；R 换弹；1/2 切换 AK-47 与格里克手枪；E 开门或搜索倒下的守卫；回车重新开始。文字使用原版 `ResourceHanRoundedCN-Medium`（sharedassets0.assets/95）。HUD 布局为简化研究界面，未按原版完整 UI 重建。

## 资源与逻辑来源

原版安装：`D:/game/steam/steamapps/common/Escape from Duckov/Duckov_Data`，版本 2.3.30 / Unity 2022.3.62f2。恢复工程为 Unity 2022.3.62f3c1、URP 14.0.12。原生对象使用 UnityPy 解码，MonoBehaviour 使用原版 Managed 程序集生成 TypeTree，动作使用原始 streamed/dense/constant 曲线；逻辑参照本机反编译的 TeamSoda.Duckov.Core。无需 Il2CppDumper，本作相应逻辑是托管程序集。

| 内容 | 原始来源 |
| --- | --- |
| 玩家模型、敌人模型 | resources.assets GameObject 9168、8048 |
| 鸭身骨架与蒙皮 | mesh 3866 / Avatar 5123；26 骨槽，末两个无顶点权重的空槽保持原样 |
| 待机、前后左右移动 | clips 4925、4934、4931、4937、4920 |
| 翻滚、近战、持枪/抬枪、骑乘资产 | clips 4930、4926、4959、4960、4961；骑乘只导入，不接入教学战斗 |
| 玩家武器配置 | GameObject 21822、21879；图形 18433、18458 |
| 原始弹道/命中/死亡特效 | GameObject 25791、9646、9649 |
| 教学角色预设 | 76520（武装守卫）、76521（近战）、76522（持枪） |
| 白大褂、眼镜、警棍、敌枪 | item 740、741、742、772、252、254 |
| 移动碰撞与查询层 | CharacterMovement 95257、GameplayDataSettings 76721 |
| 原版补光着色器 | globalgamemanagers.assets/89 SodaPointLight，D3D11 DXBC |

玩家默认 eye 0 和 mouth 0 在此构建中是空模板，当前选用原版有效 eye 1、duck mouth 2，保留默认脸形参数；使用 mouth 2 自身原始网格与局部变换，没有给空嘴随意填入不匹配的模型坐标。未读取个人存档捏脸，不能视为存档外观的完全还原。此项在 manifest.facePartOverrides 中明确记录。

原曲线未重采样；10 段 clip 每段恢复 250 条 Transform 标量曲线，解码连续性误差小于 2e-7。源根运动的 7 个标量被读取但不绑定，移动由控制器驱动。源模型没有的 Hand.IKTarget.L/R 作者辅助骨不创建虚假骨骼，缺失路径记在来源报告。

枪口/弹壳、羽毛、血液碎片使用原 ParticleSystem、ParticleSystemRenderer、TrailRenderer 参数。导入时保留原生 TypeTree 的序列化版本，避免 EmissionModule 的 burst 数组被 Unity 当旧格式忽略；PPtr 通过导出的原网格/材质重新绑定。原自定义粒子 shader 仍有对应 URP 替代，不等于逐像素一致。

## 战斗实现

- 玩家走 4、跑 6，武器移动倍率独立；基础生命 40、体力 100，奔跑消耗 7/s、恢复 20/s、恢复延迟 1.5 秒；翻滚速度 10、时长 0.5 秒并使用原速度曲线。
- AK-47 伤害 16、10 发/秒、30 发弹容、3 秒换弹；格里克伤害 9、6 发/秒、13 发弹容、1.1 秒换弹。源武器其他散布、弹速、射程和 ADS 参数保存在 ScriptableObject。
- 教学守卫生命分别来自原预设 25、46、135；恢复警戒、视线、反应延迟、射击节奏、寻路追击与近战。警棍基础伤害 21，范围 1.55，0.12 秒伤害窗口，0.5 秒攻击间隔。
- 玩家暂用 Unity CharacterController 替代原 ECM2，原 radius 0.3、height 1、step 0.25 与 collision mask 532673 保留。对角色设置局部 excludeLayers，不修改其他游戏的全局碰撞矩阵。子弹 mask 8921288，视线使用原墙/地面层。
- 子弹逐帧做 swept sphere 查询，按最近命中结算，防止高速弹穿过薄墙。死亡后停止射击、移动与翻滚；尸体补给只能领取一次。
- 原 CutScene.Awake 为所引用的碰撞体添加 OnTriggerEnterEvent，后者 Init 将其设为 trigger。本轮补回这个初始化（共 4 处），修复开局看不见的墙。剧情视频与过场本身不播放。
- 3 扇门按原门叶变换开关。移动的门叶不永久切断导航烘焙，物理碰撞仍阻挡未打开的门。守卫刷新使用原 spawner 候选点中的固定样本，暂未实现原版整套随机刷怪流程。

## 渲染

独立管线、Renderer 和后期通过“游戏渲染”工具切换。SodaSurface 保留原贴图/染色/法线/金属光滑度，兼容 Deferred 的 ForwardOnly 与 DepthNormalsOnly，修复景深缺深度导致的整屏失焦。镜头使用 FOV 20、俯角 80、方位角 -30、臂长 53，运行时跟随与跟焦。原全局 LUT、Bloom、ACES 与早晨室内环境参数继续保留。

43 个 SodaPointLight（当前原始启用状态下 26 个参与计算）的补光公式由原版 DXBC 反汇编核对：对象空间半径乘 1.098901，`pow(1-radius, fallOff)` 衰减，`saturate(dot(L,N)*hardness+1-hardness)` 法线权重，乘原 HDR 颜色、环境染色、表面 albedo 与 `1-0.9*reflectivity`。当前将此贡献接入 SodaSurface，避免 ForwardOnly 物体没有原 GBuffer 值的问题；未将它替换成随意摆放的 Unity 点光源。原光体的形状、变换、启用状态和参数都来自 level23。效果仍须同帧原版对照，其他材质类型和地形暂不接收这项补光。

## 重新生成与验证

1. `python -m pip install --target Temp/DuckovWork/PythonDeps -r Reconstruction/Duckov/requirements.txt`
2. `python Reconstruction/Duckov/export_combat.py`
3. 如需复核原着色器，运行 `python Reconstruction/Duckov/disassemble_soda_light.py`（Windows 自带 d3dcompiler_47.dll）；只读游戏文件，不注入进程。
4. Editor 菜单 `鸭科夫/恢复角色、战斗与专用渲染`，退出 Play 后执行。第一次生成前的场景备份在 `Temp/DuckovWork/Backups/`。
5. 进入 Play，执行 `鸭科夫/静默验证角色与战斗（运行模式）`。报告 `combat_playmode_audit.json`，资产报告 `combat_build_report.json`。测试临时移动敌人并让玩家死亡，退出 Play 恢复原站位。

验证包含原蒙皮/动画引用、原中文字体、枪口粒子实际发射、弹壳网格、补光参数、开放区步行与翻滚、弹药守恒、命中击杀、AI 射击与近战、墙体阻挡、门开关、死亡状态与导航。AI 射击测试临时降低该测试敌人的伤害倍率以独立验证行为，测试后不保存这些修改。它是教学战斗回归验证，不代表整张原版地图逐点通过。

## 仍有差异

没有原版同镜头/同状态截图对照，不能标记 1:1 完成。MagicBlend 的分量空间叠加、原 ECM2 运动边界、库存/装备词条/任务/存档/音效、完整死亡流程和原 HUD 尚未恢复；持枪右臂用 AvatarMask 近似。受击、倒地和尸体补给为简化实现。CloudShadow、FogOfWar、EdgeLight 及部分渲染特性未接入；HBAO 用 SSAO 近似，当前 SMAA、关闭运动模糊也与原版存在差异。视频和过场动画不在范围内。

最近一次完整运行验证：26 项通过；持续警报下的敌人反击另有 1 项定向验证通过（ai_alert_audit.json）。渲染引用审计为 0 个缺失材质、0 个不支持的角色/战斗 shader（combat_render_audit.json）。脚本、资源与场景仅保存在本地，未提交或推送。
