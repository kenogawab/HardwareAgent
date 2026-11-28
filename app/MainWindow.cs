using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace HardwareAgent;

/* パソコンの窓。
   - 中身: 埋め込んだ viewer/index.html を https://hwa.example/index.html として見せる。
     同じ所の STL・SVG・CSV・PNG・Markdown などは、開いたフォルダから返す（サーバ・ポートは使わない。WebResourceRequested で返す）
   - プロジェクトファイル: viewer が読む project.json には、フォルダの <名前>.haproj を返す
   - three.js: viewer が読みに行く CDN の 3 つの URL を、同梱した r128 で返す（ネットが無くても動く。index.html は変えない）
   - 印: viewer の {type:"marks", marks} を marks.json に書く。{type:"ready"} が来たら marks.json を返す
   - .haproj・タブのファイル（STL・SVG・CSV・PNG・Markdown）が変わったら、少し待って読み直す
   - marks.json が変わったら（AI が直した印を消したときなど）、読み直さずに印だけ viewer へ送り直す。
     窓が持っている古い印を、次に印を付けたときに書き戻さないため
   - .haproj を引数で開ける（「プログラムから開く」・ダブルクリック）。結び付けは「.haproj をこの窓で開く」を押したときだけ HKCU に書く（Associate.cs）
   - 新しい設計を始める: 名前と置き場所を聞き、埋め込んだ template/ を書き出して開く（NewDesign.cs）。
     タブがまだ無いときは、viewer が ?folder=<道> を見て「まだ形がありません」と道・コマンドを出す。形があるときも、印の欄に AI を開くコマンドを出す
   - 言語: 上の帯の右のボタンで日本語と English を切り替える（Lang.cs）。窓の文を変え、viewer を ?lang= を付けて開き直す */
public sealed class MainWindow : Window
{
    const string Origin = "https://hwa.example";
    static readonly string[] CdnUrls =
    {
        "https://cdnjs.cloudflare.com/ajax/libs/three.js/r128/three.min.js",
        "https://cdn.jsdelivr.net/npm/three@0.128.0/examples/js/loaders/STLLoader.js",
        "https://cdn.jsdelivr.net/npm/three@0.128.0/examples/js/controls/OrbitControls.js",
    };
    internal static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HardwareAgent");
    static readonly string LastFile = Path.Combine(DataDir, "last-folder.txt");

    static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // フォルダを窓に落としたとき、WebView2 がそのファイルを開いてしまわないように止め、パスを窓へ渡す
    const string DropScript = @"
addEventListener('dragover', (e) => { e.preventDefault(); e.dataTransfer.dropEffect = 'copy'; });
addEventListener('drop', (e) => {
  e.preventDefault();
  if (e.dataTransfer.files.length && window.chrome && chrome.webview && chrome.webview.postMessageWithAdditionalObjects)
    chrome.webview.postMessageWithAdditionalObjects('hwa-drop', e.dataTransfer.files);
});";

    readonly WebView2 web = new();
    readonly TextBlock pathText = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
    readonly TextBlock errorText = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(24), FontSize = 15, Visibility = Visibility.Collapsed };
    readonly Button openBtn = new() { Padding = new Thickness(10, 3, 10, 3) };
    readonly Button createBtn = new() { Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(6, 0, 0, 0) };
    readonly Button assocBtn = new() { Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(6, 0, 0, 0) };
    readonly Button langBtn = new() { Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(6, 0, 0, 0), ToolTip = "Language / 言語" };
    Func<string>? error;  // 出している誤りの文（言語を変えたら出し直す）
    readonly DispatcherTimer reloadTimer = new() { Interval = TimeSpan.FromMilliseconds(800) };
    readonly DispatcherTimer marksTimer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    static readonly string[] TabFiles = { ".haproj", ".stl", ".svg", ".csv", ".png", ".jpg", ".jpeg", ".md" };
    CoreWebView2Environment? env;
    FileSystemWatcher? watcher;
    string? folder;
    string? project;      // 開いた .haproj（引数・ドロップで決まったとき）。null ならフォルダの中を探す
    string? marksWritten; // この窓が最後に書いた marks.json の中身（自分の書き込みを送り返さないため）

    public MainWindow(string? start)
    {
        Title = "HardwareAgent";
        Width = 1280; Height = 820;
        AllowDrop = true;

        openBtn.Click += (_, _) =>
        {
            var dlg = new Microsoft.Win32.OpenFolderDialog { Title = Lang.T("設計のフォルダ", "Design folder") };
            if (dlg.ShowDialog(this) == true) OpenFolder(dlg.FolderName);
        };
        createBtn.Click += (_, _) => { if (NewDesign.Ask(this) is string made) OpenFolder(made); };
        assocBtn.Click += (_, _) => Associate.Ask(this);
        // 言語の切り替え: 「.haproj をこの窓で開くようにする」の右（DockPanel は先に右へ置いた物ほど右端）。
        // ボタンには切り替え先の言語の名前を出す（日本語のときは English、英語のときは 日本語）
        langBtn.Click += (_, _) =>
        {
            Lang.Set(!Lang.En);
            Relabel();
            if (error != null) errorText.Text = error();
            web.CoreWebView2?.Navigate(PageUrl());
        };
        var bar = new DockPanel { Margin = new Thickness(8, 6, 8, 6), LastChildFill = true };
        DockPanel.SetDock(openBtn, Dock.Left);
        DockPanel.SetDock(createBtn, Dock.Left);
        DockPanel.SetDock(langBtn, Dock.Right);
        DockPanel.SetDock(assocBtn, Dock.Right);
        bar.Children.Add(openBtn);
        bar.Children.Add(createBtn);
        bar.Children.Add(langBtn);
        bar.Children.Add(assocBtn);
        bar.Children.Add(pathText);

        var body = new Grid();
        body.Children.Add(web);
        body.Children.Add(errorText);
        var root = new DockPanel();
        DockPanel.SetDock(bar, Dock.Top);
        root.Children.Add(bar);
        root.Children.Add(body);
        Content = root;

        // 上の帯（WPF の所）へのドロップ。3D の所へのドロップは DropScript が受ける
        DragOver += (_, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
        Drop += (_, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] p && p.Length > 0) OpenPath(p[0]); };

        reloadTimer.Tick += (_, _) => { reloadTimer.Stop(); web.CoreWebView2?.Reload(); };
        marksTimer.Tick += (_, _) => { marksTimer.Stop(); SendMarks(false); };

        // 引数: フォルダか .haproj（「プログラムから開く」で渡る）。無ければ始めの画面（前回の設計は自動で開かず、始めの画面のボタンで開く）
        if (start != null && File.Exists(start) && IsProject(start)) { project = Path.GetFullPath(start); folder = Path.GetDirectoryName(project); }
        else folder = start;
        if (folder != null && !Directory.Exists(folder)) { folder = null; project = null; }
        if (folder != null) folder = Path.GetFullPath(folder);
        Relabel();
        Loaded += async (_, _) => await Start();
        Closed += (_, _) => watcher?.Dispose();
    }

    async System.Threading.Tasks.Task Start()
    {
        try
        {
            env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(DataDir, "WebView2"));
            await web.EnsureCoreWebView2Async(env);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            ShowError(() => Lang.T(
                "WebView2 ランタイムが見つかりません。Windows 10/11 には普通は入っています。\n" +
                "入っていない場合は、Microsoft の「WebView2 Runtime」（Evergreen）を入れてから、もう一度開いてください。\n",
                "The WebView2 Runtime was not found. It is normally included in Windows 10/11.\n" +
                "If it is missing, install Microsoft's \"WebView2 Runtime\" (Evergreen), then open this window again.\n") +
                "https://developer.microsoft.com/microsoft-edge/webview2/");
            return;
        }
        catch (Exception ex)
        {
            ShowError(() => Lang.T("3D の所を開けませんでした: ", "Could not open the 3D view: ") + ex.Message);
            return;
        }

        var core = web.CoreWebView2;
        core.AddWebResourceRequestedFilter(Origin + "/*", CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.All);
        foreach (var u in CdnUrls) core.AddWebResourceRequestedFilter(u, CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.All);
        core.WebResourceRequested += OnRequest;
        core.WebMessageReceived += OnMessage;
        // 文書（Markdown）のリンクは、窓の中でなく既定のブラウザで開く
        core.NewWindowRequested += (_, e) =>
        {
            e.Handled = true;
            if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var u) && (u.Scheme == "https" || u.Scheme == "http"))
                try { Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true }); } catch { /* 開けなくても窓は続ける */ }
        };
        await core.AddScriptToExecuteOnDocumentCreatedAsync(DropScript);
        Watch();
        core.Navigate(PageUrl());
    }

    // viewer は、この道を AI を開くコマンドに使う（タブが無いときは「まだ形がありません」の所にも出す）。lang は窓の文の言語
    string PageUrl() => Origin + "/index.html?lang=" + Lang.Code + (folder == null ? "" : "&folder=" + Uri.EscapeDataString(folder));

    // 窓（WPF）の文を今の言語で出す
    void Relabel()
    {
        openBtn.Content = Lang.T("フォルダを開く", "Open folder");
        createBtn.Content = Lang.T("新しい設計を始める", "Start a new design");
        assocBtn.Content = Lang.T(".haproj をこの窓で開くようにする", "Open .haproj files with this window");
        langBtn.Content = Lang.En ? "日本語" : "English";
        ShowPath();
    }

    void OpenPath(string p)
    {
        if (Directory.Exists(p)) OpenFolder(p);
        else if (File.Exists(p) && Path.GetDirectoryName(p) is string d) OpenFolder(d, IsProject(p) ? p : null);
    }

    static bool IsProject(string p) => p.EndsWith(".haproj", StringComparison.OrdinalIgnoreCase);

    void OpenFolder(string p, string? proj = null)
    {
        folder = Path.GetFullPath(p);
        project = proj == null ? null : Path.GetFullPath(proj);
        marksWritten = null;
        try { Directory.CreateDirectory(DataDir); File.WriteAllText(LastFile, folder); } catch { /* 覚えられなくても開く */ }
        ShowPath();
        Watch();
        web.CoreWebView2?.Navigate(PageUrl());
    }

    void ShowPath()
    {
        pathText.Text = folder ?? Lang.T("新しい設計を始めるか、設計のフォルダを開いてください（この窓へ落としても開けます）",
                                         "Start a new design, or open a design folder (you can also drop it onto this window)");
        Title = folder == null ? "HardwareAgent" : Path.GetFileName(folder.TrimEnd('\\', '/')) + " — HardwareAgent";
    }

    void ShowError(Func<string> msg)
    {
        error = msg;
        errorText.Text = msg();
        errorText.Visibility = Visibility.Visible;
        web.Visibility = Visibility.Collapsed;
    }

    static string? ReadLast()
    {
        try { return File.Exists(LastFile) ? File.ReadAllText(LastFile).Trim() : null; } catch { return null; }
    }

    // AI が計算し直して .haproj・タブのファイルを書いたら、少し待ってから読み直す（書き終わるのを待つ）。
    // marks.json は読み直さず、印だけ送り直す
    void Watch()
    {
        watcher?.Dispose(); watcher = null;
        if (folder == null) return;
        watcher = new FileSystemWatcher(folder) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size };
        FileSystemEventHandler h = (_, e) => Changed(e.Name);
        watcher.Changed += h; watcher.Created += h; watcher.Deleted += h;
        watcher.Renamed += (_, e) => { Changed(e.Name); Changed(e.OldName); };
        watcher.EnableRaisingEvents = true;
    }

    void Changed(string? name)
    {
        if (name == null) return;
        if (name.Equals("marks.json", StringComparison.OrdinalIgnoreCase))
        {
            Dispatcher.BeginInvoke(() => { marksTimer.Stop(); marksTimer.Start(); });
            return;
        }
        if (!name.Equals("project.json", StringComparison.OrdinalIgnoreCase)
            && !TabFiles.Any(x => name.EndsWith(x, StringComparison.OrdinalIgnoreCase))) return;
        Dispatcher.BeginInvoke(() => { reloadTimer.Stop(); reloadTimer.Start(); });
    }

    // viewer の project.json に返す物: フォルダに project.json があればそれ、無ければ開いた .haproj か、フォルダの *.haproj
    // （1 つのはず。いくつもあるときはフォルダと同じ名前の物、無ければ名前の順で最初の物）
    string? ProjectFile()
    {
        if (folder == null) return null;
        var plain = Path.Combine(folder, "project.json");
        if (File.Exists(plain)) return plain;
        if (project != null && File.Exists(project)) return project;
        var all = Directory.GetFiles(folder, "*.haproj").Where(IsProject).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray();
        var same = Path.Combine(folder, Path.GetFileName(folder.TrimEnd('\\', '/')) + ".haproj");
        return all.FirstOrDefault(f => string.Equals(f, same, StringComparison.OrdinalIgnoreCase)) ?? all.FirstOrDefault();
    }

    static byte[]? ReadShared(string full)
    {
        try
        {
            using var fs = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var ms = new MemoryStream();
            fs.CopyTo(ms);
            return ms.ToArray();
        }
        catch { return null; }
    }

    // marks.json を viewer へ送る。force でないときは、この窓が書いた物と同じなら送らない（自分の書き込みの知らせ）
    void SendMarks(bool force)
    {
        if (folder == null || web.CoreWebView2 == null) return;
        var file = Path.Combine(folder, "marks.json");
        string text;
        if (File.Exists(file))
        {
            var b = ReadShared(file);
            if (b == null) { marksTimer.Start(); return; }  // 書いている途中。少し後でもう一度
            text = Encoding.UTF8.GetString(b);
        }
        else text = "[]";
        if (!force && text == marksWritten) return;
        JsonArray marks;
        try { marks = JsonNode.Parse(text) as JsonArray ?? new JsonArray(); }
        catch { return; }  // 書きかけ・壊れた marks.json は送らない（次の変化を待つ）
        web.CoreWebView2.PostWebMessageAsJson(new JsonObject { ["type"] = "marks", ["marks"] = marks }.ToJsonString());
    }

    void OnRequest(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        var uri = new Uri(e.Request.Uri);
        byte[]? bytes = null;
        string type = "application/octet-stream";

        if (CdnUrls.Contains(uri.GetLeftPart(UriPartial.Path)))
        {
            bytes = Resource(Path.GetFileName(uri.AbsolutePath));
            type = "text/javascript; charset=utf-8";
        }
        else if (uri.Host == "hwa.example")
        {
            var rel = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'));
            if (rel == "" || rel == "index.html")
            {
                // index.html は doctype を持たないので、ここで足す
                var head = folder == null ? StartPage() : "<!doctype html><meta charset=\"utf-8\">\n";
                bytes = Encoding.UTF8.GetBytes(head + (folder == null ? "" : Encoding.UTF8.GetString(Resource("index.html")!)));
                type = "text/html; charset=utf-8";
            }
            else if (folder != null)
            {
                var full = rel.Equals("project.json", StringComparison.OrdinalIgnoreCase) ? ProjectFile() : Path.GetFullPath(Path.Combine(folder, rel));
                var inside = full != null && full.StartsWith(folder.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
                if (inside && File.Exists(full))
                {
                    bytes = ReadShared(full!);
                    type = Path.GetExtension(full!).ToLowerInvariant() switch
                    {
                        ".json" or ".haproj" => "application/json; charset=utf-8",
                        ".txt" => "text/plain; charset=utf-8",
                        ".md" => "text/markdown; charset=utf-8",
                        ".csv" => "text/csv; charset=utf-8",
                        ".svg" => "image/svg+xml",
                        ".png" => "image/png",
                        ".jpg" or ".jpeg" => "image/jpeg",
                        _ => "application/octet-stream",
                    };
                }
            }
        }

        if (env == null) return;
        var headers = $"Content-Type: {type}\r\nCache-Control: no-store";
        e.Response = bytes == null
            ? env.CreateWebResourceResponse(null, 404, "Not Found", headers)
            : env.CreateWebResourceResponse(new MemoryStream(bytes), 200, "OK", headers);
    }

    // 前回の設計を開くボタン。前に開いたフォルダがまだあるときだけ出す
    static string LastButton()
    {
        var last = ReadLast();
        if (last == null || !Directory.Exists(last)) return "";
        var name = WebUtility.HtmlEncode(Path.GetFileName(last.TrimEnd('\\', '/')));
        var label = Lang.T("前回の設計を開く: ", "Open the last design: ") + name;
        return "<p><button style=\"font:inherit;padding:6px 14px;border-radius:7px;border:1px solid #1f5fa8;background:#1f5fa8;color:#fff;cursor:pointer\" onclick=\"chrome.webview.postMessage({type:'open-last'})\">" + label + "</button></p>";
    }

    static string StartPage() => @"<!doctype html><meta charset=""utf-8""><title>HardwareAgent</title>
<style>body{font-family:'Yu Gothic UI',system-ui,sans-serif;background:#eef1f4;color:#1d2530;display:grid;place-items:center;height:100vh;margin:0}
@media (prefers-color-scheme: dark){body{background:#12161c;color:#e6ebf1}}div{max-width:36em;padding:16px;line-height:1.7}</style>
" + Lang.T(@"<div lang=""ja""><h1 style=""font-size:20px"">設計を始めるか、開いてください</h1>
<p>初めてなら、上の「新しい設計を始める」を押して、名前と置き場所を決めてください。設計のフォルダができます。</p>
<p>前に作った設計は「フォルダを開く」で開くか、この窓へフォルダを落としてください。</p>" + LastButton() + "</div>",
@"<div lang=""en""><h1 style=""font-size:20px"">Start or open a design</h1>
<p>If this is your first time, press “Start a new design” above and choose a name and a place. A design folder will be created.</p>
<p>To open a design you made before, use “Open folder” or drop the folder onto this window.</p>" + LastButton() + "</div>");

    internal static byte[]? Resource(string name)
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (s == null) return null;
        using var ms = new MemoryStream();
        s.CopyTo(ms);
        return ms.ToArray();
    }

    void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!e.Source.StartsWith(Origin + "/", StringComparison.Ordinal)) return;
        JsonNode? msg;
        try { msg = JsonNode.Parse(e.WebMessageAsJson); } catch { return; }

        // DropScript から: 落とされたフォルダ（またはファイルのあるフォルダ）を開く
        if (msg is JsonValue v && v.TryGetValue(out string? s) && s == "hwa-drop")
        {
            var f = e.AdditionalObjects?.OfType<CoreWebView2File>().FirstOrDefault();
            if (f != null) OpenPath(f.Path);
            return;
        }
        // 始めの画面の「前回の設計を開く」
        if (msg is JsonObject m0 && (string?)m0["type"] == "open-last")
        {
            var last = ReadLast();
            if (last != null && Directory.Exists(last)) OpenFolder(last);
            return;
        }
        if (folder == null || msg is not JsonObject o) return;
        var marksFile = Path.Combine(folder, "marks.json");
        var type = (string?)o["type"];

        if (type == "ready") SendMarks(true);
        else if (type == "marks" && o["marks"] is JsonArray arr)
        {
            var text = arr.ToJsonString(Pretty) + "\n";
            try { marksWritten = text; File.WriteAllText(marksFile, text); }
            catch (Exception ex) { MessageBox.Show(this, Lang.T("marks.json に書けませんでした: ", "Could not write marks.json: ") + ex.Message, "HardwareAgent"); }
        }
    }
}
