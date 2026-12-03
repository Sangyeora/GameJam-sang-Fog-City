# 雾城

纸艺探索游戏的 Unity 原型。你扮演帕特里克，从蒸汽货柜旁出发，在动物城邦的市集、两座桥和旧骨礼拜堂之间自由穿行。

## 在 Mac 上启动

1. 在 Unity Hub 安装 **Unity 6.3 LTS（6000.3.0f1）**。在 Hub 的「项目」中添加包含 `Assets`、`Packages` 和 `ProjectSettings` 的工程目录。
2. 打开 Unity 工程，在 Project 面板双击 `Assets/FogCity/Scenes/FogCity.unity` 并按 **Play**。
3. 如需独立试玩包，先在 Hub 确认可用的 macOS Build Support 模块。在编辑器选择 **Fog City → Build macOS**，成功后从 `Builds/FogCity-macOS/FogCity.app` 启动。菜单也提供 **Build Windows x64**，需要对应的 Unity 构建支持。

## 在 Unity 里一起制作

**改参数。** 在 Project 面板选中 `Assets/FogCity/Resources/FogCity/CityTuning.asset`。Inspector 里可以改移动速度、跳跃高度、重力、转身速度、眼睛跟随速度、镜头、雾、内置互动距离和自动存档间隔。可以先把移动速度从 `4.7` 改成 `5.5`，按 Play 感受区别。定稿时退出 Play，确认资产上的数值并按 **⌘S** 保存。

**摆物件。** 打开 `FogCity.unity` 后，在编辑模式选 **Fog City → Show District Preview**，在 Scene 视图中参考原有街区摆放你的模型、灯光或道具。原有街区由脚本生成，预览会在进入 Play 时清理。你在 Hierarchy 中添加并保存的普通物件会进入游戏。

**写一条可读的留言。** 在 Hierarchy 创建空物体，把它摆到地面附近，例如 `(-4, 0, -11)`，再用 **Add Component → Fog City → Interaction**。填写地点名称、提示、对白和距离，保存场景。进入游戏靠近它后按 E 即可阅读。给可阻挡行走的可见道具添加合适的 Collider。

共享改动时，参数在 `CityTuning.asset` 中，摆放和对白在 `FogCity.unity` 中。新导入的模型、贴图与对应的 `.meta` 文件也一起共享。

## 操作

| 操作 | 按键 |
| --- | --- |
| 移动并转向 | W、A、S、D |
| 跳跃 | 空格 |
| 就近交互、结束对话 | E |
| 暂停、返回 | Esc |
| 帕特里克的眼睛看向指针 | 移动鼠标 |

可以从哨站朝路牌走，沿西侧的钟桥到礼拜堂找苔痕，再沿东侧的木桥回集市。当前原型使用一个本地测试存档。暂停可手动存档，标题菜单可继续。新开旅程前有覆盖确认。

项目方向见 [当前确认事项](docs/00_CURRENT_DECISIONS.md)。验证情况和剩余工作见 [开发进度](docs/PROGRESS.md)。
