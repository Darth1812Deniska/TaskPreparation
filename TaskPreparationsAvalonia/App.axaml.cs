using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace TaskPreparationsAvalonia;

public class App : Application
{
#if WINDOWS
    private NotificationManager? _notificationManager;
#endif

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
#if WINDOWS
        _notificationManager = new NotificationManager();
#endif


        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
#if WINDOWS
            _notificationManager.Init(); // <-- Регистрируем менеджер
#endif
        }

        base.OnFrameworkInitializationCompleted();
    }
}