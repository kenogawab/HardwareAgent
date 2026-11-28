using System;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;

namespace HardwareAgent;

/* .haproj をこの窓で開くようにする。押したときだけ、今の利用者の所（HKCU\Software\Classes）に結び付けを書く。
   管理者の権限は要らない。消すときは、下の 2 つのキーを regedit で消す（窓からは消さない・要ると分かったら足す）。 */
static class Associate
{
    const string Ext = ".haproj";
    const string ProgId = "HardwareAgent.Project";

    [DllImport("shell32.dll")]
    static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);

    public static void Ask(Window owner)
    {
        var exe = Environment.ProcessPath;
        if (exe == null) { MessageBox.Show(owner, Lang.T("この窓の exe の場所が分かりませんでした。", "Could not find where this window's exe is."), "HardwareAgent"); return; }
        var ok = MessageBox.Show(owner,
            Lang.T(".haproj のファイルをダブルクリックしたとき、この窓で開くようにします。\n\n書く所（今の利用者の所だけ）:\n",
                   "Double-clicking a .haproj file will open it in this window.\n\nWhere it is written (current user only):\n") +
            @"  HKEY_CURRENT_USER\Software\Classes\.haproj" + "\n" +
            @"  HKEY_CURRENT_USER\Software\Classes\" + ProgId + "\n\n" +
            Lang.T("開く exe:\n  ", "Exe that opens it:\n  ") + exe + "\n\n" +
            Lang.T("exe を別の場所へ動かしたら、もう一度押してください。よいですか？", "If you move the exe somewhere else, press this again. OK?"),
            Lang.T(".haproj をこの窓で開くようにする", "Open .haproj files with this window"), MessageBoxButton.OKCancel, MessageBoxImage.Question);
        if (ok != MessageBoxResult.OK) return;
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + Ext)) k.SetValue("", ProgId);
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + ProgId))
            {
                k.SetValue("", Lang.T("HardwareAgent の設計", "HardwareAgent design"));
                using (var i = k.CreateSubKey("DefaultIcon")) i.SetValue("", "\"" + exe + "\",0");
                using (var c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", "\"" + exe + "\" \"%1\"");
            }
            SHChangeNotify(0x08000000 /* SHCNE_ASSOCCHANGED */, 0, IntPtr.Zero, IntPtr.Zero);
            MessageBox.Show(owner, Lang.T("できました。.haproj をダブルクリックすると、この窓で開きます。\n" +
                "（前に別のアプリを選んでいたときは、右クリック →「プログラムから開く」でこの窓を選んでください）",
                "Done. Double-clicking a .haproj file now opens it in this window.\n" +
                "(If you chose another app before, right-click → \"Open with\" and choose this window.)"), "HardwareAgent");
        }
        catch (Exception ex)
        {
            MessageBox.Show(owner, Lang.T("書けませんでした: ", "Could not write: ") + ex.Message, "HardwareAgent");
        }
    }
}
