# 仓库推送与队友交接

## 本次交付范围

- 大一考试关：`Assets/Scenes/FreshmanExam.unity`，两题界面、词条编辑、画路与搜索模拟。
- 公共学生动画：18张清理帧、11段动画、两套控制器与两个示例Prefab；尚未替换已有校园/考试关角色。
- Unity版本：6000.6.7f1，URP、新输入系统。
- 队友无需安装Locus。本机Locus工具和知识库不随游戏仓库分发。

## 建议提交（包含各文件及文件夹的.meta）

| 路径 | 说明 |
|---|---|
| `.gitignore` | 已添加Locus本机目录忽略规则；不是忽略整个Packages目录 |
| `AGENTS.md` | 工程地图、现状与约定；供人和AI共同参考，不是Locus专属文件 |
| `Docs/Exam-Art-Handoff.md` | 考试关已接入素材、美术缺件与验证范围 |
| `Docs/Student-Animation-Handoff.md` | 公共角色动画使用、来源、导出与限制 |
| `Docs/Repository-Handoff.md` | 本交接清单 |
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
| `ProjectSettings/EditorBuildSettings.asset` | 已把考试场景加入构建列表；不代表已接入GameFlow |

上述新增Assets目录的同级.meta也要提交，例如`Assets/Scripts/Exam.meta`、`Assets/Art/Characters.meta`、`Assets/Art/Resources/Exam.meta`、`Assets/TextMesh Pro.meta`。不要重新生成或遗漏GUID。

字体SDF约16.25 MiB，不是缓存，不能为减小提交而删除。是否采用Git LFS应沿用团队规则，本轮未更改LFS或历史。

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

### 当前无实质内容差异的文件

本轮逐字节规范化换行后与HEAD内容一致，Git diff也没有内容变更：

- `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`
- `ProjectSettings/ProjectAuditorSettings.asset`
- `ProjectSettings/QualitySettings.asset`
- `ProjectSettings/ShaderGraphSettings.asset`

可不勾选，不需要为了列表干净就恢复、删除或重新生成这些资产。

## 队友接手后怎么检查

1. 使用Unity 6000.6.7f1打开工程，等待导入和编译。工程不依赖任何开发者桌面的美术目录；必要源图已包含在Assets中。
2. 直接打开`Assets/Scenes/FreshmanExam.unity`并Play，或通过`Tools/考试关/打开考试关场景`进入。
3. 运行`Tools/考试关/自检两题逻辑`，试玩两题的选词、拖拽、单步、暂停/继续、修改后重置、成功/失败反馈；检查中文和素材是否缺失。
4. 公共角色入口为`Assets/Prefabs/Characters/Student.prefab`与`Assets/Prefabs/Characters/StudentTopDown.prefab`；运行`Tools/角色动画/自检公共学生动画`，具体接口见动画交接说明。
5. 在16:9与4:3窗口查看等比缩放和留边；不要把高DPI下Game窗口的二次放大误认为素材质量问题。

## 交接边界与剩余工作

- 考试场景已可独立运行，但尚未接入GameFlow/StoryNode正式流程；本轮不含交卷/成绩页、宝典HUD或存档流程接入。
- 明确美术缺件是透明底铅笔；迷宫墙体/通路皮肤、搜索状态样式和屏幕按钮为可选完善，详见美术清单。
- 公共动画已有待机/行走/跑步；右向镜像左向，俯视只有一个原画朝向且Run回退Walk。跳跃、受击、爬梯未制作成动画。
- 已有Editor编译、两题交互及动画检查记录；尚未进行无Locus全新克隆验证或独立Player构建。提交前/合并后建议团队补做这些检查。
- 完整总设计仍需通过团队渠道共享；不把本机Locus知识库或桌面路径当作队友已获得的共享资料。

## 提交/推送前

1. 按上面的应提交清单逐项暂存，不要未审查就执行`git add .`。
2. 执行`git diff --cached --name-status`，确认没有Locus本机目录、缓存或不想交付的配置。
3. 执行`git diff --cached --check`检查空白/冲突标记；再用`git diff --cached -- Packages/packages-lock.json ProjectSettings/ProjectSettings.asset`复核配置范围。
4. 可执行`git diff --cached --name-only -- Locus Packages/com.farlocus.locus Directory.Build.props`，预期没有输出。
5. 检查场景、脚本、字体、Resources素材和.meta是完整的一组，再创建本地commit。
6. 当前工作分支为`feature/zzz`，远程为`origin`。确认目标分支与团队约定后再推送；本轮没有代为暂存、提交、推送或修改远程。
