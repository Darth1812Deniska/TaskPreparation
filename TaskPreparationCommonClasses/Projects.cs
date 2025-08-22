using System.Xml.Serialization;

namespace TaskPreparationCommonClasses;

public static class Projects
{
    private const string ProjectsFileName = "Projects.xml";
    private static List<Project>? _items = new();
    private static string? _userSettingsDirectoryPath = string.Empty;

    public static List<Project>? Items => _items;
    private static List<string?> AllProjectsNameList => GetAllProjectsNameList();
    private static List<Project> AllProjectsList => GetAllProjectsList();
    private static List<Project>? NewProjectsList => GetNewProjectsList();
    public static List<Project>? UpdatedProjectsList => GetUpdatedProjectsList();
    private static string? UserSettingsDirectoryPath => _userSettingsDirectoryPath;

    private static string ProjectsFileFullPath => GetProjectsFileFullPath();

    private static string GetProjectsFileFullPath()
    {
        if (UserSettingsDirectoryPath == null)
        {
            throw new Exception("UserSettingsDirectoryPath is null");
        }

        return Path.Combine(UserSettingsDirectoryPath, ProjectsFileName);
    }

    public static void SetUserSettingsDirectoryPath(string? path)
    {
        _userSettingsDirectoryPath = path;
    }

    // Получение всех строковых значений из поля  Название проекта
    private static List<string?> GetAllProjectsNameList()
    {
        if (TaskInfos.Items != null)
            return TaskInfos.Items.Select(info => info.ProjectName)
                .Where(projectName => !string.IsNullOrEmpty(projectName))
                .ToList();
        return [];
    }

    // Создание объектов на основе списка проектов
    private static List<Project> GetAllProjectsList()
    {
        List<Project> result = new List<Project>();
        foreach (var projectName in AllProjectsNameList)
        {
            if (projectName != null && !string.IsNullOrEmpty(projectName.Trim()))
            {
                var project = new Project(projectName);
                result.Add(project);
            }
        }

        return result;
    }

    // Получение новых объектов, которые ранее не были сохранены
    private static List<Project>? GetNewProjectsList()
    {
        List<Project>? result = new List<Project>();
        foreach (var project in AllProjectsList)
        {
            if (Items != null && !Items.Contains(project))
            {
                result.Add(project);
            }
        }

        return result;
    }

    // Обновленный список объектов
    private static List<Project> GetUpdatedProjectsList()
    {
        List<Project> result = new List<Project>();
        if (Items != null)
        {
            result = result.Union(Items).ToList();
        }

        if (NewProjectsList != null)
        {
            result = result.Union(NewProjectsList).ToList();
        }

        return result;
    }

    public static void Load()
    {
        List<Project>? projects = new();
        XmlSerializer serializer = new XmlSerializer(typeof(List<Project>));
        if (File.Exists(ProjectsFileFullPath))
        {
            using FileStream fs = new FileStream(ProjectsFileFullPath, FileMode.OpenOrCreate);
            projects = (List<Project>)serializer.Deserialize(fs);
        }

        _items = projects;
    }

    public static void IncludeUpdatedProjectLst()
    {
        var projects = GetUpdatedProjectsList();
        _items = projects;
    }

    public static void Save()
    {
        if (_items != null)
        {
            XmlSerializer serializer = new XmlSerializer(_items.GetType());
            using (FileStream fs = new FileStream(ProjectsFileFullPath, FileMode.Create))
            {
                serializer.Serialize(fs, _items);
            }
        }
    }
}