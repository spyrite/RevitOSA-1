using Autodesk.Revit.Creation;
using RevitOSA.ExeMaterialManageTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeMaterialManageTools.ViewModels
{
    public class MaterialManagerWindowViewModel
    {
        public MaterialsPage MaterialsPage { get; }

        

        public MaterialManagerWindowViewModel()
        {
            MaterialsPage = new MaterialsPage();
            MaterialsPage.DataContext = new MaterialsPageViewModel();
        }
    }
}
