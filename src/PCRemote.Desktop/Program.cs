using Avalonia;
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace PCRemote.Desktop;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        try
        {
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                WriteCrashLog(e.ExceptionObject as Exception);

            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                WriteCrashLog(e.Exception);
                e.SetObserved();
            };

            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception exception)
        {
            WriteCrashLog(exception);
            throw;
        }
    }

    private static void WriteCrashLog(Exception? exception)
    {
        if (exception is null)
            return;

        try
        {
            var builder = new StringBuilder();
            builder.AppendLine($"[{DateTimeOffset.Now:O}] PCRemote startup crash");
            builder.AppendLine(exception.ToString());

            var message = builder.ToString();
            var baseDir = AppContext.BaseDirectory;
            var logPath = Path.Combine(baseDir, "startup-crash.log");

            try
            {
                File.AppendAllText(logPath, message + Environment.NewLine);
            }
            catch
            {
                var fallbackDir = Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.LocalApplicationData),
                    "PCRemote");
                Directory.CreateDirectory(fallbackDir);
                File.AppendAllText(
                    Path.Combine(fallbackDir, "startup-crash.log"),
                    message + Environment.NewLine);
            }
        }
        catch
        {
            // Never throw from crash logger.
        }
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
