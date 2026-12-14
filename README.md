# Pinned Window Translator

一个适合放在桌面最前方的小型翻译工具界面原型。

## 当前内容

- 单文件 HTML 界面，包含输入区和输出区
- 自动识别英文单词、中文词语、英文段落和中文段落
- 提供词典结果、整句翻译、清空、复制和置顶状态演示
- 不依赖构建工具或第三方运行时

当前仓库中的翻译结果使用示例数据。桌面窗口置顶、API Key 配置和真实 AI Provider 接入属于后续实现范围。

## 本地预览

在仓库根目录运行以下命令，然后打开 `http://127.0.0.1:49152/src/index.html`。

```bash
python -m http.server 49152
```

## 公共 CI/CD

`.github/workflows/package-release.yml` 会在推送代码时运行打包检查，在推送 `v*` 标签时生成 ZIP 包并创建 GitHub Release。

```bash
git tag v0.1.0
git push origin v0.1.0
```

Release 包内包含压缩包根目录的 `index.html` 和本说明文件，可以直接用浏览器打开 HTML 文件进行预览。
