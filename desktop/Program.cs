using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: AssemblyTitle("辰华 CHI 760E 宏命令生成器")]
[assembly: AssemblyDescription("CH Instruments CHI 760E 电化学工作站离线宏命令生成桌面工具")]
[assembly: AssemblyCompany("一级欧，gemini")]
[assembly: AssemblyProduct("CHI 760E 宏命令生成器")]
[assembly: AssemblyCopyright("作者：一级欧，gemini")]
[assembly: AssemblyVersion("3.0.0.0")]
[assembly: AssemblyFileVersion("3.0.0.0")]

namespace Chi760EMacroGen
{
    internal static class NativeMethods
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        internal static extern bool SetDllDirectory(string lpPathName);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        internal static extern IntPtr LoadLibrary(string lpFileName);
    }

    internal static class ResourceStore
    {
        internal static string HtmlHash = "00000000";
        internal static readonly string AppDataDir = ResolveAppDataDir();
        internal static readonly string WwwDir = Path.Combine(AppDataDir, "www");
        internal static readonly string NativeRootDir = Path.Combine(AppDataDir, "runtime");
        internal static string ActiveNativeDir = Path.Combine(NativeRootDir, IntPtr.Size == 8 ? "x64" : "x86");
        internal static readonly string UserDataDir = Path.Combine(AppDataDir, "userdata");
        internal static readonly string LastExportDirFile = Path.Combine(AppDataDir, "last_export_dir.txt");

        private static string ResolveAppDataDir()
        {
            string lad = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(lad))
            {
                string cand = Path.Combine(lad, "CHI760E_MacroGen");
                try
                {
                    Directory.CreateDirectory(cand);
                    string probe = Path.Combine(cand, ".write_test");
                    File.WriteAllText(probe, "ok");
                    File.Delete(probe);
                    return cand;
                }
                catch { }
            }
            return Path.Combine(Path.GetTempPath(), "CHI760E_MacroGen");
        }

        internal static byte[] ReadEmbeddedBytes(string name)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(name))
            {
                if (s == null) return null;
                byte[] buf = new byte[s.Length];
                int offset = 0;
                while (offset < buf.Length)
                {
                    int read = s.Read(buf, offset, buf.Length - offset);
                    if (read <= 0) break;
                    offset += read;
                }
                return buf;
            }
        }

        internal static string ComputeShortHash(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(data);
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < 4; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        internal static void WriteIfChanged(string path, byte[] content)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            if (File.Exists(path))
            {
                try
                {
                    byte[] existing = File.ReadAllBytes(path);
                    if (existing.Length == content.Length && ComputeShortHash(existing) == ComputeShortHash(content))
                    {
                        return;
                    }
                }
                catch { }
            }
            File.WriteAllBytes(path, content);
        }

        internal static string ExtractAssetsAndPrepareRuntime()
        {
            Directory.CreateDirectory(WwwDir);
            Directory.CreateDirectory(NativeRootDir);
            Directory.CreateDirectory(UserDataDir);

            byte[] htmlBytes = ReadEmbeddedBytes("CHI760E_App.html");
            if (htmlBytes == null)
            {
                throw new InvalidOperationException("缺少内嵌资源 CHI760E_App.html。");
            }
            HtmlHash = ComputeShortHash(htmlBytes);
            string htmlPath = Path.Combine(WwwDir, "index.html");
            WriteIfChanged(htmlPath, htmlBytes);

            string arch = IntPtr.Size == 8 ? "x64" : "x86";
            string loaderRes = IntPtr.Size == 8 ? "WebView2Loader_x64.dll" : "WebView2Loader_x86.dll";
            byte[] loaderBytes = ReadEmbeddedBytes(loaderRes);
            string loaderHash = loaderBytes != null ? ComputeShortHash(loaderBytes) : "00000000";
            ActiveNativeDir = Path.Combine(NativeRootDir, arch + "_" + loaderHash);
            Directory.CreateDirectory(ActiveNativeDir);

            string loaderPath = Path.Combine(ActiveNativeDir, "WebView2Loader.dll");
            if (loaderBytes != null)
            {
                WriteIfChanged(loaderPath, loaderBytes);
            }

            NativeMethods.SetDllDirectory(ActiveNativeDir);
            if (File.Exists(loaderPath))
            {
                NativeMethods.LoadLibrary(loaderPath);
            }
            return htmlPath;
        }

        internal static Icon LoadAppIcon()
        {
            try
            {
                byte[] icoBytes = ReadEmbeddedBytes("chi760e_app.ico");
                if (icoBytes != null)
                {
                    using (MemoryStream ms = new MemoryStream(icoBytes))
                    {
                        return new Icon(ms);
                    }
                }
            }
            catch { }
            return null;
        }
    }

    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            string selfTestPath = null;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i];
                    if (a != null && a.StartsWith("--self-test=", StringComparison.OrdinalIgnoreCase))
                    {
                        selfTestPath = a.Substring("--self-test=".Length).Trim('\"');
                    }
                }
            }

            string htmlPath;
            try
            {
                htmlPath = ResourceStore.ExtractAssetsAndPrepareRuntime();
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrEmpty(selfTestPath))
                {
                    SafeWriteText(selfTestPath, "EXE_SELF_TEST_FAIL: extract error: " + ex.ToString());
                    return 2;
                }
                MessageBox.Show(
                    "程序初始化释放本地资源失败：\n" + ex.Message,
                    "辰华 CHI 760E 宏命令生成器",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                return 2;
            }

            AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            return LaunchApp(htmlPath, selfTestPath);
        }

        private static Assembly OnAssemblyResolve(object sender, ResolveEventArgs args)
        {
            try
            {
                AssemblyName an = new AssemblyName(args.Name);
                string resName = an.Name + ".dll";
                if (an.Name == "Microsoft.Web.WebView2.Core" || an.Name == "Microsoft.Web.WebView2.WinForms")
                {
                    byte[] raw = ResourceStore.ReadEmbeddedBytes(resName);
                    if (raw != null)
                    {
                        return Assembly.Load(raw);
                    }
                }
            }
            catch { }
            return null;
        }

        // Keep all WebView2 type references out of Program.Main so AssemblyResolve runs first.
        private static int LaunchApp(string htmlPath, string selfTestPath)
        {
            try
            {
                return WebViewHost.Run(htmlPath, selfTestPath);
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrEmpty(selfTestPath))
                {
                    SafeWriteText(selfTestPath, "EXE_SELF_TEST_FAIL: host error: " + ex.ToString());
                    return 3;
                }
                return BrowserFallback.LaunchOrExplain(htmlPath, ex.Message);
            }
        }

        internal static void SafeWriteText(string path, string text)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(path, text, Encoding.UTF8);
            }
            catch { }
        }
    }

    internal static class BrowserFallback
    {
        private static string FindChromiumBrowser()
        {
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string lad = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string ad = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            string[] candidates = new string[] {
                Path.Combine(pf86, @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(pf, @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(pf, @"Google\Chrome\Application\chrome.exe"),
                Path.Combine(pf86, @"Google\Chrome\Application\chrome.exe"),
                Path.Combine(lad, @"Google\Chrome\Application\chrome.exe"),
                Path.Combine(lad, @"360Chrome\Chrome\Application\360chrome.exe"),
                Path.Combine(lad, @"360ChromeX\Chrome\Application\360chromex.exe"),
                Path.Combine(ad, @"360se6\Application\360se.exe")
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                if (!string.IsNullOrEmpty(candidates[i]) && File.Exists(candidates[i]))
                {
                    return candidates[i];
                }
            }
            return null;
        }

        internal static int LaunchOrExplain(string htmlPath, string reason)
        {
            string browser = FindChromiumBrowser();
            string fileUri = new Uri(htmlPath).AbsoluteUri;
            if (!string.IsNullOrEmpty(browser))
            {
                try
                {
                    string profileDir = Path.Combine(ResourceStore.AppDataDir, "browser_profile");
                    Directory.CreateDirectory(profileDir);
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = browser;
                    psi.Arguments = "--app=\"" + fileUri + "\" --user-data-dir=\"" + profileDir + "\" --window-size=1420,900";
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                    return 0;
                }
                catch { }
            }

            string msg =
                "当前电脑未检测到 Microsoft Edge WebView2 运行时，因此无法启用独立桌面窗口。\n\n" +
                "离线 Windows 7 / 老旧仪器电脑解决方法：\n" +
                "1. 下载微软官方 WebView2 固定版本 v109（109.0.1518.140，Windows 7 最终支持版），解压后将文件夹重命名为 WebView2Runtime 放在本 .exe 同级目录，软件会自动离线加载。\n" +
                "2. 或者在电脑上安装支持 Windows 7 的 Chrome / Edge 109 浏览器，本程序会自动以独立窗口模式调用。\n\n" +
                "是否立即用系统默认浏览器尝试打开离线版页面？\n\n" +
                "（诊断信息：" + reason + "）";

            DialogResult dr = MessageBox.Show(
                msg,
                "辰华 CHI 760E 宏命令生成器 - 缺少运行时",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information
            );
            if (dr == DialogResult.Yes)
            {
                try
                {
                    Process.Start(new ProcessStartInfo(fileUri) { UseShellExecute = true });
                }
                catch { }
            }
            return 1;
        }
    }

    internal static class WebViewHost
    {
        internal static string FindFixedRuntimeFolder()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] names = new string[] {
                "WebView2Runtime",
                "WebView2Runtime_109",
                "WebView2"
            };
            for (int i = 0; i < names.Length; i++)
            {
                string cand = Path.Combine(baseDir, names[i]);
                if (File.Exists(Path.Combine(cand, "msedgewebview2.exe")))
                {
                    return cand;
                }
            }
            try
            {
                string[] subDirs = Directory.GetDirectories(baseDir);
                for (int i = 0; i < subDirs.Length; i++)
                {
                    if (File.Exists(Path.Combine(subDirs[i], "msedgewebview2.exe")))
                    {
                        return subDirs[i];
                    }
                }
            }
            catch { }
            return null;
        }

        internal static string GetRuntimeVersion(string fixedFolder)
        {
            try
            {
                return CoreWebView2Environment.GetAvailableBrowserVersionString(fixedFolder);
            }
            catch
            {
                return null;
            }
        }

        internal static int Run(string htmlPath, string selfTestPath)
        {
            string fixedDir = FindFixedRuntimeFolder();
            string ver = GetRuntimeVersion(fixedDir);
            if (string.IsNullOrEmpty(ver))
            {
                if (!string.IsNullOrEmpty(selfTestPath))
                {
                    Program.SafeWriteText(selfTestPath, "EXE_SELF_TEST_FAIL: No WebView2 runtime found.");
                    return 4;
                }
                return BrowserFallback.LaunchOrExplain(htmlPath, "未检测到 WebView2 Runtime");
            }

            MainForm form = new MainForm(fixedDir, ver, selfTestPath);
            Application.Run(form);
            return form.ExitCode;
        }
    }

    internal class MainForm : Form
    {
        private readonly string _fixedRuntimeDir;
        private readonly string _runtimeVersion;
        private readonly string _selfTestPath;
        private readonly WebView2 _webView;
        private bool _selfTestDone;
        internal int ExitCode;

        internal MainForm(string fixedRuntimeDir, string runtimeVersion, string selfTestPath)
        {
            _fixedRuntimeDir = fixedRuntimeDir;
            _runtimeVersion = runtimeVersion;
            _selfTestPath = selfTestPath;
            _selfTestDone = false;
            ExitCode = 0;

            this.Text = "辰华 CHI 760E 宏命令生成器 v3.0";
            this.BackColor = Color.FromArgb(238, 242, 240);
            this.MinimumSize = new Size(820, 540);
            this.StartPosition = FormStartPosition.CenterScreen;

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int w = Math.Min(1480, Math.Max(820, wa.Width - 48));
            int h = Math.Min(920, Math.Max(540, wa.Height - 48));
            this.Size = new Size(w, h);

            Icon icon = ResourceStore.LoadAppIcon();
            if (icon != null)
            {
                this.Icon = icon;
            }

            if (!string.IsNullOrEmpty(_selfTestPath))
            {
                this.Opacity = 0.0;
                this.ShowInTaskbar = false;
            }

            _webView = new WebView2();
            _webView.Dock = DockStyle.Fill;
            _webView.DefaultBackgroundColor = this.BackColor;
            this.Controls.Add(_webView);

            this.Load += OnFormLoad;
        }

        private async void OnFormLoad(object sender, EventArgs e)
        {
            try
            {
                CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(
                    _fixedRuntimeDir,
                    ResourceStore.UserDataDir,
                    null
                );
                if (this.IsDisposed || _webView.IsDisposed)
                {
                    return;
                }
                await _webView.EnsureCoreWebView2Async(env);
                if (this.IsDisposed || _webView.IsDisposed || _webView.CoreWebView2 == null)
                {
                    return;
                }

                CoreWebView2 core = _webView.CoreWebView2;
                core.Settings.IsStatusBarEnabled = false;
                core.Settings.AreDefaultContextMenusEnabled = true;
                core.Settings.AreDevToolsEnabled = true;
                core.Settings.IsZoomControlEnabled = true;

                core.NavigationStarting += OnNavigationStarting;
                core.NewWindowRequested += OnNewWindowRequested;
                core.DownloadStarting += OnDownloadStarting;
                core.NavigationCompleted += OnNavigationCompleted;

                core.SetVirtualHostNameToFolderMapping(
                    "chi760e.local",
                    ResourceStore.WwwDir,
                    CoreWebView2HostResourceAccessKind.Allow
                );
                core.Navigate("https://chi760e.local/index.html?v=" + ResourceStore.HtmlHash);
            }
            catch (Exception ex)
            {
                if (this.IsDisposed || _webView.IsDisposed)
                {
                    return;
                }
                if (!string.IsNullOrEmpty(_selfTestPath))
                {
                    Program.SafeWriteText(_selfTestPath, "EXE_SELF_TEST_FAIL: init error: " + ex.ToString());
                    ExitCode = 5;
                    this.Close();
                    return;
                }
                ExitCode = BrowserFallback.LaunchOrExplain(Path.Combine(ResourceStore.WwwDir, "index.html"), ex.Message);
                this.Close();
            }
        }

        private void OnNavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs e)
        {
            string uri = e.Uri ?? "";
            if (uri.StartsWith("https://chi760e.local/", StringComparison.OrdinalIgnoreCase) ||
                uri.StartsWith("blob:https://chi760e.local/", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(uri, "about:blank", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            e.Cancel = true;
        }

        private void OnNewWindowRequested(object sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
        }

        private void OnDownloadStarting(object sender, CoreWebView2DownloadStartingEventArgs e)
        {
            CoreWebView2Deferral deferral = e.GetDeferral();
            if (this.IsDisposed || !this.IsHandleCreated)
            {
                e.Cancel = true;
                e.Handled = true;
                deferral.Complete();
                return;
            }
            string suggestedName = Path.GetFileName(e.ResultFilePath);
            if (string.IsNullOrEmpty(suggestedName))
            {
                suggestedName = "chi760e_macro.mcr";
            }

            this.BeginInvoke(new Action(delegate
            {
                if (this.IsDisposed || !this.IsHandleCreated)
                {
                    e.Cancel = true;
                    e.Handled = true;
                    deferral.Complete();
                    return;
                }
                try
                {
                    using (SaveFileDialog sfd = new SaveFileDialog())
                    {
                        sfd.Title = "导出宏命令 / 配置文件";
                        sfd.FileName = suggestedName;
                        sfd.OverwritePrompt = true;
                        string ext = Path.GetExtension(suggestedName).ToLowerInvariant();
                        if (ext == ".json")
                        {
                            sfd.Filter = "JSON 配置文件 (*.json)|*.json|所有文件 (*.*)|*.*";
                        }
                        else if (ext == ".txt")
                        {
                            sfd.Filter = "文本宏文件 (*.txt)|*.txt|CHI 宏文件 (*.mcr)|*.mcr|所有文件 (*.*)|*.*";
                        }
                        else
                        {
                            sfd.Filter = "CHI 宏文件 (*.mcr)|*.mcr|文本宏文件 (*.txt)|*.txt|所有文件 (*.*)|*.*";
                        }

                        if (File.Exists(ResourceStore.LastExportDirFile))
                        {
                            try
                            {
                                string lastDir = File.ReadAllText(ResourceStore.LastExportDirFile, Encoding.UTF8).Trim();
                                if (!string.IsNullOrEmpty(lastDir) && Directory.Exists(lastDir))
                                {
                                    sfd.InitialDirectory = lastDir;
                                }
                            }
                            catch { }
                        }

                        DialogResult dr = sfd.ShowDialog(this);
                        if (dr == DialogResult.OK && !string.IsNullOrEmpty(sfd.FileName))
                        {
                            e.ResultFilePath = sfd.FileName;
                            e.Handled = true;
                            try
                            {
                                string chosenDir = Path.GetDirectoryName(sfd.FileName);
                                if (!string.IsNullOrEmpty(chosenDir))
                                {
                                    File.WriteAllText(ResourceStore.LastExportDirFile, chosenDir, Encoding.UTF8);
                                }
                            }
                            catch { }
                        }
                        else
                        {
                            e.Cancel = true;
                            e.Handled = true;
                        }
                    }
                }
                catch
                {
                    e.Cancel = true;
                }
                finally
                {
                    deferral.Complete();
                }
            }));
        }

        private async void OnNavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (string.IsNullOrEmpty(_selfTestPath) || _selfTestDone)
            {
                return;
            }
            _selfTestDone = true;

            try
            {
                if (!e.IsSuccess)
                {
                    Program.SafeWriteText(
                        _selfTestPath,
                        "EXE_SELF_TEST_FAIL: NavigationCompleted status=" + e.WebErrorStatus.ToString()
                    );
                    ExitCode = 6;
                    this.Close();
                    return;
                }

                await Task.Delay(350);

                string jsCheck =
                    "(function(){" +
                    "var cards=document.querySelectorAll('#steps-list .step-card').length;" +
                    "var mSteps=document.getElementById('m-steps')?document.getElementById('m-steps').textContent:'0';" +
                    "var codeLines=document.querySelectorAll('#code-rich .code-line').length;" +
                    "var encodeOk=(typeof encodeMacroBytes==='function') && (encodeMacroBytes(lastGenerated.text,'gbk').length>20);" +
                    "var noBinHdr=encodeOk && !(encodeMacroBytes(lastGenerated.text,'gbk')[0]===0x43 && encodeMacroBytes(lastGenerated.text,'gbk')[1]===0x02);" +
                    "return JSON.stringify({url:location.href,cards:cards,mSteps:mSteps,codeLines:codeLines,encodeOk:encodeOk,noBinHdr:noBinHdr});" +
                    "})()";

                string raw = await _webView.CoreWebView2.ExecuteScriptAsync(jsCheck);
                string unesc = raw == null ? "" : raw.Replace("\\\"", "\"");
                StringBuilder report = new StringBuilder();
                report.AppendLine("EXE_RUNTIME_VERSION=" + _runtimeVersion);
                report.AppendLine("EXE_FIXED_DIR=" + (_fixedRuntimeDir ?? "(system)"));
                report.AppendLine("EXE_SCRIPT_RESULT=" + unesc);
                if (unesc.IndexOf("\"encodeOk\":true") >= 0 && unesc.IndexOf("\"noBinHdr\":true") >= 0 && unesc.IndexOf("\"cards\":0") < 0)
                {
                    report.AppendLine("EXE_SELF_TEST_PASS");
                    ExitCode = 0;
                }
                else
                {
                    report.AppendLine("EXE_SELF_TEST_FAIL: unexpected check payload");
                    ExitCode = 7;
                }
                Program.SafeWriteText(_selfTestPath, report.ToString());
            }
            catch (Exception ex)
            {
                Program.SafeWriteText(_selfTestPath, "EXE_SELF_TEST_FAIL: " + ex.ToString());
                ExitCode = 8;
            }
            finally
            {
                this.Close();
            }
        }
    }
}
