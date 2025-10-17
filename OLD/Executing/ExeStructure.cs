using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using RevitOSA.Caching.ElementCaching;
using RevitOSA.CoreResponding;
using RevitOSA.Executing.Common;
using RevitOSA.Executing.SelectionTools;
using RevitOSA.Forms.PrivateSettings;
using RevitOSA.FunctionalBase.Reinforcement;
using RevitOSA.FunctionalBase.SteelDetails;
using RevitOSA.FunctionalBase.Tools;
using System.CodeDom;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Rebar = Autodesk.Revit.DB.Structure.Rebar;

namespace RevitOSA.Executing.Structure
{
    #region RebarContainers
    [Transaction(TransactionMode.Manual)]
    public class AssembleRebarContainer : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count == 0) try { SetElemIds.HAIRByUser(inputData); } catch { return Result.Cancelled; }
            SelectedElemsAreRebarsOnly(inputData);
            if (inputData.RebarsOnly)
            {
                if(!SelectedRebarsHasOneHost(inputData))
                {
                    message = "Выбранные арматурные стержни относятся к разным хостам. Сборка контейнеров в таких случаях не поддерживается.";
                    return Result.Failed;
                }
                using (ContainerSettingsForm form = new ContainerSettingsForm(Modes.RebarSet))
                {
                    DialogResult result = form.ShowDialog();
                    if (result == DialogResult.Cancel) return Result.Cancelled;
                }
            }
            else if (!SelectedElemsAreHostsOrAIs(inputData))
            {
                message = "Допустим выбор ИЛИ только хостов и (или) сборок, ИЛИ только арматурных стержней.";
                return Result.Failed;
            }
            else if (SelectedElemsContainsAIs(inputData))
            {
                using (ContainerSettingsForm form = new ContainerSettingsForm(Modes.AI))
                {
                    DialogResult result = form.ShowDialog();
                    if (result == DialogResult.Cancel) return Result.Cancelled;
                }
            }

            List<ElementId> rebarContainerIds;

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start("Сборка и настройка арматурных контейнеров");
                rebarContainerIds = RebarContainerAssistant.Assemble(inputData.Doc, inputData.SelectedElemIds, inputData.RebarsOnly);
                tx.Commit();
            }

            if (rebarContainerIds.Count == 1) inputData.UISel.SetElementIds(rebarContainerIds);
            return Result.Succeeded;
        }

        private void SelectedElemsAreRebarsOnly(InputData inputData)
        {
            List<ElementId> rebarIds = (from id in inputData.SelectedElemIds
                                        where inputData.Doc.GetElement(id) is Rebar
                                        select id).ToList();
            if (rebarIds.Count == inputData.SelectedElemIds.Count) inputData.RebarsOnly = true;
            else inputData.RebarsOnly = false;
        }
        private bool SelectedRebarsHasOneHost(InputData inputData)
        {
#pragma warning disable CS0618 // Тип или член устарел
            List<int> hostIdIntegerValues = (from id in inputData.SelectedElemIds
                                  select (inputData.Doc.GetElement(id) as Rebar).GetHostId().IntegerValue).Distinct().ToList();
#pragma warning restore CS0618 // Тип или член устарел
            if (hostIdIntegerValues.Count == 1) return true;
            else return false;
        }
        private bool SelectedElemsAreHostsOrAIs(InputData inputData) 
        {
            List<ElementId> rebarIds = (from id in inputData.SelectedElemIds
                                        where inputData.Doc.GetElement(id) is Rebar
                                        select id).ToList();
            if (rebarIds.Count == 0) return true;
            else return false;
        }
        private bool SelectedElemsContainsAIs(InputData inputData)
        {
            List<ElementId> AIIds = (from id in inputData.SelectedElemIds
                                        where inputData.Doc.GetElement(id) is AssemblyInstance
                                        select id).ToList();
            if (AIIds.Count > 0) return true;
            else return false;
        }
    }
     
    [Transaction(TransactionMode.Manual)]
    public class DisassembleRebarContainer : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
          {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count == 0) try { SetElemIds.RebarContainerByUser(inputData); } catch { return Result.Cancelled; }

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start("Разборка арматурных контейнеров");
                RebarContainerAssistant.Disassemble(inputData.Doc, inputData.SelectedElemIds, false);
                tx.Commit();
            }
            
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class UpdateRebarContainerHost : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            inputData.SelectedElemId = null;

            if (!inputData.SelectedElemIds.Any()) 
                try { SetElemIds.RebarsOrContainersThenHostByUser(inputData); } 
                catch { return Result.Cancelled; }

            //List<RebarContainerParameters> RCPs = Caching.ExtractingTools.ExtractRCPs(doc, null, uidoc);
            //List<ElementId> allConcreteIds = new ExtractingTools.ConcreteExtractor(doc).ToElementIds();
            /*using (Transaction tx = new Transaction(doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start("Updating rebar container host");
                foreach (RebarContainerParameters rcp in RCPs)
                {
                    List<ElementId> hostIds = Updating.UpdateRCHost(doc, rcp, allConcreteIds);
                    if (hostIds[0] != hostIds[1])
                    {
                        FailureMessage fm = new FailureMessage(Application.UserNotificationIds[NotificationNames.RCChangingHost]);
                        fm.SetFailingElement(rcp.Elem.Id);
                        fm.SetAdditionalElements(hostIds);
                        doc.PostFailure(fm);
                    }
                }
                tx.Commit();
            }*/

            /*List<Rebar> rebars = (from id in inputData.SelectedElemIds
                                  where inputData.Doc.GetElement(id) is Rebar
                                  select inputData.Doc.GetElement(id) as Rebar).ToList();
            List < ElementId > containerIds = (from id in inputData.SelectedElemIds
                                               where inputData.Doc.GetElement(id) is RebarContainer
                                               select id).ToList();*/

            List<ElementId> rebarIds = inputData.SelectedElemIds.FindAll(id => inputData.Doc.GetElement(id) is Rebar);
            List<ElementId> containerIds = inputData.SelectedElemIds.FindAll(id => inputData.Doc.GetElement(id) is RebarContainer);

            if (!rebarIds.Any() & !containerIds.Any()) { return Result.Cancelled; }

            if (inputData.SelectedElemId == null)
                try { SetElemIds.HostByUser(inputData); }
                catch { return Result.Cancelled; }

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start("Обновление хоста для арматурных стержней, контейнеров");
                //foreach (Rebar rebar in rebars) rebar.SetHostId(inputData.Doc, inputData.SelectedElemId);
                foreach (ElementId rebarId in rebarIds) (inputData.Doc.GetElement(rebarId) as Rebar).SetHostId(inputData.Doc, inputData.SelectedElemId);
                RebarContainerAssistant.SetNewHost(inputData.Doc, inputData.SelectedElemId, containerIds);
                tx.Commit();
            }
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class RebarContainerToAssembly : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count == 0) try { SetElemIds.RebarContainerByUser(inputData); } catch { return Result.Cancelled; }
            AssemblyTools.UpdateExistAssemblyTypeList(inputData.Doc);
            List<AssemblyInstance> ais = new List<AssemblyInstance>();

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start("Перевод арматурных контейнеров");

                foreach (ElementId id in inputData.SelectedElemIds)
                {
                    ElementId newId = RebarContainerAssistant.RebarContainerToAssembly(inputData.Doc, id, true, true, out string failureMessage);
                    if (!string.IsNullOrEmpty(failureMessage))
                    {
                        if (string.IsNullOrEmpty(message)) message = "Не удалось создать сборки для следующих элементов:\n\n";
                        message += "Элемент " + id.ToString() + ": " + failureMessage + "\n";
                        elements.Insert(inputData.Doc.GetElement(id));
                    }
                    else ais.Add(inputData.Doc.GetElement(newId) as AssemblyInstance);
                }
                    
                tx.Commit();

                tx.Start("Переименование новых сборок");

                foreach (AssemblyInstance ai in ais)
                {
                    Element host = inputData.Doc.GetElement(ai.GetMemberIds().First());
                    if (host is DirectShape) 
                    {
                        RebarHostCache rHC = new RebarHostCache(host);
                        AssemblyType at = inputData.Doc.GetElement(ai.GetTypeId()) as AssemblyType;
                        AssemblyTools.SetATName(at, rHC);
                        AssemblyTools.SetATParameters(at, rHC);
                    }
                }
 
                tx.Commit();
            }

            if (!string.IsNullOrEmpty(message)) return Result.Failed;
            else
            {
                inputData.UISel.SetElementIds((from ai in ais
                                               select ai.Id).ToList());
                return Result.Succeeded;
            }
        }
    }

    #endregion RebarContainers

    #region Rebars
    [Transaction(TransactionMode.Manual)]
    public class DecomposeRebarToRebarSegments : IExternalCommand
    {
        private List<Element> sourceElems;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count > 0)
            {
                SetElems.RebarsFromSelection(inputData, out sourceElems);
            }
            else try { SetElems.RebarsByUser(inputData, out sourceElems); } 
                 catch { return Result.Cancelled; }

            if (sourceElems != null && sourceElems.Count > 0)
            {
                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureOpt);

                    tx.Start("Разложение арматурных стержней на арматурные стержни-сегменты");

                    foreach (Element elem in sourceElems)
                    {
                        Rebar rebar = elem as Rebar;
                        RebarTools.DecomposeToRebarSegments(rebar);
                    }

                    tx.Commit();
                }
            }

            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class ComposeRebarFromRebarSegments : IExternalCommand
    {
        private List<Element> sourceElems;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count > 0)
            {
                SetElems.RebarsFromSelection(inputData, out sourceElems);
            }
            else try { SetElems.RebarsByUser(inputData, out sourceElems); }
                catch { return Result.Cancelled; }

            if (sourceElems != null && sourceElems.Count > 0)
            {
                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureOpt);

                    tx.Start("Сборка арматурного стержня из арматурных стержней-сегментов");

                    RebarTools.ComposeFromRebarSegements(sourceElems.Cast<Rebar>().ToList());

                    tx.Commit();
                }
            }

            return Result.Succeeded;
        }
    }

    #endregion



    #region Hosts

    [Transaction(TransactionMode.Manual)]
    public class RebarCoversToZero : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count > 0)
            {
                SetElemIds.HostsFromSelection(inputData);
            }
            else try { SetElemIds.HostsByUser(inputData); }
                catch { return Result.Cancelled; }

            if (inputData.SelectedElemIds.Count > 0)
            {
                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureOpt);

                    tx.Start("Обнуление защитного слоя для хостов");

                    foreach (ElementId id in inputData.SelectedElemIds) RebarCoverAssistant.RebarCoversToZero(inputData.Doc.GetElement(id));

                    tx.Commit();
                }
            }
            return Result.Succeeded;
        }
    }

    #endregion



    #region Reinforcement
    [Transaction(TransactionMode.Manual)]
    public class PerformReinforcement : IExternalCommand
    {
        private List<Element> elems;
        private List<VoidCache> wallVoidCaches;

        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.SelectedElemIds.Count > 0) elems = (from id in inputData.SelectedElemIds
                                                              select inputData.Doc.GetElement(id)).ToList();
            else try { SetElems.AllByUser(inputData, out elems); }
                 catch { return Result.Cancelled; }

            foreach (Element elem in elems)
            {
                if (VoidFilters.Union.PassesFilter(elem) && (elem as FamilyInstance).Host is Wall)
                {
                    FamilyInstance wallVoid = elem as FamilyInstance;
                    if (wallVoidCaches == null) wallVoidCaches = new List<VoidCache>();
                    VoidCache wallVoidCache = VoidReinforcement.GetWallVoidCacheWithReinfData(wallVoid);
                    wallVoidCaches.Add(wallVoidCache);
                }
            }

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                if (wallVoidCaches.Count > 0)
                {
                    tx.Start("Обрамление дверных, оконных проёмов или отверстий в стенах");
                    foreach (VoidCache wallVoidCache in wallVoidCaches)
                    {
                        List<Rebar> createdRebars = VoidReinforcement.CreateWallVoidRebars(wallVoidCache);
                        foreach (Rebar rebar in createdRebars) ElementParametersAssistant.InheritValuesFromHost(wallVoidCache.Host, rebar, true);
                    }
                    tx.Commit();
                }
            }

            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class CopyReinforcement : IExternalCommand
    {
        private Element sourceElem;
        private List<Element> targetElems = new List<Element>();

        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            bool allowThenSelectReinforcementHosts = Properties.Reinforcement.Default.reinf_Tranfer_CIs == true
                & Properties.Reinforcement.Default.reinf_Tranfer_AIs == false
                & Properties.Reinforcement.Default.reinf_Tranfer_ARs == false
                & Properties.Reinforcement.Default.reinf_Tranfer_RebarContainers == false
                & Properties.Reinforcement.Default.reinf_Tranfer_Rebars == false;


            if (inputData.SelectedElemIds.Count > 0)
            {
                if (allowThenSelectReinforcementHosts)
                    SetElems.HostReinforcedThenHostsNonReinforcedFromSelection (inputData, out sourceElem, out targetElems);
                else
                    SetElems.HostReinforcedThenHostsFromSelection (inputData, out sourceElem, out targetElems);
            }
            else
            {
                if (allowThenSelectReinforcementHosts)
                    try { SetElems.HostReinforcedThenHostsByUser (inputData, out sourceElem, out targetElems); }
                    catch { return Result.Cancelled; }
                else try { SetElems.HostReinforcedThenHostsNonReinforcedByUser (inputData, out sourceElem, out targetElems); }
                    catch { return Result.Cancelled; }
            }

            if (sourceElem != null & targetElems.Count > 0)
            {
                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureOpt);

                    tx.Start("Копирование армирования с хоста на хост(ы)");
                    ReinforcementTransfer.CopyFromHostToHosts(sourceElem, targetElems);
                    tx.Commit();
                }
            }
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class MoveReinforcement : IExternalCommand
    {
        private Element sourceElem;
        private Element targetElem;

        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.SelectedElemIds.Count > 0) SetElems.HostReinforcedThenHostNonReinforcedFromSelection
                    (inputData, out sourceElem, out targetElem);
            else try { SetElems.HostReinforcedThenHostNonReinforcedByUser
                        (inputData, out sourceElem, out targetElem); } catch { return Result.Cancelled; }

            if (sourceElem != null & targetElem != null)
            {
                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureOpt);

                    tx.Start("Перемещение армирования с хоста на хост");
                    ReinforcementTransfer.MoveFromHostToHost(sourceElem, targetElem);
                    tx.Commit();
                }
            }
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class DeleteReinforcement : IExternalCommand
    {
        public Result Execute(
          ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count > 0) SetElemIds.HostsReinforcedFromSelection(inputData);
            else try { SetElemIds.HostsReinforcedByUser(inputData); } catch { return Result.Cancelled; }

            List<Element> hostElems = (from elemId in inputData.SelectedElemIds select inputData.Doc.GetElement(elemId)).ToList();

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start("Delete reinforcement");
                new RebarHostTools.Reinforcement(hostElems).Delete();
                tx.Commit();
            }
            return Result.Succeeded;
        }
    }
    #endregion Reinforcement

    #region SteelDetails
    [Transaction(TransactionMode.Manual)]
    public class PerformCICreation : IExternalCommand
    {
        List<Element> hosts;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.SelectedElemIds.Count > 0) SetElems.ColumnsOrWallsFromSelection
                    (inputData, out hosts);
            else try
                {
                    SetElems.ColumnsOrWallsFromSelection
                        (inputData, out hosts);
                }
                catch { return Result.Cancelled; }

            if (hosts != null)
            {
                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);

                    tx.SetFailureHandlingOptions(failureOpt);
                    tx.Start("Очистка неиспользуемых типов групп 'ГЗД-...'");
                    ConcreteInsertsCreator.DeleteNonusedCIGroupTypes(inputData.Doc);
                    tx.Commit();

                    List<List<ElementId>> createdIdSets = new List<List<ElementId>>();
                    List<RebarHostCache> rebarHostCaches = new List<RebarHostCache>();

                    tx.SetFailureHandlingOptions(failureOpt);
                    tx.Start("Расстановка закладных деталей для стен и колонн");
                    foreach (Element host in hosts)
                    {   
                        RebarHostCache rCache = null;
                        if (StructureElementFilters.Walls.PassesFilter(host)) rCache = new WallCache(host);
                        else if (StructureElementFilters.Columns.PassesFilter(host)) rCache = new ColumnCache(host);

                        if (rCache != null)
                        {
                            createdIdSets.Add(ConcreteInsertsCreator.CreateForWall(rCache));
                            rebarHostCaches.Add(rCache);
                        }
                    }
                    tx.Commit();

                    if (createdIdSets.Count > 0)
                    {
                        tx.SetFailureHandlingOptions(failureOpt);
                        tx.Start("Заполнение параметров для групп закладных деталей");
                        inputData.Doc.Regenerate();
                        for (int i = 0; i < createdIdSets.Count; i++)
                        {
                            List<ElementId> createdIds = createdIdSets[i];
                            RebarHostCache rCache = rebarHostCaches[i];

                            foreach(ElementId id in createdIds) 
                            {
                                Element elem = inputData.Doc.GetElement(id);
                                if (elem is Group) ConcreteInsertsCreator.SetCIGroupParameters(elem as Group, rCache);
                            }                          
                        }
                        tx.Commit();
                    }
                }
            }
            return Result.Succeeded;
        }
    }

    #endregion

    #region Selection
    [Transaction(TransactionMode.ReadOnly)]
    public class SelectRebars : IExternalCommand
    {
        public Result Execute(
          ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count > 0) SetElemIds.HostsReinforcedFromSelection(inputData);
            else try { SetElemIds.HostsReinforcedByUser(inputData); } catch { return Result.Cancelled; }

            List<Element> hostElems = (from elemId in inputData.SelectedElemIds select inputData.Doc.GetElement(elemId)).ToList();

            new RebarHostTools.Reinforcement(hostElems).Highlight(inputData.UISel);

            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.ReadOnly)]
    public class SelectRebarHosts : IExternalCommand
    {
        public Result Execute(
          ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count > 0) SetElemIds.RebarsOrContainersFromSelection(inputData);
            else try { SetElemIds.RebarsOrContainersByUser(inputData); } catch { return Result.Cancelled; }

            List<Element> reinf = (from elemId in inputData.SelectedElemIds select inputData.Doc.GetElement(elemId)).ToList();

            RebarHostTools.HostsHighlight(inputData.UISel, reinf);

            return Result.Succeeded;
        }
    }
    #endregion

    #region Overrides
    [Transaction(TransactionMode.Manual)]
    public class OverrideHostGraphics : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            List<ElementId> hostIds = (from elem in new FilteredElementCollector(inputData.Doc, inputData.View.Id).WherePasses(StructureElementFilters.Union)
                                       where RebarHostData.IsValidHost(elem) && (RebarHostData.GetRebarHostData(elem).GetRebarsInHost().Count() > 0
                                                                                 || RebarHostData.GetRebarHostData(elem).GetRebarContainersInHost().Count() > 0
                                                                                 || RebarHostData.GetRebarHostData(elem).GetAreaReinforcementsInHost().Count() > 0)
                                       select elem.Id).ToList();

            OverrideGraphicSettings ogs = GetOGS(inputData.Doc);

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                tx.Start("Переопределение графики хостов на активном виде");
                foreach (ElementId id in hostIds) inputData.View.SetElementOverrides(id, ogs);
                tx.Commit();
            }

            return Result.Succeeded;
        }

        private OverrideGraphicSettings GetOGS(Document doc)
        {
            OverrideGraphicSettings ogs = new OverrideGraphicSettings();
            ElementId solidPatternId = (from elem in new FilteredElementCollector(doc).OfClass(typeof(FillPatternElement))
                                        where (elem as FillPatternElement).GetFillPattern().Name == "<Сплошная заливка>"
                                        select (elem as FillPatternElement).Id).FirstOrDefault();
            if (solidPatternId != null) 
            {
                ogs.SetSurfaceForegroundPatternVisible(true);
                ogs.SetSurfaceForegroundPatternId(solidPatternId);
                ogs.SetSurfaceForegroundPatternColor(new Color(128, 255, 0));
            }
            return ogs;
        }
    }


    #endregion

}