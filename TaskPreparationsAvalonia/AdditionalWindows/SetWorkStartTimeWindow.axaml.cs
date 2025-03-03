using System;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace TaskPreparationsAvalonia.AdditionalWindows;

public partial class SetWorkStartTimeWindow : Window
{
    public SetWorkStartTimeWindow()
    {
        InitializeComponent();
        DtupDateSelect.SelectedTime = DateTime.Now.TimeOfDay;
    }

    private void btnOK_Click(object? sender, RoutedEventArgs e)
    {
        Close(DtupDateSelect.SelectedTime);
    }

    private void btnCancel_Click(object? sender, RoutedEventArgs e)
    {
        Close(false);
    }
}