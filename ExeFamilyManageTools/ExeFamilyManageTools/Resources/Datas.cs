using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using RevitOSA.ExeFamilyManageTools.Properties;

namespace RevitOSA.ExeFamilyManageTools.Resources
{
    public enum AddableParameterDataMode
    {
        ForPartialSchedulePars = 0,
        ForNegativeValueDim = 1,
    }

    public class Datas
    {
        public class AddableParameterData
        {
            private readonly string _replace1;
            private readonly string _replace2;

            public string PartName;
            public Guid AssociateGuid;
            public FamilyParameter FamParameter;

            public string DefName => FamParameter?.Definition.Name ?? string.Empty;
            public ParameterType ParType => FamParameter?.Definition.ParameterType ?? ParameterType.Invalid;
            public string FullName => (PartName.StartsWith("_") ? _replace1 : string.Empty) + (PartName.Replace("<...>", _replace2));

            public AddableParameterData()
            {
                _replace1 = AddPartialSchedulePars.Default.ParametersPrefix;
                _replace2 = AddPartialSchedulePars.Default.ParametersSuffix;
            }

            public AddableParameterData(AddableParameterDataMode mode)
            {
                switch (mode)
                {
                    case AddableParameterDataMode.ForPartialSchedulePars:
                        _replace1 = AddPartialSchedulePars.Default.ParametersPrefix;
                        _replace2 = AddPartialSchedulePars.Default.ParametersSuffix;
                        break;
                    case AddableParameterDataMode.ForNegativeValueDim:
                        _replace1 = string.Empty;
                        _replace2 = CreateNegativeValueDimensionAbility.Default.ParameterName;
                        break;
                }
                
            }
        }
    }
}
