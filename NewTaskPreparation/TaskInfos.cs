using System.IO;
using System.Xml.Serialization;

namespace NewTaskPreparation
{
    public static class TaskInfos
    {
        private const string TaskInfosFileName = "TaskInfos.xml";
        private static TaskInfoCollection _items;

        public static TaskInfoCollection Items => _items;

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

            _items = orderInfos;
        }

        public static void Save()
        {
            XmlSerializer serializer = new XmlSerializer(_items.GetType());
            using (FileStream fs = new FileStream(TaskInfosFileName, FileMode.Create))
            {
                serializer.Serialize(fs, _items);
            }
        }
    }
}