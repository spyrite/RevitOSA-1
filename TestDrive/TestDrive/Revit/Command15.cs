using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.TestDrive.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class Command15 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            RebarContainer rc = inputData.Doc.GetElement(inputData.SelectedElemId) as RebarContainer;
            RebarContainerCache rcc = new RebarContainerCache(inputData.Doc.GetElement(inputData.SelectedElemId) as RebarContainer);
            RebarCache rcic = rcc.RCICs.First();

            List<Curve> curves = [.. rcic.PrimaryData.CenterLines];

            Line line1 = Line.CreateBound((curves[0] as Line).GetEndPoint(0) - 500/304.8 * (curves[0] as Line).Direction, (curves[0] as Line).GetEndPoint(1));
            curves[0] = line1;

            using (Transaction tx = new Transaction(inputData.Doc, "test"))
            {
                tx.Start();

                rc.GetItem(0).SetFromCurves(rcic.Style, rcic.PrimaryData.BarType, rcic.HookTypes.First(), rcic.HookTypes.Last(), rcic.Normal,
                curves, rcic.HookOrients.First(), rcic.HookOrients.Last(), true, false);

                tx.Commit();
            }

            return Result.Succeeded;
        }
    }
}
