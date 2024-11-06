using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace NewTaskPreparation
{
    

    public static class UserSettings
    {
        #region Константы

        private const string WorkingDayTimeStartsFileName = "workingDayTimeStarts.xml";

        private const string UnfinishedTasksFileName = "UnfinishedTasks.xml";

        #endregion

        #region Поля

        private static List<DateTime> _workingDayTimeStarts;
        private static List<TaskInfo> _unfinishedTasks = new List<TaskInfo>();

        #endregion

        #region Свойства

        public static DateTime WorkingDayTimeStart => GetWorkingDayTimeStart();

        public static List<TaskInfo> UnfinishedTasks
        {
            get => _unfinishedTasks;
            set => _unfinishedTasks = value;
        }

        public static DateTime WorkingDayTimeEnd => GetWorkingDayTimeEnd();
        public static List<DateTime> WorkingDayTimeStarts => _workingDayTimeStarts;

        #endregion

        #region Незавершенные задачи

        public static void LoadUnfinishedTasks()
        {
            List<TaskInfo> tasksInfo = new List<TaskInfo>();
            
            XmlSerializer serializer = new XmlSerializer(typeof(List<TaskInfo>));
            string curDirectory = Directory.GetCurrentDirectory();
            string filePath = Path.Combine(curDirectory, UnfinishedTasksFileName);
            if (File.Exists(filePath))
            {
                using (FileStream fs = new FileStream(filePath, FileMode.OpenOrCreate))
                {
                    tasksInfo = (List<TaskInfo>)serializer.Deserialize(fs);
                }
            }

            _unfinishedTasks = tasksInfo;
        }

        public static void SaveUnfinishedTasks()
        {
            XmlSerializer serializer = new XmlSerializer(_unfinishedTasks.GetType());
            string curDirectory = Directory.GetCurrentDirectory();
            string filePath = Path.Combine(curDirectory, UnfinishedTasksFileName);
            using (FileStream fs = new FileStream(filePath, FileMode.Create))
            {
                serializer.Serialize(fs, _unfinishedTasks);
            }
        }

        #endregion

        private static DateTime GetWorkingDayTimeStart()
        {
            DateTime lastDateTime = WorkingDayTimeStarts.OrderBy(x => x).Last();

            if (lastDateTime.Date == DateTime.Today)
            {
                return lastDateTime;
            }

            DateTime result = DateTime.Today;
            result.AddHours(8);
            result.AddMinutes(30);
            return result;
        }

        private static DateTime GetWorkingDayTimeEnd()
        {
            return WorkingDayTimeStart.AddHours(9);
        }

        public static void LoadWorkingDayTimeStarts()
        {
            List<DateTime> starts = new List<DateTime>();
            ;
            XmlSerializer serializer = new XmlSerializer(typeof(List<DateTime>));
            if (File.Exists(WorkingDayTimeStartsFileName))
            {
                using (FileStream fs = new FileStream(WorkingDayTimeStartsFileName, FileMode.OpenOrCreate))
                {
                    starts = (List<DateTime>)serializer.Deserialize(fs);
                }
            }

            _workingDayTimeStarts = starts;
        }

        public static void SaveWorkingDayTimeStarts()
        {
            XmlSerializer serializer = new XmlSerializer(_workingDayTimeStarts.GetType());
            using (FileStream fs = new FileStream(WorkingDayTimeStartsFileName, FileMode.Create))
            {
                serializer.Serialize(fs, _workingDayTimeStarts);
            }
        }
    }
}