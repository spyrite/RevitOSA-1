using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;
using RevitOSA.CoreSettings.ResourcesOLP;

namespace RevitOSA.ExeMaterialManageTools.Models
{
    public class MaterialVM
    {
        public string Name { get; set; }
        public ElementId Id { get; set; }
        public string SpecName { get; set; }
        public string Reference { get; set; }
        public int CountType { get; set; } 
        public string Units { get; set; }
        public int Code { get; set; }

        private Document _doc;

        public MaterialVM(Material rvtMaterial) 
        {
            _doc = rvtMaterial.Document;
            Name = rvtMaterial.Name;
            Id = rvtMaterial.Id;
            SpecName = rvtMaterial.get_Parameter(new Guid(p_Material_Name)).AsString();
            Reference = rvtMaterial.get_Parameter(new Guid(ADSK_Material_Ref)).AsString();
            CountType = rvtMaterial.get_Parameter(new Guid(ADSK_Material_CountType)).AsInteger();
            Units = rvtMaterial.get_Parameter(new Guid(ADSK_Material_Units)).AsString();
            Code = rvtMaterial.get_Parameter(new Guid(OLP_Material_Code)).AsInteger();
        }
    }
}
