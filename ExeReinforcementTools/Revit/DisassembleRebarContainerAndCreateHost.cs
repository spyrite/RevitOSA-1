using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using RevitOSA.CoreMain.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeReinforcementTools.Revit
{
    [Transaction (TransactionMode.Manual)]
    public class DisassembleRebarContainerAndCreateHost : IExternalCommand
    {
        private List<ElementId> _elemIdsToSelect;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count == 0) try { SetElemIds.RebarContainerByUser(inputData); } catch { return Result.Cancelled; }

            _elemIdsToSelect = [];

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start("RevitOSA: Разборка арматурных контейнеров и создание хоста");

                List<RebarContainerCache> rccs = [.. inputData.SelectedElemIds.Select(id => new RebarContainerCache(inputData.Doc.GetElement(id) as RebarContainer))];
                foreach (RebarContainerCache rcc in rccs)
                {
                    Element host = rcc.CreateHost(inputData.Doc, rcc.Host.Category, rcc.Mark, rcc.Origin);
                    ReinforcementTransfer.SetCopyHostParameters(host as DirectShape, rcc.Host);
                    _elemIdsToSelect.Add(host.Id);
                    List<Rebar> rebars = [.. RebarContainerAssistant.Disassemble(inputData.Doc, [rcc.Elem.Id], true).Select(id => inputData.Doc.GetElement(id) as Rebar)];
                    foreach (Rebar rebar in rebars) rebar.SetHostId(inputData.Doc, host.Id);
                }
                
                tx.Commit();
            }

            inputData.UIDoc.Selection.SetElementIds(_elemIdsToSelect);

            return Result.Succeeded;
        }
    }
}
