using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeConcreteTools.Resources
{
    internal class DataStructs
    {
        internal struct ConcreteData
        {
            internal Element VerticalElement;
            internal List<Element> HorizontalElements;
        }
    }
}
