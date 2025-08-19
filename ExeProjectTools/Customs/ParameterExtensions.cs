using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeProjectTools.Customs
{
    public static class ParameterExtensions
    {
        public static Parameter SetObjectValue(this Parameter par, object value)
        {
            if (value != null && !par.IsReadOnly)
                switch (par.StorageType)
                {
                    case StorageType.Integer: par.Set((int)value); break;
                    case StorageType.Double: par.Set((double)value); break;
                    case StorageType.String: par.Set(value.ToString()); break;
                    case StorageType.ElementId: par.Set(value as ElementId); break;
                }

            return par;
        }
    }
}
