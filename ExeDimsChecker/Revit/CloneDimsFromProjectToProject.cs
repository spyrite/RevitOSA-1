using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;

namespace ExeDimsChecker.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class CloneDimsFromProjectToProject : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new(commandData);

            

            return Result.Succeeded;
        }
    }
}
