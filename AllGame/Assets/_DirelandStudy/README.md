# Direland · 林间木屋（近似版）

打开 [荒境·林间木屋.unity](Scenes/荒境·林间木屋.unity)。构图参考开发者在 [Steam](https://store.steampowered.com/app/4414860/Direland/) 展示的木屋室内截图（编号 4），按 16:9 对齐。室内模型、人物、动作、木纹和 HUD 均为本次制作；商店截图只存在于工程外层的参考目录，没有贴到场景里。没有依据把这间木屋认定为原作出生点。

**试玩。** WASD 或方向键相对镜头移动。左键挥剑，右键或左 Shift 格挡；靠近卧室门或旅商按 E，R 回到初始位置。前墙为剖面，门前石槛是可走区域的尽头。楼梯可走到后方平台；当前只有这间屋，没有相邻关卡。数字 1–8 或滚轮可切换工具栏的选择标记，不会替换手中模型。本场景不包含伤害判定、采集、建造或生存系统。

**组装与渲染。** 地板、墙段、台阶、家具与人物都是共享的持久 Mesh 和可编辑 Prefab；卧室门绕真实铰链转动。独立管线和 [Renderer Data](../_RenderingProfiles/Direland/Direland-Renderer.asset) 位于 `Assets/_RenderingProfiles/Direland/`，该 Renderer 拥有自己的 SSAO（强度 0.58，半径 0.19）。调色和 Bloom 位于 [木屋·暮色调色.asset](Rendering/木屋·暮色调色.asset)。直接打开场景或选择 **游戏渲染 > 切换 > Direland 木屋** 均可应用配置。

**重建。** 普通编辑和 Play 不依赖生成工具。从 AllGame 根目录运行 `python Reconstruction/Direland/build_geometry.py` 和 `python Reconstruction/Direland/make_hud.py`（NumPy、Pillow），待资源导入后选择 **游戏渲染 > Direland > 重建林间木屋**。重建会重新生成本关的网格、预制体、材质、后期和场景。请先另存需要保留的手工更改。

[官方参考与屏幕对照点](../../Reconstruction/Direland/README.md) · [同机位对照](../../Reconstruction/Direland/Preview/木屋同机位对照.jpg)。房间轮廓与家具位置按画面估算，尺寸、被遮挡区域、人物背面、颜色及控制手感均不代表原版数据。
