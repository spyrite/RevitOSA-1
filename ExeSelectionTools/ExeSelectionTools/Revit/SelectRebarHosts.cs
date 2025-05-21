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

namespace RevitOSA.ExeSelectionTools.Revit
{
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
}
