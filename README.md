# ZY Remote

ZY Remote 是一个用于 Android 手机控制 Windows 电脑屏幕的局域网远程控制工具。项目由 Windows 端和 Android 端组成，适合在同一局域网或手机热点环境下进行简单远程查看和触控操作。

> 本项目使用 ChatGPT 5.5（chatgpt5.5）辅助开发。

## 功能

- Android App 自动发现同一网络内的 Windows 端。
- Android App 显示 Windows 主屏幕画面。
- 支持触摸点击、拖动、滚动、右键、文本输入、回车、删除等常用控制。
- 支持横屏和竖屏显示。
- 支持适应屏幕、填充屏幕、流畅画质、高清画质切换。
- Windows 端使用 PIN 进行连接认证。
- Windows 端发布为自包含程序，目标电脑不需要单独安装 .NET 运行环境。

## 当前版本

- Windows Agent：`0.7.0`
- Android App：`0.7.1`

## 项目结构

```text
.
├─ android-app/      Android App 源码与构建脚本
├─ pc-agent/         Windows Agent 源码
├─ installer/        Windows 安装程序源码
├─ docs/             开发计划与架构设计文档
├─ branding/         ZY 品牌素材
└─ dist/             本地交付文件目录
```

## 快速使用

1. 在 Windows 电脑上安装并启动 `ZY Remote`。
2. 在 Android 手机上安装并打开 `ZY Remote`。
3. 手机和电脑连接到同一个局域网，或让电脑连接手机热点。
4. 在 App 中点击扫描，选择发现到的 Windows 端。
5. 输入 Windows 端显示的 PIN。
6. 连接后即可在手机上查看并控制电脑屏幕。

## 重新构建

Windows Agent：

```powershell
dotnet publish ".\pc-agent\PcAgent.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o ".\dist\pc-agent"
```

Android APK：

```powershell
powershell -ExecutionPolicy Bypass -File ".\android-app\build-apk.ps1"
```

Windows 安装程序：

```powershell
dotnet publish ".\installer\ZYRemoteSetup\ZYRemoteSetup.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o ".\dist\installer"
```

## 开源许可

本项目使用自定义免费使用许可，详见 [LICENSE](LICENSE)。

许可核心要求：

- 任何人都可以免费使用、复制、学习、修改、编译和分发本项目。
- 不得向他人收取本项目本身的许可费、授权费或激活费。
- 必须保留并声明 `ZY` 与 `ZY Remote` 标识。
- 不得删除、遮挡、替换、改名或歪曲 `ZY` 标识。
- 分发修改版本时，必须说明该版本经过修改，并继续保留本项目许可和声明。

注意：由于本项目要求保留 `ZY` 标识且不可更改，该许可是自定义许可，不等同于标准 OSI 许可。

## ZY 标识声明

`ZY` 与 `ZY Remote` 是本项目要求保留的项目标识。任何公开使用、修改、分发、打包、安装包、App、说明文档或二进制发布中，都必须清楚保留该标识，不得改成其他名称或图标来发布。

## AI 辅助开发声明

本项目使用 ChatGPT 5.5（chatgpt5.5）辅助完成需求分析、架构设计、代码实现、界面调整、构建打包和文档整理。

## 已知限制

- 当前主要面向同一局域网或热点网络使用。
- 当前只控制 Windows 主屏幕。
- 不支持 UAC 安全桌面和锁屏界面。
- 画面基于连续图像流，流畅度和专业商业远控软件仍有差距。
- Windows 防火墙弹窗出现时，需要允许专用网络访问。

## 免责声明

本项目按现状提供，不提供任何明示或暗示担保。使用者需要自行确认网络、安全、隐私和合规风险。作者和贡献者不对因使用、修改或分发本项目造成的任何直接或间接损失承担责任。
