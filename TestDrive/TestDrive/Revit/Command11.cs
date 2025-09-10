using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace RevitOSA.TestDrive
{
    [Transaction(TransactionMode.Manual)]
    public class Command11 : IExternalCommand
    {
        
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            using(Transaction tx = new(inputData.Doc, "TEMP"))
            {
                tx.Start();

                foreach (ElementId id in inputData.SelectedElemIds)
                {
                    Element elem = inputData.Doc.GetElement(id);
                    elem.get_Parameter(new System.Guid("b6e73342-b6cd-42c5-86c5-64b04b5b88de")).Set(elem.get_Parameter(BuiltInParameter.SHEET_NUMBER).AsString());
                }

                tx.Commit();
            }

            

            return Result.Succeeded;
        }
    }

}
