import argparse
import os
import pathlib
import subprocess
import sys

CSC = r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
BUILD_DIR = pathlib.Path(__file__).resolve().parent
REPO_ROOT = BUILD_DIR.parent

env_pkg = os.environ.get("WEBVIEW2_NUGET_DIR")
if env_pkg:
    PKG_DIR = pathlib.Path(env_pkg).resolve()
else:
    PKG_DIR = BUILD_DIR / "packages" / "microsoft.web.webview2" / "1.0.2903.40"

HTML_SRC = REPO_ROOT / "index.html"
if not HTML_SRC.exists():
    fallback_html = REPO_ROOT / "CHI760E_宏命令生成器.html"
    if fallback_html.exists():
        HTML_SRC = fallback_html

CORE_DLL = PKG_DIR / "lib" / "net462" / "Microsoft.Web.WebView2.Core.dll"
WF_DLL = PKG_DIR / "lib" / "net462" / "Microsoft.Web.WebView2.WinForms.dll"
LOADER_X64 = PKG_DIR / "runtimes" / "win-x64" / "native" / "WebView2Loader.dll"
LOADER_X86 = PKG_DIR / "runtimes" / "win-x86" / "native" / "WebView2Loader.dll"
ICO_FILE = BUILD_DIR / "chi760e_app.ico"
MANIFEST_FILE = BUILD_DIR / "app.manifest"
PROG_CS = BUILD_DIR / "Program.cs"


def main():
    parser = argparse.ArgumentParser(description="Build CHI 760E Macro Generator desktop EXE.")
    parser.add_argument(
        "--out",
        default=str(REPO_ROOT / "CHI760E_Macro_Generator.exe"),
        help="Output EXE file path.",
    )
    opts = parser.parse_args()
    exe_out = pathlib.Path(opts.out).resolve()

    if not pathlib.Path(CSC).exists():
        print(f"ERROR: C# compiler not found: {CSC}", file=sys.stderr)
        sys.exit(1)

    if not HTML_SRC.exists():
        print(f"ERROR: HTML source file not found: {HTML_SRC}", file=sys.stderr)
        sys.exit(1)

    required_wv2 = [CORE_DLL, WF_DLL, LOADER_X64, LOADER_X86]
    missing = [p for p in required_wv2 if not p.exists()]
    if missing:
        print("ERROR: Missing Microsoft.Web.WebView2 NuGet package files:", file=sys.stderr)
        for p in missing:
            print(f"  - {p}", file=sys.stderr)
        print(
            "\nInstall via:\n"
            "  nuget install Microsoft.Web.WebView2 -Version 1.0.2903.40 -OutputDirectory desktop/packages\n"
            "Or set environment variable WEBVIEW2_NUGET_DIR to your cached package folder.",
            file=sys.stderr,
        )
        sys.exit(1)

    exe_out.parent.mkdir(parents=True, exist_ok=True)

    args = [
        CSC,
        "/nologo",
        "/target:winexe",
        "/platform:anycpu",
        "/optimize+",
        f"/out:{exe_out}",
        f"/win32icon:{ICO_FILE}",
        f"/win32manifest:{MANIFEST_FILE}",
        "/reference:System.dll",
        "/reference:System.Core.dll",
        "/reference:System.Drawing.dll",
        "/reference:System.Windows.Forms.dll",
        f"/reference:{CORE_DLL}",
        f"/reference:{WF_DLL}",
        f"/resource:{HTML_SRC},CHI760E_App.html",
        f"/resource:{CORE_DLL},Microsoft.Web.WebView2.Core.dll",
        f"/resource:{WF_DLL},Microsoft.Web.WebView2.WinForms.dll",
        f"/resource:{LOADER_X64},WebView2Loader_x64.dll",
        f"/resource:{LOADER_X86},WebView2Loader_x86.dll",
        f"/resource:{ICO_FILE},chi760e_app.ico",
        str(PROG_CS),
    ]

    res = subprocess.run(args, capture_output=True)
    out_txt = res.stdout.decode("gbk", errors="replace").strip()
    err_txt = res.stderr.decode("gbk", errors="replace").strip()
    if out_txt:
        print("STDOUT:", out_txt)
    if err_txt:
        print("STDERR:", err_txt)
    if res.returncode != 0:
        print(f"COMPILE_FAIL (rc={res.returncode})")
        sys.exit(res.returncode)

    print(f"COMPILE_OK: {exe_out} ({exe_out.stat().st_size:,} bytes)")


if __name__ == "__main__":
    main()
