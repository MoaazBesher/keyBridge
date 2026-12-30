using KeyBridge.App.Services;
using KeyBridge.App.Tray;

namespace KeyBridge.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        using var instanceGuard = new SingleInstanceGuard();
        if (!instanceGuard.IsPrimaryInstance)
        {
            instanceGuard.SignalPrimaryInstance();
            return;
        }

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            // Keep background tray utility alive on non-fatal UI exceptions.
            System.Diagnostics.Debug.WriteLine($"UI exception: {e.Exception}");
        };

        bool forceMinimized = args.Any(a =>
            string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase));

        using var context = new KeyBridgeApplicationContext(instanceGuard, forceMinimized);
        Application.Run(context);
    }
}
