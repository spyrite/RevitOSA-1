using Autodesk.Revit.DB;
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
    /// Логика взаимодействия для RaiseProjectTemplateVersionView.xaml
    /// </summary>
    public partial class RaiseProjectTemplateVersionView : Window
    {

        public RaiseProjectTemplateVersionView()
        {
            InitializeComponent();
        }

        public string ShowInputView() => this.ShowDialog() == true ? TextBox1.Text : null;

        private void Button1_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }
}
