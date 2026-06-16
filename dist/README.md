# ZY Remote 交付目录说明

这个目录用于存放本地构建出来的安装包、APK、压缩包和发布文件。准备上传 GitHub 源码仓库时，建议只保留说明文档，不提交大型二进制交付物。

## 当前项目

- 项目名称：`ZY Remote`
- Windows Agent：`0.7.0`
- Android App：`0.7.1`
- Android 包名：`com.zy.remote`

## 许可摘要

本项目允许免费使用、复制、学习、修改、编译和分发，但必须遵守根目录 [LICENSE](../LICENSE)：

- 不得向他人收取本项目本身的许可费、授权费或激活费。
- 必须保留并声明 `ZY` 与 `ZY Remote` 标识。
- 不得删除、遮挡、替换、改名或歪曲 `ZY` 标识。
- 修改后分发时，需要说明该版本经过修改。

## AI 辅助开发声明

本项目使用 ChatGPT 5.5（chatgpt5.5）辅助开发。

## GitHub 上传建议

根目录 `.gitignore` 已默认忽略本目录下的 `.exe`、`.apk` 和 `.zip` 文件。这样上传源码时不会把本地构建产物一起提交。

如需发布安装包，建议后续在 GitHub Releases 中单独上传对应版本的 Windows 安装程序和 Android APK。
