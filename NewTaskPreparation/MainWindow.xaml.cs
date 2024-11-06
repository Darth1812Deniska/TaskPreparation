using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Collections.ObjectModel;
using System.Globalization;
using System.ComponentModel;
using System.Threading;
using Dapplo.Jira;
using Dapplo.Jira.Query;
using Dapplo.Jira.Entities;
using System.Diagnostics;
using System.Windows.Forms;
using NewTaskPreparation.Properties;
using Application = System.Windows.Application;
using Button = System.Windows.Controls.Button;
using Clipboard = System.Windows.Clipboard;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;
using Visibility = System.Windows.Visibility;
using Notification.Wpf;

namespace NewTaskPreparation
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        //private readonly NotificationManager _notificationManager;

        #region Properties

        #region Jira

        private static string JiraLogin => Properties.Settings.Default["jira_login"].ToString();
        private static string JiraPassword => Properties.Settings.Default["jira_password"].ToString();
        private static Uri JiraUri => new Uri(Properties.Settings.Default["jira_uri"].ToString());
        private int EvrdNotificationInterval => (int)Properties.Settings.Default["evrd_notification_span"];
        private int TaskNotificationInterval => (int)Properties.Settings.Default["task_notification_span"];

        private JiraClient JiraClient { get; } = (JiraClient)JiraClient
            .Create(JiraUri)
            .SetBasicAuthentication(JiraLogin, JiraPassword);

        #endregion Jira

        private BackgroundWorker Worker { get; }
        public string TodayTasksText => GetTodayTasksText();

        private DateTime SelectedDate => GetSelectedDate();

        private NotificationManager NotificationManager => new NotificationManager();

        #endregion Properties

    #region Constructors

    /// <summary>
    /// Запуск утилиты
    /// </summary>
    public MainWindow()
        {
            InitializeComponent();
            TaskInfos.Load();
            UserSettings.LoadWorkingDayTimeStarts();
            EverydayTaskInfoTemplates.Load();
            UserSettings.LoadUnfinishedTasks();

            if (!UserSettings.WorkingDayTimeStarts.Select(x => x.Date).Contains(DateTime.Today))
            {
                SetWorkStartTimeWindow setWorkStartTimeWindow = new SetWorkStartTimeWindow();
                setWorkStartTimeWindow.ShowDialog();
                UserSettings.WorkingDayTimeStarts.Add(setWorkStartTimeWindow.SelectedDateTime);
                UserSettings.SaveWorkingDayTimeStarts();

                if (UserSettings.UnfinishedTasks.Count != 0)
                {
                    string unfinishedTasksString = string.Join("\n", UserSettings.UnfinishedTasks);
                    string message = $"Задачи: {unfinishedTasksString}\nне завершены.\nПродолжить?";
                    var mbResult = MessageBox.Show(message, "Продолжить?", MessageBoxButton.YesNo,
                        MessageBoxImage.Question);
                    if (mbResult == MessageBoxResult.Yes)
                    {
                        foreach (TaskInfo taskInfo in UserSettings.UnfinishedTasks)
                        {
                            TaskInfos.Items.FirstOrDefault(x => x.Equals(taskInfo))?.Start();
                        }
                    }
                }
            }


            LbTaskInfos.ItemsSource = TaskInfos.Items;
            TbTodayTasks.Text = TodayTasksText;
            LbTaskInfos.Items.SortDescriptions.Add(
                new SortDescription("LastEditDateTime", ListSortDirection.Descending));
            TaskInfos.Items.CollectionChanged += Items_CollectionChanged;

            foreach (EverydayTaskInfoTemplate template in EverydayTaskInfoTemplates.Items)
            {
                AddEverydayTaskInfoTemplateToStackPanel(template);
            }


            Worker = new BackgroundWorker()
            {
                WorkerReportsProgress = true,
                WorkerSupportsCancellation = true
            };
            Worker.DoWork += Worker_DoWork;
            Worker.ProgressChanged += Worker_ProgressChanged;
            Worker.RunWorkerAsync();
        }

        #endregion
        
        #region private methods

        private DateTime GetSelectedDate()
        {
            return DpTasksDate.SelectedDate ?? DateTime.Today;
        }

        private string GetTodayTasksText()
        {
            string currentDayOfWeek = CultureInfo.CurrentCulture.DateTimeFormat.GetDayName(SelectedDate.DayOfWeek);
            string currentDate = SelectedDate.ToString("dd.MM.yyyy");
            var taskInfos = DateTime.Today == SelectedDate
                ? TaskInfos.Items.TodayTasks
                : TaskInfos.Items.GetTasksByDate(SelectedDate);
            var tasks = taskInfos.Select(x => $"{x.FullTaskName} ({x.RoundedTodayTaskDuration})")
                .ToList();
            string joinedTasks = string.Join("\n", tasks);
            return $"\n*****\n\n{currentDayOfWeek}: {currentDate}\n{joinedTasks}";
        }

        private void AddEverydayTaskInfoTemplateToStackPanel(EverydayTaskInfoTemplate template)
        {
            Grid grid = new Grid();
            ColumnDefinition tskColumnDefinition = new ColumnDefinition();
            grid.ColumnDefinitions.Add(tskColumnDefinition);
            ColumnDefinition delColumnDefinition = new ColumnDefinition
            {
                Width = GridLength.Auto
            };
            grid.ColumnDefinitions.Add(delColumnDefinition);
            Button tskButton = new Button()
            {
                Content = template
            };
            tskButton.Click += btnEvrDaySo_Click;
            Button delButton = new Button()
            {
                Content = "X",
                Padding = new Thickness(2),
            };
            delButton.Click += DelButton_Click;

            grid.Children.Add(tskButton);
            grid.Children.Add(delButton);
            Grid.SetColumn(tskButton, 0);
            Grid.SetColumn(delButton, 1);

            grid.Margin = new Thickness(2);

            SpEvrdButtons.Children.Add(grid);
        }

        /// <summary>
        /// Поиск описания задачи
        /// </summary>
        /// <param name="issueKey">Номер (код) задачи</param>
        private async void SearchIssues(string issueKey)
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

        private void UpdateTextFields(TaskInfo taskInfo)
        {
            TbFullTaskDuration.Text = taskInfo.FullTaskDuration.ToString("N1");
            TbTodayTaskDuration.Text = taskInfo.TodayTaskDuration.ToString("N1");
        }

        private void AddEvrTask()
        {
            string newEvrTask = TbNewEvrTask.Text.Trim();
            if (string.IsNullOrEmpty(newEvrTask))
            {
                return;
            }

            EverydayTaskInfoTemplate everydayTaskInfo = new EverydayTaskInfoTemplate(newEvrTask);
            EverydayTaskInfoTemplates.Items.Add(everydayTaskInfo);

            AddEverydayTaskInfoTemplateToStackPanel(everydayTaskInfo);

            TbNewEvrTask.Clear();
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
            CalculateAndSendNotificationForTasks(evrdTasks, EvrdNotificationInterval);
            CalculateAndSendNotificationForTasks(businessTasks, TaskNotificationInterval);


        }

        private void CalculateAndSendNotificationForTasks(List<TaskInfo> taskInfos, int interval)
        {
            foreach (var task in taskInfos)
            {

                DateTime lastStartTime = task.TaskStarts.LastOrDefault();
                TimeSpan activeTimeSpan = DateTime.Now - lastStartTime;
                int notificationCount = (int)Math.Round(activeTimeSpan.TotalMinutes) / interval;
                if (notificationCount > task.NotificationsCount)
                {
                    string notificationText =
                        $"Задача \"{task.TaskName}\" в работе уже {Math.Round(activeTimeSpan.TotalMinutes)} минут";
                    var content = new NotificationContent
                    {
                        Title = "NewTaskPreparation", 
                        Message = notificationText, 
                        Type = NotificationType.Information
                    };
                    NotificationManager.Show(content);
                    task.AddNotification();
                }
            }
        }

        #endregion

        #region События

        private void BtnCopyTodayTasks_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(TbTodayTasks.Text);
        }

        private void btnEvrDaySo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button curBtn)
            {
                string tskName = curBtn.Content.ToString();
                TaskInfo taskInfo = new TaskInfo(tskName);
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
                LbTaskInfos.ItemsSource = null;
                LbTaskInfos.ItemsSource = TaskInfos.Items;
                TbTodayTasks.Text = TodayTasksText;
                LbTaskInfos.SelectedItem = taskInfo;
            }
        }

        private void tbNewEvrTask_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AddEvrTask();
            }
        }

        private void btnAddEvrTask_Click(object sender, RoutedEventArgs e)
        {
            AddEvrTask();
        }

        private void btnAddNewTask_Click(object sender, RoutedEventArgs e)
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
            BtnPauseTask.Visibility = Visibility.Hidden;
            BtnContinueTask.Visibility = Visibility.Hidden;
            BtnCreateTask.Visibility = Visibility.Visible;
        }

        private void btnContinueTask_Click(object sender, RoutedEventArgs e)
        {
            TaskInfo taskInfo = (TaskInfo)LbTaskInfos.SelectedItem;
            TaskInfo[] exArr = { taskInfo };
            TaskInfos.Items.Except(exArr).ToList()
                .ForEach(i =>
                {
                    if (i.TaskState == TaskState.Started)
                    {
                        i.Stop();
                    }
                });
            ((TaskInfo)LbTaskInfos.SelectedItem).Start();
            BtnPauseTask.Visibility = Visibility.Visible;
            BtnContinueTask.Visibility = Visibility.Hidden;

            LbTaskInfos.ItemsSource = null;
            LbTaskInfos.ItemsSource = TaskInfos.Items;

            UpdateTextFields(taskInfo);
            TbTodayTasks.Text = TodayTasksText;
            taskInfo.SaveData();
        }

        private void btnPauseTask_Click(object sender, RoutedEventArgs e)
        {
            ((TaskInfo)LbTaskInfos.SelectedItem).Stop();
            var taskInfo = (TaskInfo)LbTaskInfos.SelectedItem;
            BtnContinueTask.Visibility = Visibility.Visible;
            BtnPauseTask.Visibility = Visibility.Hidden;

            LbTaskInfos.ItemsSource = null;
            LbTaskInfos.ItemsSource = TaskInfos.Items;

            UpdateTextFields(taskInfo);
            TbTodayTasks.Text = TodayTasksText;
            taskInfo?.SaveData();
        }

        private void lbTaskInfos_SelectionChanged(object sender, SelectionChangedEventArgs e)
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
                    BtnCreateTask.Visibility = Visibility.Hidden;
                    switch (taskInfo.TaskState)
                    {
                        case TaskState.Started:
                            BtnPauseTask.Visibility = Visibility.Visible;
                            BtnContinueTask.Visibility = Visibility.Hidden;
                            break;
                        case TaskState.Stopted:
                            BtnContinueTask.Visibility = Visibility.Visible;
                            BtnPauseTask.Visibility = Visibility.Hidden;
                            break;
                    }

                    UpdateTextFields(taskInfo);
                }
            }
        }

        private void btnCopyFullTaskName_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(TbFullTaskName.Text);
        }

        private void btnCopyTaskFolder_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(TbTaskFolder.Text);
        }

        private void btnCreateTask_Click(object sender, RoutedEventArgs e)
        {
            string taskNumber = TbTaskNumber.Text.Trim();
            string taskName = TbTaskName.Text.Trim();
            string projectName = TbProjectName.Text.Trim();
            if (!string.IsNullOrEmpty(taskNumber) && !string.IsNullOrEmpty(taskName))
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
                BtnCreateTask.Visibility = Visibility.Hidden;
                BtnPauseTask.Visibility = Visibility.Visible;

                LbTaskInfos.ItemsSource = null;
                LbTaskInfos.ItemsSource = TaskInfos.Items;
                TbTodayTasks.Text = TodayTasksText;
                LbTaskInfos.SelectedItem = taskInfo;
            }
            else
            {
                MessageBox.Show("Не заполнены поля");
            }
        }

        private void Items_CollectionChanged(object sender,
            System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            TbTodayTasks.Text = TodayTasksText;
        }

        /// <summary>
        /// Таймер. Вызов фоновой задачи
        /// </summary>
        private void Worker_DoWork(object sender, DoWorkEventArgs e)
        {
            BackgroundWorker worker = (BackgroundWorker)sender;
            while (!worker.CancellationPending)
            {
                Thread.Sleep(60000);
                worker.ReportProgress(0);
            }
        }

        /// <summary>
        /// Фоновая задача по обновлению текстовых полей и сохранение данных
        /// </summary>
        private void Worker_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            LbTaskInfos.ItemsSource = TaskInfos.Items;
            var selitem = LbTaskInfos.SelectedItem;
            if (selitem != null)
            {
                TaskInfo taskInfo = selitem as TaskInfo;
                UpdateTextFields(taskInfo);
            }

            TbTodayTasks.Text = TodayTasksText;
            UserSettings.SaveWorkingDayTimeStarts();
            TaskInfos.Save();
            SendNotification();
        }

        private void DelButton_Click(object sender, RoutedEventArgs e)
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
                            MessageBoxResult mbResult = MessageBox.Show($"Удалить задачу \"{tskTemplateName}\"?",
                                "Удалить задачу",
                                MessageBoxButton.YesNo, MessageBoxImage.Warning);
                            if (mbResult == MessageBoxResult.Yes)
                            {
                                parentGrid.Visibility = Visibility.Hidden;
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

        private void btnFindIssue_Click(object sender, RoutedEventArgs e)
        {
            string taskCode = TbTaskNumber.Text.Trim();
            if (string.IsNullOrEmpty(taskCode))
            {
                return;
            }

            SearchIssues(taskCode);
        }

        private void wndMain_Closing(object sender, CancelEventArgs e)
        {
            var mbResult = MessageBox.Show("Закончить рабочий день?", "Закончить рабочий день?",
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);
            if (mbResult == MessageBoxResult.Cancel)
            {
                e.Cancel = true;
            }

            if (mbResult == MessageBoxResult.No)
            {
                e.Cancel = false;
            }

            if (mbResult == MessageBoxResult.Yes)
            {
                e.Cancel = false;
                UserSettings.UnfinishedTasks = TaskInfos.Items.ActiveTasks;
                foreach (TaskInfo taskInfo in TaskInfos.Items.ActiveTasks)
                {
                    taskInfo.Stop();
                }
            }
        }

        private void tbSearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = TbSearchBox.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(searchText))
            {
                LbTaskInfos.ItemsSource = TaskInfos.Items;
            }
            else
            {
                var searchItems = TaskInfos.Items.Where(x => x.SearchString.Contains(searchText)).ToList();
                LbTaskInfos.ItemsSource = new ObservableCollection<TaskInfo>(searchItems);
            }
        }

        private void btnOpenTaskFolder_Click(object sender, RoutedEventArgs e)
        {
            string taskFolderString = TbTaskFolder.Text.Trim();
            if (string.IsNullOrEmpty(taskFolderString))
            {
                return;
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

        private void BtnSetTodayDate_Click(object sender, RoutedEventArgs e)
        {
            DpTasksDate.SelectedDate = DateTime.Today;
        }

        private void DpTasksDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            TbTodayTasks.Text = TodayTasksText;
            LblDateTasksText.Content = SelectedDate == DateTime.Today
                ? "Список задач за день"
                : $"Список задач за {SelectedDate:dd.MM.yyyy}";
        }

        private void BtnOpenJiraTask_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(TbTaskLink.Text))
                return;
            string jiraLink = TbTaskLink.Text.Trim();
            try
            {
                var psi = new ProcessStartInfo()
                {
                    FileName = jiraLink,
                    UseShellExecute = true
                };
                Process.Start(psi);
            }
            catch (Exception exception)
            {
                MessageBox.Show(exception.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TbNote_TextChanged(object sender, TextChangedEventArgs e)
        {
            var noteText = (sender as TextBox)?.Text;
            if (noteText != null)
            {
                var taskInfo = LbTaskInfos.SelectedItem as TaskInfo;
                TaskInfos.Items.FirstOrDefault(x => x.Equals(taskInfo))?.SetNote(noteText);
            }
        }

        

        private void MainWindow_OnClosed(object sender, EventArgs e)
        {
            TaskInfos.Save();
            UserSettings.SaveWorkingDayTimeStarts();
            UserSettings.SaveUnfinishedTasks();
            EverydayTaskInfoTemplates.Save();
            Properties.Settings.Default.Save();
        }
        #endregion
    }
}