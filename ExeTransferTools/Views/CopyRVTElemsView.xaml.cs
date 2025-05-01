using MahApps.Metro.Controls;
using RevitOSA.ExeTransferTools.ViewModels;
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
    public partial class CopyRVTElemsView : MetroWindow
    {
        private CopyRVTElemsVM _mainVM;

        public CopyRVTElemsView()
        {
            InitializeComponent();

            _mainVM = new CopyRVTElemsVM();
            DataContext = _mainVM;

            Navigate_Button1_Click(null, null);
        }

        private void Navigate_Button1_Click(object sender, RoutedEventArgs e)
        {
            _mainVM.Mode = WorkMode.CopyCIs;
            CIFams_DataGrid.Visibility = Visibility.Visible;
            
        }

        private void Navigate_Button2_Click(object sender, RoutedEventArgs e)
        {
            _mainVM.Mode = WorkMode.CopyGroups;
            CIFams_DataGrid.Visibility = Visibility.Collapsed;
        }
    }
}
