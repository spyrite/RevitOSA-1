using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeSelectionTools
{
    [Transaction(TransactionMode.ReadOnly)]
    public class NavigateOwnerView : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.Doc.IsWorkshared) 
            {
                Element selectedElem = inputData.Doc.GetElement(inputData.SelectedElemId);
                Workset elemWorkset = inputData.Doc.GetWorksetTable().GetWorkset(selectedElem.WorksetId);
                string worksetName = elemWorkset.Name;
                View ownerView = (from view in new FilteredElementCollector(inputData.Doc).OfClass(typeof(View)).Cast<View>()
                                  where !view.IsTemplate && view.Title == worksetName.Split('"')[1].Split('\\').First()
                                  select view).FirstOrDefault();
                if (ownerView != null) { inputData.UIDoc.ActiveView = ownerView; }
            }

            return Result.Succeeded;
        }
    }
}
