# Android 控制 Windows 屏幕软件架构设计

## 1. 架构概览

系统由两端组成：

- Android App：负责显示远程屏幕、采集触摸和键盘输入。首个可交付版本使用原生 Java 实现。
- Windows Agent：负责采集屏幕、发送画面、接收控制事件并注入到 Windows。

第一版只支持局域网直连。

```text
Android App
  |-- video stream over HTTP/MJPEG or frame channel
  |-- control events over WebSocket or HTTP POST fallback
  v
Windows Agent
  |-- screen capture
  |-- frame encoding
  |-- input injection
  v
Windows Desktop
```

## 2. 进程和模块

### 2.1 Windows Agent

Windows Agent 是安装或直接运行在电脑上的控制端程序。

核心模块：

- TrayApp
- AgentServer
- AuthService
- ScreenCaptureService
- FrameEncoder
- StreamServer
- ControlChannel
- InputInjector
- CoordinateMapper
- ConfigStore
- Logger

#### TrayApp

职责：

- 显示程序运行状态。
- 显示本机 IP、端口、连接密码。
- 提供启动服务、停止服务、重置密码入口。
- 显示当前 Android 连接状态。

第一版可以先做普通窗口，后续再做系统托盘。

#### AgentServer

职责：

- 管理 Windows 端服务生命周期。
- 启动画面流服务。
- 启动 WebSocket 控制通道。
- 维护当前会话。

#### AuthService

职责：

- 生成连接密码或 PIN。
- 校验 Android 端连接请求。
- 生成会话 token。

第一版认证流程：

```text
Android 输入 IP、端口、PIN
Windows 校验 PIN
校验成功后建立会话
后续请求携带 session token
```

#### ScreenCaptureService

职责：

- 采集 Windows 主屏幕画面。
- 输出原始帧。
- 提供目标帧率控制。

优先实现顺序：

1. 简单可用方案：GDI BitBlt 截屏。
2. 性能优化方案：Windows Graphics Capture。
3. 高性能方案：Desktop Duplication API。

第一版可以先使用最容易稳定跑通的方案。

#### FrameEncoder

职责：

- 将原始屏幕帧编码为可传输格式。
- 控制图片质量、分辨率和帧率。

第一版：

- JPEG 编码。
- 最大宽度默认限制为 1280。
- JPEG 质量默认 60 到 75。
- 目标帧率 10 到 20 FPS。

后续：

- H.264。
- WebRTC 视频轨。
- 硬件编码。

#### StreamServer

职责：

- 向 Android 端发送屏幕画面。

第一版接口建议：

```text
GET /stream?token={sessionToken}
```

返回：

```text
multipart/x-mixed-replace
```

也就是 MJPEG 流。

#### ControlChannel

职责：

- 接收 Android 端控制事件。
- 将事件交给 InputInjector。
- 反馈执行结果或错误信息。

第一版接口建议：

```text
ws://{host}:{port}/control?token={sessionToken}
```

离线可交付版本同时提供 HTTP POST 备用接口：

```text
POST /api/control?token={sessionToken}
```

#### InputInjector

职责：

- 调用 Windows API 注入鼠标事件。
- 调用 Windows API 注入键盘事件。

第一版使用 Windows SendInput。

支持事件：

- mouse_move
- mouse_down
- mouse_up
- mouse_click
- mouse_wheel
- key_text
- key_down
- key_up

#### CoordinateMapper

职责：

- 将 Android 端归一化坐标映射到 Windows 屏幕坐标。
- 处理屏幕尺寸和 DPI 缩放。

第一版规则：

- Android 只发送 0 到 1 的 x、y 比例。
- Windows 端根据主屏实际像素换算。
- 第一版只支持主屏。

## 3. Android App

Android App 是用户实际操作入口。

核心模块：

- ConnectionScreen
- RemoteControlScreen
- ConnectionManager
- StreamClient
- FrameRenderer
- TouchController
- KeyboardBridge
- GestureMapper
- AppSettings
- Logger

### 3.1 ConnectionScreen

职责：

- 输入 Windows IP。
- 输入端口。
- 输入连接密码。
- 显示连接状态。

第一版不做自动发现，后续再加入 mDNS 或 UDP 广播。

### 3.2 RemoteControlScreen

职责：

- 显示远程 Windows 屏幕。
- 承载触摸操作区域。
- 提供键盘、断开连接、设置入口。

### 3.3 ConnectionManager

职责：

- 发起认证请求。
- 保存会话 token。
- 维护连接状态。
- 断线后允许用户重连。

### 3.4 StreamClient

职责：

- 连接 Windows 画面接口。
- 读取 MJPEG 或连续 JPEG 图片帧。
- 将帧交给 FrameRenderer。

### 3.5 FrameRenderer

职责：

- 将收到的画面显示在 Android 屏幕上。
- 保持画面比例。
- 支持横竖屏适配。

第一版显示策略：

- 默认等比缩放完整显示。
- 黑边允许存在。
- 坐标映射基于实际画面显示区域计算。

### 3.6 TouchController

职责：

- 监听 Android 触摸事件。
- 将手势转换成远程控制事件。

第一版手势：

- 单指点击：左键点击。
- 单指拖动：鼠标移动或拖拽。
- 长按：右键点击。
- 双指上下滑动：滚轮。

### 3.7 KeyboardBridge

职责：

- 调起 Android 软键盘。
- 发送普通文本输入。
- 发送常用按键。

第一版支持：

- 文本输入。
- Enter。
- Backspace。
- Esc。
- Tab。

## 4. 通信协议

### 4.1 认证

请求：

```json
{
  "type": "auth",
  "pin": "123456",
  "clientName": "Android Phone"
}
```

响应：

```json
{
  "type": "auth_result",
  "success": true,
  "token": "session-token",
  "screen": {
    "width": 1920,
    "height": 1080
  }
}
```

### 4.2 鼠标事件

```json
{
  "type": "pointer",
  "action": "move",
  "x": 0.52,
  "y": 0.43,
  "buttons": []
}
```

```json
{
  "type": "pointer",
  "action": "down",
  "x": 0.52,
  "y": 0.43,
  "button": "left"
}
```

```json
{
  "type": "pointer",
  "action": "up",
  "x": 0.52,
  "y": 0.43,
  "button": "left"
}
```

### 4.3 滚轮事件

```json
{
  "type": "wheel",
  "deltaX": 0,
  "deltaY": -120
}
```

### 4.4 文本输入

```json
{
  "type": "text",
  "value": "hello"
}
```

### 4.5 特殊按键

```json
{
  "type": "key",
  "action": "down",
  "key": "ENTER"
}
```

```json
{
  "type": "key",
  "action": "up",
  "key": "ENTER"
}
```

## 5. 数据流

### 5.1 连接流程

```text
Windows Agent 启动
Windows Agent 生成 PIN
Android 输入 IP、端口、PIN
Android 请求认证
Windows 返回 session token
Android 建立画面流
Android 建立控制通道
用户开始远程控制
```

### 5.2 画面流

```text
Windows Desktop
  -> ScreenCaptureService
  -> FrameEncoder
  -> StreamServer
  -> Android StreamClient
  -> FrameRenderer
```

### 5.3 控制流

```text
Android TouchController
  -> GestureMapper
  -> ControlChannel
  -> Windows InputInjector
  -> Windows Desktop
```

## 6. 安全设计

第一版安全边界：

- 仅监听局域网。
- 必须输入 PIN 才能连接。
- 每次启动可以生成新的 PIN。
- 控制通道需要 session token。
- 日志不记录密码明文。

第一版不承诺：

- 公网安全访问。
- 企业级账号权限。
- 端到端加密审计。

后续增强：

- TLS。
- 二维码配对。
- 设备白名单。
- 固定设备信任。
- 操作审计日志。

## 7. 错误处理

Windows Agent：

- 端口被占用时提示更换端口。
- 屏幕采集失败时显示错误。
- Android 断开后释放会话。
- 控制事件异常时记录日志但不中断服务。

Android App：

- IP 不可达时提示连接失败。
- PIN 错误时提示认证失败。
- 画面流断开时显示重连入口。
- WebSocket 断开时停止发送控制事件。

## 8. 性能目标

第一版目标：

- 画面帧率：10 到 20 FPS。
- 局域网内可感知延迟：尽量低于 800ms。
- 连续运行：至少 15 分钟。
- 主屏分辨率：支持 1920x1080，必要时下采样到 1280 宽。

后续目标：

- H.264 后达到 25 到 30 FPS。
- 局域网延迟优化到 150 到 300ms。
- 支持更高分辨率和多屏幕。

## 9. 建议目录结构

```text
/
  docs/
    android-remote-control-development-plan.md
    android-remote-control-architecture.md
  pc-agent/
    src/
    tests/
    README.md
  android-app/
    app/
    README.md
  README.md
```

## 10. 可交付版本标准

一个版本可以称为可交付，需要同时满足：

- Windows Agent 可启动。
- Android APK 可安装。
- 两端可以在同一 Wi-Fi 下连接。
- Android 可以看到 Windows 主屏。
- Android 可以点击、拖动和输入文字。
- 有基本认证。
- 有运行说明。
- 有已知限制说明。
