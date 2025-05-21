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

namespace RevitOSA.ExeReinforcementTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class UpdateRebarContainerHost : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            try { SetElemIds.RebarsOrContainersThenHostByUser(inputData); } catch { return Result.Cancelled; }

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

            List<Rebar> rebars = (from id in inputData.SelectedElemIds
                                  where inputData.Doc.GetElement(id) is Rebar
                                  select inputData.Doc.GetElement(id) as Rebar).ToList();
            List<ElementId> containerIds = (from id in inputData.SelectedElemIds
                                            where inputData.Doc.GetElement(id) is RebarContainer
                                            select id).ToList();

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start("Обновление хоста для арматурных стержней, контейнеров");
                foreach (Rebar rebar in rebars) rebar.SetHostId(inputData.Doc, inputData.SelectedElemId);
                RebarContainerAssistant.SetNewHost(inputData.Doc, inputData.SelectedElemId, containerIds);
                tx.Commit();
            }
            return Result.Succeeded;
        }
    }
}
