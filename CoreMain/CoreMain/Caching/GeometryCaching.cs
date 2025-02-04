using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using System;
using System.Collections.Generic;
using System.Linq;

using ReinfSettings = RevitOSA.CoreSettings.Properties.Reinforcement;
using Line = Autodesk.Revit.DB.Line;
using Outline = Autodesk.Revit.DB.Outline;
using Transform = Autodesk.Revit.DB.Transform;

#if COMPANY_FP
using static RevitOSA.CoreSettings.ResourcesFP.RevitParameters;

#else
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;

#endif

using RevitOSA.CoreMain.FB;
using RevitOSA.CoreMain.Assistants;

namespace RevitOSA.CoreMain.Caching
{
    public enum Side
    {
        Bottom,
        Top
    }
    public enum WallRegionType
    {
        Column,
        Wall
    }

    public struct Attachment
    {
        public PlanarFace Face { get; set; }
        public double FaceH { get; set; }
        public Element Concrete { get; set; }
        public PartitionCache PCache { get; set; }
        public XYZ Origin { get; set; }
        public List<XYZ> LintelOrigins { get; set; }
    }

    public class GeometryCache
    {
        //Поля
        private protected static Document doc;
        private protected static ElementFilter openingFilter = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)),
            new LogicalOrFilter(new ElementCategoryFilter(BuiltInCategory.OST_Windows), new ElementCategoryFilter(BuiltInCategory.OST_Doors)));
        private protected List<object> preCalculations;

        //Свойства
        public Element Elem { get; set; }
        public LevelIds LvlIds { get; set; }
        public Directions Dirs { get; set; }
        public Solid Solid { get; set; }
        public ElemFaces Faces { get; set; }
        public UnboundElemFaces UnboundFaces { get; set; }
        public ControlDimensions Dims { get; set; }
        public ControlPoints Origins { get; set; }
        public ControlLines Lines { get; set; }
        public BasePoint BasePoint { get; set; }
        public Outline Outline { get; set; }

        // Конструкторы
        public GeometryCache() { }
        public GeometryCache(Element elem)
        {
            doc = elem.Document;
#if R2024 || R2025
            BasePoint = BasePoint.GetProjectBasePoint(doc);
#else
            BasePoint = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_ProjectBasePoint).FirstElement() as BasePoint;
#endif
            Elem = elem;
        }

        // Методы
        public virtual void GetSolidData()
        {
            Solid = GeometryTools.GetSolid(Elem, false);
            GetPrimaryFacesData();
        }
        public virtual void GetSolidData(Document targetDoc)
        {
            Solid = GeometryTools.GetSolidInTargetDoc(Elem, targetDoc);
            GetPrimaryFacesData();
        }
        public List<FamilyInstance> GetOpenings()
        {
            List<FamilyInstance> openings = new List<FamilyInstance>();
            foreach (ElementId id in Elem.GetDependentElements(openingFilter)) openings.Add(doc.GetElement(id) as FamilyInstance);
            return openings;
        }

        private protected void GetPrimaryFacesData()
        {
            List<PlanarFace> planarFaces = new List<PlanarFace>();
            foreach (Face face in Solid.Faces) { if (face is PlanarFace) planarFaces.Add(face as PlanarFace); };
            Faces = new ElemFaces() { All = new List<PlanarFace>() };
            foreach (Face face in Solid.Faces) { if (face is PlanarFace) Faces.All.Add(face as PlanarFace); };

            UnboundFaces = new UnboundElemFaces()
            { All = (from face in Faces.All select Plane.CreateByNormalAndOrigin(face.FaceNormal, face.Origin)).ToList() };
        }

        private protected void GetExtendedFacesData()
        {
            Faces.Top = Faces.All.FindAll(face => face.FaceNormal.IsAlmostEqualTo(Dirs.Z));
            Faces.Bottom = Faces.All.FindAll(face => face.FaceNormal.IsAlmostEqualTo(-Dirs.Z));
            Faces.Left = Faces.All.FindAll(face => face.FaceNormal.IsAlmostEqualTo(-Dirs.X));
            Faces.Right = Faces.All.FindAll(face => face.FaceNormal.IsAlmostEqualTo(Dirs.X));
            Faces.SideShort = Faces.All.FindAll(face => face.FaceNormal.IsAlmostEqualTo(Dirs.X) | face.FaceNormal.IsAlmostEqualTo(-Dirs.X));
            Faces.SideLong = Faces.All.FindAll(face => face.FaceNormal.IsAlmostEqualTo(Dirs.Y) | face.FaceNormal.IsAlmostEqualTo(-Dirs.Y));
            Faces.Sides = Faces.All.FindAll(face => !face.FaceNormal.IsAlmostEqualTo(Dirs.Z) & !face.FaceNormal.IsAlmostEqualTo(-Dirs.Z));
            Faces.FrontContour = Faces.All.FindAll(face => !face.FaceNormal.IsAlmostEqualTo(Dirs.Y) & !face.FaceNormal.IsAlmostEqualTo(-Dirs.Y));
            Faces.Front = Faces.All.FindAll(face => face.FaceNormal.IsAlmostEqualTo(-Dirs.Y));
            Faces.Rear = Faces.All.FindAll(face => face.FaceNormal.IsAlmostEqualTo(Dirs.Y));

            UnboundFaces.Top = (from face in Faces.Top select Plane.CreateByNormalAndOrigin(face.FaceNormal, face.Origin)).ToList();
            UnboundFaces.Bottom = (from face in Faces.Bottom select Plane.CreateByNormalAndOrigin(face.FaceNormal, face.Origin)).ToList();
            UnboundFaces.Left = (from face in Faces.Left select Plane.CreateByNormalAndOrigin(face.FaceNormal, face.Origin)).ToList();
            UnboundFaces.Right = (from face in Faces.Right select Plane.CreateByNormalAndOrigin(face.FaceNormal, face.Origin)).ToList();
            UnboundFaces.SideShort = (from face in Faces.SideShort select Plane.CreateByNormalAndOrigin(face.FaceNormal, face.Origin)).ToList();
            UnboundFaces.SideLong = (from face in Faces.SideLong select Plane.CreateByNormalAndOrigin(face.FaceNormal, face.Origin)).ToList();
            UnboundFaces.Sides = (from face in Faces.Sides select Plane.CreateByNormalAndOrigin(face.FaceNormal, face.Origin)).ToList();
            UnboundFaces.FrontContour = (from face in Faces.FrontContour select Plane.CreateByNormalAndOrigin(face.FaceNormal, face.Origin)).ToList();
            UnboundFaces.Front = (from face in Faces.Front select Plane.CreateByNormalAndOrigin(face.FaceNormal, face.Origin)).ToList();
            UnboundFaces.Rear = (from face in Faces.Rear select Plane.CreateByNormalAndOrigin(face.FaceNormal, face.Origin)).ToList();
        }


        // Структуры и подклассы
        public struct Directions
        {
            public XYZ X { get; set; }
            public XYZ Y { get; set; }
            public XYZ Z { get; set; }
        }
        public class ElemFaces
        {
            public List<PlanarFace> Top { get; set; }
            public List<PlanarFace> Bottom { get; set; }
            public List<PlanarFace> Left { get; set; }
            public List<PlanarFace> Right { get; set; }
            public List<PlanarFace> SideShort { get; set; }
            public List<PlanarFace> SideLong { get; set; }
            public List<PlanarFace> Sides { get; set; }
            public List<PlanarFace> All { get; set; }
            public List<PlanarFace> FrontContour { get; set; }
            public List<PlanarFace> Front { get; set; }
            public List<PlanarFace> Rear { get; set; }
        }
        public class UnboundElemFaces
        {
            public List<Plane> Top { get; set; }
            public List<Plane> Bottom { get; set; }
            public List<Plane> Left { get; set; }
            public List<Plane> Right { get; set; }
            public List<Plane> SideShort { get; set; }
            public List<Plane> SideLong { get; set; }
            public List<Plane> Sides { get; set; }
            public Plane Center { get; set; }
            public List<Plane> All { get; set; }
            public List<Plane> FrontContour { get; set; }
            public List<Plane> Front { get; set; }
            public List<Plane> Rear { get; set; }
        }
        public struct ControlDimensions
        {
            public double L { get; set; }
            public double L1 { get; set; }
            public double L2 { get; set; }
            public double T { get; set; }
            public double H { get; set; }
            public double B { get; set; }
            public double OffsetBot { get; set; }
            public double OffsetTop { get; set; }
            public double OffsetY { get; set; }
            public double OffsetZ { get; set; }
            public double ZBot { get; set; }
            public double ZTop { get; set; }
        }
        public class ControlPoints
        {
            public XYZ CenterStartBottom { get; set; }
            public XYZ CenterMiddleBottom { get; set; }
            public XYZ CenterEndBottom { get; set; }
            public XYZ CenterStartMiddle { get; set; }
            public XYZ CenterMiddleMiddle { get; set; }
            public XYZ CenterEndMiddle { get; set; }
            public XYZ CenterStartTop { get; set; }
            public XYZ CenterMiddleTop { get; set; }
            public XYZ CenterEndTop { get; set; }
        }
        public class ControlLines
        {
            public Curve CenterBot { get; set; }
            public Curve CenterTop { get; set; }
        }
        public class LevelIds
        {
            public ElementId Bot { get; set; }
            public ElementId Top { get; set; }
            public ElementId Base { get; set; }
        }
    }
    public class GeometryFamilyInstanceCache : GeometryCache
    {
        // Поля
        private Plane plane;

        // Конструкторы
        public GeometryFamilyInstanceCache(Element elem) : base(elem) { }
        public GeometryFamilyInstanceCache(FamilyInstance inst) : base(inst)
        {
            preCalculations = new List<object>
            {
                inst.GetTransform().BasisX,
                inst.GetTransform().BasisY,
            };
            if (inst.Location is LocationPoint) preCalculations.Add((inst.Location as LocationPoint).Point - BasePoint.Position);

            else preCalculations.Add(inst.GetTransform().Origin - BasePoint.Position);
            if (inst.get_Parameter(BuiltInParameter.INSTANCE_SILL_HEIGHT_PARAM) != null)
                preCalculations.Add(inst.get_Parameter(BuiltInParameter.INSTANCE_SILL_HEIGHT_PARAM).AsDouble());
            else preCalculations.Add(0);


            Dirs = new Directions
            {
                X = preCalculations[0] as XYZ,
                Y = preCalculations[1] as XYZ,
                Z = (preCalculations[0] as XYZ).CrossProduct(preCalculations[1] as XYZ)
            };
            List<double> HB = new List<double>();
            /*List<Parameter> parsHB = GetHBParameters(inst);
            if (parsHB.First() != null && parsHB.Last() != null)
            {
                HB.Add(parsHB.First().AsDouble());
                HB.Add(parsHB.Last().AsDouble());
            }
            else
            {
                BoundingBoxXYZ bbox = inst.get_BoundingBox(null);
                HB.Add(bbox.Max.Z - bbox.Min.Z);
                HB.Add(bbox.Max.Y - bbox.Min.Y);
            }*/

            BoundingBoxXYZ bbox = inst.get_BoundingBox(null);
            HB.Add(bbox.Max.Z - bbox.Min.Z);
            HB.Add(bbox.Max.Y - bbox.Min.Y);
            HB.Add(bbox.Max.X - bbox.Min.X);

            Dims = new ControlDimensions
            {
                H = HB[0],
                B = HB[1],
                L = HB[2],
                ZBot = (preCalculations[2] as XYZ).Z,
                ZTop = (preCalculations[2] as XYZ).Z + HB.First(),
                OffsetBot = (double)preCalculations[3],
                OffsetTop = (double)preCalculations[3] + HB.First()
            };

            Origins = new ControlPoints
            {
                CenterStartBottom = (preCalculations[2] as XYZ) - Dirs.X * Dims.L / 2,
                CenterMiddleBottom = preCalculations[2] as XYZ,
                CenterEndBottom = (preCalculations[2] as XYZ) + Dirs.X * Dims.L / 2,
                CenterMiddleMiddle = (preCalculations[2] as XYZ) + Dirs.Z * Dims.H / 2,
                CenterStartTop = (preCalculations[2] as XYZ) - Dirs.X * Dims.L / 2 + Dirs.Z * Dims.H,
                CenterMiddleTop = (preCalculations[2] as XYZ) + Dirs.Z * Dims.H,
                CenterEndTop = (preCalculations[2] as XYZ) + Dirs.X * Dims.L / 2 + Dirs.Z * Dims.H,
            };
        }

        // Методы
        public override void GetSolidData()
        {
            base.GetSolidData();
            GetExtendedFacesData();
        }
        public void GetWallVoidSolid(WallCache wallCache)
        {
            //Построение твёрдого тела для отверстия на основе невидимых линий
            Options opt = new Options();
            opt.IncludeNonVisibleObjects = true;
            List<GeometryObject> geometry = Elem.get_Geometry(opt).ToList();
            List<GeometryObject> geomInst = (geometry.Find(geom => geom is GeometryInstance) as GeometryInstance).GetInstanceGeometry().ToList();
            List<Line> lines = (from geom in geomInst
                                where geom is Line
                                select geom as Line).ToList();

            //Выборка невидимых линий, лежащих на одной из фронтальных граней стены
            List<Line> contourLines = new List<Line>();
            
            if (wallCache.Geom.Solid == null) wallCache.Geom.GetSolidData();
            plane = wallCache.Geom.UnboundFaces.SideLong.First();
            foreach (Line line in lines)
            {
                plane.Project(line.Evaluate(0.5, true), out UV uv, out double dst);
                if (Math.Round(dst * 304.8) == 0) contourLines.Add(line);
            }

            //Построение контура выдавливания твёрдого тела по точкам
            /*List<XYZ> contourPoints = (from line in contourLines
                                       select line.GetEndPoint(0)).ToList();
            foreach (Line line in contourLines)
            {
                XYZ p1 = line.GetEndPoint(1);
                bool next = false;
                foreach (XYZ point in contourPoints) 
                    if (point.IsAlmostEqualTo(p1)) { next = true; break; }
                if (next) continue;
                else { contourPoints.Add(p1); break; }
            }
            startPoint = new XYZ(contourPoints.Sum(p => p.X)/contourPoints.Count, 
                                 contourPoints.Sum(p => p.Y) / contourPoints.Count, 
                                 contourPoints.Sum(p => p.Z) / contourPoints.Count);

            contourPoints = contourPoints.OrderBy(AngleBetweenContourPoints).ToList();*/
            List<XYZ> contourPoints = GeometryTools.GetOrderedVerticesFromLineSet(contourLines);

            CurveLoop cl = new CurveLoop();
            for (int i = 0; i < contourPoints.Count - 1; i++) cl.Append(Line.CreateBound(contourPoints[i], contourPoints[i + 1]));
            cl.Append(Line.CreateBound(contourPoints.Last(), contourPoints.First()));

            //Создание твёрдого тела и сбор данных по граням
            Solid = GeometryCreationUtilities.CreateExtrusionGeometry(new List<CurveLoop> { cl }, -plane.Normal, wallCache.Geom.Dims.T);
            GetPrimaryFacesData();
            GetExtendedFacesData();
        }


        private protected List<Parameter> GetHBParameters(FamilyInstance inst)
        {
            List<Parameter> pars = new List<Parameter>();

            Parameter parH = null;
            if (inst.get_Parameter(new Guid(p_Dims_Height)) != null && inst.get_Parameter(new Guid(p_Dims_Height)).HasValue) parH = inst.get_Parameter(new Guid(p_Dims_Height));
            else if (inst.get_Parameter(BuiltInParameter.GENERIC_HEIGHT) != null && inst.get_Parameter(BuiltInParameter.GENERIC_HEIGHT).HasValue) parH = inst.get_Parameter(BuiltInParameter.GENERIC_HEIGHT);
            else if (inst.Symbol.get_Parameter(new Guid(p_Dims_Height)) != null && inst.Symbol.get_Parameter(new Guid(p_Dims_Height)).HasValue) parH = inst.Symbol.get_Parameter(new Guid(p_Dims_Height));
            else if (inst.Symbol.GetParameters("Высота двери").Count > 0) parH = inst.Symbol.GetParameters("Высота двери").First();
            else if (inst.Symbol.GetParameters("Высота балки").Count > 0) parH = inst.Symbol.GetParameters("Высота балки").First();
            else if (inst.Symbol.get_Parameter(BuiltInParameter.GENERIC_HEIGHT) != null) parH = inst.Symbol.get_Parameter(BuiltInParameter.GENERIC_HEIGHT);
            else if (inst.Symbol.get_Parameter(BuiltInParameter.FAMILY_ROUGH_HEIGHT_PARAM) != null) parH = inst.Symbol.get_Parameter(BuiltInParameter.FAMILY_ROUGH_HEIGHT_PARAM);
            else if (inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_HEIGHT) != null) parH = inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_HEIGHT);
            else if (ElementParametersAssistant.IsParameterExistAndHasValue(inst.Symbol, "H")) parH = inst.Symbol.GetParameters("H").First();
            else if (ElementParametersAssistant.IsParameterExistAndHasValue(inst.Symbol, "hw")) parH = inst.Symbol.GetParameters("hw").First();
            else if (ElementParametersAssistant.IsParameterExistAndHasValue(inst, "Длина")) parH = inst.GetParameters("Длина").First();
            else if (ElementParametersAssistant.IsParameterExistAndHasValue(inst.Symbol, "b")) parH = inst.Symbol.GetParameters("b").First();
            pars.Add(parH);

            Parameter parB = null;
            if (inst.get_Parameter(new Guid(p_Dims_Width)) != null && inst.get_Parameter(new Guid(p_Dims_Width)).HasValue) parB = inst.get_Parameter(new Guid(p_Dims_Width));
            else if (inst.get_Parameter(BuiltInParameter.DOOR_WIDTH) != null && inst.get_Parameter(BuiltInParameter.DOOR_WIDTH).HasValue) parB = inst.get_Parameter(BuiltInParameter.DOOR_WIDTH);
            else if (inst.Symbol.get_Parameter(new Guid(p_Dims_Width)) != null) parB = inst.Symbol.get_Parameter(new Guid(p_Dims_Width));
            else if (inst.Symbol.GetParameters("Ширина балки").Count > 0) parB = inst.Symbol.GetParameters("Ширина балки").First();
            else if (inst.Symbol.get_Parameter(BuiltInParameter.DOOR_WIDTH) != null) parB = inst.Symbol.get_Parameter(BuiltInParameter.DOOR_WIDTH);
            else if (inst.Symbol.get_Parameter(BuiltInParameter.FAMILY_ROUGH_WIDTH_PARAM) != null) parB = inst.Symbol.get_Parameter(BuiltInParameter.FAMILY_ROUGH_WIDTH_PARAM);
            else if (inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_WIDTH) != null) parB = inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_WIDTH);
            else if (ElementParametersAssistant.IsParameterExistAndHasValue(inst.Symbol, "Ширина марша")) parB = inst.Symbol.GetParameters("Ширина марша").First();
            else if (ElementParametersAssistant.IsParameterExistAndHasValue(inst, "Ширина")) parB = inst.GetParameters("Ширина").First();
            else if (ElementParametersAssistant.IsParameterExistAndHasValue(inst.Symbol, "b")) parB = inst.Symbol.GetParameters("b").First();
            else if (ElementParametersAssistant.IsParameterExistAndHasValue(inst.Symbol, "bf")) parB = inst.Symbol.GetParameters("bf").First();
            pars.Add(parB);

            return pars;
        }

        //private double AngleBetweenContourPoints(XYZ point) { return hostCache.Geom.Dirs.X.AngleOnPlaneTo((point - startPoint), plane.Normal); }
    }

    public class GeometryVoidCache : GeometryFamilyInstanceCache
    {
        // Конструкторы
        public GeometryVoidCache(FamilyInstance voidElem) : base(voidElem)
        {

        }

        public GeometryVoidCache(FamilyInstance voidElem, GeometryCache geomCache) : base(voidElem)
        {
            HostGeomCache = geomCache;
            GetSketchLines();
        }

        // Методы
        public List<PlanarFace> GetAttachedFaces(WallCache wallCache)
        {
            if (wallCache.Geom.Solid == null) wallCache.Geom.GetSolidData();
            if (Solid == null) GetWallVoidSolid(wallCache);
            List<PlanarFace> attachedFaces = new List<PlanarFace>();

            foreach (PlanarFace face in Faces.FrontContour)
            {
                XYZ center = face.Evaluate(new UV(10 / 304.8, 10 / 304.8));
                Line cutLine = Line.CreateBound(center, center + face.FaceNormal.Normalize() * 10 / 304.8);
                List<Curve> spotLines = wallCache.Geom.Solid.IntersectWithCurve(cutLine, null).ToList();
                if (spotLines.Count == 0) attachedFaces.Add(face);
            }
            return attachedFaces;
        }
        public List<PlanarFace> GetBoundFaces(WallCache wallCache)
        {
            if (wallCache.Geom.Solid == null) wallCache.Geom.GetSolidData();
            if (Solid == null) GetWallVoidSolid(wallCache);
            List<PlanarFace> boundFaces = new List<PlanarFace>();

            foreach (PlanarFace voidFace in Faces.FrontContour)
            {
                XYZ center = voidFace.Evaluate(new UV(10 / 304.8, 10 / 304.8));
                foreach (PlanarFace hostFace in wallCache.Geom.Faces.FrontContour)
                {
                    IntersectionResult project = hostFace.Project(center);
#if R2024 || R2025
                    if (project != null && MathComparisonUtils.IsAlmostZero(project.Distance))
#else
                    if (project != null && project.Distance == 0)
#endif
                    {
                        boundFaces.Add(hostFace);
                        break;
                    }
                }
            }
            return boundFaces;
        }
        public double GetOffsetFromWallBottom()
        {
            double offset = 0;
            if (HostGeomCache != null) offset = Dims.ZBot - HostGeomCache.Dims.ZBot;
            return offset;
        }

        private void GetSketchLines()
        {
            XYZ p0 = Origins.CenterStartBottom + HostGeomCache.Dirs.Y * HostGeomCache.Dims.T / 2;
            XYZ p1 = p0 + HostGeomCache.Dirs.Z * Dims.H;
            XYZ p2 = Origins.CenterEndBottom + HostGeomCache.Dirs.Y * HostGeomCache.Dims.T / 2 + HostGeomCache.Dirs.Z * Dims.H;
            XYZ p3 = p2 - HostGeomCache.Dirs.Z * Dims.H;

            SketchLines = new List<Line>
            {
                Line.CreateBound(p0, p1),
                Line.CreateBound(p1, p2),
                Line.CreateBound(p2, p3),
                Line.CreateBound(p3, p0)
            };
        }

        // Свойства
        public GeometryCache HostGeomCache { get; private set; }
        public List<Line> SketchLines { get; private set; }

    }
    public class GeometryColumnCache : GeometryFamilyInstanceCache
    {
        public GeometryColumnCache(FamilyInstance column) : base(column as Element)
        {
            List<Parameter> parsLTH = GetLTHParameters(column);
            preCalculations = new List<object>
            {
                parsLTH[0].AsDouble(),
                column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM).AsDouble()
            };
            LvlIds = new LevelIds
            {
                Bot = column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId(),
                Top = column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_PARAM).AsElementId(),
                Base = column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId()
            };
            Dirs = new Directions
            {
                X = column.GetTransform().BasisX,
                Y = column.GetTransform().BasisY,
                Z = XYZ.BasisZ
            };
            Dims = new ControlDimensions
            {
                L = parsLTH[0].AsDouble(),
                T = parsLTH[1].AsDouble(),
                H = parsLTH[2].AsDouble(),
                OffsetBot = column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM).AsDouble(),
                OffsetTop = column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM).AsDouble(),
                ZBot = (doc.GetElement(LvlIds.Bot) as Level).Elevation + (double)preCalculations[1],
                ZTop = (doc.GetElement(LvlIds.Bot) as Level).Elevation + (double)preCalculations[1] + (double)preCalculations[0]
            };
            Origins = new ControlPoints();
            Origins.CenterMiddleBottom = (column.Location as LocationPoint).Point + Dirs.Z * (Dims.ZBot); //+ BasePoint.Position.Z);
            Origins.CenterStartBottom = Origins.CenterMiddleBottom - Dirs.X * Dims.L / 2;
            Origins.CenterEndBottom = Origins.CenterMiddleBottom + Dirs.X * Dims.L / 2;
            Origins.CenterMiddleMiddle = Origins.CenterMiddleBottom + Dirs.Z * Dims.H / 2;
            Origins.CenterMiddleTop = Origins.CenterMiddleBottom + Dirs.Z * Dims.H;
            Origins.CenterStartTop = Origins.CenterMiddleTop - Dirs.X * Dims.L / 2;
            Origins.CenterEndTop = Origins.CenterMiddleTop + Dirs.X * Dims.L / 2;
            
            Lines = new ControlLines
            {
                CenterBot = Line.CreateBound(Origins.CenterStartBottom, Origins.CenterEndBottom),
                CenterTop = Line.CreateBound(Origins.CenterStartTop, Origins.CenterEndTop)
            };
        }

        public override void GetSolidData()
        {
            base.GetSolidData();
            GetExtendedFacesData();
        }

        public override void GetSolidData(Document targetDoc)
        {
            base.GetSolidData(targetDoc);
            GetExtendedFacesData();
        }

        private List<Parameter> GetLTHParameters(FamilyInstance inst)
        {
            List<Parameter> pars = new List<Parameter>();

            Parameter parL = null;
            if (inst.Symbol.get_Parameter(new Guid(p_Dims_Length)) != null
                && inst.Symbol.get_Parameter(new Guid(p_Dims_Length)).HasValue) parL = inst.Symbol.get_Parameter(new Guid(p_Dims_Length));
            else if (inst.Symbol.get_Parameter(new Guid(p_Dims_Height)) != null 
                && inst.Symbol.get_Parameter(new Guid(p_Dims_Height)).HasValue) parL = inst.Symbol.get_Parameter(new Guid(p_Dims_Height));
            else if (inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_HEIGHT) != null
                && inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_HEIGHT).HasValue) parL = inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_HEIGHT);
            pars.Add(parL);

            Parameter parT = null;
            if (inst.Symbol.get_Parameter(new Guid(p_Dims_Width)) != null
                && inst.Symbol.get_Parameter(new Guid(p_Dims_Width)).HasValue) parT = inst.Symbol.get_Parameter(new Guid(p_Dims_Width));
            if (inst.Symbol.get_Parameter(new Guid(p_Dims_Thickness)) != null
                && inst.Symbol.get_Parameter(new Guid(p_Dims_Thickness)).HasValue) parT = inst.Symbol.get_Parameter(new Guid(p_Dims_Thickness));
            else if (inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_WIDTH) != null
                && inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_WIDTH).HasValue) parT = inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_WIDTH);
            pars.Add(parT);

            Parameter parH = null;
            if (inst.get_Parameter(new Guid(p_Dims_Height)) != null 
                && inst.get_Parameter(new Guid(p_Dims_Height)).HasValue) parH = inst.get_Parameter(new Guid(p_Dims_Height));
            else if (inst.get_Parameter(new Guid(p_Dims_Length)) != null 
                && inst.get_Parameter(new Guid(p_Dims_Length)).HasValue) parH = inst.get_Parameter(new Guid(p_Dims_Length));
            pars.Add(parH);

            return pars;
        }
    }
    public class GeometryWallCache : GeometryCache
    {
        // Конструкторы
        public GeometryWallCache(Wall wall) : base(wall)
        {
            preCalculations = new List<object>
            {
                wall.get_Parameter(BuiltInParameter.WALL_USER_HEIGHT_PARAM).AsDouble(),
                wall.get_Parameter(BuiltInParameter.WALL_BASE_OFFSET).AsDouble()
            };
            LvlIds = new LevelIds
            {
                Bot = wall.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT).AsElementId(),
                Top = wall.get_Parameter(BuiltInParameter.WALL_HEIGHT_TYPE).AsElementId(),
                Base = wall.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT).AsElementId()
            };
            Dirs = new Directions
            {
                X = ((Elem.Location as LocationCurve).Curve as Line).Direction,
                Y = wall.Orientation,
                Z = XYZ.BasisZ
            };
            Dims = new ControlDimensions
            {
                L = (Elem.Location as LocationCurve).Curve.Length,
                T = wall.Width,
                H = (double)preCalculations[0],
                OffsetBot = (double)preCalculations[1],
                OffsetTop = wall.get_Parameter(BuiltInParameter.WALL_TOP_OFFSET).AsDouble(),
                ZBot = (doc.GetElement(LvlIds.Bot) as Level).Elevation + (double)preCalculations[1],
                ZTop = (doc.GetElement(LvlIds.Bot) as Level).Elevation + (double)preCalculations[1] + (double)preCalculations[0]
            };

            preCalculations.Add((Elem.Location as LocationCurve).Curve.CreateTransformed(Transform.CreateTranslation(Dirs.Z * (Dims.OffsetBot - BasePoint.Position.Z))));
            Origins = new ControlPoints
            {
                CenterStartBottom = (preCalculations[2] as Curve).GetEndPoint(0),
                CenterMiddleBottom = (preCalculations[2] as Curve).Evaluate(0.5, true),
                CenterEndBottom = (preCalculations[2] as Curve).GetEndPoint(1),
                CenterMiddleMiddle = (preCalculations[2] as Curve).Evaluate(0.5, true) + Dirs.Z * Dims.H / 2,
                CenterStartTop = (preCalculations[2] as Curve).GetEndPoint(0) + Dirs.Z * Dims.H,
                CenterMiddleTop = (preCalculations[2] as Curve).Evaluate(0.5, true) + Dirs.Z * Dims.H,
                CenterEndTop = (preCalculations[2] as Curve).GetEndPoint(1) + Dirs.Z * Dims.H
            };
            Lines = new ControlLines
            {
                CenterBot = Line.CreateBound(Origins.CenterStartBottom, Origins.CenterEndBottom),
                CenterTop = Line.CreateBound(Origins.CenterStartTop, Origins.CenterEndTop)
            };
            Outline = new Outline(wall.get_BoundingBox(null).Min, wall.get_BoundingBox(null).Max);
        }

        // Методы
        public override void GetSolidData()
        {
            base.GetSolidData();
            GetExtendedFacesData();
        }
        public override void GetSolidData(Document targetDoc)
        {
            base.GetSolidData(targetDoc);
            GetExtendedFacesData();
        }
        public Solid GetStartSolid()
        {
            XYZ p0 = Origins.CenterStartBottom - Dirs.Y * Dims.T / 2;
            XYZ p1 = p0 + Dirs.Z * Dims.H;
            XYZ p3 = Origins.CenterEndBottom - Dirs.Y * Dims.T / 2;
            XYZ p2 = p3 + Dirs.Z * Dims.H;

            List<Curve> lines = new List<Curve>
            {
                Line.CreateBound(p0, p1),
                Line.CreateBound(p1, p2),
                Line.CreateBound(p2, p3),
                Line.CreateBound(p3, p0)
            };
            Solid solid = GeometryCreationUtilities.CreateExtrusionGeometry(new List<CurveLoop> { CurveLoop.Create(lines) }, Dirs.Y, Dims.T);
            return solid;
        }
        public int GetParity(ReferenceIntersector intersector)
        {
            List<XYZ> rayOrigins = new List<XYZ>
            {
                Origins.CenterStartBottom + Dirs.X * 10 / 304.8,
                Origins.CenterMiddleBottom,
                Origins.CenterEndBottom - Dirs.X * 10 / 304.8,
                Origins.CenterStartTop + Dirs.X * 10 / 304.8,
                Origins.CenterMiddleTop,
                Origins.CenterEndTop + Dirs.X * 10 / 304.8
            };
            int maxN = 0;
            int maxI = 0;

            List<List<ReferenceWithContext>> wallBranches = new List<List<ReferenceWithContext>>();
            List<ReferenceWithContext> wallBranch;

            for (int i = 0; i < rayOrigins.Count; i++)
            {
                XYZ origin = rayOrigins[i];
                wallBranch = new List<ReferenceWithContext>();

                wallBranch.AddRange(intersector.Find(origin, -Dirs.Z));
                wallBranch.AddRange(intersector.Find(origin, Dirs.Z));

                if (wallBranch.Count > 0) wallBranches.Add(wallBranch);

                if (maxN < wallBranches.Count)
                {
                    maxN = wallBranches.Count;
                    maxI = i;
                }                    
            }

            wallBranch = wallBranches[maxI];

            List<Level> allLevels = (from rwc in wallBranch
                                  select doc.GetElement(doc.GetElement(rwc.GetReference()).LevelId) as Level).ToList();

            allLevels = allLevels.Distinct().OrderBy(level => Math.Round(level.Elevation*304.8)).ToList();
		    int n = -1 + allLevels.IndexOf(doc.GetElement(LvlIds.Bot) as Level) % 2 * 2;
            return n;
        }


        // Подклассы
        public class RegionCache : GeometryCache
        {
            // Поля
            GeometryWallCache geomWallCache;

            // Конструкторы
            public RegionCache(GeometryWallCache geomWallCache, XYZ startPoint, XYZ endPoint)
            {
                this.geomWallCache = geomWallCache;
                Lines = new ControlLines
                {
                    CenterBot = Line.CreateBound(startPoint, endPoint)
                };

                Origins = new ControlPoints
                {
                    CenterStartBottom = startPoint,
                    CenterMiddleBottom = Lines.CenterBot.Evaluate(0.5, true),
                    CenterEndBottom = endPoint
                };

                Dims = new ControlDimensions
                {
                    L = Lines.CenterBot.Length,
                    H = geomWallCache.Dims.H,
                    T = geomWallCache.Dims.T,
                    ZBot = Origins.CenterMiddleBottom.Z
                };

                Dirs = new Directions
                {
                    X = (Lines.CenterBot as Line).Direction.Normalize(),
                    Z = geomWallCache.Dirs.Z
                };

                HasPointsCoincidentWithWall();
            }

            // Методы
            public override void GetSolidData()
            {
                if (geomWallCache.Solid == null) geomWallCache.GetSolidData();
                UnboundFaces = new UnboundElemFaces
                {
                    Left = new List<Plane> { Plane.CreateByNormalAndOrigin(geomWallCache.Dirs.X, Origins.CenterStartBottom) },
                    Right = new List<Plane> { Plane.CreateByNormalAndOrigin(geomWallCache.Dirs.X, Origins.CenterEndBottom) }
                };

                Solid = BooleanOperationsUtils.CutWithHalfSpace(geomWallCache.Solid, UnboundFaces.Left.First());
                BooleanOperationsUtils.CutWithHalfSpaceModifyingOriginalSolid(Solid, UnboundFaces.Right.First());
            }
            public void GetAccurateHeight()
            {
                List<double> hs = new List<double>();
                for (int i = 0; i < 10; i++)
                {
                    XYZ midPoint = Lines.CenterBot.Evaluate(i / 10, true);
                    Line cutLine = Line.CreateBound(midPoint, midPoint + Dirs.Z * Dims.H);
                    if (Solid == null) GetSolidData();
                    List<Curve> spotLines = Solid.IntersectWithCurve(cutLine, null).ToList();
                    if (spotLines.Count == 1) hs.Add(spotLines.First().Length);
                }
                if (hs.Count > 0)
                {
                    ControlDimensions dims = Dims;
                    dims.H = hs.Max();
                    Dims = dims;
                }
            }
            public void GetOutLine()
            {
                XYZ p0 = Origins.CenterMiddleBottom - GeometryTools.VecABS(Dirs.X) * Dims.L / 2 - GeometryTools.VecABS(Dirs.Y) * Dims.T / 2;
                XYZ p1 = Origins.CenterMiddleBottom + GeometryTools.VecABS(Dirs.X) * Dims.L / 2 + GeometryTools.VecABS(Dirs.Y) * Dims.T / 2 + Dirs.Z * Dims.H;
                Outline = new Outline(p0, p1);
            }
            private void HasPointsCoincidentWithWall()
            {
                EndPointsCoincidentWithWallEndPoints = new List<bool> { false, false };
                List<XYZ> checkPoints = new List<XYZ>
                {
                    Origins.CenterStartBottom,
                    Origins.CenterEndBottom,
                    geomWallCache.Origins.CenterStartBottom,
                    geomWallCache.Origins.CenterEndBottom,
                };
                for (int i = 0; i < 2; i++)
                    if (checkPoints[i].IsAlmostEqualTo(checkPoints[i + 2]))
                        EndPointsCoincidentWithWallEndPoints[i] = true;
            }

            // Свойства
            public List<bool> EndPointsCoincidentWithWallEndPoints { get; set; }
        }
        public class IntersectionCache : GeometryCache
        {
            // Конструкторы
            public IntersectionCache(GeometryWallCache geometryWallCache, List<GeometryCache> attachedGeometryCaches, XYZ origin)
            {
                DimSets = new List<ControlDimensions>();
                XYZ yDir = geometryWallCache.Dirs.Y;
                double l = geometryWallCache.Dims.T;

                if (attachedGeometryCaches != null && attachedGeometryCaches.Count > 0)
                {
                    foreach (GeometryCache attachedGeomCache in attachedGeometryCaches)
                    {
                        ControlDimensions dims = new ControlDimensions();
                        if (attachedGeomCache is GeometryWallCache || attachedGeomCache.Dirs.Y.IsAlmostEqualTo(GeometryTools.VecABS(geometryWallCache.Dirs.X)))
                            dims.T = attachedGeomCache.Dims.T;
                        else
                            dims.T = attachedGeomCache.Dims.L;
                        if (attachedGeomCache is GeometryColumnCache)
                            dims.L = attachedGeomCache.Dims.L;
                        DimSets.Add(dims);
                    }

                    if (GeometryTools.VecABS(Dirs.X).IsAlmostEqualTo(GeometryTools.VecABS(attachedGeometryCaches.First().Dirs.X)))
                    {
                        yDir = attachedGeometryCaches.First().Dirs.Y;
                        l = attachedGeometryCaches.First().Dims.L;
                    }
                    else
                    {
                        yDir = attachedGeometryCaches.First().Dirs.Y;
                        l = attachedGeometryCaches.First().Dims.T;
                    }
                }

                Dirs = new Directions
                {
                    X = geometryWallCache.Dirs.X,
                    Y = yDir,
                    Z = geometryWallCache.Dirs.Z
                };

                Dims = new ControlDimensions 
                { 
                    L = l,
                    H = geometryWallCache.Dims.H,
                    T = geometryWallCache.Dims.T
                };

                Origins = new ControlPoints()
                {
                    CenterStartBottom = origin - Dirs.X * Dims.L / 2,
                    CenterMiddleBottom = origin,
                    CenterEndBottom = origin + Dirs.X * Dims.L / 2
                };
            }

            // Методы
            public override void GetSolidData()
            {
                List<List<int>> tokenSets = new List<List<int>>
                {
                    new List<int> {0, -1},
                    new List<int> {1, -1},
                    new List<int> {1, 1},
                    new List<int> {0, 1}
                };

                List<XYZ> points = new List<XYZ>();
                foreach (List<int> tokens in tokenSets)
                {
                    XYZ point = Origins.CenterMiddleBottom + Dirs.X * (Dims.L / 2) * tokens[0] + Dirs.Y * (Dims.T / 2) * tokens[1];
                    points.Add(point);
                }

                List<Curve> lines = new List<Curve>
                {
                    Line.CreateBound(points[0], points[1]),
                    Line.CreateBound(points[1], points[2]),
                    Line.CreateBound(points[2], points[3]),
                    Line.CreateBound(points[3], points[0])
                };

                Solid = GeometryCreationUtilities.CreateExtrusionGeometry(new List<CurveLoop> { CurveLoop.Create(lines) }, Dirs.Z, Dims.H);
            }
            public void GetOutline()
            {
                XYZ p0 = Origins.CenterMiddleBottom - GeometryTools.VecABS(Dirs.X) * Dims.L / 2 - GeometryTools.VecABS(Dirs.Y) * Dims.T / 2;
                XYZ p1 = Origins.CenterMiddleBottom + GeometryTools.VecABS(Dirs.X) * Dims.L / 2 + GeometryTools.VecABS(Dirs.Y) * Dims.T / 2 + Dirs.Z * Dims.H;
                Outline = new Outline(p0, p1);
            }

            // Свойства
            List<ControlDimensions> DimSets { get; set; }
        }
        public class EndCache : GeometryCache
        {
            // Конструкторы
            public EndCache(GeometryWallCache geometryWallCache, XYZ origin, XYZ xDir) 
            {
                Dirs = new Directions
                {
                    X = xDir,
                    Y = geometryWallCache.Dirs.Y,
                    Z = geometryWallCache.Dirs.Y
                };

                Dims = new ControlDimensions
                {
                    L = ReinfSettings.Default.reinf_Walls_Y_Edge_CenterAlign / 304.8 
                    + ReinfSettings.Default.reinf_Walls_Y_Edge_Step / 304.8
                    + ReinfSettings.Default.reinf_Walls_Y_Step / 2 / 304.8,
                    T = geometryWallCache.Dims.T,
                    H = geometryWallCache.Dims.H,
                };

                Origins = new ControlPoints 
                {
                    CenterStartBottom = origin,
                    CenterMiddleBottom = origin + Dirs.X * Dims.L / 2,
                    CenterEndBottom = origin + Dirs.X * Dims.L
                };
            }

            // Методы
            public override void GetSolidData()
            {
                List<List<int>> tokenSets = new List<List<int>>
                {
                    new List<int> {0, -1},
                    new List<int> {1, -1},
                    new List<int> {1, 1},
                    new List<int> {0, 1}
                };

                List<XYZ> points = new List<XYZ>();
                foreach (List<int> tokens in tokenSets) 
                {
                    XYZ point = Origins.CenterMiddleBottom + Dirs.X * Dims.T * tokens[0] + Dirs.Y * (Dims.T / 2) * tokens[1];
                    points.Add(point);
                }

                List<Curve> lines = new List<Curve>
                {
                    Line.CreateBound(points[0], points[1]),
                    Line.CreateBound(points[1], points[2]),
                    Line.CreateBound(points[2], points[3]),
                    Line.CreateBound(points[3], points[0])
                };

                Solid = GeometryCreationUtilities.CreateExtrusionGeometry(new List<CurveLoop> { CurveLoop.Create(lines) }, Dirs.Z, Dims.H);
            }
            public void GetOutline()
            {
                XYZ p0 = Origins.CenterMiddleBottom - GeometryTools.VecABS(Dirs.X) * Dims.T - GeometryTools.VecABS(Dirs.Y) * Dims.T / 2;
                XYZ p1 = Origins.CenterMiddleBottom + GeometryTools.VecABS(Dirs.X) * Dims.T + GeometryTools.VecABS(Dirs.Y) * Dims.T / 2 + Dirs.Z * Dims.H;
                Outline = new Outline(p0, p1);
            }
        }
    }
    public class GeometryBeamCache : GeometryFamilyInstanceCache
    {
        public GeometryBeamCache(FamilyInstance beam) : base(beam as Element)
        { 
            List <Parameter> parsHB = GetLBHParameters(beam);
            preCalculations = new List<object>
            {
                parsHB[1].AsDouble(),
                parsHB[2].AsDouble(),
                beam.GetTransform().BasisX,
                beam.GetTransform().BasisY,
                parsHB[0].AsDouble()
            };

            LvlIds = new LevelIds
            {
                Base = beam.get_Parameter(BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM).AsElementId()
            };
            Dirs = new Directions
            {
                X = preCalculations[2] as XYZ,
                Y = preCalculations[3] as XYZ,
                Z = (preCalculations[2] as XYZ).CrossProduct(preCalculations[3] as XYZ)
            };
            Dims = new ControlDimensions
            {
                L1 = beam.get_Parameter(BuiltInParameter.INSTANCE_LENGTH_PARAM).AsDouble(),
                L2 = beam.get_Parameter(BuiltInParameter.STRUCTURAL_FRAME_CUT_LENGTH).AsDouble(),
                L = (double)preCalculations[4],
                B = (double)preCalculations[0],
                H = (double)preCalculations[1],
                OffsetY = GetOffsetY(beam),
                OffsetZ = GetOffsetZ(beam)
            };
            Origins = new ControlPoints
            {
                CenterStartBottom = (beam.Location as LocationCurve).Curve.GetEndPoint(0) + Dirs.Y * Dims.OffsetY + Dirs.Z * Dims.OffsetZ,
                CenterMiddleBottom = (beam.Location as LocationCurve).Curve.Evaluate(0.5, true) + Dirs.Y * Dims.OffsetY + Dirs.Z * Dims.OffsetZ,
                CenterEndBottom = (beam.Location as LocationCurve).Curve.GetEndPoint(1) + Dirs.Y * Dims.OffsetY + Dirs.Z * Dims.OffsetZ,
            };
            Origins.CenterStartMiddle = Origins.CenterStartBottom + Dirs.Z * Dims.H / 2;
            Origins.CenterMiddleMiddle = Origins.CenterMiddleBottom + Dirs.Z * Dims.H / 2;
            Origins.CenterEndMiddle = Origins.CenterEndBottom + Dirs.Z * Dims.H / 2;

            Lines = new ControlLines
            {
                CenterBot = Line.CreateBound(Origins.CenterStartBottom, Origins.CenterEndBottom)
            };
        }

        public override void GetSolidData()
        {
            base.GetSolidData();
            GetExtendedFacesData();
        }
        private List<Parameter> GetLBHParameters(FamilyInstance inst)
        {
            List<Parameter> pars = new List<Parameter>();

            Parameter parL = null;
            if (inst.get_Parameter(new Guid(p_Dims_Length)) != null
                && inst.get_Parameter(new Guid(p_Dims_Length)).HasValue) parL = inst.get_Parameter(new Guid(p_Dims_Length));
            pars.Add(parL);

            Parameter parB = null;
            if (inst.Symbol.get_Parameter(new Guid(p_Dims_Width)) != null
                && inst.Symbol.get_Parameter(new Guid(p_Dims_Width)).HasValue) parB = inst.Symbol.get_Parameter(new Guid(p_Dims_Width));
            else if (inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_WIDTH) != null
                && inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_WIDTH).HasValue) parB = inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_WIDTH);
            pars.Add(parB);

            Parameter parH = null;
            if (inst.Symbol.get_Parameter(new Guid(p_Dims_Height)) != null
                && inst.Symbol.get_Parameter(new Guid(p_Dims_Height)).HasValue) parH = inst.Symbol.get_Parameter(new Guid(p_Dims_Height));
            else if (inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_HEIGHT) != null
                && inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_HEIGHT).HasValue) parH = inst.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_HEIGHT);
            pars.Add(parH);

            return pars;
        }

        private double GetOffsetY(FamilyInstance beam)
        {
            if (Dirs.Z.IsAlmostEqualTo(XYZ.BasisZ) || Dirs.Z.IsAlmostEqualTo(-XYZ.BasisZ))
            {
                int yAlign = beam.get_Parameter(BuiltInParameter.Y_JUSTIFICATION).AsInteger();
                double yOffset = beam.get_Parameter(BuiltInParameter.Y_OFFSET_VALUE).AsDouble();
                switch (yAlign)
                {
                    case 0: yOffset += (double)preCalculations[0] / 2; break;
                    case 3: yOffset -= (double)preCalculations[0] / 2; break;
                }
                return yOffset;
            }
            else return 0;
        }
        private double GetOffsetZ(FamilyInstance beam)
        {
            if (Dirs.Z.IsAlmostEqualTo(XYZ.BasisZ) || Dirs.Z.IsAlmostEqualTo(-XYZ.BasisZ))
            {
                int zAlign = beam.get_Parameter(BuiltInParameter.Z_JUSTIFICATION).AsInteger();
                double zOffset = beam.get_Parameter(BuiltInParameter.Z_OFFSET_VALUE).AsDouble();
                switch (zAlign)
                {
                    case 0: zOffset -= (double)preCalculations[1]; break;
                    case 3: break;
                    default: zOffset -= (double)preCalculations[1] / 2; break;
                }
                return zOffset;
            }
            else return 0;
        }
    }
    public class GeometrySlabCache : GeometryCache
    {
        public GeometrySlabCache(Floor slab) : base(slab)
        {
            Transform transform = Transform.CreateRotation(XYZ.BasisZ, slab.SpanDirectionAngle);
            Dirs = new Directions
            {
                X = transform.OfVector(XYZ.BasisX),
                Y = transform.OfVector(XYZ.BasisY),
                Z = slab.GetNormalAtVerticalProjectionPoint(new XYZ(), FloorFace.Top)
            };
            Dims = new ControlDimensions
            {
                T = slab.get_Parameter(BuiltInParameter.FLOOR_ATTR_THICKNESS_PARAM).AsDouble(),
                ZBot = slab.GetVerticalProjectionPoint(new XYZ(), FloorFace.Bottom).Z,
                ZTop = slab.GetVerticalProjectionPoint(new XYZ(), FloorFace.Top).Z,
            };
            LvlIds = new LevelIds
            {
                Base = slab.LevelId
            };

        }

        public override void GetSolidData()
        {
            base.GetSolidData();
            GetExtendedFacesData();
        }
    }
    public class GeometryRoomCache : GeometryCache
    {
        // Конструкторы
        public GeometryRoomCache(Room room) : base(room)
        {
            Dirs = new Directions
            {
                X = XYZ.BasisX,
                Y = XYZ.BasisY,
                Z = XYZ.BasisZ
            };
        }

        public override void GetSolidData()
        {
            base.GetSolidData();
            GetExtendedFacesData();
        }
    }
    public class BoxCache
    {
        private protected List<object> preCalculations;

        public GeometryCache.Directions Dirs { get; set; }
        public BoxDimensions Dims { get; set; }
        public BoxPoints Points { get; set; }
        public BoxLines Lines { get; set; }
        public BoxPlanes Planes { get; set; }

        public Solid CreateBoxSolid(double dst)
        {
            List<XYZ> points = new List<XYZ> { Points.Origin + Dirs.Z * Dims.H };
            points.Add(points.Last() + Dirs.Y * Dims.B);
            points.Add(points.Last() + Dirs.X * Dims.L);
            points.Add(points.Last() - Dirs.Y * Dims.B);
            List<Curve> lines = new List<Curve>
            {
                Line.CreateBound(points.Last(), points[0]),
                Line.CreateBound(points[0], points[1]),
                Line.CreateBound(points[1], points[2]),
                Line.CreateBound(points[2], points[3])
            };
            List<CurveLoop> cls = new List<CurveLoop> { CurveLoop.Create(lines) };
            Solid solid = GeometryCreationUtilities.CreateExtrusionGeometry(cls, -Dirs.Z, dst);
            return solid;
        }

        public class BoxDimensions
        {
            public double Diagonal { get; set; }
            public double L { get; set; }
            public double B { get; set; }
            public double H { get; set; }
        }
        public class BoxPoints
        {
            public XYZ Origin { get; set; }
            public XYZ Centroid { get; set; }
            public XYZ Far {  get; set; }
        }
        public class BoxLines
        {
            public Line Bot { get; set; }
            public Line Left { get; set; }
            public Line Top { get; set; }
            public Line Right { get; set; }
            public Line CentroidDepth { get; set; }
            public Line CentroidDepthUnbound { get; set; }
            public Line Diagonal { get; set; }
        }
        public class BoxPlanes
        {
            public Plane Front { get; set; }
            public Plane Center { get; set; }
            public Plane Rear { get; set; }
        }
    }
    public class CropBoxCache : BoxCache
    {
        private readonly XYZ DiagonalVec;
        public Outline CentroidOutline { get; private set; }

        public CropBoxCache(BoundingBoxXYZ box, GeometryCache.Directions dirs)
        {
            Dirs = dirs;
            DiagonalVec = box.Transform.OfPoint(box.Max) - box.Transform.OfPoint(box.Min);
            preCalculations = new List<object>
            {
                box.Min.DistanceTo(box.Max),
                box.Transform.OfPoint(box.Min),
                Line.CreateBound(box.Transform.OfPoint(box.Min), box.Transform.OfPoint(box.Max)),
                box.Transform.OfPoint(box.Max)
            };

            Dims = new BoxDimensions
            {
                Diagonal = (double)preCalculations[0],
                L = (double)preCalculations[0] * Math.Cos(DiagonalVec.AngleTo(Dirs.X)),
                B = (double)preCalculations[0] * Math.Cos(DiagonalVec.AngleTo(Dirs.Y)),
                H = (double)preCalculations[0] * Math.Cos(DiagonalVec.AngleTo(Dirs.Z))
            };
            Points = new BoxPoints
            {
                Origin = (XYZ)preCalculations[1],
                Centroid = (preCalculations[2] as Line).Evaluate(0.5, true),
                Far = (XYZ)preCalculations[3]
            };
            Lines = new BoxLines
            {
                Diagonal = (Line)preCalculations[2],
                Bot = Line.CreateBound(Points.Origin, Points.Origin + Dirs.X * Dims.L),
                Left = Line.CreateBound(Points.Origin, Points.Origin + Dirs.Y * Dims.B),
                CentroidDepth = Line.CreateBound(Points.Centroid - Dirs.Z * Dims.H / 2, Points.Centroid + Dirs.Z * Dims.H / 2),
                CentroidDepthUnbound = Line.CreateUnbound(Points.Centroid, Dirs.Z)
            };
            Lines.Top = Lines.Bot.CreateTransformed(Transform.CreateTranslation(Dirs.Y * Dims.B)) as Line;
            Lines.Right = Lines.Left.CreateTransformed(Transform.CreateTranslation(Dirs.X * Dims.L)) as Line;

            Planes = new BoxPlanes
            {
                Front = Plane.CreateByOriginAndBasis(Points.Origin, Dirs.X, Dirs.Y),
                Center = Plane.CreateByOriginAndBasis(Points.Centroid, Dirs.X, Dirs.Y),
                Rear = Plane.CreateByOriginAndBasis(Points.Far, Dirs.X, Dirs.Y)
            };
            GetCentoridOutline();
        }

        private void GetCentoridOutline()
        {
            CentroidOutline = new Outline(Points.Centroid - Dirs.Z * Dims.H / 2, Points.Centroid + Dirs.Z * Dims.H / 2 + Dirs.Y * 10 / 304.8);
            if (CentroidOutline.IsEmpty) CentroidOutline = new Outline(Points.Centroid - Dirs.Z * Dims.H / 2, Points.Centroid + Dirs.Z * Dims.H / 2 - Dirs.Y * 10 / 304.8);
        }
    }
}
