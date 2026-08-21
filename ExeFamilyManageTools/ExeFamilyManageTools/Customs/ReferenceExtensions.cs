using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeFamilyManageTools.Customs
{
    public static class ReferenceExtensions
    {
        public static Element GetElement(this Reference reference, Document doc) => doc.GetElement(reference);
    }
}
