using System;
using System.Globalization;
using System.IO;

namespace HardwareAgent;

/* 窓の言語（日本語・English）。選んだ物は lang.txt に覚える。初め（lang.txt が無いとき）は Windows の表示言語に合わせる（日本語なら日本語、ほかは英語）。
   viewer には ?lang= で渡す（viewer の文は viewer/index.html の表にある）。訳すのは窓の文だけ（設計の中身は訳さない） */
static class Lang
{
    static readonly string FilePath = Path.Combine(MainWindow.DataDir, "lang.txt");
    public static bool En { get; private set; }
    public static string Code => En ? "en" : "ja";

    // 日本語と英語の対。窓の文はこれで出す
    public static string T(string ja, string en) => En ? en : ja;

    public static void Load()
    {
        string? saved = null;
        try { if (File.Exists(FilePath)) saved = File.ReadAllText(FilePath).Trim(); } catch { /* 読めなければ表示言語 */ }
        En = saved == "en" || (saved != "ja" && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "ja");
    }

    public static void Set(bool en)
    {
        En = en;
        try { Directory.CreateDirectory(MainWindow.DataDir); File.WriteAllText(FilePath, Code); } catch { /* 覚えられなくても切り替える */ }
    }
}
