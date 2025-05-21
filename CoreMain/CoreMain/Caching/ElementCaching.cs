using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Resources;
using System.Collections;

using Line = Autodesk.Revit.DB.Line;
using Transform = Autodesk.Revit.DB.Transform;
using View = Autodesk.Revit.DB.View;
using Parameter = Autodesk.Revit.DB.Parameter;
using AnnSettings = RevitOSA.CoreSettings.Properties.Annotations;
using ReinfSettings = RevitOSA.CoreSettings.Properties.Reinforcement;
using ModelSettings = RevitOSA.CoreSettings.Properties.Modelling;
using Autodesk.Revit.DB.Architecture;

#if COMPANY_FP
using static RevitOSA.CoreSettings.ResourcesFP.RevitParameters;
using RevitOSA.CoreSettings.ResourcesFP;

#else
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;
using RevitOSA.CoreSettings.ResourcesOLP;

#endif

using RevitOSA.CoreMain.FB;
using RevitOSA.CoreMain.Assistants;

namespace RevitOSA.CoreMain.Caching
{
    public enum ViewFunctionalType
    {
        GeneralArrangement,
        GeneralArrangementSection,
        GeneralArrangementDetail,
        Formwork,
        FormworkSection,
        FormworkDetail,
        Reinforcement,
        ReinforcementAdditional,
        ReinforcementSection,
        ReinforcementDetail,
        GeneralSection,
        Section,
        Detail,
        Fragment,
        Unknow
    }

    public enum CrossSectionType
    {
        Bar,
        Corner,
        CornerMirrored,
        Rebar
    }

    public enum LintelBoardering
    {
        Left,
        Right,
        Both,
        Nothing
    }

    public struct AttachedElements
    {
        public List<Element> OnTop { get; set; }
        public List<Element> OnBottom { get; set; }
        public List<Element> OnLeft { get; set; }
        public List<Element> OnRight { get; set; }
    }
    public struct LintelElementData
    {
        public string ScheduleName { get; set; }
        public string TypeName { get; set; }
        public FamilySymbol Type { get; set; }
        public double L { get; set; }
        public double LsupportMin { get; set; }
        public double LsupportLeft { get; set; }
        public double LsupportRight { get; set; }
        public double H { get; set; }
        public double T { get; set; }
        public double MaxVoidWidth1 { get; set; }
        public double MaxVoidWidth2 { get; set; }
        public CrossSectionType Section { get; set; }
        public string MaterialName { get; set; }
    }
    public struct WallSubCaches
    {
        public List<WallCache.EndCache> Ends { get; set; }
        public List<WallCache.IntersectionCache> Intersections { get; set; }
        public List<WallCache.RegionCache> Regions { get; set; }
    }


    #region Elements

    public class PartitionCache : RebarHostCache
    {
        public PartitionCache(Element elem) : base(elem) 
        {
            Partition = elem as Wall;
            Geom = new GeometryWallCache(Partition);
            Attachments = null;
            AttachedConcretes = null;

#if R2024 || R2025
            Voids = (from id in (elem as Wall).FindInserts(false, false, false, false)
                     where doc.GetElement(id).Category.BuiltInCategory == BuiltInCategory.OST_Windows || doc.GetElement(id).Category.BuiltInCategory == BuiltInCategory.OST_Doors
                     select doc.GetElement(id)).ToList();
#else
            Voids = (from id in (elem as Wall).FindInserts(false, false, false, false)
                     where (BuiltInCategory)doc.GetElement(id).Category.Id.IntegerValue == BuiltInCategory.OST_Windows ||
                     (BuiltInCategory)doc.GetElement(id).Category.Id.IntegerValue == BuiltInCategory.OST_Doors
                     select doc.GetElement(id)).ToList();
#endif
        }

        public Wall Partition { get; set; }
        public List<Attachment> Attachments { get; set; }
        public List<Element> AttachedConcretes { get; set; }
        public List<Element> Voids { get; set; }

        public void GetAttachedConcreteIds()
        {
            if (Geom.Solid != null)
            {
                for (int i=0; i<2; i++)
                {
                    double h = Geom.Dims.H / 2 * (i + 1);
                    List<XYZ> catchPoints = new List<XYZ>()
                    {
                        Geom.Origins.CenterStartBottom - Geom.Dirs.X*ReinfSettings.Default.ci_ConcreteCatchAccuracy/304.8 + Geom.Dirs.Z*h,
                        Geom.Origins.CenterStartBottom + Geom.Dirs.X*ReinfSettings.Default.ci_ConcreteCatchAccuracy/304.8 - Geom.Dirs.Y*(Geom.Dims.T/2+ReinfSettings.Default.ci_ConcreteCatchAccuracy/304.8) + Geom.Dirs.Z*h,
                        Geom.Origins.CenterStartBottom + Geom.Dirs.X * ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8 + Geom.Dirs.Y*(Geom.Dims.T/2+ReinfSettings.Default.ci_ConcreteCatchAccuracy/304.8) + Geom.Dirs.Z*h,
                        Geom.Origins.CenterEndBottom + Geom.Dirs.X * ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8 + Geom.Dirs.Z*h,
                        Geom.Origins.CenterStartBottom - Geom.Dirs.X * ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8 - Geom.Dirs.Y*(Geom.Dims.T/2+ReinfSettings.Default.ci_ConcreteCatchAccuracy/304.8) + Geom.Dirs.Z*h,
                        Geom.Origins.CenterStartBottom - Geom.Dirs.X * ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8 + Geom.Dirs.Y*(Geom.Dims.T/2+ReinfSettings.Default.ci_ConcreteCatchAccuracy/304.8) + Geom.Dirs.Z*h,
                    };
                    List<ElementFilter> filters = (from point in catchPoints
                                                  select new BoundingBoxContainsPointFilter(point) as ElementFilter).ToList();
                    filters.Add(new ElementIntersectsSolidFilter(Geom.Solid));
                    ElementFilter filter = new LogicalOrFilter(filters);
                    AttachedConcretes = new ExtractingTools.ConcreteExtractor(doc, filter).ToElements().ToList();
                } 
            }
        }
        public void GetAttachmentsToConcretes()
        {
            GetAttachedConcreteIds();
            if (AttachedConcretes != null && AttachedConcretes.Count > 0)
            {
                Attachments = new List<Attachment>();
                for (int i = 0; i < 2; i++)
                {
                    double h = Geom.Dims.H / 2 * (i + 1);
                    List<XYZ> pointsAtStart = new List<XYZ>
                    {
                        Geom.Origins.CenterStartBottom - Geom.Dirs.X * ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8 + Geom.Dirs.Z * h,
                        Geom.Origins.CenterStartBottom + Geom.Dirs.X * ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8 + Geom.Dirs.Z * h,
                        Geom.Origins.CenterStartBottom - Geom.Dirs.X * ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8 + Geom.Dirs.Z * h - Geom.Dirs.Y * (Geom.Dims.T / 2 + ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8),
                        Geom.Origins.CenterStartBottom + Geom.Dirs.X * ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8 + Geom.Dirs.Z * h + Geom.Dirs.Y * (Geom.Dims.T / 2 + ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8)
                    };
                    List<XYZ> pointsAtEnd = new List<XYZ>
                    {
                        Geom.Origins.CenterEndBottom + Geom.Dirs.X * ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8 + Geom.Dirs.Z * h,
                        Geom.Origins.CenterEndBottom - Geom.Dirs.X * ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8 + Geom.Dirs.Z * h,
                        Geom.Origins.CenterEndBottom - Geom.Dirs.X * ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8 + Geom.Dirs.Z * h - Geom.Dirs.Y * (Geom.Dims.T / 2 + ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8),
                        Geom.Origins.CenterEndBottom + Geom.Dirs.X * ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8 + Geom.Dirs.Z * h + Geom.Dirs.Y * (Geom.Dims.T / 2 + ReinfSettings.Default.ci_ConcreteCatchAccuracy / 304.8)
                    };
                    List<Line> cutlines = new List<Line>
                    {
                        Line.CreateBound(pointsAtStart[0], pointsAtEnd[0]),
                        Line.CreateBound(pointsAtStart[2], pointsAtStart[1]),
                        Line.CreateBound(pointsAtStart[3], pointsAtStart[1]),
                        Line.CreateBound(pointsAtEnd[2], pointsAtEnd[1]),
                        Line.CreateBound(pointsAtEnd[3], pointsAtEnd[1])
                    };
                    foreach (Element concrete in AttachedConcretes)
                    {
                        Solid solid = GeometryTools.GetSolid(concrete, false);
                        if (solid != null)
                        {
                            foreach (Line cutline in cutlines) 
                            {
                                List<Curve> spotlines = solid.IntersectWithCurve(cutline, null).ToList();
                                if (spotlines != null && spotlines.Count > 0)
                                {
                                    foreach (Line spotline in spotlines)
                                    {
                                        XYZ dir = spotline.Direction.Normalize();
                                        List<PlanarFace> faces = new List<PlanarFace>();
                                        foreach (PlanarFace face in solid.Faces) 
                                            if (face.FaceNormal.Normalize().IsAlmostEqualTo(dir) || face.FaceNormal.Normalize().IsAlmostEqualTo(-dir))
                                                faces.Add(face); 
                                        for (int j = 0; j < 2; j++)
                                        {
                                            XYZ point = spotline.GetEndPoint(j);
                                            foreach (PlanarFace face in faces)
                                            {
                                                IntersectionResult proj = face.Project(point);
                                                if (proj != null && Math.Round(proj.Distance*304.8) == 0)
                                                {
                                                    Attachment att = new Attachment
                                                    {
                                                        Origin = new XYZ(point.X, point.Y, Geom.Dims.ZBot),
                                                        Face = face,
                                                        Concrete = concrete
                                                    };
                                                    Attachments.Add(att);
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
        public List<XYZ> GetCIOrigins(PlanarFace face, XYZ startPoint)
        {
            List<XYZ> origins = new List<XYZ>();
            if (Geom.Solid != null)
            {
                double startZ = (Math.Round(Geom.Dims.ZBot * 304.8) + ReinfSettings.Default.ci_BottomAlign) / 304.8;
                double endZ = Geom.Dims.ZTop;
                for (double z = startZ; z <= endZ; z += ReinfSettings.Default.ci_Step)
                {
                    XYZ p0 = new XYZ(startPoint.X, startPoint.Y, z);
                    XYZ p1 = p0 + face.FaceNormal * ReinfSettings.Default.ci_SmallWallAccuracy / 304.8;
                    Line cutline = Line.CreateBound(p0, p1);
                    List<Curve> spotlines = Geom.Solid.IntersectWithCurve(cutline, null).ToList();
                    if (spotlines != null && spotlines.Count > 0) 
                    {
                        Line spotline = spotlines.First() as Line;
                        if (Math.Round(spotline.Length * 304.8) >= ReinfSettings.Default.ci_SmallWallAccuracy) origins.Add(p0);
                    }
                }
            }
            return origins;
        }
    }

    public class ColumnCache : RebarHostCache
    {
        public ColumnCache(Element elem) : base(elem)
        {
            Column = elem as FamilyInstance;
            Geom = new GeometryColumnCache(Column);
        }

        public FamilyInstance Column { get; set; }
    }

    public class BeamCache : RebarHostCache
    {
        public BeamCache(Element elem) : base(elem)
        {
            Beam = elem as FamilyInstance;
            Geom = new GeometryBeamCache(Beam);
        }

        public FamilyInstance Beam { get; set; }
    }

    public class SlabCache : RebarHostCache
    {
        // Конструкторы
        public SlabCache(Element elem) : base(elem) 
        {
            Slab = elem as Floor;
            Geom = new GeometrySlabCache(Slab);
            SupportLines = new SupportLinesData
            {
                WallsBottom = new List<Curve>(),
                WallsTop = new List<Curve>(),
                ColumnsBottom = new List<Curve>(),
                ColumnsTop = new List<Curve>()
            };
        }

        // Методы
        public void GetSupportLines(GeometryCache geomCache, Side side)
        {
            Transform transform1;
            Transform transform2 = null;
            Line cutLine = null;
            switch (side)
            {
                case Side.Bottom:
                    transform1 = Transform.CreateTranslation(-geomCache.Dirs.Z * 10 / 304.8);
                    transform2 = Transform.CreateTranslation(geomCache.Dirs.Z * 10 / 304.8);
                    cutLine = geomCache.Lines.CenterBot.CreateTransformed(transform1) as Line;
                    break;
                case Side.Top:
                    transform1 = Transform.CreateTranslation(geomCache.Dirs.Z * 10 / 304.8);
                    transform2 = Transform.CreateTranslation(-geomCache.Dirs.Z * 10 / 304.8);
                    cutLine = geomCache.Lines.CenterTop.CreateTransformed(transform1) as Line;
                    break;
            }
            if (cutLine != null && transform2 == null)
            {
                if (Geom.Solid != null) Geom.GetSolidData();
                List<Curve> spotLines = Geom.Solid.IntersectWithCurve(cutLine, null).ToList();
                foreach (Curve spotLine in spotLines)
                {
                    Curve supportLine = spotLine.CreateTransformed(transform2);
                    switch (side)
                    {
                        case Side.Bottom: SupportLines.AllBottom.Add(supportLine); break;
                        case Side.Top: SupportLines.AllTop.Add(supportLine); break;
                    }
                    if (geomCache is GeometryWallCache)
                        switch (side)
                        {
                            case Side.Bottom: SupportLines.WallsBottom.Add(supportLine); break;
                            case Side.Top: SupportLines.WallsTop.Add(supportLine); break;
                        }
                    else if (geomCache is GeometryColumnCache)
                        switch (side)
                        {
                            case Side.Bottom: SupportLines.ColumnsBottom.Add(supportLine); break;
                            case Side.Top: SupportLines.ColumnsTop.Add(supportLine); break;
                        }
                }
            }
        }

        // Структуры
        public struct SupportLinesData
        {
            public List<Curve> WallsBottom;
            public List<Curve> WallsTop;
            public List<Curve> ColumnsBottom;
            public List<Curve> ColumnsTop;
            public List<Curve> AllBottom;
            public List<Curve> AllTop;
        }

        // Свойства
        public Floor Slab { get; set; }
        public SupportLinesData SupportLines { get; set; }
    }

    
    
    

    public class RoomCache
    {
        //Поля
        private protected Document doc;

        //Конструкторы
        public RoomCache(Room room)
        {
            doc = room.Document;
            Room = room;
            Geom = new GeometryRoomCache(room);
            Decors = new RoomDecors
            {
                Walls = GetWallDecors(),
                Floor = GetCeilingOrFloorDecor(2, Side.Bottom) as Floor,
                Ceil = GetCeilingOrFloorDecor(2, Side.Top) as Ceiling,
            };

        }
 
        //Методы
        private Dictionary<ElementId, List<Wall>> GetWallDecors()
        {
            Dictionary<ElementId, List<Wall>> wallDecors = new Dictionary<ElementId, List<Wall>>();

            SpatialElementBoundaryOptions opt = new SpatialElementBoundaryOptions();
            

            IList<IList<BoundarySegment>> boundarySegmentSets = Room.GetBoundarySegments(opt).ToList();
            foreach (IList<BoundarySegment> boundarySegments in boundarySegmentSets)
            {
                List<double> test = (from segment in boundarySegments
                                     select segment.GetCurve().Length * 304.8).ToList();

                foreach (BoundarySegment segment in boundarySegments)
                {
                    Element elem = doc.GetElement(segment.ElementId);
                    if (elem is Wall && (elem as Wall).WallType.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString().StartsWith(ModelSettings.Default.wallDecorType_BeginsWith))
                    {
                        Wall wall = elem as Wall;
                        if (!wallDecors.Keys.Contains(wall.WallType.Id)) wallDecors[wall.WallType.Id] = new List<Wall> { wall };
                        else wallDecors[wall.WallType.Id].Add(wall);
                    }
                }
            }
            return wallDecors;
        }
        private CeilingAndFloor GetCeilingOrFloorDecor(double accuracy, Side side)
        {
            if (Geom.Solid == null) Geom.GetSolidData();
            List<PlanarFace> faces;
            switch(side)
            {
                case Side.Top: faces = Geom.Faces.Top; break;
                case Side.Bottom: faces = Geom.Faces.Bottom; break;
                default: return null;
            }

            foreach (PlanarFace face in faces)
            {
                List<CurveLoop> cls = face.GetEdgesAsCurveLoops().ToList();
                Solid catchSolid = GeometryCreationUtilities.CreateExtrusionGeometry(cls, face.FaceNormal, accuracy / 304.8);
                ElementFilter filter = new ElementIntersectsSolidFilter(catchSolid);
                FilteredElementCollector collector;
                switch (side)
                {
                    case Side.Top:
                        collector = new FilteredElementCollector(doc).OfClass(typeof(Ceiling)).WherePasses(filter);
                        foreach (Ceiling ceil in collector.Cast<Ceiling>())
                            if (doc.GetElement(ceil.GetTypeId()).get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString().StartsWith(ModelSettings.Default.floorDecorType_BeginsWith))
                                return ceil;
                        break;
                    case Side.Bottom:
                        collector = new FilteredElementCollector(doc).OfClass(typeof(Floor)).WherePasses(filter);
                        foreach (Floor floor in collector.Cast<Floor>())
                            if (floor.FloorType.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString().StartsWith(ModelSettings.Default.floorDecorType_BeginsWith))
                                return floor;
                        break;
                    default: return null;
                }
            }
            return null;
        }

        //Структуры
        public struct RoomDecors
        {
            public Dictionary<ElementId, List<Wall>> Walls { get; set; }
            public Floor Floor { get; set; }
            public Ceiling Ceil { get; set; }
        }
        public struct BoundaryStructure
        {
            public Dictionary<ElementId, List<Wall>> Walls { get; set; }
            public Dictionary<ElementId, List<FamilyInstance>> Columns { get; set; }
            public Floor Floor { get; set; }
            public Ceiling Ceil { get; set; }
        }

        //Свойства
        public Room Room { get; set; }
        public GeometryRoomCache Geom { get; set; }
        public RoomDecors Decors { get; set; }
        public BoundaryStructure Boundary { get; set; }
    }
    
#endregion



    #region SteelDetails

    public class CICache
    {
        private protected Document doc;

        public CICache(Element elem)
        {
            doc = elem.Document;
            CI = elem as FamilyInstance;
            Geom = new GeometryFamilyInstanceCache(CI);
            if (!(elem.GroupId == ElementId.InvalidElementId))
                CIGroupOrigin = ((doc.GetElement(elem.GroupId) as Group).Location as LocationPoint).Point;
            else
                CIGroupOrigin = null;
        }

        public FamilyInstance CI { get; set; }
        public GeometryCache Geom { get; set; }
        public XYZ CIGroupOrigin { get; set; }
    }

    #endregion

}
