using Autodesk.Revit.DB;
using RevitOSA.CoreMain.Caching;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Prism.Commands;
using System.Windows.Input;
using Revit.Async;
using RevitOSA.ExeFamilyManageTools.Views;

namespace RevitOSA.ExeFamilyManageTools.ViewModels
{
    public class BatchFamilyHandlingVM : BindableBase
    {
        public List<ViewSheetCache> Sheets { get; private set; }

        public BatchFamilyHandlingVM() 
        {

        }


        public ICommand AddFamiliesCommand { get => new DelegateCommand(AddFamilies); }

        private void AddFamilies()
        {
            FolderNavigationWindow foldersTree = new FolderNavigationWindow();
            foldersTree.DataContext = new FolderNavigationVM();

            foldersTree.ShowDialog();
        }
    }
}
