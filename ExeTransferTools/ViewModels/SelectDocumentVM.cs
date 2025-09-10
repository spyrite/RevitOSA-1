using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeTransferTools.ViewModels
{
    public class SelectDocumentVM : BindableBase
    {
        private string _selectedDocPath;
        public string SelectedDocPath { get => _selectedDocPath; set => SetProperty(ref _selectedDocPath, value); }

        public SelectDocumentVM()
        {
            _selectedDocPath = Properties.CopyElementsWithDimsAngTags.Default.SelectedDocPath;
        }
    }
}
