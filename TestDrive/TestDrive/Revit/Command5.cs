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
    [Transaction(TransactionMode.Manual)]
    public class Command5 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            List<FillPatternElement> fillPatterns = new FilteredElementCollector(inputData.Doc).OfClass(typeof(FillPatternElement)).Cast<FillPatternElement>().ToList();


            List<ElementId> solidFillPatternDuplicateIds = fillPatterns.FindAll(f => f.Name == "<Сплошная заливка>").Select(f => f.Id).ToList();
            solidFillPatternDuplicateIds.RemoveAt(0);




            /*using (Transaction tx = new(inputData.Doc, "Revit OSA: Удаления дубликатов сплошной штриховки"))
            {
                tx.Start();

                inputData.Doc.Delete(solidFillPatternDuplicateIds);

                tx.Commit();
            }*/

            return Result.Succeeded;
        }
    }
}
