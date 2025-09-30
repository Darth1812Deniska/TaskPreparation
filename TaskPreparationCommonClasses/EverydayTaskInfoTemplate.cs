using System.Xml.Serialization;

namespace TaskPreparationCommonClasses;

public class EverydayTaskInfoTemplate
{
    private string? _name;

    public string? Name { get => _name; set => _name = value; }
    public string? ProjectName { get; set; }

    public EverydayTaskInfoTemplate(string? name)
    {
        _name = name;
    }

    public EverydayTaskInfoTemplate()
    {
        return;
    }

    public override string? ToString()
    {
        return Name;
    }
}

public class EverydayTaskInfoTemplateCollection:List<EverydayTaskInfoTemplate>
{
    public new void Add(EverydayTaskInfoTemplate template)
    {
        base.Add(template);
    }
    public void Add(string? templateName)
    {
        EverydayTaskInfoTemplate template = new EverydayTaskInfoTemplate(templateName);
        base.Add(template);
    }
}

public static class EverydayTaskInfoTemplates
{
    private const string EverydayTaskInfoTemplateName = "EverydayTaskInfoTemplates.xml";
    private static EverydayTaskInfoTemplateCollection _items;
    private static string? _userSettingsDirectoryPath;

    public static EverydayTaskInfoTemplateCollection Items => _items;
    private static string? UserSettingsDirectoryPath => _userSettingsDirectoryPath;
    private static string EverydayTaskInfoTemplateFullPath => GetEverydayTaskInfoTemplateFullPath();
        
    public static void SetUserSettingsDirectoryPath(string? path)
    {
        _userSettingsDirectoryPath = path;
    }

    private static bool CheckUserSettingsDirectory()
    {
        return !File.Exists(EverydayTaskInfoTemplateName) && File.Exists(EverydayTaskInfoTemplateFullPath);
    }
        
    private static string GetEverydayTaskInfoTemplateFullPath()
    {
        return Path.Combine(UserSettingsDirectoryPath, EverydayTaskInfoTemplateName);
    }

    private static void MoveEverydayTaskInfoTemplates()
    {
        if (File.Exists(EverydayTaskInfoTemplateName))
        {
            File.Move(EverydayTaskInfoTemplateName, EverydayTaskInfoTemplateFullPath);
        }
    }
    public static void Load()
    {
        if (!CheckUserSettingsDirectory())
        {
            MoveEverydayTaskInfoTemplates();
        }
        EverydayTaskInfoTemplateCollection orderInfos = new EverydayTaskInfoTemplateCollection(); ;
        XmlSerializer serializer = new XmlSerializer(typeof(EverydayTaskInfoTemplateCollection));
        if (File.Exists(EverydayTaskInfoTemplateFullPath))
        {
            using FileStream fs = new FileStream(EverydayTaskInfoTemplateFullPath, FileMode.OpenOrCreate);
            orderInfos = (EverydayTaskInfoTemplateCollection)serializer.Deserialize(fs);
        }
        _items = orderInfos;
    }

    public static void Save()
    {
        XmlSerializer serializer = new XmlSerializer(_items.GetType());
        using FileStream fs = new FileStream(EverydayTaskInfoTemplateFullPath, FileMode.Create);
        serializer.Serialize(fs, _items);
    }
}