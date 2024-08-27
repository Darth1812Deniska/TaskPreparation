using System.IO;
using System.Xml.Serialization;

namespace NewTaskPreparation
{
    public static class TaskInfos
    {
        private const string TaskInfosFileName = "TaskInfos.xml";
        private static TaskInfoCollection items;

        public static TaskInfoCollection Items => items;

        public static void Load()
        {
            TaskInfoCollection orderInfos = new TaskInfoCollection();
            ;
            XmlSerializer serializer = new XmlSerializer(typeof(TaskInfoCollection));
            if (File.Exists(TaskInfosFileName))
            {
                using (FileStream fs = new FileStream(TaskInfosFileName, FileMode.OpenOrCreate))
                {
                    orderInfos = (TaskInfoCollection)serializer.Deserialize(fs);
                }
            }

            items = orderInfos;
        }

        public static void Save()
        {
            XmlSerializer serializer = new XmlSerializer(items.GetType());
            using (FileStream fs = new FileStream(TaskInfosFileName, FileMode.Create))
            {
                serializer.Serialize(fs, items);
            }
        }
    }
}