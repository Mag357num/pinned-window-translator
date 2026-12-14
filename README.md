# Pinned Window Translator

一个 Windows 桌面翻译工具。窗口可以保持在最前方，输入单词或段落后调用可配置的 OpenAI 兼容接口返回词典释义或整句翻译。

## 当前功能

- 窗口置顶开关、最小化和关闭
- 英文单词词典模式
- 中文词语词典模式
- 英文段落翻译为中文
- 中文整句翻译为英文
- 自动识别和手动选择模式
- `Ctrl + Enter` 快捷翻译
- 复制结果和取消输入
- API 地址和模型 ID 设置
- API Key 写入 Windows Credential Manager
- 不依赖第三方 NuGet 包

## 下载运行

从 [Releases](https://github.com/mag357num/pinned-window-translator/releases) 下载最新 ZIP，解压后运行 `PinnedWindowTranslator.exe`。

首次使用时点击右上角设置按钮，填写以下内容。

- API 地址，例如 `https://api.openai.com/v1`
- 模型 ID，例如 `gpt-4o-mini`
- 对应 API Key

API 地址可以指向任何兼容 `/chat/completions` 的服务。API Key 只保存在当前 Windows 用户的 Credential Manager 中，不写入仓库文件或普通设置 JSON。

## 输入识别

- 单个英文单词进入英文词典模式
- 一到四个中文字符进入中文词典模式
- 多个单词、空格、换行或标点进入整句翻译模式
- 输入框右上角可以手动覆盖自动识别

## 本地开发

需要 Windows 和 .NET 8 SDK。

```bash
dotnet run --project app/PinnedWindowTranslator.Desktop/PinnedWindowTranslator.Desktop.csproj
```

仓库仍保留一个不需要构建工具的 HTML 界面预览。运行以下命令后打开 `http://127.0.0.1:49152/src/index.html`。

```bash
python -m http.server 49152
```

## 本地打包

```bash
dotnet publish app/PinnedWindowTranslator.Desktop/PinnedWindowTranslator.Desktop.csproj \
  --configuration Release \
  --runtime win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  --output dist/pinned-window-translator
```

## 公共 CI/CD

`.github/workflows/package-release.yml` 使用 Public 仓库的 GitHub Actions，在 `main` 推送时构建检查，在推送 `v*` 标签时生成 Windows `win-x64` 自包含 ZIP 并上传到 GitHub Release。

工作流还会保留一个 Actions artifact。已有 Release 时会更新同名 ZIP，避免重复创建 Release 失败。

## 安全和范围

仓库不包含任何真实 API Key。翻译质量、费用和服务可用性取决于你配置的 Provider。当前版本没有系统托盘、全局快捷键、OCR 或历史记录功能。
