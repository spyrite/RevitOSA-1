using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeSelectionTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class SelectRebarsFromRebarBarTypes : IExternalCommand
    {
        private UIDocument _uidoc;
        private Document _doc;
        private List<ElementId> _selectedIds;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            _uidoc = commandData.Application.ActiveUIDocument;
            _doc = _uidoc.Document;
            _selectedIds = [.. _uidoc.Selection.GetElementIds()];

            if (!_selectedIds.Any()) { return Result.Cancelled; }

            List<ElementId> rebarIds = [];
            ElementFilter rebarFilter = new ElementClassFilter(typeof(Rebar));
            foreach (RebarBarType barType in new FilteredElementCollector(_doc, _selectedIds).OfClass(typeof(RebarBarType)))
                rebarIds.AddRange(barType.GetDependentElements(rebarFilter));

            

            return Result.Succeeded;
        }
    }
}
