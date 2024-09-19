using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeViewTranformUtils
{
    [Transaction(TransactionMode.Manual)]
    public class RemoveViewFromSheet : IExternalCommand
    {
        private ElementFilter viewportFilter = new ElementClassFilter(typeof(Viewport));
        private ElementFilter scheduleSheetInstanceFilter = new ElementClassFilter(typeof(ScheduleSheetInstance));

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);
            

            if (inputData.SelectedElemIds.Any())
            {
                List<View> views = new FilteredElementCollector(inputData.Doc, inputData.SelectedElemIds).OfClass(typeof(View)).Cast<View>().ToList();

                if (!views.Any())
                {
                    TaskDialog.Show("RevitOSA: Удаление видов с листов", "Не выбрано ни одного вида в диспетчере проекта. Команда отменена.");
                    return Result.Succeeded;
                }

                using (Transaction tx = new(inputData.Doc))
                {

                    tx.Start("RevitOSA: Удаление видов с листов");

                    foreach (View view in views)
                    {
                        List<ElementId> viewportIds = view.GetDependentElements(viewportFilter).ToList();
                        inputData.Doc.Delete(viewportIds.FindAll(id => (inputData.Doc.GetElement(id) as Viewport).OwnerViewId != ElementId.InvalidElementId));
                        List<ElementId> scheduleSheetInstanceIds = view.GetDependentElements(scheduleSheetInstanceFilter).ToList();
                        inputData.Doc.Delete(scheduleSheetInstanceIds);
                    }

                    tx.Commit();
                }
                return Result.Succeeded;
            }

            else
            {
                TaskDialog.Show("RevitOSA: Удаление видов с листов", "Не выбрано ни одного вида в диспетчере проекта. Команда отменена.");
                return Result.Succeeded;
            }               
        }
    }
}
