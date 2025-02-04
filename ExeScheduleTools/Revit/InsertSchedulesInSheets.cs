using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using ControlzEx.Standard;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreSettings.Properties;
using RevitOSA.ExeScheduleTools.Models;
using RevitOSA.ExeScheduleTools.ViewModels;
using RevitOSA.ExeScheduleTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeScheduleTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class InsertSchedulesInSheets : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            if (!inputData.SelectedElemIds.Any())
            {
                message = "Не выбрано ни одной спецификации в диспетчере проекта. Команда отменена";
                return Result.Cancelled;
            }

            List<ViewSchedule> schedules = inputData.SelectedElemIds.Select(id => inputData.Doc.GetElement(id)).ToList()
                                                                    .FindAll(elem => elem is ViewSchedule).Cast<ViewSchedule>().ToList();

            if (schedules.Count == 0)
            {
                message = "Не выбрано ни одной спецификации в диспетчере проекта. Команда отменена";
                return Result.Cancelled;
            }

            InsertSchedulesInSheetsView view = new(inputData.Doc, schedules);
            bool? viewResult = view.ShowDialog();

            if (viewResult == true)
            {
                InsertSchedulesInSheetsViewModel vm = view.DataContext as InsertSchedulesInSheetsViewModel;

                using (Transaction tx = new(inputData.Doc, "RevitOSA: Размещение специцифкаций на листах"))
                {
                    tx.Start();

                    foreach (ScheduleModel scheduleModel in vm.Schedules)
                    {
                        if (scheduleModel.SelectedSheet != null)
                        {
                            InsertScheduleSet(scheduleModel.SelectedSheet, scheduleModel.Schedule);
                        }
                    }

                    tx.Commit();
                }    
            }


            return Result.Succeeded;
        }


        public static void InsertScheduleSet(ViewSheet sheet, ViewSchedule schedule)
        {
            Document doc = sheet.Document;


            double W = sheet.Outline.Max.U - sheet.Outline.Min.U;
            double H = sheet.Outline.Max.V - sheet.Outline.Min.V;
    

            ScheduleSheetInstance ssi = ScheduleSheetInstance.Create(doc, sheet.Id, schedule.Id, new XYZ());
            XYZ insertPoint = new XYZ(-130 / 304.8, H - 5 / 304.8, 0);

            ssi.Point = insertPoint;

        }
    }

}
