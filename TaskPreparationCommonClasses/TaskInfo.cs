using System.Xml.Serialization;

namespace TaskPreparationCommonClasses;

public class TaskInfo
{
    #region fields

    private int _notificationsCount;
    private static string? _rootFolder;
    private static string? _jiraUriBrowseString;

    #endregion

    #region Constants

    private static string? RootFolder => _rootFolder;
    private static string? JiraUriBrowseString => _jiraUriBrowseString;

    #endregion

    #region properties

    public string TaskNumber { get; set; } = null!;
    public string? TaskName { get; set; }
    public string TaskLink => GetTaskLink();
    public string? FullTaskName { get; set; }
    public string SearchString => GetSearchString();
    public string TaskFolder { get; set; } = null!;
    public DateTime CreateDateTime { get; set; }
    public List<DateTime> TaskStarts { get; set; } = null!;
    public List<DateTime> TaskStops { get; set; } = null!;
    public List<DateTime> AllChangingDateTimes => GetAllChangingDateTimes();
    public DateTime LastEditDateTime => GetLastEditDateTime();
    public TaskState TaskState { get; set; }
    public double FullTaskDuration => GetFullTaskDuration();
    public double TodayTaskDuration => GetTodayTaskDuration();
    public double RoundedTodayTaskDuration => GetRoundedTodayTaskDuration();
    public string Note { get; set; } = null!;
    public string? ProjectName { get; set; }

    

    public int NotificationsCount
    {
        get => _notificationsCount;
        set => _notificationsCount = value;
    }

    #endregion


    #region Constructors

    public TaskInfo()
    {
        return;
    }

    public TaskInfo(string? taskNumber, string? taskName, string? projectName)
    {
        if (string.IsNullOrEmpty(RootFolder))
        {
            throw new Exception("Не установленна корреная директория для доработок");
        }
        if (taskNumber != null) TaskNumber = taskNumber.Trim().TrimEnd('.');
        if (taskName != null) TaskName = taskName.Trim().TrimEnd('.');
        ProjectName = projectName;
        TaskStarts = new List<DateTime>();
        TaskStops = new List<DateTime>();
        FullTaskName = $"[{TaskNumber}] - {TaskName}";
        TaskFolder = RootFolder + Path.DirectorySeparatorChar + ClearInvalidPathChars(FullTaskName);
        if (TaskFolder.EndsWith("."))
        {
            TaskFolder = TaskFolder.Substring(0, TaskFolder.Length - 1);
        }

        Directory.CreateDirectory(TaskFolder);
        CreateDateTime = DateTime.Now;
        TaskStarts.Add(DateTime.Now);
        TaskState = TaskState.Started;
    }

    public TaskInfo(string? taskName)
    {
        TaskName = taskName;
        TaskStarts = new List<DateTime>();
        TaskStops = new List<DateTime>();
        CreateDateTime = DateTime.Now;
        FullTaskName = taskName;
        TaskStarts.Add(DateTime.Now);
        TaskState = TaskState.Started;
    }

    #endregion
    #region static methods
    public static void SetRootFolder(string rootFolder)
    {
        _rootFolder = rootFolder;
    }

    public static void SetJiraUriBrowse(string jiraUriBrowse)
    {
        _jiraUriBrowseString = jiraUriBrowse;
    }
    #endregion

    #region public methods

    public void Start()
    {
        NotificationsCount = 0;
        if (TaskState == TaskState.Stopted)
        {
            TaskState = TaskState.Started;
            TaskStarts.Add(DateTime.Now);
        }
        else
        {
            TaskStarts[TaskStarts.Count - 1] = DateTime.Now;
        }
    }

    public void Stop()
    {
        NotificationsCount = 0;
        if (TaskState == TaskState.Started)
        {
            TaskState = TaskState.Stopted;
            TaskStops.Add(DateTime.Now);
        }
        else
        {
            TaskStops[TaskStops.Count - 1] = DateTime.Now;
        }
    }

    public void SaveData()
    {
        XmlSerializer xmlSerializer = new XmlSerializer(typeof(TaskInfo));
        using (FileStream fs = new FileStream($"{TaskFolder}{Path.DirectorySeparatorChar}TaskInfo.xml",
                   FileMode.OpenOrCreate))
        {
            xmlSerializer.Serialize(fs, this);
        }
    }

    public void AddNotification()
    {
        NotificationsCount++;
    }

    public void SetNote(string note)
    {
        Note = note;
    }

    public override string? ToString()
    {
        return string.IsNullOrEmpty(TaskNumber) ? $"{TaskName} ({CreateDateTime:dd.MM.yyyy})" : FullTaskName;
    }

    public override bool Equals(object? obj)
    {
        var taskInfo = obj as TaskInfo;
        return taskInfo != null &&
               taskInfo.TaskNumber == TaskNumber &&
               taskInfo.TaskName == TaskName;
    }

    public override int GetHashCode()
    {
        return ToString().GetHashCode();
    }

    #endregion

    #region Private methods

    private string GetTaskLink()
    {
        if (string.IsNullOrEmpty(TaskNumber))
            return string.Empty;

        if (string.IsNullOrEmpty(JiraUriBrowseString))
        {
            return string.Empty;
        }
        
        if (JiraUriBrowseString.EndsWith('/'))
        {
            return $"{JiraUriBrowseString}{TaskNumber}";
        }

        return $"{JiraUriBrowseString}/{TaskNumber}";
    }

    private double GetRoundedTodayTaskDuration()
    {
        return RoundToFraction(TodayTaskDuration, 0.5);
    }

    private string GetSearchString()
    {
        string result = $"{TaskNumber} {ClearInvalidPathChars(TaskName)}";
        result = result.Trim().ToLower();
        return result;
    }

    private double RoundToFraction(double value, double fraction)
    {
        return Math.Round(value / fraction) * fraction;
    }

    private DateTime GetLastEditDateTime()
    {
        List<DateTime> list = new List<DateTime>();
        foreach (var taskStart in TaskStarts)
        {
            list.Add(taskStart);
        }

        foreach (var taskStop in TaskStops)
        {
            list.Add(taskStop);
        }
        
        list.Add(CreateDateTime);
        return list.Max();
    }

    private double GetTodayTaskDuration()
    {
        double result = 0;
        List<TimeSpan> timeSpans = new List<TimeSpan>();
        var startsArray = TaskStarts.Where(x => x > UserSettings.WorkingDayTimeStart).ToArray();
        if (startsArray.Length > 0)
        {
            var stopsArray = TaskStops.Where(x => x > startsArray[0]).ToArray();
            result = CalcDurationBySpans(startsArray, stopsArray);
        }
        else
        {
            switch (TaskState)
            {
                case TaskState.Started:
                    TimeSpan span = DateTime.Now - UserSettings.WorkingDayTimeStart;
                    result = span.TotalHours;
                    break;
                case TaskState.Stopted:
                    result = 0;
                    break;
            }
        }

        return result;
    }

    private List<DateTime> GetAllChangingDateTimes()
    {
        List<DateTime> result = new List<DateTime>
        {
            CreateDateTime
        };
        foreach (var taskStart in TaskStarts)
        {
            result.Add(taskStart);
        }

        foreach (var taskStop in TaskStops)
        {
            result.Add(taskStop);
        }
        return result;
    }

    private double GetFullTaskDuration()
    {
        var startsArray = TaskStarts.ToArray();
        var stopsArray = TaskStops.ToArray();
        //startsArray.Length
        return CalcDurationBySpans(startsArray, stopsArray);
    }

    private double CalcDurationBySpans(DateTime[] startsArray, DateTime[] stopsArray)
    {
        double result = 0;
        List<TimeSpan> timeSpans = new List<TimeSpan>();
        for (int i = 0; i < startsArray.Length; i++)
        {
            var start = startsArray[i];
            var stop = DateTime.Now;
            if (i < stopsArray.Length)
            {
                stop = stopsArray[i];
            }

            TimeSpan span = stop - start;
            timeSpans.Add(span);
        }

        if (timeSpans.Count > 0)
        {
            result = timeSpans.Select(x => x.TotalHours).Sum();
        }

        return result;
    }

    private string? ClearInvalidPathChars(string? input)
    {
        char[] invPathChars = Path.GetInvalidPathChars();
        char[] invChars = { '\\', '/', ':', '*', '?', '"', '<', '>', '|', '+', '%', '!', '@' };
        string? output = input;
        foreach (char ch in invPathChars)
        {
            output = output?.Replace(ch.ToString(), String.Empty);
        }

        foreach (char ch in invChars)
        {
            output = output?.Replace(ch.ToString(), String.Empty);
        }

        return output;
    }

    #endregion
}