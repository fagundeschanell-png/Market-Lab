using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("Market Lab")]
[assembly: AssemblyDescription("Portable launcher for Market Lab")]
[assembly: AssemblyVersion("1.0.0.0")]

internal static class Launcher {
    [STAThread]
    static int Main(string[] args) {
        bool check = args.Length == 1 && args[0] == "--check";
        try {
            string folder = AppDomain.CurrentDomain.BaseDirectory;
            string page = Path.Combine(folder, "index.html");
            if (!File.Exists(page)) throw new FileNotFoundException("Keep index.html next to Market Lab.exe.");
            string url = new Uri(page).AbsoluteUri;
            var app = new ProcessStartInfo(page) { UseShellExecute = true, WorkingDirectory = folder };
            foreach (var root in new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.LocalApplicationData }) {
                var dir = Environment.GetFolderPath(root);
                if (String.IsNullOrEmpty(dir)) continue;
                string edge = Path.Combine(dir, @"Microsoft\Edge\Application\msedge.exe");
                if (!File.Exists(edge)) continue;
                app = new ProcessStartInfo(edge, "--app=\"" + url + "\"") { UseShellExecute = false, WorkingDirectory = folder };
                break;
            }
            if (check) return File.Exists(app.FileName) && new Uri(url).LocalPath == page ? 0 : 2;
            Process.Start(app);
            return 0;
        } catch (Exception ex) {
            if (!check) MessageBox.Show(ex.Message, "Market Lab", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}