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

            List<Element> rebarBarTypes = [.. new FilteredElementCollector(_doc, _selectedIds).OfClass(typeof(RebarBarType)).ToElements()];
            List<ElementId> rebarIds = [];
            ElementFilter rebarFilter = new ElementClassFilter(typeof(Rebar));
            
            foreach (RebarBarType barType in rebarBarTypes)
                rebarIds.AddRange(barType.GetDependentElements(rebarFilter));

            if (rebarIds.Any())
                TaskDialog.Show("RevitOSA: Выбор арматуры", $"Обнаружены экземпляры арматурных стержней в количестве: {rebarIds.Count}" +
                                $" для выбранных типовв в количестве {rebarBarTypes.Count}.");
            else
                TaskDialog.Show("RevitOSA: Выбор арматуры", "Экземпляры арматурных стержней  для выбранных типов не обнаружены.");

            return Result.Succeeded;
        }
    }
}
