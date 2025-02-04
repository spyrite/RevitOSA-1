using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeScheduleTools.Resources
{
    internal class DataStructs
    {
        public struct ViewData(View view)
        {
            public string TypeName = view.GetType().Name;
            public double Depth;
            public double MinZ;
            public double MaxZ;
        }
    }
}
