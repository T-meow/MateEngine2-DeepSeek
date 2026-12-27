# MateEngine 2 DeepSeek API

为 Steam 版 **MateEngine 2** 增加 DeepSeek 官方 API 服务商的本地 MelonLoader mod。安装后，原版 AI 设置会多出第五个选项 **DEEPSEEK API**；填写自己的 Key 即可在桌宠气泡里聊天，继续使用原版的历史记录、流式显示和角色动画。

![Version](https://img.shields.io/badge/version-1.1.0-blue)
![Platform](https://img.shields.io/badge/platform-Windows%20x64-lightgrey)
![MateEngine](https://img.shields.io/badge/MateEngine%20X5.1-build%2027681907-orange)
![Loader](https://img.shields.io/badge/MelonLoader-0.7.5-green)
![Status](https://img.shields.io/badge/live%20API-verified-brightgreen)
![License](https://img.shields.io/badge/license-MITNC--1.0-red)

> [!IMPORTANT]
> 当前版本针对 **Steam App `3625270`、MateEngine X5.1、build `27681907`、Unity `6000.2.6f2` Mono** 开发并验收。插件通过运行时补丁接入原版内部方法，Steam 更新后内部签名可能变化，不能承诺跨 build 自动兼容。

这是一个**本地代码型 mod**，不是 MateEngine 官方产品，也不是 MateSDK 创意工坊资源包。发布包不包含游戏本体、DeepSeek Key 或任何真实凭据。

## 功能

| 功能 | 行为 |
| --- | --- |
| 第五个 AI 服务商 | 保留 Local、Groq、OpenAI、Claude，在下拉框索引 `4` 增加 `DEEPSEEK API` |
| 官方 DeepSeek API | 仅连接 `https://api.deepseek.com`，直接请求 `/models` 与 `/chat/completions` |
| 动态模型列表 | 从 `/models` 读取当前 Key 可用的模型；优先 `deepseek-flash`，不存在时选接口返回的第一个模型 |
| 流式聊天 | 复用原版 SSE 解析、气泡、流式更新、聊天历史和动画 |
| 本机加密 Key | 用游戏已有的 `SecretProtector`／Windows DPAPI 加密，配置只保存 `dpapi:` 密文；清空输入框会清除已保存的 Key |
| 思考强度 | 支持 `none`、`low`、`high`、`max`，默认 `none`；请求中只对 DeepSeek 添加 `reasoning_effort` |
| 只显示正式回答 | 不向气泡或聊天历史写入 `reasoning_content`；开启思考时也只展示正式回答 |
| 可卸载 | 安装清单登记新增文件；默认卸载保留配置与加密 Key，也可一个选项彻底清除 |
| 不改原版文件 | 不修改 `MateEngineX.exe`、`UnityPlayer.dll` 或 `Assembly-CSharp.dll`，补丁只存在于运行时内存 |

## 当前状态

- **1.1.0 已完成真实账号联网验收**：有效 Key 可拉取 DeepSeek 模型并完成流式聊天。
- 已用本地验收工具验证第五个下拉项、无 Key 原版提示、官方地址、模型选择规则、四档思考强度、DPAPI 加密与跨重启恢复。
- 已实际演练发布包安装、默认卸载、`-PurgeConfig` 清除配置及重新安装；卸载后原版游戏可正常启动。
- 完整过程、目标哈希和未覆盖范围见 [验收记录](docs/TESTED_BUILD.md)。

## 工作原理

```mermaid
flowchart LR
    UI["MateEngine 原版 AI 设置与聊天气泡"] <--> Plugin["MateEngine2.DeepSeek.dll"]
    Plugin <--> Config["UserData/MelonPreferences.cfg<br/>模型、思考强度、DPAPI 密文"]
    Plugin -->|GET /models| API["api.deepseek.com"]
    Plugin -->|POST /chat/completions<br/>SSE 流式回复| API
```

MelonLoader 0.7.5 负责加载插件和 Harmony。插件启动时安装 13 个运行时补丁，分为三组：

| 范围 | 作用 |
| --- | --- |
| `AIProviderConfig` | 让编号 `4` 被识别为 DeepSeek；提供名称、说明、Key 与模型读写 |
| `SettingsHandlerAIProvider` | 追加第五个下拉项；选择索引 `4` 时刷新 Key／模型控件、启用云端行并刷新模型 |
| `CloudLLMClient` | 将 DeepSeek 请求指向官方地址；接受 DeepSeek 模型 ID；选择默认模型；为请求体添加 `reasoning_effort` |

其他服务商继续走原版逻辑。若目标方法缺失或补丁无法安装，插件会记录兼容性错误、撤销本次添加的补丁并让游戏继续运行。

### 为什么使用 MelonLoader

本机 Unity 6 的精简 Mono 运行库缺少 BepInEx 5 与官方 BepInEx 6 预加载器依赖的部分反射 API，两者都在插件执行前退出。最终版改用官方 MelonLoader 0.7.5，并在其配置中启用 `mono_bleeding_edge_environment_patches = true` 以加载兼容程序集。发布包内的 165 个 MelonLoader 文件均来自官方发布包，未作二进制修改。

## 系统要求

| 项目 | 要求 |
| --- | --- |
| 系统 | Windows x64 |
| 游戏 | Steam 版 MateEngine 2，App `3625270`，X5.1 |
| 已验证 build | Steam build `27681907` |
| 运行时 | Unity `6000.2.6f2`，MonoBleedingEdge x64 |
| 加载器 | 发布包自带官方 MelonLoader `0.7.5` |
| DeepSeek 账户 | 需要自己的 [DeepSeek API Key](https://platform.deepseek.com/api_keys)，按平台规则计费 |

## 安装

1. 完全退出 MateEngine。Steam 客户端可以保持运行。
2. 从 GitHub Releases 下载 `MateEngine2-DeepSeek-1.1.0.zip`，解压到任意目录。
3. 在解压目录打开 PowerShell 并运行：

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
   ```

脚本会自动从当前用户的 Steam 注册表和 `libraryfolders.vdf` 定位游戏。也可以明确指定目录：

```powershell
.\install.ps1 -GameDir 'D:\SteamLibrary\steamapps\common\MateEngine'
```

安装脚本会：

- 核对游戏 Steam build 是否为验证版本。
- 在游戏运行中，或检测到已有 `winhttp.dll`、`MelonLoader`、`BepInEx`、Doorstop 文件、非空 `Mods`／`Plugins` 时停止，不覆盖其他加载器或 mod。
- 添加官方 MelonLoader、插件 DLL、初始 `UserData\Loader.cfg`，并把新增文件登记到游戏目录的 `.mateengine2-deepseek-install.json`。

卸载后再次安装会保留已有 `Loader.cfg` 的其他设置，同时确保必要的 Mono 兼容选项处于启用状态。

> [!NOTE]
> 发布包中的 `UserData\Loader.cfg` 默认关闭调试日志捕获并隐藏加载器控制台，但 MelonLoader 自己的状态日志仍会正常写入 `MelonLoader\Latest.log`。

## 使用

1. 从 Steam 正常启动 MateEngine。首次启动需要初始化加载器，可能比原版稍慢。
2. 打开桌宠的 AI／聊天服务商设置。
3. 选择 **DEEPSEEK API**。未填写 Key 时会显示原版提示 `ENTER API KEY`。
4. 在密码框粘贴自己的 DeepSeek API Key。退出输入框或重新打开设置后，插件会加密保存 Key 并从 DeepSeek 读取模型列表。
5. 选择模型后打开 AI 聊天发送消息。默认模型为 `deepseek-flash`。

请求由 MateEngine 进程直接通过 HTTPS 发给 DeepSeek。不要把 API Key 粘贴到 Issue、聊天记录或截图中。

## 思考强度

首次启动会生成 `<游戏目录>\UserData\MelonPreferences.cfg`，其中 `[DeepSeek]` 段可直接阅读：

```toml
[DeepSeek]
ApiKeyProtected = "dpapi:..."
Model = "deepseek-flash"
ReasoningEffort = "none"
```

退出游戏后把 `ReasoningEffort` 改为以下之一，再重新启动：

| 值 | 含义 |
| --- | --- |
| `none` | 关闭思考，默认值，日常桌宠聊天推荐 |
| `low` | 较低思考强度 |
| `high` | 较高思考强度 |
| `max` | 最高思考强度，可能明显增加等待时间和 token 消耗 |

未知值会安全回退到 `none`。`Model` 通常由游戏内下拉框保存；`ApiKeyProtected` 应始终保持 `dpapi:` 密文，不要在配置中手工写入明文 Key。修改配置前请先退出游戏，避免被运行中的进程覆盖。

## 隐私与安全

- **Key 由你输入。** 仓库、发布包、日志和默认配置均不含真实 Key；开发验收只使用过合成占位值，并在测试结束后清空。
- **DPAPI 加密。** Key 通过游戏已有的 `SecretProtector.Protect` 加密，默认只能由同一 Windows 用户解密。配置文件保存的是 `dpapi:` 密文。
- **仅官方地址。** 不支持自定义第三方中转 URL；只有有效的 DeepSeek 请求会发送到 `https://api.deepseek.com`。
- **最小日志。** 插件日志只包含加载结果、补丁名称、模型名、思考档位、布尔验收结果和非敏感异常类型；不记录 Key、请求头、完整提示词或回复。
- **不保存思考内容。** 适配器不把 `reasoning_content` 映射到气泡或聊天历史。
- **平台侧数据。** 你发送的聊天内容会按 DeepSeek 的 API 条款传到 DeepSeek；卸载本地 mod 不会删除 DeepSeek 平台上的 Key 或数据。如 Key 泄露，请到平台控制台吊销。

## 卸载

先完全退出游戏，再在解压目录运行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\uninstall.ps1
```

默认行为：

- 移除清单登记的加载器、`winhttp.dll`、插件 DLL、加载器生成的日志及空目录。
- 保留 `UserData\Loader.cfg` 和 `UserData\MelonPreferences.cfg`，其中模型、思考强度和 DPAPI 加密 Key 都会保留。
- 游戏存档中可能仍保存服务商编号 `4`。缺少插件时，原版 `AIProviderConfig.Current` 会把未知编号退回 Local AI，游戏可正常启动。

如需同时清除 DeepSeek 配置和加密 Key：

```powershell
.\uninstall.ps1 -PurgeConfig
```

`-PurgeConfig` 会移除 `Loader.cfg`，并只从 `MelonPreferences.cfg` 删除 `[DeepSeek]` 段；其他 MelonLoader 配置若存在会保留。该操作不代表吊销 DeepSeek 平台上的 Key。

## 兼容性与限制

- 仅支持上表列出的 Steam Windows x64 版本；`-AllowUntestedBuild` 只用于自行承担风险的测试，不代表已兼容。
- 仅支持 DeepSeek 官方 API，不支持自定义第三方地址、工具调用、多模态输入、语音服务替换或修改桌宠本地模型。
- 依赖原版 `Assembly-CSharp.dll` 中的具体方法。Steam 更新可能使补丁无法安装，需要针对新 build 重新验收，修复版本不会承诺自动跨 build。
- 这是代码型本地 mod。MateSDK 公开文档禁止 AssetBundle mod 携带自定义 C# 程序集和发起 HTTP 请求，因此本实现不属于可上传创意工坊的资源型 mod。相关仓库复查见 [MateSDK 复查记录](docs/MATESDK_REVIEW.md)。
- MelonLoader 的场景支持模块可能在 Unity `Player.log` 中记录 `Scene.get_buildIndex()` 警告；在本目标版本中它不影响游戏、角色或本 mod，且不会出现在默认的 `MelonLoader\Latest.log` 状态记录里。

## 故障排查

| 现象 | 说明与处理 |
| --- | --- |
| 设置里没有第五项 | 查看 `MelonLoader\Latest.log` 是否有 `1 Mod loaded` 和 13 条 `Runtime patch installed`；确认游戏 build 与安装路径 |
| 出现 `DeepSeek compatibility check failed` | 游戏更新改变了目标方法签名；插件已撤销补丁，需要新兼容版本 |
| 模型框显示 `ENTER API KEY` | 尚未保存有效 Key，先在密码框输入 |
| `INVALID API KEY` | Key 无效、过期或复制不完整；重新从 DeepSeek 控制台获取 |
| `RATE LIMITED`、余额或额度错误 | 来自 DeepSeek 账户或平台状态，与本 mod 无关 |
| 模型列表没有 `deepseek-flash` | 插件会选择账户可用模型列表中的第一个；也可手动从下拉框选择 |
| 修改思考强度不生效 | 先退出游戏再改配置，然后重新启动 |
| 安装脚本拒绝执行 | 游戏仍在运行、Steam build 不符，或目录里已有其他加载器／mod；按脚本提示处理后重试 |

日志位置：

```text
<游戏目录>\MelonLoader\Latest.log
```

正常加载时会看到插件版本和这一行：

```text
MateEngine 2 DeepSeek API 1.1.0 loaded; 13 runtime patches installed.
```

## 从源码构建

环境：.NET SDK、Windows PowerShell、本机已安装 Steam 版 MateEngine。官方 MelonLoader 0.7.5 运行时已保存在 `vendor/melonloader/0.7.5`。

```powershell
cd MateEngine2-DeepSeek
.\scripts\build.ps1
```

`build.ps1` 会编译插件并生成：

```text
release\MateEngine2-DeepSeek-1.1.0.zip
release\MateEngine2-DeepSeek-1.1.0.zip.sha256
```

如果 Steam 游戏目录不在默认位置，可以运行 `.\scripts\build.ps1 -GameDir '<游戏目录>'`。只验证能否编译可加 `-SkipPackage`。

### 工程结构

```text
MateEngine2-DeepSeek/
├─ src/MateEngine2.DeepSeek/       插件源码：入口、配置、Harmony 补丁
├─ scripts/                        构建、安装、卸载脚本
├─ packaging/Loader.cfg            发布用 MelonLoader 配置模板
├─ tests/                          加载器探针与本地验收工具，不进入发布包
├─ docs/                           验收记录、证据与 MateSDK 复查
├─ vendor/melonloader/0.7.5/       官方 MelonLoader 发布文件
├─ THIRD_PARTY_NOTICES.md          第三方组件声明
└─ README.md
```

源码构建只把游戏目录中的程序集作为编译期引用，不把任何 MateEngine DLL 打进插件或发布包。

## 参与贡献

欢迎提交 Issue 或 Pull Request。报告兼容性问题时请附上：

- MateEngine 版本、Steam build、Windows 版本和复现步骤。
- `MelonLoader\Latest.log` 中与 `DeepSeek`、`compatibility`、`Exception` 有关的行。
- 如果是新游戏 build，请先确认 `docs/TESTED_BUILD.md` 中的目标程序集哈希是否需要更新。

提交前请移除 Key、私人聊天、含个人路径的配置以及其他敏感信息。

## 第三方组件与许可证

本仓库自有插件代码采用 **[MIT + NO CLAUDE License 1.0（MITNC-1.0）](LICENSE)**，SPDX 标识为 `LicenseRef-MITNC-1.0`。它允许使用、复制、修改、合并、发布、分发、再许可和销售，但 Anthropic, PBC 及其关联方等定义的 Excluded Party 不获得授权；这里的 `NC` 表示 **No Claude**，不是禁止商业使用。该许可证属于自定义的源码可用许可证，不是 OSI 认证的开源许可证，GitHub 可能将其显示为 `Other`。

第三方组件不因本项目的许可证而改变其原有授权：发布包分发的 MelonLoader 0.7.5 及其上游依赖适用各自许可证，原文随包放在 `licenses/` 与 `MelonLoader/Documentation/`；详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

MateEngine 与 DeepSeek 的名称和商标归各自权利人所有；本项目与两者均无隶属或背书关系。
