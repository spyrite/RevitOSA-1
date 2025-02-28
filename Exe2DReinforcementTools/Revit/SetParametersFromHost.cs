using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using RevitOSA.ExeScheduleTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace RevitOSA.ExeScheduleTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class SetParametersFromHost : IExternalCommand
    {
        private struct ViewRangeData(ViewPlan view, PlanViewRange viewRange)
        {
            public double TopZ = (view.Document.GetElement(viewRange.GetLevelId(PlanViewPlane.TopClipPlane)) as Level).Elevation + viewRange.GetOffset(PlanViewPlane.TopClipPlane);
            public double BotZ = (view.Document.GetElement(viewRange.GetLevelId(PlanViewPlane.BottomClipPlane)) as Level).Elevation + viewRange.GetOffset(PlanViewPlane.BottomClipPlane);
            public PlanViewRange Range;
            public ViewPlan View;
        }


        private static readonly Guid _structureTypeParameterGuid = new("4829d4fd-ba89-4559-a74b-96f0cf10ef0b");
        private static readonly List<string> _worksetNameParts = ["Опалубка", "ЖБК", "Лестниц"];


        private Options _geometryOptions;
        private double _tolerance;

        public static string Prefix;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);
            List<Workset> closedConcreteWorksets = new FilteredWorksetCollector(inputData.Doc).OfKind(WorksetKind.UserWorkset)
                                                        .ToList().FindAll(w => _worksetNameParts.Any(np => w.Name.Contains(np)) & !w.IsOpen);

            if (closedConcreteWorksets.Any())
            {
                message = "Для продолжения выполнения команды необходимо открыть следующие рабочие наборы: " + string.Join("; ", closedConcreteWorksets.Select(w => w.Name).ToList());
                return Result.Cancelled;
            }

            if (!inputData.SelectedElemIds.Any())
            {
                message = "Не выбрано ни одного экземляра специфицируемых семейств 2D армирования. Команада отменена";
                return Result.Cancelled;
            }
#if REVIT2019
            List<FamilyInstance> rebars2D = (from id in inputData.SelectedElemIds
                                             where inputData.Doc.GetElement(id).Category.Id.IntegerValue == (int)BuiltInCategory.OST_DetailComponents
                                             select inputData.Doc.GetElement(id) as FamilyInstance).ToList();
#else
            List<FamilyInstance> rebars2D = (from id in inputData.SelectedElemIds
                                            where inputData.Doc.GetElement(id).Category.BuiltInCategory == BuiltInCategory.OST_DetailComponents
                                            select inputData.Doc.GetElement(id) as FamilyInstance).ToList();
#endif

            if (rebars2D.Count == 0)
            {
                message = "Не выбрано ни одного экземляра специфицируемых семейств 2D армирования. Команада отменена";
                return Result.Cancelled;
            }

            _tolerance = 10 / 304.8;
            bool? result = new InputPrefixView().ShowDialog();
            if (result != true) return Result.Cancelled;

            using (Transaction tx = new(inputData.Doc, "RevitOSA: Наследование параметров хостов для 2D армирования"))
            {
                tx.Start();

                foreach (FamilyInstance rebar2D in rebars2D)
                {
                    try 
                    {
                        _geometryOptions = new()
                        {
                            View = rebar2D.Document.GetElement(rebar2D.OwnerViewId) as View,
                        };

                        _geometryOptions.View.EnableTemporaryViewPropertiesMode(_geometryOptions.View.Id);
                        _geometryOptions.View.DetailLevel = ViewDetailLevel.Fine;

                        
                        
                        //Получение солида для арматуры
                        //Solid catchSolid = GetRebar2DSolid(rebar2D) ?? GetRebar2DSolidFromBBox(rebar2D);

                        FamilyInstance targetRebar2D = rebar2D;
                        while (targetRebar2D.SuperComponent != null)
                        {
                            targetRebar2D = targetRebar2D.SuperComponent as FamilyInstance;
                        }

                        Solid catchSolid = GetRebar2DSolidFromBBox(targetRebar2D);

                        // Обнаружение хоста путём пересечения солидов
                        ElementFilter filter = new ElementIntersectsSolidFilter(catchSolid);
                        List<Element> hosts = new FilteredElementCollector(inputData.Doc, rebar2D.OwnerViewId).WherePasses(filter).ToElements().ToList();

                        List<Solid> hostSolids = hosts.Select(h => h.get_Geometry(_geometryOptions).ToList().Find(geom => geom is Solid && (geom as Solid).Volume > 0)).Cast<Solid>().ToList();

                        _geometryOptions.View.EnableTemporaryViewPropertiesMode(ElementId.InvalidElementId);

                        List<Solid> intersectedSolids = hostSolids.Select(hs => BooleanOperationsUtils.ExecuteBooleanOperation(hs, catchSolid, BooleanOperationsType.Intersect)).ToList();

                        Element host = hosts[intersectedSolids.IndexOf(intersectedSolids.Find(s => s.Volume == intersectedSolids.Select(s => s.Volume).Max()))];

                        //Заполнение параметра элемента 2D информацией с хоста
                        if (host != null)
                        {
                            switch (host.GetType().Name)
                            {
                                case "Wall":
                                    string thickness = Math.Round((host as Wall).Width * 304.8, 0).ToString();
                                    rebar2D.get_Parameter(_structureTypeParameterGuid).Set(Prefix + " " + thickness);
                                    break;
                                case "Floor":
                                    thickness = Math.Round(host.get_Parameter(BuiltInParameter.FLOOR_ATTR_THICKNESS_PARAM).AsDouble() * 304.8, 0).ToString();
                                    rebar2D.get_Parameter(_structureTypeParameterGuid).Set(Prefix + " " + thickness);
                                    break;
                            }
                        }

                        //Контроль построения "солида-отлавливателя"
                        TempGraphicTools.CreateDirectShapeFromSolid(inputData.Doc, catchSolid);

                        
                    }
                    catch
                    {
                        _geometryOptions.View.EnableTemporaryViewPropertiesMode(ElementId.InvalidElementId);
                        elements.Insert(rebar2D);
                    }
                }

                tx.Commit();
            }
            
            if (elements.Size > 0)
            {
                message = "Не удалось обработать следующие элементы: ";
                
                return Result.Succeeded;
            }

            return Result.Succeeded;
        }

        private Solid GetRebar2DSolid(FamilyInstance rebar2D)
        {
            Solid rebar2DSolid = null;
            
            List<GeometryObject> geometry = [.. rebar2D.get_Geometry(_geometryOptions)];
            List<GeometryObject> geomInst = [.. (geometry.Find(geom => geom is GeometryInstance) as GeometryInstance).GetInstanceGeometry()];
            List<Solid> zeroSolids = geomInst.FindAll(geom => geom is Solid && (geom as Solid).Faces.Size > 0).Cast<Solid>().ToList();
            if (zeroSolids.Any())
            {
                for (int i = 0; i < zeroSolids.Count; i++)
                {
                    FaceArray test = zeroSolids[i].Faces;
                    PlanarFace face = zeroSolids[i].Faces.OfType<PlanarFace>().FirstOrDefault();
                    Solid solid = GeometryTools.GetExtendedSolidFromFace(face, 0, 0, GetViewDepth(_geometryOptions.View), _geometryOptions.View.ViewDirection.Z > 0);
                    if (rebar2DSolid == null) rebar2DSolid = solid;
                    else
                    {
                        try
                        {
                            BooleanOperationsUtils.ExecuteBooleanOperationModifyingOriginalSolid(rebar2DSolid, solid, BooleanOperationsType.Union); break;
                        }
                        catch { }
                    }
                }
                
            }

            return rebar2DSolid;
        }

        private Solid GetRebar2DSolidFromBBox(FamilyInstance rebar2D)
        {
            BoundingBoxXYZ bbox = rebar2D.get_BoundingBox(_geometryOptions.View);
            GeometryCache.Directions viewDirs = new()
            {
                X = _geometryOptions.View.RightDirection,
                Y = _geometryOptions.View.UpDirection,
                Z = _geometryOptions.View.ViewDirection
            };

            if (_geometryOptions.View is ViewPlan)
            {
                ViewRangeData viewRangeData = new(_geometryOptions.View as ViewPlan, (_geometryOptions.View as ViewPlan).GetViewRange());
                bbox.Min = new XYZ(bbox.Min.X, bbox.Min.Y, viewRangeData.BotZ - _tolerance);
                bbox.Max = new XYZ(bbox.Max.X, bbox.Max.Y, viewRangeData.TopZ + _tolerance);
            }
            else
            {
                CropBoxCache viewCropBoxCache = new CropBoxCache(_geometryOptions.View.CropBox, viewDirs);
                viewCropBoxCache.Planes.Front.Project(bbox.Min, out _, out double dstFront);
                viewCropBoxCache.Planes.Rear.Project(bbox.Max, out _, out double dstRear);
                bbox.Min = bbox.Min + _geometryOptions.View.ViewDirection * (dstFront + _tolerance);
                bbox.Max = bbox.Max - _geometryOptions.View.ViewDirection * (dstRear + _tolerance);
            }
            
            Solid rebar2DSolid = GeometryTools.CreateSolidFromBBox(bbox, bbox.Min);
            return rebar2DSolid;
        }


        private double GetViewDepth(View view)
        {
            switch(view.GetType().Name)
            {
                case "ViewPlan":
                    ViewRangeData viewRangeData = new(view as ViewPlan, (view as ViewPlan).GetViewRange());
                    return viewRangeData.TopZ - viewRangeData.BotZ;
                case "ViewSection":
                    return view.get_Parameter(BuiltInParameter.VIEWER_BOUND_OFFSET_FAR).AsDouble();
            }
            return 1/304.8;
        }
    }
}
