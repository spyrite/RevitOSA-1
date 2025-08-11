using Autodesk.Revit.DB;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeSteelTools.Revit
{
    internal class RailingSelectionFilter : ISelectionFilter
    {
        internal readonly List<string> SupportedFamilyNames =
                                    [
                                        "301_Ограждение лестничных маршей_Тип 1.2 (Огражд_РабПлоск)",
                                        "301_Ограждение лестничных маршей_Тип 1.3 (Огражд_РабПлоск)"
                                    ];

        public bool AllowElement(Element elem)
        {
            return elem is FamilyInstance && SupportedFamilyNames.Contains((elem as FamilyInstance).Symbol.FamilyName);
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
}
