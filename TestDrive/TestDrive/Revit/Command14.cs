using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.TestDrive.Revit
{
    [Transaction (TransactionMode.Manual)]
    public class Command14 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            foreach (ElementId id in inputData.SelectedElemIds)
            {
                Element elem = inputData.Doc.GetElement(id);
                //elem.LookupParameter()
            }



            return Result.Succeeded;
        }
    }
}
