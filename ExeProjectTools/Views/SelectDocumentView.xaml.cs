using Autodesk.Revit.DB;
using RevitOSA.ExeProjectTools.Revit;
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

namespace RevitOSA.ExeProjectTools.Views
{
    /// <summary>
    /// Логика взаимодействия для SelectDocumentView.xaml
    /// </summary>
    public partial class SelectDocumentView : Window
    {
        public SelectDocumentView(List<Document> docs)
        {
            InitializeComponent();
            ComboBox1.ItemsSource = docs.ToDictionary(doc => doc.PathName);
        }

        private void OK_Button_Click(object sender, RoutedEventArgs e)
        {
            RecoverInstaceParameterValues.SourceDoc = (Document)ComboBox1.SelectedValue;
            RecoverTags.SourceDoc = (Document)ComboBox1.SelectedValue;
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
