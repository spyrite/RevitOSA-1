using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeDimsChecker.Resources
{
    internal class DataStructs
    {
        internal struct DimData
        {
            internal ElementId Id;
            internal ElementId ViewId;
        }
    }
}
