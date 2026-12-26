# local-llm-uma-pet · Windows 多角色版

[English menu & build guide](docs/Menu.en.md) · **[多角色版安装与使用](docs/05-多角色版.md)** · [术语表](pet/personas/赛马娘术语表-多角色.csv) · [人设](pet/personas)

基于 [marvlousfriday/local-llm-uma-pet](https://github.com/marvlousfriday/local-llm-uma-pet) 扩展。支持中英文界面切换、通过聊天菜单和托盘切换角色、左键音效自动避让聊天语音、独立人设、按说话者筛选称呼、Ollama 模型切换和日语排队朗读。默认聊天模型为 qwen3:8b，可换成本地已有模型。人物图像和语音权重另备。

[日语聊天音色清单](docs/06-聊天音色.md)

## v4.3 更新

基于 [Desktop_Gremlin v4.3](https://github.com/Kritzkingvoid/Desktop_Gremlin/releases/tag/v4.3)，支持 9 位主角色。角色资源和语音权重需自行准备。按第 05 篇构建，旧版 v4.0 手工补丁不适用于新版目录结构。

## 原版说明与旧配置示例

下文保留原项目背景与配置示例。新版 WPF 安装、默认模型、角色和音色配置请以第 05 篇为准，已运行 prepare.ps1 时无需再手动套用旧补丁。

> 本地大模型驱动的赛马娘桌面宠物 — 全部离线运行，不联网、不调云端 API、零 token 成本。
>
> **大脑** Qwen3.5-9B (Ollama) · **嘴** UmaChat VITS (CPU) · **身体** DesktopGremlin v4.0 (C#/WPF)

右键点一下趴在桌面上的马娘，弹出粉色气泡，跟她说话。她说中文，同时用日语念给你听。

---

## 它是怎么跑起来的

```mermaid
flowchart LR
    U([右键点击桌宠]) --> CW["ChatWindow 气泡<br/>(WPF, 折叠 190px / 展开 440px)"]
    CW -->|"POST /api/chat  stream=true"| O["Ollama :11434<br/>qwen9b (16K ctx)"]
    O -->|"[中] 中文回答<br/>[日] 日文台词"| CW
    CW -->|"POST /tts"| T["tts_server.py :9880<br/>VITS MeishoDoto"]
    T -->|"audio/wav"| CW
    CW -->|"气泡显示中文 · 扬声器播日语"| U
    G["DesktopGremlin.exe"] -.->|"启动 EnsureRunning / 退出 taskkill /T"| T
```

一句话链路：**点桌宠 → 气泡 → 本地模型 → 双语输出 → 中文显示 + 日语朗读**。

三处关键设计：

- **模型按 `[中]/[日]` 双行输出**，程序拆开后分别处理，解决"中文 TTS 音色难听、日语模型又说不好中文"这个矛盾。
- **TTS 服务跟着桌宠生命周期走**，桌宠不开它就不在；`--parent-pid` 兜底强杀/崩溃场景。
- **TTS 空闲 600 秒自动卸载**，常驻内存 786MB → 8.8MB，重载 0.4 秒。

---

## 三块拼图

| 环节 | 上游项目 | 本仓库做的事 |
|---|---|---|
| 本地大模型 | [Qwen3.5-9B](https://ollama.com/library/qwen3.5) via [Ollama](https://ollama.com) | `Modelfile` 8GB 显存安全配置、一键安装、参数自查、关思考问答脚本 |
| 语音合成 | [kagari-bi/UmaChat_WebApi](https://github.com/kagari-bi/UmaChat_WebApi) `63a70cf` | `tts_server.py` 把 VITS 包成 HTTP 服务，含父进程守卫、空闲卸载 |
| 桌宠本体 | [Kritzkingvoid/Desktop_Gremlin](https://github.com/Kritzkingvoid/Desktop_Gremlin) `v4.0` (`0a7bd2c`) | C# 原生集成聊天窗 + TTS 管家；Python 外挂版备用 |

上游源码**不在本仓库**，按上面的链接 + commit 自行获取。`pet/csharp/` 里放的是本项目新增/改写的 C# 文件，覆盖到上游同名位置即可。

---

## 快速开始

### 0. 前提

- Windows 10/11 + 一张 ≥8GB 显存的 N 卡（无卡也能跑，速度掉到个位数 tok/s）
- Python 3.11、.NET Framework 4.8

### Windows 多角色版安装

1. 安装并启动 Ollama。已有模型可用 `ollama list` 查看并在菜单选择。默认模型可用 `ollama pull qwen3:8b` 下载。
2. 按[多角色版说明](docs/05-多角色版.md)编译 v4.3，合并发布包素材，复制九份人设和术语表。先用 `TTS_ENABLED = false` 测试文字聊天。
3. 需要日语朗读时，按[语音部署指南](docs/02-语音合成.md#部署)配置 VITS，并从[音色清单](docs/06-聊天音色.md)选择对应的模型。

---

## 实测数据

RTX 3060 Ti 8GB · 驱动 617.14 · Ollama 0.40.14，均为实测非推算。

| 项 | 数值 |
|---|---|
| `qwen9b` 16K 上下文 | 7749 MiB / **100% GPU** / 63 tok/s |
| `qwen9b32k` 32K 上下文 | 7851 MiB / 100% GPU / 48 tok/s（余量仅 ~340MB） |
| 首字延迟（冷加载） | 8–10 秒（磁盘读 6.6GB 约 45 秒，之后复用显存） |
| TTS 推理 | CPU，RTF 0.33（比实时快 3 倍），不占显存 |
| TTS 空闲卸载 | 786 MB → **8.8 MB**，重载 0.4s，端到端 1.2s |
| 关思考 vs 开思考（简单题） | 快 3–17 倍，正确率不变 |

**32K 的坑**：只剩 340MB 余量，浏览器一开硬件加速就可能把模型挤到 CPU。日常用 16K。

---

## 踩坑索引

14 个坑，全部踩过并修好。详细原因和解法见 `docs/` 对应章节，这里只列症状。

| # | 症状 | 一句话原因 | 详见 |
|---|---|---|---|
| 1 | 问"今天几号"，思考半天答不出 | 本地模型没有时钟，思考链烧光 `num_predict` | [01](docs/01-本地大模型.md#为什么模型答不出日期) |
| 2 | 回答是空的，`done_reason: length` | Qwen3.5 默认开思考，80 token 上限全被思考吃掉 | [01](docs/01-本地大模型.md#思考模式) |
| 3 | 32K 上下文跑着跑着变慢 | 显存见底被挤出到 CPU | [01](docs/01-本地大模型.md#实测性能) |
| 4 | `pyopenjtalk` 装不上 | 官方只有源码包，要 MSVC 编译 | [02](docs/02-语音合成.md#部署) |
| 5 | TTS 输出静音 / 音素序列长度为 1 | `zh_ja_mixture_cleaners` 只认 `[JA]` 标记，纯日语全被丢弃 | [02](docs/02-语音合成.md#坑-1音素序列长度为-1) |
| 6 | 日志说释放了内存，任务管理器纹丝不动 | `GetCurrentProcess()` 返回 `-1` 伪句柄被 ctypes 截断 | [02](docs/02-语音合成.md#坑-2emptyworkingset-静默失败) |
| 7 | 桌宠退出后 pythonw 还占着 9880 | venv 的 pythonw 是启动器，真解释器是子进程 | [02](docs/02-语音合成.md#坑-3孤儿进程) |
| 8 | `pythonw` 启动直接崩，无任何提示 | `sys.stdout` 是 `None`，任何 `print` 抛异常 | [02](docs/02-语音合成.md#坑-4pythonw-下-print-即崩溃) |
| 9 | 编译报 228 个 CS 错误（`CS1519`/`CS1056`） | 系统自带 csc 是 C# 5，源码用了 C# 6+ 语法 | [03](docs/03-桌宠集成.md#坑-131-个-msb3030--228-个-cs-错误) |
| 10 | 编译报 31 个 MSB3030 找不到素材 | csproj 列了 85 个 Content，仓库只有 28 个 PNG | [03](docs/03-桌宠集成.md#坑-131-个-msb3030--228-个-cs-错误) |
| 11 | HTTP 502 / 连不上 11434 | `HTTP_PROXY` 指向 Clash 且 `NO_PROXY` 为空 | [03](docs/03-桌宠集成.md#坑-2系统代理劫持本地请求) |
| 12 | 气泡跑到角色身上盖住人 | `SizeToContent` 下 `Height` 是 `NaN`，定位算错 | [03](docs/03-桌宠集成.md#折叠与展开底部锚定) |
| 13 | 换角色后头像框是空的 | 不同角色 `idle.png` 站位不同，固定裁切会失败 | [03](docs/03-桌宠集成.md#头像自动裁切) |
| 14 | 托盘 Ollama 读不到新环境变量 | 变量必须在服务进程启动前存在 | [01](docs/01-本地大模型.md#起不来怎么办) |
| 15 | 桌宠启动即崩，无报错 | `Misc/<名>.ico` 是改了后缀的 PNG | [04](docs/04-添加新角色.md#8-托盘图标) |
| 16 | 聊天完全不朗读 | `TTS_*` 四项被 `Options.exe` 保存配置时冲掉 | [04](docs/04-添加新角色.md#9-人设与朗读音色按角色自动切换) |
| 17 | 新角色素材发虚、边缘一圈灰雾 | 不必要的 LANCZOS 缩放 + 透明区纯黑被插值 | [04](docs/04-添加新角色.md#6-转成雪碧图) |

---

## 添加新角色

想给桌宠加一位新马娘（雪碧图、动作配音、图标、人设、朗读音色）？完整流程见
[docs/04-添加新角色.md](docs/04-添加新角色.md)。工具链在 `pet/sprite-tools/`，
人设模板在 `pet/personas/`，C# 补丁已支持人设与音色随 `START_CHAR` 自动切换。
角色素材本身不入库（体积 + 版权），全部在本地生成。

---

## 目录

```
llm/                大脑
  Modelfile         8GB 显存安全配置（num_ctx / num_gpu / 采样参数）
  install.bat       一键装 Ollama + 拉模型 + 生成两个变体
  check-params.bat  四项参数自查（KV 是否 q8_0 / FA / 上下文 / GPU 层数）
  ask.bat ask.ps1   关思考 + 注入系统日期的一次性问答
tts/                嘴
  tts_server.py     VITS → HTTP，父进程守卫 + 空闲卸载 + 串行推理
  tts_test.py       命令行试听
  start-tts.bat     前台启动并自检
pet/                身体
  csharp/           覆盖到上游 Desktop_Gremlin 的新增文件（4 个）
  personas/         按角色的人设模板（persona_<角色名>.txt）
  sprite-tools/     GIF/PNG 序列转雪碧图、批量配音、命名与录制参数
  pet_chat.py       Python 外挂版（不改上游源码，气泡不跟随）
  build.bat         用 Roslyn 编译上游项目
docs/               四份详细技术记录（04 = 添加新角色完整流程）
```

---

## 已知限制

- 仅 Windows（WPF + Win32 API）
- 气泡是矩形判定，不认透明像素
- Python 外挂版气泡不跟随桌宠移动，仅作备用
- 音色随 `START_CHAR` 自动切换，但对应模型目录需存在（暂无下载 UI）
- 角色素材不入库：体积大且为游戏资源派生内容，按 `docs/04` 用工具在本地生成

## 致谢

桌宠本体 [Desktop_Gremlin](https://github.com/Kritzkingvoid/Desktop_Gremlin) by Kritzkingvoid；
VITS 推理与音色 [UmaChat_WebApi](https://github.com/kagari-bi/UmaChat_WebApi) by kagari-bi；
模型 [Qwen3.5](https://github.com/QwenLM) by 阿里通义；角色素材版权归 Cygames。

本分支保留原项目说明与署名，并增加多角色集成补丁、词表和测试。
