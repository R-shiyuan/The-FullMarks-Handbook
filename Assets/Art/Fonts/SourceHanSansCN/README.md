# 思源黑体简体中文与考试关字体样张

## 来源与授权

- 字体：Source Han Sans CN Regular（Adobe 思源黑体，简体中文子集，静态 OTF）。
- 官方仓库：https://github.com/adobe-fonts/source-han-sans
- 下载地址：https://raw.githubusercontent.com/adobe-fonts/source-han-sans/release/SubsetOTF/CN/SourceHanSansCN-Regular.otf
- 许可证来源：https://raw.githubusercontent.com/adobe-fonts/source-han-sans/release/LICENSE.txt
- 本地许可证：`OFL.txt`。字体文件保持原样；随工程分发时一并保留许可证。授权为 SIL Open Font License 1.1。

## SDF 资源

`SourceHanSansCN-Regular-SDF.asset` 通过 Unity TMP API 从本目录的 OTF 生成：采样字号 72、padding 8、SDFAA、2048×2048 动态字图集，允许多图集；源字体引用保留在资源中。

初次生成时预填了考试关现有源代码中的中文及样张字符（527 个字符，无缺字），其余可在运行时动态补充。材质、字图集作为字体资源的子资产保存。

## 对比样张

菜单：`Tools/考试关/导出字体对比样张`。

工具位于 `Assets/Editor/ExamTypographyPreview.cs`，在独立预览场景中渲染，不写入当前关卡，也不替换正式文字组件。

输出目录：`Library/Locus/tmp/typography/`，包含 1280×720 与 1920×1080 两份原始 PNG。请以 100% 比例查看，不要以聊天缩略图或放大后的图片判定清晰度。

三列分别为：

1. 当前系统微软雅黑 + uGUI Text。
2. 本目录思源黑体 + uGUI Text。
3. 同一思源黑体 + TMP SDF。

三列使用相同字号、颜色、容器尺寸；代码用常规字重，字块和结果用粗体。没有自动缩字、阴影、描边或后处理。标题和行说明统一使用 TMP，仅样本文字在三列间变化。

注意：SDF 不等于小字自动可读。1920 参照画布在 720p 下缩放到约 2/3，字号 13、16 分别只剩约 9、11 个实际像素；这些行是下限测试，不是正式字号建议。

## 当前接入状态

考试关已采用本目录思源黑体 TMP SDF。`ExamDirector.interfaceFont` 在 `Assets/Scenes/FreshmanExam.unity/Exam` 上序列化绑定，避免发布时依赖系统字体。所有正式界面文字使用 TMP，不自动缩小。

界面使用居中 1920×1080 设计根节点，CanvasScaler Expand 保证完整等比显示；非 16:9 窗口留边。`Exam_LabMonitor_Clean.png` 为不含洋红占位色的派生背景，原背景未修改，网页下面另有不透明底板。

正式布局原图导出菜单：`Tools/考试关/导出本版布局预览`，工具为 `Assets/Editor/ExamLayoutPreview.cs`，输出到 `Library/Locus/tmp/exam-layout/`，包括两题在 1280×720、1920×1080、1024×768 下的六张原图。
