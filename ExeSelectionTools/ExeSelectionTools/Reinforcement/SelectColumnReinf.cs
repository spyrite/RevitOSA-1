using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using CoreMain.Selection;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeSelectionTools.Reinforcement
{
    [Transaction(TransactionMode.ReadOnly)]
    public class SelectColumnReinf : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            FilteredElementCollector collector = new FilteredElementCollector(inputData.Doc, inputData.View.Id).WherePasses(RebarFilters.All);

            List<ElementId> reinfIds = [];
            foreach (Element elem in collector)
            {
                Element host = null;
                switch (elem.GetType().Name)
                {
                    case "Rebar":
                        host = inputData.Doc.GetElement((elem as Rebar).GetHostId()); break;
                    case "RebarContainer":
                        host = inputData.Doc.GetElement((elem as RebarContainer).GetHostId()); break;
                    case "RebarInSystem":
                        host = inputData.Doc.GetElement((elem as RebarInSystem).GetHostId()); break;
                    case "AreaReinforcement":
                        host = inputData.Doc.GetElement((elem as AreaReinforcement).GetHostId()); break;
                }

                if (host != null && StructureElementFilters.Columns.PassesFilter(host)) reinfIds.Add(elem.Id);
            }

            inputData.UISel.SetElementIds(reinfIds);

            return Result.Succeeded;
        }
    }
}
