using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Prism.Mvvm;
using RevitOSA.CoreMain.Caching;
using RevitOSA.ExeViewTranformUtils.Models;

namespace RevitOSA.ExeViewTranformUtils.ViewModels
{
    public class CopyRVTViewVM : BindableBase
    {
        private ViewCache _selectedRVTView;
        public ViewCache SelectedRVTView
        {
            get => _selectedRVTView;
            set => SetProperty(ref _selectedRVTView, value);
        }


        public CopyRVTViewVM() 
        {
            
        }
    }
}
