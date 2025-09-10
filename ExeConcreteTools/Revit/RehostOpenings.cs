using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeConcreteTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class RehostOpenings : IExternalCommand
    {
        private UIDocument _uiDoc;
        private Document _doc;
        private List<ElementId> _selectedIds;
        private Dictionary<FamilyInstance, Element> _selectedOpenings;

        private ElementFilter _openingFilter = new LogicalOrFilter(
            [
                new ElementCategoryFilter(BuiltInCategory.OST_Doors),
                new ElementCategoryFilter(BuiltInCategory.OST_Windows)
            ]
            );

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            _uiDoc = commandData.Application.ActiveUIDocument;
            _doc = _uiDoc.Document;
            _selectedIds = [.. _uiDoc.Selection.GetElementIds()];

            if (!_selectedIds.Any()) return Result.Cancelled;

            _selectedOpenings = new FilteredElementCollector(_doc, _selectedIds).OfClass(typeof(FamilyInstance))
                .WherePasses(_openingFilter).Cast<FamilyInstance>().ToDictionary(inst => inst, inst => inst.Host);

            if (!_selectedOpenings.Any()) return Result.Cancelled;

            using (Transaction tx = new(_doc, "RevitOSA: Рехостинг отверстий"))
            {
                tx.Start();

                foreach (FamilyInstance opening in _selectedOpenings.Keys) 
            }

            return Result.Succeeded;
        }
    }
}
