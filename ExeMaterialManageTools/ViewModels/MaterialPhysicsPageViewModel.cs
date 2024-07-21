using Prism.Mvvm;
using RevitOSA.ExeMaterialManageTools.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeMaterialManageTools.ViewModels
{
    public class MaterialPhysicsPageViewModel : BindableBase
    {
        public ObservableCollection<MaterialVM> Materials { get; set; }

        public MaterialPhysicsPageViewModel() { }
    }
}
