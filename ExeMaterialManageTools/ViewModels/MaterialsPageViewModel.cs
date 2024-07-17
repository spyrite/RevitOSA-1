using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;
using Prism.Mvvm;
using RevitOSA.ExeMaterialManageTools.Models;

namespace RevitOSA.ExeMaterialManageTools.ViewModels
{
    public class MaterialsPageViewModel : BindableBase
    {
        public ObservableCollection<MaterialVM> Materials { get; set; }
        public MaterialVM SelectedMaterial 
        { 
            get => _selectedMaterial; 
            set
            {
                _selectedMaterial = value;
                RaisePropertyChanged(nameof(SelectedMaterial));
            }
        }

        private MaterialVM _selectedMaterial;

        public MaterialsPageViewModel()
        {
            Materials = new ObservableCollection<MaterialVM>();

            FilteredElementCollector rvtCollector = new FilteredElementCollector(ExeMaterialManager.Doc).OfClass(typeof(Material));
            foreach (Material material in rvtCollector) Materials.Add(new MaterialVM(material));
        }
    }
}
