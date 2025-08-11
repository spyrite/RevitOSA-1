using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using static RevitOSA.ExeSteelTools.Properties.ConnectRailings;

namespace RevitOSA.ExeSteelTools.Revit
{
    [Transaction (TransactionMode.Manual)]
    public class ConnectRailings : IExternalCommand
    {
        private Document _doc;
        private UIDocument _uidoc;

        private FamilyInstance _primaryRailing;
        private FamilyInstance _secondaryRailing;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            _uidoc = commandData.Application.ActiveUIDocument;
            _doc = _uidoc.Document;

            try
            {
                _primaryRailing = _doc.GetElement(_uidoc.Selection.PickObject(ObjectType.Element, new RailingSelectionFilter(),
                "Выберите первый экземпляр поддерживаемого семейства ограждения")) as FamilyInstance;
            }
            catch { return Result.Cancelled; }

            try
            {
                _primaryRailing = _doc.GetElement(_uidoc.Selection.PickObject(ObjectType.Element, new RailingSelectionFilter(),
                "Выберите второй экземпляр поддерживаемого семейства ограждения")) as FamilyInstance;
            }
            catch { return Result.Cancelled; }

            


            return Result.Succeeded;
        }
    }
}
