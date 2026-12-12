# Drop Hotkey（丢弃快捷键）· Meitou 代码模组

鼠标指向物品格，按 **G** 把它丢到地上。**每一个能正常拖动丢弃的界面都支持**：
角色物品栏、背包、假肢/装备、尸体与倒地者的战利品、箱子、储具、工作台、建筑容器。
**商店/交易界面不生效。**

> Download: see the `Releases` page for `DropHotkey-v0.2.0.zip` (unzip into `Kenshi\mods\`).
> Requires **MeitouClient ≥ 0.27.1**.

## 功能

- 悬停物品格按 **G**：丢 1 个；按住 **Shift**：丢整堆。
- 按键通过 Meitou 原生 `AddKeyAction` 注册，可在 `Settings → Controls` 里重新绑定。
- 覆盖的界面：`inventory` / `bag` / `limbs` / `loot` / `loot-bag` / `storage` / `bench` / `building`（含各自的 `-own` 变体）。
- **偷窃按原版规则**：从别人/尸体身上拿东西会走游戏自己的偷窃判定（被发现就放回）、赃物标记、战利品规则——本模组不自己算概率。
- 商店界面打开时按键直接忽略。

## 实现方式

不自己重写"找物品 / 判偷窃 / 丢地上"，而是复用游戏自己的拖动流程：

```
LiftItem(actor, owner, token, count)   ← 游戏自己的"拿起"
DropHeld                               ← 游戏自己的"丢到地上"
```

所以访问权限、距离、上锁物品、已装假肢、尸体掉落、偷窃判定、赃物标记全部由原版处理。

## 安装

1. 把 `DropHotkey` 文件夹放进 `Kenshi\mods\`（含 `DropHotkey.dll`、`meitou.json`、`DropHotkey.mod`）。
2. 在 Meitou Launcher 里勾选它。
3. 进游戏 `Settings → Controls` 找 **Drop hovered item** 确认/改键（默认 G）。

## 从源码构建

需要 .NET 11 SDK，引用本机 Meitou 程序集（`Private=false`）：

```powershell
dotnet build .\DropHotkey.csproj -c Release -p:MeitouDir="<Meitou>\versions\0.27.1-nightly.20261211.2"
```

输出 `bin/Release/net11.0/DropHotkey.dll`。

## 已知行为

- 从**非玩家拥有的容器**往地上丢，原版拖动本身就不允许（会退回原位），本模组保持一致。
- 尸体/倒地者战利品会走偷窃判定；站立 NPC 的物品会按偷窃成功率判定。
- 若物品正被鼠标"拿在手上"拖动，按 G 会走原版流程处理手上那件——正常游玩时不会发生。

## 版本

- `0.2.0` — 支持所有可拖动界面；改用游戏自身的 `LiftItem` + `DropHeld`；去掉自写的偷窃逻辑。
- `0.1.2` — 仅角色物品栏，其它界面会提示"不在角色物品栏"。
