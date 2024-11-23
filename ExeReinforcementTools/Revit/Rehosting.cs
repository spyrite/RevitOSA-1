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

namespace RevitOSA.ExeReinforcementTools
{
    [Transaction(TransactionMode.Manual)]
    public class Rehosting : IExternalCommand
    {
        private List<Rebar> rebars;
        private List<ElementId> containerIds;
        private ElementFilter hostFilter = new LogicalOrFilter(StructureElementFilters.Union, new ElementClassFilter(typeof(DirectShape)));

        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (!inputData.SelectedElemIds.Any())
                try { SetElemIds.RebarsOrContainersThenHostByUser(inputData); } catch { return Result.Cancelled; }
            else
                inputData.SelectedElemId = null;


            rebars = (from id in inputData.SelectedElemIds
                        where inputData.Doc.GetElement(id) is Rebar
                        select inputData.Doc.GetElement(id) as Rebar).ToList();
            containerIds = (from id in inputData.SelectedElemIds
                            where inputData.Doc.GetElement(id) is RebarContainer
                            select id).ToList();

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start("RevitOSA: Рехост армирования");

                if (inputData.SelectedElemId == null)
                    try { SetElemIds.HostByUser(inputData); } catch { return Result.Cancelled; }

                foreach (Rebar rebar in rebars) rebar.SetHostId(inputData.Doc, inputData.SelectedElemId);
                RebarContainerAssistant.SetNewHost(inputData.Doc, inputData.SelectedElemId, containerIds);
                
                tx.Commit();
            }
            return Result.Succeeded;
        }
    }
}
