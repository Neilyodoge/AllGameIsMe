# Minecraft Dungeons II：FModel 地图试读

2026-12-02 对本机安装目录进行了只读测试。FModel 识别出 3 个容器；没有提供 AES 密钥时，可浏览文件为 0，未导出地图。这个结果不代表游戏里没有地图。

| 容器 | FModel 识别的类型 | 加密 | 有目录索引 | 本次结果 |
| --- | --- | --- | --- | --- |
| `Dungeons-Windows.pak` | PakFileReader | 是 | 是 | 未挂载 |
| `Dungeons-Windows.utoc`（配套 `.ucas`） | IoStoreReader | 是 | 是 | 未挂载 |
| `global.utoc`（配套 `.ucas`） | IoStoreReader | 否 | 否 | 未提供可浏览路径 |

**复核方式**：目标为 `D:\BaiduNetdiskDownload\Minecraft Dungeons II\Dungeons\Content\Paks`。游戏可执行文件的版本资源为 `5.6.1.0`，读取预设选用 `GAME_UE5_6`。本次没有启动图形界面，而是后台加载[官方 FModel 便携版（nov-2026）](https://github.com/4sval/FModel/releases/tag/nov-2026)自带的程序集（程序版本 4.4.4.0），初始化其文件读取器，并调用原版 [LoadVfs](https://github.com/4sval/FModel/blob/e952f6c33152dc9d42662101c23a0947cca601e9/FModel/ViewModels/CUE4ParseViewModel.cs) 方法，传入空密钥列表。

FModel 输出 `Mounted: 0/3 | AES: 0/1 | Files: x0`。随后显式执行无密钥的普通挂载，新增挂载数仍为 0；枚举可浏览路径得到 0 个 `.umap`。详见同目录的 [FModel 挂载日志](FModel挂载日志.txt)。

如果取得这份构建对应的授权密钥，可对同一目录重新挂载，先确认能列出地图包，再验证关卡和引用的资源能否解析。本次未验证解密后的资源兼容性。
