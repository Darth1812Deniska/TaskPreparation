using System.Xml.Serialization;

namespace TaskPreparationCommonClasses;

public static class UserSettings
{
    #region Константы

    // Название папки хранящей настройки приложения
    private const string UserSettingsDirectoryName = ".TaskPreparations";
    // Название файла хранящего список записей о времении начала рабочего дня
    private const string WorkingDayTimeStartsFileName = "workingDayTimeStarts.xml";
    // Название файла хранящего список записей о времении окончания рабочего дня
    private const string WorkingDayTimeEndsFileName = "workingDayTimeEnds.xml";
    // Название файла хранящего список незаконченных задач на конец рабочего дня
    private const string UnfinishedTasksFileName = "UnfinishedTasks.xml";
    // Название файла бэкапа настроек
    private const string SettingsBackupFileName = "backup.appsettings.json";

    #endregion

    #region Поля

    private static List<DateTime>? _workingDayTimeStarts;
    private static List<DateTime>? _workingDayTimeEnds;
    private static List<TaskInfo>? _unfinishedTasks = new();
    private static bool _settingsDirectoryInitizialized;
    

    #endregion

    #region Свойства

    public static DateTime WorkingDayTimeStart => GetWorkingDayTimeStart();

    public static List<TaskInfo>? UnfinishedTasks
    {
        get => _unfinishedTasks;
        set => _unfinishedTasks = value;
    }

    public static DateTime WorkingDayTimeEnd => GetWorkingDayTimeEnd();
    public static List<DateTime>? WorkingDayTimeStarts => _workingDayTimeStarts;
    public static List<DateTime>? WorkingDayTimeEnds => _workingDayTimeEnds;
    private static string? UserSettingsDirectoryFullPath => GetUserSettingsDirectoryFullPath();
    private static string UnfinishedTasksFileFullPath => GetUnfinishedTasksFileFullPath();
    private static string WorkingDayTimeStartsFileFullPath => GetWorkingDayTimeStartsFileFullPath();
    private static string WorkingDayTimeEndsFileFullPath => GetWorkingDayTimeEndsFileFullPath();
    public static string SettingsBackupFileFullPath => GetSettingsBackupFileFullPath();

    

    #endregion

    #region Незавершенные задачи

    public static void LoadUnfinishedTasks()
    {
        List<TaskInfo>? tasksInfo = new List<TaskInfo>();
        var loadingPath = _settingsDirectoryInitizialized
            ? UnfinishedTasksFileFullPath
            : UnfinishedTasksFileName;
        XmlSerializer serializer = new XmlSerializer(typeof(List<TaskInfo>));
        if (File.Exists(loadingPath))
        {
            using FileStream fs = new FileStream(loadingPath, FileMode.OpenOrCreate);
            tasksInfo = (List<TaskInfo>)serializer.Deserialize(fs)!;
        }

        _unfinishedTasks = tasksInfo;
    }

    public static void SaveUnfinishedTasks()
    {
        var savingPath = _settingsDirectoryInitizialized
            ? UnfinishedTasksFileFullPath
            : UnfinishedTasksFileName;
        XmlSerializer serializer =
            new XmlSerializer(_unfinishedTasks?.GetType()
                              ?? throw new InvalidOperationException());

        using FileStream fs = new FileStream(savingPath, FileMode.Create);
        serializer.Serialize(fs, _unfinishedTasks);
    }

    #endregion

    #region приватные методы

    private static DateTime GetWorkingDayTimeStart()
    {
        if (WorkingDayTimeStarts != null)
        {
            DateTime lastDateTime = WorkingDayTimeStarts.MaxBy(x => x);

            if (lastDateTime.Date == DateTime.Today)
            {
                return lastDateTime;
            }
        }

        DateTime result = DateTime.Today;
        return result.AddHours(8).AddMinutes(30);
    }

    private static DateTime GetWorkingDayTimeEnd()
    {
        return WorkingDayTimeStart.AddHours(9);
    }

    private static string? GetUserSettingsDirectoryFullPath()
    {
        string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Path.Combine(appDataPath, UserSettingsDirectoryName);
    }

    private static string GetUnfinishedTasksFileFullPath()
    {
        return Path.Combine(UserSettingsDirectoryFullPath, UnfinishedTasksFileName);
    }

    private static string GetWorkingDayTimeStartsFileFullPath()
    {
        return Path.Combine(UserSettingsDirectoryFullPath, WorkingDayTimeStartsFileName);
    }
    
    private static string GetWorkingDayTimeEndsFileFullPath()
    {
        return Path.Combine(UserSettingsDirectoryFullPath, WorkingDayTimeEndsFileName);
    }
    private static string GetSettingsBackupFileFullPath()
    {
        return Path.Combine(UserSettingsDirectoryFullPath, SettingsBackupFileName);
    }

    #endregion

    #region Статические методы

    public static bool CheckUserSettingsDirectory()
    {
        _settingsDirectoryInitizialized = Directory.Exists(UserSettingsDirectoryFullPath);
        return Directory.Exists(UserSettingsDirectoryFullPath);
    }

    public static void InitUserSettingsDirectory()
    {
        Directory.CreateDirectory(UserSettingsDirectoryFullPath);
        string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (File.Exists(WorkingDayTimeStartsFileName))
        {
            File.Move(WorkingDayTimeStartsFileName, WorkingDayTimeStartsFileFullPath);
        }
        
        if (File.Exists(WorkingDayTimeEndsFileName))
        {
            File.Move(WorkingDayTimeEndsFileName, WorkingDayTimeEndsFileFullPath);
        }

        if (File.Exists(UnfinishedTasksFileName))
        {
            File.Move(UnfinishedTasksFileName, UnfinishedTasksFileFullPath);
        }

        _settingsDirectoryInitizialized = true;
    }

    public static string? GetUserSettingsDirectory()
    {
        if (_settingsDirectoryInitizialized)
        {
            return UserSettingsDirectoryFullPath;
        }
        return string.Empty;
    }


    public static void LoadWorkingDayTimeStarts()
    {
        List<DateTime> starts = new List<DateTime>();
        
        var loadingPath = _settingsDirectoryInitizialized
            ? WorkingDayTimeStartsFileFullPath
            : WorkingDayTimeStartsFileName;
        
        XmlSerializer serializer = new XmlSerializer(typeof(List<DateTime>));
        if (File.Exists(loadingPath))
        {
            using FileStream fs = new FileStream(loadingPath, FileMode.OpenOrCreate);
            starts = (List<DateTime>)serializer.Deserialize(fs)!;
        }

        _workingDayTimeStarts = starts;
    }
    
    public static void LoadWorkingDayTimeEnds()
    {
        List<DateTime> ends = new List<DateTime>();
        
        var loadingPath = _settingsDirectoryInitizialized
            ? WorkingDayTimeEndsFileFullPath
            : WorkingDayTimeEndsFileName;
        
        XmlSerializer serializer = new XmlSerializer(typeof(List<DateTime>));
        if (File.Exists(loadingPath))
        {
            using FileStream fs = new FileStream(loadingPath, FileMode.OpenOrCreate);
            ends = (List<DateTime>)serializer.Deserialize(fs)!;
        }

        _workingDayTimeEnds = ends;
    }

    public static void SaveWorkingDayTimeStarts()
    {
        var savingPath = _settingsDirectoryInitizialized
            ? WorkingDayTimeStartsFileFullPath
            : WorkingDayTimeStartsFileName;
        XmlSerializer serializer = new XmlSerializer(_workingDayTimeStarts?.GetType() ?? throw new InvalidOperationException());
        using FileStream fs = new FileStream(savingPath, FileMode.Create);
        serializer.Serialize(fs, _workingDayTimeStarts);
    }
    
    public static void SaveWorkingDayTimeEnds()
    {
        var savingPath = _settingsDirectoryInitizialized
            ? WorkingDayTimeEndsFileFullPath
            : WorkingDayTimeEndsFileName;
        XmlSerializer serializer = new XmlSerializer(_workingDayTimeEnds?.GetType() ?? throw new InvalidOperationException());
        using FileStream fs = new FileStream(savingPath, FileMode.Create);
        serializer.Serialize(fs, _workingDayTimeEnds);
    }

    public static void SetWorkingDayTimeEnd(DateTime endDateTime)
    {
        if (WorkingDayTimeEnds != null)
        {
            var dateTime = WorkingDayTimeEnds.Find(x => x.Date == endDateTime.Date);
            WorkingDayTimeEnds.Remove(dateTime);
            WorkingDayTimeEnds.Add(endDateTime);
        }
    }

    

    public static void SaveSettingsBackup()
    {
        if (File.Exists("appsettings.json"))
        {
            File.Copy("appsettings.json", SettingsBackupFileFullPath, true);
        }
    }

    #endregion
}