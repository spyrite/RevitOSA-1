using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;
using System.Drawing.Text;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using ConnectionSettings = RevitOSA.ExeSteelTools.Properties.PrimaryBeamSecondaryBeamConnetion;

using static RevitOSA.ExeSteelTools.Resources.PrimaryBeamSecondaryBeamConnection;
using Autodesk.Revit.DB.ExtensibleStorage;

namespace RevitOSA.ExeSteelTools
{
    [Transaction (TransactionMode.Manual)]
    public class СreatePrimaryBeamSecondaryBeamConnection : IExternalCommand
    {
        private ElementId _connectionFamilyId;
        private FamilySymbol _connectionFamilySym;
        private List<ConnectionCreationData> _connectionCreationDatas;
        private GeometryBeamCache _primaryGeometryBeamCache;

        private struct ConnectionCreationData
        {
            public GeometryBeamCache PrimaryBeamGeomCache;
            public GeometryBeamCache SecondaryBeamLeftGeomCache;
            public GeometryBeamCache SecondaryBeamRightGeomCache;
            public GeometryColumnCache ColumnGeomCache;
            public XYZ InsertPoint;
            public Level Lvl;
        }


        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            _connectionFamilyId = (from fam in new FilteredElementCollector(inputData.Doc).OfClass(typeof(Family)).Cast<Family>()
                                    where fam.Name == ConnectionSettings.Default.familyConnetionsName
                                    select fam.Id).FirstOrDefault();
            if (_connectionFamilyId == null)
            {
                message = "Не найдено семейство узлов - команда отменена";
                return Result.Failed;
            }
            
            _connectionFamilySym = (from id in (inputData.Doc.GetElement(_connectionFamilyId) as Family).GetFamilySymbolIds()
                                    where inputData.Doc.GetElement(id).Name == ConnectionSettings.Default.familySymbolConnetionsName
                                    select inputData.Doc.GetElement(id) as FamilySymbol).FirstOrDefault();

            if (_connectionFamilySym == null)
            {
                message = "Не найден тип семейства узлов - команда отменена";
                return Result.Failed;
            }

            List<FamilyInstance> beams = (from id in inputData.SelectedElemIds
                                            where StructureElementFilters.Beams.PassesFilter(inputData.Doc.GetElement(id))
                                            select inputData.Doc.GetElement(id) as FamilyInstance).ToList();
            if ( beams.Count == 0 )
            {
                message = "Не выбрано ни одной балки - команда отменена";
                return Result.Failed;
            }

            List<FamilyInstance> primaryBeams = (from beam in beams
                                                where beam.get_Parameter(BuiltInParameter.INSTANCE_STRUCT_USAGE_PARAM) != null
                                                && beam.get_Parameter(BuiltInParameter.INSTANCE_STRUCT_USAGE_PARAM).AsInteger() == 3
                                                select beam).ToList();
            if ( primaryBeams.Count == 0 )
            {
                message = "Выбранные балки не ялвяются 'главными' - команда отменена. Проверьте значение параметра 'Использование в конструкции'";
                return Result.Failed;
            }

            _connectionCreationDatas = new List<ConnectionCreationData>();
            foreach (FamilyInstance primaryBeam in primaryBeams)
            {
                _primaryGeometryBeamCache = new GeometryBeamCache(primaryBeam);
                _primaryGeometryBeamCache.GetSolidData();

                Solid catchSolid = GetCatchSolid(primaryBeam, 20 / 304.8);
                if (catchSolid != null)
                {
                    ElementFilter filter = new LogicalAndFilter(StructureElementFilters.Beams, new ElementIntersectsSolidFilter(catchSolid));
                    List<GeometryBeamCache> secondaryBeamGeomCaches = (from beam in new FilteredElementCollector(inputData.Doc).WherePasses(filter).Cast<FamilyInstance>()
                                                                       where beam.get_Parameter(BuiltInParameter.INSTANCE_STRUCT_USAGE_PARAM).AsInteger() == 4
                                                                       select new GeometryBeamCache(beam)).ToList();

                    filter = new LogicalAndFilter(StructureElementFilters.Columns, new ElementIntersectsSolidFilter(catchSolid));
                    List<GeometryColumnCache> columnGeomCaches = (from column in new FilteredElementCollector(inputData.Doc).WherePasses(filter).Cast<FamilyInstance>()
                                                                  select new GeometryColumnCache(column)).ToList();

                    List<XYZ> intersectionPointsStart = (from geomCache in secondaryBeamGeomCaches
                                                          where catchSolid.IntersectWithCurve(Line.CreateBound(geomCache.Origins.CenterStartMiddle, geomCache.Origins.CenterMiddleMiddle), null).Any()
                                                          select geomCache.Origins.CenterStartMiddle).ToList();

                    List<XYZ> intersectionPointsEnd = (from geomCache in secondaryBeamGeomCaches
                                                       where catchSolid.IntersectWithCurve(Line.CreateBound(geomCache.Origins.CenterEndMiddle, geomCache.Origins.CenterMiddleMiddle), null).Any()
                                                       select geomCache.Origins.CenterEndMiddle).ToList();

                    List<XYZ> insertPoints = [.. intersectionPointsStart, .. intersectionPointsEnd];
                    insertPoints = insertPoints.Distinct(new Sorting.XYZEqualityComparer()).ToList();

                    
                    foreach (XYZ point in insertPoints)
                    {
                        ConnectionCreationData data = new ConnectionCreationData
                        {
                            PrimaryBeamGeomCache = _primaryGeometryBeamCache,
                            InsertPoint = point,
                            Lvl = inputData.Doc.GetElement(_primaryGeometryBeamCache.LvlIds.Base) as Level
                        };
                        catchSolid = GetCatchSolid(point, _primaryGeometryBeamCache.UnboundFaces.Bottom.First(), _primaryGeometryBeamCache.Dims.B + 50 / 304.8, 
                                                    _primaryGeometryBeamCache.Dims.B + 50 / 304.8, 20 / 304.8);
                        data.ColumnGeomCache = (from geomCache in columnGeomCaches
                                                where new ElementIntersectsSolidFilter(catchSolid).PassesFilter(geomCache.Elem)
                                                select geomCache).FirstOrDefault();

                        catchSolid = GetCatchSolid(point, _primaryGeometryBeamCache.UnboundFaces.Rear.First(), _primaryGeometryBeamCache.Dims.H,
                                                    _primaryGeometryBeamCache.Dims.H, 20 / 304.8);
                        data.SecondaryBeamLeftGeomCache = (from geomCache in secondaryBeamGeomCaches
                                                            where new ElementIntersectsSolidFilter(catchSolid).PassesFilter(geomCache.Elem)
                                                            select geomCache).FirstOrDefault();

                        catchSolid = GetCatchSolid(point, _primaryGeometryBeamCache.UnboundFaces.Front.First(), _primaryGeometryBeamCache.Dims.H,
                                                    _primaryGeometryBeamCache.Dims.H, 20 / 304.8);
                        data.SecondaryBeamRightGeomCache = (from geomCache in secondaryBeamGeomCaches
                                                            where new ElementIntersectsSolidFilter(catchSolid).PassesFilter(geomCache.Elem)
                                                            select geomCache).FirstOrDefault();
                        _connectionCreationDatas.Add(data);
                    }
                }
            }

            using (Transaction tx = new Transaction(inputData.Doc, "RevitOSA: Расстановка узлов сопряжения балка-балка"))
            {
                tx.Start();

                foreach (ConnectionCreationData data in _connectionCreationDatas)
                {
                    {
                        double primBeamZ = data.PrimaryBeamGeomCache.Origins.CenterMiddleMiddle.Z;
                        double secBeamZ = 0;
                        if (data.SecondaryBeamLeftGeomCache != null) secBeamZ = data.SecondaryBeamLeftGeomCache.Origins.CenterMiddleMiddle.Z;
                        else if (data.SecondaryBeamRightGeomCache != null) secBeamZ = data.SecondaryBeamRightGeomCache.Origins.CenterMiddleMiddle.Z;

                        Transform transform = Transform.CreateTranslation(-XYZ.BasisZ * (data.Lvl.Elevation + secBeamZ - primBeamZ));
                        FamilyInstance connection = inputData.Doc.Create.NewFamilyInstance(transform.OfPoint(data.InsertPoint), _connectionFamilySym, data.Lvl, StructuralType.NonStructural);
                        double angle = connection.GetTotalTransform().BasisY.AngleOnPlaneTo(data.PrimaryBeamGeomCache.Dirs.X, XYZ.BasisZ);
                        ElementTransformUtils.RotateElement(inputData.Doc, connection.Id, Line.CreateBound(data.InsertPoint, data.InsertPoint + XYZ.BasisZ), angle);

                        SetOnOffParameters(connection, data);
                        SetConnectionCrossSectionParameters(connection, data);
                        SetConnectionElementParameters(connection, data);
                    }
                }

                tx.Commit();
            }


            return Result.Succeeded;
        }

        private Solid GetCatchSolid (FamilyInstance beam, double dst)
        {
            Solid solid1 = GeometryTools.GetExtendedSolidFromFace(_primaryGeometryBeamCache.Faces.Front.First(), 0, 0, 20 / 304.8, false);
            Solid solid2 = GeometryTools.GetExtendedSolidFromFace(_primaryGeometryBeamCache.Faces.Rear.First(), 0, 0, 20 / 304.8, false);
            Solid solid3 = GeometryTools.GetExtendedSolidFromFace(_primaryGeometryBeamCache.Faces.Bottom.First(), 0, 0, 20 / 304.8, false);
            Solid catchSolid = BooleanOperationsUtils.ExecuteBooleanOperation(solid1, solid2, BooleanOperationsType.Union);
            BooleanOperationsUtils.ExecuteBooleanOperationModifyingOriginalSolid(catchSolid, solid3, BooleanOperationsType.Union);
            return catchSolid;
        }
        private Solid GetCatchSolid(XYZ origin, Plane plane, double b, double h, double dst)
        {
            plane.Project(origin, out UV uv, out _);
            List<XYZ> points = new List<XYZ>
            {
                plane.Origin + plane.XVec*uv.U + plane.YVec*uv.V - plane.XVec*b/2 - plane.YVec*h/2,
                plane.Origin + plane.XVec*uv.U + plane.YVec*uv.V - plane.XVec*b/2 + plane.YVec*h/2,
                plane.Origin + plane.XVec*uv.U + plane.YVec*uv.V + plane.XVec*b/2 + plane.YVec*h/2,
                plane.Origin + plane.XVec*uv.U + plane.YVec*uv.V + plane.XVec*b/2 - plane.YVec*h/2
            };

            List<Line> lines = new List<Line>
            {
                Line.CreateBound(points[0],points[1]),
                Line.CreateBound(points[1],points[2]),
                Line.CreateBound(points[2],points[3]),
                Line.CreateBound(points[3],points[0])
            };

            CurveLoop loop = new CurveLoop();
            foreach (Line line in lines) loop.Append(line);
            Solid catchSolid = GeometryCreationUtilities.CreateExtrusionGeometry(new List<CurveLoop> { loop }, plane.Normal, dst);
            return catchSolid;
        }

        private void SetOnOffParameters(FamilyInstance connection, ConnectionCreationData data)
        {
            List<Parameter> pars = connection.GetParameters(basePlate_OnOff).ToList();
            if (pars.Any() && data.ColumnGeomCache != null) pars[0].Set(1); else pars[0].Set(0);

            pars = connection.GetParameters(plates_Left_OnOff).ToList();
            if (pars.Any() && data.SecondaryBeamLeftGeomCache != null) pars[0].Set(1); else pars[0].Set(0);

            pars = connection.GetParameters(plates_Right_OnOff).ToList();
            if (pars.Any() && data.SecondaryBeamRightGeomCache != null) pars[0].Set(1); else pars[0].Set(0);
        }
        private void SetConnectionCrossSectionParameters(FamilyInstance connection, ConnectionCreationData data)
        {
            Dictionary<string, GeometryFamilyInstanceCache> beamDict = new Dictionary<string, GeometryFamilyInstanceCache>
            {
                { primaryBeam_crossSection, data.PrimaryBeamGeomCache },
                { secondaryBeam_Left_crossSection, data.SecondaryBeamLeftGeomCache },
                { secondaryBeam_Right_crossSection, data.SecondaryBeamRightGeomCache },
                { column_crossSection, data.ColumnGeomCache}
            };

            foreach (KeyValuePair<string, GeometryFamilyInstanceCache> entity in beamDict)
            {
                if (entity.Value != null)
                {
                    FamilyInstance section = entity.Value.Elem as FamilyInstance;
                    bool condition1 = connection.GetParameters(entity.Key).Any();
                    bool condition2 = section.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_PIPESTANDARD_WALLNOMINALTHICKNESS) != null;

                    if (condition1 && condition2)
                    {
                        string thickness = Math.Round(section.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_PIPESTANDARD_WALLNOMINALTHICKNESS).AsDouble() * 304.8).ToString();
                        string crossSection;
                        if (entity.Value is GeometryColumnCache)
                            crossSection = Math.Round(entity.Value.Dims.L * 304.8).ToString() + "x" + Math.Round(entity.Value.Dims.T * 304.8).ToString() + "x" + thickness;
                        else
                            crossSection = Math.Round(entity.Value.Dims.H * 304.8).ToString() + "x" + Math.Round(entity.Value.Dims.B * 304.8).ToString() + "x" + thickness;
                        connection.GetParameters(entity.Key)[0].Set(crossSection);
                    }
                }
            }
        }
        private void SetConnectionElementParameters(FamilyInstance connection, ConnectionCreationData data)
        {
            if (connection.GetParameters(plates_Left_alignH).Any() && data.SecondaryBeamLeftGeomCache != null) 
                connection.GetParameters(plates_Left_alignH)[0].Set(data.SecondaryBeamLeftGeomCache.Origins.CenterMiddleMiddle.Z - data.PrimaryBeamGeomCache.Origins.CenterMiddleBottom.Z);
            if (connection.GetParameters(plates_Right_alignH).Any() && data.SecondaryBeamRightGeomCache != null) 
                connection.GetParameters(plates_Right_alignH)[0].Set(data.SecondaryBeamRightGeomCache.Origins.CenterMiddleMiddle.Z - data.PrimaryBeamGeomCache.Origins.CenterMiddleBottom.Z);

            if (connection.GetParameters(basePlate_L_ExtraL).Any()) connection.GetParameters(basePlate_L_ExtraL)[0].Set(ConnectionSettings.Default.basePlate_L_ExtraL / 304.8);
            if (connection.GetParameters(basePlate_L_ExtraR).Any()) connection.GetParameters(basePlate_L_ExtraR)[0].Set(ConnectionSettings.Default.basePlate_L_ExtraR / 304.8);
            if (connection.GetParameters(basePlate_t).Any()) connection.GetParameters(basePlate_t)[0].Set(ConnectionSettings.Default.basePlate_t / 304.8);
            if (connection.GetParameters(plates_Left_Lw).Any()) connection.GetParameters(plates_Left_Lw)[0].Set(ConnectionSettings.Default.plates_Left_Lw / 304.8);
            if (connection.GetParameters(plates_Left_t).Any()) connection.GetParameters(plates_Left_t)[0].Set(ConnectionSettings.Default.plates_Left_t / 304.8);
            if (connection.GetParameters(plates_Right_Lw).Any()) connection.GetParameters(plates_Right_Lw)[0].Set(ConnectionSettings.Default.plates_Right_Lw / 304.8);
            if (connection.GetParameters(plates_Right_t).Any()) connection.GetParameters(plates_Right_t)[0].Set(ConnectionSettings.Default.plates_Right_t / 304.8);
            if (connection.GetParameters(weld_Offset).Any()) connection.GetParameters(weld_Offset)[0].Set(ConnectionSettings.Default.weld_Offset / 304.8);
        }
    }
}
