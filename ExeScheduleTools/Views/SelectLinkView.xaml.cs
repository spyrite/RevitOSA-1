using Autodesk.Revit.DB;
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
    public partial class SelectLinkView : Window
    {
        public SelectLinkView(Document doc)
        {
            InitializeComponent();
            ComboBox1.ItemsSource = new FilteredElementCollector(doc).OfClass(typeof(RevitLinkInstance)).Cast<RevitLinkInstance>()
                                                    .Select(link => new KeyValuePair<string, string>(link.Name, link.get_Parameter(BuiltInParameter.RVT_LINK_INSTANCE_NAME).AsString()))
                                                    .ToDictionary(x => x.Key, x => x.Value);

        }

        private void OK_Button_Click(object sender, RoutedEventArgs e)
        {
            SetScheduleFilterOfLink.LinkName = ComboBox1.SelectedValue.ToString() ;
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
