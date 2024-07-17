using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.ExeMaterialManageTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeMaterialManageTools
{
    [Transaction(TransactionMode.Manual)]
    public class ExeMaterialManager : IExternalCommand
    {
        public static Document Doc;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Doc = commandData.Application.ActiveUIDocument.Document;
            MaterialManagerWindow materialManagerWindow = new MaterialManagerWindow();
            materialManagerWindow.ShowDialog();
            return Result.Succeeded;
        }
    }
}
