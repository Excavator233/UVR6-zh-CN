# UVR6-zh-CN

> 给 Ultimate Vocal Remover 6 加上简体中文：从模型下载、分轨到音频工具，少在界面和英文教程之间来回切换。

![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-167E86) ![Runtime](https://img.shields.io/badge/Runtime-.NET%20Framework%204.x-39495C) ![License](https://img.shields.io/badge/License-MIT-green)

**制作：Excavator233** · [下载 v1.2.1](https://github.com/Excavator233/UVR6-zh-CN/releases/tag/v1.2.1) · [更新日志](CHANGELOG.md)

## 这套语言包做什么

### 简体中文界面

使用 UVR6 原生 Qt 翻译接口，覆盖当前构建的 3,035 条翻译模板和 36 条常用 Qt 控件用语。主界面、下载中心、分离与集成、自动混搭、音频工具和帮助均纳入翻译。模型名、格式、日志及未开放翻译的内容可能保留英文，方便对照教程及排错。

### Windows 安装器与可选等线

单文件安装器会从卸载记录、桌面和开始菜单快捷方式、常见目录查找 UVR6。不需要联网，不替换主程序，也不修改模型、预设或音频。可按需使用系统自带等线，不随安装器分发字体。

## 核心特性

- **术语按音频语境区分**：Stem 为「分轨」，Shifts 为「偏移次数」，Pitch Shift 才是「移调」。
- **缺失信息不等于不兼容**：下载中心的 N/A 显示为「未标注」，不代表不能下载，也不代表获得许可证。
- **安装目标可核对**：自定义路径可手动选择；版本不符或遇到未知的同名文件时停止。
- **改动可还原**：识别已知版本并支持更新、补全和卸载；等线选项可单独撤销。

## 工作原理

```text
Windows 快捷方式 / 安装记录 / 手动选择
                  │
             定位 UVR6
                  │
      核验构建模板与已有语言文件
                  │
      写入两份 Qt 语言资源 (.qm)
                  │
   可选：校验并修改主题的字体选择
                  │
      重启 → Settings → Language → 中文
```

## 快速上手（普通用户）

### 1. 准备环境

Windows 10/11 x64，已安装 **UVR v6.0.0 / `UVR6_Patch_12_11_26_04_30`**。其他构建未验证。安装时请先完全退出 UVR。

### 2. 下载与运行

在 [Releases](https://github.com/Excavator233/UVR6-zh-CN/releases) 下载 `UVR6-zh-CN-v1.2.1-Setup.exe`，直接运行，无需解压和 Python。安装器未签名；请从本仓库 Release 下载，并可用附带的 SHA-256 校验文件确认完整性。

### 3. 确认路径并安装

1. 核对自动识别的目录；未识别时，点「浏览」选择安装目录里的 `UVR.exe`。
2. 点「安装中文」并确认；已安装旧版则按界面提示更新。若 v1.2.0 已启用等线却仍显示宋体，保持勾选并点「修复等线」。
3. 重启 UVR，在 **Settings → Language** 中选「中文」。

## 更多用法

| 需求 | 操作 |
|---|---|
| 只更新翻译 | 不勾选等线，按提示安装或更新。 |
| 应用或撤销等线 | 退出 UVR，重新运行同版安装器，切换等线选项后应用。 |
| 卸载语言包 | 切回英文并退出 UVR，使用同版安装器的「卸载语言包」。 |
| 手动安装 | 关闭 UVR，把两份 `.qm` 复制到 `uvr6/ui/translations`；若有未知同名文件，不要覆盖。手动复制不设置字体。 |

等线功能会修改经过校验的 `uvr6/ui/theme.py`，影响主界面的所有语言；建议在更新 UVR 前先还原。系统对话框和日志可能使用不同字体。若主题已被另外修改，安装器不会覆盖未知版本。

## 目录结构

```text
.github/workflows/   Windows CI：构建和回归检查
installer/           图形安装器、构建脚本与测试
uvr6_zh.ts / .qm      UVR6 翻译源与 Qt 语言包
qtbase_zh.ts / .qm    常用 Qt 控件用语
LanguagePack.ps1      仅管理语言文件的 PowerShell 工具
SHA256SUMS            两份语言文件的校验和
```

## 从源码运行与构建（开发者）

详见 [CONTRIBUTING.md](CONTRIBUTING.md)。校验下载安装器：

```powershell
Get-FileHash -Algorithm SHA256 .\UVR6-zh-CN-v1.2.1-Setup.exe
```

## 开源协议与致谢

本项目新增代码与翻译采用 [MIT](LICENSE)，UVR 英文翻译模板的许可见 [LICENSE-UVR](LICENSE-UVR)。感谢 Ultimate Vocal Remover 和 Qt 项目。本项目与 UVR 官方无隶属关系，不分发 UVR 本体、模型或字体。
