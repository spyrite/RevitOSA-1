using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.TestDrive
{
    [Transaction(TransactionMode.Manual)]
    public class Command3 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            List<Element> elems = (from id in inputData.SelectedElemIds
                                  select inputData.Doc.GetElement(id)).ToList();

            using(Transaction tx = new(inputData.Doc, "RevitOSA: Мониторинг маркировки"))
            {
                foreach (Element elem in elems)
                {
                    
                }    

            return Result.Succeeded;
        }
    }
}
