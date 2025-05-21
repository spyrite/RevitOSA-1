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
}
