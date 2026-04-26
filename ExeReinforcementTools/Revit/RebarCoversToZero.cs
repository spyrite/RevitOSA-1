using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using RevitOSA.CoreMain.Selection;
using RevitOSA.ExeReinforcementTools.Customs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeReinforcementTools.Revit
{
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

                    foreach (ElementId id in inputData.SelectedElemIds)
                    {
                        Element host = inputData.Doc.GetElement(id);
                        if (RebarHostData.IsValidHost(host))
                        {
                            List<Rebar> rebars = [.. RebarHostData.GetRebarHostData(host).GetRebarsInHost()];
                            List<bool> allDone = [.. rebars.Select(r => r.SwitchAllHandlesToFixedDistanceToHostFace())];

                            //Обнуление защитного слоя хоста выполняется только в том случае, если все арматурные стержни
                            //с привязками к защитному слою удалось перепривязать к граням хоста
                            if (!allDone.Contains(false)) 
                                RebarCoverAssistant.RebarCoversToZero(inputData.Doc.GetElement(id));
                        }
                    }

                    tx.Commit();
                }
            }
            return Result.Succeeded;
        }
    }
}
