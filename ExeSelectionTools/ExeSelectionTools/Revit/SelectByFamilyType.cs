using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeSelectionTools.Revit
{
    [Transaction (TransactionMode.Manual)]
    public class SelectByFamilyType : IExternalCommand
    {
        private UIDocument _uidoc;
        private Document _doc;
        private ElementId _selectedId;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            _uidoc = commandData.Application.ActiveUIDocument;
            _doc = _uidoc.Document;
            _selectedId = _uidoc.Selection.GetElementIds().FirstOrDefault();

            if ( _selectedId == null ) { return Result.Cancelled; }

            if (_doc.GetElement(_selectedId) is FamilySymbol sym)
            {
                ElementFilter filter = new ElementClassFilter(typeof(FamilyInstance));
                List<ElementId> highlightIds = [.. sym.GetDependentElements(filter).Where(id => (_doc.GetElement(id) as FamilyInstance).Symbol.Id.IntegerValue == sym.Id.IntegerValue)];
                if (highlightIds.Any()) _uidoc.Selection.SetElementIds(highlightIds);
            }
            

            return Result.Succeeded;
        }
    }
}
