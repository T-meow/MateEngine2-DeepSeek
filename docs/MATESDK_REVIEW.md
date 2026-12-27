# MateSDK 复查记录

复查时间：2026-12-26 22:00–22:15（中国标准时间，UTC+8）。

## 结论

公开的 MateSDK 是给 Unity 内容作者使用的资源导出工具。它可以把允许的 Unity 资源打成可发布到 Steam 创意工坊的 `.me` 内容包，但没有公开用于扩展游戏逻辑、修改 AI 服务商或发起自定义 HTTPS 请求的 API。因此它不能实现本项目的 DeepSeek API 服务商，也不能把现有的 BepInEx 插件变成可上传创意工坊的 mod。

## 核对对象

- 仓库：<https://github.com/shinyflvre/MateSDK>
- 仓库简介：`Software Developement Kit for MateEngine 2`
- 默认且唯一的远程分支：`main`
- 复查时 HEAD：`b0cac7a9a94bca49e2fbf2c5b173e2be49eae4a0`
- 该提交时间：2026-12-25 23:38:15 UTC；内容只是给 `README.md` 增加 `.meta` 文件。
- 仓库从 2026-12-25 23:08:55 UTC 建立至复查时共有 6 个提交；没有 Release，也没有标签。
- 本次通过 GitHub REST API 核对分支、提交、发布记录和完整文件树，并下载该提交的源码压缩包阅读。GitHub 网页在 agent-chrome 中连接超时，所以改用同仓库的 API 和 `codeload.github.com` 取得相同内容。

下文源码位置均对应上述提交，链接指向 GitHub 的该版本。

## SDK 实际提供什么

[README](https://github.com/shinyflvre/MateSDK/blob/b0cac7a9a94bca49e2fbf2c5b173e2be49eae4a0/README.md) 列出的能力包括：声音与语音包，VRM、`.ME`、MMD 角色，MMD 与自定义舞蹈动画，Stage Life DLC 内容，以及使用受支持 Unity 组件的 AssetBundle mod。安装方式是把仓库放进 Unity 工程的 `MateSDK` 目录，再从 Unity 菜单打开。

`Editor/MEPackageBuild.cs` 的 `Mod` 与 `Archive` 方法把 `modinfo.json`、`mod_type.json` 和 `BuildPipeline.BuildAssetBundles` 生成的资源包写进 `.me` 文件。它不是编译或加载插件程序集的工具。

`Editor/ModExporterWindow.cs` 的导出界面把权限写得非常直接：

> Creating your own C# assemblies is not allowed, as we aim to prevent any potential malware distribution.

界面列出的内容能力是持有现有 Unity 组件的 GameObject、在运行时移除对象的 SDK 脚本，以及 Audio Source、Particle System、Mesh 等预制体资源。

## 为什么 DeepSeek 接口 mod 不在能力范围内

README 的 “AssetBundle Mods (.ME)” 一节列出两条限制：HTTP 请求和未经授权的网络通信被禁止；自定义 C# 脚本、程序集加载及其他代码注入形式被禁止。README 还写明违反限制的 mod 会被 MateEngine 运行时拒绝。

本机新版游戏程序集的只读反编译也显示了相应校验：`MEModHandler.LoadMEObject` 在读取 AssetBundle 中的预制体之后、实例化之前调用 `MEVideoPolicy.ValidatePrefab`；`MEVideoPolicy` 会拒绝外部视频 URL、文件路径及通过动画事件设置 URL。这里核对的只是公开可见的检查，完整的玩家端拦截由游戏发行文件负责，不在 MateSDK 仓库里。

DeepSeek mod 至少需要新增 AI 设置选项、保存和读取模型与密文 Key、替换请求地址、添加 `reasoning_effort` 并处理流式结果。这些都要扩展游戏逻辑和访问网络，分别撞上 SDK 的代码限制和联网限制。用一个只含预制体的资源包无法实现这些行为。

## 官方给出的进阶渠道及现状

README 的 “Advanced Modding” 说明，如果需要自定义脚本，可以联系作者申请 MateEngine 2 源代码访问；另一种选择是等待仍在开发中的 **ME Visual Graph**，它计划让创作者无需自定义 C# 就能制作更高级、可交互的 mod。

复查时仓库没有源代码访问申请流程、公开的代码 mod API、Visual Graph 发行物或相关节点文档。即使 Visual Graph 将来发布，现有资料也没有说明它允许任意 HTTPS 请求或足以改写 AI 服务商，不能把它当成已经可用的 DeepSeek 方案。本次没有联系作者，也没有申请任何私有源代码访问。

## 对现有本地候选工程的影响

MateSDK 的更新没有替换或修复 BepInEx 加载器，也没有提供代码型扩展点。本机后来的兼容性测试确认 BepInEx 5.4.23.6 与官方 BepInEx 6 `be.794` 都在 Unity `6000.2.6f2` 的预加载阶段失败。最终 1.1.0 改走独立于 MateSDK 的本地运行时补丁路线：使用官方 MelonLoader 0.7.5，并在其配置中启用 `mono_bleeding_edge_environment_patches`。该路线已让插件加载并完成设置层与请求构造验收，详见 `TESTED_BUILD.md`。

对新版 `Assembly-CSharp.dll` 的静态检查仍只看到 `Local`、`Groq`、`OpenAI`、`Claude` 四个 `AIProviderType`，没有原生的 DeepSeek 服务商或 `reasoning_effort`。旧插件的 13 个目标方法在新版中仍能安装补丁；实际运行验收记录见 `TESTED_BUILD.md` 和 `acceptance/`。这些是本地代码 mod 的结果，不是 MateSDK 提供的官方能力。

创意工坊方向则没有变化：官方 SDK 说明可安全发布的是它导出的内容型 mod，并明确禁止资源包携带自定义程序集和发起 HTTP 请求。因此目前的 DeepSeek 插件不属于可上传创意工坊的类型。
