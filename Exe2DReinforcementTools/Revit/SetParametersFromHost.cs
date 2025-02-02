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
using System.Windows.Media;

namespace RevitOSA.Exe2DReinforcementTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class SetParametersFromHost : IExternalCommand
    {
        private Options _geometryOptions = new();

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            if (!inputData.SelectedElemIds.Any())
            {
                message = "Не выбрано ни одного экземляра специфицируемых семейств 2D армирования. Команада отменена";
                return Result.Cancelled;
            }

            List<FamilyInstance> rebars2D = (from id in inputData.SelectedElemIds
                                            where inputData.Doc.GetElement(id).Category.BuiltInCategory == BuiltInCategory.OST_DetailComponents
                                            select inputData.Doc.GetElement(id) as FamilyInstance).ToList();

            if (rebars2D.Count == 0)
            {
                message = "Не выбрано ни одного экземляра специфицируемых семейств 2D армирования. Команада отменена";
                return Result.Cancelled;
            }

            using (Transaction tx = new(inputData.Doc, "RevitOSA: Наследование параметров хостов для 2D армирования"))
            {
                tx.Start();

                foreach (FamilyInstance rebar2D in rebars2D)
                {
                    // Обнаружение хоста путём пересечения солидов
                    Solid catchSolid = GetRebar2DSolid(rebar2D) ?? GetRebar2DSolidFromBBox(rebar2D);
                    ElementFilter filter = new ElementIntersectsSolidFilter(catchSolid);
                    Element host = new FilteredElementCollector(inputData.Doc, rebar2D.OwnerViewId).WherePasses(filter).FirstOrDefault();


                    //Заполнение параметра элемента 2D информацией с хоста
                    switch(host.GetType().Name)
                    {
                        case "Wall":
                            WallCache wallCache = new(host);
                            string thickness = Math.Round(wallCache.Geom.Dims.T * 304.8, 0).ToString();
                            rebar2D.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS).Set(thickness);
                            break;
                    }
                }

                tx.Commit();
            }

            return Result.Succeeded;
        }

        private Solid GetRebar2DSolid(FamilyInstance rebar2D)
        {
            Solid rebar2DSolid = null;
            _geometryOptions.View = rebar2D.Document.GetElement(rebar2D.OwnerViewId) as View;
            List<GeometryObject> geometry = [.. rebar2D.get_Geometry(_geometryOptions)];
            List<GeometryObject> geomInst = [.. (geometry.Find(geom => geom is GeometryInstance) as GeometryInstance).GetInstanceGeometry()];
            List<Solid> zeroSolids = geomInst.FindAll(geom => geom is Solid && (geom as Solid).Faces.Size > 0).Cast<Solid>().ToList();
            if (zeroSolids.Any())
            {
                for (int i = 0; i < zeroSolids.Count; i++)
                {
                    FaceArray test = zeroSolids[i].Faces;
                    PlanarFace face = zeroSolids[i].Faces.OfType<PlanarFace>().FirstOrDefault();
                    Solid solid = GeometryTools.GetExtendedSolidFromFace(face, 0, 0, 10 / 304.8, false);
                    switch (i)
                    {
                        case 0:
                            rebar2DSolid = solid; break;
                        default:
                            BooleanOperationsUtils.ExecuteBooleanOperationModifyingOriginalSolid(rebar2DSolid, solid, BooleanOperationsType.Union); break;
                    }
                }
            }

            return rebar2DSolid;
        }

        private Solid GetRebar2DSolidFromBBox(FamilyInstance rebar2D)
        {
            View view = rebar2D.Document.GetElement(rebar2D.OwnerViewId) as View;
            BoundingBoxXYZ bbox = rebar2D.get_BoundingBox(view);
            bbox.Max = bbox.Max + XYZ.BasisZ * (1 / 304.8);
            Solid rebar2DSolid = GeometryTools.CreateSolidFromBBox(bbox, bbox.Min);
            return rebar2DSolid;
        }
    }
}
