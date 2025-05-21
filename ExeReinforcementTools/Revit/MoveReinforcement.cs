using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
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
            else try
                {
                    SetElems.HostReinforcedThenHostNonReinforcedByUser
                        (inputData, out sourceElem, out targetElem);
                }
                catch { return Result.Cancelled; }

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
}
