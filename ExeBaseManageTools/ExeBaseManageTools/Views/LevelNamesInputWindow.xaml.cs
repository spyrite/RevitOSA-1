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


namespace RevitOSA.ExeBaseManageTools.Views
{
    /// <summary>
    /// Логика взаимодействия для SelectDocumentView.xaml
    /// </summary>
    public partial class LevelNamesInputWindow : MetroWindow
    {
        public LevelNamesInputWindow()
        {
            InitializeComponent();
            TextBox1.Text = Properties.LevelNames.Default.Prefix;
            TextBox2.Text = Properties.LevelNames.Default.Suffix;
            TextBox3.Text = Properties.LevelNames.Default.StartN.ToString();
        }

        private void OK_Button_Click(object sender, RoutedEventArgs e)
        {
            Properties.LevelNames.Default.Prefix = TextBox1.Text;
            Properties.LevelNames.Default.Suffix = TextBox2.Text;
            if (int.TryParse(TextBox3.Text, out int numValue))
                Properties.LevelNames.Default.StartN = numValue;

            Properties.LevelNames.Default.Save();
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
