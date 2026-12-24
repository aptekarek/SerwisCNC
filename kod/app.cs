using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[ComVisible(true)]
public class Bridge {
    MainForm main;
    public Bridge(MainForm m) { main = m; }
    public string Ping() { return "ok"; }
    public string Load(string key) {
        string f = Path.Combine(Program.Dir, Path.GetFileName(key) + ".json");
        return File.Exists(f) ? File.ReadAllText(f) : "";
    }
    public void Save(string key, string value) {
        string f = Path.Combine(Program.Dir, Path.GetFileName(key) + ".json");
        File.WriteAllText(f + ".tmp", value);
        if (File.Exists(f)) File.Replace(f + ".tmp", f, f + ".bak"); else File.Move(f + ".tmp", f);
    }
    public string ExportFile(string text, string name) {
        using (SaveFileDialog d = new SaveFileDialog()) {
            d.FileName = name; d.Filter = "Kopia Serwis CNC (*.json)|*.json";
            if (d.ShowDialog(main) != DialogResult.OK) return "";
            try { File.WriteAllText(d.FileName, text); return d.FileName; }
            catch (Exception ex) { MessageBox.Show(main, "Nie udało się zapisać: " + ex.Message); return ""; }
        }
    }
    public string ImportFile() {
        using (OpenFileDialog d = new OpenFileDialog()) {
            d.Filter = "Kopia (*.json;*.txt)|*.json;*.txt|Wszystkie pliki|*.*";
            if (d.ShowDialog(main) != DialogResult.OK) return "";
            try { return File.ReadAllText(d.FileName); }
            catch (Exception ex) { MessageBox.Show(main, "Nie udało się odczytać: " + ex.Message); return ""; }
        }
    }
    public void SavePdf(string report, string name) {
        try {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SerwisCNC Raporty");
            Directory.CreateDirectory(dir);
            string f = Path.Combine(dir, Path.GetFileName(name) + " " + DateTime.Now.ToString("HH-mm-ss") + ".pdf");
            Pdf.Write(f, report);
            try { System.Diagnostics.Process.Start(f); }
            catch (Exception) { MessageBox.Show(main, "PDF zapisany, ale brak programu do otwarcia:\n" + f); }
        } catch (Exception ex) { MessageBox.Show(main, "Nie udało się utworzyć PDF: " + ex.Message); }
    }
    public bool GetAutostart() { return !File.Exists(Program.NoAuto); }
    public void SetAutostart(bool on) {
        if (on) File.Delete(Program.NoAuto); else File.WriteAllText(Program.NoAuto, "");
        Program.ApplyAutostart();
    }
    public void Quit() { main.BeginInvoke((MethodInvoker)delegate { main.Exit(); }); }
    public string GetVersion() { return Program.Version; }

    static System.Net.WebClient Client() {
        System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; // TLS 1.2
        System.Net.WebClient c = new System.Net.WebClient();
        c.Headers.Add("User-Agent", "SerwisCNC/" + Program.Version);
        c.Encoding = System.Text.Encoding.UTF8;
        return c;
    }
    static bool GoodRepo(string repo) {
        return System.Text.RegularExpressions.Regex.IsMatch(repo, @"^[A-Za-z0-9-]+/[A-Za-z0-9._-]+$");
    }
    void Answer(string json, bool manual, string error) {
        if (!main.IsDisposed && main.Page != null) main.Page.InvokeScript("updateResult", new object[] { json, manual, error });
    }
    public void CheckUpdate(string repo, bool manual) {
        if (!GoodRepo(repo)) return;
        try {
            System.Net.WebClient c = Client();
            c.DownloadStringCompleted += delegate(object o, System.Net.DownloadStringCompletedEventArgs e) {
                if (e.Error != null) Answer("", manual, e.Error.Message); else Answer(e.Result, manual, "");
                c.Dispose();
            };
            c.DownloadStringAsync(new Uri("https://api.github.com/repos/" + repo + "/releases?per_page=30"));
        } catch (Exception ex) { Answer("", manual, ex.Message); }
    }

    bool downloading;
    public void InstallUpdate(string repo, string url) {
        /* tylko pliki z wydań ustawionego repozytorium */
        if (downloading || !GoodRepo(repo) ||
            !url.StartsWith("https://github.com/" + repo + "/releases/download/", StringComparison.OrdinalIgnoreCase)) return;
        string exe = Application.ExecutablePath, fresh = exe + ".new", old = exe + ".old";
        try {
            System.Net.WebClient c = Client();
            c.DownloadFileCompleted += delegate(object o, System.ComponentModel.AsyncCompletedEventArgs e) {
                downloading = false;
                c.Dispose();
                try {
                    if (e.Error != null) throw e.Error;
                    byte[] b = File.ReadAllBytes(fresh);
                    if (b.Length < 10000 || b[0] != 'M' || b[1] != 'Z') throw new Exception("pobrany plik nie jest programem");
                    if (File.Exists(old)) File.Delete(old);
                    File.Move(exe, old);
                    try { File.Move(fresh, exe); }
                    catch (Exception) { File.Move(old, exe); throw; }
                    System.Diagnostics.Process.Start(exe, "--updated");
                    main.Exit();
                } catch (Exception ex) { MessageBox.Show(main, "Aktualizacja nieudana: " + ex.Message); }
            };
            downloading = true;
            c.DownloadFileAsync(new Uri(url), fresh);
        } catch (Exception ex) { downloading = false; MessageBox.Show(main, "Aktualizacja nieudana: " + ex.Message); }
    }

    public void Alarm(string title, string body) { main.ShowAlarm(title, body); }
}

public class MainForm : Form {
    WebBrowser web = new WebBrowser();
    NotifyIcon tray = new NotifyIcon();
    Form pop; TextBox popText;
    bool quit, startHidden;

    public MainForm(bool hidden) {
        startHidden = hidden;
        Text = "Serwis CNC";
        Size = new Size(1280, 850);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        if (hidden) { WindowState = FormWindowState.Minimized; Opacity = 0; }

        web.Dock = DockStyle.Fill;
        web.ObjectForScripting = new Bridge(this);
        web.AllowWebBrowserDrop = false;
        web.IsWebBrowserContextMenuEnabled = true;
        Controls.Add(web);

        ContextMenu menu = new ContextMenu();
        menu.MenuItems.Add("Otwórz", delegate { Open(); });
        menu.MenuItems.Add("Zamknij program", delegate { quit = true; Close(); });
        tray.Icon = Icon; tray.Text = "Serwis CNC"; tray.ContextMenu = menu; tray.Visible = true;
        tray.MouseClick += delegate(object o, MouseEventArgs ev) { if (ev.Button == MouseButtons.Left) Open(); };

        string page = Path.Combine(Program.Dir, "app.html");
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.html"))
        using (FileStream o = File.Create(page)) s.CopyTo(o);
        web.Navigate(page);
    }
    protected override void OnShown(EventArgs e) {
        base.OnShown(e);
        if (startHidden) { startHidden = false; Hide(); Opacity = 1; }
    }
    public HtmlDocument Page { get { return web.Document; } }
    public void Exit() { quit = true; Close(); }
    public void Open() {
        // po otwarciu z ikonki zawsze menu główne
        if (!Visible && web.Document != null) web.Document.InvokeScript("page", new object[] { "menu" });
        Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
    }
    protected override void WndProc(ref Message m) {
        if (m.Msg == Program.ShowMsg) Open();
        base.WndProc(ref m);
    }
    protected override void OnFormClosing(FormClosingEventArgs e) {
        if (!quit && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
        tray.Visible = false;
        base.OnFormClosing(e);
    }
    public void ShowAlarm(string title, string body) {
        if (pop == null || pop.IsDisposed) {
            pop = new Form();
            pop.Text = "PRZYPOMNIENIE O SERWISIE";
            pop.Size = new Size(480, 320);
            pop.StartPosition = FormStartPosition.CenterScreen;
            pop.TopMost = true; pop.MinimizeBox = false; pop.Icon = Icon;
            popText = new TextBox();
            popText.Multiline = true; popText.ReadOnly = true; popText.Dock = DockStyle.Fill;
            popText.ScrollBars = ScrollBars.Vertical;
            popText.BackColor = Color.FromArgb(255, 243, 214);
            popText.Font = new Font("Segoe UI", 13);
            Button ok = new Button();
            ok.Text = "OK"; ok.Dock = DockStyle.Bottom; ok.Height = 48;
            ok.Click += delegate { pop.Close(); };
            Button show = new Button();
            show.Text = "Otwórz program (ZROBIONE)"; show.Dock = DockStyle.Bottom; show.Height = 48;
            show.Click += delegate { pop.Close(); Open(); };
            pop.Controls.Add(popText); pop.Controls.Add(show); pop.Controls.Add(ok);
            pop.ActiveControl = ok;
        }
        popText.AppendText(title + "\r\n" + body.Replace("\n", "\r\n") + "\r\n\r\n");
        pop.Show(); pop.Activate();
    }
}

static class Program {
    public const string Version = "2.0";
    public static string Dir;
    public static int ShowMsg;
    [DllImport("user32.dll")] static extern int RegisterWindowMessage(string s);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

    public static string NoAuto { get { return Path.Combine(Dir, "bez-autostartu"); } }
    public static void ApplyAutostart() {
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) {
            if (File.Exists(NoAuto)) k.DeleteValue("SerwisCNC", false);
            else k.SetValue("SerwisCNC", "\"" + Application.ExecutablePath + "\" --hidden");
        }
    }

    [STAThread]
    static void Main(string[] args) {
        ShowMsg = RegisterWindowMessage("SerwisCNC_Show");
        bool first;
        Mutex mutex = new Mutex(false, "SerwisCNC_Mutex");
        /* po aktualizacji czekamy, aż stary program się zamknie */
        bool updated = Array.IndexOf(args, "--updated") >= 0;
        try { first = mutex.WaitOne(updated ? 20000 : 0); }
        catch (AbandonedMutexException) { first = true; }
        if (!first) { PostMessage((IntPtr)0xffff, ShowMsg, IntPtr.Zero, IntPtr.Zero); return; }
        Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SerwisCNC");
        Directory.CreateDirectory(Dir);
        try {
            string exe = Path.GetFileName(Application.ExecutablePath);
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Internet Explorer\Main\FeatureControl\FEATURE_BROWSER_EMULATION"))
                k.SetValue(exe, 11001, RegistryValueKind.DWord);
            ApplyAutostart();
        } catch (Exception) { }
        // stary skrót autostartu z wersji w przeglądarce otwierał okno na wierzchu
        try {
            File.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Serwis CNC.lnk"));
        } catch (Exception) { }
        try { File.Delete(Application.ExecutablePath + ".old"); } catch (Exception) { }
        Application.EnableVisualStyles();
        Application.Run(new MainForm(Array.IndexOf(args, "--hidden") >= 0));
        GC.KeepAlive(mutex);
    }
}
