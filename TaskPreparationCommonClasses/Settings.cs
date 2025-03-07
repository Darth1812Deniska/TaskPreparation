namespace TaskPreparationCommonClasses;

public class Settings
{
    public string? JiraLogin { get; set; }
    public string? JiraPassword { get; set; }
    public string? JiraUriString { get; set; }
    public string? JiraUriBrowse { get; set; }
    public int? EvrdNotificationSpan { get; set; }
    public int? TaskNotificationSpan { get; set; }
    public string? TaskDirectoryPath { get; set; }

    public Settings()
    {
        return;
    }
    
}