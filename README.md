# Windows Automation Target (AutomationTarget)

一个面向客户端自动化测试练习的 **靶场项目**。基于 WPF (.NET 9) 构建,覆盖 Windows 平台上常见的 UI 控件类型,方便练习 FlaUI / WinAppDriver / UIAutomation 自动化脚本。

**全程用 Docker 构建,本机不需要安装 .NET SDK / Visual Studio。**

---

## 目录

- [项目结构](#项目结构)
- [功能模块 — 共 6 页](#功能模块--共-6-页)
- [前置要求](#前置要求)
- [环境配置(重要:不用改 DNS / 不用配镜像加速)](#环境配置)
- [完整跑起来的步骤](#完整跑起来的步骤)
  - [Step 0 — 确认 Docker Desktop 在跑](#step-0--确认-docker-desktop-在跑)
  - [Step 1 — 进入项目目录](#step-1--进入项目目录)
  - [Step 2 — 一键构建 + 导出 Windows 可执行文件](#step-2--一键构建--导出-windows-可执行文件)
  - [Step 3 — 验证产物](#step-3--验证产物)
  - [Step 4 — 启动应用](#step-4--启动应用)
  - [Step 5 — 逐页手动验证 6 个模块](#step-5--逐页手动验证-6-个模块)
- [(可选)用自动化脚本驱动这个靶场](#可选用自动化脚本驱动这个靶场)
- [Docker 构建目标参考](#docker-构建目标参考)
- [常见问题排查(本项目真实踩过的坑)](#常见问题排查)
- [为什么这样设计](#为什么这样设计)

---

## 项目结构

```
windows-automation-demo/
├── Dockerfile                    # 多阶段构建:builder → tester → packager → publish(scratch)
├── Directory.Build.props         # 全局 C# 语言版本、nullable、EnableWindowsTargeting
├── WindowsAutomationDemo.sln     # 解决方案(App + 测试项目)
├── app/
│   └── WpfClient/                # WPF 主程序(代码后置 View,无 ViewModel 样板)
│       ├── App.xaml / App.xaml.cs
│       ├── MainWindow.xaml / MainWindow.xaml.cs   # 6 页全部逻辑在这
│       ├── WpfClient.csproj
│       └── app.manifest          # PerMonitorV2 DPI + asInvoker(UIA 坐标精度关键)
├── tests/
│   └── WpfClient.Automation.Tests/   # FlaUI + xUnit 集成测试脚手架
│       ├── WpfClient.Automation.Tests.csproj
│       └── IntegrationTests.cs       # 骨架,需真机 + 运行中的 exe 才跑
└── publish-win/                  # ← 构建产物输出目录(exe + 原生 DLL)
```

## 功能模块 — 共 6 页

| # | 模块 | 使用的控件 | 可测场景 |
|---|------|-----------|---------|
| 1 | 登录 / 注册 | TextBox, PasswordBox, CheckBox, TextBlock(链接), Button, Tab 按钮 | 输入校验、状态切换、错误提示 |
| 2 | 数据仪表盘 | DataGrid, ComboBox, TextBox(搜索), Buttons | CRUD、排序、分页 |
| 3 | 设置中心 | ComboBox, Slider, ToggleSwitch, RadioButton, Button | 配置保存、实时预览 |
| 4 | 文件管理器 | OpenFileDialog, ProgressBar, 动态列表项 | 文件选择、拖拽区域 |
| 5 | 弹窗交互 | MessageBox(确认/错误/信息), 自定义模态窗口, TextBox 输入 | 窗口层级、模态阻塞 |
| 6 | 多步表单 | DatePicker, TextBox, ComboBox, 动态导航 | 表单流程、条件渲染 |

## 前置要求

| 依赖 | 是否必须 | 说明 |
|------|---------|------|
| **Docker Desktop** | ✅ 必须 | 容器化构建。必须处于运行状态(`docker info` 能输出 `Server Version:`) |
| **Windows 机器** | ✅ 必须 | WPF 依赖 Windows 运行时;产出的 `.exe` 只能在 Windows 上启动 |
| **Git Bash / MSYS2** | 推荐 | 本文档命令均为 bash 语法。PowerShell 用户见每步的等价命令 |
| **.NET 9 SDK** | ❌ 不需要 | 默认全程 Docker 构建,本机无需安装 |

## 环境配置

### 无需配置镜像加速 / 无需改 DNS / 无需动 daemon.json

本项目的 `Dockerfile` 已把 .NET SDK 基础镜像**按 digest 钉死**:

```dockerfile
ARG DOTNET_SDK_DIGEST=sha256:eeaa543fc683baaae7389e83786f749add545f68cd2fecff19212f23a3bec58f
FROM mcr.microsoft.com/dotnet/sdk:9.0-noble@${DOTNET_SDK_DIGEST} AS builder
```

BuildKit 会直接从**本地 buildx 内容缓存**解析该镜像,**完全离线**,不会去 MCR 重新拉取标签。因此:

- ✅ 不需要配置 `registry-mirrors`
- ✅ 不需要修改你的 DNS
- ✅ 不需要编辑 `daemon.json`

> **底层逻辑**:BuildKit 的 buildx 内容缓存 ≠ 经典 docker image store。digest 已在缓存里时,`docker build` 能离线跑通;但 `docker run <tag>` 会失败(它走 image store + 联网解析)。本项目只用 build,不用 run,所以无影响。
>
> **前提**:基础镜像 blob 已在本地 buildx 缓存中(本仓库已验证可用)。若换到一台全新机器、缓存为空且 MCR 不可达,可先在有网环境执行一次 `docker build --target builder .` 预热缓存。

---

## 完整跑起来的步骤

> 以下命令均为 **bash** 语法(Git Bash / MSYS2)。Windows 路径内部是反斜杠 `\`,但 `cd` 和 Docker 命令都接受正斜杠 `/`,bash 中统一用 POSIX 风格路径。

### Step 0 — 确认 Docker Desktop 在跑

从系统托盘打开 Docker Desktop,在 bash 中确认它正在响应:

```bash
docker info --format '{{.ServerVersion}}'
```

**期望输出**:类似 `27.5.1` 的版本号。

**如果报错**(`error during connect` / `pipe ... not found`):Docker Desktop 没启动或引擎未就绪。从托盘启动它,等状态变绿,重试。

### Step 1 — 进入项目目录

```bash
PROJECT_HOME="D:/automated_testing/client-automation-framework/windows-automation-demo"
cd "$PROJECT_HOME"
```

验证关键文件都在:

```bash
ls Dockerfile Directory.Build.props WindowsAutomationDemo.sln
ls app/WpfClient/MainWindow.xaml.cs app/WpfClient/app.manifest
```

**期望输出**:每个文件都列出来,无 `No such file`。

### Step 2 — 一键构建 + 导出 Windows 可执行文件

这是**唯一需要的构建命令**。它在 Linux 容器里完成还原 → 编译 → 发布,并把纯净产物导出到宿主机 `./publish-win/`:

```bash
docker build --progress=plain --target publish -o ./publish-win .
```

**这条命令做了什么**:

1. `--target publish` → 构建到最后的 `FROM scratch AS publish` 阶段(只含发布产物,无 Linux 系统文件)
2. `-o ./publish-win` → BuildKit 把该阶段的文件系统直接导出到宿主机目录
3. `--progress=plain` → 打印完整日志,方便看每步耗时和排错

**期望输出结尾**:

```
#15 [packager 1/1] RUN dotnet publish app/WpfClient/WpfClient.csproj -c Release -o /out -r win-x64 --self-contained -p:PublishSingleFile=true
#15 25.57   WpfClient -> /src/app/WpfClient/bin/Release/net9.0-windows/win-x64/WpfClient.dll
#15 26.30   WpfClient -> /out/
#15 DONE 26.5s
#16 exporting to client directory
#16 DONE ...
```

命令返回码应为 **0**。确认一下:

```bash
echo "BUILD_EXIT=$?"
```

> ⚠️ **不要用 `--target packager -o ...`**。`packager` 是完整的 Ubuntu SDK 根文件系统,导出到 Windows 时会尝试复刻 `/bin -> usr/bin` 符号链接,非管理员/非开发者模式没有建符号链接权限,会报:
> `failed to symlink publish-win\bin: ... A required privilege is not held by the client`。
> 提取产物**必须**用 `publish`(scratch)阶段。详见[常见问题排查](#常见问题排查)。

**首次构建**会拉 NuGet 包,可能几分钟;之后走缓存,`packager` 阶段约 26s。

### Step 3 — 验证产物

```bash
ls -la publish-win/
```

**期望看到**:

```
WpfClient.exe              ~126 MB    ← 主程序(单文件发布)
D3DCompiler_47_cor3.dll    ~4.7 MB    ← WPF 原生依赖
PenImc_cor3.dll            ~158 KB
PresentationNative_cor3.dll ~1.2 MB
vcruntime140_cor3.dll      ~125 KB    ← VC++ 运行时
wpfgfx_cor3.dll            ~1.9 MB    ← WPF 渲染
WpfClient.pdb              ~18 KB     ← 调试符号
```

确认 `WpfClient.exe` 是合法的 Windows 可执行文件(若装了 `file` 命令):

```bash
file publish-win/WpfClient.exe
```

**期望输出**:`PE32+ executable (GUI) x86-64, for MS Windows ...`

> 💡 单文件发布把托管代码打进了 exe,但 **WPF 原生库(`*_cor3.dll`、`vcruntime140_cor3.dll`)无法内嵌**,必须和 exe 同目录。**不要单独拷走 exe**,否则启动崩溃。

### Step 4 — 启动应用

**方式 A — bash(推荐,后台启动不阻塞终端)**:

```bash
cd publish-win/
./WpfClient.exe &
```

**方式 B — 文件资源管理器**:双击 `publish-win/WpfClient.exe`。

**方式 C — PowerShell(注意陷阱)**:

```powershell
cd publish-win
Start-Process .\WpfClient.exe
```

> ⚠️ **PowerShell 陷阱**:在**非交互式会话**(如脚本、CI、被自动化工具拉起的 shell)里,`Start-Process` 走 ShellExecute 可能被安全策略 veto,报 `The operation was canceled by the user`。此时改用 CreateProcess 路径:
> ```powershell
> $psi = New-Object System.Diagnostics.ProcessStartInfo
> $psi.FileName = "D:\automated_testing\client-automation-framework\windows-automation-demo\publish-win\WpfClient.exe"
> $psi.WorkingDirectory = Split-Path $psi.FileName
> $psi.UseShellExecute = $false
> $p = [System.Diagnostics.Process]::Start($psi)
> ```
> 交互式双击/bash 启动不受此影响。

**期望结果**:标题为 **"AutomationTarget v1.0"** 的窗口弹出,自动停留在登录页。

> 首次启动时单文件 exe 会先解压原生依赖到临时目录,可能几秒才出窗口,属正常。

### Step 5 — 逐页手动验证 6 个模块

点击左侧侧边栏在页面间切换(切换不重启应用)。逐页确认:

| 页面 | 应该看到 | 快速验证操作 | 预期结果 |
|------|---------|-------------|---------|
| **登录 / 注册** | 用户名、密码框、记住我复选框、提交按钮、邮箱注册区 | 不填用户名点 **Login** | 红色错误提示出现 |
| **数据仪表盘** | 五行数据表格、搜索框、排序下拉、底部分页按钮 | 点击列标题 | 排序箭头变化 |
| **设置中心** | 主题下拉、字体滑块、开关、单选组、保存按钮 | 拖动滑块 | 字体数字标签实时更新 |
| **文件管理器** | 灰色拖放卡片、"未上传文件"文字 | 点击灰色区域 | OpenFileDialog 弹出 |
| **弹窗交互** | Show Confirm/Error/Info 三按钮 + Open Modal Window | 点各按钮 | 弹出不同风格 MessageBox |
| **多步表单** | 三个编号圆圈 1-2-3、表单字段、Next 按钮 | 连点 Next 两次 | 到第 3 步审查界面,出现 Submit |

全部通过 = 靶场已就绪,可以开始写自动化脚本了。

---

## (可选)用自动化脚本驱动这个靶场

`tests/WpfClient.Automation.Tests/` 是 **FlaUI + xUnit** 脚手架。

**关键认知**:集成测试(`Category="Integration"`)**需要真机 Windows + 运行中的 exe**,不能在 Linux 容器里跑。Docker 的 `tester` 阶段用 `--filter "Category!=Integration&Category!=Automation"` 只跑单元测试,Linux CI 下集成测试自动跳过。

**本地跑集成测试的正确姿势**(在 Windows 上,不在 Docker 里):

1. 先按上面 Step 2–4 把 `WpfClient.exe` 构建并启动起来
2. 本机装 .NET 9 SDK(仅这一步需要;构建 exe 仍走 Docker)
3. 在 `IntegrationTests.cs` 里把骨架取消注释,指向你的 exe:
   ```csharp
   var exePath = @"D:\automated_testing\client-automation-framework\windows-automation-demo\publish-win\WpfClient.exe";
   _process = Process.Start(new ProcessStartInfo { FileName = exePath, UseShellExecute = true });
   Thread.Sleep(1500);  // 等单文件 exe 解压 + 窗口出现
   ```
4. 用 FlaUI 连上运行中的窗口:
   ```csharp
   var app = Application.Attach(_process.ProcessId);
   var automation = new UIA5Automation();
   var mainWindow = app.GetMainWindow(automation);
   Assert.Equal("AutomationTarget v1.0", mainWindow.Title);
   ```
5. 跑测试:
   ```bash
   dotnet test tests/WpfClient.Automation.Tests/ --filter "Category=Integration"
   ```

> 这正是这个靶场的用途——6 个页面、几十种控件状态,给你练 FlaUI 的元素定位、点击、输入、断言。

---

## Docker 构建目标参考

| 目标 | 命令 | 用途 | 产物 |
|------|------|------|------|
| `builder` | `docker build --target builder -t wpf-client-build .` | 还原 NuGet + 编译全部项目 | Docker 镜像(无宿主机产物) |
| `tester` | `docker build --target tester .` | 仅跑单元测试(过滤掉 Integration/Automation) | Pass/Fail 日志 |
| `packager` | (**内部阶段,勿配 `-o` 导出**) | 执行 `dotnet publish`,产物写到容器内 `/out` | 容器内 `/out` |
| `publish` | `docker build --target publish -o ./publish-win .` | **产物提取**:`FROM scratch`,文件系统即纯净发布产物 | `./publish-win/` 含 exe + 原生 DLL |

**Linux 产物**(如需):

```bash
docker build --target publish -o ./publish-linux . --build-arg TARGET_RID=linux-x64
```

> 为什么提取要用 `publish` 而不是 `packager`?见下方排查表第 3 条。

---

## 常见问题排查

本项目构建链路真实踩过的坑,逐条给症状 + 根因 + 解法:

### 1. `docker info` 报管道错误 / `Head "http://%2F%2F.%2Fpipe%2F...": ... system cannot find the file`

- **症状**:任何 docker 命令都连不上引擎
- **根因**:Docker Desktop 没启动,或 Linux 引擎未就绪
- **解法**:从托盘启动 Docker Desktop,等状态变绿。**不要改 DNS / 不要配 mirror**——本项目 digest 钉死,联网无关。

### 2. 构建到 `packager` 阶段报一堆 CS 编译错误(CS7036 / CS0103 / CS0117 ...)

- **症状**:`dotnet publish` 阶段爆出几十条 C# 错误
- **根因**:源码真有语义错误。**注意**:`builder` 阶段的 `dotnet build` 可能是**增量空操作**(源文件 mtime 比缓存产物旧 → 跳过编译),所以 builder 过了**不代表**能编译。**真正的裁判是 `packager` 的 `dotnet publish`**(全新 RID,强制全量重编译)。
- **解法**:按错误码逐个修。Roslyn 一次报全文件所有语义错误,**批量改完再构建**,别一条一改。常见:
  - `CS7036 Thickness`:`Thickness` 只有 1 参和 4 参构造,没有 2 参 → `new Thickness(16,6)` 改 `new Thickness(16,6,16,6)`
  - `CS0103 裸 Center/Extended/BottomRight`:枚举要带类型 → `VerticalAlignment.Center`、`DataGridSelectionMode.Extended`、`System.Windows.Controls.Primitives.TickPlacement.BottomRight`
  - `CS0117 StackPanel.Padding/CornerRadius`:`StackPanel` 没这俩属性,`Border` 才有 → 外面套 `Border`
  - `CS0117 MessageBoxImage.Success`:没这个值 → 用 `.Information`

### 3. 导出报 `failed to symlink publish-win\bin: ... A required privilege is not held by the client`

- **症状**:编译 + publish 都成功了(`WpfClient -> /out/`),但 `-o` 导出阶段炸在 symlink
- **根因**:`--target packager -o` 导的是整个 Ubuntu rootfs,含 `/bin -> usr/bin` 符号链接;Windows 非管理员/非开发者模式没有 `SeCreateSymbolicLinkPrivilege`
- **解法**:**提取产物必须用 `--target publish`**(scratch 阶段,只含发布产物,无 symlink)。即 Step 2 的命令。

### 4. `CS1926 ... app.manifest` 找不到文件

- **症状**:编译报 manifest 引用错误
- **根因**:`WpfClient.csproj` 里 `<ApplicationManifest>app.manifest</ApplicationManifest>` 指向了不存在的文件
- **解法**:确保 `app/WpfClient/app.manifest` 存在(本仓库已提供:PerMonitorV2 DPI + asInvoker + supportedOS)。**别删引用**——DPI awareness 对 UIAutomation 的 BoundingRectangle 坐标精度有用,高 DPI 屏上点击才不偏。

### 5. 启动报 `The operation was canceled by the user`(PowerShell)

- **症状**:`Start-Process WpfClient.exe` 在非交互式会话里被 veto
- **根因**:`Start-Process` 走 ShellExecute,被会话安全策略拦
- **解法**:改用 `[System.Diagnostics.Process]::Start()` + `UseShellExecute=$false`(走 CreateProcess)。见 Step 4 方式 C。

### 6. exe 启动即崩 / 找不到 DLL

- **症状**:双击 exe 闪退或报缺 DLL
- **根因**:只拷了 exe,没带同目录的 `*_cor3.dll` / `vcruntime140_cor3.dll`
- **解法**:整个 `publish-win/` 目录一起拷,exe 和原生 DLL 必须同目录。

---

## 为什么这样设计

- **Docker-first**:CI 构建零本地依赖,所有开发机行为一致。本机不装 .NET SDK 也能出 Windows exe(Linux 容器交叉编译 `win-x64`)。
- **digest 钉死基础镜像**:绕开 MCR 标签解析的间歇性 EOF reset,离线可构建,且**不碰用户的 DNS / mirror / daemon.json**。
- **scratch 提取阶段**:`FROM scratch AS publish` 让导出产物干净无 symlink,Windows 上无权限问题。
- **单文件发布**:`WpfClient.exe` 独立运行,无需安装运行时分发程序(原生 WPF 库除外,见上)。
- **代码后置视图**:直接 XAML 绑定,无 ViewModel 样板——聚焦自动化而非 MVVM 模式。
- **6 模块全覆盖**:认证、CRUD、设置、文件操作、弹窗、向导,覆盖常见 Windows UI 交互模式。
- **PerMonitorV2 DPI**:UIA 坐标精度关键,高 DPI 屏上 FlaUI 点击不偏。
