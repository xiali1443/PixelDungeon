# 像素地牢 0.4

Unity 6000.2.5f1，URP 2D，Windows 中文界面。用 Unity Hub 打开包含 Assets、Packages、ProjectSettings 的 PixelDungeon 文件夹，打开 Assets/Scenes/SampleScene.unity 并按 Play。房间、通道和墙面由脚本在运行时生成，地形不可破坏。

## 怎样通关

在安全的入口房出生，初始装备只有矿工短剑。按住 Tab 打开纯图标地图并暂停战斗。青色框标记当前位置。法师是入口，剑是普通战斗，斧是精英，金箱是宝箱，紫框书本是未揭晓的遭遇，红框大门或首领是本小关终点。商人出现后显示金币，伏击中显示骷髅，胜利后显示战利品。已清理的战斗房图标会变暗。按住 H 查看种子、镜返状态及装备。进入战斗房后门会暂时封闭，击倒所有敌人即可通行。

| 大关 | 小关 | 最后一关的首领 |
|---|---|---|
| 失落矿坑 | 1-1 至 1-3 | 岩窟巨魔 |
| 霜辉遗城 | 2-1 至 2-3 | 永冻巨像 |
| 熔火深渊 | 3-1 至 3-3 | 焚星魔君 |

每小关有 12 至 18 个房间。前两个小关的终点由守卫把守，第三个小关由大型首领把守。击败终点敌人后可折返搜寻支路，在终点中央按 E 才结束小关。选择一项强化后，生命恢复 1 点，上限 6 点，装备、金币和强化延续到下一关。召唤物、临时增益和护盾会重置。普通清房不触发强化。全程共 8 次三选一，击败 3-3 的焚星魔君直接结算。

每小关都有一个宝箱房和一个遭遇房。宝箱提供两件武器，任选其一。遭遇房进入后才揭晓结果，每个大关保证有商店和伏击两种遭遇。商店出售两件武器和一份恢复 3 点生命的药水。击败伏兵额外获得 8 金币，还有一次武器二选一。拾取时优先填入空槽，满槽后自行选择替换位置，确认购买时才扣款。

## 操作

| 输入 | 效果 |
|---|---|
| WASD 和鼠标 | 移动和瞄准 |
| 左键 | 按住攻击，召唤和增益点击一次激活 |
| 1、2、3 | 切换已装备武器，面板中选择对应卡片，也可点击卡片 |
| 空格 | 沿移动方向冲刺，静止时沿瞄准方向冲刺 |
| Q | 雷潮攻击附近可见敌人，清除身边敌方弹幕并短暂无敌 |
| E | 靠近宝箱、商人、战利品或出口后互动 |
| E 或 Esc | 在交易、拾取或替换面板中返回 |
| 按住 Tab 或 H | 查看地图或装备说明 |
| R 或 T | 换种子开新局，或沿用种子从 1-1 重来 |

## 近战斩弹与镜返

开局的矿工短剑和其余四件近战武器都能斩落敌方弹幕。鼠标瞄准来弹，在敌弹进入挥击范围时攻击即可。斩弹仅在挥击前段有效，收招和切换武器后无法继续抵挡。月弧刃仅近身斩击可以挡弹，飞出的剑气不会挡弹。烬轮战镰的环扫能兼顾身后。

通过 1-1 后，三选一中必有一次「镜返」。跳过后仍有机会随机出现，选择后本局不重复出现。选中后，近战斩到的敌弹变为青绿色，沿来路飞回，可击伤敌人和首领。Q 雷潮仍会直接清除附近敌弹。

## 武器

| 类别 | 装备 | 特点 |
|---|---|---|
| 近战 | 矿工短剑、陨铁战斧、月弧刃、霜针、烬轮战镰 | 连斩、重击击退、剑气、快速突刺、环身横扫 |
| 激光 | 极光线圈、双生棱镜 | 按住左键持续照射，单束穿透或双束交叉，墙面阻挡光束 |
| 弹幕 | 流星连发器、赤羽法杖、鸣雷权杖、暮影魔典 | 连射光弹、扇形火羽、小范围落雷、穿透首个敌人的暗影弹 |
| 召唤 | 夜巡魔印、星灵契约 | 召唤小恶魔或星灵自动攻击，持续 14 秒，换武器后仍生效，同时保留一只 |
| 增益 | 赤焰战歌、翠玉守护 | 攻速提高 60% 持续 6 秒，或恢复 1 点生命并抵挡两次伤害。切换武器保留效果，两件共用冷却 |

## 开发与检验

- FloorPlan.cs 控制房间拓扑、房型与障碍物。MineArt.cs 绘制地面、墙面和灯光。MineRun.cs 负责房间进入、寻路、镜头和运行状态。Inspector 的 Seed 为 0 时随机生成，非零时使用指定种子。
- Campaign.cs 管理关卡、交易与装备。Arsenal.cs 定义武器，Battle.cs 处理敌人、弹幕、受击与首领行为。Perks.cs 处理通关强化，Hud.cs 绘制界面。
- 将 Tests/Check.cs 与 Assets/Scripts/FloorPlan.cs 一同编译为控制台程序运行。测试覆盖 1000 个种子的 9000 张地图，检查可达性、可复现性、终点和特殊房配置。
- 在编辑器停止播放时打开 SampleScene，保持 Game 窗口可见，选择 Ember Mine → Run combat checks。测试结束后自动退出播放，在控制台查找 [V4] QA PASS。截图位于 Temp/MineChecks。此测试会直接进入目标房间并调用战斗逻辑，验证 15 件武器、斩弹方向和时机、镜返伤害、切换武器、穿透、落雷、九关流程和装备交互，完整难度仍需人工试玩评估。
- 当前为 Unity 试玩工程，使用 Windows 系统中文字体。未制作独立发行包。木箱、柱子和地面杂物只作装饰，砖墙提供掩护。

## 素材来源

工程仅供个人学习。请保留包内作者说明。公开提交前检查各包授权，避免把禁止再分发的素材原文件作为独立资源发布。所有链接对应实际下载的作者页面。

| 作者与资源 | 接入内容 |
|---|---|
| [0x72 · DungeonTileset II v1.7](https://0x72.itch.io/dungeontileset-ii) | 地板、墙面、角色、怪物、首领、宝箱与 HUD，CC0 |
| [DantePixels / @pixelahead · Weapons Asset](https://dantepixels.itch.io/weapons-asset-16x16) | 快剑，保留普通和选中图集 |
| [Pixel Echoes · Melee Pack](https://pixelechoes.itch.io/16x16-melee-pack) | 蓝色重斧 |
| [AystarGames · Micro Pixel Art](https://aystargames.itch.io/16x16-micro-pixel-art-gun-pack) | 流星连发器图标和持握外观，CC0 |
| [Sprite Kitchen · Combat Essentials](https://spritekitchen.itch.io/combat-essentials-free-pixel-art-vfx-pack) | 斩击、火花、冲刺和元素命中，按原点和 24 fps 播放 |
| [yema7582 · Tiny Pixel FX Vol.1](https://yema7582.itch.io/tiny-pixel-fx-vol1) | 光环、拾取、击败、闪电和施法提示，CC0 |
| [Pixogen · Pixel Art RPG VFX Lite](https://pixogenassets.itch.io/pixel-art-rpg-vfx-lite) | 8 套竖排动画用于雷潮、重斧、受击、补给、宝箱、施法和清场 |
| [Shade · 16×16 Weapon RPG Icons](https://opengameart.org/content/16x16-weapon-rpg-icons) | 钢、铁、铜、金四张图集，武器持握、装备和精英标记，CC0 |
| [Shade · 16×16 Assorted RPG Icons](https://opengameart.org/content/16x16-assorted-rpg-icons) | 宝箱、书本、剑、护甲和药水图标，CC0 |
| [Cethiel · Weapon Slash](https://opengameart.org/content/weapon-slash-effect) | 霜针和烬轮战镰的蓝色突刺、火焰环扫，各 6 帧，CC0 |
| [Luis Zuno / ansimuz · Gothicvania Magic Pack 9](https://opengameart.org/node/137168) | 斩弹电光、落雷、暗影与火焰命中，CC0，保留作者说明 |
| [CodeManu · Pixel FX Pack](https://opengameart.org/content/pixel-fx-pack) | 第 5、6 张特效图集，用于开启出口与反弹命中，CC0 |

资源位于 Assets/PixelPacks。运行时图像在其 Resources/Mine 子目录。只使用原包的图片和说明文件，不需要运行下载包中的程序。


