using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeFamilyManageTools.Customs
{
    public static class ListExtensions
    {
        public static ReferenceArray ToReferenceArray(this List<Reference> list)
        {
            ReferenceArray refArray = new();
            list.ForEach(r => refArray.Append(r));
            return refArray;
        }
    }
}
