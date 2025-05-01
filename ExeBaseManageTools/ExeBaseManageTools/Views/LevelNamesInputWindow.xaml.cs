using Autodesk.Revit.DB;
using MahApps.Metro.Controls;
using RevitOSA.ExeBaseManageTools.ViewModels;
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
using TextBox = System.Windows.Controls.TextBox;


namespace RevitOSA.ExeBaseManageTools.Views
{
    /// <summary>
    /// Логика взаимодействия для SelectDocumentView.xaml
    /// </summary>
    public partial class LevelNamesInputWindow : MetroWindow
    {
        private LevelNamesVM _vm;

        public LevelNamesInputWindow()
        {
            InitializeComponent();

            _vm = new();
            DataContext = _vm;
            RadioButton2.IsChecked = !Properties.LevelNames.Default.WhiteSpace;
            switch (Properties.LevelNames.Default.Plus)
            {
                case true:
                    TextBox_Plus.Text = "+";
                    break;
                case false:
                    TextBox_Plus.Text = string.Empty;
                    break;
            }
        }

        private void TextBox_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is TextBox textBox)
            {
                switch (Properties.LevelNames.Default.Plus)
                {
                    case true:
                        textBox.Text = string.Empty;
                        Properties.LevelNames.Default.Plus = false;
                        break;
                    case false:
                        textBox.Text = "+";
                        Properties.LevelNames.Default.Plus = true;
                        break;
                }
                Properties.LevelNames.Default.Save();
            }
        }
    }
}
