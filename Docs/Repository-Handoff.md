# 仓库推送与队友交接

## 本次交付范围

- 大一考试关：`Assets/Scenes/FreshmanExam.unity`，两题界面、词条编辑、画路与搜索模拟。
- 大二A循光回廊：`Assets/Scenes/SophomoreCorridor.unity`，v11回廊解谜、情境式HUD与A/B出口反馈；缺失美术暂用程序图形，详见`Docs/Sophomore-Corridor-Handoff.md`。
- 大三A流水线见习：`Assets/Scenes/JuniorFactory.unity`，按确认的v9移植俯视工厂、完整工单与CRT终端；详见`Docs/Junior-Factory-Handoff.md`。当前为获用户认可的独立试玩，按授权随工厂分支交付；未接入主流程。
- 大三B把月亮留在纸上：用户已认可当前正后方行走镜头v15试玩，并授权美术交接与功能分支推送。入口`Assets/Scenes/JuniorMoonV15.unity`；规则2883项、运行217项、开场60项、镜头1046样本、屋面484840项通过，详见`Docs/Junior-Moon-v15-Implementation.md`及`Docs/Junior-Moon-v15-Art-Handoff.md`。沿用分支名`feature/junior-moon-v5`，实际新基线是v15，不直接更新main。旧场景`Assets/Scenes/JuniorMoon.unity`保留；两版个人存档／照片不随仓库分发。
- 公共学生动画：18张清理帧、11段动画、两套控制器与两个示例Prefab；尚未替换已有校园/考试关角色。
- Unity版本：6000.6.7f1，URP、新输入系统。
- 队友无需安装Locus。本机Locus工具和知识库不随游戏仓库分发。

## 美术交付入口

以下历次产出的文档均随本分支保留，不需要另找本机资料：

| 范围 | 交付文档 |
|---|---|
| 大一考试关 | [美术补件与交接清单](Exam-Art-Handoff.md) |
| 大二A循光回廊 | [美术资源需求](Sophomore-Corridor-Art-Handoff.md) |
| 公共学生人物 | [动画接入、现有动作与缺口](Student-Animation-Handoff.md) |
| 大三A流水线见习 | [美术交付与替换边界](Junior-Factory-Art-Handoff.md) |
| 大三B把月亮留在纸上 | [v15美术需求与样张交付](Junior-Moon-v15-Art-Handoff.md)；[v15试玩、验证与缺口](Junior-Moon-v15-Implementation.md)；[旧v5资源维护说明](Junior-Moon-Art-Handoff.md) |

已有文档中的“可选完善”不表示全部需要重画；按各关已接入项、缺件和待审样范围执行。毕业典礼／校园尚无本轮产出的独立美术交付专文，不把未确认的需求补写成已定任务。

## 建议提交（包含各文件及文件夹的.meta）

| 路径 | 说明 |
|---|---|
| `.gitignore` | 已添加Locus本机目录忽略规则；不是忽略整个Packages目录 |
| `AGENTS.md` | 工程地图、现状与约定；供人和AI共同参考，不是Locus专属文件 |
| `Docs/Exam-Art-Handoff.md` | 考试关已接入素材、美术缺件与验证范围 |
| `Docs/Student-Animation-Handoff.md` | 公共角色动画使用、来源、导出与限制 |
| `Docs/Repository-Handoff.md` | 本交接清单 |
| `Docs/Sophomore-Corridor-Handoff.md` | 循光操作、占位素材需求、验证和边界 |
| `Docs/Sophomore-Corridor-Art-Handoff.md` | 已确认的美术交接基线、分件清单、照明目标、样张验收与待队友确认细项 |
| `Assets/Scenes/SophomoreCorridor.unity` | 独立大二A场景及.meta |
| `Assets/Scripts/Corridor/` | 回廊规则、占位绘制、HUD和输入入口；含同级.meta |
| `Assets/Editor/CorridorTools.cs`、`Assets/Editor/CorridorTraversalVerification.cs`、`Assets/Editor/CorridorUpperLayoutVerification.cs` | 场景入口；168项规则、76项连续A/B通关、2412项全屏布局及9928项上层演出光带检查；含.meta |
| `Docs/Junior-Factory-Handoff.md` | v9工厂试玩入口、现场操作、规则/布局/输入检查与未接入范围 |
| `Docs/Junior-Factory-Art-Handoff.md` | 已认可的工厂与CRT方向、原型资源现状、替换分层、人物限制及样张验收 |
| `Docs/Prototypes/` | 已确认的工厂v9原型、参考检查点生成器及JSON；游戏运行不需要Node.js |
| `Assets/Scripts/Factory/`、`Assets/Scenes/JuniorFactory.unity` | 工厂运行脚本、独立场景及所有.meta |
| `Assets/Editor/FactoryTools.cs`、`Assets/Editor/FactoryChecks.cs`、`Assets/Editor/FactoryReplicaChecks.cs`、`Assets/Editor/FactoryReadabilityChecks.cs`、`Assets/Editor/FactoryFeedbackChecks.cs`、`Assets/Editor/FactoryCrtChecks.cs`、`Assets/Editor/FactoryPlayChecks.cs` | 工厂入口、规则、界面、可读性、边框与动效、CRT、运行输入检查，含.meta |
| `Assets/Art/Factory/` | 原型导出图层、图集、字体、CRT shader/材质与许可证，含同级及各子项.meta |
| `Assets/Art/Resources/Exam/Exam_CharacterWalk.png.meta` | 修复三张侧向切片负坐标；原有效Sprite标识保留 |
| `Assets/TextMesh Pro/Fonts/LiberationSans.ttf.meta` | 字体导入配置由版本2升级到4；GUID保留 |
| `Assets/Scenes/FreshmanExam.unity` | 挂载ExamDirector并引用正式字体的考试场景 |
| `Assets/Scripts/Exam/` | 考试界面、输入与两题纯逻辑 |
| `Assets/Art/Resources/Exam/` | 运行时Resources.Load所需资源；即使没有场景直接引用也不要漏交 |
| `Assets/Art/Fonts/` | 思源黑体原字体、SDF、README及OFL许可证 |
| `Assets/TextMesh Pro/` | TMP所需资源、字体、材质与shader；不要当缓存排除 |
| `Assets/Scripts/Characters/` | 公共动画播放组件，不接管输入、移动或碰撞 |
| `Assets/Art/Characters/` | 帧、动画、控制器、材质、来源整表及提取清单；Sources不是运行依赖，但本次建议保留以便维护 |
| `Assets/Prefabs/Characters/` | Student与StudentTopDown示例Prefab |
| `Assets/Editor/ExamMenu.cs` | 考试关打开入口与逻辑自检 |
| `Assets/Editor/ExamLayoutPreview.cs` | 多分辨率界面预览导出 |
| `Assets/Editor/ExamTypographyPreview.cs` | 字体预览工具；非运行必需，可随维护工具一起交付 |
| `Assets/Editor/StudentAnimationAssets.cs` | 公共动画首次生成与资源自检；已有资源不要重新生成 |
| `Tools/CharacterAnimation/extract_frames.py` | 可重现帧提取；仅重提取时需要Python和Pillow，运行Unity游戏不需要 |
| `ProjectSettings/EditorBuildSettings.asset` | 已核对磁盘包含考试、循光、工厂和月亮v5／v15；不代表接入GameFlow或已构建Player |
| `Docs/Junior-Moon-v15-Implementation.md`、`Docs/Junior-Moon-v15-Art-Handoff.md` | 当前月亮v15试玩、验证、正式美术需求及样张验收 |
| `Docs/Junior-Moon-Handoff.md`、`Docs/Junior-Moon-Art-Handoff.md` | 旧v5历史说明与共享图集维护边界，不作为新制作基线 |
| `Assets/Scripts/Moon/`、`Assets/Scripts/MoonV15/`、`Assets/Scenes/JuniorMoon.unity`、`Assets/Scenes/JuniorMoonV15.unity`、`Assets/Art/Moon/` | 新旧两版源码、场景、54源图层／图集、v15方向占位与Shader；包括各级.meta，不依赖Library |
| `Assets/Editor/Moon*.cs`、`Assets/Editor/MoonV15*.cs` | 两版菜单、资源、规则／运行、v15镜头／屋面／进入检查及编辑器帧率恢复；包括.meta |
| `Tools/Moon/`、`Docs/Prototypes/JuniorMoon-v5*`、`Docs/Prototypes/JuniorMoon-v15*`、`Docs/Prototypes/Verify-JuniorMoon-*.cjs` | v15为当前基线，v5保留；图集维护与观测／镜头检查点生成，工具维护需Python/Pillow、Node或本机Chrome，Unity运行无需这些工具 |

上述新增Assets目录的同级.meta也要提交，例如`Assets/Scripts/Exam.meta`、`Assets/Art/Characters.meta`、`Assets/Art/Resources/Exam.meta`、`Assets/TextMesh Pro.meta`。不要重新生成或遗漏GUID。

字体SDF不是缓存，不能为减小提交而删除；循光与工厂新增用字会使动态SDF字形数据增长，需审阅并提交必要增量。此前工厂交付已包含必要思源字体资源。本轮月亮发布复用HEAD中已跟踪的思源原字体和动态SDF；当前本机共享SDF差异为字表／图集清理，不属于月亮新增资源，和工厂字体、LiberationSans回退改动一起保留在本机而不暂存。是否采用Git LFS应沿用团队规则，本轮未更改LFS或历史。

## 不提交

- `Locus/`：本机配置、设计/记忆知识库；已加入.gitignore。
- `Packages/com.farlocus.locus/`：本机嵌入工具包；已加入.gitignore。
- `Directory.Build.props`：本机Locus生成文件；已加入.gitignore。
- `Library/`、`Temp/`、`Obj/`、`Logs/`、`UserSettings/`、构建产物、自动生成的.sln/.csproj等：已有忽略规则。
- `Library/Locus/tmp/`中的截图、接触表、测试缓存，以及编辑器临时存档，均不提交。交接文档提到这些路径仅表示本机验证记录，不是缺失的运行依赖。

不要删除本机Locus目录来实现排除；忽略即可。不要使用`git add -f`把本机工具重新加入。

## 需要单独筛选的现有配置改动

### Packages/packages-lock.json

该文件本身应继续由Git跟踪，不要加入.gitignore，也不要忽略整个Packages目录。

本轮检查时，工作区相对HEAD的差异是：新增本机`com.farlocus.locus`条目，移除`com.unity.editorcoroutines`和`com.unity.nuget.newtonsoft-json`条目；`Packages/manifest.json`没有改动，也没有Locus依赖。本次游戏代码未引入需要修改manifest的新包。

**本次最小提交建议：不暂存当前锁文件改动，保留远程已有锁文件。** 不要把含本机Locus条目的工作区版本直接提交。若团队决定更新包解析结果，应在不含本机嵌入包的独立工作副本中用Unity重新解析、检查并提交干净的锁文件。不要为清理而删除仍在使用的本机工具包。

### ProjectSettings/ProjectSettings.asset

当前唯一实质差异为`runInBackground: 0 → 1`。它会改变游戏失去焦点后的运行行为，不是考试关资源的必要依赖。建议本次不勾选；若团队明确要后台持续运行，再单独提交。不要为处理这一项覆盖其他人的配置改动。

### 其他本机设置

以下配置及共享字体可能已被Unity自动更新。本轮月亮提交不纳入这些本机差异；不为工作区干净而恢复或删除它们：

- `Assets/Art/Factory/PrototypeV9/Fonts/`的本机SDF变化
- `Assets/Art/Fonts/SourceHanSansCN/SourceHanSansCN-Regular-SDF.asset`的本机动态字表清理
- `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset`
- `Assets/Settings/PC_RPAsset.asset`
- `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`
- `ProjectSettings/GraphicsSettings.asset`
- `ProjectSettings/ProjectAuditorSettings.asset`
- `ProjectSettings/QualitySettings.asset`
- `ProjectSettings/ShaderGraphSettings.asset`

同样排除`Assets/_Recovery/`及其.meta。不为列表干净就恢复、删除或重新生成这些资产。

## 队友接手后怎么检查

1. 使用Unity 6000.6.7f1打开工程，等待导入和编译。工程不依赖任何开发者桌面的美术目录；必要源图已包含在Assets中。
2. 直接打开`Assets/Scenes/FreshmanExam.unity`并Play，或通过`Tools/考试关/打开考试关场景`进入。
3. 运行`Tools/考试关/自检两题逻辑`，试玩两题的选词、拖拽、单步、暂停/继续、修改后重置、成功/失败反馈；检查中文和素材是否缺失。
4. 公共角色入口为`Assets/Prefabs/Characters/Student.prefab`与`Assets/Prefabs/Characters/StudentTopDown.prefab`；运行`Tools/角色动画/自检公共学生动画`，具体接口见动画交接说明。
5. 在16:9与4:3窗口查看等比缩放和留边；不要把高DPI下Game窗口的二次放大误认为素材质量问题。
6. 打开`Assets/Scenes/SophomoreCorridor.unity`试玩循光；运行`Tools/循光回廊/自检规则`、`Tools/循光回廊/自检连续通关`、`Tools/循光回廊/自检全屏布局`和`Tools/循光回廊/自检上层布置`。地图全屏、HUD叠加；月光在开场镜头离开上层后变化，再次到达时已稳定。上层仅必要演出光带亮起，其余背景保持黑暗；月光穿过亮区仍保留冷色层次。美术先看`Docs/Sophomore-Corridor-Art-Handoff.md`，程序与人工验收见`Docs/Sophomore-Corridor-Handoff.md`。

7. 打开`Assets/Scenes/JuniorFactory.unity`或`Tools/流水线见习/打开关卡`试玩工厂。编辑模式运行`自检原型与规则`与`自检界面布局`，工厂Play后运行`自检运行输入与现场通关`（会重置当前试玩订单）。最新864项规则、95项原型复刻交互、502项可读性与接单时序、111项边框／高亮／启动、472项CRT、155项运行检查通过，包含现场配置后自然生产30/30且0异常；不再沿用早期布局数字作为当前版本结果。专项菜单与覆盖见`Docs/Junior-Factory-Handoff.md`，美术见`Docs/Junior-Factory-Art-Handoff.md`。自动推进不等于真人完整通关。

8. 打开`Assets/Scenes/JuniorMoonV15.unity`后Play并开始／继续；每次进入播4.2秒可跳过出门，下一晚／改期不重播；菜单只有继续和操作说明，不再提供清空本版进度入口。编辑模式跑v15原型观测／镜头／连续屋面检查，Play中跑运行输入／每次进入开场检查（自动备份还原现场和存档）。人工检查三连廊、三站固定近景、天气／改期、实拍与整理作品，详见v15两份交接。旧v5可单独打开回归，不把其存档拷入v15。

## 交接边界与剩余工作

- 月亮v15为已获认可的独立2.5D试玩，正式方向人物仍缺；舞台运行时生成，尚无可逐件替换的正式Prefab。字体／纸面／天空等细节、多尺寸、独立Player、无本机工具干净克隆和当前D3D12性能尚未全部验收。不接NPC／剧情／宝典／全局存档／GameFlow，未宣称整场1:1完成。

- 流水线见习只交付独立v9玩法；地面、设备与终端已使用原型导出图层及原生动态表现，人物仍为程序占位，尚未接入正式人物或团队重制美术；未接NPC、剧情、宝典三路线、大三B隐藏入口、全局星星、存档或GameFlow。未做独立Player与干净克隆验证。
- 循光回廊本轮只做解谜与两个出口反馈，尚未接入分享会剧情、观星玩法、GameFlow和全局存档；当前场景与人物为占位表现。
- 考试场景已可独立运行，但尚未接入GameFlow/StoryNode正式流程；本轮不含交卷/成绩页、宝典HUD或存档流程接入。
- 明确美术缺件是透明底铅笔；迷宫墙体/通路皮肤、搜索状态样式和屏幕按钮为可选完善，详见美术清单。
- 公共动画已有待机/行走/跑步；右向镜像左向，俯视只有一个原画朝向且Run回退Walk。跳跃、受击、爬梯未制作成动画。
- 已有Editor编译、两题交互及动画检查记录；循光已构建独立Development Player并完成定向动作重放，但不是完整人工通关。尚未进行无Locus全新克隆验证；各关具体覆盖范围见各自交接文档，合并后建议团队补做干净环境检查。
- 完整总设计仍需通过团队渠道共享；不把本机Locus知识库或桌面路径当作队友已获得的共享资料。

## 提交/推送前

1. 按上面的应提交清单逐项暂存，不要未审查就执行`git add .`。
2. 执行`git diff --cached --name-status`，确认没有Locus本机目录、缓存或不想交付的配置。
3. 执行`git diff --cached --check`检查空白/冲突标记；再用`git diff --cached -- Packages/packages-lock.json ProjectSettings/ProjectSettings.asset`复核配置范围。
4. 可执行`git diff --cached --name-only -- Locus Packages/com.farlocus.locus Directory.Build.props`，预期没有输出。
5. 检查场景、脚本、字体、Resources素材和.meta是完整的一组，再创建本地commit。
6. 循光`e20a173`和工厂`edfe813`已分别推送对应功能分支。本轮在工厂提交上发布`feature/junior-moon-v5`（保留历史名，内容为v15＋旧v5＋美术交接），不直接更新main、不强推、不重复发布其他分支；创建PR前核对最新main与既有功能分支合并状态，不以本机旧main判断远端状态。
