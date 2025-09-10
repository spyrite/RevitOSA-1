using Autodesk.Revit.DB;
using MahApps.Metro.Controls;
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

namespace RevitOSA.ExeTransferTools.Views
{
    /// <summary>
    /// Логика взаимодействия для SelectDocumentView.xaml
    /// </summary>
    public partial class SelectDocumentView : MetroWindow
    {
        public SelectDocumentView()
        {
            InitializeComponent();
            ComboBox1.ItemsSource = Revit.CopyElementsWithDimsAngTags.AllDocs.ToDictionary(doc => doc.PathName);
            ComboBox1.SelectedItem = Properties.CopyElementsWithDimsAngTags.Default.SelectedDocPath;
        }

        private void OK_Button_Click(object sender, RoutedEventArgs e)
        {
            Revit.CopyElementsWithDimsAngTags.TargetDoc = (Document)ComboBox1.SelectedValue ;
            Properties.CopyElementsWithDimsAngTags.Default.SelectedDocPath = ComboBox1.SelectedValue.ToString();
            Properties.CopyElementsWithDimsAngTags.Default.Save();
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
