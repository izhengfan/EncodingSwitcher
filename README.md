# Encoding Switcher

> English version: see [README (English)](#english) at the end of this file.

在 Visual Studio 2022 编辑器右下角查看当前文件编码，点击编码名称即可按另一种编码重新打开或保存文件。适合在同一项目中处理 UTF-8 源码和使用 GBK、GB2312 的历史文件。

## 安装

1. 下载仓库根目录的 [EncodingSwitcher.vsix](./EncodingSwitcher.vsix)。如果 GitHub 只显示了文件预览，点击 **Download raw file** 下载原文件。
2. 保存工作并关闭 Visual Studio，双击安装包，选择本机的 **Visual Studio 2022（Windows x64）**，完成安装。
3. 重新启动 Visual Studio 并打开文本文件，在编辑器右下角点击当前编码名称。

分发给同事时只需发送 VSIX。严格 GB2312 使用的映射表已嵌入插件 DLL。

插件跟随 Visual Studio 的界面语言。中文界面显示中文菜单和提示，其他语言界面统一显示英文。

## 使用

| 操作 | 适用场景 | 行为 |
| --- | --- | --- |
| 以编码重新打开 | 中文注释显示乱码，想尝试另一种编码 | 从磁盘重新读取当前文件。若编辑器有未保存修改，会先询问是否丢弃。 |
| 以编码保存 | 当前文字显示正确，想转换文件编码 | 将编辑器中的文本按目标编码写入当前文件。若有目标编码无法表示的字符，插件会在写盘前提示。 |

例如，打开旧文件后中文乱码，可先选 **以编码重新打开 → GBK (936)**。确认中文显示正确后，如需迁移到 UTF-8，再选 **以编码保存 → UTF-8**。需要 BOM 时选择 **UTF-8 with BOM**。

**GBK (936)** 使用 Windows 代码页 936。重新打开时，遇到无效字节会显示替代字符。**GB2312** 使用独立的严格编解码器，支持 ASCII 和 GB 2312-80 已分配的 7,445 个双字节字符。重开时拒绝非法或未分配的字节组合，保存时拒绝超出字符集范围的文字。

插件不主动统一行尾。普通打开文件时只显示 VS 当前识别的编码；通过插件重新打开时会重新读取磁盘上的文本。VS 自身仍可能对混合行尾给出提示。

## 从源码构建

只需要 Windows 和 .NET Framework 4.8 运行时（Windows 10 1809 及更高版本自带），不需要安装 Visual Studio 或 MSBuild。构建脚本首次运行时会从 NuGet 下载固定版本的构建工具并缓存到 `bin/sdk`，之后可离线构建：

| 组件 | 版本 | 用途 |
| --- | --- | --- |
| Microsoft.Net.Compilers.Toolset | 4.14.0 | Roslyn C# 编译器（`csc.exe`，net472 版） |
| Microsoft.NETFramework.ReferenceAssemblies.net48 | 1.0.3 | .NET Framework 4.8 引用程序集 |
| Microsoft.VisualStudio.CoreUtility 等编辑器包 | 17.14.249 | VS 2022 编辑器 API 引用程序集 |
| Microsoft.VSSDK.BuildTools | 17.14.2142 | VSIX 打包工具 `VsixUtil.exe` |

在项目根目录运行 PowerShell：

```powershell
.\build.ps1
```

如果本机执行策略禁止运行未签名脚本，可改用 `powershell -ExecutionPolicy Bypass -File .\build.ps1`。

输出文件为根目录的 `EncodingSwitcher.vsix`。`EncodingSwitcher.cs` 实现编辑器按钮及重新打开和保存操作，`Gb2312Encoding.cs` 与 `Gb2312.map` 实现严格 GB2312 编解码，扩展版本及适用范围定义在 `extension.vsixmanifest` 中。

---

## English

Encoding Switcher shows the encoding of the current file in the bottom-right corner of the Visual Studio 2022 editor. Click the encoding name to reopen the file with another encoding or to save it with a different one. It helps when a project mixes UTF-8 sources with legacy GBK/GB2312 files.

### Installation

1. Download [EncodingSwitcher.vsix](./EncodingSwitcher.vsix). If GitHub only shows a file preview, use **Download raw file**.
2. Save your work and close Visual Studio, double-click the VSIX, select **Visual Studio 2022 (Windows x64)** and finish the installation.
3. Restart Visual Studio, open a text file and click the encoding name in the bottom-right corner of the editor.

To share the extension with colleagues you only need to send the VSIX. The map table used by the strict GB2312 codec is embedded in the extension DLL.

The extension follows the Visual Studio UI language: a Chinese UI shows Chinese menus and messages, any other language shows English.

### Usage

| Action | When to use | Behavior |
| --- | --- | --- |
| Reopen with Encoding | Chinese comments are garbled and you want to try another encoding | Re-reads the current file from disk. If the editor has unsaved changes, it asks whether to discard them first. |
| Save with Encoding | The text looks correct and you want to convert the file encoding | Writes the editor text to the current file using the target encoding. If a character cannot be represented, the extension warns before writing. |

For example, open a legacy file with garbled Chinese text and pick **Reopen with Encoding → GBK (936)**. Once the text looks right, pick **Save with Encoding → UTF-8** to migrate the file; choose **UTF-8 with BOM** when a BOM is required.

**GBK (936)** uses Windows code page 936; invalid bytes are shown as the replacement character when reopening. **GB2312** uses a dedicated strict codec that supports ASCII and the 7,445 assigned double-byte characters of GB 2312-80. It rejects invalid or unassigned byte sequences when reopening and refuses text outside the character set when saving.

The extension does not normalize line endings. Opening a file normally only shows the encoding Visual Studio detected; reopening through the extension re-reads the text from disk. Visual Studio itself may still warn about mixed line endings.

### Building from source

All you need is Windows and the .NET Framework 4.8 runtime (included in Windows 10 1809 and later); Visual Studio and MSBuild are not required. On the first build the script downloads pinned build tools from NuGet and caches them in `bin/sdk`, so later builds can run offline:

| Component | Version | Purpose |
| --- | --- | --- |
| Microsoft.Net.Compilers.Toolset | 4.14.0 | Roslyn C# compiler (`csc.exe`, net472) |
| Microsoft.NETFramework.ReferenceAssemblies.net48 | 1.0.3 | .NET Framework 4.8 reference assemblies |
| Microsoft.VisualStudio.CoreUtility and other editor packages | 17.14.249 | VS 2022 editor API reference assemblies |
| Microsoft.VSSDK.BuildTools | 17.14.2142 | VSIX packaging tool (`VsixUtil.exe`) |

Run PowerShell in the repository root:

```powershell
.\build.ps1
```

If the local execution policy blocks unsigned scripts, use `powershell -ExecutionPolicy Bypass -File .\build.ps1`.

The output is `EncodingSwitcher.vsix` in the repository root. `EncodingSwitcher.cs` implements the editor margin and the reopen/save actions, `Gb2312Encoding.cs` and `Gb2312.map` implement the strict GB2312 codec, and `extension.vsixmanifest` defines the extension version and the supported products.