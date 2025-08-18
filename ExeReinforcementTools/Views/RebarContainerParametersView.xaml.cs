using RevitOSA.ExeReinforcementTools.Properties;
using RevitOSA.ExeReinforcementTools.ViewModels;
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

namespace RevitOSA.ExeReinforcementTools.Views
{
    /// <summary>
    /// Логика взаимодействия для RebarConatinerParametersView.xaml
    /// </summary>
    public partial class RebarContainerParametersView : Window
    {
        public RebarContainerParametersView(RebarContainerParametersVM vm)
        {
            //InitializeComponent();
            DataContext = vm;
        }

        private void OKButton_Click(object sender, RoutedEventArgs e)
        {
            AssembleRebarContainer.Default.Save();
            DialogResult = true;
            Close();
        }
    }
}
