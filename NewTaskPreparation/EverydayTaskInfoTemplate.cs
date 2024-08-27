using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

namespace NewTaskPreparation
{
    public class EverydayTaskInfoTemplate
    {
        private string name;

        public string Name { get => name; set => name = value; }

        public EverydayTaskInfoTemplate(string name)
        {
            Name = name;
        }

        public EverydayTaskInfoTemplate()
        {
        }

        public override string ToString()
        {
            return Name.ToString();
        }
    }

    public class EverydayTaskInfoTemplateCollection:List<EverydayTaskInfoTemplate>
    {
        public EverydayTaskInfoTemplateCollection() { }
        public new void Add(EverydayTaskInfoTemplate template)
        {
            base.Add(template);
        }
        public void Add(string templateName)
        {
            EverydayTaskInfoTemplate template = new EverydayTaskInfoTemplate(templateName);
            base.Add(template);
        }
    }

    public static class EverydayTaskInfoTemplates
    {
        private const string EverydayTaskInfoTemplateName = "EverydayTaskInfoTemplates.xml";
        private static EverydayTaskInfoTemplateCollection items;

        public static EverydayTaskInfoTemplateCollection Items => items;
        public static void Load()
        {
            EverydayTaskInfoTemplateCollection orderInfos = new EverydayTaskInfoTemplateCollection(); ;
            XmlSerializer serializer = new XmlSerializer(typeof(EverydayTaskInfoTemplateCollection));
            if (File.Exists(EverydayTaskInfoTemplateName))
            {
                using (FileStream fs = new FileStream(EverydayTaskInfoTemplateName, FileMode.OpenOrCreate))
                {
                    orderInfos = (EverydayTaskInfoTemplateCollection)serializer.Deserialize(fs);
                }
            }
            items = orderInfos;
        }

        public static void Save()
        {
            XmlSerializer serializer = new XmlSerializer(items.GetType());
            using (FileStream fs = new FileStream(EverydayTaskInfoTemplateName, FileMode.Create))
            {
                serializer.Serialize(fs, items);
            }
        }
    }
}
