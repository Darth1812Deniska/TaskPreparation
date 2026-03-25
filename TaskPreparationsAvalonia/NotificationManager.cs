#if WINDOWS
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppLifecycle;
#endif
using System;
namespace TaskPreparationsAvalonia;

public class NotificationManager: IDisposable
{
#if WINDOWS
    private bool _isRegistered = false;
    private bool _isInitialized = false;
    private AppNotificationManager? _notificationManager;

    public NotificationManager()
    {
        // Здесь можно инициализировать обработчики для разных типов уведомлений, если нужно
    }

    public void Init()
    {
        try 
        {
            // ВАЖНО: Сначала инициализируем App Lifecycle
            AppInstance.GetCurrent();
            
            // Теперь пробуем получить менеджер уведомлений
            _notificationManager = AppNotificationManager.Default;
            _notificationManager.NotificationInvoked += OnNotificationInvoked;
            //_notificationManager.Register();
            _isInitialized = true;
            
            Console.WriteLine("Notification manager initialized successfully");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to initialize notifications: {ex.Message}");
            // Возможно, Windows App SDK runtime не установлен
        }
    }

    private void OnNotificationInvoked(AppNotificationManager sender, AppNotificationActivatedEventArgs args)
    {
        // Здесь мы будем обрабатывать клик по уведомлению
        // Например, можно получить аргументы и показать нужное окно
        Console.WriteLine("Notification clicked!");
        // В реальном приложении здесь нужно будет отправить сообщение в главный поток Avalonia
        // и, например, активировать главное окно.
    }

    public void Unregister()
    {
        if (_isRegistered)
        {
            AppNotificationManager.Default.Unregister();
            _isRegistered = false;
        }
    }

    public void Dispose()
    {
        Unregister();
    }
#else
        // Пустая реализация для других платформ
        public NotificationManager() { }
        
        public void Init() { }
        
        public void ShowNotification(string title, string message) 
        {
            // Можно добавить fallback на консоль или лог
            Console.WriteLine($"🔔 {title}: {message}");
        }
        
        public void Dispose() { }
#endif
}