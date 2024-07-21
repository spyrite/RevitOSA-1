using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Autodesk.Revit.DB;
using Prism.Mvvm;
using RevitOSA.ExeMaterialManageTools.Models;

namespace RevitOSA.ExeMaterialManageTools.ViewModels
{
    public class MaterialsPageViewModel : BindableBase
    {
        public XElement SelectedElement
        {
            get => _selectedElement;
            set
            {
                _selectedElement = value;
                RaisePropertyChanged(nameof(SelectedElement));
            }
        }

        public ObservableCollection<MaterialVM> Materials { get; set; }

        private XElement _selectedElement;

        public MaterialsPageViewModel() { }
    }
}
