using Autodesk.Revit.DB;
using MahApps.Metro.Controls;
using RevitOSA.ExeScheduleTools.Revit;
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
    /// Логика взаимодействия для SelectDocumentView.xaml
    /// </summary>
    public partial class SelectSourceScheduleView : MetroWindow
    {
        public SelectSourceScheduleView(Document doc)
        {
            InitializeComponent();
            ComboBox1.ItemsSource = new FilteredElementCollector(doc).OfClass(typeof(ViewSchedule)).Cast<ViewSchedule>()
                                                    .Select(schedule => schedule.Name).OrderBy(x => x).ToList();
            ComboBox1.SelectedValue = Properties.CloneScheduleHeader.Default.SourceScheduleName;
        }

        private void OK_Button_Click(object sender, RoutedEventArgs e)
        {
            Properties.CloneScheduleHeader.Default.SourceScheduleName = ComboBox1.SelectedValue.ToString() ;
            Properties.CloneScheduleHeader.Default.Save();
            DialogResult = true;
            Close();
        }
    }
}
