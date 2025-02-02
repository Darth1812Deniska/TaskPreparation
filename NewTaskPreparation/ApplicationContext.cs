using Microsoft.EntityFrameworkCore;
using TaskPreparationCommonClasses;

namespace NewTaskPreparation;

public sealed class ApplicationContext : DbContext
{
    public DbSet<TaskInfo> DataBaseTaskInfos => Set<TaskInfo>();
    public ApplicationContext() => Database.EnsureCreated();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite("Data Source=NewTaskPreparation.db");
    }
}