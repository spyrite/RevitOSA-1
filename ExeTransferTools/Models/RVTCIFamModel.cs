using Autodesk.Revit.DB;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeTransferTools.Models
{
    public class RVTCIFamModel : BindableBase
    {
        public readonly Family RVTCIFam;

        public readonly Document Doc;

        private string _name;
        public string Name { get => _name; }

        private List<ElementId> _ciIds;
        public List<ElementId> CIIds
        {
            get => _ciIds;
            set
            {
                if (SetProperty(ref _ciIds, value))
                    CICount = value.Count;
            }
        }

        private int _ciCount;
        public int CICount
        {
            get => _ciCount;
            set => SetProperty(ref _ciCount, value);
        }

        public RVTCIFamModel(Family rvtFam)
        {
            RVTCIFam = rvtFam;
            Doc = rvtFam.Document;
            _name = rvtFam.Name;
        }
    }
}
