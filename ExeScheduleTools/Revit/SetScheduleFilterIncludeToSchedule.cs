using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreSettings.Properties;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Windows.Forms.LinkLabel;

namespace RevitOSA.ExeScheduleTools
{
    [Transaction(TransactionMode.Manual)]
    public class SetScheduleFilterIncludeToSchedule : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            if (inputData.SelectedElemIds.Any())
            {
                using (Transaction tx = new(inputData.Doc, "RevitOSA: Добавление фильтра ВклВСпецификацию"))
                {
                    tx.Start();

                    FilteredElementCollector collector = new FilteredElementCollector(inputData.Doc, inputData.SelectedElemIds).OfClass(typeof(ViewSchedule));
                    foreach (Element elem in collector) InsertAddToScheduleFilter(elem as ViewSchedule);

                    tx.Commit();
                }
                return Result.Succeeded;
            }

            else
            {
                message = "Не выбрано ни одной спецификации в диспетчере проекта. Команда отменена.";
                return Result.Failed;
            }
        }

        private void InsertAddToScheduleFilter(ViewSchedule schedule)
        {
            ScheduleCache scheduleCache = new(schedule);
            scheduleCache.UpdateData(false);
            ScheduleField scheduleField = scheduleCache.Fields.All.Find(field => field.GetName() == "ВклВСпецификацию");
            ScheduleFilter scheduleFilter = new(scheduleField.FieldId, ScheduleFilterType.Equal, 1);
            schedule.Definition.InsertFilter(scheduleFilter, 0);
        }
    }
}
