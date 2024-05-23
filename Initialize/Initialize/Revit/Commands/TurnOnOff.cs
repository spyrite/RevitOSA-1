using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using ricaun.Revit.UI;
using System;

namespace RevitOSA.Initialize
{
    [Transaction(TransactionMode.Manual)]
    public class TurnOn : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            App.InitializeButtons[0].Visible = false;
            App.InitializeButtons[1].Visible = true;

            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class TurnOff : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            App.InitializeButtons[0].Visible = true;
            App.InitializeButtons[1].Visible = false;

            return Result.Succeeded;
        }
    }
}
