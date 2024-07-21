
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;
using Prism.Mvvm;
using RevitOSA.ExeMaterialManageTools.Models;
using RevitOSA.ExeMaterialManageTools.Views;

namespace RevitOSA.ExeMaterialManageTools.ViewModels
{
    public class MaterialManagerWindowViewModel : BindableBase
    {
        public ObservableCollection<MaterialVM> Materials { get; set; }
        public MaterialsPage MaterialsPage { get; }
        public MaterialParametersPage MaterialParametersPage { get; }
        public MaterialGraphicsPage MaterialGraphicsPage { get; }
        public MaterialPhysicsPage MaterialPhysicsPage { get; }


        private MaterialVM _selectedMaterial;

        public MaterialManagerWindowViewModel()
        {
            Materials = new ObservableCollection<MaterialVM>();

            FilteredElementCollector rvtCollector = new FilteredElementCollector(ExeMaterialManager.Doc).OfClass(typeof(Material));
            foreach (Material material in rvtCollector) Materials.Add(new MaterialVM(material));

            MaterialsPage = new MaterialsPage();
            MaterialsPage.DataContext = new MaterialsPageViewModel();
            (MaterialsPage.DataContext as MaterialsPageViewModel).Materials = Materials;

            MaterialParametersPage = new MaterialParametersPage();
            MaterialParametersPage.DataContext = new MaterialParametersPageViewModel();
            (MaterialParametersPage.DataContext as MaterialParametersPageViewModel).Materials = Materials;

            MaterialGraphicsPage = new MaterialGraphicsPage();
            MaterialGraphicsPage.DataContext = new MaterialGraphicsPageViewModel();
            (MaterialGraphicsPage.DataContext as MaterialGraphicsPageViewModel).Materials = Materials;

            MaterialPhysicsPage = new MaterialPhysicsPage();
            MaterialPhysicsPage.DataContext = new MaterialPhysicsPageViewModel();
            (MaterialPhysicsPage.DataContext as MaterialPhysicsPageViewModel).Materials = Materials;
        }
    }
}
