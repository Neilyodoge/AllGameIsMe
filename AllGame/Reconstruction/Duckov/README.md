# 鸭科夫选择性逆向

`export_combat.py` 直接读取本机 Escape from Duckov 2.3.30 中的角色、教学守卫、装备、动作、粒子、字体和对应配置，不执行游戏代码。数据路径在脚本 D 常量中；输出到当前工程的 `Assets/_DuckovStudy/Art/CombatSource`。

先将 requirements.txt 中依赖安装到 `Temp/DuckovWork/PythonDeps`，运行导出，再使用 Unity 菜单 `鸭科夫/恢复角色、战斗与专用渲染`。原有地图 Manifests/SourceData 必须存在；本目录不包含整张地图提取器。

`disassemble_soda_light.py` 解压原 SodaPointLight shader，并调用 Windows D3DDisassemble 保留程序与参数证据；输出也只留在 Art 下。完整操作、原始 path_id、运行验证和限制见 `Assets/_DuckovStudy/Documentation/combat_restore.md`。现有被删除的 Tools 目录不由此流程恢复。
