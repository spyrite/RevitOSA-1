using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using RevitOSA.AppServices;
using RevitOSA.Caching.ElementCaching;
using RevitOSA.Executing.SelectionTools;
using RevitOSA.Forms.PrivateSettings;
using RevitOSA.FunctionalBase.Reinforcement;
using RevitOSA.FunctionalBase.Tools;
using RevitOSA.Resources;
using RevitOSA.CoreResponding;
using RevitOSA.FunctionalBase.Docs;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Resources;
using System.Windows.Forms;
using static RevitOSA.Resources.RevitParameters;

using Document = Autodesk.Revit.DB.Document;
using View = Autodesk.Revit.DB.View;
using DocSettings = RevitOSA.Properties.Docs;
using RevitOSA.FunctionalBase.Drawings;
using RevitOSA.Caching.DocCaching;
using RevitOSA.Properties;
using ElementParametersAssistant = RevitOSA.FunctionalBase.Tools.ElementParametersAssistant;
using RevitOSA.Caching.ReinforcementCaching;

namespace RevitOSA.Executing.Common
{
    public class InputData
    {
        internal UIApplication UIApp;
        internal Autodesk.Revit.ApplicationServices.Application App;
        internal UIDocument UIDoc;
        internal Document Doc;
        internal Selection UISel;
        internal List<ElementId> SelectedElemIds;
        internal ElementId SelectedElemId;
        internal View View;
        internal List<string> OpenedFilePaths;
        internal bool RebarsOnly;

        internal InputData(ExternalCommandData commandData)
        {
            UIApp = commandData.Application;
            App = UIApp.Application;
            UIDoc = UIApp.ActiveUIDocument;
            Doc = UIDoc.Document;
            UISel = UIDoc.Selection;
            SelectedElemIds = UISel.GetElementIds().ToList();
            SelectedElemId = SelectedElemIds.FirstOrDefault();
            View = Doc.ActiveView;
        }

        internal void GetOpenedFilePaths()
        {
            OpenedFilePaths = new List<string>();
            foreach (Document doc in UIApp.Application.Documents)
            {
                OpenedFilePaths.Add(doc.PathName);
            }
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class PrintSelectedSheets : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            List<ViewSheet> sheets = new List<ViewSheet>();
            if (inputData.SelectedElemIds.Count == 0 & inputData.Doc.ActiveView is ViewSheet) sheets.Add(inputData.Doc.ActiveView as ViewSheet);
            else 
            {
                foreach (ElementId id in inputData.SelectedElemIds)
                {
                    Element elem = inputData.Doc.GetElement(id);
                    if (new ElementClassFilter(typeof(ViewSheet)).PassesFilter(elem)) sheets.Add(elem as ViewSheet);
                };
                sheets = sheets.OrderBy(SheetDesign.SheetNumber).ToList();
            }

            ResourceSet allSheetSizes = AllPaperSizesInversed.ResourceManager.GetResourceSet(CultureInfo.CurrentCulture, true, true);

            PrintManager pMan = inputData.Doc.PrintManager;
            pMan.PrintRange = PrintRange.Current;
            pMan.Apply();


            try { pMan.SelectNewPrintDriver("PDFCreator"); } 
            catch { message = @"Принтер PDFCreator не найден"; return Result.Failed; }

            pMan = inputData.Doc.PrintManager;
            PaperSizeSet pSizes = pMan.PaperSizes;

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start("Печать в PDF");

                foreach (ViewSheet sheet in sheets)
                {
                    PrintSetup pSetup = pMan.PrintSetup;
                    InSessionPrintSetting pSetupSet = pSetup.InSession;
                    PrintParameters printPars = pSetupSet.PrintParameters;
                    printPars.ColorDepth = (ColorDepthType)DocSettings.Default.printSettings_ColorDepth;
                    printPars.PaperPlacement = PaperPlacementType.Center;
                    printPars.ZoomType = ZoomType.Zoom;
                    printPars.Zoom = 100;

                    Element title = inputData.Doc.GetElement(sheet.GetDependentElements(new ElementCategoryFilter(BuiltInCategory.OST_TitleBlocks))[0]);
                    double sW = (title.get_BoundingBox(sheet).Max * 304.8).X - (title.get_BoundingBox(sheet).Min * 304.8).X;
                    double sH = (title.get_BoundingBox(sheet).Max * 304.8).Y - (title.get_BoundingBox(sheet).Min * 304.8).Y;
                    if (sW > sH) printPars.PageOrientation = PageOrientationType.Landscape;
                    else
                    {
                        printPars.PageOrientation = PageOrientationType.Portrait;
                        (sW, sH) = (sH, sW);
                    }

                    string sheetSize = Math.Round(sW).ToString() + "x" + Math.Round(sH).ToString();
                    string sheetSizeName = allSheetSizes.GetString(sheetSize);
                    if (sheetSizeName == null) { elements.Insert(sheet); continue; }

                    try
                    {
                        PaperSize currentPaperSize = null;
                        foreach (PaperSize ps in pSizes) if (ps.Name == sheetSizeName) { currentPaperSize = ps; break; }
                        /*if (currentPaperSize == null)
                        {
                            PrintUtils.AddNewPaperSize(pMan.PrinterName, sheetSizeName, sheetSize);
                            FailureMessage fm = new FailureMessage(Application.UserNotificationIds[NotificationNames.NewPaperSizeAdded]);
                            fm.SetFailingElement(sheet.Id);
                            inputData.Doc.PostFailure(fm);
                        }*/

                        printPars.PaperSize = currentPaperSize;
                        pSetup.CurrentPrintSetting = pSetupSet;
                        pSetup.SaveAs("temp");
                        pMan.SubmitPrint(sheet);
                        foreach (PrintSetting setup in new FilteredElementCollector(inputData.Doc).OfClass(typeof(PrintSetting)).ToElements().Cast<PrintSetting>())
                        {
                            if (setup.Name == "temp")
                            {
                                pSetup.CurrentPrintSetting = setup;
                                pSetup.Delete();
                                break;
                            }
                        }
                    }
                    catch
                    {
                        elements.Insert(sheet);
                        continue;
                    }
                }
                tx.Commit();
            }

            if (elements.Size == 0) return Result.Succeeded;
            else
            {
                message = @"Не удалось напечать данные листы. Возможно в настройках печати присутствует конфигурация с названием ""temp"", 
                            которую необходимо удалить для устранения данной ошибки. Также следует проверить размеры форматов листов";
                return Result.Failed;
            }
        }

        private class SortBySheetIntNumber : IComparer<ViewSheet>
        {
            public int Compare(ViewSheet sheet1, ViewSheet sheet2)
            {
                double n1 = GetNumber(sheet1);
                double n2 = GetNumber(sheet2);
                if (n1 > n2) return 1;
                else if (n1 < n2) return -1;
                else return 0;
            }
            private double GetNumber(ViewSheet sheet)
            {
                string[] sheetNumberParts = sheet.SheetNumber.Split(new char[] { '-' }, StringSplitOptions.RemoveEmptyEntries);
                int n = sheetNumberParts.Count();
                if (n > 1) return double.Parse(sheetNumberParts.Last());
                else return double.Parse(sheet.SheetNumber);
            }
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class DeleteDuplicates : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;

            IList<FailureMessage> allWarnings = doc.GetWarnings();
            List<string> warningDiscriptions = new List<string>
            {
                "В одном и том же месте имеются идентичные арматурные стержни. Это приведет к удвоению количества в спецификациях.",
                "В одном и том же месте имеются идентичные экземпляры. Это приведет к дублированию позиций в спецификациях.",
                "Выделенные стены перекрываются. Одна из них может быть проигнорирована при поиске границ помещения. Используйте команду \"Разрешить вырезание геометрии\" для внедрения одной стены в другую ."
            };
            List<FailureMessage> rebarWarnings = (from warning in allWarnings
                                                  where warning.GetDescriptionText() == warningDiscriptions[0]
                                                  select warning).ToList();

            List<FailureMessage> instanceWarnings = (from warning in allWarnings
                                                  where warning.GetDescriptionText() == warningDiscriptions[1]
                                                  select warning).ToList();


            ElementFilter viewFilter = new VisibleInViewFilter(doc, doc.ActiveView.Id);
            List<ElementId> filteredElemIds = new FilteredElementCollector(doc).WherePasses(viewFilter).ToElementIds().ToList();

            List<ElementId> idsToDelete = new List<ElementId>();
            foreach (FailureMessage warning in rebarWarnings)
            {
                List<ElementId> rebarFailedIds = warning.GetFailingElements().ToList();
                if (filteredElemIds.Contains(rebarFailedIds[0])) idsToDelete.Add(rebarFailedIds[1]);
            }

            if (idsToDelete.Count > 0)
            {
                int n = idsToDelete.Count;
                TaskDialog td = new TaskDialog("RevitOSA - Очистка дубликтов арматуры")
                {
                    MainInstruction = GetDuplicateStarting(n) + " " + n.ToString() + " " + GetDuplicateEnding(n) + " категории \"Несущая арматура\" на активном виде. Удалить дубликаты?",
                    CommonButtons = TaskDialogCommonButtons.Yes |
                    TaskDialogCommonButtons.No
                };

                TaskDialogResult result = td.Show();
                if (result == TaskDialogResult.Yes)
                {
                    using (Transaction tx = new Transaction(doc))
                    {
                        tx.Start("Очистка дубликатов арматуры");
                        doc.Delete(idsToDelete);
                        tx.Commit();
                    }
                }

            }
            else TaskDialog.Show("RevitOSA - Очистка дубликтов арматуры", "Дубликаты с на активном виде не обнаружены.");

            idsToDelete = new List<ElementId>();
            foreach (FailureMessage warning in instanceWarnings)
            {
                List<ElementId> instanceFailedIds = warning.GetFailingElements().ToList();
                idsToDelete.Add(instanceFailedIds[1]);
            }
            if (idsToDelete.Count > 0)
            {
                int n = idsToDelete.Count;
                TaskDialog td = new TaskDialog("Очистка прочих дубликтов")
                {
                    MainInstruction = GetDuplicateStarting(n) + " " + n.ToString() + " " + GetDuplicateEnding(n) + " разных категорий. Удалить дубликаты?",
                    CommonButtons = TaskDialogCommonButtons.Yes |
                    TaskDialogCommonButtons.No
                };

                TaskDialogResult result = td.Show();
                if (result == TaskDialogResult.Yes)
                {
                    using (Transaction tx = new Transaction(doc))
                    {
                        tx.Start("Очистка прочих дубликатов");
                        foreach(ElementId id in idsToDelete)
                        {
                            try { doc.Delete(id); }
                            catch { continue; }
                        };
                        tx.Commit();
                    }
                }

            }
            else TaskDialog.Show("RevitOSA - Очистка дубликтов", "Дубликаты НЕ категории \"Несущая арматура\" не обнаружены.");


            return Result.Succeeded;
        }

        private string GetDuplicateStarting(int n)
        {
            if (n == 1) return "Обнаружен";
            else return "Обнаружено";
        }
        private string GetDuplicateEnding(int n)
        {
            List<bool> conditions = new List<bool>
            {
                n.ToString().EndsWith("1"),
                n.ToString().EndsWith("11"),
                n.ToString().EndsWith("2") | n.ToString().EndsWith("3") | n.ToString().EndsWith("4"),
                n.ToString().EndsWith("12") | n.ToString().EndsWith("13") | n.ToString().EndsWith("14")
            };
            if (conditions[0] & !conditions[1]) return "дубликат";
            else if (conditions[2] & !conditions[2]) return "дубликата";
            else return "дубликатов";
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class GetTransferFilePath : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                FileOpenDialog fileOpenDialog = new FileOpenDialog("Файлы проектов, шаблонов (*.rvt, *.rte)|*.rvt;*.rte")
                {
                    Title = "Получить путь файла проекта/шаблона REVIT для трансфера элементов"
                };
                ItemSelectionDialogResult dialogResult = fileOpenDialog.Show();
                if (dialogResult == ItemSelectionDialogResult.Confirmed)
                {
                    DocSettings.Default.TransferFile_Path = ModelPathUtils.ConvertModelPathToUserVisiblePath(fileOpenDialog.GetSelectedModelPath());
                    RibbonTabConfiguration.UpdateTextBox_TransferFilePath();
                    return Result.Succeeded;
                }
                else return Result.Cancelled;
            }
            catch { return Result.Cancelled;  }
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class SendToStructureDetailsRVTFile : IExternalCommand
    {
        private static List<ElementId> duplicateElemIds;
        private static List<ElementId> NonMarkedElemIds;
        private static List<ElementId> NonZonedElemIds;
        private static List<ElementId> overlappingElemIds;
        private static List<RebarContainer> sourceContainers;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            //Инициализация и проверка выбранных элементов
            if (!DocSettings.Default.TransferFile_Path.Contains("КЖИ") & !DocSettings.Default.TransferFile_Path.Contains("изделия") & !DocSettings.Default.TransferFile_Path.Contains("КЖ.И"))
            {
                message = "Имя целевого файла не содержит 'КЖИ', 'КЖ.И', 'изделия'. Команда отменена.";
                return Result.Failed;
            }    
            InputData inputData = new InputData(commandData);
            Document sourceDoc = inputData.Doc;

            if (inputData.SelectedElemIds.Count > 0) SetElemIds.HRCFromSelection(inputData);
            else try { SetElemIds.HRCByUser(inputData); } catch { return Result.Cancelled; }

            NonMarkedElemIds = new List<ElementId>();
            NonZonedElemIds = new List<ElementId>();
            sourceContainers = new List<RebarContainer>();
            foreach (ElementId elemId in inputData.SelectedElemIds) 
            {
                Element elem = sourceDoc.GetElement(elemId);
                if (!elem.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).HasValue || elem.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).AsString() == "")
                    NonMarkedElemIds.Add(elemId);
                if (elem.get_Parameter(Guid.Parse(p_Identity_Zone)) == null || !elem.get_Parameter(Guid.Parse(p_Identity_Zone)).HasValue || elem.get_Parameter(Guid.Parse(p_Identity_Zone)).AsString() == "")
                    NonZonedElemIds.Add(elemId);
                if (!NonMarkedElemIds.Contains(elemId) && !NonZonedElemIds.Contains(elemId) && elem is RebarContainer) 
                    sourceContainers.Add(elem as RebarContainer);
            }
            if (NonMarkedElemIds.Count > 0) foreach (ElementId elemId in NonMarkedElemIds) inputData.SelectedElemIds.Remove(elemId);
            if (NonZonedElemIds.Count > 0) foreach (ElementId elemId in NonZonedElemIds) inputData.SelectedElemIds.Remove(elemId);

            //Основной рабочий код
            using (Transaction tx1 = new Transaction(sourceDoc))
            {
                if (sourceContainers.Count > 0)
                {
                    //Данная транзакция является временной, будет выполнен откат
                    tx1.Start("Создание вспомогательных хостов для копирования контейнеров");
                    foreach (RebarContainer container in sourceContainers)
                    {
                        inputData.SelectedElemIds.Remove(container.Id);
                        RebarContainerCache rcc = new RebarContainerCache(container);
                        DirectShape copyHost = rcc.CreateHost(sourceDoc, rcc.Host.Category, rcc.Mark, rcc.Origin);

                        ReinforcementTransfer.SetCopyHostParameters(copyHost, inputData.Doc.GetElement(container.GetHostId()));

                        sourceDoc.Regenerate();
                        container.SetHostId(sourceDoc, copyHost.Id);
                        inputData.SelectedElemIds.Add(copyHost.Id);
                    }
                }

                if (inputData.SelectedElemIds.Count > 0)
                {
                    //Временное удаление отверстий в исходных хостах, будет выполнен откат
                    if (!tx1.HasStarted()) tx1.Start("Временное удаление отверстий и фрагментов в исходных хостах");
                    foreach (ElementId id in inputData.SelectedElemIds)
                    {
                        Element host = sourceDoc.GetElement(id);
                        DeleteOpenings(host);
                        DeleteRebarDetailings(host);
                    }
                        
                    //Открытие целевого документа и обновление при необходимости
                    Document targetDoc = inputData.UIApp.Application.OpenDocumentFile(DocSettings.Default.TransferFile_Path);
                    if (targetDoc.IsWorkshared && !targetDoc.HasAllChangesFromCentral())
                    {
                        targetDoc.ReloadLatest(new ReloadLatestOptions());
                        targetDoc.Save();
                    }
                    AssemblyTools.UpdateExistAssemblyTypeList(targetDoc);
                    bool targetDocWasUpdated = false;

                    using (Transaction tx2 = new Transaction(targetDoc))
                    {
                        FailureHandlingOptions failureOpt = tx2.GetFailureHandlingOptions();
                        failureOpt.SetForcedModalHandling(false);
                        failureOpt.SetDelayedMiniWarnings(true);
                        tx2.SetFailureHandlingOptions(failureOpt);

                        tx2.Start("Создание новых сборок из принятых элементов");

                        if (NonMarkedElemIds.Count > 0) Responder.RaiseNotification(targetDoc, NotificationName.UnableToSendToSTDFileDueMark, NonMarkedElemIds, null);
                        if (NonZonedElemIds.Count > 0) Responder.RaiseNotification(targetDoc, NotificationName.UnableToSendToSTDFileDueZone, NonZonedElemIds, null);

                        CopyPasteOptions cpo = new CopyPasteOptions();
                        cpo.SetDuplicateTypeNamesHandler(new CopyPasteHandler());
                        List<ElementId> newElemIds = ElementTransformUtils.CopyElements(sourceDoc, inputData.SelectedElemIds, targetDoc, Transform.Identity, cpo).ToList();

                        //temp
                        for (int i = 0; i < newElemIds.Count; i++)
                        {
                            
                            Element targetHost = targetDoc.GetElement(newElemIds[i]);
                            if (targetHost is DirectShape)
                            {
                                Element sourceHost = sourceDoc.GetElement(inputData.SelectedElemIds[i]);
                                string mark = sourceHost.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).AsString();
                                targetHost.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set(mark);
                            }
                        }

                        List<RebarHostCache> rHCs = (from id in newElemIds select 
                                                     new RebarHostCache(targetDoc.GetElement(id))).ToList();
                        duplicateElemIds = new List<ElementId>();
                        overlappingElemIds = new List<ElementId>();
                        foreach (RebarHostCache rHC in rHCs)
                        {
                            if (rHC.HostMark == null)
                            {
                                overlappingElemIds.Add(rHC.Elem.Id);
                                continue;
                            }

                            if (rHC.HostMark.Split('.').Count() == 3)
                            {
                                rHC.HostMark = rHC.HostMark.Split('.').First() + "." + rHC.HostMark.Split('.').Last();
                                rHC.Elem.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set(rHC.HostMark);
                            }
                                
                            string atName = rHC.SheetSetNames.Split(';').Last() + "_" + rHC.HostMark;
                            
                            if (AssemblyTools.ExistAssemblyTypeNames.Contains(atName))
                            {
                                duplicateElemIds.Add(rHC.Elem.Id);
                                continue;
                            }

                            AssemblyTools.ExistAssemblyTypeNames.Add(atName);

                            List<ElementId> containerIds = (from container in rHC.ExistReinfData.GetRebarContainersInHost()
                                                            select container.Id).ToList();

                            List<ElementId> memberIds = new List<ElementId> { rHC.Elem.Id };
                            ElementId aiCatId = rHC.Elem.Category.Id;
                            if (rHC.Elem is DirectShape) aiCatId = Category.GetCategory(targetDoc, BuiltInCategory.OST_Rebar).Id;
                            RebarCoverAssistant.SetRebarCoversToHost(rHC.Elem, targetDoc, 0);
                            memberIds.AddRange(RebarContainerAssistant.Disassemble(targetDoc, containerIds, false));
                            AssemblyInstance ai = AssemblyInstance.Create(targetDoc, memberIds, aiCatId);

                            rHC.AI = ai;
                            targetDoc.Regenerate();
                            if (rHC.Elem is DirectShape) ai.RemoveMemberIds(new List<ElementId> { rHC.Elem.Id });

                            AssemblyTools.SetAIParameters(ai);
                            if (targetDocWasUpdated == false) targetDocWasUpdated = true;
                        }

                        if (targetDocWasUpdated)
                        {
                            if (duplicateElemIds.Count > 0) targetDoc.Delete(duplicateElemIds);
                            if (overlappingElemIds.Count > 0) targetDoc.Delete(overlappingElemIds);
                            tx2.Commit();

                            //_ = inputData.UIApp.OpenAndActivateDocument(targetDoc.PathName).Document;
                            
                            tx2.Start("Переименование новых сборок");

                            if (duplicateElemIds.Count > 0) Responder.RaiseNotification(targetDoc, NotificationName.DuplicateATDeleted, null, null);
                            if (overlappingElemIds.Count > 0) Responder.RaiseNotification(targetDoc, NotificationName.SendedToSTDFileOverlappingExistAndDeleted, null, null);

                            foreach (RebarHostCache rHC in rHCs)
                                if (rHC.AI != null) 
                                {
                                    AssemblyType at = targetDoc.GetElement(rHC.AI.GetTypeId()) as AssemblyType;
                                    AssemblyTools.SetATName(at, rHC);
                                    AssemblyTools.SetATParameters(at, rHC);
                                }
                            tx2.Commit();
                        }
                        else
                        {
                            if (duplicateElemIds.Count > 0) message += "Некоторые сборки были удалены из целевого файла. Названия типов совпадают с существующими.\n";
                            if (overlappingElemIds.Count > 0) message += "Некоторые сборки были удалены из целевого файла. Накладываются на существующие.\n";
                            message += "Целевой файл КЖИ не был изменен. Не создано ни одной сборки.\n";
                            tx2.RollBack();
                        }
                    }
                }
                else if (NonMarkedElemIds.Count > 0)
                {
                    foreach (ElementId elemId in NonMarkedElemIds) elements.Insert(sourceDoc.GetElement(elemId));
                    message += "Не удалось отправить в файл КЖИ перечисленные элементы. Не заполнен параметр 'Марка'.\n";
                }
                else if (NonZonedElemIds.Count > 0) 
                {
                    foreach (ElementId elemId in NonZonedElemIds) elements.Insert(sourceDoc.GetElement(elemId));
                    message += "Не удалось отправить в файл КЖИ перечисленные элементы. Не заполнен или отсутствует параметр '1П_Зона'.\n";
                }
                else message += "Целевой файл КЖИ не был изменен. Не создано ни одной сборки. Возможно, выбранные элементы не содержат арматурных контейнеров.\n";

                if (tx1.HasStarted()) tx1.RollBack();
            }

            if (message == null || message == "") return Result.Succeeded;
            else return Result.Failed;
        }

        private class CopyPasteHandler : IDuplicateTypeNamesHandler
        {
            public DuplicateTypeAction OnDuplicateTypeNamesFound(DuplicateTypeNamesHandlerArgs args)
            {
                return DuplicateTypeAction.UseDestinationTypes;
            }
        }

        private static void DeleteOpenings(Element host)
        {
            if (RebarHostData.IsValidHost(host))
            {
                List<ElementId> openingIds = (from id in host.GetDependentElements(new ElementCategoryFilter(BuiltInCategory.OST_Windows))
                                              where (host.Document.GetElement(id) as FamilyInstance).Symbol.FamilyName.StartsWith("231_")
                                              select id).ToList();
                host.Document.Delete(openingIds);
            }
        }

        private static void DeleteRebarDetailings(Element host)
        {
            if (RebarHostData.IsValidHost(host))
            {
                RebarHostData hostData = RebarHostData.GetRebarHostData(host);
                List<Rebar> rebars = hostData.GetRebarsInHost().ToList();
                List<ElementId> detailingRebars = (from rebar in rebars
                                                   where rebar.get_Parameter(BuiltInParameter.NUMBER_PARTITION_PARAM).AsString().Contains("Фрагмент")
                                                   select rebar.Id).ToList();
                host.Document.Delete(detailingRebars);
            }
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class SendToMainProjectRVTFile : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            //Document sourceDoc = inputData.Doc;

            if (inputData.SelectedElemIds.Count > 0) SetElemIds.HRCFromSelection(inputData);
            else try { SetElemIds.HRCByUser(inputData); } catch { return Result.Cancelled; }

            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class ElementParametersLegacy : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.SelectedElemIds.Count == 0) try { SetElemIds.AllByUser(inputData); } catch { return Result.Cancelled; }

            if (Properties.ElementParametersAssistant.Default.settingsForm_CallAfterEverySelection)
            {
                using (ElementParametersAssistantSettingsForm form = new ElementParametersAssistantSettingsForm(inputData.Doc))
                {
                    form.ShowDialog();
                    if (form.DialogResult == DialogResult.Cancel) return Result.Cancelled;
                }
            }

            if (inputData.SelectedElemIds.Count > 0)
            {
                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);
                    failureOpt.SetDelayedMiniWarnings(true);
                    tx.SetFailureHandlingOptions(failureOpt);

                    tx.Start("Наследовавние параметров");

                    foreach (ElementId id in inputData.SelectedElemIds)
                    {
                        Element elem = inputData.Doc.GetElement(id);
                        if (elem is Group) ElementParametersAssistant.InheritValuesForSubsFromGroup(elem as Group);

                        else if (elem is FamilyInstance && (elem as FamilyInstance).Host != null)
                        {
                            Element host = (elem as FamilyInstance).Host;
                            ElementParametersAssistant.InheritValuesFromHost(host, elem, true);
                        }

                        else
                        {
                            Element host = elem;
                            ElementParametersAssistant.InheritValuesForSubsFromHost(host);
                        }
                    }

                    tx.Commit();
                }
            }
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class ElementParametersAssign : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.SelectedElemIds.Count == 0) 
            {
                TaskDialog td = new TaskDialog("Заполнение параметров")
                {
                    MainInstruction = "Не выбрано ни одного элемента. Заполнить параметры для всех элементов видимых на актином виде?",
                    CommonButtons = TaskDialogCommonButtons.Yes |TaskDialogCommonButtons.No
                };

                TaskDialogResult result = td.Show();
                if (result == TaskDialogResult.Yes)
                {
                    ElementFilter filter = new VisibleInViewFilter(inputData.Doc, inputData.View.Id);
                    inputData.SelectedElemIds = new FilteredElementCollector(inputData.Doc).WherePasses(filter).ToElementIds().ToList();
                }
                else return Result.Cancelled; 
            }

            if (Properties.ElementParametersAssistant.Default.settingsForm_CallAfterEverySelection)
            {
                using (ElementParametersAssistantSettingsForm form = new ElementParametersAssistantSettingsForm(inputData.Doc))
                {
                    form.ShowDialog();
                    if (form.DialogResult == DialogResult.Cancel) return Result.Cancelled;
                }
            }

            if (inputData.SelectedElemIds.Count > 0)
            {
                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    ElementParametersAssistant.FillLevelDict(inputData.Doc);
                    ElementParametersAssistant.SelectedElemIds = inputData.SelectedElemIds;

                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);
                    failureOpt.SetDelayedMiniWarnings(true);
                    tx.SetFailureHandlingOptions(failureOpt);

                    tx.Start("Заполенение параметра '1П_Номер этажа'");

                    foreach (ElementId id in inputData.SelectedElemIds)
                    {
                        Element elem = inputData.Doc.GetElement(id);
                        ElementParametersAssistant.AssignValuesFromLevel(elem);
                    }

                    tx.Commit();
                }
            }
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class AdaptFamily : IExternalCommand
    {
        private Dictionary<string, string> renamedPars;
        private List<string> unsharedPars;
        private Dictionary<string, string> removedSPEs;
        private List<string> removedItems;
        private FamilyParametersData familyParametersData;
        private ElementId referencePlaneLinePatternElementId;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.Doc.IsFamilyDocument)
            {
                FamilyDocumentCache mainFDocCache = new FamilyDocumentCache(inputData.Doc);

                /*mainFDocCache.GetSubComponentFamilyDocsCache();
                foreach (FamilyDocumentCache fDocCache in mainFDocCache.SubComponentFamilyDocsCache)
                {
                    AdaptUtils.UnshareFamilySharedParameters(fDocCache);
                    fDocCache.Doc.LoadFamily(fDocCache.OwnerFamilyDocs[0], new FamilyLoadOptions());
                }*/

                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                    failureHandlingOptions.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureHandlingOptions);

                    tx.Start("Адаптация активного файла-семейства");

                    AdaptUtils.AdaptFamilySharedParameters(inputData.Doc, out renamedPars, out unsharedPars);
                    AdaptUtils.AddFamilyStandardParameters(mainFDocCache);
                    AdaptUtils.ReplaceRefPlaneLinePatternElementByDash4(inputData.Doc, out referencePlaneLinePatternElementId);

                    inputData.Doc.Regenerate();

                    tx.Commit();

                    //Сбор данных для очистки семейства вместе с вложенными семействами на всех уровнях происходит вне транзакции
                    familyParametersData = new FamilyParametersData(inputData.Doc);
                    //Очистка общих параметров использует собственные транзакции (содержатся внутри метода)
                    CleaningUtils.CleanFamilySharedParameterElements(familyParametersData, out removedSPEs);

                    tx.Start("Очистка активного файла-семейства");

                    CleaningUtils.DeleteFamilyContentAllItems(inputData.Doc, typeof(Material), null, out removedItems);
                    CleaningUtils.DeleteFamilyContentAllItems(inputData.Doc, typeof(FillPatternElement), null, out removedItems);
                    CleaningUtils.DeleteFamilyContentAllItems(inputData.Doc, typeof(LinePatternElement), new List<ElementId> { referencePlaneLinePatternElementId}, out removedItems);
                    CleaningUtils.DeleteAllUnused(inputData.Doc);
                    
                    tx.Commit();
                }
                return Result.Succeeded;
            }
            else
            {
                message = "Активный документ не является семейством. Команда отменена";
                return Result.Failed;
            }
        }

        private class FamilyLoadOptions : IFamilyLoadOptions
        {
            public bool OnFamilyFound(bool familyInUse, out bool overwriteParameterValues)
            {
                overwriteParameterValues = false;
                return true;
            }

            public bool OnSharedFamilyFound(Family sharedFamily, bool familyInUse, out FamilySource source, out bool overwriteParameterValues)
            {
                source = FamilySource.Family;
                overwriteParameterValues = false;
                return true;
            }
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class AdaptProject : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureHandlingOptions);

                tx.Start("Адаптация активного файла-проекта");

                AdaptUtils.AdaptProjectSharedParameters(inputData.Doc);

                tx.Commit();
            }
            return Result.Succeeded;
        }
    }
}
