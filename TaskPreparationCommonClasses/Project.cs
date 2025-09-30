namespace TaskPreparationCommonClasses;

public class Project
{
    public string Name { get; set; }
    public string? TfsProjectPath { get; set; }
    public string? GitRepositoryProjectPath { get; set; }

    public Project()
    {
    }

    public Project(string name)
    {
        Name = name;
    }

    // Метод для создания копии объекта
    public Project Clone()
    {
        return new Project
        {
            Name = this.Name,
            TfsProjectPath = this.TfsProjectPath,
            GitRepositoryProjectPath = this.GitRepositoryProjectPath
        };
    }

    private bool Equals(Project other)
    {
        return Name == other.Name;
    }

    public override bool Equals(object? obj)
    {
        if (obj is null) return false;
        if (ReferenceEquals(this, obj)) return true;
        return obj.GetType() == GetType() && Equals((Project)obj);
    }

    public override int GetHashCode()
    {
        return Name.GetHashCode();
    }

    public override string ToString()
    {
        return Name;
    }
}