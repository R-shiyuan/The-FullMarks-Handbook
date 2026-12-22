# 公共学生角色动画：接入与交接

## 本次交付

这是一套 **SpriteRenderer 逐帧动画**，不依赖考试关，也不接管输入、移动、碰撞、跳跃轨迹或梯子交互。没有替换校园或考试关现有角色。

直接拖入场景的入口：

- `Assets/Prefabs/Characters/Student.prefab`：前、后、左待机／行走／跑步；右向通过 `SpriteRenderer.flipX` 镜像左向。
- `Assets/Prefabs/Characters/StudentTopDown.prefab`：单一俯视朝向的待机／行走；不是四方向俯视角色。

Prefab 自带 SpriteRenderer、Animator、StudentAnimationPlayer 和 URP 无光照材质。没有 Rigidbody、Collider 或输入脚本。场景中的显示大小和 Sorting Layer / Order 由使用它的关卡配置；默认 PPU=100，人物可见高度约3.2–3.5单位，不必用负缩放控制朝向。

## 资源位置

| 内容 | 路径 |
|---|---|
| 18张清理后的帧 | `Assets/Art/Characters/Student/Sprites/` |
| 11段动画 | `Assets/Art/Characters/Student/Animations/` |
| 常规视角控制器 | `Assets/Art/Characters/Student/Student.controller` |
| 俯视控制器 | `Assets/Art/Characters/Student/StudentTopDown.controller` |
| URP无光照材质 | `Assets/Art/Characters/Student/StudentUnlit.mat` |
| 播放接口 | `Assets/Scripts/Characters/StudentAnimationPlayer.cs` |
| 原始整表及提取清单 | `Assets/Art/Characters/Student/Sources/` |
| 帧提取工具 | `Tools/CharacterAnimation/extract_frames.py` |
| Unity首次创建／自检工具 | `Assets/Editor/StudentAnimationAssets.cs` |

共享到同一仓库时，提交上述资源及各自的 `.meta`，不要遗漏控制器、材质或脚本。复制到另一Unity工程时，推荐在Unity里选择两个Prefab，通过 Export Package 勾选 Include Dependencies；需要保留加工来源时，另附 Sources、提取工具和本说明。无需带上考试关或整套Locus工具。

## 动画内容

| 状态 | 朝向 | 序列 | 帧率／循环周期 |
|---|---|---|---|
| `Front_Idle` / `Back_Idle` / `Left_Idle` | 前／后／左 | 对应Walk_0静态帧 | 1fps／1秒，循环 |
| `Front_Walk` / `Back_Walk` / `Left_Walk` | 前／后／左 | Walk_1 → Walk_0 → Walk_2 → Walk_0 | 8fps／0.5秒，循环 |
| `Front_Run` / `Back_Run` / `Left_Run` | 前／后／左 | Run_0 → Run_1 | 10fps／0.2秒，循环 |
| `TopDown_Idle` | 原图唯一俯视朝向 | TopDown_Walk_0静态帧 | 1fps／1秒，循环 |
| `TopDown_Walk` | 原图唯一俯视朝向 | Walk_1 → Walk_0 → Walk_2 → Walk_0 | 8fps／0.5秒，循环 |

控制器不依靠参数或Any State过渡，公共组件直接播放同名状态；因此没有为关卡擅自决定“多快算跑步”。帧率是本轮预览起点，可根据各关卡的实际移动速度调整。两帧跑步为低帧数风格循环，不是新增补间或骨骼动画。

## 使用接口

```csharp
using University.Characters;

// 从场景实例获取，不是在Prefab资产上操作。
var visual = studentInstance.GetComponent<StudentAnimationPlayer>();
visual.SetMotion(StudentMotion.Walk, StudentFacing.Right);
visual.SetPlaybackSpeed(1f);
visual.SetPaused(true);   // 冻结当前帧及动画相位
visual.SetPaused(false);  // 恢复此前设定的播放速度
visual.SetMotion(StudentMotion.Idle, StudentFacing.Right);
visual.Restart();         // 仅在确实需要从头播放时调用
```

- `SetMotion`只切换视觉，不改变Transform位置；由关卡自己的移动脚本调用。
- 重复传入相同动作和方向不会让动画每次从第一帧开始。
- 普通角色右向使用左向帧镜像，前后向不镜像。
- 俯视Prefab忽略方向参数，不做假四方向；请求Run时明确回退到Walk，不会引用不存在的俯视跑步素材。
- `SetPlaybackSpeed`把负值限制为0，改变速度时不解除暂停。默认Animator使用正常游戏时间，会受`Time.timeScale`影响。
- Inspector可调整`motion`、`facing`、`playbackSpeed`预览；`topDown`用于匹配控制器，不要把它单独改成与当前控制器不一致的值。
- 如果希望由自有Animator管理状态，可以只复用Sprite帧和AnimationClip；不要同时让自有控制逻辑和StudentAnimationPlayer争抢播放状态。

### UI中复用

这些`.anim`绑定的是根对象`SpriteRenderer.m_Sprite`，**不能直接绑定uGUI Image**。UI可复用同一批Sprite帧，但需要针对`Image.sprite`制作动画或自己的帧播放器。当前考试关继续使用其原有UI播放逻辑，不受本次新增资源影响。

## 原图、清理与对齐

原始来源为队友交付目录中的`走路.png`、`跑步跳跃受击爬梯.png`、`俯视.png`，工程内分别保留为`Sources/WalkSheet.png`、`ActionSheet.png`、`TopDownSheet.png`。这三张源图不作为运行时Prefab依赖。

- 原图不覆盖。提取工具逐帧保留主要角色轮廓，清除帧外游离杂点；边缘保留原透明度与2px缓冲，不用全图二值透明度破坏发丝。
- 全部派生帧为448×448、100 PPU、Full Rect、无MipMap、无压缩、双线性过滤。
- 常规视角pivot为像素(224,16)，统一到脚底；俯视pivot为(224,224)，按头部中心对齐，不沿用脚底锚点。
- 跑步原图较小，提取时按1.5倍放大；俯视按0.55倍缩放。具体裁切、缩放与对齐记录在`Sources/frames.json`。
- 原表不是规则网格，不应重新用均匀自动切片替代已校准的帧。

重提取帧（仓库根目录，Python需安装Pillow）：

```sh
python Tools/CharacterAnimation/extract_frames.py
```

该命令使用工程内Sources，会重写派生PNG和清单；只应在有意更新公共帧时运行，保留已有`.meta`，之后让Unity重新导入。首次从原始交付目录复制时可将目录作为参数。Unity菜单`Tools/角色动画/创建公共学生动画资源（仅首次）`仅供初次创建，检测到现有生成资产会拒绝覆盖，不会重置GUID。日常验证请用`Tools/角色动画/自检公共学生动画`。

## 尚未交付的动作与限制

- 原动作表的下方仍有跳跃、受击、爬梯相关姿势，但帧数少，完整起落阶段、受击恢复和爬梯循环帧序尚未确认。本次未创建这些动画，也不声称需要全部重画；请先由策划／美术确认分组及播放顺序。
- 俯视只有一个原画朝向和两张迈步姿势，不包含俯视跑步或其它方向。若游戏确实需要四向俯视，需明确旋转整张图是否符合美术要求，或由美术补方向帧，不能把镜像等同于完整四向。
- 帧间人物体积、头发摆动有原画差异。已统一画布和定位锚点；各关卡最终移动速度、循环节奏及观感仍需实际试玩确认。
- 未实现骨骼绑定、自动补帧、碰撞体、Root Motion或移动控制，不需要为了使用这套资源安装2D Animation骨骼包。

## 本轮验证

- C#编译与域重载通过。
- 自检11段循环动画、每个Sprite关键帧、统一尺寸/PPU/pivot和两个Prefab引用；无考试关依赖。
- Play Mode临时实例完成94项接口检查：动作/朝向、右向镜像、帧推进、重复输入不重置相位、暂停恢复、速度限制、重新启用与不驱动物体位移，全部通过。
- 最终修正精灵曲线闭环处多余关键帧后，再完成56项检查：11段动画实际周期、每拍Sprite、循环衔接、镜像、暂停/恢复与俯视Run回退均通过；行走周期0.5秒、跑步0.2秒、待机1秒，没有闭环多停一拍。
- 逐帧清理对照图：`Library/Locus/tmp/student-animation/frames-contact.png`；Unity实际渲染总览：`Library/Locus/tmp/student-animation/unity-render.png`。此目录是本机预览缓存，不是交付所必需的资源。
- 未构建独立Player；素材来源使用权限沿用原项目交付，本轮未做外部授权审查。
