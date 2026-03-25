using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace TaskPreparationsAvalonia;

public class App : Application
{
    private NotificationManager? _notificationManager;
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        _notificationManager = new NotificationManager();
        
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
            _notificationManager.Init(); // <-- Регистрируем менеджер
        }
        base.OnFrameworkInitializationCompleted();
    }
    
    
}