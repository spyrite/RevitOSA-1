using MahApps.Metro.Controls;
using RevitOSA.ExeFamilyManageTools.ViewModels;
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
    public partial class BatchFamilyHandlingWindow : MetroWindow
    {
        private BatchFamilyHandlingVM _mainVM;

        public BatchFamilyHandlingWindow()
        {
            InitializeComponent();

            _mainVM = new BatchFamilyHandlingVM();
            DataContext = _mainVM;
        }
    }
}
