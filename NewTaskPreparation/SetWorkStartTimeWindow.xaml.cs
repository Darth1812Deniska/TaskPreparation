using System;
using System.Windows;

namespace NewTaskPreparation
{
    /// <summary>
    /// Логика взаимодействия для SetWorkStartTimeWindow.xaml
    /// </summary>
    public partial class SetWorkStartTimeWindow : Window
    {
        private DateTime _selectedDateTime;

        public DateTime SelectedDateTime => _selectedDateTime; 
        public SetWorkStartTimeWindow()
        {
            InitializeComponent();
            DtupDateSelect.Value = DateTime.Now;

        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            _selectedDateTime = DtupDateSelect.Value.Value;
            
            Close();
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            _selectedDateTime = DateTime.Today.AddHours(8).AddMinutes(30);
            Close();
        }
    }
}
