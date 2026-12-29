# AGENTS.md

给人和 AI 用的工程地图与约定。**这里不记流水账**：谁改了什么看 `git log` / `git diff`，要做什么看设计文档。

## 这是什么工程

Unity 6000.6.x + URP + 新输入系统，一个 2D 横版叙事游戏（《满分宝典》）。
没有 asmdef：`Assets/Scripts/` 全在 Assembly-CSharp，`Assets/Editor/` 在 Assembly-CSharp-Editor，加脚本直接放进去。
Build Settings 里启用了 `Assets/Scenes/Bootstrap.unity`、`Assets/Scenes/Act01_Ceremony.unity`、`Assets/Scenes/Campus.unity`、`Assets/Scenes/FreshmanExam.unity`、`Assets/Scenes/SophomoreCorridor.unity`、`Assets/Scenes/JuniorFactory.unity`、`Assets/Scenes/JuniorMoon.unity` 和 `Assets/Scenes/JuniorMoonV15.unity`。当前月亮试玩请直接打开v15场景；两版构建条目已核对实际落盘。考试关、循光回廊、流水线见习与月亮观测均可独立Play，尚未接入 `GameFlow` / `StoryNode`；`Assets/Scenes/SampleScene.unity` 已禁用。

## 目录与职责

| 位置 | 负责 |
|---|---|
| `Assets/Scripts/Core/` | `GameFlow` 常驻串场、`ChapterTransition` 黑幕/标题转场、`CheckpointStore` 存档、`StageUI` 屏幕 UI 建法与坐标约定 |
| `Assets/Scripts/Act01/` | 毕业典礼一幕。唯一入口 `Act01Director`；台词全部在 `Act01Lines`；`Act01VisionSequence` 管镜头/幕布/灯光/录像；其余组件各管一件事 |
| `Assets/Scripts/Campus/` | 校园横向探索。`CampusExplorer` 统一收输入，其余为相机、HUD、互动点、步态 |
| `Assets/Scripts/Handbook/` | 代码建的书本 UI：`HandbookController` 状态机 + 视图/纸张弯曲/数据 |
| `Assets/Scripts/Exam/` | 大一考试关（界面按美术新设计稿）。`ExamData` 文案/词库/地图、`RoadPuzzle` 与 `SearchPuzzle` 纯逻辑、`ExamUI` 界面、`ExamDirector` 输入与状态机；素材在 `Assets/Art/Resources/Exam/` |
| `Assets/Scripts/Corridor/` | 大二A循光回廊。`CorridorModel`保留v11规则与地图；`CorridorGraphic`程序占位场景；`CorridorUI`情境式HUD；唯一入口`CorridorDirector`。交接见 `Docs/Sophomore-Corridor-Handoff.md` |
| `Assets/Scripts/Factory/` | 大三A流水线见习。按确认的v9移植俯视工厂；`FactoryModel`生产规则、`FactoryLayout`逻辑/展示路线、`FactorySession`现场状态、`FactoryGraphic`占位绘制、`FactoryUI`工单/CRT终端、唯一输入入口`FactoryDirector`。交接见 `Docs/Junior-Factory-Handoff.md` |
| `Assets/Scripts/Moon/` | 大三B旧目镜HUD v5保留版，场景`Assets/Scenes/JuniorMoon.unity`；保留旧存档与回归，不再作为新移植基线，见 `Docs/Junior-Moon-Handoff.md` |
| `Assets/Scripts/MoonV15/` | 大三B当前批准基线：正后方行走镜头v15。原生2.5D屋顶、朝外设备与方向占位人物，独立场景`Assets/Scenes/JuniorMoonV15.unity`；用户已认可当前试玩；规则2883项、运行217项、开场60项、镜头1046样本、屋面484840项通过，视觉1:1尚未完成。试玩/验证见 `Docs/Junior-Moon-v15-Implementation.md`，正式美术需求见 `Docs/Junior-Moon-v15-Art-Handoff.md` |
| `Assets/Scripts/Characters/` | 公共学生角色逐帧播放接口；不接管移动/输入。素材在 `Assets/Art/Characters/Student/`，示例Prefab在 `Assets/Prefabs/Characters/`，交接见 `Docs/Student-Animation-Handoff.md` |
| `Assets/Editor/` | Tools 菜单工具；Act01场景维护与考试预览按各自范围执行，`StudentAnimationAssets`提供公共角色资源首次生成及自检 |
| `Assets/Art/`、`Assets/Audio/` | 模型、网格、材质（含 `VelourVelvet` 幕布 shader）、贴图、音频 |

## 约定（现在是这样的，改之前先确认）

- **UI 全部代码建**：`StageUI.Rect/Paint/Label`，屏幕坐标按 1600×900；考试关例外，自己用 1920×1080 的 Overlay Canvas（`ExamUI`）。流程Prefab为`Assets/Prefabs/GameFlow.prefab`；公共角色示例为`Assets/Prefabs/Characters/Student.prefab`和`Assets/Prefabs/Characters/StudentTopDown.prefab`，尚未替换各关角色。考试素材走`Resources.Load`，公共角色通过Prefab/Animator显式引用。
- **循光回廊**：玩法以v11为准，本轮止于回廊解谜和A/B出口反馈。地图全屏等比取景、HUD直接叠加，横向1040、纵向随窗口比例变化，原型地图坐标向下为正；只在亮处行动。镜子操作时才展开底部浮层，不挤压地图，记录/暂停冻结模拟，重开要确认。开场Y=600无月光，镜头下移到Y>980后在视野外完成变化，返回上层时已稳定；跳过开场同样处理，不弹支路提示。人物与地图绘制分层、静止不重建网格。保留原型风格，缺失正式动作不能当已完成。星星/记录仅保存本轮运行，不决定全局路线结算。自检用`Tools/循光回廊/自检规则`、`Tools/循光回廊/自检连续通关`、`Tools/循光回廊/自检全屏布局`和`Tools/循光回廊/自检上层布置`。
- **流水线见习**：以 `Docs/Prototypes/JuniorFactory-v9.html` 中实际运行的 `FactoryV5` 为准，不混入旧版横版/批次模拟器。2000×1400俯视世界、1600×900界面等比留边；逻辑路线长度与展示映射不同。四终端、七机独立配置/启停，靠近F操作；总电闸保留现场，终端/手册暂停。扫描只输出单字段，缺字段等待而非else；A/B槽不预设类型，已分流不重判，已开始批次保留程序快照，每箱入运输带取速度快照，参数变更不清空在途物料。仅局部清理。工单开场给完整规格，30份合格后到04终端确认，不强制先失败。不接剧情/宝典/大三B/全局星星存档。自检菜单为`Tools/流水线见习/自检原型与规则`、`自检界面布局`及Play中的`自检运行输入与现场通关`；运行检查会重置当前试玩订单，详见交接。
- **公共角色动画**：18张448×448帧、100 PPU、11段循环动画；常规视角脚底pivot(224,16)，俯视中心pivot(224,224)。右向镜像左向，俯视仅一个原画朝向且Run回退Walk；跳跃/受击/爬梯尚未交付。`StudentAnimationPlayer`只播放视觉，UI Image不能直接用SpriteRenderer绑定动画。原图与提取清单保留在Sources，日常自检用`Tools/角色动画/自检公共学生动画`，不要重建已有GUID。
- **考试关字体与适配**：全部文字使用思源黑体中文 TMP SDF，通过 `ExamDirector.interfaceFont` 绑定。两题各9行中文伪代码，仅保留必要冒号，以四个ASCII空格的实际宽度逐层缩进；正文与槽位统一24号、常规字重，行高40，不自动缩字，不显示花括号、分号或多余圆括号。背景、网页、键盘共用居中1920×1080设计根节点，CanvasScaler Expand完整等比显示，非16:9留边；运行背景用`Exam_LabMonitor_Clean`。
- **考试关拖拽与词条分组**：悬浮块沿用原键帽字号、字重，自适应文字宽度；以按下时在原键帽上的归一化抓取点作为悬浮块pivot，不加右下偏移，只在屏幕边缘限位。「前方平路被挡」放第三行右侧，第二行原位置恢复物理键。
- **考试关键盘与调试**：`ExamUI.Keyboard.cs`用108配列骨架，中文宽词条键帽覆盖主键区键组；键盘仅含词库交互，不放撤销、调试按钮、操作说明或页脚。两题共用屏幕内五按钮操作区：单步、暂停/继续、预测开关，撤销填词、运行/继续/重新运行。没有返回编辑按钮；暂停或结束后可直接改词，修改会重置旧模拟。第一题单步逐段画路、再逐段验证通行，第二题每步处理一个位置，速度固定每步0.18秒。美术补件交接见`Docs/Exam-Art-Handoff.md`。
- **考试关状态素材**：题签使用`Exam_Tab_Flush_Default/Hover/Selected`，原素材内取210×47不透明区域；按网页蓝栏第1至47行定位（顶部616/620、高47×616/620），首签底板左缘5×1139/1152≈4.944、宽约233.056，第二签x=238、宽228，间隔0；首签文字和图标保持原屏幕位置，不覆盖外框。不要再按容器48高认定可见边缘齐平。新版网页底图GUID不变。非词库键固定`Exam_Button_Locked`；可交互词库默认/悬停/按下使用`Exam_Key_BlueNormal/BlueHover/BluePressed`，恢复柔和蓝底白字，键位尺寸不变。悬停金边、选中持续金底、选中按下和文字下沉保留，运行锁定。原PNG均保留。结果图标未运行隐藏、运行旋转、暂停静止，不代替文字反馈。
- **考试关角色与槽位**：原整表已提取`Exam_Side_Idle/Walk1/Walk2`，按实际位移播放、暂停冻结、结束侧向待机，脚底锚点统一。槽位复用`Exam_Slot_Fit_Normal/Locked/Selected`，保留金色提示。`Exam_Tile_Join`仅用于起终点楼明暗分界，不改碰撞。不要重复要求美术补交这三项。
- **Unity预览清晰度**：高DPI下先检查Game视图是否启用Low Resolution和大于1的Zoom。曾实测低分辨率+1.5倍Zoom把1270×714放大显示；关闭低分辨率、Zoom=1后RT为1588×893。Editor预览缩放不等于Player画质，不能靠继续换字体补救二次放大。
- **输入直接读** `Keyboard.current` / `Mouse.current`（新输入系统），不用 `EventSystem` 的 uGUI 事件；`CampusExplorer` 里引用 `EventSystem.current` 只是为了不让点 UI 时误触场景。
- **每个场景一个入口**：由 Director 驱动整段流程，不让多个组件各自监听输入、各自启动剧情。
- **预览不改场景**：`Tools/Act01/预览/*`、`Tools/满分宝典/校园翻页预览` 用 `SessionState` 决定下一次 Play 的起点，退出后恢复原场景；预览不读写存档。直接 Play `Act01_Ceremony` 或 `Campus` 时，`GameFlow` 会自动补上 `GameFlow.prefab`（`RuntimeInitializeOnLoadMethod`）。
- **存档**：编辑器里写 `Library/University-Checkpoint.json`，发布写 `persistentDataPath/checkpoint.json`。`StoryNode` 目前只有 `OpeningGraduation` 和 `FreshmanArrival`，加节点要同步 `GameFlow` 的入口判断。
- **`Tools/Act01/场景维护/*`** 只在 `Act01_Ceremony` 且非播放时可用，带 Undo 和失败回滚。重跑前先看 `Act01Setup` / `Act01Layout`：灯光、站位里有手调参数，会被批量覆盖。
- **材质参数用 MaterialPropertyBlock**（如幕布的 `_Opening` / `_OpenedAt`），不要改共享材质资产。

## 容易踩的点

- 改 Act01 先读 `Act01Director` 的 `Phase` 顺序和 `Finished` 事件；`Act01VisionSequence.Prepare` 会快照灯光强度，配合 `RestoreLighting`。
- `Host_Shirt` 属于观众席，`Act01Layout.HostParts` 不含它；台位由 `Act01Layout` 的常量（`PodiumZ`、`PlayerStart`）决定。
- `StageUI` 的字体、字号、颜色是礼堂、投影、录像、转场的公共约定，改一处影响全部。
- 宝典的预览样张只在「编辑器里直接 Play 校园」时存在（`GameFlow.IsCampusPreview`），正式流程里不能写未来经历。
- 考试关后台输入测试需同时处理`backgroundBehavior`与`editorInputBehaviorInPlayMode`；否则即使命中正确，模拟按下也可能被路由到Editor而非游戏。临时设置测试后必须恢复，不把后台测试失败直接当游戏缺陷。
- `Locus/`、`Packages/com.farlocus.locus/` 和 `Directory.Build.props` 是本机工具/知识库，由 `.gitignore` 排除，不是游戏依赖。不要把本机包的条目带入提交的 `Packages/packages-lock.json`；不要忽略整个 Packages 目录。

## 现在没有的东西

- 没有测试程序集，也没有 asmdef。新增纯逻辑（求解器、状态计算）尽量写成不依赖 UI 的普通类，方便以后补 EditMode 测试。
- 美术仍有少量占位：铅笔、迷宫格子和屏幕按钮可继续完善；题签、键盘状态皮肤、结果图标、侧向角色、代码槽位底图及楼房交接面已接入。具体缺件和已接入项见 `Docs/Exam-Art-Handoff.md`，不要重复要求美术制作。
- 新关卡开工前先定三件事：**场景形态**（2D 整屏还是 3D 场景内嵌界面）、**坐标系**（1600×900 还是 1920×1080）、**素材导入位置与命名**。

## 设计资料在哪

- 仓库交接入口：`Docs/Repository-Handoff.md`（提交范围、排除项、运行验证）、`Docs/Exam-Art-Handoff.md`（考试关美术现状与缺件）、`Docs/Student-Animation-Handoff.md`（公共角色动画接入）、`Docs/Sophomore-Corridor-Handoff.md`（循光试玩、占位美术与验证）、`Docs/Sophomore-Corridor-Art-Handoff.md`（已确认的循光美术需求与样张交付）、`Docs/Junior-Factory-Handoff.md`（v9工厂试玩、操作、原型对照与接入边界）、`Docs/Junior-Factory-Art-Handoff.md`（已认可工厂与CRT方向、分层替换和样张交付）、`Docs/Junior-Moon-v15-Implementation.md`（当前月亮v15试玩与验证）、`Docs/Junior-Moon-v15-Art-Handoff.md`（已认可2.5D屋顶、方向人物缺口、资源分件和样张验收）。
- `Locus/` 是本机知识库，不随仓库交付；队友无需安装 Locus。完整总设计和飞书原始资料需要通过团队渠道另行共享，不要把某位开发者的桌面路径作为仓库运行依赖。

## 给 AI 的规矩

- 先读现状再改：动手前看 `git status` / `git diff`，不要覆盖别人未提交的改动。
- 不重命名或删除序列化字段、类型、方法，除非确认场景、Prefab、UnityEvent 里没有引用。
- 不直接手改 Unity 资产的 YAML；用 Unity API（或 Locus 工具）改。
- 改完要验证：C# 改动要编译通过，场景/资产改动看 Console；共享行为与接入方式变化时同步仓库内的交接文档。本机知识库不代替仓库文档。
