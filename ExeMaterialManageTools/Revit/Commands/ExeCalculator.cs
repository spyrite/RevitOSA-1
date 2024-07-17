using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using ExeMaterialManageTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeMaterialManageTools
{
    [Transaction(TransactionMode.Manual)]
    public class ExeCalculator : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Calculator calculator = new Calculator();
            calculator.ShowDialog();
            return Result.Succeeded;
        }
    }
}
