using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace ProgRender.Demo
{
    public partial class App : Application
    {
        public override void Initialize() => AvaloniaXamlLoader.Load(this);

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                var window = new MainWindow();
                desktop.MainWindow = window;

                // Режим самоперевірки: ProgRender.Demo --snapshot out.png — рендерить кадр у файл і завершується.
                var args = desktop.Args ?? System.Array.Empty<string>();
                int i = System.Array.IndexOf(args, "--snapshot");
                if (i >= 0 && i + 1 < args.Length)
                {
                    var path = args[i + 1];
                    window.Opened += async (_, _) =>
                    {
                        await System.Threading.Tasks.Task.Delay(1500);
                        System.Console.WriteLine(window.SaveSnapshot(path));
                        desktop.Shutdown();
                    };
                }
            }
            base.OnFrameworkInitializationCompleted();
        }
    }
}
