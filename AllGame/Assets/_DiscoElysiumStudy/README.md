# 极乐迪斯科：褴褛飞旋二楼客房

在 Unity Editor 打开 [极乐迪斯科·褴褛飞旋客房](Scenes/极乐迪斯科·褴褛飞旋客房.unity)。Game 视图显示开局凌乱的客房，按 Play 可看哈里的循环待机。原版内衣造型、骨骼和动作已放在[哈里·杜博阿 prefab](Prefabs/哈里·杜博阿.prefab) 里。此场景用来观察原画、道具遮挡和人物，不含移动、对话或剧情。

**画面从哪里来。** 原版 `globalgamemanagers` 将 `level6` 对应到 `Whirling-int-f2`；选用 `WHIRLING_TEQUILA_BEDROOM` 的 `messy` 状态。底图是从原版 Amplify 虚拟纹理页拼回的四块 4096 × 4096 原画。镜头沿用原版正交方向和大小 5，以原场景的 `Arrival Location start` 为中心取景。前景窗玻璃、酒瓶、衣物和吊扇等是独立物件；专用 Shader 从 RG 高度还原每个画素的世界深度，使墙体和人物按前后关系遮挡。室内光照使用烘焙光场、O 通道和原版早晨色带；实时灯、角色和道具材质适配至 URP。角色脚下的接触阴影复用本场景原版 interiorBlob，按脚掌位置摆放。开局吊扇读取原组件 FanRotatorTemp 的 180°/秒，带动扇叶和悬挂领带旋转；没有移植扯下领带的交互。可在层级中关闭“开局未探索区域”查看相邻房间原画。该遮罩只表示场景初始状态。

| 用途 | 原始资源 |
|---|---|
| 房间层级、出生点、物件、灯光和碰撞 | `level6`，373 个原始变换节点，76 条场景绘制记录、40 个网格碰撞体、8 盏灯 |
| 背景与遮挡 | `sharedassets2.assets:2769`（`whirling-vt-01`），`sharedassets6.assets:40–43`，`AmplifyTexture/a0a6e8b57a84200e594b49ee38a931a1.vtc2` |
| 清晨色带与未探索房间 | `resources.assets:422`（`ShadowGradient2Morning`）；`level6:759,764,768,812` 的四块未探索区域网格 |
| 哈里 | `level2` 的 `Tequila Sunset`，蒙皮渲染器 9045；`sharedassets2.assets` 的网格 485、材质 25、Avatar 1327 |
| 待机 | `sharedassets2.assets:843`（`tequila_idles_offCenterIdle`）；按 30 fps 采样 Humanoid 根姿态与肌肉曲线，再烘焙到原骨架供 Unity 循环播放 |

打开场景会自动切换独立的 `DiscoElysium` URP 与原版 Gamma 色彩空间；也可手动选 **游戏渲染 → 切换 → 极乐迪斯科**。首次从 Linear 项目切来，Unity 可能需要重导入贴图。这里的光照是固定的开局晨光；原版动态探索、全天候光照、体积雾、完整人物状态机和交互没有移植。没有原游戏同存档、同镜头截图或行走、碰撞对照，未标记为 1:1 验收。[Editor 镜头预览](../../Reconstruction/DiscoElysium/Preview/褴褛飞旋客房.jpg)。

**后台验证。** 重开已保存的场景后，4 块原画的颜色、高度、遮蔽、光场和色带输入齐全；未发现缺失材质、缺失脚本或专用 Shader 编译问题。Play 中两次采样记录到哈里左肩的旋转变化与吊扇角度变化，实测脚底高度为 3.617 米；退出 Play 后主镜头仍为正交大小 5。可看[角色近景](../../Reconstruction/DiscoElysium/Preview/哈里·客房近景.jpg)和[后台采样记录](../../Reconstruction/DiscoElysium/editor-validation.json)。

**从本机原版重新生成（仅查看场景不需要）。** 在工程根目录下用 64 位 Python 运行下面的命令；脚本默认读取 `D:\game\steam\steamapps\common\Disco Elysium\disco_Data`，路径变化时需调整三个脚本开头的 `D`。保留游戏自带的 `Plugins/x86_64/AmplifyTextureNative.dll`，高度页解码需要它。中间数据写入已忽略的 `Work/`。

```powershell
python -m pip install --target Reconstruction/DiscoElysium/Work/PythonDeps UnityPy==1.25.4 numpy Pillow
python -B Reconstruction/DiscoElysium/recover_paint.py
python -B Reconstruction/DiscoElysium/recover_scene.py
python -B Reconstruction/DiscoElysium/recover_zones.py
```

回到 Unity，待素材导入结束，保存当前编辑，再选 **游戏样例 → 极乐迪斯科 → 重建褴褛飞旋客房**。生成物直接在 Editor 查看，不需打包。
