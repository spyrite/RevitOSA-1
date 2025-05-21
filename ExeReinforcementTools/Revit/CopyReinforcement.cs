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
    public class CopyReinforcement : IExternalCommand
    {
        private Element sourceElem;
        private List<Element> targetElems = new List<Element>();

        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.SelectedElemIds.Count > 0) SetElems.HostReinforcedThenHostsNonReinforcedFromSelection
                    (inputData, out sourceElem, out targetElems);
            else try
                {
                    SetElems.HostReinforcedThenHostsNonReinforcedByUser
                        (inputData, out sourceElem, out targetElems);
                }
                catch { return Result.Cancelled; }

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
}
