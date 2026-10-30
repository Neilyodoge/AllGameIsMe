# Relink 本地资源恢复工具

工具读取本机 `D:/game/steam/steamapps/common/Granblue Fantasy Relink`，不修改游戏安装。Unity 工程说明与完整恢复顺序见 `../../Assets/_GranblueFantasyRelinkStudy/Documentation/主城还原说明.md`。

Git 保留恢复脚本、格式定义、来源清单、场景、prefab、Shader 和可编辑渲染参数。`RecoveredArt/`、Unity `Art/`、提取的天空／局部 IBL 图像、运行环境、Python 依赖缓存、生成报告和截图保留在本机，不随仓库分发。新检出后须先从本机原版重新提取和转换，恢复资源，再运行 Unity 重建菜单；仅拉取仓库不能直接得到所有原版美术。

依赖：Python 3（Pillow、numpy、xxhash、lz4、msgpack），支持当前导入脚本的 Blender，以及构建 `GraniteBridge/GraniteBridge.csproj` 的 .NET 10 SDK。`ProbeCube/` 为辅助诊断工具。`Runtime/`、`DataTools/` 等本机工具目录不纳入版本控制。

已保留使用到的第三方工具源码和随附许可证：`BlenderTools/GBFRBlenderTools-main/`、`ThirdParty/GBFRMotionTool-main/`、`ThirdParty/GraniteTextureReader-master/`。其用途分别为网格格式和 Blender 导入、MOT 动作解析、Granite 纹理解码。

草地恢复使用 `extract_folca_grass.py` 与 `stage_folca_grass.py` 直接读取原始网格流，无需 Blender 转换；Unity 菜单为 `碧蓝幻想 > 植被 > 恢复原版弗尔卡草地`。
