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
        }
    }
}
