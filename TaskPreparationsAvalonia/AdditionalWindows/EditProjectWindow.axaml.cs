using Avalonia.Controls;
using Avalonia.Interactivity;
using TaskPreparationCommonClasses;

namespace TaskPreparationsAvalonia.AdditionalWindows;

public partial class EditProjectWindow : Window
{
    public EditProjectWindow(string? projectName)
    {
        InitializeComponent();
        CmbProjectList.ItemsSource = Projects.Items;

        if (!string.IsNullOrEmpty(projectName))
        {
            Project? project = Projects.Items?.Find(prj => prj.Name == projectName);

            if (project != null)
            {
                CmbProjectList.SelectedItem = project;
            }
        }
    }

    private void BtnOk_OnClick(object? sender, RoutedEventArgs e)
    {
        Close(CmbProjectList.SelectedItem as Project);
    }

    private void BtnCancel_OnClick(object? sender, RoutedEventArgs e)
    {
        Close(false);
    }
}