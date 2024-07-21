using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;
using RevitOSA.CoreSettings.ResourcesOLP;
using System.Windows.Media.Media3D;
using Material = Autodesk.Revit.DB.Material;

namespace RevitOSA.ExeMaterialManageTools.Models
{
    public class MaterialVM
    {
        public Material RvtMaterial { get; set; }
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
            RvtMaterial = rvtMaterial;
            Name = rvtMaterial.Name;
            Id = rvtMaterial.Id;
            if (rvtMaterial.get_Parameter(new Guid(p_Material_Name)) != null) SpecName = rvtMaterial.get_Parameter(new Guid(p_Material_Name)).AsString();
            if (rvtMaterial.get_Parameter(new Guid(ADSK_Material_Ref)) != null) Reference = rvtMaterial.get_Parameter(new Guid(ADSK_Material_Ref)).AsString();
            if (rvtMaterial.get_Parameter(new Guid(ADSK_Material_CountType)) != null) CountType = rvtMaterial.get_Parameter(new Guid(ADSK_Material_CountType)).AsInteger();
            if (rvtMaterial.get_Parameter(new Guid(ADSK_Material_Units)) != null) Units = rvtMaterial.get_Parameter(new Guid(ADSK_Material_Units)).AsString();
            if (rvtMaterial.get_Parameter(new Guid(OLP_Material_Code)) != null) Code = rvtMaterial.get_Parameter(new Guid(OLP_Material_Code)).AsInteger();
        }
    }
}
