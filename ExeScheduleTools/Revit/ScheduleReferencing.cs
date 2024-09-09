using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualBasic;
using static RevitOSA.CoreMain.FB.DrawingDesign;

using DrawSettings = RevitOSA.CoreSettings.Properties.Drawings;
using ScheduleSettings = RevitOSA.CoreSettings.Properties.Schedules;
using DocSettings = RevitOSA.CoreSettings.Properties.Docs;
using Autodesk.Revit.DB.Events;
using RevitOSA.CoreSettings.Properties;
using Autodesk.Revit.DB.Structure;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;


namespace RevitOSA.ExeScheduleTools
{
    [Transaction(TransactionMode.Manual)]
    public class ScheduleReferencing : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            DocSettings.Default.TransferFile_Path = Interaction.InputBox("Введите путь к файлу:");

            InputData inputData = new InputData(commandData);
            List<ViewSheet> selectedSheets = (from id in inputData.SelectedElemIds
                                      where inputData.Doc.GetElement(id) is ViewSheet
                                      select inputData.Doc.GetElement(id) as ViewSheet).ToList();

            if (selectedSheets.Count == 0 && inputData.View is ViewSheet)
                selectedSheets.Add(inputData.View as ViewSheet);
            else if (selectedSheets.Count == 0 & !(inputData.View is ViewSchedule))
            {
                message = "Активный вид не является ни спецификацией, ни листом, и нет выбранных листов в диспетчере проекта. Команда отменена.";
                return Result.Failed;
            };

            List<ViewSheet> allSheets = new FilteredElementCollector(inputData.Doc).OfClass(typeof(ViewSheet)).ToElements().Cast<ViewSheet>().ToList();
            if (!string.IsNullOrEmpty(DocSettings.Default.TransferFile_Path))
            {
                if (!DocSettings.Default.TransferFile_Path.Contains("КЖИ")
                    & !DocSettings.Default.TransferFile_Path.Contains("изделия")
                    & !DocSettings.Default.TransferFile_Path.Contains("КЖ.И"))
                {
                    TaskDialog td = new TaskDialog("RevitOSA: Расстановка ссылок")
                    {
                        MainInstruction = "Имя целевого файла не содержит 'КЖИ', 'КЖ.И', 'изделия'. Выполненение команды может занять больше времени. Продолжить?",
                        CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No
                    };

                    TaskDialogResult result = td.Show();
                    if (result == TaskDialogResult.No)
                    {
                        message = "Команда отменена пользователем.";
                        return Result.Cancelled;
                    }
                }
                Document extDoc = inputData.UIApp.Application.OpenDocumentFile(DocSettings.Default.TransferFile_Path);
                allSheets.AddRange(new FilteredElementCollector(extDoc).OfClass(typeof(ViewSheet)).ToElements().Cast<ViewSheet>());
            }

            ScheduleDesign.ViewSheetCaches = (from sh in allSheets
                                              select new ViewSheetCache(sh)).ToList();

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureHandlingOptions);

                tx.Start("RevitOSA: Расстановка ссылок в спецификациях");

                if (selectedSheets.Any())
                {
                    foreach (ViewSheet selectedSheet in selectedSheets)
                    {
                        ViewSheetCache selectedSheetCache = new ViewSheetCache(selectedSheet);

                        //Спецификации
                        List<ScheduleCache> scheduleCaches = new List<ScheduleCache>();
                        List<ElementId> scheduleIds = (from sc in selectedSheetCache.SCs
                                                       select sc.Schedule.Id).ToList();
                        foreach (ElementId id in inputData.SelectedElemIds)
                        {
                            Element elem = inputData.Doc.GetElement(id);
                            if (elem is ScheduleSheetInstance)
                            {
                                ElementId selectedScheduleId = (elem as ScheduleSheetInstance).ScheduleId;
                                ScheduleCache selectedSC = (from sc in selectedSheetCache.SCs
                                                            where sc.Schedule.Id == (elem as ScheduleSheetInstance).ScheduleId
                                                            select sc).FirstOrDefault();
                                if (selectedSC != null) scheduleCaches.Add(selectedSC);
                            }
                        }

                        scheduleCaches.AddRange((from sc in selectedSheetCache.SCs
                                                 where sc.Name.Contains("Схема расположения")
                                                 select sc).ToList());

                        if (scheduleCaches.Count > 0)
                        {
                            ScheduleDesign.VSC = selectedSheetCache;
                            foreach (ScheduleCache scheduleCache in scheduleCaches) ScheduleDesign.FillScheduleRefColumn(scheduleCache.Schedule);
                        }
                    }
                }

                else 
                {
                    ViewSchedule selectedSchedule = inputData.View as ViewSchedule;
                    ScheduleDesign.FillScheduleRefColumn(selectedSchedule);
                }
                
                tx.Commit();
            }
            return Result.Succeeded;
        }
    }
}
