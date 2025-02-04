using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeReinforcementTools
{
    [Transaction(TransactionMode.Manual)]
    public class OpeningReinfHost : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            if (!inputData.SelectedElemIds.Any())
            {
                TaskDialog.Show("RevitOSA: Создание хоста для арматуры", "Нет выбора. Команда отменена");
                return Result.Cancelled;
            }

            FilteredElementCollector collector = new FilteredElementCollector(inputData.Doc, inputData.SelectedElemIds).OfClass(typeof(Rebar));

            if(!collector.Any())
            {
                TaskDialog.Show("RevitOSA: Создание хоста для арматуры", "Арматура не выбрана. Команда отменена");
                return Result.Cancelled;
            }

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start("RevitOSA: Создание хоста для арматуры");

                List<XYZ> bboxPoints = [];
                bboxPoints.AddRange(collector.Select(elem => elem.get_BoundingBox(null).Min));
                bboxPoints.AddRange(collector.Select(elem => elem.get_BoundingBox(null).Max));

                double xMin = bboxPoints.Select(p => p.X).Min();
                double yMin = bboxPoints.Select(p => p.Y).Min();
                double zMin = bboxPoints.Select(p => p.Z).Min();
                double xMax = bboxPoints.Select(p => p.X).Max();
                double yMax = bboxPoints.Select(p => p.Y).Max();
                double zMax = bboxPoints.Select(p => p.Z).Max();

                BoundingBoxXYZ bbox = new BoundingBoxXYZ();
                bbox.Min = new XYZ(xMin, yMin, zMin);
                bbox.Max = new XYZ(xMax, yMax, zMax);

                Solid hostSolid = GeometryTools.CreateSolidFromBBox(bbox, bbox.Min);


                BuiltInCategory cat = inputData.Doc.GetElement((collector.First() as Rebar).GetHostId()).Category.BuiltInCategory;


                DirectShape newHost = TempGraphicTools.CreateDirectShapeFromSolid(inputData.Doc, hostSolid, cat);
                foreach (Element elem in collector) (elem as Rebar).SetHostId(inputData.Doc, newHost.Id);
                
                tx.Commit();
            }
            return Result.Succeeded;
        }
    }
}
