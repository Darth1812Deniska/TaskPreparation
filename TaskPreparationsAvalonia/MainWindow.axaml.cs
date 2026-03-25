using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Notification;
using Avalonia.Notification.Controls;
using Dapplo.Jira;
using Dapplo.Jira.Entities;
using Dapplo.Jira.Query;
using Microsoft.Extensions.Configuration;

#if WINDOWS
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;
#endif

using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using TaskPreparationCommonClasses;
using TaskPreparationsAvalonia.AdditionalWindows;
using Project = TaskPreparationCommonClasses.Project;


namespace TaskPreparationsAvalonia;

public partial class MainWindow : Window
{
    #region private fields

    private readonly IConfigurationRoot _config = new ConfigurationBuilder()
        .AddJsonFile("appsettings.json")
        .AddEnvironmentVariables()
        .Build();


    private bool _closingConfirmed;

    #endregion

    #region properties

    public INotificationMessageManager NotificationManager { get; } = new NotificationMessageManager();

    private Settings? Settings => _config.GetSection("Settings").Get<Settings>();
    private string? JiraLogin => Settings?.JiraLogin;
    private string? JiraPassword => Settings?.JiraPassword;
    private string? JiraUriString => Settings?.JiraUriString;
    private string? JiraUriBrowseString => Settings?.JiraUriBrowse;

    private Uri? JiraUri
    {
        get
        {
            if (!string.IsNullOrEmpty(JiraUriString))
                return new Uri(JiraUriString);
            return null;
        }
    }

    private JiraClient JiraClient => (JiraClient)JiraClient
        .Create(JiraUri)
        .SetBasicAuthentication(JiraLogin, JiraPassword);

    private int? EvrdNotificationSpan => Settings?.EvrdNotificationSpan;
    private int? TaskNotificationSpan => Settings?.TaskNotificationSpan;
    private string? TaskDirectoryPath => Settings?.TaskDirectoryPath;
    private string TodayTasksText => GetTodayTasksText();
    private DateTime SelectedDate => GetSelectedDate();
    private BackgroundWorker Worker { get; }

    #endregion

    #region constructor

    public MainWindow()
    {
        InitializeComponent();
        if (!UserSettings.CheckUserSettingsDirectory())
        {
            UserSettings.InitUserSettingsDirectory();
        }

        // Проверить настройки в корне
        if (!CheckSettingsList(_config, out var emptySettingsList))
        {
            if (!File.Exists(UserSettings.SettingsBackupFileFullPath))
            {
                throw new Exception(
                    $"Не заполнены пользовательские параметры. " +
                    $"Заполните {string.Join(", ", emptySettingsList)} в appsettings.json");
            }

            // Если есть пустые параметры, то тянем бэкап
            IConfigurationRoot backupConfig = new ConfigurationBuilder()
                .AddJsonFile(UserSettings.SettingsBackupFileFullPath)
                .AddEnvironmentVariables()
                .Build();
            // Проверяем бэкап
            if (!CheckSettingsList(backupConfig, out _))
            {
                // Если и он не очень, то возвращаем сообщение об ошибке, с просьбой заполнить
                throw new Exception("Не удалось загрузить настройки из бэкапа");
            }

            // Если бэкап не пуст, то заменяем настройки и делаем релоад
            File.Copy(UserSettings.SettingsBackupFileFullPath, "appsettings.json", true);
            _config.Reload();
        }

        if (!string.IsNullOrEmpty(TaskDirectoryPath))
        {
            TaskInfo.SetRootFolder(TaskDirectoryPath);
        }

        if (!string.IsNullOrEmpty(JiraUriBrowseString))
        {
            TaskInfo.SetJiraUriBrowse(JiraUriBrowseString);
        }

        Projects.SetUserSettingsDirectoryPath(UserSettings.GetUserSettingsDirectory());
        TaskInfos.SetUserSettingsDirectoryPath(UserSettings.GetUserSettingsDirectory());
        EverydayTaskInfoTemplates.SetUserSettingsDirectoryPath(UserSettings.GetUserSettingsDirectory());
        Projects.Load();
        TaskInfos.Load();
        Projects.IncludeUpdatedProjectLst();
        UserSettings.LoadWorkingDayTimeStarts();
        UserSettings.LoadWorkingDayTimeEnds();
        EverydayTaskInfoTemplates.Load();
        UserSettings.LoadUnfinishedTasks();

        LbTaskInfos.ItemsSource = TaskInfos.Items.OrderByDescending(x => x.LastEditDateTime);
        TbTodayTasks.Text = TodayTasksText;

        TaskInfos.Items.CollectionChanged += Items_CollectionChanged;

        foreach (EverydayTaskInfoTemplate template in EverydayTaskInfoTemplates.Items)
        {
            AddEverydayTaskInfoTemplateToStackPanel(template);
        }

        Worker = new BackgroundWorker
        {
            WorkerReportsProgress = true,
            WorkerSupportsCancellation = true
        };
        Worker.DoWork += Worker_DoWork;
        Worker.ProgressChanged += Worker_ProgressChanged;
        Worker.RunWorkerAsync();

        NotificationMessageContainer notificationMessageContainer = new NotificationMessageContainer();
        notificationMessageContainer.Manager = NotificationManager;
        BrdNotificationBorder.Child = notificationMessageContainer;
    }

    #endregion

    #region private methods

    private void AddEverydayTaskInfoTemplateToStackPanel(EverydayTaskInfoTemplate template)
    {
        Grid grid = new Grid();
        ColumnDefinition tskColumnDefinition = new ColumnDefinition();
        grid.ColumnDefinitions.Add(tskColumnDefinition);
        ColumnDefinition editTskColumnDefinition = new ColumnDefinition
        {
            Width = GridLength.Auto
        };
        grid.ColumnDefinitions.Add(editTskColumnDefinition);
        ColumnDefinition delColumnDefinition = new ColumnDefinition
        {
            Width = GridLength.Auto
        };
        grid.ColumnDefinitions.Add(delColumnDefinition);
        Button tskButton = new Button
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Content = template
        };
        tskButton.Click += btnEvrDay_Click;

        Button edtTskButton = new Button()
        {
            VerticalAlignment = VerticalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            Content = "...",
            Width = 30
        };
        edtTskButton.Click += EdtTskButtonOnClick;

        Button delButton = new Button
        {
            VerticalAlignment = VerticalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            Content = "X",
            Padding = new Thickness(2),
            Width = 30
        };
        delButton.Click += DelButton_Click;

        grid.Children.Add(tskButton);
        grid.Children.Add(edtTskButton);
        grid.Children.Add(delButton);
        Grid.SetColumn(tskButton, 0);
        Grid.SetColumn(edtTskButton, 1);
        Grid.SetColumn(delButton, 2);

        grid.Margin = new Thickness(2);

        SpEvrdButtons.Children.Add(grid);
    }

    private async void EdtTskButtonOnClick(object? sender, RoutedEventArgs e)
    {
        // Получить родителскую задачу
        if (sender is Button ediTskBtn)
        {
            if (ediTskBtn.Parent is Grid parentGrid)
            {
                if (parentGrid.Children[0] is Button tskButton)
                {
                    if (tskButton.Content != null)
                    {
                        string? tskTemplateName = tskButton.Content.ToString();
                        if (!string.IsNullOrEmpty(tskTemplateName))
                        {
                            EverydayTaskInfoTemplate? evrdTmplForEdt =
                                EverydayTaskInfoTemplates.Items.Find(tskTmp => tskTmp.Name == tskTemplateName);
                            if (evrdTmplForEdt != null)
                            {
                                string? prjName = evrdTmplForEdt.ProjectName;
                                var ownerWindow = this;
                                EditProjectWindow editProjectWindow = new EditProjectWindow(prjName);
                                var dialogResult = await editProjectWindow.ShowDialog<object?>(ownerWindow);
                                if (dialogResult == null)
                                {
                                    return;
                                }

                                if (dialogResult is false)
                                {
                                    return;
                                }

                                if (dialogResult is Project project)
                                {
                                    evrdTmplForEdt.ProjectName = project.Name;
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    private void CalculateAndSendNotificationForTasks(List<TaskInfo> taskInfos, int? interval)
    {
        foreach (var task in taskInfos)
        {
            DateTime lastStartTime = task.TaskStarts.LastOrDefault();
            TimeSpan activeTimeSpan = DateTime.Now - lastStartTime;
            int? notificationCount = (int)Math.Round(activeTimeSpan.TotalMinutes) / interval;
            if (notificationCount > task.NotificationsCount)
            {
                string notificationText =
                    $"Задача \"{task.TaskName}\" в работе уже {Math.Round(activeTimeSpan.TotalMinutes)} минут";

                ShowToast("Task Preparation", notificationText);
                task.AddNotification();
            }
        }
    }

    private void ShowToast(string title, string message)
    {
        if (OperatingSystem.IsWindows())
        {
            SystemSounds.Beep.Play();
            NotificationManager
                .CreateMessage()
                .Accent("#1751C3")
                .Background("#333")
                .HasBadge("Info")
                .HasHeader(title)
                .HasMessage(message)
                .Dismiss().WithButton("OK", button => { })
                .Dismiss().WithDelay(TimeSpan.FromSeconds(5))
                .Queue();
#if WINDOWS
            var builder = new AppNotificationBuilder()
                .AddText(title)
                .AddText(message);

            // Создаем и показываем уведомление
            AppNotification notification = builder.BuildNotification();
            AppNotificationManager.Default.Show(notification);
#endif
        }

        if (OperatingSystem.IsLinux())
        {
            // Используем notify-send для Linux
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = "notify-send",
                Arguments = $"\"{title}\" \"{message}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using Process process = new Process();
            process.StartInfo = startInfo;
            process.Start();
            process.WaitForExit();
        }

        if (OperatingSystem.IsMacOS())
        {
            // Используем osascript для macOS
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = "osascript",
                Arguments = $"-e 'display notification \"{message}\" with title \"{title}\"'",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using Process process = new Process();
            process.StartInfo = startInfo;
            process.Start();
            process.WaitForExit();
        }
    }

    private string GetTodayTasksText()
    {
        string result = String.Empty;
        string currentDayOfWeek = CultureInfo.CurrentCulture.DateTimeFormat.GetDayName(SelectedDate.DayOfWeek);
        string currentDate = SelectedDate.ToString("dd.MM.yyyy");
        var taskInfos = DateTime.Today == SelectedDate
            ? TaskInfos.Items.TodayTasks
            : TaskInfos.Items.GetTasksByDate(SelectedDate);

        var projects = taskInfos.GroupBy(x => x.ProjectName);

        foreach (var project in projects.OrderBy(x => x.Key))
        {
            string projectName = string.IsNullOrEmpty(project.Key) ? "Без проекта" : project.Key;

            var projectTaskInfos = project.ToList();
            var tasks = projectTaskInfos.Select(x => $"{x.FullTaskName} ({x.RoundedTodayTaskDuration})")
                .ToList();
            string joinedTasks = string.Join("\n", tasks);
            var projectDayDuration = projectTaskInfos.Select(ti => ti.RoundedTodayTaskDuration).Sum();
            string projectTitle = $"Проект: \"{projectName}\" ({projectDayDuration})";
            string projectBlock = $"{projectTitle}\n{joinedTasks}";
            result = string.Concat(result, "\n", projectBlock, "\n");
        }

        return $"\n*****\n\n{currentDayOfWeek}: {currentDate}\n{result.Trim()}";
    }

    private DateTime GetSelectedDate()
    {
        return DpTasksDate.SelectedDate?.Date ?? DateTime.Today;
    }

    private async void SearchIssues(string? issueKey)
    {
        var searchResult = await JiraClient.Issue.SearchAsync(Where.IssueKey.Is(issueKey));
        if (searchResult == null)
        {
            return;
        }

        Issue resIssue = searchResult.Issues[0];
        if (resIssue == null)
        {
            return;
        }

        TbTaskName.Text = resIssue.Fields.Summary;
        TbProjectName.Text = resIssue.Fields.Project.Name;
    }

    private void SendNotification()
    {
        // Получить все начатые задачи
        var activeTasks =
            TaskInfos.Items.Where(item => item.TaskState == TaskState.Started).ToList();
        //Получить ежедневные задачи
        var evrdTasks = activeTasks.Where(item => string.IsNullOrEmpty(item.TaskNumber)).ToList();
        // Получить бизнес задачи
        var businessTasks = activeTasks.Where(item => !string.IsNullOrEmpty(item.TaskNumber)).ToList();
        // Проходимся по ежедневным задачам
        CalculateAndSendNotificationForTasks(evrdTasks, EvrdNotificationSpan);
        CalculateAndSendNotificationForTasks(businessTasks, TaskNotificationSpan);
    }

    private void UpdateTextFields(TaskInfo? taskInfo)
    {
        if (taskInfo != null)
        {
            TbFullTaskDuration.Text = taskInfo.FullTaskDuration.ToString("N1");
            TbTodayTaskDuration.Text = taskInfo.TodayTaskDuration.ToString("N1");
        }
    }

    private void AddEvrTask()
    {
        if (TbNewEvrTask.Text != null)
        {
            string? newEvrTask = TbNewEvrTask.Text.Trim();
            if (string.IsNullOrEmpty(newEvrTask))
            {
                return;
            }

            EverydayTaskInfoTemplate everydayTaskInfo = new EverydayTaskInfoTemplate(newEvrTask);
            EverydayTaskInfoTemplates.Items.Add(everydayTaskInfo);

            AddEverydayTaskInfoTemplateToStackPanel(everydayTaskInfo);
        }

        TbNewEvrTask.Clear();
    }

    private bool CheckSettingsList(IConfigurationRoot config, out List<string> emptySettingsList)
    {
        var dictionary = config.GetSection("Settings")
            .GetChildren()
            .ToDictionary(x => x.Key, x => x.Value);
        emptySettingsList = new List<string>();
        List<string> requiredSettings = new List<string>
        {
            "JiraLogin", "JiraPassword", "JiraUriString", "EvrdNotificationSpan",
            "TaskNotificationSpan", "TaskDirectoryPath"
        };

        foreach (var setting in requiredSettings)
        {
            if (!dictionary.TryGetValue(setting, out var settingValue))
            {
                emptySettingsList.Add(setting);
                Console.WriteLine(setting);
                continue;
            }

            if (string.IsNullOrEmpty(settingValue) || settingValue == "0")
            {
                emptySettingsList.Add(setting);
                Console.WriteLine(setting);
            }
        }

        return emptySettingsList.Count == 0;
    }

    #endregion private methods

    #region events

    private void btnFindIssue_Click(object? sender, RoutedEventArgs e)
    {
        string? taskCode = TbTaskNumber.Text?.Trim();
        if (string.IsNullOrEmpty(taskCode))
        {
            return;
        }

        SearchIssues(taskCode);
    }

    private void btnCopyTaskFolder_Click(object? sender, RoutedEventArgs e)
    {
        Clipboard?.SetTextAsync(TbTaskFolder.Text);
    }

    private void btnOpenTaskFolder_Click(object? sender, RoutedEventArgs e)
    {
        if (TbTaskFolder.Text != null)
        {
            string taskFolderString = TbTaskFolder.Text.Trim();
            if (string.IsNullOrEmpty(taskFolderString))
            {
                return;
            }
        }

        if (LbTaskInfos.SelectedItem is TaskInfo selTaskInfo)
        {
            string taskFolder = selTaskInfo.TaskFolder;
            if (Directory.Exists(taskFolder))
            {
                string args = $"/e, /root, \"{taskFolder}\"";

                ProcessStartInfo info = new ProcessStartInfo
                {
                    FileName = "explorer",
                    Arguments = args
                };
                Process.Start(info);
            }
        }
    }

    private void btnCopyFullTaskName_Click(object? sender, RoutedEventArgs e)
    {
        Clipboard.SetTextAsync(TbFullTaskName.Text);
    }

    private async void btnCreateTask_Click(object? sender, RoutedEventArgs e)
    {
        string? taskNumber = TbTaskNumber.Text?.Trim();
        string? taskName = TbTaskName.Text?.Trim();
        string? projectName = TbProjectName.Text?.Trim();
        if (!string.IsNullOrEmpty(taskNumber) && !string.IsNullOrEmpty(taskName))
        {
            try
            {
                TaskInfo taskInfo = new TaskInfo(taskNumber, taskName, projectName);
                TbTaskFolder.Text = taskInfo.TaskFolder;
                TbFullTaskName.Text = taskInfo.FullTaskName;
                taskInfo.SaveData();
                TaskInfos.Items.Add(taskInfo);
                TaskInfo[] exArr = { taskInfo };
                TaskInfos.Items.Except(exArr).ToList()
                    .ForEach(i =>
                    {
                        if (i.TaskState == TaskState.Started)
                        {
                            i.Stop();
                        }
                    });
                taskInfo.Start();
                BtnCreateTask.IsVisible = false;
                BtnPauseTask.IsVisible = true;

                LbTaskInfos.ItemsSource = null;
                LbTaskInfos.ItemsSource = TaskInfos.Items.OrderByDescending(x => x.LastEditDateTime);
                TbTodayTasks.Text = TodayTasksText;
                LbTaskInfos.SelectedItem = taskInfo;
            }
            catch (Exception exception)
            {
                var box = MessageBoxManager.GetMessageBoxStandard("Ошибка!",
                    $"При создании задачи \"{taskNumber}\" произошла ошбибка: {exception}", ButtonEnum.Ok,
                    MsBox.Avalonia.Enums.Icon.Error,
                    WindowStartupLocation.CenterOwner);
                var mbResult = await box.ShowAsync();
            }
        }
        else
        {
            MessageBoxManager.GetMessageBoxStandard("Не заполнены поля",
                "Не заполнены поля", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Warning,
                WindowStartupLocation.CenterOwner);
        }
    }

    private void btnPauseTask_Click(object? sender, RoutedEventArgs e)
    {
        ((TaskInfo)LbTaskInfos.SelectedItem).Stop();
        var taskInfo = (TaskInfo)LbTaskInfos.SelectedItem;
        BtnContinueTask.IsVisible = true;
        BtnPauseTask.IsVisible = false;

        LbTaskInfos.ItemsSource = null;
        LbTaskInfos.ItemsSource = TaskInfos.Items.OrderByDescending(x => x.LastEditDateTime);

        UpdateTextFields(taskInfo);
        TbTodayTasks.Text = TodayTasksText;
        taskInfo?.SaveData();
    }

    private void btnContinueTask_Click(object? sender, RoutedEventArgs e)
    {
        TaskInfo? taskInfo = (TaskInfo)LbTaskInfos.SelectedItem;
        TaskInfo?[] exArr = { taskInfo };
        TaskInfos.Items.Except(exArr).ToList()
            .ForEach(i =>
            {
                if (i.TaskState == TaskState.Started)
                {
                    i.Stop();
                }
            });
        ((TaskInfo)LbTaskInfos.SelectedItem).Start();
        BtnPauseTask.IsVisible = true;
        BtnContinueTask.IsVisible = false;

        LbTaskInfos.ItemsSource = null;
        LbTaskInfos.ItemsSource = TaskInfos.Items.OrderByDescending(x => x.LastEditDateTime);

        UpdateTextFields(taskInfo);
        TbTodayTasks.Text = TodayTasksText;
        taskInfo.SaveData();
    }

    private void btnAddNewTask_Click(object? sender, RoutedEventArgs e)
    {
        LbTaskInfos.SelectedItem = null;
        TbTaskNumber.Text = string.Empty;
        TbTaskName.Text = string.Empty;
        TbProjectName.Text = string.Empty;
        TbTaskLink.Text = string.Empty;
        TbTaskFolder.Text = string.Empty;
        TbFullTaskName.Text = string.Empty;
        TbFullTaskDuration.Text = string.Empty;
        TbTodayTaskDuration.Text = string.Empty;
        BtnPauseTask.IsVisible = false;
        BtnContinueTask.IsVisible = false;
        BtnCreateTask.IsVisible = true;
    }

    private void btnAddEvrTask_Click(object? sender, RoutedEventArgs e)
    {
        AddEvrTask();
    }

    private void BtnSetTodayDate_Click(object? sender, RoutedEventArgs e)
    {
        DpTasksDate.SelectedDate = DateTime.Today;
    }

    private void BtnCopyTodayTasks_Click(object? sender, RoutedEventArgs e)
    {
        Clipboard?.SetTextAsync(TbTodayTasks.Text);
    }

    private async void BtnOpenJiraTask_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(TbTaskLink.Text))
            return;
        string jiraLink = TbTaskLink.Text.Trim();
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = jiraLink,
                UseShellExecute = true
            };
            Process.Start(psi);
        }
        catch (Exception exception)
        {
            await MessageBoxManager.GetMessageBoxStandard("Ошибка",
                exception.Message, ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error,
                WindowStartupLocation.CenterOwner).ShowAsync();
        }
    }

    private async void btnEvrDay_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button curBtn)
        {
            if (curBtn.Content == null) return;
            string? tskName = curBtn.Content.ToString();
            string? prjName = String.Empty;
            EverydayTaskInfoTemplate? evrdTmplForCrt =
                EverydayTaskInfoTemplates.Items.Find(tskTmp => tskTmp.Name == tskName);
            if (evrdTmplForCrt != null)
            {
                prjName = evrdTmplForCrt.ProjectName;
            }

            try
            {
                TaskInfos.Items.ToList()
                    .ForEach(i =>
                    {
                        if (i.TaskState == TaskState.Started)
                        {
                            i.Stop();
                        }
                    });
                TaskInfo taskInfo = new TaskInfo(tskName)
                {
                    ProjectName = prjName
                };
                TaskInfos.Items.Add(taskInfo);
                LbTaskInfos.ItemsSource = null;
                LbTaskInfos.ItemsSource = TaskInfos.Items.OrderByDescending(x => x.LastEditDateTime);
                TbTodayTasks.Text = TodayTasksText;
                LbTaskInfos.SelectedItem = taskInfo;
            }
            catch (Exception exception)
            {
                var box = MessageBoxManager.GetMessageBoxStandard("Ошибка!",
                    $"При создании задачи \"{tskName}\" произошла ошбибка: {exception}", ButtonEnum.Ok,
                    MsBox.Avalonia.Enums.Icon.Error,
                    WindowStartupLocation.CenterOwner);
                await box.ShowAsync();
            }
        }
    }

    private async void Control_OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (UserSettings.WorkingDayTimeStarts != null &&
            !UserSettings.WorkingDayTimeStarts.Select(x => x.Date).Contains(DateTime.Today))
        {
            var ownerWindow = this;
            SetWorkStartTimeWindow setWorkStartTimeWindow = new SetWorkStartTimeWindow();
            var dialogResult = await setWorkStartTimeWindow.ShowDialog<object?>(ownerWindow);

            if (dialogResult is null)
            {
                Close();
            }

            if (dialogResult is false)
            {
                Close();
            }

            if (dialogResult is TimeSpan drTimeSpan)
            {
                DateTime dateimeToAdd = DateTime.Today + drTimeSpan;
                UserSettings.WorkingDayTimeStarts.Add(dateimeToAdd);
                UserSettings.SaveWorkingDayTimeStarts();

                if (UserSettings.UnfinishedTasks != null && UserSettings.UnfinishedTasks.Count != 0)
                {
                    string unfinishedTasksString = string.Join("\n", UserSettings.UnfinishedTasks);
                    string message = $"Задачи: {unfinishedTasksString}\nне завершены.\nПродолжить?";

                    var mbResult = await MessageBoxManager.GetMessageBoxStandard("Продолжить?",
                        message, ButtonEnum.YesNo,
                        MsBox.Avalonia.Enums.Icon.Question).ShowAsync();

                    if (mbResult == ButtonResult.Yes)
                    {
                        foreach (TaskInfo taskInfo in UserSettings.UnfinishedTasks)
                        {
                            TaskInfos.Items.FirstOrDefault(x => x.Equals(taskInfo))?.Start();
                        }
                    }
                }

                Console.WriteLine(drTimeSpan);
            }
        }
    }

    private async void DelButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button delButton)
        {
            if (delButton.Parent is Grid parentGrid)
            {
                if (parentGrid.Children[0] is Button tskButton)
                {
                    string tskTemplateName = tskButton.Content.ToString();
                    EverydayTaskInfoTemplate evrdTmplForDel =
                        EverydayTaskInfoTemplates.Items.Find(tskTmp => tskTmp.Name == tskTemplateName);
                    if (evrdTmplForDel != null)
                    {
                        var mbResult = await MessageBoxManager.GetMessageBoxStandard("Удалить задачу",
                            $"Удалить задачу \"{tskTemplateName}\"?", ButtonEnum.YesNo,
                            MsBox.Avalonia.Enums.Icon.Warning).ShowAsync();

                        if (mbResult == ButtonResult.Yes)
                        {
                            parentGrid.IsVisible = false;
                            parentGrid.Margin = new Thickness(0);
                            parentGrid.Height = 0;
                            EverydayTaskInfoTemplates.Items.Remove(evrdTmplForDel);
                            EverydayTaskInfoTemplates.Save();
                        }
                    }
                }
            }
        }
    }

    private void DpTasksDate_SelectedDateChanged(object? sender, DatePickerSelectedValueChangedEventArgs e)
    {
        TbTodayTasks.Text = TodayTasksText;
        LblDateTasksText.Content = SelectedDate == DateTime.Today
            ? "Список задач за день"
            : $"Список задач за {SelectedDate:dd.MM.yyyy}";
    }

    private void lbTaskInfos_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        var selitem = LbTaskInfos.SelectedItem;
        if (selitem != null)
        {
            if (selitem is TaskInfo taskInfo)
            {
                TbTaskNumber.Text = taskInfo.TaskNumber;
                TbTaskName.Text = taskInfo.TaskName;
                TbProjectName.Text = taskInfo.ProjectName;
                TbTaskLink.Text = taskInfo.TaskLink;
                TbTaskFolder.Text = taskInfo.TaskFolder;
                TbFullTaskName.Text = taskInfo.FullTaskName;
                TbNote.Text = taskInfo.Note;
                BtnCreateTask.IsVisible = false;
                switch (taskInfo.TaskState)
                {
                    case TaskState.Started:
                        BtnPauseTask.IsVisible = true;
                        BtnContinueTask.IsVisible = false;
                        break;
                    case TaskState.Stopted:
                        BtnContinueTask.IsVisible = true;
                        BtnPauseTask.IsVisible = false;
                        break;
                }

                UpdateTextFields(taskInfo);
            }
        }
    }

    private void Items_CollectionChanged(object? sender,
        NotifyCollectionChangedEventArgs e)
    {
        TbTodayTasks.Text = TodayTasksText;
        LbTaskInfos.ItemsSource = null;
        LbTaskInfos.ItemsSource = TaskInfos.Items.OrderByDescending(x => x.LastEditDateTime);
    }

    private void MainWindow_OnClosed(object? sender, EventArgs e)
    {
        Projects.Save();
        TaskInfos.Save();
        UserSettings.SaveWorkingDayTimeStarts();
        UserSettings.SaveWorkingDayTimeEnds();
        UserSettings.SaveUnfinishedTasks();
        UserSettings.SaveSettingsBackup();
        EverydayTaskInfoTemplates.Save();
    }

    private void TbNote_TextChanged(object? sender, TextChangedEventArgs e)
    {
        var noteText = (sender as TextBox)?.Text;
        if (noteText != null)
        {
            var taskInfo = LbTaskInfos.SelectedItem as TaskInfo;
            TaskInfos.Items.FirstOrDefault(x => x.Equals(taskInfo))?.SetNote(noteText);
        }
    }

    private void tbSearchBox_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (TbSearchBox.Text != null)
        {
            string searchText = TbSearchBox.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(searchText))
            {
                LbTaskInfos.ItemsSource = TaskInfos.Items.OrderByDescending(x => x.LastEditDateTime);
            }
            else
            {
                var searchItems = TaskInfos.Items.Where(x => x.SearchString.Contains(searchText)).ToList();
                LbTaskInfos.ItemsSource =
                    new ObservableCollection<TaskInfo>(searchItems).OrderByDescending(x => x.LastEditDateTime);
            }
        }
    }

    private void tbNewEvrTask_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            AddEvrTask();
        }
    }

    private void Worker_DoWork(object? sender, DoWorkEventArgs e)
    {
        BackgroundWorker worker = (BackgroundWorker)sender;
        while (!worker.CancellationPending)
        {
            Thread.Sleep(60000);
            worker.ReportProgress(0);
        }
    }

    private void Worker_ProgressChanged(object? sender, ProgressChangedEventArgs e)
    {
        LbTaskInfos.ItemsSource = TaskInfos.Items.OrderByDescending(x => x.LastEditDateTime);
        var selitem = LbTaskInfos.SelectedItem;
        if (selitem != null)
        {
            TaskInfo? taskInfo = selitem as TaskInfo;
            UpdateTextFields(taskInfo);
        }

        TbTodayTasks.Text = TodayTasksText;
        UserSettings.SaveWorkingDayTimeStarts();
        TaskInfos.Save();
        SendNotification();
    }

    private async void wndMain_Closing(object? sender, WindowClosingEventArgs e)
    {
        if (_closingConfirmed)
        {
            e.Cancel = false;
            return;
        }

        if (!_closingConfirmed)
        {
            e.Cancel = true;
        }

        var box = MessageBoxManager.GetMessageBoxStandard("Закончить рабочий день?",
            "Закончить рабочий день?", ButtonEnum.YesNoCancel, MsBox.Avalonia.Enums.Icon.Question,
            WindowStartupLocation.CenterOwner);
        var mbResult = await box.ShowAsync();
        if (mbResult == ButtonResult.Cancel)
        {
            return;
        }

        if (mbResult == ButtonResult.Yes)
        {
            UserSettings.UnfinishedTasks = TaskInfos.Items.ActiveTasks;
            foreach (TaskInfo taskInfo in TaskInfos.Items.ActiveTasks)
            {
                taskInfo.Stop();
            }

            // Сохраняем время завершения рабочего дня
            UserSettings.SetWorkingDayTimeEnd(DateTime.Now);

            _closingConfirmed = true;
            Close();
        }

        if (mbResult == ButtonResult.No)
        {
            _closingConfirmed = true;
            Close();
        }
    }

    #endregion

    private void MenuItem_OnClick(object? sender, RoutedEventArgs e)
    {
#if WINDOWS
        try
        {
            var builder = new AppNotificationBuilder()
                // Добавляем аргументы, чтобы понимать, на какое уведомление кликнули
                // Заголовок (первый текст жирный)
                .AddText("Заголовок уведомления")
                // Сообщение (второй текст обычный)
                .AddText("Привет! Это тестовое сообщение из Avalonia!");
            // Можно добавить кнопку (опционально)

            // Создаем и показываем уведомление
            AppNotification notification = builder.BuildNotification();
            AppNotificationManager.Default.Show(notification);
        }
        catch (Exception exception)
        {
            Console.WriteLine(exception);
        }
        
#endif
    }

    private async void ProjectsMenuItem_OnClick(object? sender, RoutedEventArgs e)
    {
        var ownerWindow = this;
        WorkProjectsSettingsWindow window = new WorkProjectsSettingsWindow();
        var dialogResult = await window.ShowDialog<object?>(ownerWindow);
    }
}