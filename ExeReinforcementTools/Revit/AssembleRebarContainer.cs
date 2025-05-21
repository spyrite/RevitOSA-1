using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RevitOSA.CoreMain.Caching;
//using RevitOSA.ExeReinforcementTools.Forms;
//using System.Windows.Forms;

namespace RevitOSA.ExeReinforcementTools.Revit
{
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
                if (!SelectedRebarsHasOneHost(inputData))
                {
                    message = "Выбранные арматурные стержни относятся к разным хостам. Сборка контейнеров в таких случаях не поддерживается.";
                    return Result.Failed;
                }
                /*using (ContainerSettingsForm form = new ContainerSettingsForm(Modes.RebarSet))
                {
                    DialogResult result = form.ShowDialog();
                    if (result == DialogResult.Cancel) return Result.Cancelled;
                }*/
            }
            else if (!SelectedElemsAreHostsOrAIs(inputData))
            {
                message = "Допустим выбор ИЛИ только хостов и (или) сборок, ИЛИ только арматурных стержней.";
                return Result.Failed;
            }
            else if (SelectedElemsContainsAIs(inputData))
            {
                /*using (ContainerSettingsForm form = new ContainerSettingsForm(Modes.AI))
                {
                    DialogResult result = form.ShowDialog();
                    if (result == DialogResult.Cancel) return Result.Cancelled;
                }*/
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
}
