using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using TaskPreparationCommonClasses;

namespace TaskPreparationsAvalonia.AdditionalWindows;

public partial class WorkProjectsSettingsWindow : Window
{
    private List<Project>? _editedProjects;

    public WorkProjectsSettingsWindow()
    {
        InitializeComponent();
        if (Projects.Items != null)
        {
            _editedProjects = Projects.Items.Select(project => project.Clone()).ToList();
        }

        if (_editedProjects != null)
        {
            LbProjectList.ItemsSource = _editedProjects.OrderBy(project => project.Name);
        }
    }

    private void LbProjectList_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (LbProjectList.SelectedItem is Project project)
        {
            TbProjectName.Text = project.Name;
            TbProjectTfsPath.Text = project.TfsProjectPath;
            TbProjectGitPath.Text = project.GitRepositoryProjectPath;
        }
    }

    private void BtnApply_OnClick(object? sender, RoutedEventArgs e)
    {
        if (LbProjectList.SelectedItem is Project project)
        {
            project.GitRepositoryProjectPath = TbProjectGitPath.Text;
            project.TfsProjectPath = TbProjectTfsPath.Text;

            if (_editedProjects != null)
            {
                _editedProjects.Remove(project);
                _editedProjects.Add(project);
            }

            LbProjectList.ItemsSource = null;
            if (_editedProjects != null)
            {
                LbProjectList.ItemsSource = _editedProjects.OrderBy(project => project.Name);
            }

            LbProjectList.SelectedItem = project;
        }
    }

    private void BtnSave_OnClick(object? sender, RoutedEventArgs e)
    {
        if (_editedProjects != null)
        {
            foreach (var editedProject in _editedProjects)
            {
                if (Projects.Items != null)
                {
                    Projects.Items.Remove(editedProject);
                    Projects.Items.Add(editedProject);
                }
            }
        }
        this.Close();
    }

    private void BtnCancel_OnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}