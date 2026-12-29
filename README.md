# 辰华 CHI 760E 宏命令生成器 (CHI 760E Macro Command Generator)

面向 **CH Instruments CHI 760E** 电化学工作站（Electrochemical Workstation）的离线宏命令（Macro Command, `.mcr`/`.txt`）可视化生成工具，参数与命令规范依据官方使用手册 §4.2 与 §5.10 整理。

- **在线网页版（GitHub Pages）**：https://sfyz483088805-a11y.github.io/chi760e-macro-generator/
- **版本下载（Release v3.0.0）**：https://github.com/sfyz483088805-a11y/chi760e-macro-generator/releases/tag/v3.0.0

## 主要功能

- **技术与命令覆盖**：内置 26 种电化学测试技术表单（`TECH_SCHEMAS`）与 153 条命令参考（含 §5.10 核心与双恒电位仪相关命令）。
- **实验模板与向导**：
  - 7 套水系离子电池（Aqueous Ion Batteries）与电化学常用实验模板；
  - 循环伏安法（Cyclic Voltammetry, CV）多扫速向导；
  - 原位电化学阻抗谱（In-situ Electrochemical Impedance Spectroscopy, EIS）阶梯电位向导；
  - 支持 `FOR...NEXT` 单层循环嵌套编排。
- **可视化与校核**：
  - 交互式示波器风格电位/电流波形预览（SVG）；
  - 分段实验耗时估算条；
  - 实时参数边界与跨字段静态检查（Linting）；
  - 支持浅色/深色（Light/Dark）主题切换与 100% 离线运行。
- **导入与导出**：
  - 导出纯文本 CRLF 格式 `.mcr`/`.txt` 文件（**无** `C\x02` 二进制头），可选 GBK / UTF-8 / ASCII 编码；
  - 内置宏文件反向解析器（Macro Parser），可将现有 `.mcr`/`.txt` 还原为可视化步骤；
  - 支持 JSON 配置文件导入/导出与撤销（Undo）操作。

## 使用方式

1. **在线直接使用**：打开上方 GitHub Pages 链接，在浏览器中即可编辑并导出 `.mcr`/`.txt` 文件（所有计算均在本地浏览器完成，不上传实验数据）。
2. **单文件离线 HTML**：从 Release 下载 `CHI760E_Macro_Generator_v3.0.0.html`（或直接使用仓库根目录的 [`index.html`](index.html)），断网双击打开即可使用，支持拷贝至实验室电脑。
3. **Windows 独立桌面版（`.exe`）**：从 Release 下载 `CHI760E_Macro_Generator_v3.0.0.exe`，基于 `.NET Framework 4.x` 与 `Microsoft.Web.WebView2` 封装，支持 Windows 7–11（Windows 7 可自动检测离线 WebView2 Runtime v109，缺失时自动回退至系统浏览器）。

## 实机验证与免责声明

- **请务必先执行实机语法测试**：将生成的宏文件导入 CHI 工作站软件后，请在执行 `Run` 之前务必先运行 `Control -> Macro Command -> Read -> Test`。
- 软件界面中标注为 **`需 Test 验证`** 的命令或关键字尚未在真实的 CHI 760E 工作站硬件与上位机环境中完成逐条联调验证，可能因软件小版本差异而需要微调。
- 出于版权合规考虑，本仓库**不包含**辰华官方手册 `chi700e.pdf`。

## 从源码构建桌面版（`desktop/`）

### 构建依赖

- Windows 操作系统与 `.NET Framework 4.x` 自带的 `csc.exe`（位于 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`，代码兼容 C# 5.0）；
- Python 3.8+（重新生成 `.ico` 图标时额外需要 Pillow）；
- `Microsoft.Web.WebView2` NuGet 包（版本 `1.0.2903.40`）。

### 构建步骤

```powershell
# 1. 下载 WebView2 NuGet 包至 desktop/packages（或通过 WEBVIEW2_NUGET_DIR 环境变量指定已缓存目录）
nuget install Microsoft.Web.WebView2 -Version 1.0.2903.40 -OutputDirectory desktop/packages

# 2. 编译生成 CHI760E_Macro_Generator.exe
python desktop/build_exe.py
```

如需自定义输出路径或重新生成图标：

```powershell
python desktop/build_exe.py --out CHI760E_Macro_Generator.exe
python desktop/make_icon.py
```

## 目录结构

```text
.
├── .gitignore
├── .nojekyll
├── LICENSE
├── README.md
├── index.html              # 单文件离线 HTML 主程序
└── desktop/
    ├── Program.cs          # WinForms + WebView2 桌面壳源码（C# 5.0）
    ├── app.manifest        # 高 DPI 与 Windows 7-11 兼容性清单
    ├── build_exe.py        # 桌面版编译脚本
    ├── chi760e_app.ico     # 多分辨率应用图标
    └── make_icon.py        # 图标生成脚本
```

## 贡献者（Contributors）

- **一级欧**（[@sfyz483088805-a11y](https://github.com/sfyz483088805-a11y)）：项目发起、需求定义、电化学测试场景把关与实测反馈
- **Gemini（Google Antigravity）**（[@gemini-code-assist](https://github.com/gemini-code-assist)）：架构设计、单文件前端实现、CHI 760E 宏语法校验、Windows 桌面封装与自动化测试

## 作者与许可

- **作者署名**：一级欧，gemini
- **开源协议**：本项目基于 [MIT License](LICENSE) 开源。
