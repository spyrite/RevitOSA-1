using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeSelectionTools
{
    [Transaction(TransactionMode.ReadOnly)]
    public class SelectMirroredDoors : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            List<ElementId> mirroredDoorIds = (from door in new FilteredElementCollector(inputData.Doc, inputData.View.Id).WherePasses(VoidFilters.Doors).Cast<FamilyInstance>()
                                               where door.Mirrored == true
                                               select door.Id).ToList();

            inputData.UISel.SetElementIds(mirroredDoorIds);

            return Result.Succeeded;
        }
    }
}
