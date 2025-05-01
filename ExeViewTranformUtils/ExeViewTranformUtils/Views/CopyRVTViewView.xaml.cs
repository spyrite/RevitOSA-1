using MahApps.Metro.Controls;
using RevitOSA.ExeViewTranformUtils.ViewModels;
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

namespace RevitOSA.ExeViewTranformUtils.Views
{
    public partial class CopyRVTViewView : MetroWindow
    {
        private CopyRVTViewVM _mainVM;

        public CopyRVTViewView()
        {
            InitializeComponent();

            _mainVM = new CopyRVTViewVM();
            DataContext = _mainVM;

            Navigate_Button1_Click(null, null);
        }

        private void Navigate_Button1_Click(object sender, RoutedEventArgs e)
        {
            _mainVM.Mode = WorkMode.CopyViewPlans;
            ViewPlans_ListView.Visibility = Visibility.Visible;
            ViewSheets_DataGrid.Visibility = Visibility.Collapsed;
            RemoveViewLegend_Button.Visibility = Visibility.Collapsed;
        }

        private void Navigate_Button2_Click(object sender, RoutedEventArgs e)
        {
            _mainVM.Mode = WorkMode.CopyViewSections;
            ViewPlans_ListView.Visibility = Visibility.Collapsed;
            ViewSheets_DataGrid.Visibility = Visibility.Collapsed;
            RemoveViewLegend_Button.Visibility = Visibility.Collapsed;
        }

        private void Navigate_Button3_Click(object sender, RoutedEventArgs e)
        {
            _mainVM.Mode = WorkMode.CopyLegends;
            ViewPlans_ListView.Visibility = Visibility.Collapsed;
            ViewSheets_DataGrid.Visibility = Visibility.Visible;
            RemoveViewLegend_Button.Visibility = Visibility.Visible;
        }
    }
}
