# Android 控制 Windows 屏幕开发计划

## 1. 项目目标

做一个 Android App 形式的远程控制工具，让 Android 手机在同一局域网内连接 Windows 电脑，看到电脑屏幕并控制鼠标、键盘。

第一版不做虚拟显示器，不让 Windows 识别成第二块屏幕，只控制当前 Windows 桌面。

## 2. 第一版范围

第一版只追求可交付、可验证、可继续迭代。

必须包含：

- Windows 端控制程序。
- Android 原生 App。
- Android 连接 Windows 后可以看到主屏幕。
- Android 触摸可以控制 Windows 鼠标。
- Android 软键盘可以输入文字到 Windows。
- 局域网内通过电脑 IP 和连接密码访问。
- Windows 端可启动、停止服务。
- 提供运行说明。

第一版暂不包含：

- 公网远程控制。
- 虚拟显示器。
- 文件传输。
- 剪贴板同步。
- 多电脑账号体系。
- 商业级加密中继。
- Windows 锁屏和 UAC 安全桌面控制。

## 3. 默认技术决策

后续开发默认使用以下方案，除非实现阶段出现无法绕开的技术阻塞。

- Android 端：原生 Android App。首个可交付版本使用 Java 实现，避免额外 Kotlin/Gradle 插件下载依赖。
- Windows 端：C#/.NET 桌面程序。
- 第一版连接方式：同一 Wi-Fi 局域网，手动输入 Windows IP。
- 第一版画面传输：MJPEG 或连续 JPEG 帧流。
- 第一版控制通道：优先 WebSocket；在离线构建版本中使用 HTTP POST 控制事件作为稳定交付通道。
- 鼠标键盘注入：Windows SendInput。
- 屏幕采集：优先 Windows Graphics Capture 或 Desktop Duplication，必要时先用 GDI 方案跑通。
- 认证方式：Windows 端生成连接密码或 PIN，Android 端输入后连接。
- 坐标传输：Android 端发送归一化坐标，Windows 端映射到真实屏幕像素。

## 4. 开发前需要安装的软件

### 4.1 必装

1. Git for Windows
   - 用于代码版本管理。

2. .NET SDK
   - 推荐安装 .NET 10 SDK。
   - 如果本机开发工具链对 .NET 10 支持不好，可退回 .NET 8 LTS。

3. Android Studio
   - 用于 Android SDK、Platform Tools、Build Tools 和真机调试。
   - 首个可交付版本提供 `build-apk.ps1`，可不依赖 Gradle 直接用 Android SDK 构建 APK。

4. 一台 Android 手机
   - 建议 Android 9 或更高。
   - 开启开发者选项和 USB 调试。

5. 数据线
   - 用于首次安装和调试 Android App。

### 4.2 推荐安装

1. Visual Studio Community
   - 安装 ".NET desktop development" 工作负载。
   - 用于调试 Windows 桌面程序。

2. VS Code
   - 用于轻量查看和编辑项目文件。

3. Windows Terminal
   - 用于运行命令和查看日志。

### 4.3 网络准备

- Windows 电脑和 Android 手机连接同一个 Wi-Fi。
- Windows 防火墙允许本程序监听局域网端口。
- 第一版默认不支持跨公网访问。

## 5. 交付物定义

第一个可交付版本应包含：

- Windows 端可运行程序。
- Android 端 APK。
- 一份用户运行说明。
- 一份开发者构建说明。
- 基础连接密码机制。
- 可完成以下验证：
  - Android 连接 Windows。
  - Android 看到 Windows 主屏画面。
  - Android 点击 Windows 桌面图标或按钮。
  - Android 拖动窗口。
  - Android 在记事本中输入文字。

## 6. 里程碑计划

### M0：文档和环境确认

目标：

- 完成开发计划文档。
- 完成软件架构设计文档。
- 明确本机需要安装的软件。

完成标准：

- 本文档存在。
- 架构文档存在。
- 用户按清单安装开发环境后即可进入实现阶段。

### M1：项目骨架

目标：

- 创建 Windows Agent 项目。
- 创建 Android App 项目。
- 建立统一目录结构。
- 配置基础构建命令。

完成标准：

- Windows 项目可以启动空白服务。
- Android 项目可以安装到手机。
- 两端有基础日志输出。

### M2：连接和认证

目标：

- Windows 端启动本地服务。
- Android 端输入 IP、端口、密码。
- 建立 WebSocket 控制连接。

完成标准：

- 密码正确时连接成功。
- 密码错误时拒绝连接。
- Android 能看到连接状态。

### M3：屏幕画面传输

目标：

- Windows 端采集主屏画面。
- Windows 端压缩并发送画面。
- Android 端显示实时画面。

完成标准：

- Android 能看到 Windows 主屏。
- 第一版目标 10 到 20 FPS。
- 局域网内画面延迟可接受。

### M4：触摸控制鼠标

目标：

- Android 触摸映射为 Windows 鼠标事件。
- 支持点击、拖动、长按右键。

完成标准：

- 点击 Windows 按钮有效。
- 拖动窗口有效。
- 长按触发右键菜单。

### M5：键盘输入

目标：

- Android 软键盘输入发送到 Windows。
- Windows 端模拟键盘输入。

完成标准：

- 可以在记事本输入中文或英文。
- 可以发送 Enter、Backspace、Esc 等常用按键。

### M6：可交付打包

目标：

- Windows 端打包为可运行程序。
- Android 端打包为 APK。
- 补充使用说明。

完成标准：

- 用户可以按说明运行 Windows 端。
- 用户可以安装 Android APK。
- 同一局域网内完成远程控制闭环。

## 7. 验收标准

第一版验收用例：

1. Windows 启动控制端，显示本机 IP、端口和连接密码。
2. Android 安装 App 后输入 IP、端口和密码。
3. 连接成功后，Android 显示 Windows 主屏画面。
4. Android 点击 Windows 开始菜单或桌面图标，Windows 有响应。
5. Android 拖动一个窗口，Windows 窗口跟随移动。
6. Android 打开键盘，在 Windows 记事本输入文字。
7. 连续使用 15 分钟不崩溃。
8. 断开连接后可以重新连接。

## 8. 主要风险

### 8.1 画面延迟

风险：

- JPEG 帧流简单，但延迟和带宽可能不理想。

处理：

- 第一版限制分辨率和帧率。
- 后续升级 H.264 或 WebRTC。

### 8.2 Windows 权限

风险：

- UAC 弹窗、锁屏、安全桌面可能无法控制。

处理：

- 第一版明确不支持安全桌面。
- 后续评估以管理员权限运行或服务模式。

### 8.3 DPI 和坐标映射

风险：

- Windows 缩放比例、多屏幕会导致点击位置偏移。

处理：

- 第一版只支持主屏。
- 坐标使用归一化比例传输。
- Windows 端统一换算到物理屏幕坐标。

### 8.4 Android 输入法

风险：

- 中文输入、组合键、特殊键处理复杂。

处理：

- 第一版优先支持普通文本输入和常用控制键。
- 复杂快捷键后续迭代。

## 9. 后续增强方向

- 局域网设备自动发现。
- 二维码配对。
- H.264 低延迟视频。
- WebRTC 传输。
- 多显示器切换。
- 剪贴板同步。
- 文件传输。
- 横屏专用控制界面。
- 自定义手势。
- 公网穿透或中继服务器。
