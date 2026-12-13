# 参与贡献

## 反馈汉化或安装问题

请附 UVR 构建号、汉化版本、出问题的页面、当前译文与建议译文。字体或布局问题也请附 Windows 显示缩放和所选主题；截图先遮挡私人路径和文件名。

## 构建与测试

在 Windows 上使用 Python 3.12 和 PowerShell 5.1 或更新版本，在项目根目录运行：

```powershell
python -m pip install PySide6-Essentials==6.8.3
python build.py
.\installer\build.ps1 -Test
```

翻译请只改 `.ts` 的译文，保留英文键、占位符、URL 和换行。提交时一并更新 `.qm` 和 `SHA256SUMS`。`build.py` 可接收原版模板路径逐项核对；本地集成测试可将同版模板放在 `workbench/template.ts`，仅在该文件存在时运行相关用例。安装器构建需要 Windows 的 .NET Framework 64 位 C# 编译器，输出在 `releases/`。不要提交本地依赖、调试样本或安装目录文件。
