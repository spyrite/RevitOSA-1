using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RevitOSA.ExeSelectionTools
{
    [Transaction(TransactionMode.ReadOnly)]
    public class SelectMirroredWindows : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            List<ElementId> mirroredWindowIds = (from window in new FilteredElementCollector(inputData.Doc, inputData.View.Id).WherePasses(VoidFilters.Windows).Cast<FamilyInstance>()
                                                 where window.Mirrored == true
                                                 select window.Id).ToList();

            inputData.UISel.SetElementIds(mirroredWindowIds);

            return Result.Succeeded;
        }
    }
}
