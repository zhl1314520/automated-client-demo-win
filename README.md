# Windows Automation Target (AutomationTarget)

一个面向客户端自动化测试练习的 **靶场项目**。基于 WPF 构建，覆盖 Windows 平台上所有常见 UI 控件类型，方便练习 FlaUI / WinAppDriver / UIAutomation 自动化脚本。

## 项目结构

```
WindowsAutomationDemo/
├── Dockerfile                    # 多阶段 CI 构建（SDK 还原 → 编译 → 打包）
├── Directory.Build.props         # 全局 C# 语言版本、nullable、implicit usings
├── WindowsAutomationDemo.sln     # 解决方案（App + 测试项目）
├── app/
│   └── WpfClient/                # WPF 主程序（MVVM 友好，代码后置 View）
│       ├── App.xaml
│       ├── App.xaml.cs
│       ├── MainWindow.xaml
│       └── MainWindow.xaml.cs
└── tests/
    └── WpfClient.Automation.Tests/  # FlaUI + xUnit 集成测试
        ├── WpfClient.Automation.Tests.csproj
        └── IntegrationTests.cs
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

- **Docker Desktop** — 用于容器化构建。必须处于运行状态（`docker info` 能输出 `Server Version:`）
- **Windows 机器** — WPF 依赖 Windows 运行时；发布的 `.exe` 只能在 Windows 上启动
- **(可选)** .NET 9 SDK — 仅在本地 `dotnet publish` 时需要。默认工作流使用 Docker 全程构建，不需要安装

## 环境配置

### Docker 镜像加速（如果拉取缓慢或失败）

如果执行 `docker pull` 时出现 DNS 超时或连接拒绝，在 Docker Desktop 中配置镜像：

1. 打开 **Docker Desktop** → **Settings**（齿轮图标）
2. 进入 **General** → **Docker Engine**
3. 将内容替换为以下 JSON（添加 `"registry-mirrors"` 数组）：
   ```json
   {
     "registry-mirrors": [
       "https://docker.m.daocloud.io",
       "https://mirror.ccs.tencentyun.com",
       "https://repo.huaweicloud.com/docker"
     ]
   }
   ```
4. 点击右下角 **Apply & Restart**
5. 验证：执行 `docker pull hello-world` → 应打印 `Hello from Docker!`

## 分步构建指南

以下所有命令均为 **bash** 语法，兼容 Git Bash / MSYS2。在你的终端中按顺序执行。

> **注意：** Windows 下路径内部是反斜杠 `\`，但 `cd` 和 Docker 命令都接受正斜杠 `/`。bash 中统一用 POSIX 风格路径。

### Step 1 — 启动 Docker Desktop

从系统托盘打开 Docker Desktop。在 bash 中确认它正在响应：

```bash
docker info --format '{{.ServerVersion}}'
```

期望输出类似 `27.x.x`。如果出现管道或连接错误，重启 Docker Desktop。

### Step 2 — 进入项目目录

定义并进入项目根目录：

```bash
PROJECT_HOME="D:/automated_testing/client-automation-framework/windows-automation-demo"
cd "$PROJECT_HOME"
```

验证文件结构是否完整：

```bash
ls -R
```

你应该看到：`Dockerfile`、`WindowsAutomationDemo.sln`、`app/WpfClient/`、`tests/...`

### Step 3 — 运行构建流水线

该命令在单个 Linux 容器中依次完成：
- 下载 NuGet 包（首次后缓存命中）
- 还原 .NET 项目图
- 编译 WpfClient 和测试项目

```bash
docker build --target builder -t wpf-client-build .
```

期望输出以 `Successfully built <image-id>` 和 `Successfully tagged wpf-client-build:latest` 结尾。

如果这一步失败：检查网络连接，然后确认没有其他代理/防火墙拦截 Docker。

### Step 4 — 发布 Windows 可执行文件

WPF 需要 Windows 运行时支持。本步骤产出独立部署的 `.exe` 包：

```bash
mkdir -p publish-win
docker build --target packager -o ./publish-win .
```

使用 Docker 的输出目录功能，将编译好的二进制文件直接复制到宿主机的 `./publish-win/` 目录下，无需额外传输。

命令执行完成后确认输出：

```bash
ls -la publish-win/
```

查找 `WpfClient.exe` 及其关联的 DLL 文件。

### Step 5 — 启动应用

进入发布目录并启动可执行文件：

```bash
cd publish-win/
start cmd /k WpfClient.exe
```

或者直接在文件资源管理器中双击 `WpfClient.exe`。标题为 **"AutomationTarget v1.0"** 的窗口弹出，自动停留在登录页面。

### Step 6 — 浏览 6 个页面

点击左侧侧边栏即可在不同页面间切换，每次切换不会重启应用：

| 页面 | 应该看到的内容 | 快速验证 |
|------|---------------|---------|
| **登录 / 注册** | 用户名、密码框、记住我复选框、提交按钮、邮箱注册区域 | 不填用户名点 Login → 红色错误提示出现 |
| **数据仪表盘** | 五行数据表格、搜索框、排序下拉、底部分页按钮 | 点击列标题可见排序箭头变化 |
| **设置中心** | 主题下拉框、字体滑块、开关、单选组、保存按钮 | 拖动滑块 → 字体数字标签实时更新 |
| **文件管理器** | 灰色拖放卡片、"未上传文件"文字 | 点击灰色区域 → OpenFileDialog 弹出 |
| **弹窗交互** | 三个按钮 Show Confirm/Error/Info，以及 Open Modal Window | 点击各按钮 → 弹出不同风格的 MessageBox |
| **多步表单** | 三个编号圆圈 1-2-3，表单字段，Next 按钮 | 连续点击 Next 两次 → 到达第 3 步审查界面，出现 Submit 按钮 |

## Docker 构建目标参考

| 目标 | 命令 | 用途 | 产物 |
|------|------|------|------|
| `builder` | `docker build --target builder -t wpf-client-build .` | 还原 NuGet 包 + 编译全部项目 | Docker 镜像（无宿主机产物） |
| `tester` | `docker build --target tester .` | 仅运行单元测试（无需 UI） | Pass/Fail 日志 |
| `packager` | `docker build --target packager -o ./publish-win .`（默认 win-x64）<br/>或 `docker build --target packager -o ./publish-linux . --build-arg TARGET_RID=linux-x64 .`（仅限 CI/调试 Linux 产物） | 发布自包含 Windows exe（默认），也可输出 Linux 产物 | `./publish-win/` 文件夹含 `.exe` |

## 为什么这样设计？

- **Docker-first**：CI 构建零本地依赖。所有开发机行为一致。
- **单文件发布**：`WpfClient.exe` 独立运行——无需安装任何运行时分发程序。
- **代码后置视图**：直接 XAML 绑定。没有 ViewModel 样板代码开销——聚焦自动化而非 MVVM 模式。
- **6 个模块全覆盖**：认证、CRUD、设置、文件操作、弹窗、向导。覆盖常见的 Windows UI 交互模式。
- **xUnit 测试脚手架**：已配置 FlaUI 引用。在你自己编写的测试脚本中驱动运行中的应用。
