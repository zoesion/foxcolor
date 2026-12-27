// FoxColor V2.1 — 显示器色彩托盘工具（替代 MSI True Color 主要模式）
// 单文件 C#，无控制台窗口，托盘常驻。
// V2.1：单实例、UI 异常兜底、DPI 感知、菜单 Opening 重建、msovideo_srgb 钳制集成。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Xml;
using Microsoft.Win32;
using System.Reflection;
using System.Net;
using System.Text.RegularExpressions;

namespace FoxColor
{
    static class Program
    {
        public const string Version = "3.12";   // 每次发版 +0.01
        static Mutex _mutex;
        static MemoryStream _iconStream;
        public static string IconSource = "none";

        // 内嵌图标（foxcolor.ico），失败则退回 exe 图标 / 系统图标
        public static Icon AppIcon(int size)
        {
            try
            {
                if (_iconStream == null)
                {
                    Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("foxcolor.ico");
                    if (s != null)
                    {
                        var ms = new MemoryStream();
                        s.CopyTo(ms);
                        s.Dispose();
                        ms.Position = 0;
                        _iconStream = ms;
                    }
                }
                if (_iconStream != null)
                {
                    _iconStream.Position = 0;
                    IconSource = "embedded";
                    return new Icon(_iconStream, new Size(size, size));
                }
            }
            catch { }
            try { IconSource = "exe"; return Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }
            IconSource = "system";
            return SystemIcons.Application;
        }

        [STAThread]
        static void Main(string[] args)
        {
            Log.Init();
            try
            {
                Run(args);
            }
            catch (Exception ex)
            {
                try
                {
                    ConsoleHelper.Attach();
                    Console.WriteLine("FoxColor error: " + ex);
                    Directory.CreateDirectory(Paths.DataDir());
                    File.WriteAllText(Path.Combine(Paths.DataDir(), "cli.txt"), "EX " + ex, Encoding.UTF8);
                }
                catch { }
            }
        }

        static void Run(string[] args)
        {
            Lang.Load();
            bool diag = Has(args, "--diag");
            bool minimize = Has(args, "-minimize") || Has(args, "/minimize");

            string langArg = ArgValue(args, "--lang");
            if (langArg != null)
            {
                Config.Language = (langArg == "en") ? "en" : "zh";
                Finish("lang=" + Config.Language);
                return;
            }

            string setMode = ArgValue(args, "--set-mode");
            if (setMode != null)
            {
                if (!Modes.Exists(setMode)) { Finish("mode FAIL unknown " + setMode); return; }
                try
                {
                    Directory.CreateDirectory(Paths.DataDir());
                    File.WriteAllText(Path.Combine(Paths.DataDir(), "last.txt"), setMode);
                    Finish("mode=" + setMode);
                }
                catch (Exception ex) { Finish("mode FAIL " + ex.Message); }
                return;
            }

            string clamp = ArgValue(args, "--clamp");
            if (clamp != null)
            {
                Finish(ClampCli(clamp));
                return;
            }

            string preset = ArgValue(args, "--preset");
            if (preset != null)
            {
                Config.ClampPreset = preset == "none" ? "" : preset;
                Finish("clamp preset=" + (Config.ClampPreset == "" ? "(none)" : Config.ClampPreset));
                return;
            }

            string clampAuto = ArgValue(args, "--clamp-auto");
            if (clampAuto != null)
            {
                Config.ClampAuto = !(clampAuto == "off" || clampAuto == "0");
                Finish("clamp_auto=" + (Config.ClampAuto ? "on" : "off"));
                return;
            }

            string auto = ArgValue(args, "--autostart");
            if (auto != null)
            {
                bool on = !(auto == "off" || auto == "0");
                string detail;
                bool ok = Autostart.Set(on, out detail);
                Finish((ok ? "autostart=" : "autostart-failed=") + (on ? "on" : "off") + " " + detail);
                return;
            }

            if (diag)
            {
                ConsoleHelper.Attach();
                Diag.Run();
                return;
            }

            if (Has(args, "--about"))
            {
                var probe = new TrayApp(false, true);
                Finish(probe.AboutText());
                probe.ShutdownForTest();
                return;
            }

            string shot = ArgValue(args, "--panel-shot");
            if (shot != null)
            {
                var probe = new TrayApp(false, true);
                Finish(probe.PanelShot(shot, false));
                probe.ShutdownForTest();
                return;
            }

            string shotAdj = ArgValue(args, "--panel-shot-adj");
            if (shotAdj != null)
            {
                var probe = new TrayApp(false, true);
                Finish(probe.PanelShot(shotAdj, true));
                probe.ShutdownForTest();
                return;
            }

            string shotUpd = ArgValue(args, "--panel-shot-update");
            if (shotUpd != null)
            {
                var probe = new TrayApp(false, true);
                probe.SetUpdateTagForTest("9.99");
                Finish(probe.PanelShot(shotUpd));
                probe.ShutdownForTest();
                return;
            }

            string shotHdr = ArgValue(args, "--panel-shot-hdr");
            if (shotHdr != null)
            {
                var probe = new TrayApp(false, true);
                probe.SetHdrTest();
                Finish(probe.PanelShot(shotHdr));
                probe.ShutdownForTest();
                return;
            }

            string supportShot = ArgValue(args, "--support-shot");
            if (supportShot != null)
            {
                var probe = new TrayApp(false, true);
                Finish(probe.SupportShot(supportShot));
                probe.ShutdownForTest();
                return;
            }

            if (Has(args, "--check-update"))
            {
                bool ok = Update.Check();
                Finish(ok
                    ? "update current=" + Program.Version + " latest=" + Update.LatestTag + " newer=" + Update.IsNewer + " url=" + Update.DownloadUrl
                    : "update FAIL " + Update.Error);
                return;
            }

            if (Has(args, "--update-test"))
            {
                bool ok = Update.Check();
                if (!ok) { Finish("update-test FAIL " + Update.Error); return; }
                var usb = new StringBuilder();
                usb.Append("latest=" + Update.LatestTag + " newer=" + Update.IsNewer + " sha=" + Update.ShaUrl);
                if (Update.IsNewer)
                {
                    long usz;
                    string uf = Update.Download(out usz);
                    usb.Append(uf == null ? " download=FAIL " + Update.Error : " download=" + usz + "B verified");
                }
                Finish("update-test " + usb.ToString());
                return;
            }

            if (Has(args, "--update-writable"))
            {
                Finish("writable=" + Update.CanWriteExeDir() + " dir=" + Path.GetDirectoryName(Paths.ExePath()));
                return;
            }

            string capRamp = ArgValue(args, "--capture-ramp");
            if (capRamp != null)
            {
                Finish(CaptureRamp(capRamp));
                return;
            }

            // --dump-mode-ramp <mode> <csv>：只算不写，用于和 True Color 的 LUT 对比
            int dumpIdx = ArgIndex(args, "--dump-mode-ramp");
            if (dumpIdx >= 0 && dumpIdx + 2 < args.Length)
            {
                Finish(DumpModeRamp(args[dumpIdx + 1], args[dumpIdx + 2]));
                return;
            }

            string infoRamp = ArgValue(args, "--ramp-info");
            if (infoRamp != null)
            {
                Finish(RampInfo(infoRamp));
                return;
            }

            if (Has(args, "--adj-test"))
            {
                var probe = new TrayApp(false, true);
                Finish(probe.TestAdj());
                probe.ShutdownForTest();
                return;
            }

            if (Has(args, "--target-test"))
            {
                var probe = new TrayApp(false, true);
                Finish(probe.TestTarget());
                probe.ShutdownForTest();
                return;
            }

            string iccAction = ArgValue(args, "--icc");
            if (iccAction != null)
            {
                string iccPath = null;
                int iccIdx = ArgIndex(args, "--icc");
                if (iccIdx >= 0 && iccIdx + 2 < args.Length) iccPath = args[iccIdx + 2];
                var probe = new TrayApp(false, true);
                Finish(probe.IccCli(iccAction, iccPath));
                probe.ShutdownForTest();
                return;
            }

            if (Has(args, "--panel-test"))
            {
                var probe = new TrayApp(false, true);
                Finish(probe.TestPanel());
                probe.ShutdownForTest();
                return;
            }

            if (Has(args, "--menu-test"))
            {
                var probe = new TrayApp(false, true);
                Finish(probe.SelfTest());
                probe.ShutdownForTest();
                return;
            }

            if (Has(args, "--clamp-bench"))
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var sb = new StringBuilder();
                string d;
                FoxClamp.Preinstall();
                sw.Restart(); FoxClamp.Apply(0, out d); long a0 = sw.ElapsedMilliseconds;
                sw.Restart(); FoxClamp.Apply(0, out d); long b0 = sw.ElapsedMilliseconds;
                sb.Append("sRGB=" + a0 + "/" + b0 + "ms ");
                sw.Restart(); FoxClamp.Apply(1, out d); long a1 = sw.ElapsedMilliseconds;
                sw.Restart(); FoxClamp.Apply(1, out d); long b1 = sw.ElapsedMilliseconds;
                sb.Append("P3=" + a1 + "/" + b1 + "ms ");
                sw.Restart(); FoxClamp.Apply(2, out d); long a2 = sw.ElapsedMilliseconds;
                sw.Restart(); FoxClamp.Apply(2, out d); long b2 = sw.ElapsedMilliseconds;
                sb.Append("Adobe=" + a2 + "/" + b2 + "ms");
                Finish("bench " + sb.ToString());
                return;
            }

            string genArg = ArgValue(args, "--clamp-gen");
            if (genArg != null)
            {
                int idx = ArgIndex(args, "--clamp-gen");
                int t = 0;
                if (idx + 1 < args.Length) int.TryParse(args[idx + 1], out t);
                string outPath = idx + 2 < args.Length ? args[idx + 2] : Path.Combine(Paths.DataDir(), "foxclamp-gen.icm");
                Finish(FoxClamp.GenerateToFile(t, outPath));
                return;
            }

            string engineArg = ArgValue(args, "--engine");
            if (engineArg != null)
            {
                string e = engineArg.Trim().ToLowerInvariant();
                if (e != "msovideo" && e != "foxclamp" && e != "off")
                {
                    Finish("engine FAIL 可选 msovideo|foxclamp|off");
                    return;
                }
                Config.Engine = e;
                Finish("engine=" + e);
                return;
            }

            // 未知的 -- 选项：不进入托盘，避免误启动
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].StartsWith("--"))
                {
                    Finish("unknown option " + args[i] + " (use --diag/--clamp/--autostart)");
                    return;
                }
            }

            // 单实例：第二个进程直接退出，避免两个看门狗互相覆盖 LUT
            bool created;
            _mutex = new Mutex(true, @"Local\FoxColor.Tray.V2", out created);
            if (!created)
            {
                Finish("already running");
                return;
            }

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                Log.Write("crash", "UI: " + e.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                Log.Write("crash", "appdomain: " + e.ExceptionObject);
            };

            Application.EnableVisualStyles();
            Application.Run(new TrayApp(minimize));
        }

        static string ClampCli(string action)
        {
            action = (action ?? "").Trim().ToLowerInvariant();
            string exe = Clamp.FindTool();
            if (action == "status")
                return "clamp tool=" + (exe == null ? "none" : exe)
                    + " running=" + Clamp.IsRunning()
                    + " clamped=" + Icc.IsClamped()
                    + " icc=" + Icc.CurrentName()
                    + " driver=" + Clamp.NvidiaVersion(Clamp.DriverVersion());

            if (action == "on" || action == "off")
            {
                if (action == "on" && exe == null) return "clamp FAIL 未安装（先打开下载页安装）";
                string detail;
                bool ok = Clamp.SetEnabled(action == "on", out detail);
                return (ok ? "clamp " + action + " OK " : "clamp FAIL ") + detail;
            }
            return "usage: --clamp status|on|off";
        }

        static string DumpModeRamp(string mode, string path)
        {
            if (!Modes.Exists(mode)) return "dump FAIL 未知模式 " + mode;
            ModeDef md = Modes.Get(mode);
            ushort[] r = Modes.BuildRamp(md, Adj.Defaults(md));
            var sb = new StringBuilder();
            sb.AppendLine("index,r,g,b");
            for (int i = 0; i < 256; i++)
                sb.AppendLine(i + "," + r[i] + "," + r[256 + i] + "," + r[512 + i]);
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            return "dump ok " + mode + " " + path;
        }

        static string CaptureRamp(string path)
        {
            ushort[] r = Gamma.Read();
            if (r == null) return "ramp FAIL 读取失败";
            var sb = new StringBuilder();
            sb.AppendLine("index,r,g,b");
            for (int i = 0; i < 256; i++)
                sb.AppendLine(i + "," + r[i] + "," + r[256 + i] + "," + r[512 + i]);
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            return "ramp ok " + path;
        }

        static string RampInfo(string path)
        {
            try
            {
                if (!File.Exists(path)) return "ramp FAIL 文件不存在 " + path;
                var lines = File.ReadAllLines(path);
                var rr = new int[256];
                var gg = new int[256];
                var bb = new int[256];
                int n = 0;
                for (int li = 0; li < lines.Length; li++)
                {
                    string s = lines[li].Trim();
                    if (s.Length == 0 || s.StartsWith("index")) continue;
                    string[] p = s.Split(',');
                    if (p.Length < 4) continue;
                    int idx, rv, gv, bv;
                    if (!int.TryParse(p[0], out idx) || !int.TryParse(p[1], out rv) ||
                        !int.TryParse(p[2], out gv) || !int.TryParse(p[3], out bv)) continue;
                    if (idx < 0 || idx > 255) continue;
                    rr[idx] = rv; gg[idx] = gv; bb[idx] = bv;
                    n++;
                }
                if (n < 200) return "ramp FAIL 数据太少 n=" + n;
                double mx = rr[255] / 65535.0, mg = gg[255] / 65535.0, mb = bb[255] / 65535.0;
                double cx = 128.0 / 255.0;
                double gr = rr[128] / 65535.0, gg2 = gg[128] / 65535.0, gb = bb[128] / 65535.0;
                double gamR = gr > 0.0001 && gr < 0.9999 ? Math.Log(gr) / Math.Log(cx) : 0;
                double gamG = gg2 > 0.0001 && gg2 < 0.9999 ? Math.Log(gg2) / Math.Log(cx) : 0;
                double gamB = gb > 0.0001 && gb < 0.9999 ? Math.Log(gb) / Math.Log(cx) : 0;
                return "ramp " + path
                    + "\nR max=" + mx.ToString("F3") + " mid=" + gr.ToString("F3") + " gamma=" + gamR.ToString("F2")
                    + "\nG max=" + mg.ToString("F3") + " mid=" + gg2.ToString("F3") + " gamma=" + gamG.ToString("F2")
                    + "\nB max=" + mb.ToString("F3") + " mid=" + gb.ToString("F3") + " gamma=" + gamB.ToString("F2")
                    + "\ngainR/G=" + (mg > 0.0001 ? (mx / mg).ToString("F3") : "?")
                    + " gainB/G=" + (mg > 0.0001 ? (mb / mg).ToString("F3") : "?");
            }
            catch (Exception ex) { return "ramp FAIL " + ex.GetType().Name + ": " + ex.Message; }
        }

        static void Finish(string text)
        {
            ConsoleHelper.Attach();
            Console.WriteLine(text);
            try
            {
                Directory.CreateDirectory(Paths.DataDir());
                File.WriteAllText(Path.Combine(Paths.DataDir(), "cli.txt"), text, Encoding.UTF8);
            }
            catch { }
        }

        static bool Has(string[] args, string key)
        {
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static int ArgIndex(string[] args, string key)
        {
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        static string ArgValue(string[] args, string key)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }
    }

    static class ConsoleHelper
    {
        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int pid);

        public static void Attach()
        {
            try
            {
                AttachConsole(-1);
                var stdout = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false));
                stdout.AutoFlush = true;
                Console.SetOut(stdout);
            }
            catch { }
        }
    }

    static class Paths
    {
        static string _resolved;

        public static string DataDir()
        {
            if (_resolved != null) return _resolved;
            string env = Environment.GetEnvironmentVariable("FOXCOLOR_HOME");
            if (!string.IsNullOrEmpty(env)) { _resolved = env; return env; }

            string appData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FoxColor");
            if (Writable(appData)) { _resolved = appData; return appData; }

            string local = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FoxColor");
            if (Writable(local)) { _resolved = local; return local; }

            try
            {
                string beside = Path.Combine(Path.GetDirectoryName(ExePath()), "data");
                if (Writable(beside)) { _resolved = beside; return beside; }
            }
            catch { }

            _resolved = appData;
            return appData;
        }

        static bool Writable(string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                string probe = Path.Combine(dir, ".write_probe");
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return true;
            }
            catch { return false; }
        }

        public static string ExePath()
        {
            try { return Application.ExecutablePath; }
            catch { return Process.GetCurrentProcess().MainModule.FileName; }
        }
    }

    // ---------------- 语言 ----------------

    static class Lang
    {
        public static string Current = "zh";

        public static bool En { get { return Current == "en"; } }

        public static string T(string zh, string en) { return En ? en : zh; }

        public static void Load()
        {
            try { Current = Config.Language; } catch { Current = "zh"; }
            if (Current != "en") Current = "zh";
        }
    }

    static class Log
    {
        static readonly object _lock = new object();
        public static string FilePath;

        public static void Init()
        {
            try
            {
                string dir = Paths.DataDir();
                Directory.CreateDirectory(dir);
                FilePath = Path.Combine(dir, "foxcolor.log");
                var fi = new FileInfo(FilePath);
                if (fi.Exists && fi.Length > 256 * 1024)
                {
                    try
                    {
                        string bak = FilePath + ".1";
                        if (File.Exists(bak)) File.Delete(bak);
                        File.Move(FilePath, bak);
                    }
                    catch { }
                }
            }
            catch { FilePath = null; }
        }

        public static void Write(string tag, string msg)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + tag + "] " + msg;
            lock (_lock)
            {
                try
                {
                    if (FilePath != null) File.AppendAllText(FilePath, line + Environment.NewLine, Encoding.UTF8);
                }
                catch { }
            }
        }

        public static string Tail(int lines)
        {
            try
            {
                if (FilePath == null || !File.Exists(FilePath)) return "";
                string[] all = File.ReadAllLines(FilePath, Encoding.UTF8);
                int start = Math.Max(0, all.Length - lines);
                var sb = new StringBuilder();
                for (int i = start; i < all.Length; i++) sb.AppendLine(all[i]);
                return sb.ToString();
            }
            catch { return ""; }
        }
    }

    // ---------------- 面板识别（EDID） ----------------

    class PanelInfo
    {
        public string Manufacturer = "";
        public string Model = "";
        public string Serial = "";
        public int ProductCode;
        public int Week, Year;
        public int WidthCm, HeightCm;
        public double Gamma = 2.2;
        public double EdidRx, EdidRy, EdidGx, EdidGy, EdidBx, EdidBy, EdidWx, EdidWy;
        public byte[] EdidBytes;
        public int EdidSize;
        public int CurWidth, CurHeight, CurRefresh;
        public string Gpu = "";

        public string SizeInch()
        {
            if (WidthCm <= 0 || HeightCm <= 0) return "";
            double d = Math.Sqrt(WidthCm * WidthCm + HeightCm * HeightCm) / 2.54;
            return d.ToString("0.0") + "\"";
        }

        public string Resolution()
        {
            if (CurWidth <= 0) return "";
            return CurWidth + "×" + CurHeight;
        }

        public string Summary()
        {
            string s = Manufacturer + " " + Model;
            if (!string.IsNullOrEmpty(Serial)) s += " " + Serial;
            if (SizeInch() != "") s += " " + SizeInch();
            return s.Trim();
        }

        // ---------- 读取 EDID ----------
        public static PanelInfo Load()
        {
            var p = new PanelInfo();
            try
            {
                using (var root = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\DISPLAY"))
                {
                    if (root != null)
                    {
                        byte[] best = null;
                        foreach (string vendor in root.GetSubKeyNames())
                        {
                            using (var vk = root.OpenSubKey(vendor))
                            {
                                if (vk == null) continue;
                                foreach (string inst in vk.GetSubKeyNames())
                                {
                                    using (var ik = vk.OpenSubKey(inst + @"\Device Parameters"))
                                    {
                                        if (ik == null) continue;
                                        byte[] edid = ik.GetValue("EDID") as byte[];
                                        if (edid == null || edid.Length < 128) continue;
                                        if (best == null || edid.Length > best.Length) best = edid;
                                    }
                                }
                            }
                        }
                        if (best != null) p.ParseEdid(best);
                    }
                }
            }
            catch { }

            p.LoadCurrentMode();
            p.LoadGpu();
            return p;
        }

        void LoadCurrentMode()
        {
            try
            {
                var dm = new Native.DEVMODE();
                dm.dmSize = (ushort)Marshal.SizeOf(typeof(Native.DEVMODE));
                if (Native.EnumDisplaySettingsW(null, Native.ENUM_CURRENT_SETTINGS, ref dm))
                {
                    CurWidth = (int)dm.dmPelsWidth;
                    CurHeight = (int)dm.dmPelsHeight;
                    CurRefresh = (int)dm.dmDisplayFrequency;
                }
            }
            catch { }
        }

        void LoadGpu()
        {
            try
            {
                var dd = new Native.DISPLAY_DEVICE();
                dd.cb = Marshal.SizeOf(typeof(Native.DISPLAY_DEVICE));
                if (Native.EnumDisplayDevicesW(null, 0, ref dd, 0)) Gpu = dd.DeviceString;
            }
            catch { }
        }

        static double Chroma(byte[] e, int hi, int lo, int shift)
        {
            return ((e[hi] << 2) | ((e[lo] >> shift) & 3)) / 1024.0;
        }

        void ParseEdid(byte[] e)
        {
            EdidSize = e.Length;
            EdidBytes = e;
            // 厂商 ID: 大端 15 位，5 位一组
            int mfr = (e[8] << 8) | e[9];
            char c1 = (char)('A' + ((mfr >> 10) & 0x1F) - 1);
            char c2 = (char)('A' + ((mfr >> 5) & 0x1F) - 1);
            char c3 = (char)('A' + (mfr & 0x1F) - 1);
            Manufacturer = ("" + c1 + c2 + c3).Trim();
            ProductCode = e[10] | (e[11] << 8);
            Week = e[16];
            Year = 1990 + e[17];
            WidthCm = e[21];
            HeightCm = e[22];
            if (e[23] > 0 && e[23] != 0xFF) Gamma = (e[23] + 100) / 100.0;
            if (e.Length >= 0x23)
            {
                EdidRx = Chroma(e, 0x1B, 0x19, 6); EdidRy = Chroma(e, 0x1C, 0x19, 5);
                EdidGx = Chroma(e, 0x1D, 0x19, 4); EdidGy = Chroma(e, 0x1E, 0x19, 3);
                EdidBx = Chroma(e, 0x1F, 0x1A, 6); EdidBy = Chroma(e, 0x20, 0x1A, 5);
                EdidWx = Chroma(e, 0x21, 0x1A, 4); EdidWy = Chroma(e, 0x22, 0x1A, 3);
            }

            // 4 个 18 字节描述符
            for (int off = 54; off <= 108; off += 18)
            {
                if (e[off] != 0 || e[off + 1] != 0 || e[off + 2] != 0) continue;
                byte tag = e[off + 3];
                string s = AsciiString(e, off + 5, 13);
                if (tag == 0xFE || tag == 0xFC)
                {
                    if (s.Length > Model.Length) Model = s;
                }
                else if (tag == 0xFF)
                {
                    Serial = s;
                }
            }
            if (Model.Length == 0)
                Model = Manufacturer + string.Format(" {0:X4}", ProductCode);
        }

        static string AsciiString(byte[] data, int off, int len)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < len && off + i < data.Length; i++)
            {
                byte b = data[off + i];
                if (b == 0x0A || b == 0x00) break;
                if (b >= 32 && b < 127) sb.Append((char)b);
            }
            return sb.ToString().Trim();
        }
    }

    // ---------------- 原生 API ----------------

    static class Native
    {
        public const int ENUM_CURRENT_SETTINGS = -1;
        public static readonly IntPtr HWND_BROADCAST = new IntPtr(0xFFFF);
        public const uint WM_SETTINGCHANGE = 0x001A;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam,
            string lParam, uint flags, uint timeout, out IntPtr result);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern bool EnumDisplaySettingsW(string deviceName, int modeNum, ref DEVMODE devMode);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern bool EnumDisplayDevicesW(string device, uint devNum, ref DISPLAY_DEVICE dd, uint flags);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern bool SetDeviceGammaRamp(IntPtr hdc, ushort[] ramp);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern bool GetDeviceGammaRamp(IntPtr hdc, ushort[] ramp);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        public static extern bool GetICMProfileW(IntPtr hdc, ref uint size, StringBuilder buf);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hwnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public ushort dmSpecVersion;
            public ushort dmDriverVersion;
            public ushort dmSize;
            public ushort dmDriverExtra;
            public uint dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public uint dmDisplayOrientation;
            public uint dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public ushort dmLogPixels;
            public uint dmBitsPerPel;
            public uint dmPelsWidth;
            public uint dmPelsHeight;
            public uint dmDisplayFlags;
            public uint dmDisplayFrequency;
            public uint dmICMMethod;
            public uint dmICMIntent;
            public uint dmMediaType;
            public uint dmDitherType;
            public uint dmReserved1;
            public uint dmReserved2;
            public uint dmPanningWidth;
            public uint dmPanningHeight;
        }
    }

    // ---------------- 模式与 LUT ----------------

    class ModeDef
    {
        public string Id, LabelZh, LabelEn, ShortZh, ShortEn;
        public double Gamma, Contrast, Brightness;
        public int Temp;

        public ModeDef(string id, string labelZh, string labelEn, string shortZh, string shortEn,
                       double gamma, int temp, double brightness, double contrast)
        {
            Id = id;
            LabelZh = labelZh; LabelEn = labelEn;
            ShortZh = shortZh; ShortEn = shortEn;
            Gamma = gamma; Temp = temp; Brightness = brightness; Contrast = contrast;
        }

        public string Label { get { return Lang.En ? LabelEn : LabelZh; } }
        public string Short { get { return Lang.En ? ShortEn : ShortZh; } }
    }

    // 每个模式的自定义微调（-100..100）
    class Adj
    {
        public int B, C, G, R, GG, BB, T;

        public bool IsZero
        {
            get { return B == 0 && C == 0 && G == 0 && R == 0 && GG == 0 && BB == 0 && T == 0; }
        }

        public void Reset() { B = C = G = 100; R = GG = BB = 100; T = 6500; }

        // 每个模式的内置值：亮度/对比/伽玛 是百分比，RGB 是 100 基准，色温是 K
        public static Adj Defaults(ModeDef m)
        {
            var a = new Adj();
            a.B = (int)Math.Round(m.Brightness * 100);
            a.C = (int)Math.Round(m.Contrast * 100);
            a.G = (int)Math.Round(m.Gamma * 100);
            a.R = a.GG = a.BB = 100;
            a.T = m.Temp;
            return a;
        }

        public bool IsDefault(ModeDef m)
        {
            var d = Defaults(m);
            return B == d.B && C == d.C && G == d.G && R == d.R && GG == d.GG && BB == d.BB && T == d.T;
        }

        public string Store()
        {
            return B + "," + C + "," + G + "," + R + "," + GG + "," + BB + "," + T;
        }

        public static Adj Parse(string s)
        {
            var a = new Adj();
            if (string.IsNullOrEmpty(s)) return a;
            string[] p = s.Split(',');
            int[] v = new int[7];
            for (int i = 0; i < 7 && i < p.Length; i++) int.TryParse(p[i].Trim(), out v[i]);
            a.B = v[0]; a.C = v[1]; a.G = v[2]; a.R = v[3]; a.GG = v[4]; a.BB = v[5]; a.T = v[6];
            return a;
        }
    }

    static class Modes
    {
        public static readonly ModeDef[] All = new ModeDef[]
        {
            new ModeDef("game",    "游戏玩家",   "Gamer",               "游戏",   "Gamer",    0.92, 7000, 1.00, 1.12),
            new ModeDef("antiblue","抗蓝光",     "Anti-Blue",           "抗蓝光", "AntiBlue", 1.05, 5500, 0.93, 0.95),
            new ModeDef("srgb",    "sRGB",       "sRGB",                "sRGB",   "sRGB",     1.00, 6500, 1.00, 1.00),
            new ModeDef("adobe",   "AdobeRGB",   "AdobeRGB",            "Adobe",  "Adobe",    1.00, 6500, 1.00, 1.00),
            new ModeDef("p3",      "Display P3", "Display P3",          "P3",     "P3",       1.00, 6500, 1.00, 1.00),
            new ModeDef("office",  "文书处理",   "Office",              "文书",   "Office",   0.97, 6500, 1.02, 0.96),
            new ModeDef("movie",   "电影",       "Movie",               "电影",   "Movie",    1.05, 6800, 0.98, 1.10),
            new ModeDef("custom",  "自定义",     "Custom",              "自定义", "Custom",   1.00, 6500, 1.00, 1.00),
            new ModeDef("native",  "原生",       "Native",              "原生",   "Native",   1.00, 6500, 1.00, 1.00),
            new ModeDef("default", "恢复默认",   "Reset (clear LUT)",   "默认",   "Default",  1.00, 6500, 1.00, 1.00),
        };

        public static ModeDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Id == id) return All[i];
            return All[0];
        }

        public static bool Exists(string id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Id == id) return true;
            return false;
        }

        public static string Label(string id) { return Get(id).Label; }
        public static string Short(string id) { return Get(id).Short; }

        // 色温增益（粗略黑体近似，按 5000~9300K 线性插值）
        static readonly int[] TempK = { 5000, 5500, 6000, 6500, 7000, 8000, 9300 };
        static readonly double[,] TempGain = new double[,] {
            {1.00, 0.88, 0.76},
            {1.00, 0.92, 0.82},
            {1.00, 0.96, 0.89},
            {1.00, 1.00, 1.00},
            {0.97, 0.99, 1.00},
            {0.93, 0.97, 1.00},
            {0.87, 0.94, 1.00},
        };

        public static double[] Gains(int kelvin)
        {
            if (kelvin <= TempK[0]) return new double[] { TempGain[0, 0], TempGain[0, 1], TempGain[0, 2] };
            int last = TempK.Length - 1;
            if (kelvin >= TempK[last])
                return new double[] { TempGain[last, 0], TempGain[last, 1], TempGain[last, 2] };
            for (int i = 0; i < last; i++)
            {
                if (kelvin >= TempK[i] && kelvin <= TempK[i + 1])
                {
                    double t = (kelvin - TempK[i]) / (double)(TempK[i + 1] - TempK[i]);
                    return new double[] {
                        TempGain[i, 0] + (TempGain[i + 1, 0] - TempGain[i, 0]) * t,
                        TempGain[i, 1] + (TempGain[i + 1, 1] - TempGain[i, 1]) * t,
                        TempGain[i, 2] + (TempGain[i + 1, 2] - TempGain[i, 2]) * t };
                }
            }
            return new double[] { 1, 1, 1 };
        }

        public static ushort[] BuildRamp(ModeDef m)
        {
            return BuildRamp(m, null);
        }

        // 每个模式的绝对参数（滑块显示的就是当前模式的实际值）
        public static ushort[] BuildRamp(ModeDef m, Adj a)
        {
            // 原生模式：LUT 恒等，让面板原生色域/白点直出
            if (m.Id == "native")
            {
                var idr = new ushort[768];
                for (int i = 0; i < 256; i++)
                {
                    ushort v = (ushort)(i * 65535 / 255);
                    idr[i] = v; idr[256 + i] = v; idr[512 + i] = v;
                }
                return idr;
            }
            Adj p = a ?? Adj.Defaults(m);
            double gamma = Math.Max(0.5, p.G / 100.0);
            double contrast = Math.Max(0.5, p.C / 100.0);
            double brightness = Math.Max(0.3, p.B / 100.0);
            int temp = Math.Max(4000, Math.Min(10000, p.T));
            double[] g = Gains(temp);
            double[] gain = new double[]
            {
                g[0] * Math.Max(0.5, p.R / 100.0),
                g[1] * Math.Max(0.5, p.GG / 100.0),
                g[2] * Math.Max(0.5, p.BB / 100.0)
            };

            var ramp = new ushort[768];
            for (int i = 0; i < 256; i++)
            {
                double x = i / 255.0;
                if (Math.Abs(gamma - 1.0) > 0.001) x = Math.Pow(x, gamma);
                x = (x - 0.5) * contrast + 0.5;
                x *= brightness;
                if (x < 0) x = 0;
                if (x > 1) x = 1;
                ramp[i] = Clamp16(x * gain[0]);
                ramp[256 + i] = Clamp16(x * gain[1]);
                ramp[512 + i] = Clamp16(x * gain[2]);
            }
            ramp[255] = Clamp16(1.0 * gain[0]);
            ramp[511] = Clamp16(1.0 * gain[1]);
            ramp[767] = Clamp16(1.0 * gain[2]);
            return ramp;
        }

        static ushort Clamp16(double v)
        {
            if (v <= 0) return 0;
            if (v >= 1) return 65535;
            return (ushort)Math.Round(v * 65535.0);
        }

        public static ushort[] Identity()
        {
            var r = new ushort[768];
            for (int i = 0; i < 256; i++)
            {
                ushort v = (ushort)(i * 257);
                r[i] = v; r[256 + i] = v; r[512 + i] = v;
            }
            return r;
        }
    }

    static class Gamma
    {
        public static ushort[] Read()
        {
            IntPtr dc = Native.GetDC(IntPtr.Zero);
            try
            {
                var ramp = new ushort[768];
                if (!Native.GetDeviceGammaRamp(dc, ramp)) return null;
                return ramp;
            }
            catch { return null; }
            finally { Native.ReleaseDC(IntPtr.Zero, dc); }
        }

        public static bool Apply(ushort[] ramp)
        {
            IntPtr dc = Native.GetDC(IntPtr.Zero);
            try
            {
                if (!Native.SetDeviceGammaRamp(dc, ramp)) return false;
                var check = new ushort[768];
                if (!Native.GetDeviceGammaRamp(dc, check)) return true;   // 回读不可用时视为成功
                return Same(check, ramp, 800);
            }
            catch { return false; }
            finally { Native.ReleaseDC(IntPtr.Zero, dc); }
        }

        public static bool ApplyRaw(ushort[] ramp)
        {
            IntPtr dc = Native.GetDC(IntPtr.Zero);
            try { return Native.SetDeviceGammaRamp(dc, ramp); }
            catch { return false; }
            finally { Native.ReleaseDC(IntPtr.Zero, dc); }
        }

        // 平滑过渡，避免切档时整屏“闪一下”
        public static bool ApplySmooth(ushort[] target, int ms)
        {
            ushort[] start = Read();
            if (start == null) return Apply(target);
            int steps = Math.Max(2, Math.Min(20, ms / 18));
            for (int s = 1; s <= steps; s++)
            {
                var cur = new ushort[768];
                for (int i = 0; i < 768; i++)
                    cur[i] = (ushort)(start[i] + (long)(target[i] - start[i]) * s / steps);
                ApplyRaw(cur);
                System.Threading.Thread.Sleep(16);
            }
            return Apply(target);
        }

        public static bool Same(ushort[] a, ushort[] b, int tol)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                int d = a[i] - b[i];
                if (d < 0) d = -d;
                if (d > tol) return false;
            }
            return true;
        }

        public static bool IsIdentity(ushort[] r)
        {
            return Same(r, Modes.Identity(), 300);
        }

        public static int MaxDiff(ushort[] a, ushort[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return 65535;
            int max = 0;
            for (int i = 0; i < a.Length; i++)
            {
                int d = a[i] - b[i];
                if (d < 0) d = -d;
                if (d > max) max = d;
            }
            return max;
        }
    }

    // ---------------- ICC ----------------

    static class Icc
    {
        public const string ProfileDir = @"C:\Windows\System32\spool\drivers\color";
        public static string Device = @"\\.\DISPLAY1";

        public static void InitDevice()
        {
            try
            {
                for (uint i = 0; i < 8; i++)
                {
                    var dd = new Native.DISPLAY_DEVICE();
                    dd.cb = Marshal.SizeOf(typeof(Native.DISPLAY_DEVICE));
                    if (!Native.EnumDisplayDevicesW(null, i, ref dd, 0)) break;
                    if ((dd.StateFlags & 1) != 0) { Device = dd.DeviceName; return; }
                }
            }
            catch { }
        }

        public static string Current()
        {
            IntPtr dc = Native.GetDC(IntPtr.Zero);
            try
            {
                uint size = 0;
                Native.GetICMProfileW(dc, ref size, null);
                if (size == 0) return "";
                var sb = new StringBuilder((int)size + 2);
                if (!Native.GetICMProfileW(dc, ref size, sb)) return "";
                return sb.ToString();
            }
            catch { return ""; }
            finally { Native.ReleaseDC(IntPtr.Zero, dc); }
        }

        public static string CurrentName()
        {
            string p = Current();
            return string.IsNullOrEmpty(p) ? Lang.T("（无）", "(none)") : Path.GetFileName(p);
        }

        public static List<string> List()
        {
            var list = new List<string>();
            try
            {
                foreach (string f in Directory.GetFiles(ProfileDir, "*.icm"))
                    list.Add(Path.GetFileName(f));
                foreach (string f in Directory.GetFiles(ProfileDir, "*.icc"))
                    list.Add(Path.GetFileName(f));
            }
            catch { }
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        // 可一键应用的显示 ICC：%APPDATA%\FoxColor\icc + 华硕 GameVisual 目录
        public static List<KeyValuePair<string, string>> ScanProfiles()
        {
            var list = new List<KeyValuePair<string, string>>();
            var dirs = new List<string>();
            try { dirs.Add(Path.Combine(Paths.DataDir(), "icc")); } catch { }
            dirs.Add(@"C:\ProgramData\ASUS\GameVisual");
            dirs.Add(@"C:\ProgramData\ASUS\ASUSDisplay");
            for (int i = 0; i < dirs.Count; i++)
            {
                try
                {
                    if (!Directory.Exists(dirs[i])) continue;
                    foreach (string f in Directory.GetFiles(dirs[i]))
                    {
                        string ext = Path.GetExtension(f).ToLowerInvariant();
                        if (ext != ".icm" && ext != ".icc") continue;
                        list.Add(new KeyValuePair<string, string>(Path.GetFileNameWithoutExtension(f), f));
                    }
                }
                catch { }
            }
            return list;
        }

        public static string MonitorId = "";
        static byte[] _monitorEdid;
        const string AssocRoot = @"Software\Microsoft\Windows NT\CurrentVersion\ICM\ProfileAssociations\Display\{4d36e96e-e325-11ce-bfc1-08002be10318}";

        // 当前活动显示器在 Enum 里的实例名（如 5&33c114f2&b&UID4355）
        static string ActiveEnumInstance()
        {
            try
            {
                for (uint i = 0; i < 8; i++)
                {
                    var dd = new Native.DISPLAY_DEVICE();
                    dd.cb = Marshal.SizeOf(typeof(Native.DISPLAY_DEVICE));
                    if (!Native.EnumDisplayDevicesW(null, i, ref dd, 0)) break;
                    if ((dd.StateFlags & 1) == 0) continue;
                    var mon = new Native.DISPLAY_DEVICE();
                    mon.cb = Marshal.SizeOf(typeof(Native.DISPLAY_DEVICE));
                    if (!Native.EnumDisplayDevicesW(dd.DeviceName, 0, ref mon, 0)) continue;
                    string id = mon.DeviceID;
                    if (string.IsNullOrEmpty(id)) continue;
                    string[] parts = id.Split('#');
                    if (parts.Length >= 3) return parts[2];
                }
            }
            catch { }
            return null;
        }

        // 找到当前显示器的设备实例号（0000/0001/...），用于写 per-user 关联
        static string _cachedInst;
        public static void InvalidateInstance() { _cachedInst = null; }

        public static string FindDisplayInstance()
        {
            if (!string.IsNullOrEmpty(_cachedInst)) return _cachedInst;
            string r = FindDisplayInstanceCore();
            if (!string.IsNullOrEmpty(r)) _cachedInst = r;
            return r;
        }

        static string FindDisplayInstanceCore()
        {
            if (string.IsNullOrEmpty(MonitorId) || _monitorEdid == null)
            {
                try
                {
                    var p = PanelInfo.Load();
                    if (string.IsNullOrEmpty(MonitorId)) MonitorId = p.Manufacturer + p.ProductCode.ToString("X4");
                    _monitorEdid = p.EdidBytes;
                }
                catch { }
            }
            if (string.IsNullOrEmpty(MonitorId)) return null;

            // 0) 按 EDID 精确匹配 Enum 实例（多显示器时 UID0/UID4355 不会串号）
            if (_monitorEdid != null)
            {
                try
                {
                    using (var dev = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\DISPLAY\" + MonitorId))
                    {
                        if (dev != null)
                        {
                            foreach (string inst in dev.GetSubKeyNames())
                            {
                                try
                                {
                                    byte[] e = null;
                                    using (var ik = dev.OpenSubKey(inst + @"\Device Parameters"))
                                        e = ik == null ? null : ik.GetValue("EDID") as byte[];
                                    if (e == null || e.Length != _monitorEdid.Length) continue;
                                    bool same = true;
                                    for (int i = 0; i < e.Length; i++)
                                        if (e[i] != _monitorEdid[i]) { same = false; break; }
                                    if (!same) continue;
                                    using (var k = dev.OpenSubKey(inst))
                                    {
                                        string drv = k == null ? null : k.GetValue("Driver") as string;
                                        if (string.IsNullOrEmpty(drv)) continue;
                                        int bs = drv.LastIndexOf('\\');
                                        if (bs >= 0 && bs + 1 < drv.Length) return drv.Substring(bs + 1);
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                }
                catch { }
            }

            // 0) 最可靠：Enum\DISPLAY\<id>\<inst> 的 Driver 值指向类实例（如 \0004）
            try
            {
                // 先按当前活动显示器的实例名精确定位，避免多显示器实例（UID0/UID4355）串号
                string activeInst = ActiveEnumInstance();
                if (!string.IsNullOrEmpty(activeInst))
                {
                    try
                    {
                        using (var k = Registry.LocalMachine.OpenSubKey(
                            @"SYSTEM\CurrentControlSet\Enum\DISPLAY\" + MonitorId + "\\" + activeInst))
                        {
                            string drv = k == null ? null : k.GetValue("Driver") as string;
                            if (!string.IsNullOrEmpty(drv))
                            {
                                int bs0 = drv.LastIndexOf('\\');
                                if (bs0 >= 0 && bs0 + 1 < drv.Length) return drv.Substring(bs0 + 1);
                            }
                        }
                    }
                    catch { }
                }
                using (var dev = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\DISPLAY\" + MonitorId))
                {
                    if (dev != null)
                    {
                        foreach (string inst in dev.GetSubKeyNames())
                        {
                            try
                            {
                                using (var k = dev.OpenSubKey(inst))
                                {
                                    string drv = k == null ? null : k.GetValue("Driver") as string;
                                    if (string.IsNullOrEmpty(drv)) continue;
                                    int bs = drv.LastIndexOf('\\');
                                    if (bs >= 0 && bs + 1 < drv.Length) return drv.Substring(bs + 1);
                                }
                            }
                            catch { }
                        }
                    }
                }
            }
            catch { }

            // 1) 优先按显示器型号匹配类实例
            try
            {
                using (var cls = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Control\Class\{4d36e96e-e325-11ce-bfc1-08002be10318}"))
                {
                    if (cls != null)
                    {
                        foreach (string sub in cls.GetSubKeyNames())
                        {
                            if (sub.Length != 4) continue;   // 跳过 Properties 等受保护子键
                            try
                            {
                                using (var k = cls.OpenSubKey(sub))
                                {
                                    if (k == null) continue;
                                    string match = k.GetValue("MatchingDeviceId") as string;
                                    if (match != null && match.IndexOf(MonitorId, StringComparison.OrdinalIgnoreCase) >= 0)
                                        return sub;
                                }
                            }
                            catch { }
                        }
                    }
                }
            }
            catch { }

            // 2) 回退：按“当前生效的 ICC 名字”匹配 per-user 关联实例
            try
            {
                string cur = CurrentName();
                if (string.IsNullOrEmpty(cur) || cur == "（无）" || cur == "(none)") return null;
                using (var root = Registry.CurrentUser.OpenSubKey(AssocRoot))
                {
                    if (root == null) return null;
                    foreach (string sub in root.GetSubKeyNames())
                    {
                        using (var k = root.OpenSubKey(sub))
                        {
                            if (k == null) continue;
                            var arr = k.GetValue("ICMProfile") as string[];
                            if (arr == null) continue;
                            for (int i = 0; i < arr.Length; i++)
                            {
                                if (string.IsNullOrEmpty(arr[i])) continue;
                                if (string.Equals(Path.GetFileName(arr[i]), cur, StringComparison.OrdinalIgnoreCase))
                                    return sub;
                            }
                        }
                    }
                }
            }
            catch { }

            // 3) 从显示器的 Enum 键读 Driver="{4d36e96e-...}\0004"
            try
            {
                string baseKey = @"SYSTEM\CurrentControlSet\Enum\DISPLAY\" + MonitorId;
                using (var dev = Registry.LocalMachine.OpenSubKey(baseKey))
                {
                    if (dev != null)
                    {
                        foreach (string inst in dev.GetSubKeyNames())
                        {
                            try
                            {
                                using (var k = dev.OpenSubKey(inst))
                                {
                                    string drv = k == null ? null : k.GetValue("Driver") as string;
                                    if (string.IsNullOrEmpty(drv)) continue;
                                    int bs = drv.LastIndexOf('\\');
                                    if (bs >= 0 && bs + 1 < drv.Length) return drv.Substring(bs + 1);
                                }
                            }
                            catch { }
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        public static string DebugInfo()
        {
            string act = ActiveEnumInstance();
            string chosen = FindDisplayInstance();
            return "mon=" + MonitorId + " edidLen=" + (_monitorEdid == null ? 0 : _monitorEdid.Length)
                + " active=" + (act == null ? "null" : act) + " chosen=" + (chosen == null ? "null" : chosen);
        }

        // 直接改 HKCU 的 per-user 关联 + 广播，实测可立即切换显示默认配置
        public static bool SetDefaultProfile(string profileName, out string detail)
        {
            detail = "";
            string inst = FindDisplayInstance();
            if (inst == null) { detail = "未找到显示实例（" + MonitorId + "）"; return false; }
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(AssocRoot + "\\" + inst))
                {
                    if (k == null) { detail = "无法打开关联键"; return false; }
                    k.SetValue("UsePerUserProfiles", 1, RegistryValueKind.DWord);
                    k.SetValue("ICMProfile", new string[] { profileName }, RegistryValueKind.MultiString);
                }
                IntPtr result;
                Native.SendMessageTimeout(Native.HWND_BROADCAST, Native.WM_SETTINGCHANGE,
                    IntPtr.Zero, "ICM", 2, 20, out result);

                // 先确认注册表写进去了（GDI 的 ICC 缓存可能在本进程里滞后）
                string written = null;
                using (var k = Registry.CurrentUser.OpenSubKey(AssocRoot + "\\" + inst))
                {
                    var arr = k == null ? null : k.GetValue("ICMProfile") as string[];
                    if (arr != null && arr.Length > 0) written = arr[0];
                }
                if (!string.Equals(written, profileName, StringComparison.OrdinalIgnoreCase))
                {
                    detail = "写入校验失败（" + written + "）";
                    return false;
                }
                detail = "已写入 " + profileName + "（异步生效）";
                return true;
            }
            catch (Exception ex)
            {
                detail = ex.GetType().Name + ": " + ex.Message;
                return false;
            }
        }

        // 把外部 ICC 复制进系统 color 目录并按文件名关联（Windows 只认那里的文件名）
        public static bool InstallAndAssociate(string path, out string detail)
        {
            string name = Path.GetFileName(path);
            try
            {
                string dest = Path.Combine(ProfileDir, name);
                byte[] bytes = File.ReadAllBytes(path);
                File.WriteAllBytes(dest, bytes);
                return SetDefaultProfile(name, out detail);
            }
            catch (Exception ex)
            {
                detail = ex.GetType().Name + ": " + ex.Message;
                return SetDefaultProfile(path, out detail);
            }
        }

        public static bool IsClamped()
        {
            try
            {
                using (var root = Registry.CurrentUser.OpenSubKey(AssocRoot))
                {
                    if (root == null) return false;
                    foreach (string sub in root.GetSubKeyNames())
                    {
                        using (var k = root.OpenSubKey(sub))
                        {
                            if (k == null) continue;
                            var arr = k.GetValue("ICMProfile") as string[];
                            if (arr == null) continue;
                            for (int i = 0; i < arr.Length; i++)
                            {
                                string n = arr[i] ?? "";
                                if (n.StartsWith("[SDR]", StringComparison.OrdinalIgnoreCase) ||
                                    n.IndexOf("msovideo", StringComparison.OrdinalIgnoreCase) >= 0)
                                    return true;
                            }
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        // 说明：本机 WCS 关联接口（WcsAssociateColorProfileWithDevice）实测不改变
        // 显示默认配置，且 per-user scope 会阻塞；因此不自动关联，改由 Windows
        // 颜色管理（colorcpl.exe）完成，FoxColor 只负责显示与打开入口。
        public static bool OpenColorManagement(out string detail)
        {
            detail = "";
            try
            {
                Process.Start("colorcpl.exe");
                detail = "已打开 Windows 颜色管理";
                return true;
            }
            catch (Exception ex)
            {
                detail = "打开失败：" + ex.Message;
                return false;
            }
        }
    }

    // ---------------- 开机自启 ----------------

    static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        const string ValueName = "FoxColor";

        static bool ApprovedDisabled()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(ApprovedKey))
                {
                    if (k == null) return false;
                    byte[] b = k.GetValue(ValueName) as byte[];
                    return b != null && b.Length > 0 && b[0] == 2;
                }
            }
            catch { return false; }
        }

        public static bool IsOn()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
                {
                    if (k == null) return false;
                    string v = k.GetValue(ValueName) as string;
                    if (string.IsNullOrEmpty(v)) return false;
                }
                return !ApprovedDisabled();
            }
            catch { return false; }
        }

        public static bool Set(bool on)
        {
            string detail;
            return Set(on, out detail);
        }

        public static bool Set(bool on, out string detail)
        {
            detail = "";
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (k == null) { detail = "无法打开 Run 键"; return false; }
                    if (on)
                        k.SetValue(ValueName, "\"" + Paths.ExePath() + "\" -minimize", RegistryValueKind.String);
                    else
                        k.DeleteValue(ValueName, false);
                }
                if (on)
                {
                    // 清掉任务管理器/设置里“禁用启动”留下的标记
                    using (var ak = Registry.CurrentUser.OpenSubKey(ApprovedKey, true))
                        if (ak != null) ak.DeleteValue(ValueName, false);
                }
                bool now = IsOn();
                detail = "now=" + (now ? "on" : "off");
                return now == on;
            }
            catch (Exception ex)
            {
                detail = ex.GetType().Name + ": " + ex.Message;
                Log.Write("autostart", detail);
                return false;
            }
        }
    }

    // ---------------- 本机配置（clamp 自动启动 / preset） ----------------

    static class Config
    {
        // 每次读文件，保证另一个进程（CLI 或面板）改过之后本进程能看到
        static Dictionary<string, string> Read()
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string p = Path.Combine(Paths.DataDir(), "config.txt");
                if (File.Exists(p))
                {
                    foreach (string line in File.ReadAllLines(p, Encoding.UTF8))
                    {
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        map[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                    }
                }
            }
            catch { }
            return map;
        }

        static void Write(Dictionary<string, string> map)
        {
            try
            {
                Directory.CreateDirectory(Paths.DataDir());
                var sb = new StringBuilder();
                foreach (var kv in map) sb.AppendLine(kv.Key + "=" + kv.Value);
                File.WriteAllText(Path.Combine(Paths.DataDir(), "config.txt"), sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        public static bool ClampAuto
        {
            get { string v; return Read().TryGetValue("clamp_auto", out v) && v == "1"; }
            set { var m = Read(); m["clamp_auto"] = value ? "1" : "0"; Write(m); }
        }

        public static bool UpdateCheck
        {
            get { string v; return !Read().TryGetValue("update_check", out v) || v != "0"; }
            set { var m = Read(); m["update_check"] = value ? "1" : "0"; Write(m); }
        }

        public static string UpdateLast
        {
            get { string v; return Read().TryGetValue("update_last", out v) ? v : ""; }
            set { var m = Read(); m["update_last"] = value ?? ""; Write(m); }
        }

        public static string UpdateSkip
        {
            get { string v; return Read().TryGetValue("update_skip", out v) ? v : ""; }
            set { var m = Read(); m["update_skip"] = value ?? ""; Write(m); }
        }

        public static string WindowPos
        {
            get { string v; return Read().TryGetValue("window_pos", out v) ? v : ""; }
            set { var m = Read(); m["window_pos"] = value ?? ""; Write(m); }
        }

        public static bool Hotkeys
        {
            get { string v; return !Read().TryGetValue("hotkeys", out v) || v != "0"; }
            set { var m = Read(); m["hotkeys"] = value ? "1" : "0"; Write(m); }
        }

        public static string ClampPreset
        {
            get { string v; return Read().TryGetValue("clamp_preset", out v) ? v : ""; }
            set { var m = Read(); m["clamp_preset"] = value ?? ""; Write(m); }
        }

        public static string Language
        {
            get { string v; return Read().TryGetValue("lang", out v) && v == "en" ? "en" : "zh"; }
            set { var m = Read(); m["lang"] = value == "en" ? "en" : "zh"; Write(m); }
        }

        public static string ParFor(string mode)
        {
            string v;
            return Read().TryGetValue("par_" + mode, out v) ? v : "";
        }

        public static void SetPar(string mode, Adj a)
        {
            var m = Read();
            m["par_" + mode] = a.Store();
            Write(m);
        }

        public static void ClearPar(string mode)
        {
            var m = Read();
            m.Remove("par_" + mode);
            Write(m);
        }

        // 跟随模式自动切 msovideo 的 target（sRGB / P3 / Adobe）
        public static bool TargetAuto
        {
            get { string v; return !Read().TryGetValue("target_auto", out v) || v != "0"; }
            set { var m = Read(); m["target_auto"] = value ? "1" : "0"; Write(m); }
        }

        // 钳制引擎：msovideo（外部）/ foxclamp（内置测试）/ off
        public static string Engine
        {
            get { string v; return Read().TryGetValue("clamp_engine", out v) ? v : "foxclamp"; }
            set { var m = Read(); m["clamp_engine"] = value; Write(m); }
        }

        // 隐藏钳制工具的托盘图标（Windows 11 NotifyIconSettings）
        public static bool TrayHidden
        {
            get { string v; return !Read().TryGetValue("tray_hidden", out v) || v != "0"; }
            set { var m = Read(); m["tray_hidden"] = value ? "1" : "0"; Write(m); }
        }

        // 外部 ICC（例如华硕 GameVisual 的 FPS/Racing 配置）；空 = 用 FoxColor 自己的模式和钳制
        public static string IccChoice
        {
            get { string v; return Read().TryGetValue("icc_choice", out v) ? v : ""; }
            set
            {
                var m = Read();
                if (string.IsNullOrEmpty(value)) m.Remove("icc_choice");
                else m["icc_choice"] = value;
                Write(m);
            }
        }
    }

    // ---------------- 驱动/外部钳制工具 ----------------

    static class Clamp
    {
        public static string DriverVersion()
        {
            try
            {
                using (var cls = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                {
                    if (cls == null) return "";
                    foreach (string sub in cls.GetSubKeyNames())
                    {
                        using (var k = cls.OpenSubKey(sub))
                        {
                            if (k == null) continue;
                            string desc = k.GetValue("DriverDesc") as string;
                            string ver = k.GetValue("DriverVersion") as string;
                            if (desc != null && desc.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0 && ver != null)
                                return ver;
                        }
                    }
                }
            }
            catch { }
            return "";
        }

        // 32.0.16.2114 -> 621.14
        public static string NvidiaVersion(string driverVersion)
        {
            if (string.IsNullOrEmpty(driverVersion)) return "";
            var digits = new StringBuilder();
            foreach (char c in driverVersion) if (c >= '0' && c <= '9') digits.Append(c);
            string d = digits.ToString();
            if (d.Length < 5) return "";
            string tail = d.Substring(d.Length - 5);
            return tail.Substring(0, tail.Length - 2) + "." + tail.Substring(tail.Length - 2);
        }

        public static bool DriverUnsupported(string nvVersion)
        {
            double v;
            if (!double.TryParse(nvVersion, System.Globalization.NumberStyles.Float,
                                 System.Globalization.CultureInfo.InvariantCulture, out v)) return false;
            return v > 581.94;
        }

        public static bool DriverWarn(string nvVersion, string toolName)
        {
            if (string.IsNullOrEmpty(toolName)) return false;
            double v;
            if (!double.TryParse(nvVersion, System.Globalization.NumberStyles.Float,
                                 System.Globalization.CultureInfo.InvariantCulture, out v)) return false;
            if (toolName.IndexOf("msovideo", StringComparison.OrdinalIgnoreCase) >= 0)
                return v > 581.94 && v < 595.0;
            return v > 581.94;
        }

        public static string FindTool()
        {
            string[] names = new string[] { "msovideo_srgb.exe", "novideo_srgb.exe" };
            string[] dirs = new string[]
            {
                @"D:\AI\tools\msovideo_srgb",
                @"D:\AI\tools\novideo_srgb",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\msovideo_srgb"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\novideo_srgb"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"msovideo_srgb"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"novideo_srgb"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"msovideo_srgb"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"novideo_srgb"),
            };
            for (int d = 0; d < dirs.Length; d++)
                for (int n = 0; n < names.Length; n++)
                {
                    try
                    {
                        string p = Path.Combine(dirs[d], names[n]);
                        if (File.Exists(p)) return p;
                    }
                    catch { }
                }

            try
            {
                string[] roots = new string[] {
                    @"Software\Microsoft\Windows\CurrentVersion\Uninstall",
                    @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" };
                foreach (string root in roots)
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(root))
                    {
                        if (k == null) continue;
                        foreach (string sub in k.GetSubKeyNames())
                        {
                            using (var e = k.OpenSubKey(sub))
                            {
                                if (e == null) continue;
                                string name = e.GetValue("DisplayName") as string;
                                if (name == null) continue;
                                if (name.IndexOf("novideo", StringComparison.OrdinalIgnoreCase) < 0 &&
                                    name.IndexOf("msovideo", StringComparison.OrdinalIgnoreCase) < 0) continue;
                                string loc = e.GetValue("InstallLocation") as string;
                                if (string.IsNullOrEmpty(loc)) continue;
                                for (int n = 0; n < names.Length; n++)
                                {
                                    string exe = Path.Combine(loc, names[n]);
                                    if (File.Exists(exe)) return exe;
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        public static bool IsRunning()
        {
            try
            {
                string[] procs = new string[] { "msovideo_srgb", "novideo_srgb" };
                for (int i = 0; i < procs.Length; i++)
                {
                    Process[] ps = Process.GetProcessesByName(procs[i]);
                    if (ps != null && ps.Length > 0) return true;
                }
            }
            catch { }
            return false;
        }

        // ---------- msovideo 的 preset（config.xml）----------

        public static string ConfigPath()
        {
            string exe = FindTool();
            return exe == null ? null : Path.Combine(Path.GetDirectoryName(exe), "config.xml");
        }

        public static int ActivePreset()
        {
            try
            {
                string p = ConfigPath();
                if (p == null || !File.Exists(p)) return -1;
                var doc = new XmlDocument();
                doc.Load(p);
                var root = doc.SelectSingleNode("/config");
                if (root == null) return -1;
                var a = root.Attributes["active_preset"];
                int v;
                if (a != null && int.TryParse(a.Value, out v)) return v;
            }
            catch { }
            return -1;
        }

        // target: 0=sRGB 1=Display P3 2=Adobe RGB（和 msovideo 的枚举一致）
        public static int FindPresetIndex(int target)
        {
            try
            {
                string p = ConfigPath();
                if (p == null || !File.Exists(p)) return -1;
                var doc = new XmlDocument();
                doc.Load(p);
                var list = doc.SelectNodes("/config/preset");
                if (list == null) return -1;
                for (int i = 0; i < list.Count; i++)
                {
                    var mon = list[i].SelectSingleNode("monitor") as XmlElement;
                    if (mon == null) continue;
                    int v;
                    if (mon.HasAttribute("target") && int.TryParse(mon.GetAttribute("target"), out v) && v == target)
                        return i;
                }
            }
            catch { }
            return -1;
        }

        public static bool EnsurePresets(out string detail)
        {
            detail = "";
            string p = ConfigPath();
            if (p == null || !File.Exists(p)) { detail = Lang.T("找不到 config.xml", "config.xml not found"); return false; }
            try
            {
                var doc = new XmlDocument();
                doc.Load(p);
                var first = doc.SelectSingleNode("/config/preset") as XmlElement;
                if (first == null) { detail = Lang.T("配置里没有 preset", "no preset in config"); return false; }
                bool changed = false;
                string[] names = { "FoxColor sRGB", "FoxColor P3", "FoxColor Adobe" };
                for (int target = 0; target <= 2; target++)
                {
                    if (FindPresetIndex(target) >= 0) continue;
                    var clone = (XmlElement)first.CloneNode(true);
                    var mon = clone.SelectSingleNode("monitor") as XmlElement;
                    if (mon == null) continue;
                    mon.SetAttribute("target", target.ToString());
                    clone.SetAttribute("name", names[target]);
                    clone.SetAttribute("hotkey_key_modifier", "0");
                    clone.SetAttribute("hotkey_virtual_key", "0");
                    first.ParentNode.AppendChild(clone);
                    changed = true;
                }
                if (changed) doc.Save(p);
                detail = changed ? Lang.T("已补齐 sRGB/P3/Adobe 三个 preset", "created sRGB/P3/Adobe presets") : Lang.T("preset 已齐全", "presets ready");
                return true;
            }
            catch (Exception ex)
            {
                detail = ex.GetType().Name + ": " + ex.Message;
                return false;
            }
        }

        // 把钳制工具的托盘图标设为显示/隐藏（Windows 11 NotifyIconSettings）
        public static bool SetTrayIconHidden(bool hidden, out string detail)
        {
            detail = "";
            try
            {
                string exe = FindTool();
                if (exe == null) { detail = "未安装钳制工具"; return false; }
                string dir = Path.GetDirectoryName(exe);
                using (var root = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings", true))
                {
                    if (root == null) { detail = "没有 NotifyIconSettings"; return false; }
                    foreach (string sub in root.GetSubKeyNames())
                    {
                        try
                        {
                            using (var k = root.OpenSubKey(sub, true))
                            {
                                if (k == null) continue;
                                string p = k.GetValue("ExecutablePath") as string;
                                if (p == null) continue;
                                if (!p.Equals(exe, StringComparison.OrdinalIgnoreCase)) continue;
                                k.SetValue("IsPromoted", hidden ? 0 : 1, RegistryValueKind.DWord);
                                detail = "IsPromoted=" + (hidden ? 0 : 1);
                                return true;
                            }
                        }
                        catch { }
                    }
                }
                detail = "托盘项还没生成（先启动一次钳制工具）";
                return false;
            }
            catch (Exception ex) { detail = ex.GetType().Name + ": " + ex.Message; return false; }
        }

        public static bool Start(string exe, string preset, out string detail)        {
            try
            {
                var psi = new ProcessStartInfo(exe, "-minimize");
                if (!string.IsNullOrEmpty(preset)) psi.Arguments += " -preset=" + preset;
                psi.UseShellExecute = false;
                psi.WorkingDirectory = Path.GetDirectoryName(exe);
                var p = Process.Start(psi);
                detail = "pid=" + (p == null ? "?" : p.Id.ToString()) + " args=" + psi.Arguments;
                Log.Write("clamp", "start " + exe + " " + psi.Arguments);
                return true;
            }
            catch (Exception ex)
            {
                detail = ex.GetType().Name + ": " + ex.Message;
                Log.Write("clamp", "start failed: " + detail);
                return false;
            }
        }

        public static bool Stop(out string detail)
        {
            try
            {
                int killed = 0;
                string[] procs = new string[] { "msovideo_srgb", "novideo_srgb" };
                for (int i = 0; i < procs.Length; i++)
                {
                    foreach (Process p in Process.GetProcessesByName(procs[i]))
                    {
                        try { p.Kill(); killed++; } catch { }
                    }
                }
                detail = "killed=" + killed;
                Log.Write("clamp", "stop " + detail);
                return killed > 0;
            }
            catch (Exception ex)
            {
                detail = ex.GetType().Name + ": " + ex.Message;
                return false;
            }
        }

        public static string StatusLine()
        {
            string exe = FindTool();
            if (exe == null) return Lang.T("钳制工具：未安装", "Clamp tool: not installed");
            return Lang.T("钳制工具：", "Clamp tool: ") + Path.GetFileName(exe)
                + (IsRunning() ? Lang.T("（运行中）", " (running)") : Lang.T("（未运行）", " (stopped)"));
        }

        // 一键开/关真色域钳制：开=重启工具让它重新应用；关=停掉工具并把 ICC 恢复成 sRGB
        public static bool SetEnabled(bool on, out string detail)
        {
            return SetEnabled(on, Config.ClampPreset, out detail);
        }

        public static bool SetEnabled(bool on, string presetArg, out string detail)
        {
            if (on)
            {
                string exe = FindTool();
                if (exe == null) { detail = Lang.T("未安装钳制工具", "clamp tool not installed"); return false; }
                Config.ClampAuto = true;
                string d;
                Stop(out d);
                System.Threading.Thread.Sleep(400);
                string started;
                if (!Start(exe, presetArg, out started))
                {
                    detail = Lang.T("启动失败：", "start failed: ") + started;
                    return false;
                }
                for (int i = 0; i < 20; i++)
                {
                    System.Threading.Thread.Sleep(300);
                    if (Icc.IsClamped()) { detail = Lang.T("钳制已开启", "clamp enabled"); return true; }
                }
                // 兜底：直接关联它生成的 [SDR] 配置
                foreach (string p in Icc.List())
                {
                    if (p.StartsWith("[SDR]", StringComparison.OrdinalIgnoreCase) &&
                        p.IndexOf(Icc.MonitorId, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        string d2;
                        if (Icc.SetDefaultProfile(p, out d2))
                        {
                            detail = Lang.T("钳制已开启（直接关联）", "clamp enabled (direct profile)") + " " + p;
                            return true;
                        }
                    }
                }
                detail = Lang.T("工具已启动，但 ICC 未切换（当前 ", "tool started but ICC unchanged (") + Icc.CurrentName() + ")";
                return false;
            }
            else
            {
                Config.ClampAuto = false;
                string d;
                Stop(out d);
                bool ok = Icc.SetDefaultProfile("sRGB Color Space Profile.icm", out detail);
                return ok;
            }
        }
    }

    // ---------------- FoxClamp：内置钳制（测试版） ----------------

    static class FoxClamp
    {
        [System.Runtime.InteropServices.DllImport("mscms.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        static extern bool InstallColorProfileW(IntPtr machine, string profile);
        [System.Runtime.InteropServices.DllImport("mscms.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        static extern bool UninstallColorProfileW(IntPtr machine, string profile, bool delete);
        // 0=sRGB 1=Display P3 2=AdobeRGB
        public static string ProfileName(int target)
        {
            if (target == 1) return "FoxClamp-DisplayP3.icm";
            if (target == 2) return "FoxClamp-AdobeRGB.icm";
            return "FoxClamp-sRGB.icm";
        }

        static readonly double[] D50 = { 0.3457, 0.3585 };
        static readonly double[] D65 = { 0.3127, 0.3290 };

        // ---------- 3x3 矩阵 ----------
        static double[,] Mul(double[,] a, double[,] b)
        {
            var r = new double[3, 3];
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    double s = 0;
                    for (int k = 0; k < 3; k++) s += a[i, k] * b[k, j];
                    r[i, j] = s;
                }
            return r;
        }

        static double[,] Inv(double[,] m)
        {
            double a = m[0, 0], b = m[0, 1], c = m[0, 2];
            double d = m[1, 0], e = m[1, 1], f = m[1, 2];
            double g = m[2, 0], h = m[2, 1], i = m[2, 2];
            double det = a * (e * i - f * h) - b * (d * i - f * g) + c * (d * h - e * g);
            var r = new double[3, 3];
            r[0, 0] = (e * i - f * h) / det; r[0, 1] = (c * h - b * i) / det; r[0, 2] = (b * f - c * e) / det;
            r[1, 0] = (f * g - d * i) / det; r[1, 1] = (a * i - c * g) / det; r[1, 2] = (c * d - a * f) / det;
            r[2, 0] = (d * h - e * g) / det; r[2, 1] = (b * g - a * h) / det; r[2, 2] = (a * e - b * d) / det;
            return r;
        }

        static double[] XyzOf(double[] xy)
        {
            return new double[] { xy[0] / xy[1], 1.0, (1 - xy[0] - xy[1]) / xy[1] };
        }

        static double[,] RgbToXyz(double[] r, double[] g, double[] b, double[] white)
        {
            var P = new double[3, 3];
            P[0, 0] = r[0] / r[1]; P[0, 1] = g[0] / g[1]; P[0, 2] = b[0] / b[1];
            P[1, 0] = 1; P[1, 1] = 1; P[1, 2] = 1;
            P[2, 0] = (1 - r[0] - r[1]) / r[1]; P[2, 1] = (1 - g[0] - g[1]) / g[1]; P[2, 2] = (1 - b[0] - b[1]) / b[1];
            var W = XyzOf(white);
            var Pi = Inv(P);
            var S = new double[3];
            for (int i = 0; i < 3; i++) S[i] = Pi[i, 0] * W[0] + Pi[i, 1] * W[1] + Pi[i, 2] * W[2];
            var M = new double[3, 3];
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    M[i, j] = P[i, j] * S[j];
            return M;
        }

        static readonly double[,] Bradford = new double[,]
        {
            { 0.8951, 0.2664, -0.1614 },
            { -0.7502, 1.7135, 0.0367 },
            { 0.0389, -0.0685, 1.0296 }
        };

        static double[,] WhiteAdapt(double[] fromXyz, double[] toXyz)
        {
            double[,] Bi = Inv(Bradford);
            double[] sc = new double[3], tc = new double[3];
            for (int i = 0; i < 3; i++)
            {
                sc[i] = Bradford[i, 0] * fromXyz[0] + Bradford[i, 1] * fromXyz[1] + Bradford[i, 2] * fromXyz[2];
                tc[i] = Bradford[i, 0] * toXyz[0] + Bradford[i, 1] * toXyz[1] + Bradford[i, 2] * toXyz[2];
            }
            var D = new double[3, 3];
            D[0, 0] = tc[0] / sc[0]; D[1, 1] = tc[1] / sc[1]; D[2, 2] = tc[2] / sc[2];
            return Mul(Mul(Bi, D), Bradford);
        }

        // ---------- ICC 写入 ----------
        static void U32(byte[] b, int o, uint v)
        {
            b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v;
        }
        static void U16(byte[] b, int o, ushort v) { b[o] = (byte)(v >> 8); b[o + 1] = (byte)v; }
        static void S15(byte[] b, int o, double v)
        {
            int f = (int)Math.Round(v * 65536.0);
            b[o] = (byte)(f >> 24); b[o + 1] = (byte)(f >> 16); b[o + 2] = (byte)(f >> 8); b[o + 3] = (byte)f;
        }
        static void Ascii(byte[] b, int o, string s)
        {
            byte[] a = Encoding.ASCII.GetBytes(s);
            Buffer.BlockCopy(a, 0, b, o, a.Length);
        }

        static byte[] AsciiTag(string type, string text)
        {
            int len = text.Length + 1;
            int size = 12 + len;
            size = (size + 3) / 4 * 4;
            var d = new byte[size];
            Ascii(d, 0, type);
            U32(d, 8, (uint)len);
            Ascii(d, 12, text);
            return d;
        }

        static byte[] XyzTag(double[] xyz)
        {
            var d = new byte[20];
            Ascii(d, 0, "XYZ ");
            S15(d, 8, xyz[0]); S15(d, 12, xyz[1]); S15(d, 16, xyz[2]);
            return d;
        }

        static byte[] CurveTag(double gamma, int n)
        {
            var d = new byte[12 + n * 2];
            Ascii(d, 0, "curv");
            U32(d, 8, (uint)n);
            for (int i = 0; i < n; i++)
            {
                double x = i / (n - 1.0);
                double y = Math.Pow(x, gamma);
                U16(d, 12 + i * 2, (ushort)Math.Round(y * 65535.0));
            }
            return d;
        }

        static byte[] MatrixTag(double[,] m)
        {
            var d = new byte[44];
            Ascii(d, 0, "sf32");
            int o = 8;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++) { S15(d, o, m[i, j]); o += 4; }
            return d;
        }

        static byte[] Mhc2Tag(double[,] m, double peak)
        {
            var d = new byte[132];
            Ascii(d, 0, "MHC2");
            U32(d, 8, 2);                 // LUT 分辨率
            S15(d, 12, 0.0);              // min luminance
            S15(d, 16, peak);             // peak luminance
            U32(d, 20, 36);               // matrix offset
            U32(d, 24, 84);               // lut1
            U32(d, 28, 100);              // lut2
            U32(d, 32, 116);              // lut3
            int o = 36;
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++) { S15(d, o, m[i, j]); o += 4; }
                o += 4;
            }
            for (int k = 0; k < 3; k++)
            {
                int off = 84 + k * 16;
                Ascii(d, off, "sf32");
                S15(d, off + 8, 0.0);
                S15(d, off + 12, 1.0);
            }
            return d;
        }

        static byte[] BuildProfile(int target, PanelInfo panel)
        {
            double[] tr, tg, tb;
            if (target == 1) { tr = new double[] { 0.680, 0.320 }; tg = new double[] { 0.265, 0.690 }; tb = new double[] { 0.150, 0.060 }; }
            else if (target == 2) { tr = new double[] { 0.64, 0.33 }; tg = new double[] { 0.21, 0.71 }; tb = new double[] { 0.15, 0.06 }; }
            else { tr = new double[] { 0.64, 0.33 }; tg = new double[] { 0.30, 0.60 }; tb = new double[] { 0.15, 0.06 }; }

            double[] nr = { panel.EdidRx, panel.EdidRy };
            double[] ng = { panel.EdidGx, panel.EdidGy };
            double[] nb = { panel.EdidBx, panel.EdidBy };
            if (panel.EdidRx <= 0 || panel.EdidGx <= 0 || panel.EdidBx <= 0)
            {
                nr = new double[] { 0.680, 0.320 }; ng = new double[] { 0.265, 0.690 }; nb = new double[] { 0.150, 0.060 };
            }

            double[,] Mt = RgbToXyz(tr, tg, tb, D65);
            double[,] Mn = RgbToXyz(nr, ng, nb, D65);
            double[,] M = Mul(Mt, Inv(Mn));
            double[,] brad = WhiteAdapt(XyzOf(D65), XyzOf(D50));
            double[,] pcs = Mul(brad, Mt);

            double gamma = panel.Gamma > 1.0 ? panel.Gamma : 2.2;
            string desc = "MHC2 for " + ProfileName(target) + " (" + panel.Manufacturer + panel.ProductCode.ToString("X4") + ")";

            var tags = new List<string>();
            var datas = new List<byte[]>();
            tags.Add("desc"); datas.Add(AsciiTag("desc", desc));
            tags.Add("cprt"); datas.Add(AsciiTag("cprt", "No copyright. Generated by FoxColor FoxClamp"));
            tags.Add("chad"); datas.Add(MatrixTag(brad));
            tags.Add("wtpt"); datas.Add(XyzTag(XyzOf(D50)));
            tags.Add("rXYZ"); datas.Add(XyzTag(new double[] { pcs[0, 0], pcs[1, 0], pcs[2, 0] }));
            tags.Add("gXYZ"); datas.Add(XyzTag(new double[] { pcs[0, 1], pcs[1, 1], pcs[2, 1] }));
            tags.Add("bXYZ"); datas.Add(XyzTag(new double[] { pcs[0, 2], pcs[1, 2], pcs[2, 2] }));
            tags.Add("rTRC"); datas.Add(CurveTag(gamma, 4096));
            tags.Add("gTRC"); datas.Add(CurveTag(gamma, 4096));
            tags.Add("bTRC"); datas.Add(CurveTag(gamma, 4096));
            tags.Add("lumi"); datas.Add(XyzTag(new double[] { 0, 80, 0 }));
            tags.Add("MHC2"); datas.Add(Mhc2Tag(M, 80));

            int tableSize = 4 + tags.Count * 12;
            int offset = 128 + tableSize;
            var header = new byte[128];
            header[8] = 0x04; header[9] = 0x30;
            Ascii(header, 12, "mntr"); Ascii(header, 16, "RGB "); Ascii(header, 20, "XYZ ");
            U16(header, 24, 2026); U16(header, 26, 3); U16(header, 28, 1);
            Ascii(header, 36, "acsp"); Ascii(header, 40, "MSFT");
            S15(header, 68, 0.9642); S15(header, 72, 1.0); S15(header, 76, 0.8249);
            Ascii(header, 80, "FoxC");

            var table = new byte[tableSize];
            U32(table, 0, (uint)tags.Count);
            var blocks = new List<byte[]>();
            for (int i = 0; i < tags.Count; i++)
            {
                byte[] d = datas[i];
                int pad = (4 - (d.Length % 4)) % 4;
                if (pad != 0) { var nd = new byte[d.Length + pad]; Buffer.BlockCopy(d, 0, nd, 0, d.Length); d = nd; }
                blocks.Add(d);
                Ascii(table, 4 + i * 12, tags[i]);
                U32(table, 8 + i * 12, (uint)offset);
                U32(table, 12 + i * 12, (uint)d.Length);
                offset += d.Length;
            }

            var profile = new byte[offset];
            U32(header, 0, (uint)offset);
            Buffer.BlockCopy(header, 0, profile, 0, 128);
            Buffer.BlockCopy(table, 0, profile, 128, table.Length);
            int pos = 128 + table.Length;
            for (int i = 0; i < blocks.Count; i++) { Buffer.BlockCopy(blocks[i], 0, profile, pos, blocks[i].Length); pos += blocks[i].Length; }
            return profile;
        }

        public static string GenerateToFile(int target, string path)
        {
            try
            {
                byte[] p = BuildProfile(target, PanelInfo.Load());
                File.WriteAllBytes(path, p);
                return "foxclamp gen target=" + target + " bytes=" + p.Length + " " + path;
            }
            catch (Exception ex) { return "foxclamp FAIL " + ex.GetType().Name + ": " + ex.Message; }
        }

        static PanelInfo _panel;
        static readonly Dictionary<int, byte[]> _profiles = new Dictionary<int, byte[]>();
        static readonly HashSet<int> _installed = new HashSet<int>();
        static readonly object _fileLock = new object();

        static PanelInfo Panel()
        {
            if (_panel == null) _panel = PanelInfo.Load();
            return _panel;
        }

        public static void Invalidate()
        {
            lock (_profiles) { _profiles.Clear(); _installed.Clear(); }
            Icc.InvalidateInstance();
            _panel = null;
        }

        static byte[] ProfileBytes(int target)
        {
            lock (_profiles)
            {
                byte[] b;
                if (!_profiles.TryGetValue(target, out b))
                {
                    b = BuildProfile(target, Panel());
                    _profiles[target] = b;
                }
                return b;
            }
        }

        public static void Prebuild()
        {
            try { for (int t = 0; t < 3; t++) ProfileBytes(t); } catch { }
        }

        static void Install(int target)
        {
            lock (_fileLock)
            {
                byte[] bytes = ProfileBytes(target);
                string name = ProfileName(target);
                string dest = Path.Combine(Icc.ProfileDir, name);
                if (_installed.Contains(target) && File.Exists(dest) && new FileInfo(dest).Length == bytes.Length) return;
                string temp = Path.Combine(Path.GetTempPath(), name);
                try
                {
                    File.WriteAllBytes(temp, bytes);
                    try { UninstallColorProfileW(IntPtr.Zero, name, false); } catch { }
                    try { InstallColorProfileW(IntPtr.Zero, temp); } catch { }
                    try { if (!File.Exists(dest) || new FileInfo(dest).Length != bytes.Length) File.Copy(temp, dest, true); } catch { }
                }
                finally
                {
                    try { File.Delete(temp); } catch { }
                }
                _installed.Add(target);
            }
        }

        // 启动时在后台把三个 profile 都建好、装好，切换时只做关联
        public static void Preinstall()
        {
            try
            {
                for (int t = 0; t < 3; t++)
                {
                    Install(t);
                }
            }
            catch { }
        }

        public static bool Apply(int target, out string detail)
        {
            try
            {
                Install(target);
                return Icc.SetDefaultProfile(ProfileName(target), out detail);
            }
            catch (Exception ex)
            {
                detail = ex.GetType().Name + ": " + ex.Message;
                return false;
            }
        }

        public static bool Disable(out string detail)
        {
            return Icc.SetDefaultProfile("sRGB Color Space Profile.icm", out detail);
        }
    }
    // ---------------- 全局快捷键 ----------------
    class HotkeyWindow : NativeWindow, IDisposable
    {
        public const int WM_HOTKEY = 0x0312;
        const uint MOD_ALT = 1, MOD_CONTROL = 2;

        [DllImport("user32.dll")]
        static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public Action<int> OnHotkey;

        public HotkeyWindow()
        {
            CreateHandle(new CreateParams());
        }

        public bool Register(int index, Keys key)
        {
            return RegisterHotKey(Handle, 1000 + index, MOD_CONTROL | MOD_ALT, (uint)key);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int idx = m.WParam.ToInt32() - 1000;
                if (OnHotkey != null) OnHotkey(idx);
                return;
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            try
            {
                for (int i = 0; i < 12; i++) UnregisterHotKey(Handle, 1000 + i);
                DestroyHandle();
            }
            catch { }
        }
    }

    // ---------------- 更新提示（圆角标签） ----------------
    class UpdateBadgeControl : Control
    {
        bool _hover;

        public UpdateBadgeControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        public void SetBadge(string text)
        {
            Text = text ?? "";
            int w = TextRenderer.MeasureText(Text, Font).Width + (int)(Height * 0.95);
            if (w < Height * 2) w = (int)(Height * 2);
            Width = w;
        }

        static GraphicsPath Rounded(Rectangle r, int rad)
        {
            int d = rad * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Rounded(r, Height / 2))
            using (var fill = new SolidBrush(_hover ? Color.FromArgb(255, 234, 210) : Color.FromArgb(255, 245, 233)))
            using (var pen = new Pen(Color.FromArgb(243, 210, 166)))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }
            TextRenderer.DrawText(g, Text, Font, r, Color.FromArgb(180, 83, 9),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    // ---------------- 渐变字标 ----------------
    class WordmarkControl : Control
    {
        static Image _logo;
        static bool _logoTried;

        static Image Logo()
        {
            if (!_logoTried)
            {
                _logoTried = true;
                try
                {
                    using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("foxlogo.png"))
                        if (s != null) _logo = Image.FromStream(s);
                }
                catch { }
            }
            return _logo;
        }

        static Image _word;
        static bool _wordTried;

        static Image Word()
        {
            if (!_wordTried)
            {
                _wordTried = true;
                try
                {
                    using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("foxword.png"))
                        if (s != null) _word = Image.FromStream(s);
                }
                catch { }
            }
            return _word;
        }

        public WordmarkControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            var word = Word();
            if (word != null)
            {
                float wh = Height * 0.94f;
                float ww = wh * word.Width / (float)word.Height;
                g.DrawImage(word, new RectangleF(0f, (Height - wh) / 2f, ww, wh));
                return;
            }

            float textX = 0f;
            float em = Height * 0.68f;
            if (em < 10f) em = 10f;

            FontFamily fam;
            FontStyle style;
            try { fam = new FontFamily("Segoe UI Black"); style = FontStyle.Regular; }
            catch { fam = new FontFamily("Segoe UI"); style = FontStyle.Bold; }

            using (fam)
            using (var path = new GraphicsPath())
            {
                path.AddString("FoxColor", fam, (int)style, em, PointF.Empty, StringFormat.GenericTypographic);
                var b = path.GetBounds();
                using (var m = new Matrix())
                {
                    m.Translate(textX - b.X, (Height - b.Height) / 2f - b.Y);
                    path.Transform(m);
                }

                using (var shadow = new SolidBrush(Color.FromArgb(38, 0, 0, 0)))
                using (var sp = (GraphicsPath)path.Clone())
                {
                    using (var m2 = new Matrix()) { m2.Translate(1.6f, 1.8f); sp.Transform(m2); }
                    g.FillPath(shadow, sp);
                }

                var r = path.GetBounds();
                using (var brush = new LinearGradientBrush(
                    new RectangleF(r.X, r.Y, Math.Max(1f, r.Width), Math.Max(1f, r.Height)),
                    Color.FromArgb(255, 255, 122, 24), Color.FromArgb(255, 108, 60, 233), 0f))
                {
                    brush.InterpolationColors = new ColorBlend
                    {
                        Colors = new[]
                        {
                            Color.FromArgb(255, 255, 122, 24),
                            Color.FromArgb(255, 255, 61, 110),
                            Color.FromArgb(255, 216, 54, 200),
                            Color.FromArgb(255, 108, 60, 233)
                        },
                        Positions = new[] { 0f, 0.34f, 0.68f, 1f }
                    };
                    g.FillPath(brush, path);
                }

                using (var pen = new Pen(Color.FromArgb(26, 255, 255, 255), 1f))
                    g.DrawPath(pen, path);
            }
        }
    }

    // ---------------- 面板磁贴（悬停动画 + 选中态） ----------------

    class TileControl : Control
    {
        public string ModeId = "";
        public string Caption = "";
        public Image Icon;
        public bool Selected;

        float _hover;
        bool _hovering;

        static readonly Color Accent = Color.FromArgb(41, 121, 255);
        static readonly Color BaseBorder = Color.FromArgb(220, 224, 230);
        static readonly Color HoverBg = Color.FromArgb(241, 247, 255);
        static readonly Color SelBg = Color.FromArgb(232, 240, 254);

        public TileControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        // 悬停只切换一次状态，不再跑动画定时器（连续重绘会让界面看着闪）
        public float HoverPreview
        {
            set { _hover = Math.Max(0f, Math.Min(1f, value)); _hovering = value > 0; Invalidate(); }
        }

        void SetHover(bool on)
        {
            if (_hovering == on && Math.Abs(_hover - (on ? 1f : 0f)) < 0.001f) return;
            _hovering = on;
            _hover = on ? 1f : 0f;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { SetHover(true); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { SetHover(false); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.White);

            int lift = (int)Math.Round(_hover * 3);
            var r = new Rectangle(1, 1 - lift, Width - 3, Height - 3);
            const int rad = 10;

            if (_hover > 0.01f)
            {
                int a = (int)(34 * _hover);
                using (var sh = new SolidBrush(Color.FromArgb(a, 90, 110, 150)))
                using (var p = RoundRect(new Rectangle(r.X + 1, r.Y + 3, r.Width, r.Height), rad))
                    g.FillPath(sh, p);
            }

            Color bg = Selected ? SelBg : Blend(Color.White, HoverBg, _hover);
            if (Selected && _hover > 0) bg = Blend(SelBg, HoverBg, _hover * 0.6f);
            using (var p = RoundRect(r, rad))
            using (var b = new SolidBrush(bg))
                g.FillPath(b, p);

            Color bc = Selected ? Accent : Blend(BaseBorder, Color.FromArgb(130, 175, 255), _hover);
            float bw = Selected ? 2f : 1f + _hover * 0.6f;
            using (var p = RoundRect(r, rad))
            using (var pen = new Pen(bc, bw))
                g.DrawPath(pen, p);

            int iconH = 0;
            if (Icon != null)
            {
                iconH = Icon.Height;
                g.DrawImage(Icon, (Width - Icon.Width) / 2, 13 - lift, Icon.Width, Icon.Height);
            }

            var textRect = new Rectangle(4, 13 - lift + iconH + 4, Width - 8,
                Height - (13 - lift + iconH + 4) - 8);
            Color tc = Selected ? Color.FromArgb(24, 60, 140) : Color.FromArgb(40, 46, 60);
            TextRenderer.DrawText(g, Caption, Font, textRect, tc,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        static Color Blend(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            var p = new GraphicsPath();
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // 双缓冲窗口，减少重绘闪烁
    class BufferedForm : Form
    {
        public BufferedForm() { DoubleBuffered = true; }
    }

    // ---------------- 托盘应用 ----------------

    class TrayApp : ApplicationContext
    {
        NotifyIcon _icon;
        ContextMenuStrip _menu;
        System.Windows.Forms.Timer _timer;
        string _mode;
        Adj _adj = new Adj();
        bool _loadingAdj;
        System.Windows.Forms.Timer _adjTimer;
        ushort[] _expected;
        PanelInfo _panel;
        int _reapplies;
        string _lastReapply = "";
        string _lastAction = "启动";
        Form _support;
        string _updateTag = "";
        HotkeyWindow _hotkeys;
        UpdateBadgeControl _updateBadge;
        bool _watchdog = true;
        volatile string _pending;
        DateTime _windowStart = DateTime.Now;
        DateTime _lastClampStart = DateTime.MinValue;
        int _burst;
        int _tick;
        CheckBox _panelClamp;
        volatile string _clampMsg;
        volatile bool _clampBusy;
        static readonly object _clampLock = new object();
        bool _starting = true;
        int _presetIdx = -1;   // 我们最后一次启动钳制工具用的 preset 下标
        bool _exiting;

        bool _testMode;

        public TrayApp(bool minimize, bool testMode = false)
        {
            _testMode = testMode;
            Log.Init();
            _panel = PanelInfo.Load();
            Icc.InitDevice();
            Icc.MonitorId = _panel.Manufacturer + _panel.ProductCode.ToString("X4");
            _mode = LoadState();
            _adj = LoadPar(_mode);

            _icon = new NotifyIcon();
            _icon.Icon = Program.AppIcon(16);
            _icon.Text = "FoxColor";
            _icon.Visible = true;
            _icon.DoubleClick += delegate { ShowPanel(); };
            CheckUpdateSilent();
            SetupHotkeys();

            _menu = new ContextMenuStrip();
            _menu.ShowImageMargin = false;
            _menu.Opening += delegate { BuildMenu(true); };
            _icon.ContextMenuStrip = _menu;
            BuildMenu();
            ApplyMode(_mode, "启动");

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 3000;
            _timer.Tick += OnTick;
            _timer.Start();

            SystemEvents.PowerModeChanged += OnPower;
            SystemEvents.SessionSwitch += OnSession;
            SystemEvents.DisplaySettingsChanged += OnDisplay;

            Log.Write("app", "V" + Program.Version + " 启动 · 面板 " + _panel.Summary() + " · 模式 " + _mode
                + " · 自启 " + (Autostart.IsOn() ? "开" : "关"));

            if (!testMode)
            {
                if (ExternalIccActive) ApplyExternalIcc(Config.IccChoice);
                else if (BuiltInClamp)
                {
                    System.Threading.ThreadPool.QueueUserWorkItem(delegate { FoxClamp.Preinstall(); });
                    if (Config.ClampAuto) BuiltInApplyTarget(_mode);
                }
                else { PrepareTarget(); EnsureClamp(); }   // 按模式准备色域 preset + 钳制工具
            }
            _starting = false;
            if (!testMode) ApplyTrayHidden();
        }

        // 钳制工具守护：没在跑就拉起来（60 秒内不重复尝试，避免崩溃循环）
        void EnsureClamp()
        {
            lock (_clampLock)
            {
                if (ExternalIccActive || BuiltInClamp || _mode == "native") return;
                if (!Config.ClampAuto) return;
                if (Clamp.IsRunning()) return;
                if ((DateTime.Now - _lastClampStart).TotalSeconds < 60) return;
                string exe = Clamp.FindTool();
                if (exe == null) return;
                _lastClampStart = DateTime.Now;
                string preset = DesiredPresetArg();
                if (string.IsNullOrEmpty(preset)) preset = Config.ClampPreset;
                string detail;
                bool ok = Clamp.Start(exe, preset, out detail);
                if (ok)
                {
                    int pi;
                    if (!string.IsNullOrEmpty(preset) && int.TryParse(preset, out pi)) _presetIdx = pi - 1;
                }
                Log.Write("clamp", "auto " + (ok ? "started " : "failed ") + detail);
            }
        }

        string LoadState()
        {
            try
            {
                string p = Path.Combine(Paths.DataDir(), "last.txt");
                if (File.Exists(p))
                {
                    string s = File.ReadAllText(p).Trim();
                    if (s.Length > 0 && Modes.Exists(s)) return s;
                }
            }
            catch { }
            return "srgb";
        }

        void SaveState()
        {
            try
            {
                string dir = Paths.DataDir();
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "last.txt"), _mode);
            }
            catch { }
        }

        string Tip()
        {
            string s = "FoxColor V" + Program.Version + " · " + Modes.Short(_mode);
            if (_panel != null && !string.IsNullOrEmpty(_panel.Model))
                s += " | " + _panel.Manufacturer + " " + _panel.Model;
            if (_panel != null && _panel.CurWidth > 0)
                s += " " + _panel.Resolution() + " " + _panel.CurRefresh + "Hz";
            if (s.Length > 63) s = s.Substring(0, 63);
            return s;
        }

        void BuildMenu()
        {
            BuildMenu(false);
        }

        // force=true 供 Opening 事件使用；其余情况菜单开着就跳过，避免点击过程中被清空
        void BuildMenu(bool force)
        {
            if (_menu == null) return;
            if (!force && _menu.Visible) return;
            _menu.Items.Clear();

            if (_panel != null)
            {
                _menu.Items.Add(InfoItem("FoxColor V" + Program.Version + " · "
                    + Lang.T("面板", "Panel") + " " + _panel.Manufacturer + " " + _panel.Model
                    + " · " + _panel.Resolution() + " " + _panel.CurRefresh + "Hz"));
                if (!string.IsNullOrEmpty(_panel.Gpu))
                    _menu.Items.Add(InfoItem(Lang.T("显卡 ", "GPU ") + _panel.Gpu));
            }
            _menu.Items.Add(InfoItem("ICC " + Icc.CurrentName()));
            var openPanel = new ToolStripMenuItem(Lang.T("打开面板…", "Open panel…"));
            openPanel.Font = new Font(openPanel.Font, FontStyle.Bold);
            openPanel.Click += delegate { ShowPanel(); };
            _menu.Items.Add(openPanel);
            _menu.Items.Add(new ToolStripSeparator());

            for (int i = 0; i < Modes.All.Length; i++)
            {
                ModeDef m = Modes.All[i];
                if (m.Id == "default") continue;
                var item = new ToolStripMenuItem(m.Label);
                item.Tag = m.Id;
                item.Checked = (_mode == m.Id);
                string id = m.Id;
                item.Click += delegate
                {
                    _mode = id;
                    ApplyMode(id, "手动");
                    SaveState();
                    BuildMenu();
                };
                _menu.Items.Add(item);
            }

            var reset = new ToolStripMenuItem(Lang.T("恢复默认（清 LUT）", "Reset (clear LUT)"));
            reset.Checked = (_mode == "default");
            reset.Click += delegate
            {
                _mode = "default";
                ApplyMode("default", "手动");
                SaveState();
                BuildMenu();
            };
            _menu.Items.Add(reset);

            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(BuildIccMenu());
            _menu.Items.Add(BuildClampMenu());
            _menu.Items.Add(new ToolStripSeparator());

            var auto = new ToolStripMenuItem(Lang.T("开机自启（登录时）", "Start at login"));
            auto.Checked = Autostart.IsOn();
            auto.Click += delegate
            {
                bool target = !Autostart.IsOn();
                bool ok = Autostart.Set(target);
                _lastAction = ok ? Lang.T("自启 ", "Autostart ") + (target ? Lang.T("开", "on") : Lang.T("关", "off"))
                                 : Lang.T("自启设置失败", "Autostart failed");
                Log.Write("autostart", _lastAction);
                BuildMenu();
            };
            _menu.Items.Add(auto);

            _menu.Items.Add(BuildLangMenu());

            var reapply = new ToolStripMenuItem(Lang.T("重刷 LUT", "Reapply LUT"));
            reapply.Click += delegate { ApplyMode(_mode, "手动"); BuildMenu(); };
            _menu.Items.Add(reapply);

            if (_reapplies > 0 || _lastReapply.Length > 0)
                _menu.Items.Add(InfoItem(Lang.T("已重刷 ", "Reapplied ") + _reapplies
                    + Lang.T(" 次 · ", " times · ") + _lastReapply));

            _menu.Items.Add(new ToolStripSeparator());
            var guide = new ToolStripMenuItem(Lang.T("模式说明", "Mode guide"));
            guide.Click += delegate { ShowModeGuide(); };
            _menu.Items.Add(guide);
            var about = new ToolStripMenuItem(Lang.T("关于 FoxColor", "About FoxColor"));
            about.Click += delegate { ShowAbout(); };
            _menu.Items.Add(about);

            var exit = new ToolStripMenuItem(Lang.T("退出", "Exit"));
            exit.Click += delegate { ExitApp(); };
            _menu.Items.Add(exit);

            _icon.Text = Tip();
        }

        ToolStripMenuItem BuildLangMenu()
        {
            var root = new ToolStripMenuItem(Lang.T("语言 / Language", "Language / 语言"));
            var zh = new ToolStripMenuItem("中文");
            zh.Checked = !Lang.En;
            zh.Click += delegate { SetLanguage("zh"); };
            var en = new ToolStripMenuItem("English");
            en.Checked = Lang.En;
            en.Click += delegate { SetLanguage("en"); };
            root.DropDownItems.Add(zh);
            root.DropDownItems.Add(en);
            return root;
        }

        void SetLanguage(string code)
        {
            Config.Language = code;
            Lang.Current = code;
            Log.Write("lang", code);
            _icon.Text = Tip();
            BuildMenu();
        }

        // ---------------- 面板窗口 ----------------

        Form _panelForm;
        List<TileControl> _panelTiles;

        float _uiScale = 1f;

        int S(int v) { return (int)Math.Round(v * _uiScale); }

        TrackBar _tbB, _tbC, _tbG, _tbR, _tbGG, _tbBB, _tbT;
        Label _lbB, _lbC, _lbG, _lbR, _lbGG, _lbBB, _lbT;
        ToolStripMenuItem _menuMode;
        Panel _adjPanel;
        Label _adjTitle;
        Label _hintLabel;

        void ShowPanel()
        {
            if (_panelForm != null && !_panelForm.IsDisposed) { _panelForm.Activate(); return; }

            var f = new BufferedForm();
            _panelForm = f;
            f.Text = "FoxColor V" + Program.Version;
            f.Icon = Program.AppIcon(32);
            f.StartPosition = FormStartPosition.CenterScreen;
            f.FormBorderStyle = FormBorderStyle.FixedSingle;
            f.MaximizeBox = false;
            f.BackColor = Color.White;
            try
            {
                using (var g = Graphics.FromHwnd(IntPtr.Zero))
                    _uiScale = Math.Max(1f, g.DpiX / 96f);
            }
            catch { _uiScale = 1f; }

            f.ClientSize = new Size(S(780), S(480));
            try { f.Font = new Font("Microsoft YaHei UI", 9F); } catch { }

            var body = new Panel();
            body.Dock = DockStyle.Fill;
            body.BackColor = Color.White;
            f.Controls.Add(body);

            var menu = new MenuStrip();
            menu.Dock = DockStyle.Top;
            menu.BackColor = Color.White;
            menu.Font = f.Font;
            f.Controls.Add(menu);

            // ---- 菜单栏 ----
            var mMode = new ToolStripMenuItem(Lang.T("模式", "Mode"));
            for (int i = 0; i < Modes.All.Length; i++)
            {
                ModeDef md = Modes.All[i];
                if (md.Id == "default") continue;
                var mi = new ToolStripMenuItem(md.Label);
                mi.Checked = (_mode == md.Id);
                mi.Tag = md.Id;
                string id = md.Id;
                mi.Click += delegate { SelectMode(id); };
                mMode.DropDownItems.Add(mi);
            }
            mMode.DropDownItems.Add(new ToolStripSeparator());
            var mReset = new ToolStripMenuItem(Lang.T("恢复默认（清 LUT）", "Reset (clear LUT)"));
            mReset.Click += delegate { SelectMode("default"); };
            mMode.DropDownItems.Add(mReset);
            menu.Items.Add(mMode);
            _menuMode = mMode;

            var mClamp = new ToolStripMenuItem(Lang.T("钳制", "Clamp"));
            var mcOn = new ToolStripMenuItem(Lang.T("开启（sRGB）", "Enable (sRGB)"));
            mcOn.Enabled = !Icc.IsClamped() && !_clampBusy;
            mcOn.Click += delegate { ToggleClamp(true); };
            mClamp.DropDownItems.Add(mcOn);
            var mcOff = new ToolStripMenuItem(Lang.T("关闭（恢复 sRGB）", "Disable (restore sRGB)"));
            mcOff.Enabled = Icc.IsClamped() && !_clampBusy;
            mcOff.Click += delegate { ToggleClamp(false); };
            mClamp.DropDownItems.Add(mcOff);
            mClamp.DropDownItems.Add(new ToolStripSeparator());
            var mcAuto = new ToolStripMenuItem(Lang.T("随 FoxColor 启动", "Start with FoxColor"));
            mcAuto.Checked = Config.ClampAuto;
            mcAuto.Click += delegate
            {
                Config.ClampAuto = !Config.ClampAuto;
                BuildMenu();
            };
            mClamp.DropDownItems.Add(mcAuto);
            menu.Items.Add(mClamp);

            var mSet = new ToolStripMenuItem(Lang.T("设置", "Settings"));
            var msAuto = new ToolStripMenuItem(Lang.T("开机自启", "Start at login"));
            msAuto.Checked = Autostart.IsOn();
            msAuto.Click += delegate
            {
                Autostart.Set(!Autostart.IsOn());
            };
            mSet.DropDownItems.Add(msAuto);
            var msHot = new ToolStripMenuItem(Lang.T("全局快捷键 Ctrl+Alt+1..9", "Global hotkeys Ctrl+Alt+1..9"));
            msHot.Checked = Config.Hotkeys;
            msHot.Click += delegate { Config.Hotkeys = !Config.Hotkeys; SetupHotkeys(); };
            mSet.DropDownItems.Add(msHot);
            var msLang = new ToolStripMenuItem(Lang.T("语言", "Language"));
            var msZh = new ToolStripMenuItem("中文");
            msZh.Checked = !Lang.En;
            msZh.Click += delegate { SetLanguage("zh"); f.Close(); ShowPanel(); };
            var msEn = new ToolStripMenuItem("English");
            msEn.Checked = Lang.En;
            msEn.Click += delegate { SetLanguage("en"); f.Close(); ShowPanel(); };
            msLang.DropDownItems.Add(msZh);
            msLang.DropDownItems.Add(msEn);
            mSet.DropDownItems.Add(msLang);
            mSet.DropDownItems.Add(new ToolStripSeparator());
            var msRe = new ToolStripMenuItem(Lang.T("重刷 LUT", "Reapply LUT"));
            msRe.Click += delegate { ApplyMode(_mode, "手动"); };
            mSet.DropDownItems.Add(msRe);
            var msCm = new ToolStripMenuItem(Lang.T("颜色管理", "Color management"));
            msCm.Click += delegate
            {
                string d;
                Icc.OpenColorManagement(out d);
                Log.Write("icc", d);
            };
            mSet.DropDownItems.Add(msCm);
            mSet.DropDownItems.Add(new ToolStripSeparator());
            var msTarget = new ToolStripMenuItem(Lang.T("自动切换色域（P3 / Adobe）", "Auto gamut target (P3 / Adobe)"));
            msTarget.Checked = Config.TargetAuto;
            msTarget.Click += delegate
            {
                Config.TargetAuto = !Config.TargetAuto;
                msTarget.Checked = Config.TargetAuto;
                Log.Write("clamp", "target_auto=" + Config.TargetAuto);
                if (Config.TargetAuto) PrepareTarget();
            };
            mSet.DropDownItems.Add(msTarget);
            var msFactory = new ToolStripMenuItem(Lang.T("恢复出厂设置", "Factory reset"));
            msFactory.Click += delegate { ResetFactory(); };
            mSet.DropDownItems.Add(msFactory);
            var msGuide = new ToolStripMenuItem(Lang.T("模式说明", "Mode guide"));
            msGuide.Click += delegate { ShowModeGuide(); };
            mSet.DropDownItems.Add(msGuide);
            var msTray = new ToolStripMenuItem(Lang.T("隐藏钳制工具托盘图标", "Hide clamp tray icon"));
            msTray.Checked = Config.TrayHidden;
            msTray.Click += delegate
            {
                Config.TrayHidden = !Config.TrayHidden;
                msTray.Checked = Config.TrayHidden;
                string d;
                bool ok = Clamp.SetTrayIconHidden(Config.TrayHidden, out d);
                Log.Write("clamp", "tray_hidden=" + Config.TrayHidden + " ok=" + ok + " " + d);
            };
            mSet.DropDownItems.Add(msTray);
            var mEngine = new ToolStripMenuItem(Lang.T("钳制引擎", "Clamp engine"));
            var eMs = new ToolStripMenuItem(Lang.T("msovideo（外部）", "msovideo (external)"));
            eMs.Checked = Config.Engine == "msovideo";
            eMs.Click += delegate { Config.Engine = "msovideo"; ReapplyEngine(); };
            var eFox = new ToolStripMenuItem(Lang.T("FoxClamp（内置）", "FoxClamp (built-in)"));
            eFox.Checked = Config.Engine == "foxclamp";
            eFox.Click += delegate { Config.Engine = "foxclamp"; ReapplyEngine(); };
            var eOff = new ToolStripMenuItem(Lang.T("关闭钳制", "Clamp off"));
            eOff.Checked = Config.Engine == "off";
            eOff.Click += delegate { Config.Engine = "off"; ReapplyEngine(); };
            mEngine.DropDownItems.Add(eMs);
            mEngine.DropDownItems.Add(eFox);
            mEngine.DropDownItems.Add(eOff);
            mSet.DropDownItems.Add(mEngine);
            mSet.DropDownItems.Add(new ToolStripSeparator());

            var mIcc = new ToolStripMenuItem(Lang.T("颜色配置（ICC）", "Color profile (ICC)"));
            var iccAuto = new ToolStripMenuItem(Lang.T("FoxColor（模式 + 钳制）", "FoxColor (modes + clamp)"));
            iccAuto.Checked = !ExternalIccActive;
            iccAuto.Click += delegate { ClearExternalIcc(); f.Close(); ShowPanel(); };
            mIcc.DropDownItems.Add(iccAuto);
            mIcc.DropDownItems.Add(new ToolStripSeparator());
            var found = Icc.ScanProfiles();
            for (int i = 0; i < found.Count; i++)
            {
                string nm = found[i].Key;
                string fp = found[i].Value;
                var mi = new ToolStripMenuItem(nm);
                mi.Checked = string.Equals(Config.IccChoice, fp, StringComparison.OrdinalIgnoreCase);
                mi.Click += delegate { ApplyExternalIcc(fp); f.Close(); ShowPanel(); };
                mIcc.DropDownItems.Add(mi);
            }
            if (found.Count == 0)
            {
                var none = new ToolStripMenuItem(Lang.T("（把 .icm 放进 icc 文件夹）", "(put .icm into the icc folder)"));
                none.Enabled = false;
                mIcc.DropDownItems.Add(none);
            }
            var openIcc = new ToolStripMenuItem(Lang.T("打开 ICC 文件夹", "Open ICC folder"));
            openIcc.Click += delegate
            {
                try
                {
                    string d = Path.Combine(Paths.DataDir(), "icc");
                    Directory.CreateDirectory(d);
                    Process.Start("explorer.exe", d);
                }
                catch { }
            };
            mIcc.DropDownItems.Add(openIcc);
            mSet.DropDownItems.Add(mIcc);
            menu.Items.Add(mSet);

            var mHelp = new ToolStripMenuItem(Lang.T("帮助", "Help"));
            var mUpdate = new ToolStripMenuItem(_updateTag == ""
                ? Lang.T("检查更新", "Check for updates")
                : Lang.T("检查更新（发现 V" + _updateTag + "）", "Check for updates (V" + _updateTag + " found)"));
            mUpdate.Click += delegate { CheckUpdateUI(true); };
            mHelp.DropDownItems.Add(mUpdate);
            if (_updateTag != "")
            {
                var mSkip = new ToolStripMenuItem(Lang.T("跳过此版本 V" + _updateTag, "Skip this version (V" + _updateTag + ")"));
                mSkip.Click += delegate { Config.UpdateSkip = _updateTag; _updateTag = ""; RefreshUpdateBadge(); };
                mHelp.DropDownItems.Add(mSkip);
            }
            var mSupport = new ToolStripMenuItem(Lang.T("支持开发者", "Support FoxColor"));
            mSupport.Click += delegate { ShowSupport(); };
            mHelp.DropDownItems.Add(mSupport);
            mHelp.DropDownItems.Add(new ToolStripSeparator());
            var mAbout = new ToolStripMenuItem(Lang.T("关于 FoxColor", "About FoxColor"));
            mAbout.Click += delegate { ShowAbout(); };
            mHelp.DropDownItems.Add(mAbout);
            menu.Items.Add(mHelp);

            // ---- 标题（渐变字标）----
            var title = new WordmarkControl();
            title.SetBounds(S(18), S(2), S(360), S(42));
            body.Controls.Add(title);

            var ver = new Label();
            ver.Text = "V" + Program.Version;
            ver.ForeColor = Color.Gray;
            ver.SetBounds(S(20), S(42), S(62), S(18));
            body.Controls.Add(ver);

            string sub = (_panel == null) ? "" : (_panel.Manufacturer + " " + _panel.Model + "   "
                + _panel.Resolution() + " " + _panel.CurRefresh + "Hz");
            var info = new Label();
            info.Text = sub + "     ICC: " + Icc.CurrentName();
            info.ForeColor = Color.FromArgb(90, 96, 106);
            info.SetBounds(S(84), S(42), S(690), S(18));
            body.Controls.Add(info);

            _updateBadge = new UpdateBadgeControl();
            _updateBadge.Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 9F, FontStyle.Bold);
            _updateBadge.SetBounds(S(560), S(10), S(180), S(26));
            _updateBadge.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _updateBadge.Visible = false;
            _updateBadge.Click += delegate { CheckUpdateUI(true); };
            body.Controls.Add(_updateBadge);
            RefreshUpdateBadge();

            // ---- 磁贴 ----
            _panelTiles = new List<TileControl>();
            int tileW = S(76), tileH = S(110), gap = S(5), x0 = S(20);
            for (int i = 0; i < Modes.All.Length; i++)
            {
                ModeDef m = Modes.All[i];
                if (m.Id == "default") continue;
                int idx = _panelTiles.Count;
                var t = new TileControl();
                t.ModeId = m.Id;
                t.Caption = m.Label;
                t.Icon = Glyph(m.Id, S(36));
                t.Font = new Font(f.Font.FontFamily, 8.5F);
                t.SetBounds(x0 + idx * (tileW + gap), S(68), tileW, tileH);
                string id = m.Id;
                t.Click += delegate { SelectMode(id); };
                body.Controls.Add(t);
                _panelTiles.Add(t);
            }

            // ---- 按钮行 ----
            int by = S(190);
            var adjBtn = PanelButton(Lang.T("自定义调色", "Custom tuning"), S(20), by, S(120));
            adjBtn.Click += delegate
            {
                bool show = !(_adjPanel != null && _adjPanel.Visible);
                if (_adjPanel != null) _adjPanel.Visible = show;
                f.ClientSize = new Size(S(780), show ? S(480) : S(294));
                if (_hintLabel != null) _hintLabel.Top = show ? S(424) : S(232);
            };
            body.Controls.Add(adjBtn);

            var best = PanelButton(Lang.T("恢复最佳设置", "Restore best"), S(150), by, S(150));
            best.Click += delegate { RestoreBest(); };
            body.Controls.Add(best);

            var reapply = PanelButton(Lang.T("重刷 LUT", "Reapply LUT"), S(310), by, S(110));
            reapply.Click += delegate { ApplyMode(_mode, "手动"); };
            body.Controls.Add(reapply);

            var cm = PanelButton(Lang.T("颜色管理", "Color management"), S(430), by, S(130));
            cm.Click += delegate
            {
                string d;
                Icc.OpenColorManagement(out d);
                Log.Write("icc", d);
            };
            body.Controls.Add(cm);

            // ---- 自定义调色面板 ----
            _adjPanel = new Panel();
            _adjPanel.BackColor = Color.FromArgb(248, 250, 253);
            _adjPanel.SetBounds(S(20), S(232), S(740), S(186));
            _adjPanel.Visible = true;
            body.Controls.Add(_adjPanel);

            _adjTitle = new Label();
            _adjTitle.Font = new Font(f.Font.FontFamily, 10F, FontStyle.Bold);
            _adjTitle.ForeColor = Color.FromArgb(41, 121, 255);
            _adjTitle.SetBounds(S(10), S(4), S(500), S(22));
            _adjPanel.Controls.Add(_adjTitle);

            _tbB = MakeSlider(_adjPanel, Lang.T("亮度", "Brightness"), 10, 30, _adj.B, 50, 150, "", out _lbB,
                delegate(int v) { _adj.B = v; });
            _tbC = MakeSlider(_adjPanel, Lang.T("对比", "Contrast"), 10, 66, _adj.C, 50, 150, "", out _lbC,
                delegate(int v) { _adj.C = v; });
            _tbG = MakeSlider(_adjPanel, Lang.T("伽玛", "Gamma"), 10, 102, _adj.G, 70, 130, "", out _lbG,
                delegate(int v) { _adj.G = v; });
            _tbR = MakeSlider(_adjPanel, Lang.T("红色", "Red"), 10, 138, _adj.R, 80, 120, "", out _lbR,
                delegate(int v) { _adj.R = v; });

            _tbGG = MakeSlider(_adjPanel, Lang.T("绿色", "Green"), 390, 30, _adj.GG, 80, 120, "", out _lbGG,
                delegate(int v) { _adj.GG = v; });
            _tbBB = MakeSlider(_adjPanel, Lang.T("蓝色", "Blue"), 390, 66, _adj.BB, 80, 120, "", out _lbBB,
                delegate(int v) { _adj.BB = v; });
            _tbT = MakeSlider(_adjPanel, Lang.T("色温", "Temp"), 390, 102, _adj.T, 4000, 10000, "K", out _lbT,
                delegate(int v) { _adj.T = v; });

            var adjReset = PanelButton(Lang.T("恢复本模式默认", "Reset this mode"), S(390), S(146), S(160));
            adjReset.Click += delegate
            {
                _adj = Adj.Defaults(Modes.Get(_mode));
                LoadAdjSliders();
                ApplyAdj();
            };
            _adjPanel.Controls.Add(adjReset);

            // ---- 底部提示 ----
            _hintLabel = new Label();
            _hintLabel.Text = Lang.T("钳制工具不用动它的设置；这里开/关即可。LUT 只管 gamma/色温，切色域要靠钳制。",
                "No need to touch the clamp tool; toggle it here. LUT handles gamma/white point only.");
            _hintLabel.ForeColor = Color.Gray;
            _hintLabel.SetBounds(S(20), S(424), S(740), S(20));
            body.Controls.Add(_hintLabel);
            UpdateHint();

            f.FormClosed += delegate
            {
                try { Config.WindowPos = f.Location.X + "," + f.Location.Y; } catch { }
                _panelForm = null;
                _panelTiles = null;
                _panelClamp = null;
                _adjPanel = null;
                _adjTitle = null;
                _hintLabel = null;
                _tbB = _tbC = _tbG = _tbR = _tbGG = _tbBB = _tbT = null;
            };
            UpdateTiles();
            LoadAdjSliders();
            string wp = Config.WindowPos;
            if (!string.IsNullOrEmpty(wp))
            {
                var wparts = wp.Split(',');
                int wx, wy;
                if (wparts.Length == 2 && int.TryParse(wparts[0], out wx) && int.TryParse(wparts[1], out wy))
                {
                    var wr = new Rectangle(wx, wy, f.Width, f.Height);
                    bool vis = false;
                    foreach (Screen sc in Screen.AllScreens)
                        if (sc.WorkingArea.IntersectsWith(wr)) { vis = true; break; }
                    if (vis) { f.StartPosition = FormStartPosition.Manual; f.Location = new Point(wx, wy); }
                }
            }
            f.Show();
            f.Activate();
        }

        TrackBar MakeSlider(Panel parent, string text, int x, int y, int value,
                            int min, int max, string suffix, out Label val, Action<int> onChange)
        {
            var lbl = new Label();
            lbl.Text = text;
            lbl.SetBounds(S(x), S(y + 8), S(56), S(20));
            parent.Controls.Add(lbl);

            var tb = new TrackBar();
            tb.Minimum = min;
            tb.Maximum = max;
            tb.TickStyle = TickStyle.None;
            tb.SmallChange = 1;
            tb.LargeChange = Math.Max(1, (max - min) / 10);
            tb.SetBounds(S(x + 58), S(y), S(220), S(30));
            tb.Value = Math.Max(min, Math.Min(max, value));
            parent.Controls.Add(tb);

            var valueLabel = new Label();
            valueLabel.Text = tb.Value + suffix;
            valueLabel.TextAlign = ContentAlignment.MiddleRight;
            valueLabel.SetBounds(S(x + 280), S(y + 8), S(58), S(20));
            parent.Controls.Add(valueLabel);
            val = valueLabel;

            tb.ValueChanged += delegate
            {
                valueLabel.Text = tb.Value + suffix;
                if (_loadingAdj) return;
                onChange(tb.Value);
                if (_adjTimer == null)
                {
                    _adjTimer = new System.Windows.Forms.Timer();
                    _adjTimer.Interval = 180;
                    _adjTimer.Tick += delegate { _adjTimer.Stop(); ApplyAdj(); };
                }
                _adjTimer.Stop();
                _adjTimer.Start();
            };
            return tb;
        }

        void LoadAdjSliders()
        {
            if (_tbB == null) return;
            if (_adjTitle != null)
                _adjTitle.Text = Modes.Get(_mode).Label + Lang.T(" · 模式设置", " · mode settings");
            _loadingAdj = true;
            _tbB.Value = _adj.B;
            _tbC.Value = _adj.C;
            _tbG.Value = _adj.G;
            _tbR.Value = _adj.R;
            _tbGG.Value = _adj.GG;
            _tbBB.Value = _adj.BB;
            _tbT.Value = _adj.T;
            bool nat = _mode == "native";
            _tbB.Enabled = _tbC.Enabled = _tbG.Enabled = _tbR.Enabled = !nat;
            _tbGG.Enabled = _tbBB.Enabled = _tbT.Enabled = !nat;
            _loadingAdj = false;
        }

        void ApplyAdj()
        {
            if (_loadingAdj) return;
            ushort[] ramp = Modes.BuildRamp(Modes.Get(_mode), _adj);
            Gamma.Apply(ramp);
            _expected = ramp;
            Config.SetPar(_mode, _adj);
            Log.Write("adj", _mode + " " + _adj.Store());
        }

        void RestoreBest()
        {
            Config.IccChoice = "";
            for (int i = 0; i < Modes.All.Length; i++)
                Config.ClearPar(Modes.All[i].Id);
            _mode = "srgb";
            _adj = Adj.Defaults(Modes.Get("srgb"));
            Config.ClampAuto = true;
            ApplyMode("srgb", "手动");
            SaveState();
            LoadAdjSliders();
            UpdateTiles();
            BuildMenu();
            ToggleClamp(true);
            _lastAction = Lang.T("已恢复最佳设置（sRGB + 钳制）", "Restored best settings (sRGB + clamp)");
        }

        Adj LoadPar(string id)
        {
            string s = Config.ParFor(id);
            if (string.IsNullOrEmpty(s)) return Adj.Defaults(Modes.Get(id));
            return Adj.Parse(s);
        }

        bool ExternalIccActive
        {
            get
            {
                string p = Config.IccChoice;
                return !string.IsNullOrEmpty(p) && File.Exists(p);
            }
        }

        // 应用外部 ICC（华硕 GameVisual 等）：停钳制工具、停看门狗、LUT 归恒等
        void ApplyExternalIcc(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            Config.IccChoice = path;
            _watchdog = false;
            _expected = null;
            if (_animTimer != null) { _animTimer.Stop(); _animTimer.Dispose(); _animTimer = null; }
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                lock (_clampLock)
                {
                    string d;
                    Clamp.Stop(out d);
                    _presetIdx = -1;
                }
                string det;
                bool ok = Icc.InstallAndAssociate(path, out det);
                Gamma.Apply(Modes.BuildRamp(Modes.Get("srgb"), Adj.Defaults(Modes.Get("srgb"))));
                Log.Write("icc", "external " + path + " ok=" + ok + " " + det);
            });
        }

        void ClearExternalIcc()
        {
            Config.IccChoice = "";
            ApplyMode(_mode, "手动");
            if (Config.ClampAuto) ToggleClamp(true);
        }

        public string IccCli(string action, string arg)
        {
            action = (action ?? "").Trim().ToLowerInvariant();
            if (action == "status")
                return "icc status choice=" + Config.IccChoice + " exists=" + File.Exists(Config.IccChoice) + " data=" + Paths.DataDir() + " now=" + Icc.CurrentName();
            if (action == "list")
            {
                var sb = new StringBuilder();
                var list = Icc.ScanProfiles();
                for (int i = 0; i < list.Count; i++) sb.Append(list[i].Key + "=" + list[i].Value + "; ");
                sb.Append("current=" + Icc.CurrentName() + " choice=" + (Config.IccChoice.Length == 0 ? "(foxcolor)" : Config.IccChoice));
                return "icc " + sb.ToString();
            }
            if (action == "use" && !string.IsNullOrEmpty(arg))
            {
                if (!File.Exists(arg)) return "icc FAIL 文件不存在 " + arg;
                lock (_clampLock) { string d; Clamp.Stop(out d); _presetIdx = -1; }
                string det;
                bool ok = Icc.InstallAndAssociate(arg, out det);
                Gamma.Apply(Modes.BuildRamp(Modes.Get("srgb"), Adj.Defaults(Modes.Get("srgb"))));
                if (ok) Config.IccChoice = arg;
                _watchdog = false;
                _expected = null;
                return "icc use ok=" + ok + " " + det + " now=" + Icc.CurrentName();
            }
            if (action == "off")
            {
                Config.IccChoice = "";
                string det;
                bool ok = Icc.SetDefaultProfile("sRGB Color Space Profile.icm", out det);
                return "icc off ok=" + ok + " " + det + " now=" + Icc.CurrentName();
            }
            return "usage: --icc list | --icc use <file.icm> | --icc off";
        }

        int DesiredTarget()
        {
            return _mode == "adobe" ? 2 : (_mode == "p3" ? 1 : 0);
        }

        string DesiredPresetArg()
        {
            if (!Config.TargetAuto) return null;
            int idx = Clamp.FindPresetIndex(DesiredTarget());
            return idx >= 0 ? (idx + 1).ToString() : null;
        }

        void ApplyTrayHidden()
        {
            if (!Config.TrayHidden) return;
            string d;
            bool ok = Clamp.SetTrayIconHidden(true, out d);
            Log.Write("clamp", "tray hidden ok=" + ok + " " + d);
        }

        bool BuiltInClamp { get { return Config.Engine == "foxclamp"; } }

        int _clampSeq;

        void BuiltInApplyTarget(string mode)
        {
            if (Config.Engine == "off") return;
            int seq = ++_clampSeq;
            string m = mode;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                if (seq != _clampSeq) return;
                try
                {
                    if (Clamp.IsRunning())
                    {
                        lock (_clampLock)
                        {
                            if (seq != _clampSeq) return;
                            string d0;
                            Clamp.Stop(out d0);
                            _presetIdx = -1;
                            Log.Write("foxclamp", "stop external: " + d0);
                        }
                    }
                    if (seq != _clampSeq) return;
                    if (m == "native")
                    {
                        string d0;
                        FoxClamp.Disable(out d0);
                        Log.Write("foxclamp", "native off " + d0);
                        return;
                    }
                    int target = m == "adobe" ? 2 : (m == "p3" ? 1 : 0);
                    string det;
                    bool ok = FoxClamp.Apply(target, out det);
                    Log.Write("foxclamp", "target=" + target + " ok=" + ok + " " + det);
                    if (!ok)
                    {
                        try
                        {
                            string tool = Clamp.FindTool();
                            if (tool != null)
                            {
                                Config.Engine = "msovideo";
                                _presetIdx = -1;
                                PrepareTarget();
                                EnsureClamp();
                                Log.Write("foxclamp", "fallback to msovideo " + tool);
                                try { _icon.ShowBalloonTip(6000, "FoxColor", Lang.T("内置钳制失败，已自动回退 msovideo", "Built-in clamp failed; switched to msovideo"), ToolTipIcon.Warning); } catch { }
                            }
                            else
                            {
                                try { _icon.ShowBalloonTip(6000, "FoxColor", Lang.T("内置钳制失败：", "Built-in clamp failed: ") + det, ToolTipIcon.Warning); } catch { }
                            }
                        }
                        catch { }
                    }
                }
                catch (Exception ex) { Log.Write("foxclamp", "FAIL " + ex.GetType().Name + ": " + ex.Message); }
            });
        }

        void ReapplyEngine()
        {
            if (BuiltInClamp) BuiltInApplyTarget(_mode);
            else if (Config.Engine == "off")
            {
                string d;
                FoxClamp.Disable(out d);
                lock (_clampLock) { if (Clamp.IsRunning()) Clamp.Stop(out d); }
            }
            else
            {
                ApplyMode(_mode, "手动");
                if (Config.ClampAuto) ToggleClamp(true);
            }
            BuildMenu();
            if (_panelForm != null) { _panelForm.Close(); ShowPanel(); }
        }

        // 原生模式关钳制；其他模式如果钳制本该开着就重新拉起来
        void SyncClampForMode(string mode)
        {
            if (ExternalIccActive) return;
            if (BuiltInClamp)
            {
                if (Config.Engine == "off") return;
                if (mode == "native" || !Config.ClampAuto) { BuiltInApplyTarget("native"); return; }
                BuiltInApplyTarget(mode);
                return;
            }
            if (mode == "native")
            {
                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                {
                    lock (_clampLock)
                    {
                        string d;
                        Clamp.Stop(out d);
                        _presetIdx = -1;
                        string det;
                        Icc.SetDefaultProfile("sRGB Color Space Profile.icm", out det);
                        Log.Write("clamp", "native: " + d + " icc=" + det);
                    }
                });
                return;
            }
            if (Config.ClampAuto && !Clamp.IsRunning() && !_clampBusy) ToggleClamp(true);
        }

        // 切模式后，target 不同就重启钳制工具切 preset（后台，不卡界面）
        void ApplyTargetAsync(string mode)
        {
            if (_starting || ExternalIccActive || BuiltInClamp || _mode == "native" || !Config.TargetAuto || !Icc.IsClamped()) return;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                lock (_clampLock)
                {
                    if (_mode != mode) return;
                    int target = mode == "adobe" ? 2 : (mode == "p3" ? 1 : 0);
                    int idx = Clamp.FindPresetIndex(target);
                    if (idx < 0) return;
                    int cur = _presetIdx >= 0 ? _presetIdx : Clamp.ActivePreset();
                    if (cur == idx) return;
                    string exe = Clamp.FindTool();
                    if (exe == null) return;
                    string d;
                    Clamp.Stop(out d);
                    System.Threading.Thread.Sleep(300);
                    if (Clamp.Start(exe, (idx + 1).ToString(), out d))
                    {
                        _presetIdx = idx;
                        Log.Write("clamp", "target=" + target + " preset=" + (idx + 1) + " mode=" + mode);
                    }
                }
            });
        }

        // 启动时确保 sRGB/P3/Adobe 三个 preset 存在，并按当前模式起工具
        void PrepareTarget()
        {
            lock (_clampLock)
            {
                if (BuiltInClamp) { if (Config.ClampAuto) BuiltInApplyTarget(_mode); return; }
                if (!Config.TargetAuto || !Config.ClampAuto || _mode == "native") return;
                string exe = Clamp.FindTool();
                if (exe == null) return;
                int want = DesiredTarget();
                int idx = Clamp.FindPresetIndex(want);
                if (idx < 0)
                {
                    string d0;
                    Clamp.Stop(out d0);
                    System.Threading.Thread.Sleep(300);
                    string d1;
                    Clamp.EnsurePresets(out d1);
                    idx = Clamp.FindPresetIndex(want);
                    Log.Write("clamp", "presets: " + d1);
                }
                if (idx < 0) return;
                int cur = _presetIdx >= 0 ? _presetIdx : Clamp.ActivePreset();
                if (Clamp.IsRunning() && Icc.IsClamped() && cur == idx) return;
                if (Clamp.IsRunning()) { string d; Clamp.Stop(out d); System.Threading.Thread.Sleep(300); }
                string det;
                if (Clamp.Start(exe, (idx + 1).ToString(), out det))
                {
                    _presetIdx = idx;
                    Log.Write("clamp", "start target=" + want + " preset=" + (idx + 1));
                }
            }
        }

        void ResetFactory()
        {
            for (int i = 0; i < Modes.All.Length; i++) Config.ClearPar(Modes.All[i].Id);
            Config.TargetAuto = true;
            Config.ClampAuto = true;
            _mode = "srgb";
            _adj = Adj.Defaults(Modes.Get("srgb"));
            ApplyMode("srgb", "手动");
            SaveState();
            LoadAdjSliders();
            UpdateTiles();
            UpdateModeMenu();
            BuildMenu();
            ToggleClamp(true);
            _lastAction = Lang.T("已恢复出厂设置（sRGB 钳制 + 默认参数）", "Factory reset (sRGB clamp + defaults)");
            Log.Write("reset", _lastAction);
        }
        Button PanelButton(string text, int x, int y, int w)
        {
            var b = new Button();
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Color.FromArgb(220, 224, 230);
            b.BackColor = Color.White;
            b.SetBounds(x, y, w, 30);
            return b;
        }

        void SelectMode(string id)
        {
            _mode = id;
            _adj = LoadPar(id);
            ApplyMode(id, "手动");
            SaveState();
            BuildMenu();
            LoadAdjSliders();
        }

        void UpdateModeMenu()
        {
            if (_menuMode == null) return;
            foreach (ToolStripItem it in _menuMode.DropDownItems)
            {
                var mi = it as ToolStripMenuItem;
                if (mi == null || mi.Tag == null) continue;
                mi.Checked = ((string)mi.Tag == _mode);
            }
        }

        void UpdateHint()
        {
            if (_hintLabel == null) return;
            if (Hdr.IsEnabled())
            {
                _hintLabel.ForeColor = Color.FromArgb(180, 83, 9);
                _hintLabel.Text = Lang.T(
                    "HDR 已开启：LUT 不生效，请关闭 HDR 再调色",
                    "HDR is on: LUT ignored - turn HDR off to tune.");
                return;
            }
            _hintLabel.ForeColor = Color.Gray;
            if (_mode == "native")
            {
                _hintLabel.Text = Lang.T(
                    "原生：LUT 恒等、色域钳制已关闭，让面板原生色域和白点直出（相当于 True Color 的 Gamer）。",
                    "Native: identity LUT, clamp off - the panel's native gamut and white point pass through (like True Color's Gamer).");
            }
            else if (_mode == "adobe" || _mode == "p3")
            {
                if (Config.TargetAuto)
                    _hintLabel.Text = Lang.T(
                        "已随模式自动切换色域目标（P3 / Adobe）；LUT 只负责亮度/色温，切换时钳制工具会重启一次。",
                        "Gamut target follows the mode automatically (P3 / Adobe); the clamp tool restarts once per switch.");
                else
                    _hintLabel.Text = Lang.T(
                        "该档是色域模式：LUT 改不了色域，需在钳制工具里把 target 切成 AdobeRGB / Display P3，否则和 sRGB 看起来一样。",
                        "This is a gamut mode: a LUT cannot change gamut. Set the clamp target to AdobeRGB / Display P3, otherwise it looks the same as sRGB.");
            }
            else
                _hintLabel.Text = Lang.T(
                    "钳制工具不用动它的设置；这里开/关即可。LUT 只管 gamma/色温，切色域要靠钳制。",
                    "No need to touch the clamp tool; toggle it here. LUT handles gamma/white point only.");
        }

        void UpdateTiles()
        {
            if (_panelTiles == null) return;
            foreach (TileControl t in _panelTiles)
            {
                t.Selected = (t.ModeId == _mode);
                t.Invalidate();
            }
        }

        // 一键开/关钳制（后台执行，完成后由 OnTick 回报并刷新界面）
        void ToggleClamp(bool on)
        {
            if (_clampBusy) return;
            _clampBusy = true;
            if (_panelClamp != null && !_panelClamp.IsDisposed) _panelClamp.Enabled = false;
            if (BuiltInClamp)
            {
                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                {
                    string detail;
                    bool ok;
                    try
                    {
                        if (on)
                        {
                            int t = _mode == "adobe" ? 2 : (_mode == "p3" ? 1 : 0);
                            ok = FoxClamp.Apply(t, out detail);
                        }
                        else ok = FoxClamp.Disable(out detail);
                    }
                    catch (Exception ex) { ok = false; detail = ex.GetType().Name + ": " + ex.Message; }
                    _clampMsg = (ok
                        ? (on ? Lang.T("钳制已开启（FoxClamp）", "clamp enabled (FoxClamp)") : Lang.T("钳制已关闭，ICC 恢复 sRGB", "clamp disabled, ICC restored"))
                        : Lang.T("钳制切换失败：", "clamp toggle failed: "))
                        + " · " + detail;
                });
                return;
            }
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                string detail;
                bool ok;
                try { lock (_clampLock) { ok = Clamp.SetEnabled(on, on ? DesiredPresetArg() : null, out detail); } }
                catch (Exception ex) { ok = false; detail = ex.GetType().Name + ": " + ex.Message; }
                if (ok && on)
                {
                    int pi;
                    string pa = DesiredPresetArg();
                    if (pa != null && int.TryParse(pa, out pi)) _presetIdx = pi - 1;
                    ApplyTrayHidden();
                }
                _clampMsg = (ok
                    ? (on ? Lang.T("钳制已开启", "clamp enabled") : Lang.T("钳制已关闭，ICC 恢复 sRGB", "clamp disabled, ICC restored"))
                    : Lang.T("钳制切换失败：", "clamp toggle failed: "))
                    + " · " + detail;
            });
        }

        static Bitmap Glyph(string id, int size)
        {
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                g.ScaleTransform(size / 40f, size / 40f);
                Color accent = Color.FromArgb(41, 121, 255);
                Color dark = Color.FromArgb(38, 46, 62);
                Color red = Color.FromArgb(230, 57, 70);
                Color green = Color.FromArgb(46, 160, 67);
                Color blue = Color.FromArgb(41, 121, 255);
                using (var pen = new Pen(accent, 2.4f))
                using (var darkPen = new Pen(dark, 2.2f))
                {
                    switch (id)
                    {
                        case "game":
                            g.DrawEllipse(pen, 5, 14, 30, 15);
                            g.DrawLine(darkPen, 11, 21.5f, 17, 21.5f);
                            g.DrawLine(darkPen, 14, 18.5f, 14, 24.5f);
                            using (var b = new SolidBrush(dark))
                            {
                                g.FillEllipse(b, 24, 18, 4, 4);
                                g.FillEllipse(b, 29, 21, 4, 4);
                            }
                            break;
                        case "antiblue":
                            g.DrawEllipse(pen, 4, 13, 32, 15);
                            using (var b = new SolidBrush(accent)) g.FillEllipse(b, 16, 17, 8, 8);
                            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, 18.5f, 19, 3, 3);
                            break;
                        case "srgb":
                            using (var b = new SolidBrush(red)) g.FillRectangle(b, 8, 10, 7, 21);
                            using (var b = new SolidBrush(green)) g.FillRectangle(b, 17, 7, 7, 24);
                            using (var b = new SolidBrush(blue)) g.FillRectangle(b, 26, 12, 7, 19);
                            g.DrawLine(darkPen, 6, 33, 34, 33);
                            break;
                        case "adobe":
                            var tri = new PointF[] { new PointF(20, 7), new PointF(34, 32), new PointF(6, 32) };
                            g.DrawPolygon(pen, tri);
                            using (var b = new SolidBrush(Color.FromArgb(230, 57, 70))) g.FillEllipse(b, 9, 27, 4, 4);
                            using (var b = new SolidBrush(Color.FromArgb(46, 160, 67))) g.FillEllipse(b, 18, 27, 4, 4);
                            using (var b = new SolidBrush(Color.FromArgb(41, 121, 255))) g.FillEllipse(b, 27, 27, 4, 4);
                            break;
                        case "p3":
                            g.DrawRectangle(pen, 6, 9, 28, 18);
                            g.DrawLine(darkPen, 20, 27, 20, 32);
                            g.DrawLine(darkPen, 13, 33, 27, 33);
                            using (var b = new SolidBrush(accent)) g.FillRectangle(b, 9, 12, 10, 6);
                            break;
                        case "office":
                            g.DrawRectangle(pen, 11, 6, 18, 28);
                            g.DrawLine(darkPen, 15, 13, 25, 13);
                            g.DrawLine(darkPen, 15, 19, 25, 19);
                            g.DrawLine(darkPen, 15, 25, 22, 25);
                            break;
                        case "movie":
                            g.DrawRectangle(pen, 5, 12, 30, 18);
                            using (var b = new SolidBrush(dark))
                            {
                                for (int x = 8; x <= 30; x += 6)
                                {
                                    g.FillRectangle(b, x, 14, 3, 3);
                                    g.FillRectangle(b, x, 25, 3, 3);
                                }
                            }
                            break;
                        case "custom":
                            g.DrawEllipse(pen, 6, 6, 28, 28);
                            using (var b = new SolidBrush(red)) g.FillEllipse(b, 12, 12, 6, 6);
                            using (var b = new SolidBrush(green)) g.FillEllipse(b, 22, 12, 6, 6);
                            using (var b = new SolidBrush(blue)) g.FillEllipse(b, 17, 22, 6, 6);
                            break;
                        case "native":
                            using (var rp = new Pen(red, 4f)) g.DrawArc(rp, 7, 7, 26, 26, 180, 110);
                            using (var gp = new Pen(green, 4f)) g.DrawArc(gp, 7, 7, 26, 26, 300, 110);
                            using (var bp = new Pen(blue, 4f)) g.DrawArc(bp, 7, 7, 26, 26, 60, 110);
                            break;
                    }
                }
            }
            return bmp;
        }


        Form _about;

        public string AboutText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("FoxColor V" + Program.Version + Lang.T(" — 显示器色彩托盘工具", " — display color tray tool"));
            sb.AppendLine();
            sb.AppendLine(Lang.T("【这是什么】", "[What it is]"));
            sb.AppendLine(Lang.T("替代 MSI True Color 主要模式的常驻小工具，只占托盘，不开窗口。",
                "A tray-only tool that replaces the main modes of MSI True Color."));
            sb.AppendLine();
            sb.AppendLine(Lang.T("【为什么做】", "[Why]"));
            sb.AppendLine(Lang.T("这块屏是 BOE NE173QHM-NZ2 广色域面板（EDID 0x0A69，2560×1440 240Hz），",
                "The panel is a wide-gamut BOE NE173QHM-NZ2 (EDID 0x0A69, 2560x1440 240Hz)."));
            sb.AppendLine(Lang.T("MSI True Color 不认它（相关服务已失效），所以用这个工具把颜色调回正常。",
                "MSI True Color does not recognize it, so this tool restores a correct picture."));
            sb.AppendLine();
            sb.AppendLine(Lang.T("【怎么调】", "[How it works]"));
            sb.AppendLine(Lang.T("1) LUT 模式：改显卡 gamma ramp，调 gamma / 色温 / 亮度 / 对比，共 7 档。",
                "1) LUT modes: adjust the GPU gamma ramp (gamma, white point, brightness, contrast), 7 presets."));
            sb.AppendLine(Lang.T("2) 色域钳制：LUT 改不了色域，交给 msovideo_srgb（MHC2 硬件校色管线）把广色域钳到 sRGB。",
                "2) Gamut clamp: a LUT cannot change gamut, so msovideo_srgb clamps it to sRGB via MHC2."));
            sb.AppendLine(Lang.T("3) 看门狗：每 3 秒回读 LUT，驱动重置/唤醒后自动补；钳制工具每 60 秒检查一次。",
                "3) Watchdog: re-reads the LUT every 3s and restores it after driver resets or wake-up."));
            sb.AppendLine();
            sb.AppendLine(Lang.T("【能做什么】", "[What it does]"));
            sb.AppendLine(Lang.T("· 7 档模式：游戏玩家 / 抗蓝光 / sRGB / AdobeRGB / Display P3 / 文书处理 / 电影",
                "· 7 modes: Gamer / Anti-Blue / sRGB / AdobeRGB / Display P3 / Office / Movie"));
            sb.AppendLine(Lang.T("· 面板识别，型号和分辨率显示在托盘",
                "· Panel identification shown in the tray tooltip"));
            sb.AppendLine(Lang.T("· 开机自启，睡醒/解锁后自动重刷 LUT",
                "· Start at login; re-applies the LUT after sleep or unlock"));
            sb.AppendLine(Lang.T("· 托盘可切中文 / English",
                "· Chinese / English UI"));
            sb.AppendLine(Lang.T("· 每个模式可自定义：亮度 / 对比 / 伽马 / RGB / 色温（面板「自定义调色」）",
                "· Per-mode custom tuning: brightness / contrast / gamma / RGB / temperature"));
            sb.AppendLine(Lang.T("· 一键「恢复最佳设置」= sRGB + 开钳制 + 清掉所有微调",
                "· One-click \"Restore best\" = sRGB + clamp on + clear all tuning"));
            sb.AppendLine();
            sb.AppendLine(Lang.T("【怎么知道我的屏要不要钳】", "[Does my display benefit?]"));
            sb.AppendLine(Lang.T("· 看商品页/参数里的“色域”：", "· Check the panel specs for the color gamut:"));
            sb.AppendLine(Lang.T("  写 100% sRGB、72% NTSC → 普通屏，钳制前后几乎没差别，不用折腾",
                "  100% sRGB or 72% NTSC: ordinary panel, clamping makes almost no visible difference"));
            sb.AppendLine(Lang.T("  写 100% DCI-P3、100% AdobeRGB、>100% sRGB → 广色域，值得钳，颜色会明显收回来",
                "  100% DCI-P3, 100% AdobeRGB or >100% sRGB: wide gamut, worth clamping; colors visibly calm down"));
            sb.AppendLine(Lang.T("  OLED 基本都算广色域", "  OLED panels are wide gamut in practice"));
            sb.AppendLine(Lang.T("· 型号不用对号入座：LUT 7 档任何屏都能用；真钳制看显卡和系统——",
                "· No model matching needed: the 7 LUT modes work on any display; true clamp needs a supported GPU/OS:"));
            sb.AppendLine(Lang.T("  NVIDIA GTX 10xx+ / AMD RX 400+ / Intel 10 代核显+，Windows 10 2004+。",
                "  NVIDIA GTX 10xx+, AMD RX 400+, Intel 10th-gen iGPU+, Windows 10 2004+."));
            sb.AppendLine(Lang.T("· 本机：BOE NE173QHM-NZ2，约 136% sRGB，属于“值得钳”的那类。",
                "· This machine: BOE NE173QHM-NZ2, about 136% sRGB, so clamping is worthwhile."));
            sb.AppendLine(Lang.T("· 常见广色域系列（查参数用）：BOE NE173QHM / NE156QHM（2K 高刷 P3）、AUO B173ZAN / B156ZAN（4K AdobeRGB）、三星 OLED。",
                "· Common wide-gamut families: BOE NE173QHM / NE156QHM (QHD high refresh, P3), AUO B173ZAN / B156ZAN (4K, AdobeRGB), Samsung OLED."));
            sb.AppendLine();

            sb.AppendLine(Lang.T("【游戏里要注意】", "[In games]"));
            sb.AppendLine(Lang.T("· 大多数游戏输出 sRGB，钳制开着更接近作者想要的画面；觉得发灰就关钳制对比一下",
                "· Most games output sRGB, so clamping usually matches the intended look; toggle it off to compare if it looks washed out"));
            sb.AppendLine(Lang.T("· 独占全屏可能绕过 DWM，驱动层钳制一般还在；个别游戏会重置 gamma，看门狗 3 秒内补回来",
                "· Exclusive fullscreen may bypass DWM; the driver-level clamp usually stays. Some games reset gamma; the watchdog restores it within 3s"));
            sb.AppendLine(Lang.T("· 游戏开 HDR 时 Windows 会忽略 LUT，别指望这 7 档",
                "· With HDR on, Windows ignores the LUT; the 7 modes will not apply"));
            sb.AppendLine(Lang.T("· 游戏内的 gamma / 亮度先调默认，再叠 FoxColor，否则容易过亮或过灰",
                "· Reset in-game gamma/brightness to defaults before using FoxColor, otherwise you get double adjustments"));
            sb.AppendLine(Lang.T("· 钳制工具不用动它的设置：面板上有「真色域钳制」开关和「恢复 sRGB 默认」",
                "· No need to touch the clamp tool's settings: use the panel's clamp toggle and \"Restore sRGB\""));
            sb.AppendLine();

            sb.AppendLine(Lang.T("【做不到什么】", "[Limitations]"));
            sb.AppendLine(Lang.T("· LUT 不能切 AdobeRGB / P3 / Rec709，那些要靠钳制工具",
                "· A LUT cannot switch to AdobeRGB / P3 / Rec709; use the clamp tool for that"));
            sb.AppendLine(Lang.T("· HDR 打开时 Windows 会忽略 LUT",
                "· Windows ignores the LUT while HDR is on"));
            sb.AppendLine(Lang.T("· 只作用于主显示器",
                "· Primary display only"));
            sb.AppendLine(Lang.T("· 不做内屏 DDC/CI 亮度调节",
                "· No DDC/CI brightness control for internal panels"));
            sb.AppendLine();
            sb.AppendLine(Lang.T("【位置】", "[Files]"));
            sb.AppendLine("  " + Paths.ExePath());
            sb.AppendLine("  " + Paths.DataDir());
            sb.AppendLine();
            sb.AppendLine((_panel == null ? "" : _panel.Manufacturer + " " + _panel.Model + " · "
                + _panel.Resolution() + " " + _panel.CurRefresh + "Hz"));
            sb.AppendLine((_panel == null ? "" : _panel.Gpu));
            sb.AppendLine("NVIDIA " + Clamp.NvidiaVersion(Clamp.DriverVersion()));
            return sb.ToString();
        }

        string ModeGuideText()
        {
            var sb = new StringBuilder();
            sb.AppendLine(Lang.T("模式说明（参数就是「模式设置」里显示的值）", "Mode guide (values are what the mode settings show)"));
            sb.AppendLine();
            sb.AppendLine(Lang.T("游戏玩家   亮100 对比112 伽马92  色温7000K  RGB100", "Gamer      B100 C112 G92  T7000K  RGB100"));
            sb.AppendLine(Lang.T("    提对比、压伽马，暗部更清楚；对应 True Color 的「游戏玩家」。", "    More contrast, lower gamma; matches True Color's Gamer look."));
            sb.AppendLine();
            sb.AppendLine(Lang.T("抗蓝光     亮93  对比95  伽马105 色温5500K  RGB100", "Anti-Blue  B93  C95  G105 T5500K  RGB100"));
            sb.AppendLine(Lang.T("    暖白点、降亮度；对应「抗蓝光」。", "    Warmer white, dimmer; matches Anti-Blue."));
            sb.AppendLine();
            sb.AppendLine(Lang.T("sRGB       亮100 对比100 伽马100 色温6500K  RGB100", "sRGB       B100 C100 G100 T6500K  RGB100"));
            sb.AppendLine(Lang.T("    标准显示；对应「sRGB」。", "    Standard; matches sRGB."));
            sb.AppendLine();
            sb.AppendLine(Lang.T("AdobeRGB   亮100 对比100 伽马100 色温6500K  RGB100", "AdobeRGB   B100 C100 G100 T6500K  RGB100"));
            sb.AppendLine(Lang.T("Display P3 同上", "Display P3 same as above"));
            sb.AppendLine(Lang.T("    色域模式：LUT 改不了色域，要靠钳制切 target（需 msovideo）。", "    Gamut modes: LUT cannot change gamut; the clamp target does."));
            sb.AppendLine();
            sb.AppendLine(Lang.T("文书处理   亮102 对比96  伽马97  色温6500K  RGB100", "Office     B102 C96  G97  T6500K  RGB100"));
            sb.AppendLine(Lang.T("    略提亮、降对比；对应「文书处理」。", "    Slightly brighter, lower contrast; matches Office."));
            sb.AppendLine();
            sb.AppendLine(Lang.T("电影       亮98  对比110 伽马105 色温6800K  RGB100", "Movie      B98  C110 G105 T6800K  RGB100"));
            sb.AppendLine(Lang.T("    暖、对比强；对应「电影」。", "    Warm, high contrast; matches Movie."));
            sb.AppendLine();
            sb.AppendLine(Lang.T("自定义     亮100 对比100 伽马100 色温6500K  RGB100", "Custom     B100 C100 G100 T6500K  RGB100"));
            sb.AppendLine(Lang.T("    从恒等开始自己调。", "    Start from identity and tune."));
            sb.AppendLine();
            sb.AppendLine(Lang.T("原生       LUT 恒等 + 关闭钳制", "Native     identity LUT + clamp off"));
            sb.AppendLine(Lang.T("    面板原生色域和白点直出，对应 True Color 的 Gamer（不校正）。", "    Panel native gamut/white point, like True Color Gamer (unmanaged)."));
            sb.AppendLine();
            sb.AppendLine(Lang.T("滑块范围：亮度/对比 50–150，伽马 70–130，RGB 80–120，色温 4000–10000K。",
                "Ranges: brightness/contrast 50-150, gamma 70-130, RGB 80-120, temp 4000-10000K."));
            sb.AppendLine(Lang.T("每个模式单独保存；「恢复本模式默认」回到内置值。",
                "Each mode is saved separately; Reset returns to its built-in defaults."));
            sb.AppendLine(Lang.T("LUT 只能调 gamma/色温/亮度/对比，色域要靠 msovideo 钳制。",
                "LUT handles gamma/white point/brightness/contrast; gamut needs the msovideo clamp."));
            return sb.ToString();
        }

        void ShowModeGuide()
        {
            if (_about != null && !_about.IsDisposed) { _about.Activate(); return; }
            var f = new BufferedForm();
            f.Text = Lang.T("模式说明 · FoxColor V", "Mode guide · FoxColor V") + Program.Version;
            f.Icon = Program.AppIcon(32);
            f.StartPosition = FormStartPosition.CenterScreen;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            f.ClientSize = new Size(600, 520);

            var close = new Button();
            close.Text = Lang.T("关闭", "Close");
            close.Dock = DockStyle.Bottom;
            close.Height = 36;
            close.Click += delegate { f.Close(); };

            var tb = new TextBox();
            tb.Multiline = true;
            tb.ReadOnly = true;
            tb.ScrollBars = ScrollBars.Vertical;
            tb.BorderStyle = BorderStyle.None;
            tb.Dock = DockStyle.Fill;
            tb.BackColor = SystemColors.Window;
            tb.Font = SystemFonts.MessageBoxFont;
            tb.Text = ModeGuideText();

            f.Controls.Add(tb);
            f.Controls.Add(close);
            f.FormClosed += delegate { _about = null; };
            _about = f;
            f.Show();
            f.Activate();
        }

        void ShowAbout()
        {
            if (_about != null && !_about.IsDisposed) { _about.Activate(); return; }

            var f = new BufferedForm();
            f.Text = Lang.T("关于 FoxColor", "About FoxColor");
            f.Icon = Program.AppIcon(32);
            f.StartPosition = FormStartPosition.CenterScreen;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            f.ClientSize = new Size(540, 520);

            var close = new Button();
            close.Text = Lang.T("关闭", "Close");
            close.Dock = DockStyle.Bottom;
            close.Height = 36;
            close.Click += delegate { f.Close(); };

            var tb = new TextBox();
            tb.Multiline = true;
            tb.ReadOnly = true;
            tb.ScrollBars = ScrollBars.Vertical;
            tb.BorderStyle = BorderStyle.None;
            tb.Dock = DockStyle.Fill;
            tb.BackColor = SystemColors.Window;
            tb.Font = SystemFonts.MessageBoxFont;
            tb.Text = AboutText();

            f.Controls.Add(tb);
            f.Controls.Add(close);
            f.FormClosed += delegate { _about = null; };
            _about = f;
            f.Show();
            f.Activate();
        }

        static Image LoadImageResource(string name)
        {
            try
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                    if (s != null) return Image.FromStream(s);
            }
            catch { }
            return null;
        }

        void SetupHotkeys()
        {
            try
            {
                if (_hotkeys != null) { _hotkeys.Dispose(); _hotkeys = null; }
                if (!Config.Hotkeys) return;
                _hotkeys = new HotkeyWindow();
                _hotkeys.OnHotkey = delegate(int idx) { ApplyHotkey(idx); };
                int reg = 0;
                for (int i = 0; i < 9; i++)
                    if (_hotkeys.Register(i, (Keys)((int)Keys.D1 + i))) reg++;
                Log.Write("hotkey", "registered " + reg + "/9");
            }
            catch { }
        }

        void ApplyHotkey(int idx)
        {
            int n = 0;
            for (int i = 0; i < Modes.All.Length; i++)
            {
                if (Modes.All[i].Id == "default") continue;
                if (n == idx) { ApplyMode(Modes.All[i].Id, "hotkey"); return; }
                n++;
            }
        }

        void ShowSupport()
        {
            if (_support != null && !_support.IsDisposed) { _support.Activate(); return; }

            var f = new BufferedForm();
            f.Text = Lang.T("支持开发者", "Support FoxColor");
            f.Icon = Program.AppIcon(32);
            f.StartPosition = FormStartPosition.CenterScreen;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            f.ClientSize = new Size(430, 600);
            f.BackColor = Color.White;

            var title = new Label();
            title.Text = Lang.T("支持开发者", "Support the developer");
            title.Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 13F, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(32, 36, 44);
            title.SetBounds(24, 16, 382, 30);

            var l1 = new Label();
            l1.Text = Lang.T("如果它帮你省下了一个通宵，可以请作者喝杯咖啡。",
                "If it saved you an all-nighter, consider buying the author a coffee.");
            l1.SetBounds(24, 54, 382, 54);

            var l2 = new Label();
            l2.Text = Lang.T("完全自愿，不打赏也能用全部功能。", "Optional - all features stay free.");
            l2.ForeColor = Color.FromArgb(110, 116, 126);
            l2.SetBounds(24, 112, 382, 24);

            var pic = new PictureBox();
            pic.Image = LoadImageResource("support.png");
            pic.SizeMode = PictureBoxSizeMode.Zoom;
            pic.BackColor = Color.White;
            pic.SetBounds(65, 146, 300, 300);

            var cap = new Label();
            cap.Text = Lang.T("微信赞赏码", "WeChat reward code");
            cap.TextAlign = ContentAlignment.MiddleCenter;
            cap.ForeColor = Color.Gray;
            cap.SetBounds(65, 456, 300, 20);

            var tip = new Label();
            tip.Text = Lang.T("扫码即可，金额随意", "Scan to support, any amount");
            tip.TextAlign = ContentAlignment.MiddleCenter;
            tip.ForeColor = Color.FromArgb(140, 146, 156);
            tip.SetBounds(65, 478, 300, 20);

            var close = new Button();
            close.Text = Lang.T("关闭", "Close");
            close.SetBounds(160, 516, 110, 34);
            close.Click += delegate { f.Close(); };

            f.Controls.Add(title);
            f.Controls.Add(l1);
            f.Controls.Add(l2);
            f.Controls.Add(pic);
            f.Controls.Add(cap);
            f.Controls.Add(tip);
            f.Controls.Add(close);
            f.FormClosed += delegate { _support = null; };
            _support = f;
            f.Show();
            f.Activate();
        }

        string UpdateBadgeText()
        {
            return _updateTag == "" ? "" : Lang.T("有新版本 V" + _updateTag, "V" + _updateTag + " available");
        }

        void RefreshUpdateBadge()
        {
            try
            {
                if (_updateBadge == null || _updateBadge.IsDisposed) return;
                _updateBadge.SetBadge(UpdateBadgeText());
                _updateBadge.Visible = _updateTag != "";
                if (_updateBadge.Visible && _updateBadge.Parent != null)
                    _updateBadge.Left = _updateBadge.Parent.ClientSize.Width - _updateBadge.Width - S(18);
            }
            catch { }
        }

        void RefreshUpdateBadgeAsync()
        {
            try
            {
                if (_panelForm != null && !_panelForm.IsDisposed)
                    _panelForm.BeginInvoke((MethodInvoker)delegate { RefreshUpdateBadge(); });
            }
            catch { }
        }

        public void SetUpdateTagForTest(string tag)
        {
            _updateTag = tag;
        }

        public void SetHdrTest()
        {
            Hdr.ForceOn = true;
        }

        string DownloadWithProgress(out long size, out bool cancelled)
        {
            long gotSize = 0;
            string gotFile = null;
            bool cancelFlag = false;

            using (var pf = new Form())
            {
                pf.Text = Lang.T("下载更新", "Download update");
                pf.FormBorderStyle = FormBorderStyle.FixedDialog;
                pf.MaximizeBox = false;
                pf.MinimizeBox = false;
                pf.StartPosition = FormStartPosition.CenterScreen;
                pf.ClientSize = new Size(420, 150);
                pf.Icon = Program.AppIcon(32);

                var bar = new ProgressBar();
                bar.SetBounds(20, 20, 380, 22);
                bar.Minimum = 0;
                bar.Maximum = 100;

                var lbl = new Label();
                lbl.Text = Lang.T("正在下载…", "Downloading…");
                lbl.SetBounds(20, 52, 380, 20);

                var btn = new Button();
                btn.Text = Lang.T("取消", "Cancel");
                btn.SetBounds(320, 100, 80, 28);
                btn.Click += delegate
                {
                    cancelFlag = true;
                    lbl.Text = Lang.T("正在取消…", "Cancelling…");
                    btn.Enabled = false;
                };

                pf.Controls.Add(bar);
                pf.Controls.Add(lbl);
                pf.Controls.Add(btn);

                pf.Shown += delegate
                {
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        try
                        {
                            gotFile = Update.Download(out gotSize,
                                delegate(long g, long t)
                                {
                                    try
                                    {
                                        pf.BeginInvoke((MethodInvoker)delegate
                                        {
                                            if (t > 0) bar.Value = (int)Math.Min(100, g * 100 / t);
                                            lbl.Text = (t > 0 ? (g * 100 / t) + "%" : "") + "   "
                                                + (g / 1024) + " KB" + (t > 0 ? " / " + (t / 1024) + " KB" : "");
                                        });
                                    }
                                    catch { }
                                },
                                delegate { return cancelFlag; });
                        }
                        catch { }
                        try { pf.BeginInvoke((MethodInvoker)delegate { pf.Close(); }); } catch { }
                    });
                };

                pf.ShowDialog();
            }

            size = gotSize;
            cancelled = Update.LastCancelled;
            return gotFile;
        }

        void CheckUpdateUI(bool manual)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = Update.Check();
                try
                {
                    if (!ok)
                    {
                        if (manual)
                            MessageBox.Show(
                                Lang.T("检查更新失败：", "Update check failed: ") + Update.Error,
                                Lang.T("检查更新", "Check for updates"),
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (!Update.IsNewer)
                    {
                        _updateTag = "";
                        RefreshUpdateBadgeAsync();
                        if (manual)
                            MessageBox.Show(
                                Lang.T("已是最新版本 V" + Program.Version + "。", "You are up to date (V" + Program.Version + ")."),
                                Lang.T("检查更新", "Check for updates"),
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    _updateTag = Update.LatestTag;
                    RefreshUpdateBadgeAsync();
                    var r = MessageBox.Show(
                        Lang.T("发现新版本 V" + Update.LatestTag + "（当前 V" + Program.Version + "）。\n\n现在下载并重启更新吗？",
                            "New version V" + Update.LatestTag + " is available (you have V" + Program.Version + ").\n\nDownload and restart to update now?"),
                        Lang.T("检查更新", "Check for updates"),
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (r != DialogResult.Yes) return;

                    long size;
                    bool cancelled;
                    string file = DownloadWithProgress(out size, out cancelled);
                    if (file == null && cancelled) return;
                    if (file == null)
                    {
                        MessageBox.Show(
                            Lang.T("下载失败：", "Download failed: ") + Update.Error,
                            Lang.T("检查更新", "Check for updates"),
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    string err;
                    if (!Update.CanWriteExeDir())
                    {
                        Update.OpenDownloadPage();
                        MessageBox.Show(
                            Lang.T("FoxColor 所在目录不可写（可能需要管理员权限）。\n\n已打开下载页，请手动下载并替换 exe。",
                                "The FoxColor folder is not writable (admin rights may be required).\n\nThe download page has been opened; please replace the exe manually."),
                            Lang.T("检查更新", "Check for updates"),
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    if (!Update.ApplyAndRestart(file, out err))
                    {
                        MessageBox.Show(
                            Lang.T("启动更新失败：", "Could not start the updater: ") + err,
                            Lang.T("检查更新", "Check for updates"),
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    Application.Exit();
                }
                catch { }
            });
        }

        void CheckUpdateSilent()
        {
            try
            {
                if (_testMode) return;
                if (!Config.UpdateCheck) return;
                if (Config.UpdateLast == DateTime.Now.ToString("yyyyMMdd")) return;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    bool ok = Update.Check();
                    Config.UpdateLast = DateTime.Now.ToString("yyyyMMdd");
                    if (!ok) return;
                    _updateTag = (Update.IsNewer && Update.LatestTag != Config.UpdateSkip) ? Update.LatestTag : "";
                    RefreshUpdateBadgeAsync();
                });
            }
            catch { }
        }

        ToolStripMenuItem BuildIccMenu()
        {
            var root = new ToolStripMenuItem(Lang.T("校色配置（ICC）", "Color profile (ICC)"));
            root.DropDownItems.Add(InfoItem(Lang.T("当前：", "Current: ") + Icc.CurrentName()));

            var profs = Icc.List();
            if (profs.Count > 0)
            {
                root.DropDownItems.Add(new ToolStripSeparator());
                int n = 0;
                for (int i = 0; i < profs.Count && n < 24; i++)
                {
                    root.DropDownItems.Add(InfoItem(profs[i]));
                    n++;
                }
            }

            root.DropDownItems.Add(new ToolStripSeparator());
            var open = new ToolStripMenuItem(Lang.T("打开 Windows 颜色管理", "Open Windows color management"));
            open.Click += delegate
            {
                string detail;
                bool ok = Icc.OpenColorManagement(out detail);
                Log.Write("icc", detail);
                _lastAction = detail;
                if (!ok) BuildMenu();
            };
            root.DropDownItems.Add(open);
            root.DropDownItems.Add(InfoItem(Lang.T("关联/卸载配置请在颜色管理里操作",
                "Associate or remove profiles in Windows color management")));
            return root;
        }
        ToolStripMenuItem BuildClampMenu()
        {
            var root = new ToolStripMenuItem(Lang.T("sRGB 真钳制（NVIDIA）", "sRGB clamp (NVIDIA)"));
            string nv = Clamp.NvidiaVersion(Clamp.DriverVersion());
            string exe = Clamp.FindTool();
            string toolName = exe == null ? "" : Path.GetFileName(exe);
            bool running = Clamp.IsRunning();

            root.DropDownItems.Add(InfoItem(Lang.T("驱动 ", "Driver ") + (nv.Length > 0 ? nv : Lang.T("未知", "unknown"))
                + (Clamp.DriverWarn(nv, toolName) ? Lang.T(" · 该版本有已知问题", " · known issue on this version") : "")));
            root.DropDownItems.Add(InfoItem(Clamp.StatusLine()));

            if (exe != null)
            {
                bool clamped = Icc.IsClamped();
                var turnOn = new ToolStripMenuItem(Lang.T("开启钳制（sRGB）", "Enable clamp (sRGB)"));
                turnOn.Enabled = !clamped && !_clampBusy;
                turnOn.Click += delegate { ToggleClamp(true); };
                root.DropDownItems.Add(turnOn);

                var turnOff = new ToolStripMenuItem(Lang.T("关闭钳制（恢复 sRGB）", "Disable clamp (restore sRGB)"));
                turnOff.Enabled = clamped && !_clampBusy;
                turnOff.Click += delegate { ToggleClamp(false); };
                root.DropDownItems.Add(turnOff);
                root.DropDownItems.Add(new ToolStripSeparator());

                var gui = new ToolStripMenuItem(Lang.T("高级：打开钳制工具界面", "Advanced: open clamp tool UI"));
                gui.Click += delegate
                {
                    try { Process.Start(exe); }
                    catch (Exception ex) { Log.Write("clamp", "gui: " + ex.Message); }
                };
                root.DropDownItems.Add(gui);

                var auto = new ToolStripMenuItem(Lang.T("随 FoxColor 启动", "Start with FoxColor"));
                auto.Checked = Config.ClampAuto;
                auto.Click += delegate
                {
                    Config.ClampAuto = !Config.ClampAuto;
                    Log.Write("clamp", "auto=" + Config.ClampAuto);
                    BuildMenu();
                };
                root.DropDownItems.Add(auto);

                var autoTarget = new ToolStripMenuItem(Lang.T("自动切换色域（P3 / Adobe）", "Auto gamut target (P3 / Adobe)"));
                autoTarget.Checked = Config.TargetAuto;
                autoTarget.Click += delegate
                {
                    Config.TargetAuto = !Config.TargetAuto;
                    Log.Write("clamp", "target_auto=" + Config.TargetAuto);
                    if (Config.TargetAuto) PrepareTarget();
                    BuildMenu();
                };
                root.DropDownItems.Add(autoTarget);

                var factory = new ToolStripMenuItem(Lang.T("恢复出厂设置（sRGB 钳制）", "Factory reset (sRGB clamp)"));
                factory.Click += delegate { ResetFactory(); };
                root.DropDownItems.Add(factory);
            }

            var page = new ToolStripMenuItem(exe == null
                ? Lang.T("获取 msovideo_srgb（浏览器）", "Get msovideo_srgb (browser)")
                : Lang.T("项目主页", "Project page"));
            page.Click += delegate
            {
                try { Process.Start("https://github.com/guzenco/msovideo_srgb/releases"); }
                catch (Exception ex) { Log.Write("clamp", "open url: " + ex.Message); }
            };
            root.DropDownItems.Add(page);
            root.DropDownItems.Add(new ToolStripSeparator());
            root.DropDownItems.Add(InfoItem(Lang.T("LUT 只能调 gamma/色温，管不了色域",
                "LUT adjusts gamma/white point only, not gamut")));
            root.DropDownItems.Add(InfoItem(Lang.T("真钳制靠 msovideo_srgb 或系统 ACM",
                "True clamp needs msovideo_srgb or Windows ACM")));
            return root;
        }

        static ToolStripMenuItem InfoItem(string text)
        {
            var it = new ToolStripMenuItem(text);
            it.Enabled = false;
            return it;
        }

        void ApplyMode(string id, string reason)
        {
            ModeDef m = Modes.Get(id);
            ushort[] ramp = Modes.BuildRamp(m, _adj);
            _watchdog = false;
            // 一次性写入：分步写 LUT 会让这块屏反复重同步，看起来就是“闪”
            if (_animTimer != null) { _animTimer.Stop(); _animTimer.Dispose(); _animTimer = null; _animDone = null; }
            FinishApply(id, m, ramp, Gamma.Apply(ramp), reason);
        }

        // 用 UI 定时器分步改 LUT：不阻塞消息循环，窗口随每步重绘，不会“闪一下”
        System.Windows.Forms.Timer _animTimer;
        ushort[] _animFrom, _animTo;
        int _animStep, _animSteps;
        Action<bool> _animDone;

        void StartAnim(ushort[] target, int ms, Action<bool> done)
        {
            if (_animTimer != null) { _animTimer.Stop(); _animTimer.Dispose(); _animTimer = null; }
            ushort[] from = Gamma.Read();
            if (from == null) { if (done != null) done(Gamma.Apply(target)); return; }
            _animFrom = from;
            _animTo = target;
            _animStep = 0;
            _animSteps = Math.Max(2, Math.Min(30, ms / 14));
            _animDone = done;
            _animTimer = new System.Windows.Forms.Timer();
            _animTimer.Interval = 14;
            _animTimer.Tick += delegate
            {
                _animStep++;
                var cur = new ushort[768];
                for (int i = 0; i < 768; i++)
                    cur[i] = (ushort)(_animFrom[i] + (long)(_animTo[i] - _animFrom[i]) * _animStep / _animSteps);
                Gamma.ApplyRaw(cur);
                if (_animStep < _animSteps) return;
                _animTimer.Stop();
                _animTimer.Dispose();
                _animTimer = null;
                Action<bool> d = _animDone;
                _animDone = null;
                bool ok = Gamma.Apply(_animTo);
                if (d != null) d(ok);
            };
            _animTimer.Start();
        }

        void FinishApply(string id, ModeDef m, ushort[] ramp, bool ok, string reason)
        {
            _expected = (id == "default") ? null : ramp;
            _watchdog = ok;
            if (!ok && id != "default")
                Log.Write("lut", "回读不一致，暂停自动重刷 mode=" + id + " reason=" + reason);

            _lastAction = Lang.T("已应用 ", "Applied ") + m.Label;
            _icon.Text = Tip();
            UpdateTiles();
            UpdateModeMenu();
            UpdateHint();
            ApplyTargetAsync(id);
            SyncClampForMode(id);

            if (reason != "启动" && reason != "手动")
            {
                // 防抖动：60 秒内重刷超过 6 次就停掉看门狗
                if ((DateTime.Now - _windowStart).TotalSeconds > 60)
                {
                    _windowStart = DateTime.Now;
                    _burst = 0;
                }
                _burst++;
                if (_burst > 6)
                {
                    _watchdog = false;
                    Log.Write("watchdog", "60 秒内重刷 " + _burst + " 次，暂停自动重刷");
                }
                _reapplies++;
                _lastReapply = DateTime.Now.ToString("HH:mm:ss");
            }
            Log.Write("lut", "mode=" + id + " reason=" + reason + " ok=" + ok
                + " maxdiff=" + Gamma.MaxDiff(Gamma.Read(), ramp));
        }

        void OnTick(object sender, EventArgs e)
        {
            _tick++;
            if (_tick % 20 == 0) EnsureClamp();   // 每 60 秒查一次钳制工具

            string cm = _clampMsg;
            if (cm != null)
            {
                _clampMsg = null;
                _clampBusy = false;
                _lastAction = cm;
                Log.Write("clamp", cm);
                if (_panelClamp != null && !_panelClamp.IsDisposed)
                {
                    _panelClamp.Enabled = true;
                    _panelClamp.Checked = Icc.IsClamped();
                }
                BuildMenu();
            }

            string pending = _pending;
            if (pending != null)
            {
                _pending = null;
                if (pending == "显示设置变化")
                {
                    try { _panel = PanelInfo.Load(); } catch { }
                    BuildMenu();
                }
                ApplyMode(_mode, pending);
                return;
            }
            if (ExternalIccActive) return;
            if (!_watchdog || _expected == null) return;
            ushort[] cur = Gamma.Read();
            if (cur == null) return;
            int diff = Gamma.MaxDiff(cur, _expected);
            if (diff > 600)
            {
                Log.Write("watchdog", "LUT 被重置 diff=" + diff + "，重刷");
                ApplyMode(_mode, "LUT 被重置");
            }
        }

        void OnPower(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume)
            {
                Log.Write("power", "resume");
                _pending = "系统唤醒";
            }
            else if (e.Mode == PowerModes.Suspend)
            {
                Log.Write("power", "suspend");
            }
        }

        void OnSession(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionUnlock)
            {
                Log.Write("session", "unlock");
                _pending = "解锁";
            }
        }

        void OnDisplay(object sender, EventArgs e)
        {
            Log.Write("display", "settings changed");
            _pending = "显示设置变化";
            UpdateHint();
        }

        public string SupportShot(string path)
        {
            try
            {
                ShowSupport();
                Application.DoEvents();
                if (_support == null) return "support FAIL no form";
                _support.Refresh();
                using (var bmp = new Bitmap(_support.Width, _support.Height))
                {
                    _support.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                    bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                }
                return "support ok " + path;
            }
            catch (Exception ex) { return "support FAIL " + ex.Message; }
        }

        public string PanelShot(string path)
        {
            return PanelShot(path, false);
        }

        public string TestTarget()
        {
            var sb = new StringBuilder();
            for (int t = 0; t <= 2; t++) sb.Append("t" + t + "=" + Clamp.FindPresetIndex(t) + " ");
            sb.Append("active=" + Clamp.ActivePreset() + " auto=" + Config.TargetAuto + " | ");
            string keep = _mode;
            for (int i = 0; i < Modes.All.Length; i++)
            {
                _mode = Modes.All[i].Id;
                sb.Append(_mode + "->" + (DesiredPresetArg() ?? "null") + " ");
            }
            _mode = keep;
            return "target " + sb.ToString();
        }

        public string TestAdj()
        {
            try
            {
                string mode = _mode;
                var sb = new StringBuilder();
                for (int i = 0; i < Modes.All.Length; i++)
                {
                    ModeDef md = Modes.All[i];
                    sb.Append(md.Id + "=" + Adj.Defaults(md).Store() + "; ");
                }
                var keep = LoadPar(mode);
                _adj = Adj.Defaults(Modes.Get(mode));
                _adj.B = 120;
                _adj.C = 90;
                _adj.G = 95;
                _adj.R = 105;
                _adj.T = 7000;
                ApplyAdj();
                int diff = Gamma.MaxDiff(Gamma.Read(), Modes.BuildRamp(Modes.Get(mode), _adj));
                string cfg = Config.ParFor(mode);
                _adj = keep;
                ApplyAdj();
                return "adj ok maxdiff=" + diff + " cfg=" + cfg + " params[" + sb.ToString().Trim() + "]";
            }
            catch (Exception ex)
            {
                return "adj FAIL " + ex.GetType().Name + ": " + ex.Message;
            }
        }

        public string PanelShot(string path, bool showAdj)
        {
            try
            {
                ShowPanel();
                if (_adjPanel != null)
                {
                    _adjPanel.Visible = showAdj;
                    _panelForm.ClientSize = new Size(S(780), showAdj ? S(480) : S(294));
                    if (_hintLabel != null) _hintLabel.Top = showAdj ? S(424) : S(232);
                }
                // 让第二个磁贴进入悬停态，截图里能看到动效
                if (_panelTiles != null && _panelTiles.Count > 1) _panelTiles[1].HoverPreview = 1f;
                Application.DoEvents();
                System.Threading.Thread.Sleep(400);
                Application.DoEvents();
                var f = _panelForm;
                if (f == null) return "shot FAIL no form";
                var bmp = new Bitmap(f.Width, f.Height);
                f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                bmp.Dispose();
                _panelForm = null;
                _panelTiles = null;
                f.Close();
                f.Dispose();
                return "shot ok " + path;
            }
            catch (Exception ex)
            {
                return "shot FAIL " + ex.GetType().Name + ": " + ex.Message;
            }
        }

        public string TestPanel()
        {
            try
            {
                ShowPanel();
                int controls = _panelForm == null ? 0 : _panelForm.Controls.Count;
                int tiles = _panelTiles == null ? 0 : _panelTiles.Count;
                string size = _panelForm == null ? "?" : (_panelForm.ClientSize.Width + "x" + _panelForm.ClientSize.Height);

                // 高亮跟随测试：切到 movie 再切回 srgb
                int hl = 0;
                SelectMode("movie");
                Application.DoEvents();
                foreach (TileControl b in _panelTiles)
                    if (b.Selected && b.ModeId == "movie") hl++;
                int hlWrong = 0;
                foreach (TileControl b in _panelTiles)
                    if (b.Selected && b.ModeId != "movie") hlWrong++;
                int mc = 0, mcWrong = 0;
                if (_menuMode != null)
                {
                    foreach (ToolStripItem it in _menuMode.DropDownItems)
                    {
                        var mi = it as ToolStripMenuItem;
                        if (mi == null || mi.Tag == null) continue;
                        if (!mi.Checked) continue;
                        mc++;
                        if ((string)mi.Tag != "movie") mcWrong++;
                    }
                }
                SelectMode("srgb");
                Application.DoEvents();

                var f = _panelForm;
                _panelForm = null;
                _panelTiles = null;
                if (f != null) { f.Close(); f.Dispose(); }
                return "panel ok controls=" + controls + " tiles=" + tiles + " size=" + size
                    + " icon=" + Program.IconSource + " hlMovie=" + hl + " hlWrong=" + hlWrong
                    + " menuChecked=" + mc + " menuWrong=" + mcWrong;
            }
            catch (Exception ex)
            {
                return "panel FAIL " + ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace;
            }
        }

        public string SelfTest()
        {
            try
            {
                BuildMenu(true);
            }
            catch (Exception ex)
            {
                return "menu FAIL " + ex.GetType().Name + ": " + ex.Message;
            }
            int modes = 0, info = 0, sub = 0;
            foreach (ToolStripItem it in _menu.Items)
            {
                if (!it.Enabled) info++;
                if (it.Tag != null) modes++;
                if (it is ToolStripMenuItem && ((ToolStripMenuItem)it).DropDownItems.Count > 0) sub++;
            }
            var sb = new StringBuilder();
            sb.AppendLine("lang=" + Lang.Current);
            sb.AppendLine("menu items=" + _menu.Items.Count + " modes=" + modes + " info=" + info
                + " submenus=" + sub + " tooltip=\"" + _icon.Text + "\" len=" + _icon.Text.Length);
            foreach (ToolStripItem it in _menu.Items)
            {
                sb.AppendLine("  " + it.Text + (it.Enabled ? "" : "  [info]"));
                var mi = it as ToolStripMenuItem;
                if (mi != null)
                    foreach (ToolStripItem s2 in mi.DropDownItems)
                        sb.AppendLine("    - " + s2.Text);
            }
            return sb.ToString();
        }

        public void ShutdownForTest()
        {
            try
            {
                if (_timer != null) { _timer.Stop(); _timer.Dispose(); }
                if (_animTimer != null) { _animTimer.Stop(); _animTimer.Dispose(); _animTimer = null; }
                if (_hotkeys != null) { _hotkeys.Dispose(); _hotkeys = null; }
                _icon.Visible = false;
                _icon.Dispose();
            }
            catch { }
        }

        void ExitApp()
        {
            if (_exiting) return;
            _exiting = true;
            try
            {
                if (_timer != null) { _timer.Stop(); _timer.Dispose(); }
                if (_animTimer != null) { _animTimer.Stop(); _animTimer.Dispose(); _animTimer = null; }
                SystemEvents.PowerModeChanged -= OnPower;
                SystemEvents.SessionSwitch -= OnSession;
                SystemEvents.DisplaySettingsChanged -= OnDisplay;
                Gamma.Apply(Modes.Identity());
                _icon.Visible = false;
                _icon.Dispose();
            }
            catch { }
            Log.Write("app", "exit");
            ExitThread();
        }
    }

    // ---------------- 自检 ----------------

    static class Update
    {
        public const string ApiUrl = "https://api.github.com/repos/zoesion/foxcolor/releases/latest";
        public static string LatestTag = "";
        public static string DownloadUrl = "";
        public static string Error = "";

        static void Tls()
        {
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }
        }

        public static bool Check()
        {
            Error = "";
            LatestTag = "";
            DownloadUrl = "";
            try
            {
                Tls();

                // 1) 用 releases/latest 的 302 Location 拿 tag，避开 GitHub API 限流
                try
                {
                    var req = (HttpWebRequest)WebRequest.Create("https://github.com/zoesion/foxcolor/releases/latest");
                    req.AllowAutoRedirect = false;
                    req.UserAgent = "FoxColor/" + Program.Version;
                    req.Timeout = 15000;
                    req.ReadWriteTimeout = 15000;
                    HttpWebResponse resp = null;
                    try { resp = (HttpWebResponse)req.GetResponse(); }
                    catch (WebException we) { resp = we.Response as HttpWebResponse; }
                    if (resp != null)
                    {
                        using (resp)
                        {
                            string loc = resp.Headers["Location"];
                            if (!string.IsNullOrEmpty(loc))
                            {
                                int i = loc.LastIndexOf("/v", StringComparison.OrdinalIgnoreCase);
                                if (i >= 0) LatestTag = loc.Substring(i + 2).Trim('/');
                            }
                        }
                    }
                }
                catch { }

                // 2) 退回 API
                if (LatestTag == "")
                {
                    var req = (HttpWebRequest)WebRequest.Create(ApiUrl);
                    req.UserAgent = "FoxColor/" + Program.Version;
                    req.Accept = "application/vnd.github+json";
                    req.Timeout = 15000;
                    req.ReadWriteTimeout = 15000;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        string json = sr.ReadToEnd();
                        var m = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([0-9.]+)\"");
                        if (!m.Success) { Error = "no tag_name"; return false; }
                        LatestTag = m.Groups[1].Value;
                    }
                }

                if (LatestTag == "") { Error = "no latest tag"; return false; }
                string cb = "?t=" + DateTime.UtcNow.Ticks;
                DownloadUrl = "https://github.com/zoesion/foxcolor/releases/download/v" + LatestTag + "/FoxColor.exe" + cb;
                ShaUrl = "https://github.com/zoesion/foxcolor/releases/download/v" + LatestTag + "/FoxColor.exe.sha256" + cb;
                return true;
            }
            catch (Exception ex) { Error = ex.GetType().Name + ": " + ex.Message; return false; }
        }

        static int Num(string v)
        {
            int n = 0;
            var parts = (v ?? "").Trim().TrimStart('v', 'V').Split('.');
            for (int i = 0; i < parts.Length && i < 2; i++)
            {
                int x;
                if (int.TryParse(parts[i], out x)) n = n * 100 + x;
            }
            return n;
        }

        public static bool IsNewer { get { return Num(LatestTag) > Num(Program.Version); } }

        static string WebErr(Exception ex)
        {
            var we = ex as WebException;
            if (we != null)
            {
                var hr = we.Response as HttpWebResponse;
                if (hr != null) return we.Status + " HTTP " + (int)hr.StatusCode + " " + hr.StatusDescription;
                return we.Status + ": " + we.Message;
            }
            return ex.GetType().Name + ": " + ex.Message;
        }

        static void FetchTo(string url, string dest)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "FoxColor/" + Program.Version;
            req.AllowAutoRedirect = true;
            req.Timeout = 30000;
            req.ReadWriteTimeout = 30000;
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var st = resp.GetResponseStream())
            using (var fs = File.Create(dest))
                st.CopyTo(fs);
        }

        static string FetchText(string url)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "FoxColor/" + Program.Version;
            req.AllowAutoRedirect = true;
            req.Timeout = 15000;
            req.ReadWriteTimeout = 15000;
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                return sr.ReadToEnd();
        }

        public static bool LastCancelled;

        public static string Download(out long size)
        {
            return Download(out size, null, null);
        }

        public static string Download(out long size, Action<long, long> progress, Func<bool> cancelled)
        {
            size = 0;
            LastCancelled = false;
            if (string.IsNullOrEmpty(DownloadUrl)) { Error = "no exe asset"; return null; }
            string dest = Path.Combine(Path.GetDirectoryName(Paths.ExePath()), "FoxColor-update.exe");
            try
            {
                Tls();
                if (File.Exists(dest)) File.Delete(dest);
                var req = (HttpWebRequest)WebRequest.Create(DownloadUrl);
                req.UserAgent = "FoxColor/" + Program.Version;
                req.AllowAutoRedirect = true;
                req.Timeout = 30000;
                req.ReadWriteTimeout = 30000;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var st = resp.GetResponseStream())
                using (var fs = File.Create(dest))
                {
                    long total = resp.ContentLength;
                    byte[] buf = new byte[65536];
                    long got = 0;
                    int n;
                    while ((n = st.Read(buf, 0, buf.Length)) > 0)
                    {
                        if (cancelled != null && cancelled())
                            throw new OperationCanceledException();
                        fs.Write(buf, 0, n);
                        got += n;
                        if (progress != null) { try { progress(got, total); } catch { } }
                    }
                    size = got;
                }
                if (size < 100000) { Error = "download too small: " + size; return null; }
                string verr;
                if (!VerifySha(dest, out verr))
                {
                    Error = "hash check failed: " + verr;
                    try { File.Delete(dest); } catch { }
                    return null;
                }
                return dest;
            }
            catch (OperationCanceledException)
            {
                LastCancelled = true;
                Error = "cancelled";
                try { File.Delete(dest); } catch { }
                return null;
            }
            catch (Exception ex)
            {
                Error = WebErr(ex);
                try { File.Delete(dest); } catch { }
                return null;
            }
        }

        public static string ShaUrl = "";

        static string Sha256(string path)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            using (var fs = File.OpenRead(path))
            {
                byte[] h = sha.ComputeHash(fs);
                var sb = new StringBuilder();
                for (int i = 0; i < h.Length; i++) sb.Append(h[i].ToString("x2"));
                return sb.ToString();
            }
        }

        // 校验下载的 exe：优先读 release 里的 FoxColor.exe.sha256；没有 sidecar 时放行（旧版本）
        public static bool VerifySha(string file, out string err)
        {
            err = "";
            if (string.IsNullOrEmpty(ShaUrl)) return true;
            try
            {
                Tls();
                string txt = FetchText(ShaUrl);
                var m = Regex.Match(txt ?? "", "\\b([0-9a-fA-F]{64})\\b");
                if (!m.Success) { err = "no hash in sidecar"; return false; }
                string want = m.Groups[1].Value.ToLowerInvariant();
                string got = Sha256(file);
                if (got != want) { err = "mismatch (got " + got.Substring(0, 12) + "..., want " + want.Substring(0, 12) + "...)"; return false; }
                return true;
            }
            catch (WebException we)
            {
                var hr = we.Response as HttpWebResponse;
                if (hr != null && hr.StatusCode == HttpStatusCode.NotFound) return true; // 旧版本没有 sidecar
                err = WebErr(we);
                return false;
            }
            catch (Exception ex) { err = ex.Message; return false; }
        }

        public static bool CanWriteExeDir()
        {
            try
            {
                string exe = Paths.ExePath();
                string dir = Path.GetDirectoryName(exe);
                string probe = Path.Combine(dir, ".foxcolor-write-test.tmp");
                File.WriteAllText(probe, "x");
                File.Delete(probe);
                return true;
            }
            catch { return false; }
        }

        public static void OpenDownloadPage()
        {
            try { Process.Start("https://github.com/zoesion/foxcolor/releases/latest"); } catch { }
        }

        // 由 cmd 等 FoxColor 退出后替换 exe 并重启
        public static bool ApplyAndRestart(string newExe, out string err)
        {
            err = "";
            try
            {
                string exe = Paths.ExePath();
                string name = Path.GetFileName(exe);
                string exeDir = Path.GetDirectoryName(Paths.ExePath());
                string bat = Path.Combine(exeDir, "foxcolor-update.cmd");
                var sb = new StringBuilder();
                sb.AppendLine("@echo off");
                sb.AppendLine("timeout /t 2 /nobreak >nul");
                sb.AppendLine(":wait");
                sb.AppendLine("tasklist /FI \"IMAGENAME eq " + name + "\" 2>nul | find /I \"" + name + "\" >nul");
                sb.AppendLine("if not errorlevel 1 (");
                sb.AppendLine("  timeout /t 1 /nobreak >nul");
                sb.AppendLine("  goto wait");
                sb.AppendLine(")");
                sb.AppendLine("copy /Y \"" + newExe + "\" \"" + exe + "\" >nul");
                sb.AppendLine("if errorlevel 1 (");
                sb.AppendLine("  start \"\" \"https://github.com/zoesion/foxcolor/releases/latest\"");
                sb.AppendLine(") else (");
                sb.AppendLine("  start \"\" \"" + exe + "\"");
                sb.AppendLine(")");
                sb.AppendLine("del \"" + newExe + "\" >nul");
                sb.AppendLine("del \"%~f0\"");
                File.WriteAllText(bat, sb.ToString(), Encoding.Default);
                var psi = new ProcessStartInfo("cmd.exe", "/c \"" + bat + "\"");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WorkingDirectory = Path.GetTempPath();
                Process.Start(psi);
                return true;
            }
            catch (Exception ex) { err = ex.GetType().Name + ": " + ex.Message; return false; }
        }
    }

    static class Hdr
    {
        [StructLayout(LayoutKind.Sequential)]
        struct LUID { public uint LowPart; public int HighPart; }

        [StructLayout(LayoutKind.Sequential)]
        struct RATIONAL { public uint Numerator; public uint Denominator; }

        [StructLayout(LayoutKind.Sequential)]
        struct PATH_SOURCE_INFO { public LUID adapterId; public uint id; public uint modeInfoIdx; public uint statusFlags; }

        [StructLayout(LayoutKind.Sequential)]
        struct PATH_TARGET_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint outputTechnology;
            public uint rotation;
            public uint scaling;
            public RATIONAL refreshRate;
            public uint scanLineOrdering;
            [MarshalAs(UnmanagedType.Bool)] public bool targetAvailable;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PATH_INFO { public PATH_SOURCE_INFO sourceInfo; public PATH_TARGET_INFO targetInfo; public uint flags; }

        [StructLayout(LayoutKind.Sequential, Size = 48)]
        struct MODE_UNION { }

        [StructLayout(LayoutKind.Sequential)]
        struct MODE_INFO { public uint infoType; public uint id; public LUID adapterId; public MODE_UNION mode; }

        [StructLayout(LayoutKind.Sequential)]
        struct DEVICE_INFO_HEADER { public uint type; public uint size; public LUID adapterId; public uint id; }

        [StructLayout(LayoutKind.Sequential)]
        struct ADVANCED_COLOR_INFO
        {
            public DEVICE_INFO_HEADER header;
            public uint value;
            public uint colorEncoding;
            public uint bitsPerColorChannel;
        }

        [DllImport("user32.dll")]
        static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPath, out uint numMode);
        [DllImport("user32.dll")]
        static extern int QueryDisplayConfig(uint flags, ref uint numPath, [Out] PATH_INFO[] paths,
            ref uint numMode, [Out] MODE_INFO[] modes, IntPtr topologyId);
        [DllImport("user32.dll")]
        static extern int DisplayConfigGetDeviceInfo(ref ADVANCED_COLOR_INFO info);

        const uint QDC_ONLY_ACTIVE_PATHS = 2;
        const uint INFO_GET_ADVANCED_COLOR_INFO = 9;
        const uint OUTPUT_TECH_INTERNAL = 0x80000000;

        static bool _cached;
        static DateTime _at = DateTime.MinValue;

        public static bool ForceOn;

        public static bool IsEnabled()
        {
            if (ForceOn) return true;
            if ((DateTime.Now - _at).TotalSeconds < 5) return _cached;
            _at = DateTime.Now;
            try { _cached = Query(); } catch { _cached = false; }
            return _cached;
        }

        static bool Query()
        {
            uint np, nm;
            if (GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out np, out nm) != 0) return false;
            if (np == 0) return false;
            var paths = new PATH_INFO[np];
            var modes = new MODE_INFO[nm];
            if (QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref np, paths, ref nm, modes, IntPtr.Zero) != 0) return false;
            if (np == 0) return false;

            int pick = 0;
            for (int i = 0; i < np; i++)
                if (paths[i].targetInfo.outputTechnology == OUTPUT_TECH_INTERNAL) { pick = i; break; }

            var info = new ADVANCED_COLOR_INFO();
            info.header.type = INFO_GET_ADVANCED_COLOR_INFO;
            info.header.size = (uint)Marshal.SizeOf(typeof(ADVANCED_COLOR_INFO));
            info.header.adapterId = paths[pick].targetInfo.adapterId;
            info.header.id = paths[pick].targetInfo.id;
            if (DisplayConfigGetDeviceInfo(ref info) != 0) return false;
            return (info.value & 2u) != 0;   // bit1 = advancedColorEnabled
        }
    }

    static class Diag
    {
        public static void Run()
        {
            var sb = new StringBuilder();
            sb.AppendLine("FoxColor V" + Program.Version + " diag");
            sb.AppendLine("time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("data: " + Paths.DataDir());
            sb.AppendLine("exe: " + Paths.ExePath());
            sb.AppendLine();

            PanelInfo p = null;
            try { p = PanelInfo.Load(); } catch { }
            if (p != null)
            {
                sb.AppendLine("panel: " + p.Manufacturer + " " + p.Model
                    + "  product=0x" + p.ProductCode.ToString("X4")
                    + "  serial=" + (string.IsNullOrEmpty(p.Serial) ? "-" : p.Serial)
                    + "  size=" + p.SizeInch()
                    + "  gamma=" + p.Gamma.ToString("0.00")
                    + "  year=" + p.Year + "  edid=" + p.EdidSize + "B");
                sb.AppendLine("mode: " + p.Resolution() + " @ " + p.CurRefresh + "Hz");
                sb.AppendLine("gpu: " + p.Gpu);
            }
            sb.AppendLine();

            Icc.InitDevice();
            sb.AppendLine("device: " + Icc.Device);
            sb.AppendLine("hdr: " + (Hdr.IsEnabled() ? "on" : "off"));
            sb.AppendLine("icc: " + Icc.Current());
            sb.AppendLine("icc-inst: " + Icc.DebugInfo());
            var profs = Icc.List();
            sb.AppendLine("profiles: " + profs.Count);
            for (int i = 0; i < profs.Count; i++) sb.AppendLine("  " + profs[i]);
            sb.AppendLine();

            ushort[] ramp = Gamma.Read();
            sb.AppendLine("ramp: readable=" + (ramp != null) + " identity=" + (ramp != null && Gamma.IsIdentity(ramp)));
            string mode = "srgb";
            try
            {
                string mp = Path.Combine(Paths.DataDir(), "last.txt");
                if (File.Exists(mp)) mode = File.ReadAllText(mp).Trim();
            }
            catch { }
            sb.AppendLine("saved mode: " + mode);
            if (ramp != null)
            {
                ushort[] exp = Modes.BuildRamp(Modes.Get(mode));
                sb.AppendLine("ramp vs saved mode: maxdiff=" + Gamma.MaxDiff(ramp, exp));
            }
            sb.AppendLine();

            string nv = Clamp.NvidiaVersion(Clamp.DriverVersion());
            string tool = Clamp.FindTool();
            string toolName = tool == null ? "" : Path.GetFileName(tool);
            sb.AppendLine("nvidia driver: " + nv + (Clamp.DriverWarn(nv, toolName) ? "  (有已知问题)" : ""));
            sb.AppendLine("clamp tool: " + (tool == null ? "未安装" : tool));
            sb.AppendLine("clamp running: " + Clamp.IsRunning());
            sb.AppendLine("clamp auto: " + (Config.ClampAuto ? "on" : "off") + " preset=" + (Config.ClampPreset == "" ? "(none)" : Config.ClampPreset));
            sb.AppendLine("autostart: " + (Autostart.IsOn() ? "on" : "off"));
            sb.AppendLine("runkey: " + ReadRunKey());
            sb.AppendLine();

            string tail = Log.Tail(12);
            sb.AppendLine("log tail:");
            sb.AppendLine(tail);

            string text = sb.ToString();
            Console.WriteLine(text);
            try
            {
                Directory.CreateDirectory(Paths.DataDir());
                File.WriteAllText(Path.Combine(Paths.DataDir(), "diag.txt"), text, Encoding.UTF8);
            }
            catch { }
        }

        static string ReadRunKey()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (k == null) return "(no key)";
                    object v = k.GetValue("FoxColor");
                    return v == null ? "(none)" : v.ToString();
                }
            }
            catch { return "(err)"; }
        }
    }
}



































































































































