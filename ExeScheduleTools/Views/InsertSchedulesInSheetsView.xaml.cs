using Autodesk.Revit.DB;
using RevitOSA.ExeScheduleTools.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace RevitOSA.ExeScheduleTools.Views
{
    /// <summary>
    /// Логика взаимодействия для InsertSchedulesOnSheetsView.xaml
    /// </summary>
    public partial class InsertSchedulesInSheetsView : Window
    {
        public InsertSchedulesInSheetsView(Document doc, List<ViewSchedule> schedules)
        {
            InitializeComponent();
            DataContext = new InsertSchedulesInSheetsViewModel(doc, schedules);
        }

        private void OK_Button_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void Cancel_Button_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
