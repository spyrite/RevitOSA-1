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
