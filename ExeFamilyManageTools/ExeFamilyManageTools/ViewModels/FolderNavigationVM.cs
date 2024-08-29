using FilterTreeControlWPF;
using RevitOSA.ExeFamilyManageTools.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeFamilyManageTools.ViewModels
{
    public class FolderNavigationVM
    {
        private ObservableCollection<FolderModel> listEtudes;
        public ObservableCollection<FolderModel> ListEtudes
        {
            get
            {
                if (listEtudes.Count == 0)
                {
                    var root = new ObservableCollection<FolderModel>
                {
                    new FolderModel("C:\\temp\\")
                };
                    listEtudes = root;
                }
                return listEtudes;
            }
        }

        public ObservableCollection<Object> RootDirectoryItems { get; } = new ObservableCollection<object>();

        public FolderNavigationVM() { }
    }
}
