using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.DB.Events;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;
using System.Linq;

using DrawSettings = RevitOSA.CoreSettings.Properties.Drawings;
using ScheduleSettings = RevitOSA.CoreSettings.Properties.Schedules;
using DocSettings = RevitOSA.CoreSettings.Properties.Docs;

using RevitOSA.CoreSettings.Properties;
using Autodesk.Revit.DB.Structure;
using RevitOSA.Forms;

namespace RevitOSA.ExeScheduleTools
{
    [Transaction(TransactionMode.Manual)]
    public class ScheduleMarking : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {

            InputData inputData = new InputData(commandData);
            List<ViewSchedule> selectedSchedules = (from id in inputData.SelectedElemIds
                                                    where inputData.Doc.GetElement(id) is ScheduleSheetInstance
                                                    select inputData.Doc.GetElement((inputData.Doc.GetElement(id) as ScheduleSheetInstance).ScheduleId) as ViewSchedule).ToList();

            selectedSchedules.AddRange((from id in inputData.SelectedElemIds
                                       where inputData.Doc.GetElement(id) is ViewSchedule
                                       select inputData.Doc.GetElement(id) as ViewSchedule).ToList());

            if (inputData.View is ViewSchedule) selectedSchedules.Add(inputData.View as ViewSchedule);

            if (selectedSchedules.Count > 0)
            {
                using (MarkingModeForm form = new MarkingModeForm()) form.ShowDialog();

                ScheduleDesign.ScheduleFiller.MarkingMode markingMode = (ScheduleDesign.ScheduleFiller.MarkingMode)ScheduleSettings.Default.scheduleMarking_Mode;
                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                    failureHandlingOptions.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureHandlingOptions);

                    tx.Start("Маркировка элементов по спецификациям");

                    foreach (ViewSchedule schedule in selectedSchedules)
                    {
                        ScheduleCache sc = new ScheduleCache(schedule);
                        switch (markingMode)
                        {
                            case ScheduleDesign.ScheduleFiller.MarkingMode.NumericAll:
                                ScheduleDesign.ScheduleFiller.NumericMarkingForAll(sc);
                                break;
                            case ScheduleDesign.ScheduleFiller.MarkingMode.NumericForSimpleLineRebars:
                                ScheduleDesign.ScheduleFiller.NumericMarkingForSimpleLineRebars(sc);
                                break;
                            case ScheduleDesign.ScheduleFiller.MarkingMode.NumericForRebarsByPrefix:
                                ScheduleDesign.ScheduleFiller.NumericMarkingForRebarsByPrefix(sc, false);
                                break;
                            case ScheduleDesign.ScheduleFiller.MarkingMode.NumericForAllRebars:
                                ScheduleDesign.ScheduleFiller.NumericMarkingForRebarsByPrefix(sc, true);
                                break;
                        }
                    }
                    tx.Commit();
                }
                return Result.Succeeded;
            }
            else
            {
                message = "Активный вид не является спецификацией, и не выбрано ни одной спецификации на активном листе. Команда отменена.";
                return Result.Failed;
            }
            
        }
    }
}
