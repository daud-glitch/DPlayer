namespace DPlayer;
internal static class Program {
    [STAThread] static int Main(string[] args) {
        if (args.Length == 2 && (args[0] == "--smoke-test" || args[0] == "--video-test")) {
            try {
                using var p = new Mpv(IntPtr.Zero, true);
                p.Command("loadfile", Path.GetFullPath(args[1]), "replace");
                bool video = args[0] == "--video-test";
                bool loaded = false;
                var deadline = DateTime.UtcNow.AddSeconds(15);
                while (DateTime.UtcNow < deadline) {
                    foreach (var e in p.Events()) { if (e.Error < 0) return 2; if (e.Id == 8) loaded = true; }
                    if (loaded && (p.Number("time-pos") ?? 0) > 0.2 && (!video || (p.Number("video-params/w") ?? 0) == 320)) return 0;
                    Thread.Sleep(50);
                }
                return 3;
            } catch { return 4; }
        }
        ApplicationConfiguration.Initialize();
        if(args.Length == 2 && args[0] == "--gui-test") {
            try { using var window = new PlayerWindow(new[]{args[1]}, true); Application.Run(window); return window.GuiTestExit; }
            catch { return 6; }
        }
        try { using var f = new PlayerWindow(args); Application.Run(f); return 0; }
        catch (Exception e) { MessageBox.Show("DPlayer could not start.\n\n" + e.Message, "DPlayer", MessageBoxButtons.OK, MessageBoxIcon.Error); return 1; }
    }
}
