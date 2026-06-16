const pptxgen = require("pptxgenjs");

const pres = new pptxgen();
pres.layout = "LAYOUT_16x9";
pres.title = "ZY Remote - 局域网 Android 控制 Windows 工具";

// ─── 色彩系统 ───────────────────────────────────────────────
const C = {
  navy:    "1B2A4A",   // 主色  深蓝
  blue:    "2563EB",   // 强调  亮蓝
  lightBg: "F0F4FF",   // 浅底
  white:   "FFFFFF",
  text:    "1E293B",
  muted:   "64748B",
  accent:  "38BDF8",   // 天蓝 highlight
  green:   "22C55E",
  orange:  "F59E0B",
};

const makeShadow = () => ({ type: "outer", blur: 8, offset: 3, angle: 135, color: "000000", opacity: 0.12 });

// ═══════════════════════════════════════════════════════
// Slide 1 — 封面
// ═══════════════════════════════════════════════════════
{
  const s = pres.addSlide();
  s.background = { color: C.navy };

  // 左侧竖条装饰
  s.addShape(pres.shapes.RECTANGLE, { x: 0, y: 0, w: 0.25, h: 5.625, fill: { color: C.blue } });

  // 右侧大圆装饰
  s.addShape(pres.shapes.OVAL, {
    x: 6.8, y: -1.2, w: 4.2, h: 4.2,
    fill: { color: C.blue, transparency: 80 }, line: { color: C.blue, transparency: 60, width: 1 }
  });
  s.addShape(pres.shapes.OVAL, {
    x: 7.8, y: 2.5, w: 2.8, h: 2.8,
    fill: { color: C.accent, transparency: 85 }, line: { color: C.accent, transparency: 70, width: 1 }
  });

  // 产品名
  s.addText("ZY Remote", {
    x: 0.6, y: 1.3, w: 7, h: 1.1,
    fontSize: 48, bold: true, color: C.white, fontFace: "Arial Black", margin: 0
  });

  // 副标题
  s.addText("局域网 Android 控制 Windows 工具", {
    x: 0.6, y: 2.55, w: 7, h: 0.7,
    fontSize: 22, color: C.accent, fontFace: "Arial", margin: 0
  });

  // 描述
  s.addText("用手机屏幕，随时随地控制你的电脑", {
    x: 0.6, y: 3.35, w: 6, h: 0.5,
    fontSize: 15, color: "A0AEC0", fontFace: "Arial", margin: 0
  });

  // 版本 tag
  s.addShape(pres.shapes.RECTANGLE, { x: 0.6, y: 4.3, w: 1.5, h: 0.36, fill: { color: C.blue }, rectRadius: 0.05 });
  s.addText("v0.7.0", {
    x: 0.6, y: 4.3, w: 1.5, h: 0.36,
    fontSize: 13, bold: true, color: C.white, align: "center", valign: "middle", margin: 0
  });
}

// ═══════════════════════════════════════════════════════
// Slide 2 — 项目概述
// ═══════════════════════════════════════════════════════
{
  const s = pres.addSlide();
  s.background = { color: C.white };

  // 顶部深色 header bar
  s.addShape(pres.shapes.RECTANGLE, { x: 0, y: 0, w: 10, h: 1.0, fill: { color: C.navy } });
  s.addText("项目概述", { x: 0.5, y: 0.15, w: 9, h: 0.7, fontSize: 28, bold: true, color: C.white, margin: 0 });

  // 左右两栏布局
  // 左：产品定义
  s.addShape(pres.shapes.RECTANGLE, {
    x: 0.4, y: 1.25, w: 4.4, h: 3.8,
    fill: { color: C.lightBg }, shadow: makeShadow()
  });
  s.addShape(pres.shapes.RECTANGLE, { x: 0.4, y: 1.25, w: 0.07, h: 3.8, fill: { color: C.blue } });
  s.addText("什么是 ZY Remote？", {
    x: 0.6, y: 1.4, w: 4.0, h: 0.5,
    fontSize: 16, bold: true, color: C.navy, margin: 0
  });
  s.addText([
    { text: "ZY Remote 是一款运行在局域网内的\n", options: { breakLine: false } },
    { text: "Android 控制 Windows 的远程桌面工具。\n\n", options: { breakLine: false } },
    { text: "Windows 端（Agent）", options: { bold: true, color: C.blue, breakLine: false } },
    { text: "：采集主屏幕，提供\n认证与控制接口。\n\n", options: { breakLine: false } },
    { text: "Android 端（App）", options: { bold: true, color: C.blue, breakLine: false } },
    { text: "：实时显示电脑屏幕，\n接收触摸和键盘输入。", options: {} }
  ], {
    x: 0.6, y: 2.0, w: 4.0, h: 2.8,
    fontSize: 13.5, color: C.text, fontFace: "Arial"
  });

  // 右：核心价值
  s.addShape(pres.shapes.RECTANGLE, {
    x: 5.2, y: 1.25, w: 4.4, h: 3.8,
    fill: { color: C.lightBg }, shadow: makeShadow()
  });
  s.addShape(pres.shapes.RECTANGLE, { x: 5.2, y: 1.25, w: 0.07, h: 3.8, fill: { color: C.accent } });
  s.addText("核心价值", {
    x: 5.4, y: 1.4, w: 4.0, h: 0.5,
    fontSize: 16, bold: true, color: C.navy, margin: 0
  });

  const valueItems = [
    ["🚀", "即装即用", "无需配置外网，局域网直连"],
    ["🔒", "安全可靠", "PIN 码认证 + Session Token"],
    ["📱", "跨设备", "手机触摸即可操控电脑"],
    ["⚡", "轻量高效", "自带 .NET 运行时，绿色部署"],
  ];
  valueItems.forEach(([icon, title, desc], i) => {
    const y = 2.0 + i * 0.82;
    s.addText(icon, { x: 5.4, y, w: 0.45, h: 0.55, fontSize: 18, align: "center", margin: 0 });
    s.addText(title, { x: 5.9, y: y + 0.0, w: 3.5, h: 0.3, fontSize: 13, bold: true, color: C.navy, margin: 0 });
    s.addText(desc,  { x: 5.9, y: y + 0.3, w: 3.5, h: 0.3, fontSize: 11, color: C.muted, margin: 0 });
  });
}

// ═══════════════════════════════════════════════════════
// Slide 3 — 系统架构
// ═══════════════════════════════════════════════════════
{
  const s = pres.addSlide();
  s.background = { color: C.white };

  s.addShape(pres.shapes.RECTANGLE, { x: 0, y: 0, w: 10, h: 1.0, fill: { color: C.navy } });
  s.addText("系统架构", { x: 0.5, y: 0.15, w: 9, h: 0.7, fontSize: 28, bold: true, color: C.white, margin: 0 });

  // Android 端 box
  s.addShape(pres.shapes.RECTANGLE, {
    x: 0.4, y: 1.2, w: 2.8, h: 4.0,
    fill: { color: "EFF6FF" }, shadow: makeShadow()
  });
  s.addShape(pres.shapes.RECTANGLE, { x: 0.4, y: 1.2, w: 2.8, h: 0.38, fill: { color: C.blue } });
  s.addText("Android App", { x: 0.4, y: 1.2, w: 2.8, h: 0.38, fontSize: 14, bold: true, color: C.white, align: "center", valign: "middle", margin: 0 });

  const androidModules = ["ConnectionScreen", "StreamClient", "FrameRenderer", "TouchController", "KeyboardBridge", "GestureMapper"];
  androidModules.forEach((m, i) => {
    s.addShape(pres.shapes.RECTANGLE, { x: 0.55, y: 1.75 + i * 0.52, w: 2.5, h: 0.38, fill: { color: C.white }, shadow: makeShadow() });
    s.addText(m, { x: 0.55, y: 1.75 + i * 0.52, w: 2.5, h: 0.38, fontSize: 11.5, color: C.navy, align: "center", valign: "middle", margin: 0 });
  });

  // 中间箭头区域
  s.addShape(pres.shapes.RECTANGLE, { x: 3.6, y: 1.2, w: 2.8, h: 4.0, fill: { color: "F8FAFC" }, shadow: makeShadow() });
  s.addShape(pres.shapes.RECTANGLE, { x: 3.6, y: 1.2, w: 2.8, h: 0.38, fill: { color: C.muted } });
  s.addText("通信协议", { x: 3.6, y: 1.2, w: 2.8, h: 0.38, fontSize: 14, bold: true, color: C.white, align: "center", valign: "middle", margin: 0 });

  const protocols = [
    { label: "画面传输", desc: "HTTP MJPEG Stream", color: C.blue },
    { label: "控制通道", desc: "WebSocket / HTTP POST", color: C.accent },
    { label: "自动发现", desc: "UDP 广播 (5056)", color: C.green },
    { label: "认证", desc: "PIN → Session Token", color: C.orange },
  ];
  protocols.forEach((p, i) => {
    const y = 1.75 + i * 0.8;
    s.addShape(pres.shapes.RECTANGLE, { x: 3.7, y, w: 2.6, h: 0.6, fill: { color: C.white }, shadow: makeShadow() });
    s.addShape(pres.shapes.RECTANGLE, { x: 3.7, y, w: 0.06, h: 0.6, fill: { color: p.color } });
    s.addText(p.label, { x: 3.85, y: y + 0.02, w: 2.3, h: 0.28, fontSize: 12, bold: true, color: C.navy, margin: 0 });
    s.addText(p.desc,  { x: 3.85, y: y + 0.3,  w: 2.3, h: 0.24, fontSize: 10.5, color: C.muted, margin: 0 });
  });

  // Windows 端 box
  s.addShape(pres.shapes.RECTANGLE, {
    x: 6.8, y: 1.2, w: 2.8, h: 4.0,
    fill: { color: "F0FDF4" }, shadow: makeShadow()
  });
  s.addShape(pres.shapes.RECTANGLE, { x: 6.8, y: 1.2, w: 2.8, h: 0.38, fill: { color: C.green } });
  s.addText("Windows Agent", { x: 6.8, y: 1.2, w: 2.8, h: 0.38, fontSize: 14, bold: true, color: C.white, align: "center", valign: "middle", margin: 0 });

  const winModules = ["AgentServer", "AuthService", "ScreenCaptureService", "FrameEncoder", "StreamServer", "InputInjector"];
  winModules.forEach((m, i) => {
    s.addShape(pres.shapes.RECTANGLE, { x: 6.95, y: 1.75 + i * 0.52, w: 2.5, h: 0.38, fill: { color: C.white }, shadow: makeShadow() });
    s.addText(m, { x: 6.95, y: 1.75 + i * 0.52, w: 2.5, h: 0.38, fontSize: 11.5, color: C.navy, align: "center", valign: "middle", margin: 0 });
  });
}

// ═══════════════════════════════════════════════════════
// Slide 4 — 快速使用
// ═══════════════════════════════════════════════════════
{
  const s = pres.addSlide();
  s.background = { color: C.white };

  s.addShape(pres.shapes.RECTANGLE, { x: 0, y: 0, w: 10, h: 1.0, fill: { color: C.navy } });
  s.addText("快速开始", { x: 0.5, y: 0.15, w: 9, h: 0.7, fontSize: 28, bold: true, color: C.white, margin: 0 });

  const steps = [
    { num: "1", title: "安装 Windows Agent", desc: "运行 ZYRemoteSetup-v0.7.0.exe\n自带 .NET 运行时，无需额外安装", color: C.blue },
    { num: "2", title: "启动并记录 PIN", desc: "Agent 启动后显示局域网 IP\n和本次连接 PIN 码", color: C.accent },
    { num: "3", title: "安装 Android APK", desc: "安装 zy-remote-debug-v0.7.0.apk\n打开 App", color: C.green },
    { num: "4", title: "扫描 / 输入连接", desc: "点击 Scan 自动发现，或手动输入\nIP:5055 + PIN 码", color: C.orange },
    { num: "5", title: "开始远程控制", desc: "连接后即可看到电脑画面\n触摸手机屏幕操控鼠标", color: "A855F7" },
  ];

  steps.forEach((step, i) => {
    const col = i % 3;
    const row = Math.floor(i / 3);
    const x = 0.4 + col * 3.1;
    const y = 1.25 + row * 2.05;
    const w = 2.75;
    const h = 1.75;

    s.addShape(pres.shapes.RECTANGLE, { x, y, w, h, fill: { color: C.white }, shadow: makeShadow() });
    s.addShape(pres.shapes.RECTANGLE, { x, y, w, h: 0.06, fill: { color: step.color } });

    // 圆形数字
    s.addShape(pres.shapes.OVAL, { x: x + 0.12, y: y + 0.16, w: 0.44, h: 0.44, fill: { color: step.color } });
    s.addText(step.num, { x: x + 0.12, y: y + 0.16, w: 0.44, h: 0.44, fontSize: 14, bold: true, color: C.white, align: "center", valign: "middle", margin: 0 });

    s.addText(step.title, { x: x + 0.65, y: y + 0.18, w: w - 0.75, h: 0.42, fontSize: 13, bold: true, color: C.navy, margin: 0 });
    s.addText(step.desc,  { x: x + 0.12, y: y + 0.72, w: w - 0.2,  h: 0.85, fontSize: 11, color: C.muted, margin: 0 });
  });
}

// ═══════════════════════════════════════════════════════
// Slide 5 — Android 操作指南
// ═══════════════════════════════════════════════════════
{
  const s = pres.addSlide();
  s.background = { color: C.white };

  s.addShape(pres.shapes.RECTANGLE, { x: 0, y: 0, w: 10, h: 1.0, fill: { color: C.navy } });
  s.addText("Android 操作指南", { x: 0.5, y: 0.15, w: 9, h: 0.7, fontSize: 28, bold: true, color: C.white, margin: 0 });

  // 左：触控操作
  s.addShape(pres.shapes.RECTANGLE, { x: 0.4, y: 1.15, w: 4.5, h: 4.1, fill: { color: C.lightBg }, shadow: makeShadow() });
  s.addShape(pres.shapes.RECTANGLE, { x: 0.4, y: 1.15, w: 4.5, h: 0.38, fill: { color: C.blue } });
  s.addText("触控手势", { x: 0.4, y: 1.15, w: 4.5, h: 0.38, fontSize: 14, bold: true, color: C.white, align: "center", valign: "middle", margin: 0 });

  const gestures = [
    ["👆 单指点击", "左键点击"],
    ["✋ 单指拖动", "拖动鼠标"],
    ["🖱️ 右键按钮", "右键点击"],
    ["⌨️ 输入框 → 发送", "文本输入到电脑"],
    ["↵ Enter 按钮", "发送回车键"],
    ["⌫ 退格按钮", "发送 Backspace"],
  ];
  gestures.forEach(([g, d], i) => {
    const y = 1.68 + i * 0.57;
    s.addShape(pres.shapes.RECTANGLE, { x: 0.55, y, w: 4.2, h: 0.44, fill: { color: C.white }, shadow: makeShadow() });
    s.addText(g, { x: 0.65, y, w: 2.4, h: 0.44, fontSize: 12, bold: true, color: C.navy, valign: "middle", margin: 0 });
    s.addText(d, { x: 3.1, y, w: 1.55, h: 0.44, fontSize: 11, color: C.muted, valign: "middle", margin: 0 });
  });

  // 右：画面控制
  s.addShape(pres.shapes.RECTANGLE, { x: 5.2, y: 1.15, w: 4.5, h: 4.1, fill: { color: "F0FDF4" }, shadow: makeShadow() });
  s.addShape(pres.shapes.RECTANGLE, { x: 5.2, y: 1.15, w: 4.5, h: 0.38, fill: { color: C.green } });
  s.addText("画面与模式", { x: 5.2, y: 1.15, w: 4.5, h: 0.38, fontSize: 14, bold: true, color: C.white, align: "center", valign: "middle", margin: 0 });

  const modes = [
    ["📐 适应", "完整显示电脑画面"],
    ["🖥️ 填充", "铺满手机，可能裁切"],
    ["↔️ 横屏", "切换横屏模式"],
    ["↕️ 竖屏", "切换竖屏模式"],
    ["🛠️ 工具", "横屏下呼出操作区"],
    ["🔵 流畅 / 高清", "低延迟 or 高画质切换"],
  ];
  modes.forEach(([m, d], i) => {
    const y = 1.68 + i * 0.57;
    s.addShape(pres.shapes.RECTANGLE, { x: 5.35, y, w: 4.2, h: 0.44, fill: { color: C.white }, shadow: makeShadow() });
    s.addText(m, { x: 5.45, y, w: 2.4, h: 0.44, fontSize: 12, bold: true, color: C.navy, valign: "middle", margin: 0 });
    s.addText(d, { x: 7.9, y, w: 1.55, h: 0.44, fontSize: 11, color: C.muted, valign: "middle", margin: 0 });
  });
}

// ═══════════════════════════════════════════════════════
// Slide 6 — 技术实现
// ═══════════════════════════════════════════════════════
{
  const s = pres.addSlide();
  s.background = { color: C.white };

  s.addShape(pres.shapes.RECTANGLE, { x: 0, y: 0, w: 10, h: 1.0, fill: { color: C.navy } });
  s.addText("技术实现", { x: 0.5, y: 0.15, w: 9, h: 0.7, fontSize: 28, bold: true, color: C.white, margin: 0 });

  const techCards = [
    { title: "画面采集", icon: "🖥️", desc: "GDI BitBlt / Windows Graphics Capture\n主屏幕实时截图，目标 10-20 FPS", color: C.blue },
    { title: "编码传输", icon: "📡", desc: "MJPEG 连续流（multipart/x-mixed-replace）\n支持 maxWidth & quality 参数调节", color: C.accent },
    { title: "控制通道", icon: "🔗", desc: "WebSocket 主通道 + HTTP POST 备用\n归一化坐标映射到实际屏幕像素", color: C.green },
    { title: "自动发现", icon: "📶", desc: "Android 通过 UDP 5056 广播\n自动发现同一局域网 Windows Agent", color: C.orange },
    { title: "安全认证", icon: "🔐", desc: "每次启动生成新 PIN\n认证后颁发 Session Token", color: "A855F7" },
    { title: "打包部署", icon: "📦", desc: "self-contained single-file 发布\n自带 .NET，目标机无需额外环境", color: "EC4899" },
  ];

  techCards.forEach((c, i) => {
    const col = i % 3;
    const row = Math.floor(i / 3);
    const x = 0.4 + col * 3.1;
    const y = 1.2 + row * 2.1;
    const w = 2.8, h = 1.8;

    s.addShape(pres.shapes.RECTANGLE, { x, y, w, h, fill: { color: C.white }, shadow: makeShadow() });
    s.addShape(pres.shapes.RECTANGLE, { x, y, w, h: 0.06, fill: { color: c.color } });

    s.addShape(pres.shapes.OVAL, { x: x + 0.18, y: y + 0.2, w: 0.5, h: 0.5, fill: { color: c.color, transparency: 15 } });
    s.addText(c.icon, { x: x + 0.18, y: y + 0.2, w: 0.5, h: 0.5, fontSize: 18, align: "center", valign: "middle", margin: 0 });

    s.addText(c.title, { x: x + 0.78, y: y + 0.22, w: w - 0.9, h: 0.38, fontSize: 14, bold: true, color: C.navy, margin: 0 });
    s.addText(c.desc,  { x: x + 0.18, y: y + 0.82, w: w - 0.3, h: 0.85, fontSize: 11, color: C.muted, margin: 0 });
  });
}

// ═══════════════════════════════════════════════════════
// Slide 7 — 性能目标 & 已知限制
// ═══════════════════════════════════════════════════════
{
  const s = pres.addSlide();
  s.background = { color: C.white };

  s.addShape(pres.shapes.RECTANGLE, { x: 0, y: 0, w: 10, h: 1.0, fill: { color: C.navy } });
  s.addText("性能目标 & 已知限制", { x: 0.5, y: 0.15, w: 9, h: 0.7, fontSize: 28, bold: true, color: C.white, margin: 0 });

  // 左：性能目标 - 大数字展示
  s.addShape(pres.shapes.RECTANGLE, { x: 0.4, y: 1.15, w: 4.5, h: 4.15, fill: { color: C.lightBg }, shadow: makeShadow() });
  s.addShape(pres.shapes.RECTANGLE, { x: 0.4, y: 1.15, w: 4.5, h: 0.38, fill: { color: C.blue } });
  s.addText("当前性能目标", { x: 0.4, y: 1.15, w: 4.5, h: 0.38, fontSize: 14, bold: true, color: C.white, align: "center", valign: "middle", margin: 0 });

  const perfStats = [
    { val: "10-20", unit: "FPS", label: "画面帧率" },
    { val: "<800", unit: "ms",  label: "局域网感知延迟" },
    { val: "1280", unit: "px",  label: "最大画面宽度" },
    { val: "15+",  unit: "min", label: "连续稳定运行" },
  ];
  perfStats.forEach((p, i) => {
    const col = i % 2;
    const row = Math.floor(i / 2);
    const x = 0.55 + col * 2.15;
    const y = 1.7 + row * 1.55;

    s.addShape(pres.shapes.RECTANGLE, { x, y, w: 1.95, h: 1.3, fill: { color: C.white }, shadow: makeShadow() });
    s.addText(p.val, { x, y: y + 0.12, w: 1.95, h: 0.65, fontSize: 30, bold: true, color: C.blue, align: "center", margin: 0 });
    s.addText(p.unit, { x, y: y + 0.52, w: 1.95, h: 0.32, fontSize: 13, color: C.accent, align: "center", margin: 0 });
    s.addText(p.label, { x, y: y + 0.9, w: 1.95, h: 0.3, fontSize: 10.5, color: C.muted, align: "center", margin: 0 });
  });

  // 右：已知限制
  s.addShape(pres.shapes.RECTANGLE, { x: 5.2, y: 1.15, w: 4.5, h: 4.15, fill: { color: "FFF7ED" }, shadow: makeShadow() });
  s.addShape(pres.shapes.RECTANGLE, { x: 5.2, y: 1.15, w: 4.5, h: 0.38, fill: { color: C.orange } });
  s.addText("已知限制", { x: 5.2, y: 1.15, w: 4.5, h: 0.38, fontSize: 14, bold: true, color: C.white, align: "center", valign: "middle", margin: 0 });

  const limits = [
    "仅支持同一局域网 / 热点网络",
    "仅控制 Windows 主屏幕",
    "不支持 UAC 安全桌面 / 锁屏",
    "MJPEG 流畅度低于商业远控软件",
    "首次运行需允许 Windows 防火墙",
  ];
  limits.forEach((l, i) => {
    const y = 1.7 + i * 0.67;
    s.addShape(pres.shapes.OVAL, { x: 5.35, y: y + 0.07, w: 0.28, h: 0.28, fill: { color: C.orange } });
    s.addText("!", { x: 5.35, y: y + 0.07, w: 0.28, h: 0.28, fontSize: 11, bold: true, color: C.white, align: "center", valign: "middle", margin: 0 });
    s.addText(l, { x: 5.72, y, w: 3.8, h: 0.44, fontSize: 12, color: C.text, valign: "middle", margin: 0 });
  });
}

// ═══════════════════════════════════════════════════════
// Slide 8 — 后续规划
// ═══════════════════════════════════════════════════════
{
  const s = pres.addSlide();
  s.background = { color: C.white };

  s.addShape(pres.shapes.RECTANGLE, { x: 0, y: 0, w: 10, h: 1.0, fill: { color: C.navy } });
  s.addText("后续规划", { x: 0.5, y: 0.15, w: 9, h: 0.7, fontSize: 28, bold: true, color: C.white, margin: 0 });

  const roadmap = [
    { phase: "近期", color: C.blue, items: ["H.264 视频编码，提升至 25-30 FPS", "延迟优化到 150-300ms", "二维码扫码配对"] },
    { phase: "中期", color: C.green, items: ["TLS 加密传输", "设备白名单 / 固定信任", "多屏幕支持"] },
    { phase: "长期", color: "A855F7", items: ["WebRTC 视频轨", "硬件加速编码", "企业级账号权限 / 审计日志"] },
  ];

  roadmap.forEach((r, i) => {
    const x = 0.4 + i * 3.1;
    const w = 2.9, h = 4.1;

    s.addShape(pres.shapes.RECTANGLE, { x, y: 1.15, w, h, fill: { color: C.white }, shadow: makeShadow() });
    s.addShape(pres.shapes.RECTANGLE, { x, y: 1.15, w, h: 0.42, fill: { color: r.color } });
    s.addText(r.phase, { x, y: 1.15, w, h: 0.42, fontSize: 16, bold: true, color: C.white, align: "center", valign: "middle", margin: 0 });

    r.items.forEach((item, j) => {
      const iy = 1.75 + j * 1.1;
      s.addShape(pres.shapes.RECTANGLE, { x: x + 0.15, y: iy, w: w - 0.3, h: 0.85, fill: { color: C.lightBg }, shadow: makeShadow() });
      s.addShape(pres.shapes.RECTANGLE, { x: x + 0.15, y: iy, w: 0.06, h: 0.85, fill: { color: r.color } });
      s.addText(item, { x: x + 0.28, y: iy, w: w - 0.5, h: 0.85, fontSize: 12, color: C.text, valign: "middle", margin: 0 });
    });
  });
}

// ═══════════════════════════════════════════════════════
// Slide 9 — 结语
// ═══════════════════════════════════════════════════════
{
  const s = pres.addSlide();
  s.background = { color: C.navy };

  s.addShape(pres.shapes.RECTANGLE, { x: 0, y: 0, w: 0.25, h: 5.625, fill: { color: C.blue } });
  s.addShape(pres.shapes.OVAL, { x: 6.5, y: -0.8, w: 4.5, h: 4.5, fill: { color: C.blue, transparency: 85 }, line: { color: C.blue, transparency: 70, width: 1 } });
  s.addShape(pres.shapes.OVAL, { x: 7.5, y: 3.0, w: 3.0, h: 3.0, fill: { color: C.accent, transparency: 88 }, line: { color: C.accent, transparency: 80, width: 1 } });

  s.addText("感谢观看", {
    x: 0.7, y: 1.3, w: 8, h: 1.1,
    fontSize: 48, bold: true, color: C.white, fontFace: "Arial Black", margin: 0
  });
  s.addText("ZY Remote - 让手机成为你的第二个键鼠", {
    x: 0.7, y: 2.55, w: 8, h: 0.6,
    fontSize: 18, color: C.accent, fontFace: "Arial", margin: 0
  });

  const badges = [
    { label: "Windows Agent", ver: "v0.7.0", color: C.blue },
    { label: "Android App",   ver: "v0.7.0", color: C.green },
  ];
  badges.forEach((b, i) => {
    const x = 0.7 + i * 2.5;
    s.addShape(pres.shapes.RECTANGLE, { x, y: 3.5, w: 2.1, h: 0.7, fill: { color: b.color, transparency: 20 } });
    s.addText(b.label + "  " + b.ver, { x, y: 3.5, w: 2.1, h: 0.7, fontSize: 13, bold: true, color: C.white, align: "center", valign: "middle", margin: 0 });
  });

  s.addText("局域网 · PIN 认证 · 无需公网 · 即装即用", {
    x: 0.7, y: 4.6, w: 8, h: 0.4,
    fontSize: 12, color: "718096", margin: 0
  });
}

// ─── 输出 ────────────────────────────────────────────
const outPath = "e:/project/aidemo/danbing/docs/ZY-Remote-Intro.pptx";
pres.writeFile({ fileName: outPath }).then(() => {
  console.log("✅ PPT 已生成：" + outPath);
}).catch(e => {
  console.error("❌ 生成失败：", e);
});
