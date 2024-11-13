using System.IO;
using System.Xml.Serialization;

namespace NewTaskPreparation
{
    public static class TaskInfos
    {
        private const string TaskInfosFileName = "TaskInfos.xml";
        private static TaskInfoCollection _items;
        private static string _userSettingsDirectoryPath;

        public static TaskInfoCollection Items => _items;

        private static string UserSettingsDirectoryPath => _userSettingsDirectoryPath;
        private static string TaskInfosFileFullPath => GetTaskInfosFileFullPath();

        private static string GetTaskInfosFileFullPath()
        {
            return Path.Combine(UserSettingsDirectoryPath, TaskInfosFileName);
        }


        public static void SetUserSettingsDirectoryPath(string path)
        {
            _userSettingsDirectoryPath = path;
        }

        private static bool CheckUserSettingsDirectory()
        {
            return !File.Exists(TaskInfosFileName) && File.Exists(TaskInfosFileFullPath);
        }

        private static void MoveTaskInfos()
        {
            if (File.Exists(TaskInfosFileName))
            {
                File.Move(TaskInfosFileName, TaskInfosFileFullPath);
            }
        }

        public static void Load()
        {
            if (!CheckUserSettingsDirectory())
            {
                MoveTaskInfos();
            }
            TaskInfoCollection orderInfos = new TaskInfoCollection();
            XmlSerializer serializer = new XmlSerializer(typeof(TaskInfoCollection));
            if (File.Exists(TaskInfosFileFullPath))
            {
                using (FileStream fs = new FileStream(TaskInfosFileFullPath, FileMode.OpenOrCreate))
                {
                    orderInfos = (TaskInfoCollection)serializer.Deserialize(fs);
                }
            }

            _items = orderInfos;
        }

        public static void Save()
        {
            XmlSerializer serializer = new XmlSerializer(_items.GetType());
            using (FileStream fs = new FileStream(TaskInfosFileFullPath, FileMode.Create))
            {
                serializer.Serialize(fs, _items);
            }
        }
    }
}