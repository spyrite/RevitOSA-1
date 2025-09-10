using Autodesk.Revit.DB;
using RevitOSA.ExeFamilyManageTools.Revit;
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

namespace RevitOSA.ExeFamilyManageTools.Views
{
    public partial class InputPrefixView : Window
    {
        public InputPrefixView()
        {
            InitializeComponent();
            TextBox1.Text = Properties.AddPartialSchedulePars.Default.ParametersPrefix;
            TextBox2.Text = Properties.AddPartialSchedulePars.Default.ParametersSuffix;
        }

        private void OK_Button_Click(object sender, RoutedEventArgs e)
        {
            Properties.AddPartialSchedulePars.Default.ParametersPrefix = TextBox1.Text;
            Properties.AddPartialSchedulePars.Default.ParametersSuffix = TextBox2.Text;
            Properties.AddPartialSchedulePars.Default.Save();
            DialogResult = true;
            Close();
        }
    }
}
