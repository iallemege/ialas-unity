# IALAS Unity Template

固定翼 + 直升机气动植物，接到 Unity `Rigidbody` 上。姿态积分仍是 PhysX。

Unity **2022.3.62f2**，Built-in Render Pipeline。不含任何游戏程序集、BepInEx 或 Harmony。

## 打开

1. Unity Hub → Add → 选本仓库根目录。
2. 打开 `Assets/IALAS/Samples/Playground.unity`。
3. Play。喷气机从 220 m / 120 m/s 开始。

菜单：`IALAS / Create Playground Objects`、`Spawn Sample Jet`、`Spawn Sample Helicopter`。

## 操作

| 键 | 作用 |
| --- | --- |
| WASD / 方向键 | 俯仰 / 滚转 |
| 右键 + 鼠标 | 杆量 |
| Q E | 方向舵 / 尾桨 |
| Shift / Ctrl | 油门（直升机总距） |
| G | 起落架 |
| B | 减速板 |
| 1 / 2 / 3 | 襟翼 |
| Tab | 喷气 ↔ 直升机 |
| R | 重置当前机 |

杆量约定：**后杆 = 抬头**，右杆 = 右滚，右舵 = 右偏。

机体轴：`+Z` 前、`+X` 右、`+Y` 上。`+de / +Cm` 抬头。`+da / +Cl` 右滚（负 ωz）。

## 接到你的机体

**喷气 / 螺旋桨**

1. 根物体 `Rigidbody`（质量用公斤）。
2. `FixedWingCraft`：选 `analog` 书和 `kind`（FCS / 涡 / TVC）。
3. 填 `S`、`span`、`length`、`maxThrust`。
4. 可选 `GearContact`。
5. 场景里放 `CraftInput` + `AeroSettings`。

**直升机**

1. 根物体 `Rigidbody`。
2. `HelicopterCraft`。
3. 子物体 `RotorDisk`：`transform.up` 是桨盘法向。
4. 尾桨：`isTail`，把 `up` 转到侧向。
5. 共轴：两副主桨、`direction` 相反。

`RotorDisk.liftNumber` 吸收了弦长和 ½ρ₀。悬停偏弱就略增大，或提高总距。

## 模拟书

`AnalogId` 短码：`t38` `a10` `b1` `g39` `su27` `ov10` `b2` `f35b` `av8b` `e2` `v22`。

导数来自公开几何上的 NASA TM / DATCOM 级重建，不是某款游戏的面板表。`b1` 带后掠混合。

ISA 密度由世界 Y 当海拔。风在 `AeroSettings.wind`。

## 布局

```
Assets/IALAS/
  Runtime/Aero      模拟书、极线叠加、ISA、质量
  Runtime/Rotor     BEMT、桨叶统计
  Runtime/Craft     固定翼 / 直升机 / FCS / 起落架 / 输入
  Runtime/Sandbox   示例生成、HUD、相机
  Editor            菜单
  Samples           Playground 场景
```

力矩仍由 PhysX 积分。这不是合格的飞行手册模型：无弹性桨叶、无自由尾迹、无铰接挥舞。

## License

MIT. See `LICENSE`.
