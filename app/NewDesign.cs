using System;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;

namespace HardwareAgent;

/* 新しい設計を始める: 名前と置き場所を聞き、<置き場所>\<名前> を作って、
   exe に埋め込んだ template/ の物（CLAUDE.md・AGENTS.md・README.md）と、<名前>.haproj（タブ無し）を書き出す。
   できたフォルダの道を返す（やめたら null）。 */
static class NewDesign
{
    // 埋め込んだ名前（csproj の LogicalName）と、書き出す名前
    static readonly (string Res, string File)[] Files =
    {
        ("template/CLAUDE.md", "CLAUDE.md"),
        ("template/AGENTS.md", "AGENTS.md"),
        ("template/README.md", "README.md"),
    };

    // タブの無いプロジェクトファイル。AI が形を出すとき、ここに tabs を書き足す（決まりの §2）
    internal static string Project(string name) =>
        new JsonObject
        {
            ["format"] = "hardwareagent-project",
            ["version"] = 2,
            ["title"] = name,
            ["units"] = "mm",
            ["up"] = "z",
            ["tabs"] = new JsonArray(),
        }.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n";

    public static string? Ask(Window owner)
    {
        // 置き場所の既定はユーザーのフォルダの下の HardwareAgent（ドキュメントは OneDrive に同期されていることがあるので使わない）
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var place = Path.Combine(home, "HardwareAgent");
        var name = new TextBox { Text = Lang.T("新しい設計", "New design"), Margin = new Thickness(0, 4, 0, 12), Padding = new Thickness(4, 2, 4, 2) };
        var placeText = new TextBlock { Text = place, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        var change = new Button { Content = Lang.T("変える", "Change"), Padding = new Thickness(10, 2, 10, 2), Margin = new Thickness(8, 0, 0, 0) };
        var ok = new Button { Content = Lang.T("作る", "Create"), IsDefault = true, Padding = new Thickness(16, 3, 16, 3) };
        var cancel = new Button { Content = Lang.T("やめる", "Cancel"), IsCancel = true, Padding = new Thickness(16, 3, 16, 3), Margin = new Thickness(8, 0, 0, 0) };

        var placeRow = new DockPanel { Margin = new Thickness(0, 4, 0, 16) };
        DockPanel.SetDock(change, Dock.Right);
        placeRow.Children.Add(change);
        placeRow.Children.Add(placeText);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok); buttons.Children.Add(cancel);
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = Lang.T("設計の名前（フォルダの名前になります）", "Design name (becomes the folder name)") });
        panel.Children.Add(name);
        panel.Children.Add(new TextBlock { Text = Lang.T("置き場所", "Location") });
        panel.Children.Add(placeRow);
        panel.Children.Add(buttons);

        var title = Lang.T("新しい設計を始める", "Start a new design");
        var dlg = new Window
        {
            Title = title, Owner = owner, Content = panel, Width = 520, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,
        };
        string? made = null;
        change.Click += (_, _) =>
        {
            var f = new Microsoft.Win32.OpenFolderDialog { Title = Lang.T("設計を置く場所", "Where to put the design"), InitialDirectory = Directory.Exists(place) ? place : home };
            if (f.ShowDialog(dlg) == true) { place = f.FolderName; placeText.Text = place; }
        };
        ok.Click += (_, _) =>
        {
            var n = name.Text.Trim();
            if (n == "" || n == "." || n == ".." || n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                MessageBox.Show(dlg, Lang.T("名前に使えない文字があります（\\ / : * ? \" < > | など）。", "The name has characters that cannot be used (\\ / : * ? \" < > | etc.)."), title);
                return;
            }
            var dir = Path.Combine(place, n);
            if (Directory.Exists(dir) && Directory.EnumerateFileSystemEntries(dir).Any())
            {
                MessageBox.Show(dlg, Lang.T("同じ名前のフォルダがあり、中に物があります。別の名前にしてください。\n", "A folder with this name already exists and is not empty. Please choose another name.\n") + dir, title);
                return;
            }
            try
            {
                Directory.CreateDirectory(dir);
                foreach (var (res, file) in Files)
                    File.WriteAllBytes(Path.Combine(dir, file), MainWindow.Resource(res) ?? throw new InvalidOperationException(res + Lang.T(" が exe に入っていません", " is missing from the exe")));
                File.WriteAllText(Path.Combine(dir, n + ".haproj"), Project(n));
            }
            catch (Exception ex)
            {
                MessageBox.Show(dlg, Lang.T("フォルダを作れませんでした: ", "Could not create the folder: ") + ex.Message, title);
                return;
            }
            made = dir;
            dlg.DialogResult = true;
        };
        name.Loaded += (_, _) => { name.Focus(); name.SelectAll(); };
        dlg.ShowDialog();
        return made;
    }
}
