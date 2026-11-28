using System;
using System.Windows;

namespace HardwareAgent;

static class Program
{
    // 使い方: HardwareAgent.exe [フォルダ か <名前>.haproj]
    [STAThread]
    static void Main(string[] args)
    {
        Lang.Load();
        var app = new Application();
        app.Run(new MainWindow(args.Length > 0 ? args[0] : null));
    }
}
