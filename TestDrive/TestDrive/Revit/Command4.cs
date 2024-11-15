using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.TestDrive.Revit
{
    [Transaction(TransactionMode.ReadOnly)]
    public class Command4 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            List<ViewPlan> viewPlans = new FilteredElementCollector(inputData.Doc).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(view => !view.IsTemplate).ToList();


            TaskDialog.Show("RevitOSA: Информация", "Количество видов в плане в модели: " + viewPlans.Count());

            return Result.Succeeded;
        }
    }
}
