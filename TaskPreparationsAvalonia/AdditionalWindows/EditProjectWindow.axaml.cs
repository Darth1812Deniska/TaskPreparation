using Avalonia.Controls;
using Avalonia.Interactivity;
using TaskPreparationCommonClasses;

namespace TaskPreparationsAvalonia.AdditionalWindows;

public partial class EditProjectWindow : Window
{
    public EditProjectWindow()
    {
        InitializeComponent();
        CmbProjectList.ItemsSource = Projects.Items;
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