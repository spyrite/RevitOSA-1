using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.Caching.ElementCaching;
using RevitOSA.Executing.Common;
using RevitOSA.Executing.SelectionTools;
using RevitOSA.Forms.TaskDialogs;
using RevitOSA.FunctionalBase.Drawings;
using RevitOSA.FunctionalBase.Tools;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using static RevitOSA.FunctionalBase.Drawings.DrawingDesign;

using DrawSettings = RevitOSA.Properties.Drawings;
using ScheduleSettings = RevitOSA.Properties.Schedules;
using DocSettings = RevitOSA.Properties.Docs;
using Autodesk.Revit.DB.Events;
using RevitOSA.Properties;
using Autodesk.Revit.DB.Structure;
using System.ComponentModel;

namespace RevitOSA.Executing.Drawings
{
    [Transaction(TransactionMode.Manual)]
    public class DrawViewBorders : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            ViewCache vc = new ViewCache(inputData.View);
            
            using(Transaction tx = new Transaction(inputData.Doc))
            {
                tx.Start("Прорисовка линий обрыва");
                DrawingDesign.DrawViewBorders(vc);
                tx.Commit();
            }
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class DesignRebarPresentation : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            ViewCache vc = new ViewCache(inputData.View);

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureHandlingOptions);

                tx.Start("RevitOSA: Настройка отображения арматуры на активном виде");

                if (inputData.SelectedElemIds.Count > 0)
                {
                    foreach (Element elem in inputData.SelectedElemIds.Select(id => inputData.Doc.GetElement(id)))
                        switch (elem.GetType().Name)
                        {
                            case "RebarContainer":
                                ReinforcePresintationDesigner.DesignForRebarContainer(vc, elem as RebarContainer);
                                break;
                            case "Rebar":
                                ReinforcePresintationDesigner.DesignForRebar(vc, elem as Rebar);
                                break;
                            default:
                                if (RebarHostData.IsValidHost(elem))
                                    ReinforcePresintationDesigner.DesignForRebarHost(vc, elem);
                                break;
                        }
                }

                else
                {
                    TaskDialog dialog = new TaskDialog("Отображение арматуры")
                    {
                        MainInstruction = "Не выделено ни одного элемента. Будет выполнена настройка отображения всей арматуры на активном виде. " +
                                          "Все существующие линии детализации и марки будут удалены. Продолжить?",
                        CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No,
                        DefaultButton = TaskDialogResult.No,
                        AllowCancellation = true,
                    };
                    TaskDialogResult dialogResult = dialog.Show();
                    if (dialogResult == TaskDialogResult.No || dialogResult == TaskDialogResult.Cancel) return Result.Cancelled;

                    vc.SetMainElementFromView();
                    switch (vc.MainElement.Category.BuiltInCategory)
                    {
                        case BuiltInCategory.OST_Walls:
                            ReinforcePresintationDesigner.DesignForWallMainView(vc);
                            break;
                        case BuiltInCategory.OST_Floors:
                            ReinforcePresintationDesigner.DesignForSlabMainView(vc);
                            break;
                    }
                }

                tx.Commit();
            }

            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class PerformViewsCreation : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count == 0) try { SetElemIds.ColumnsOrWallsByUser(inputData); } catch { return Result.Cancelled; }

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureHandlingOptions);

                tx.Start("Создание и настройка вертикальных и горизонтальных разрезов");
                foreach (ElementId elemId in inputData.SelectedElemIds)
                {
                    Element elem = inputData.Doc.GetElement(elemId);
                    RebarHostCache elemCache;
                    if (StructureElementFilters.Columns.PassesFilter(elem)) elemCache = new ColumnCache(elem);
                    else if (StructureElementFilters.Walls.PassesFilter(elem)) elemCache = new WallCache(elem);
                    else continue;

                    if (DrawSettings.Default.vertViewSectionAllow_Creation)
                    {
                        ViewCache verticalVC = ViewSectionCreator.CreateVertical(elemCache);
                        inputData.Doc.Regenerate();
                        ViewSectionDesigner.DesignColumnOfWallVerticalSection(verticalVC);
                    }

                    List<double> zLocations = new List<double>();
                    if (DrawSettings.Default.horizViewSectionAllow_Creation1) zLocations.Add(DrawSettings.Default.horizViewSectionOffset_Front1);
                    if (DrawSettings.Default.horizViewSectionAllow_Creation2) zLocations.Add(DrawSettings.Default.horizViewSectionOffset_Front2);
                    if (DrawSettings.Default.horizViewSectionAllow_Creation3) zLocations.Add(DrawSettings.Default.horizViewSectionOffset_Front3);
                    for (int i = 0; i < zLocations.Count; i++)
                    {
                        ViewCache horizontalVC = ViewSectionCreator.CreateHorizontal(elemCache, (i + 1).ToString(), zLocations[i]);
                        inputData.Doc.Regenerate();
                        ViewSectionDesigner.DesignColumnOfWallHorizontalSection(horizontalVC);
                    }
                }
                tx.Commit();

                failureHandlingOptions.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureHandlingOptions);

                tx.Start("Создание видов и спецификаций для сборок, маркировка");
                foreach (ElementId elemId in inputData.SelectedElemIds)
                {
                    Element elem = inputData.Doc.GetElement(elemId);
                    if (elem.AssemblyInstanceId != ElementId.InvalidElementId) 
                    {
                        AssemblyInstance ai = inputData.Doc.GetElement(elem.AssemblyInstanceId) as AssemblyInstance;
                        List<ScheduleCache> scs = ScheduleDesign.ScheduleCreator.CreateSetForAssembly(ai);
                        if (ScheduleSettings.Default.scheduleAllow_MarkingSimpleLineRebars) ScheduleDesign.ScheduleFiller.NumericMarkingForSimpleLineRebars(scs.Last());
                    }
                    if (elem is AssemblyType)
                    {
                        AssemblyInstance ai = (from id in (elem as AssemblyType).GetDependentElements(new ElementClassFilter(typeof(AssemblyInstance)))
                                               select inputData.Doc.GetElement(id) as AssemblyInstance).FirstOrDefault();
                        if (ai != null) 
                        {
                            DrawingDesign.CreateViewsForAssembly(ai);
                            ScheduleCache sc = ScheduleDesign.ScheduleCreator.CreatePartListForAssembly(ai);
                            ScheduleDesign.ScheduleFiller.NumericMarkingForAll(sc);
                        }
                    }
                }
                tx.Commit();
            }
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class PerformSheetsCreation : IExternalCommand
    {
        private DialogResult formResult;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            using (HowManySheetsCreateForm form = new HowManySheetsCreateForm(inputData.Doc)) formResult = form.ShowDialog();

            if (formResult == DialogResult.OK)
            {
                if (SheetDesign.SheetCreator.NewSheetNumbers.Count > 0) 
                    using (Transaction tx = new Transaction(inputData.Doc))
                    {
                        tx.Start("Создание новых листов");
                        SheetDesign.SheetCreator.CreateAmount(inputData.Doc);
                        tx.Commit();
                    }

                if (SheetDesign.SheetCreator.FailedSheetNumbers.Count > 0)
                {
                    string failedNumbersAsString = string.Join("; ", SheetDesign.SheetCreator.FailedSheetNumbers);
                    message = "Не удалось создать некоторые листы. Следующие номера листов уже существуют в текущем проекте:\n" + failedNumbersAsString;
                    return Result.Failed;
                }
                else return Result.Succeeded;
            }
            else return Result.Cancelled;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class PerformSheetAssembly : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.View is ViewSheet)
            {
                AssemblyTools.UpdateExistAssemblyTypeList(inputData.Doc);
                ViewSheetCache vSC = new ViewSheetCache(inputData.View as ViewSheet);

                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                    failureHandlingOptions.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureHandlingOptions);

                    tx.Start("Компоновка активного листа. Создание сборки");
                    
                    SheetDesign.CreateAIForSheet(vSC);
                    if (vSC.AI != null)
                    {
                        tx.Commit();
                        tx.Start("Компоновка актиного листа. Создание спецификаций");

                        vSC.UpdateSheetName();
                        AssemblyType at = inputData.Doc.GetElement(vSC.AI.GetTypeId()) as AssemblyType;
                        AssemblyTools.SetATName(at, vSC);
                        AssemblyTools.SetAIParameters(vSC.AI);
                        vSC.SCs = ScheduleDesign.ScheduleCreator.CreateSetForAssembly(vSC.AI);
                        if (ScheduleSettings.Default.scheduleAllow_MarkingSimpleLineRebars) ScheduleDesign.ScheduleFiller.NumericMarkingForSimpleLineRebars(vSC.SCs.Last());
                        SheetTools.InsertScheduleSet(vSC, vSC.SCs);

                        tx.Commit();
                    }
                    else tx.RollBack();

                    if (tx.GetStatus() == TransactionStatus.RolledBack)
                    {
                        message = "Не удалось создать сборку для активного листа. Возможно следующее:\n" +
                            "1. отсутствуют размещенные на листе опалубочные чертежи,\n" +
                            "2. ни на одном опалубочном чертеже не удалось найти главный элемент,\n" +
                            "3. сборка для данного листа уже создана.";
                        return Result.Failed;
                    }
                    else return Result.Succeeded;
                }
            }
            else
            {
                message = "Активный вид не является листом. Команда отменена.";
                return Result.Failed;
            }
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class ScheduleMarking : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            List<ViewSchedule> selectedSchedules = (from id in inputData.SelectedElemIds
                                                    where inputData.Doc.GetElement(id) is ScheduleSheetInstance
                                                    select inputData.Doc.GetElement((inputData.Doc.GetElement(id) as ScheduleSheetInstance).ScheduleId) as ViewSchedule).ToList();
            if (inputData.View is ViewSchedule) selectedSchedules.Add(inputData.View as ViewSchedule);

            if (selectedSchedules.Count > 0)
            {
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

    [Transaction(TransactionMode.Manual)]
    public class ScheduleMassCalculation : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            List<ViewSchedule> selectedSchedules = (from id in inputData.SelectedElemIds
                                                    where inputData.Doc.GetElement(id) is ScheduleSheetInstance
                                                    select inputData.Doc.GetElement((inputData.Doc.GetElement(id) as ScheduleSheetInstance).ScheduleId) as ViewSchedule).ToList();
            if (inputData.View is ViewSchedule) selectedSchedules.Add(inputData.View as ViewSchedule);

            if (selectedSchedules.Count > 0)
            {
                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                    failureHandlingOptions.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureHandlingOptions);

                    tx.Start("Расчет масс в спецификациях");

                    foreach (ViewSchedule schedule in selectedSchedules)
                    {
                        ScheduleCache sc = new ScheduleCache(schedule);
                        ScheduleDesign.ScheduleFiller.SummaryMassCalculation(sc);
                    }

                    tx.Commit();
                };
            }

            else
            {
                message = "Активный вид не является спецификацией, и не выбрано ни одной спецификации на активном листе. Команда отменена.";
                return Result.Failed;
            }

            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class FillSchedulesList : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            List<ViewSchedule> schedulesLists = new List<ViewSchedule>();
            if (inputData.View is ViewSchedule & inputData.View.Name.Contains("едомость спецификаций"))
                schedulesLists.Add(inputData.View as ViewSchedule);

            foreach (ElementId id in inputData.SelectedElemIds)
            {
                Element elem = inputData.Doc.GetElement(id);
                if (elem is ViewSchedule & (elem as ViewSchedule).Name.Contains("едомость спецификаций"))
                    schedulesLists.Add(elem as ViewSchedule);
            }

            if (schedulesLists.Count == 0)
            {
                message = "Активный вид не является ведомостью спецификаций или не выбрано ни одной ведомости спецификаций в диспетчере проекта. Команда отменена.";
                return Result.Failed;
            }

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureHandlingOptions);

                tx.Start("Заполнение ведомости спецификаций");

                foreach (ViewSchedule sl in schedulesLists) ScheduleDesign.FillSchedulesList(sl);

                tx.Commit();
            }

            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class PlacingSheetRefsOnSheets : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            List<ViewSheet> sheets = (from id in inputData.SelectedElemIds
                                      where inputData.Doc.GetElement(id) is ViewSheet
                                      select inputData.Doc.GetElement(id) as ViewSheet).ToList();

            if (sheets.Count == 0 && inputData.View is ViewSheet) 
                sheets.Add(inputData.View as ViewSheet);
            else if (sheets.Count == 0)
            {
                message = "Активный вид не является листом и нет выбранных листов в диспетчере проекта. Команда отменена.";
                return Result.Failed;
            };

            List<ViewSheet> allSheets = new FilteredElementCollector(inputData.Doc).OfClass(typeof(ViewSheet)).ToElements().Cast<ViewSheet>().ToList();
            if (!string.IsNullOrEmpty(DocSettings.Default.TransferFile_Path))
            {
                if (!DocSettings.Default.TransferFile_Path.Contains("КЖИ")
                    & !DocSettings.Default.TransferFile_Path.Contains("изделия")
                    & !DocSettings.Default.TransferFile_Path.Contains("КЖ.И"))
                {
                    TaskDialog td = new TaskDialog("RevitOSA - Расстановка ссылок")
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

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureHandlingOptions);

                tx.Start("Расстановка ссылок в спецификациях и в примечаниях");

                foreach (ViewSheet sheet in sheets)
                {
                    ViewSheetCache sheetCache = new ViewSheetCache(sheet);

                    //Спецификации
                    List<ScheduleCache> scs = new List<ScheduleCache>();
                    List<ElementId> scheduleIds = (from sc in sheetCache.SCs
                                                   select sc.Schedule.Id).ToList();
                    foreach (ElementId id in inputData.SelectedElemIds)
                    {
                        Element elem = inputData.Doc.GetElement(id);
                        if (elem is ScheduleSheetInstance)
                        {
                            ElementId selectedScheduleId = (elem as ScheduleSheetInstance).ScheduleId;
                            ScheduleCache selectedSC = (from sc in sheetCache.SCs
                                                        where sc.Schedule.Id == (elem as ScheduleSheetInstance).ScheduleId
                                                        select sc).FirstOrDefault();
                            if (selectedSC != null) scs.Add(selectedSC);
                        }
                    }

                    scs.AddRange((from sc in sheetCache.SCs
                                  where sc.Name.Contains("Схема расположения")
                                  select sc).ToList());

                    if (scs.Count > 0 )
                    {
                        ScheduleDesign.ViewSheetCaches = (from sh in allSheets
                                                          select new ViewSheetCache(sh)).ToList();
                        ScheduleDesign.VSC = sheetCache;
                        foreach (ScheduleCache scheduleCache in scs) ScheduleDesign.FillScheduleRefColumn(scheduleCache.Schedule);
                    }
                    
                    //Примечания
                    SheetDesign.CreateSheetRefTextNote(sheetCache);
                }
                tx.Commit();
            }
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class EnumerateSheets : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            List<ViewSheet> sheets = (from id in inputData.SelectedElemIds
                                      where inputData.Doc.GetElement(id) is ViewSheet
                                      select inputData.Doc.GetElement(id) as ViewSheet).ToList();
            if (sheets.Count > 0)
            {
                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    tx.Start("Перенумерация листов");
                    using (EnumerateSheetsForm form = new EnumerateSheetsForm(inputData))
                    {
                        DialogResult result1 = form.ShowDialog();
                        if (result1 == DialogResult.Cancel) return Result.Cancelled;
                    }

                    SheetEnumeratorResponse result2 = SheetEnumerator.EnumerateSheets(sheets);
                    switch (result2)
                    {
                        case SheetEnumeratorResponse.FailedGettingOldNumbers:
                            message = "Не удалось отсортировать выбранные листы. Некорректная нумерация.";
                            tx.RollBack();
                            return Result.Failed;
                        case SheetEnumeratorResponse.FailedSettingNewNumbers:
                            message = "Не удалось присвоть выбранным листам новую нумерацию. Возможно, новая нумерация листов частично или полностью совпадает с существующей нумерацией.";
                            tx.RollBack();
                            return Result.Failed;
                    }
                    tx.Commit();
                    return Result.Succeeded;
                }
            }
            else return Result.Cancelled;
        }
    }
}
