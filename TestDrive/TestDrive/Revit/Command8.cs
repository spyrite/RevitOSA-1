using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.TestDrive.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class Command8 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document doc = commandData.Application.ActiveUIDocument.Document;

            List<Wall> badWalls = new List<Wall>()
                {
                    doc.GetElement(new ElementId(31386819)) as Wall,
                    doc.GetElement(new ElementId(31386951)) as Wall,
                };

            ElementFilter filter1 = new ElementClassFilter(typeof(Dimension));
            ElementFilter filter2 = new ElementClassFilter(typeof(SpotDimension));
            ElementFilter filter3 = new ElementClassFilter(typeof(AnalyticalModelSurface));
            ElementFilter filter = new LogicalOrFilter([filter1, filter2, filter3]);

            using (Transaction tx = new(doc, "ТЕСТ"))
            {
                tx.Start();

                

                foreach (Wall wall in badWalls)
                {
                    List<ElementId> dimIds = wall.GetDependentElements(filter).ToList();
                    if (dimIds.Any()) doc.Delete(dimIds);
                }

                tx.Commit();
            };

            return Result.Succeeded;
        }
    }
}
