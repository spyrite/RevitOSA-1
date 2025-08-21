using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using RevitOSA.Caching.GeometryCaching;
using RevitOSA.Caching.ReinforcementCaching;
using RevitOSA.FunctionalBase.Tools;
using static RevitOSA.Resources.RevitParameters;
using System;
using System.Collections.Generic;
using System.Linq;
using RevitOSA.Resources;
using System.Globalization;
using System.Resources;
using System.Collections;

using Line = Autodesk.Revit.DB.Line;
using Transform = Autodesk.Revit.DB.Transform;
using View = Autodesk.Revit.DB.View;
using Parameter = Autodesk.Revit.DB.Parameter;
using AnnSettings = RevitOSA.Properties.Annotations;
using ReinfSettings = RevitOSA.Properties.Reinforcement;
using ModelSettings = RevitOSA.Properties.Modelling;
using RevitOSA.FunctionalBase.Modelling;
using ElementParametersAssistant = RevitOSA.FunctionalBase.Tools.ElementParametersAssistant;
using Autodesk.Revit.DB.Architecture;

namespace RevitOSA.Caching.ElementCaching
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
    public class RebarHostCache
    {
        // Поля
        private protected Document doc;

        
        // Конструкторы
        private protected RebarHostCache() { }
        public RebarHostCache(Element elem)
        {
            doc = elem.Document;
            Elem = elem;
#if R2023
            IntId = elem.Id.IntegerValue;
#else
            IntId = (int)elem.Id.Value;
#endif
            PhaseId = elem.get_Parameter(BuiltInParameter.PHASE_CREATED).AsElementId();
            if (elem.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).HasValue) HostMark = elem.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).AsString();
            if (elem.get_Parameter(Guid.Parse(p_Identity_Zone)) != null) Zone = elem.get_Parameter(Guid.Parse(p_Identity_Zone)).AsString();
            if (elem.get_Parameter(Guid.Parse(p_Identity_Section)) != null) Section = elem.get_Parameter(Guid.Parse(p_Identity_Section)).AsString();
            if (ElementParametersAssistant.IsParameterExistAndHasValue(elem, pp_BClass)) BClass = elem.GetParameters(pp_BClass).First().AsString();
            if (RebarHostData.IsValidHost(elem)) ExistReinfData = RebarHostData.GetRebarHostData(elem);
            GetSheetSetNames();
            Geom = new GeometryCache(elem);
            PartitionIds = null;
            PartitionAttachments = null;
        }

        public Element Elem { get; set; }
        public int IntId { get; set; }
        public GeometryCache Geom { get; set; }
        public ReinforcementCache Reinf { get; set; }
        public string HostMark { get; set; }
        public ElementId PhaseId { get; set; }
        public string Zone { get; set; }
        public string Section { get; set; }
        public string BClass { get; set; }
        public AssemblyInstance AI { get; set; }
        public RebarHostData ExistReinfData { get; set; }
        public string SheetSetNames { get; set; }
        public List<ElementId> PartitionIds { get; set; }
        public List<Attachment> PartitionAttachments { get; set; }

        //public List<Attachment> LintelAttachments { get; set; }

        private void GetSheetSetNames()
        {
            if (Zone != null)
            {
                ResourceSet zonesAndSheetSets = ElemZoneToSheetSet.ResourceManager.GetResourceSet(CultureInfo.CurrentCulture, true, true);
                foreach (DictionaryEntry entry in zonesAndSheetSets)
                {
                    bool condition1 = entry.Key.ToString() == Zone;
                    bool condition2 = entry.Key.ToString() == Zone.Split(new string[] { " №" }, StringSplitOptions.None).First();
                    bool condition3 = entry.Key.ToString() == Zone.Split(new string[] { "_№" }, StringSplitOptions.None).First();
                    if (condition1 || condition2 || condition3)
                    {
                        SheetSetNames = entry.Value.ToString();
                        break;
                    }
                }
                if (SheetSetNames == null) SheetSetNames = "КЖ;КЖ.И";
            }
        }
        public List<Element> GetAttachedRebarHosts()
        {
            List<Element> attHosts = new List<Element>();
            foreach (PlanarFace face in Geom.Faces.All)
            {
                List<CurveLoop> cls = face.GetEdgesAsCurveLoops().ToList();
                Solid catchSolid = GeometryCreationUtilities.CreateExtrusionGeometry(cls, face.FaceNormal, 10 / 304.8);
                ElementFilter filter1 = new ElementLevelFilter(Geom.LvlIds.Base);
                ElementFilter filter2 = new ElementIntersectsSolidFilter(catchSolid);
                ElementFilter filter = new LogicalAndFilter(filter1, filter2);
                attHosts.AddRange(new FilteredElementCollector(doc).OfClass(Elem.GetType()).OfCategory(Elem.Category.BuiltInCategory).WherePasses(filter).ToElements().ToList());
            }


            return attHosts;
        }
        public void GetPartitionIds(List<Document> docs)
        {
            Solid catchSolid = GeometryTools.GetScaledSolid(Elem, 20);
            PartitionIds = new List<ElementId>();
            foreach (Document doc in docs) 
                PartitionIds.AddRange(new ExtractingTools.PartitionExtractor(doc, GeometryTools.GetSolidInTargetDoc(catchSolid, Elem.Document, doc)).ToElementIds());
        }
        public void GetPartitionAttachments(List<Document> docs)
        {
            if (Geom.Faces.Sides != null && PartitionIds != null && PartitionIds.Count > 0) 
            {
                PartitionAttachments = new List<Attachment>();
                foreach (PlanarFace face in Geom.Faces.Sides)
                {
                    List<CurveLoop> cls = face.GetEdgesAsCurveLoops().ToList();
                    Solid catchSolid = null;
                    try { catchSolid = GeometryCreationUtilities.CreateExtrusionGeometry(cls, face.FaceNormal, 50 / 304.8); }
                    catch { };
                    if (catchSolid != null) 
                    {
                        List<Element> partitions = new List<Element>();
                        foreach (Document doc in docs) partitions.AddRange(new ExtractingTools.PartitionExtractor(doc, PartitionIds,
                            GeometryTools.GetSolidInTargetDoc(catchSolid, Elem.Document, doc)).ToElements());
                        foreach (Element part in partitions)
                        {
                            PartitionCache pCache = new PartitionCache(part);
                            Transform transform = Transform.CreateTranslation(BasePoint.GetProjectBasePoint(part.Document).SharedPosition 
                                - BasePoint.GetProjectBasePoint(Elem.Document).SharedPosition);

                            List<XYZ> checkPoints = new List<XYZ>()
                            {
                                transform.OfPoint(pCache.Geom.Origins.CenterStartBottom - pCache.Geom.Dirs.X * 20 / 304.8 + pCache.Geom.Dirs.Z * 20/304.8),
                                transform.OfPoint(pCache.Geom.Origins.CenterEndBottom + pCache.Geom.Dirs.X * 20 / 304.8 + pCache.Geom.Dirs.Z * 20 / 304.8)
                            };
                            foreach (XYZ point in checkPoints)
                            {
                                ElementFilter filter = new BoundingBoxContainsPointFilter(point);
                                if (filter.PassesFilter(Elem))
                                {
                                    IntersectionResult proj = face.Project(point);
                                    if (proj != null) 
                                    {
                                        Attachment att = new Attachment()
                                        {
                                            Origin = new XYZ(proj.XYZPoint.X, proj.XYZPoint.Y, pCache.Geom.Dims.ZBot),
                                            Face = face,
                                            FaceH = (from line in cls.First().Cast<Line>()
                                                    where line.Direction.Normalize().IsAlmostEqualTo(pCache.Geom.Dirs.Z) || (-line.Direction.Normalize()).IsAlmostEqualTo(pCache.Geom.Dirs.Z)
                                                    select line.Length).ToList().Max(),
                                            PCache = pCache
                                        };
                                        att.LintelOrigins = GetLintelOriginsInPartitionAttachment(att);
                                        PartitionAttachments.Add(att);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
        /*public void GetLintelAttachments(List<Document> docs)
        {
            List<ElementId> allPartitonVoidIds = new List<ElementId>();
            
            foreach (ElementId partitionId in PartitionIds)
            {
                Document doc = GetElementIdDocument(docs, partitionId);
                List<ElementId> partitionVoidIds = doc.GetElement(partitionId).GetDependentElements(OpeningFilters.Union).ToList();
                if (partitionVoidIds.Count > 0) allPartitonVoidIds.AddRange(partitionVoidIds);
            }

            if (allPartitonVoidIds.Count > 0)
            {
                LintelAttachments = new List<Attachment>();
                foreach (PlanarFace face in Geom.Faces.Sides)
                {
                    List<CurveLoop> cls = face.GetEdgesAsCurveLoops().ToList();
                    Solid catchSolid = null;
                    try { catchSolid = GeometryCreationUtilities.CreateExtrusionGeometry(cls, face.FaceNormal.Normalize(), 250 / 304.8); }
                    catch { };
                    if (catchSolid != null)
                    {
                        ElementFilter filter = new ElementIntersectsSolidFilter(catchSolid);
                        List<Element> partitionVoids = new List<Element>();
                        foreach (Document doc in docs) partitionVoids.AddRange(new FilteredElementCollector(doc, allPartitonVoidIds).WherePasses(filter).ToElements().ToList());
                        if (partitionVoids.Count > 0)
                        {
                            foreach (Element elem in partitionVoids)
                            {
                                FamilyInstance partionVoid = elem as FamilyInstance;
                                VoidCache vCache = new VoidCache(partionVoid);

                                //TempGraphicTools.CreateLine(doc, vCache.Geom.Origins.CenterMiddleBottom, vCache.Geom.Origins.CenterMiddleTop, vCache.Geom.Dirs.Y);

                                IntersectionResult proj = face.Project(vCache.Geom.Origins.CenterMiddleTop);
                                if (proj != null)
                                {
                                    Attachment att = new Attachment()
                                    {
                                        Origin = proj.XYZPoint - vCache.Geom.Dirs.Z * 60 / 304.8,
                                        Face = face,
                                        PCache = new PartitionCache(vCache.Host)
                                    };
                                    LintelAttachments.Add(att);
                                }
                            }
                        }
                    }
                }
            }
        }*/

        public List<XYZ> GetPartitionCIOrigins(Attachment att)
        {
            List<XYZ> origins = new List<XYZ>();
            att.PCache.Geom.GetSolidData(doc);

            if (att.PCache.Geom.Solid != null)
            {
                double startZ = (Math.Round(att.PCache.Geom.Dims.ZBot * 304.8) + ReinfSettings.Default.ci_BottomAlign) / 304.8;// + Geom.BasePoint.Position.Z;
                double endZ = att.PCache.Geom.Dims.ZBot + att.FaceH;
                for (double z = startZ; z <= endZ; z += ReinfSettings.Default.ci_Step/304.8)
                {
                    XYZ p0 = new XYZ(att.Origin.X, att.Origin.Y, z);
                    XYZ p1 = p0 + att.Face.FaceNormal * (ReinfSettings.Default.ci_SmallWallAccuracy + 20) / 304.8;
                    Line cutline = Line.CreateBound(p0, p1);

                    List<Curve> spotlines = att.PCache.Geom.Solid.IntersectWithCurve(cutline, null).ToList();
                    if (spotlines != null && spotlines.Count > 0)
                    {
                        Line spotline = spotlines.First() as Line;
                        if (Math.Round(spotline.Length * 304.8) >= ReinfSettings.Default.ci_SmallWallAccuracy) origins.Add(p0);
                    }
                }
            }
            return origins;
        }

        private List<XYZ> GetLintelOriginsInPartitionAttachment(Attachment att)
        {
            List<XYZ> lintelOrigins = new List<XYZ>();

            /*List<CurveLoop> cls = att.Face.GetEdgesAsCurveLoops().ToList();
            Solid catchSolid = null;
            try { catchSolid = GeometryCreationUtilities.CreateExtrusionGeometry(cls, att.Face.FaceNormal.Normalize(), 250 / 304.8); }
            catch { };
            if (catchSolid != null)
            {
                ElementFilter filter = new ElementIntersectsSolidFilter(catchSolid);
                List<FamilyInstance> voids = att.PCache.Voids.FindAll(elem => filter.PassesFilter(elem)).Cast<FamilyInstance>().ToList();
                
                foreach (Element partitionVoid in voids)
                {
                    VoidCache vCache = new VoidCache(partitionVoid);
                    IntersectionResult proj = att.Face.Project(vCache.Geom.Origins.CenterMiddleTop);
                    if (proj != null) lintelOrigins.Add(proj.XYZPoint - vCache.Geom.Dirs.Z * 60 / 304.8);
                }
            }*/

            foreach (Element elem in att.PCache.Voids)
            {
                VoidCache vCache = new VoidCache(elem);
                List<XYZ> points = new List<XYZ> { vCache.Geom.Origins.CenterStartTop, vCache.Geom.Origins.CenterEndTop };
                foreach (XYZ point in points)
                {
                    IntersectionResult proj = att.Face.Project(point);
                    if (proj != null && Math.Round(proj.Distance*304.8) <= 250)
                    {
                        lintelOrigins.Add(proj.XYZPoint - vCache.Geom.Dirs.Z * 60 / 304.8);
                        break;
                    }
                }
            }    

            return lintelOrigins;
        }

        /*private Document GetElementIdDocument(List<Document> docs, ElementId id)
        {
            foreach (Document doc in docs) if (doc.GetElement(id) != null) return doc;
            return null;
        }*/
    }

    public class WallCache : RebarHostCache
    {
        // Конструкторы
        public WallCache(Element elem) : base(elem)
        {
            Wall = elem as Wall;
            Geom = new GeometryWallCache(Wall);
            Reinf = new ReinforcementWallCache(Wall);

            CompoundStructure compoundStructure = Wall.WallType.GetCompoundStructure();
            if (compoundStructure != null)
            {
                Layers = compoundStructure.GetLayers().ToList();
                Material material = doc.GetElement(Wall.WallType.GetCompoundStructure().GetLayers().ToList().First().MaterialId) as Material;
                if (ElementParametersAssistant.IsParameterExistAndHasValue(material, pp_BClass))
                {
                    Parameter par = material.GetParameters(pp_BClass).First();
                    switch (par.StorageType) 
                    {
                        case StorageType.Integer: 
                            BClass = "B" + par.AsInteger().ToString(); 
                            break;
                        case StorageType.Double:
                            BClass = "B" + par.AsDouble().ToString();
                            break;
                        case StorageType.String:
                            BClass = par.AsString();
                            break;
                    }
                }
            }
        }

        // Методы
        public void AnalyzeForSubCaches()
        {
            // Поиск вышележащих элементов, распределение
            if (Geom.Solid == null) Geom.GetSolidData();
            List<RebarHostCache> allUpperHostCaches = ExtractingTools.GetNearestHostCaches(Geom, Geom.Faces.Top, Side.Top, 500 / 304.8);
            UpperSlabCaches = new List<SlabCache>();
            UpperWallCaches = new List<WallCache>();
            UpperColumnCaches = new List<ColumnCache>();
            foreach (RebarHostCache hostCache in allUpperHostCaches)
            {
                switch (hostCache.GetType().Name)
                {
                    case "SlabCache": UpperSlabCaches.Add(hostCache as SlabCache); break;
                    case "WallCache": UpperWallCaches.Add(hostCache as WallCache); break;
                    case "ColumnCache": UpperColumnCaches.Add(hostCache as ColumnCache); break;
                }
            }

            // Поиск нижележащих элементов
            List<RebarHostCache> allLowerHostCaches = ExtractingTools.GetNearestHostCaches(Geom, Geom.Faces.Bottom, Side.Bottom, 500 / 304.8);

            // Поиск пересечений, окончаний, деление на регионы
            Intersections = ExtractingTools.GetWallIntersectionCaches(Geom as GeometryWallCache);
            Ends = ExtractingTools.GetWallEndCaches(Geom as GeometryWallCache);
            Regions = GetWallRegionCaches();

            // Деление каждого региона вышележащими элементами
            for (int i = 0; i < Regions.Count; i++)
            {
                RegionCache regionCache = Regions[i];
                List<RegionCache> splittedRegionCaches = new List<RegionCache>();
                List<RebarHostCache> upperHostCaches = regionCache.GetNearestHostCaches(allUpperHostCaches, Side.Top, 500 / 304.8);
                foreach (RebarHostCache upperHostCache in upperHostCaches)
                {
                    WallSubCaches upperSubCaches = regionCache.SplitByAnotherHost(upperHostCache);
                    splittedRegionCaches.AddRange(upperSubCaches.Regions);
                    if (splittedRegionCaches.Count > 0)
                    {
                        Regions.RemoveAt(i);
                        Regions.InsertRange(i, splittedRegionCaches);
                    }
                    Ends.AddRange(upperSubCaches.Ends);
                    Intersections.AddRange(upperSubCaches.Intersections);
                }
            }

            // Деление каждого региона нижележащими элементами
            for (int i = 0; i < Regions.Count; i++)
            {
                RegionCache regionCache = Regions[i];
                List<RegionCache> splittedRegionCaches = new List<RegionCache>();
                List<RebarHostCache> lowerHostCaches = regionCache.GetNearestHostCaches(allLowerHostCaches, Side.Bottom, 500 / 304.8);
                foreach (RebarHostCache lowerHostCache in lowerHostCaches)
                {
                    WallSubCaches lowerSubCaches = regionCache.SplitByAnotherHost(lowerHostCache);
                    splittedRegionCaches.AddRange(lowerSubCaches.Regions);
                    if (splittedRegionCaches.Count > 0)
                    {
                        Regions.RemoveAt(i);
                        Regions.InsertRange(i, splittedRegionCaches);
                    }
                    Ends.AddRange(lowerSubCaches.Ends);
                    Intersections.AddRange(lowerSubCaches.Intersections);
                }
            }
        }
        public void GetVoidCaches()
        {
            List<VoidCache> voidCaches = ExtractingTools.ExtractVoidCaches(Elem);
            Voids = (from voidCache in voidCaches
                     where !voidCache.IsOpening
                     select voidCache).ToList();
        }

        private List<RegionCache> GetWallRegionCaches()
        {
            // Инициализация
            List<RegionCache> regionCaches = new List<RegionCache>();
            List<XYZ> newWallRegionsPoints = new List<XYZ>();

            // Деление на регионы окончаниями и пересечениями
            newWallRegionsPoints.AddRange(GetWallRegionsPointsFromEnds());
            newWallRegionsPoints.AddRange(GetWallRegionsPointsFromIntersections());
            newWallRegionsPoints = newWallRegionsPoints.OrderBy(point => point, new Sorting.XYZCoordsComparer()).ToList();
            for (int i = 1; i < newWallRegionsPoints.Count - 1; i += 2)
            {
                RegionCache regionCache = new RegionCache(Geom as GeometryWallCache, newWallRegionsPoints[i], newWallRegionsPoints[i + 1]);
                regionCaches.Add(regionCache);
            }

            // Деление регионов на регионы отвестиями и проёмами, прилегающими к нижней части
            List<XYZ> wallRegionsPointsFromVoids = GetWallRegionsPointsFromVoids().OrderBy(point => point, new Sorting.XYZCoordsComparer()).ToList();
            for (int i = 0; i < regionCaches.Count; i++)
            {
                RegionCache regionCache = regionCaches[i];
                List<XYZ> splitPoints = GeometryTools.GetFilteredPointsInSightOfHostCache(wallRegionsPointsFromVoids, regionCache.Geom);
                if (splitPoints.Count > 0)
                {
                    List<RegionCache> splittedRegionCaches = regionCache.SplitByPoints(splitPoints);
                    if (splittedRegionCaches != null)
                    {
                        regionCaches.RemoveAt(i);
                        regionCaches.InsertRange(i, splittedRegionCaches);
                    }
                }
            }

            return regionCaches;
        }
        private protected List<XYZ> GetWallRegionsPointsFromEnds()
        {
            List<XYZ> regionsPoints = new List<XYZ>();
            if (Ends == null) Ends = ExtractingTools.GetWallEndCaches(Geom as GeometryWallCache);
            foreach (EndCache end in Ends)
            {
                if (end != null)
                {
                    List<XYZ> splitPoints = new List<XYZ>
                    {
                        end.Geom.Origins.CenterStartBottom,
                        end.Geom.Origins.CenterEndBottom
                    };
                    regionsPoints.AddRange(splitPoints);
                }
            }
            regionsPoints = regionsPoints.OrderBy(point => point, new Sorting.XYZCoordsComparer()).ToList();
            return regionsPoints;
        }
        private protected List<XYZ> GetWallRegionsPointsFromIntersections()
        {
            List<XYZ> regionsPoints = new List<XYZ>();
            if (Intersections == null) Intersections = ExtractingTools.GetWallIntersectionCaches(Geom as GeometryWallCache);
            foreach (IntersectionCache intersection in Intersections)
            {
                List<XYZ> splitPoints = new List<XYZ>
                {
                    intersection.Geom.Origins.CenterStartBottom,
                    intersection.Geom.Origins.CenterEndBottom
                };
                regionsPoints.AddRange(splitPoints);
            }
            regionsPoints = regionsPoints.OrderBy(point => point, new Sorting.XYZCoordsComparer()).ToList();
            return regionsPoints;
        }
        private protected List<XYZ> GetWallRegionsPointsFromVoids()
        {
            List<XYZ> regionsPoints = new List<XYZ>();
            if (Reinf.Anchors == null) Reinf.GetAnchors(Geom);
            if (Voids == null) GetVoidCaches();
            foreach (VoidCache voidCache in Voids)
            {
                double offsetVoidBot = voidCache.Geom.GetOffsetFromWallBottom();
                Plane planeVoidBot = Plane.CreateByOriginAndBasis(voidCache.Geom.Origins.CenterMiddleBottom, Geom.Dirs.X, Geom.Dirs.Y);
                double maxAnchorLengthUnderVoid = 0;
                foreach (RebarAnchorCache anchorCache in Reinf.Anchors)
                {
                    foreach (RebarAnchorCache.AnchorPartData anchorPartData in anchorCache.AnchorPartDatas)
                    {
                        planeVoidBot.Project(anchorPartData.BottomPoint, out UV uv, out _);
                        if ((uv.U >= -voidCache.Geom.Dims.L / 2 & uv.U <= voidCache.Geom.Dims.L / 2)
                            && anchorPartData.Length > maxAnchorLengthUnderVoid)
                            maxAnchorLengthUnderVoid = anchorPartData.Length;
                    }
                }
                if (Math.Round(offsetVoidBot * 304.8) < Math.Round((maxAnchorLengthUnderVoid + ReinfSettings.Default.reinf_Walls_RebarCover_Edge) * 304.8))
                {
                    regionsPoints.Add(voidCache.Geom.Origins.CenterStartBottom);
                    regionsPoints.Add(voidCache.Geom.Origins.CenterEndBottom);
                }
            }
            regionsPoints = regionsPoints.OrderBy(point => point, new Sorting.XYZCoordsComparer()).ToList();
            return regionsPoints;
        }

        // Подклассы
        public class RegionCache : RebarHostCache
        {
            // Поля
            private protected GeometryWallCache geomWallCache;

            // Конструкторы
            public RegionCache(GeometryWallCache geomWallCache, XYZ startPoint, XYZ endPoint)
            {
                this.geomWallCache = geomWallCache;
                Geom = new GeometryWallCache.RegionCache(geomWallCache, startPoint, endPoint);
                Reinf = new ReinforcementWallCache.RegionCache(geomWallCache.Elem as Wall);
            }

            // Методы
            public List<RebarHostCache> GetNearestHostCaches(List<RebarHostCache> hostCacheCandidates, Side side, double deep)
            {
                // Инициализация
                List<RebarHostCache> nearestHostCaches = new List<RebarHostCache>();
                if (Geom.Solid == null) Geom.GetSolidData();
                List<PlanarFace> faces = new List<PlanarFace>();
                switch (side)
                {
                    case Side.Top: faces = Geom.Faces.Top; break;
                    case Side.Bottom: faces = Geom.Faces.Bottom; break;
                    default: return nearestHostCaches;
                }

                // Поиск прилегающих (ближайших) хостов
                foreach (PlanarFace face in faces)
                {
                    Solid catchSolid = GeometryCreationUtilities.CreateExtrusionGeometry(face.GetEdgesAsCurveLoops(), face.FaceNormal, deep);
                    ElementFilter filter = new ElementIntersectsSolidFilter(catchSolid);
                    nearestHostCaches.AddRange(from hostCache in hostCacheCandidates
                                               where filter.PassesFilter(hostCache.Elem)
                                               select hostCache);
                }
                return nearestHostCaches;
            }
            public WallSubCaches SplitByAnotherHost(RebarHostCache anotherHostCache)
            {
                // Инициализация
                WallSubCaches data = new WallSubCaches
                {
                    Ends = new List<EndCache>(),
                    Intersections = new List<IntersectionCache>(),
                    Regions = new List<RegionCache>(),
                };
                List<XYZ> splitPoints = new List<XYZ>();
                Plane planeRegionBot = Plane.CreateByOriginAndBasis(Geom.Origins.CenterMiddleBottom, Geom.Dirs.X, Geom.Dirs.Y);

                switch (anotherHostCache.GetType().Name)
                {
                    case "WallCache":
                        // Деление региона на регионы окончаниями и пересечениями другой стены
                        WallCache anotherWallCache = anotherHostCache as WallCache;
                        splitPoints = new List<XYZ>();
                        splitPoints.AddRange(anotherWallCache.GetWallRegionsPointsFromEnds());
                        splitPoints.AddRange(anotherWallCache.GetWallRegionsPointsFromIntersections());
                        splitPoints = GeometryTools.GetFilteredPointsInSightOfHostCache(splitPoints, Geom);
                        if (splitPoints.Count > 0)
                        {
                            splitPoints = (from point in splitPoints
                                           select GeometryTools.ProjectPointOntoPlane(planeRegionBot, point)).ToList();
                            List<XYZ> newWallRegionsPoints = new List<XYZ> { Geom.Origins.CenterStartBottom, Geom.Origins.CenterEndBottom };
                            newWallRegionsPoints.AddRange(splitPoints);
                            newWallRegionsPoints = newWallRegionsPoints.OrderBy(point => point, new Sorting.XYZCoordsComparer()).ToList();
                            for (int i = 0; i < newWallRegionsPoints.Count - 1; i += 2)
                            {
                                RegionCache regionCache = new RegionCache(Geom as GeometryWallCache, newWallRegionsPoints[i], newWallRegionsPoints[i + 1]);
                                data.Regions.Add(regionCache);
                            }

                            // Деление регионов на регионы отвестиями и проёмами, прилегающими к нижней части
                            List<XYZ> wallRegionsPointsFromVoids = anotherWallCache.GetWallRegionsPointsFromVoids().OrderBy(point => point, new Sorting.XYZCoordsComparer()).ToList();
                            for (int i = 0; i < data.Regions.Count; i++)
                            {
                                RegionCache regionCache = data.Regions[i];
                                splitPoints = GeometryTools.GetFilteredPointsInSightOfHostCache(wallRegionsPointsFromVoids, regionCache.Geom);
                                if (splitPoints.Count > 0)
                                {
                                    List<RegionCache> splittedRegionCaches = regionCache.SplitByPoints(splitPoints);
                                    if (splittedRegionCaches != null)
                                    {
                                        data.Regions.RemoveAt(i);
                                        data.Regions.InsertRange(i, splittedRegionCaches);
                                    }
                                }
                            }
                        }

                        // Добавление окончаний с другой стены
                        foreach (EndCache anotherEndCache in anotherWallCache.Ends)
                        {
                            planeRegionBot.Project(anotherEndCache.Geom.Origins.CenterStartBottom, out UV uv, out _);
                            if (uv.U > -Geom.Dims.L / 2 & uv.U < Geom.Dims.L / 2)
                            {
                                XYZ origin = GeometryTools.ProjectPointOntoPlane(planeRegionBot, anotherEndCache.Geom.Origins.CenterStartBottom);
                                EndCache endCache = new EndCache(geomWallCache, origin, anotherEndCache.Geom.Dirs.X);
                                data.Ends.Add(endCache);
                            }
                        }

                        // Добавление пересечений с другой стены
                        foreach (IntersectionCache anotherIntersectionCache in anotherWallCache.Intersections)
                        {
                            planeRegionBot.Project(anotherIntersectionCache.Geom.Origins.CenterMiddleBottom, out UV uv, out _);
                            if (uv.U > -Geom.Dims.L / 2 & uv.U < Geom.Dims.L / 2)
                            {
                                XYZ origin = GeometryTools.ProjectPointOntoPlane(planeRegionBot, anotherIntersectionCache.Geom.Origins.CenterMiddleBottom);
                                IntersectionCache intersectionCache = new IntersectionCache(geomWallCache, null, origin);
                                intersectionCache.Geom.Dims = anotherIntersectionCache.Geom.Dims;
                                intersectionCache.Geom.Dirs = anotherIntersectionCache.Geom.Dirs;
                                data.Intersections.Add(intersectionCache);
                            }
                        }
                        return data;

                    case "ColumnCache":
                        ColumnCache anotherColumnCache = anotherHostCache as ColumnCache;
                        splitPoints = new List<XYZ>
                        {
                            anotherColumnCache.Geom.Origins.CenterStartBottom,
                            anotherColumnCache.Geom.Origins.CenterEndBottom
                        };
                        splitPoints = GeometryTools.GetFilteredPointsInSightOfHostCache(splitPoints, Geom);
                        if (splitPoints.Count > 0)
                        {
                            splitPoints = (from point in splitPoints
                                           select GeometryTools.ProjectPointOntoPlane(planeRegionBot, point)).ToList();
                            data.Regions = SplitByPoints(splitPoints);
                        }
                        return data;

                    default: return data;
                }
            }
            public List<RegionCache> SplitByPoints(List<XYZ> splitPoints)
            {
                List<RegionCache> regionCaches = new List<RegionCache>();
                splitPoints.Add(Geom.Origins.CenterStartBottom);
                splitPoints.Add(Geom.Origins.CenterEndBottom);
                splitPoints = splitPoints.OrderBy(point => point, new Sorting.XYZCoordsComparer()).ToList();

                for (int j = 0; j < splitPoints.Count - 1; j++)
                    regionCaches.Add(new RegionCache(Geom as GeometryWallCache, splitPoints[j], splitPoints[j + 1]));

                if (regionCaches.Count > 1) return regionCaches;
                else return null;
            }

            // Свойства
            public List<SlabCache> UpperSlabCaches { get; set; }
            public List<WallCache> UpperWallCaches { get; set; }
            public List<ColumnCache> UpperColumnCaches { get; set; }
        }
        public class IntersectionCache : RebarHostCache
        {
            // Конструкторы
            public IntersectionCache(GeometryWallCache geomWallCache, List<GeometryCache> attachedGeometryCaches, XYZ origin)
            {
                doc = geomWallCache.Elem.Document;
                Geom = new GeometryWallCache.IntersectionCache(geomWallCache, attachedGeometryCaches, origin);
                Reinf = new ReinforcementWallCache.IntersectionCache(geomWallCache.Elem as Wall);
            }

            // Свойства
            public List<SlabCache> UpperSlabCaches { get; set; }
            public List<WallCache> UpperWallCaches { get; set; }
            public List<ColumnCache> UpperColumnCaches { get; set; }
        }
        public class EndCache : RebarHostCache
        {
            // Конструкторы
            public EndCache(GeometryWallCache geomWallCache, XYZ origin, XYZ xDir)
            {
                doc = geomWallCache.Elem.Document;
                Geom = new GeometryWallCache.EndCache(geomWallCache, origin, xDir);
                Reinf = new ReinforcementWallCache.EndCache(geomWallCache.Elem as Wall);
            }

            // Свойства
            public List<SlabCache> UpperSlabCaches { get; set; }
            public List<WallCache> UpperWallCaches { get; set; }
            public List<ColumnCache> UpperColumnCaches { get; set; }
        }

        // Свойства
        public Wall Wall { get; set; }
        public List<CompoundStructureLayer> Layers { get; set; }
        public List<RegionCache> Regions { get; set; }
        public List<IntersectionCache> Intersections { get; set; }
        public List<EndCache> Ends { get; set; }
        public List<VoidCache> Voids { get; set; }
        public List<SlabCache> UpperSlabCaches { get; set; }
        public List<WallCache> UpperWallCaches { get; set; }
        public List<ColumnCache> UpperColumnCaches { get; set; }
    }

    public class PartitionCache : RebarHostCache
    {
        public PartitionCache(Element elem) : base(elem) 
        {
            Partition = elem as Wall;
            Geom = new GeometryWallCache(Partition);
            Attachments = null;
            AttachedConcretes = null;
            Voids = (from id in (elem as Wall).FindInserts(false, false, false, false)
                     where doc.GetElement(id).Category.BuiltInCategory == BuiltInCategory.OST_Windows || doc.GetElement(id).Category.BuiltInCategory == BuiltInCategory.OST_Doors
                     select doc.GetElement(id)).ToList();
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

    public class VoidCache
    {
        //Поля
        private protected Document doc;

        //Конструкторы
        public VoidCache(Element elem)
        {
            Elem = elem as FamilyInstance;
            ElemType = (elem as FamilyInstance).Symbol;
            Host = (elem as FamilyInstance).Host;
            HostCache = null;
            Geom = new GeometryVoidCache(Elem);
            Reinf = new ReinforcementVoidCache(Elem);

            if (ElemType.FamilyName.Contains("Отверстие")
                || ElemType.FamilyName.Contains("Ниша"))
                IsOpening = true;
            else IsOpening = false;
        }

        //Методы
        public void GetAttachedElemsForWallVoid(double catchDstX, double catchDstZ)
        {
            if (Host is Wall)
            {
                doc = Host.Document;
                AttachedElements attElems = new AttachedElements();
                if (Geom.Solid == null) Geom.GetWallVoidSolid(HostCache as WallCache);
                if (Geom.Solid != null)
                {
                    foreach (PlanarFace face in Geom.Faces.FrontContour)
                    {
                        double catchDst = catchDstZ;
                        //double offsetX = catchDstX;
                        //double offsetY = 0;

                        if (face.FaceNormal.IsAlmostEqualTo(Geom.Dirs.X) || face.FaceNormal.IsAlmostEqualTo(-Geom.Dirs.X))
                        {
                            catchDst = catchDstX;
                            //offsetX = 0;
                            //offsetY = catchDstZ;
                        }
                            
                        List<CurveLoop> cls = face.GetEdgesAsCurveLoops().ToList();
                        Solid catchSolid = GetExtendedSolidFromFace(face, 0, 0, catchDst, false);
                        if (catchSolid != null)
                        {
                            List<Element> catchedConcreteElems = (from elem in new ExtractingTools.ConcreteExtractor(doc, catchSolid).ToElements()
                                                                  where elem.Id != Host.Id
                                                                  select elem).ToList();

                            if (face.FaceNormal.IsAlmostEqualTo(Geom.Dirs.Z)) attElems.OnTop = catchedConcreteElems;
                            else if (face.FaceNormal.IsAlmostEqualTo(-Geom.Dirs.Z)) attElems.OnBottom = catchedConcreteElems;
                            else if (face.FaceNormal.IsAlmostEqualTo(-Geom.Dirs.X)) attElems.OnLeft = catchedConcreteElems;
                            else if (face.FaceNormal.IsAlmostEqualTo(Geom.Dirs.X)) attElems.OnRight = catchedConcreteElems;
                        };
                    }
                }
                AttachedElems = attElems;
            }
        }
        public Solid GetSolidAroundVoid(double dstX, double dstY)
        {
            if (HostCache.Geom.Solid == null) HostCache.Geom.GetSolidData();
            if (HostCache.Geom.Solid != null) 
            {
                Solid solid1 = SolidUtils.Clone(HostCache.Geom.Solid);
                Solid solid2 = GetExtendedSolidFromFace(Geom.Faces.SideLong.First(), dstX, dstY, HostCache.Geom.Dims.T, true);
                Solid solidAroundVoid = BooleanOperationsUtils.ExecuteBooleanOperation(solid1, solid2, BooleanOperationsType.Intersect);

                List<Element> attElems = new List<Element>();
                if (AttachedElems.OnTop != null && AttachedElems.OnTop.Count > 0) attElems.AddRange(AttachedElems.OnTop);
                if (AttachedElems.OnLeft != null && AttachedElems.OnLeft.Count > 0) attElems.AddRange(AttachedElems.OnLeft);
                if (AttachedElems.OnRight != null && AttachedElems.OnRight.Count > 0) attElems.AddRange(AttachedElems.OnRight);
                foreach (Element elem in attElems)
                {
                    GeometryCache geom = new GeometryCache(elem);
                    geom.GetSolidData();
                    Solid solid = BooleanOperationsUtils.ExecuteBooleanOperation(solid2, geom.Solid, BooleanOperationsType.Intersect);
                    BooleanOperationsUtils.ExecuteBooleanOperationModifyingOriginalSolid(solidAroundVoid, solid, BooleanOperationsType.Union);
                }
                return solidAroundVoid;
            }
            return null;
        }
        public FamilySymbol GetVoidTypeFromFamily(Document doc, int familyIntId)
        {
#if R2023
            Family fam = doc.GetElement(new ElementId(familyIntId)) as Family;
#else
            Family fam = doc.GetElement(new ElementId((long)familyIntId)) as Family;
#endif
            if (fam != null)
            {
                FamilySymbol voidType = null;
                double voidTypeH = Math.Round(Geom.Dims.H * 304.8);
                double voidTypeB = Math.Round(Geom.Dims.B * 304.8);

                List<FamilySymbol> syms = (from id in fam.GetFamilySymbolIds()
                                           select doc.GetElement(id) as FamilySymbol).ToList();
                foreach (FamilySymbol sym in syms)
                {
                    List<Parameter> pars = GetHBParameters(sym);
                    double symH = Math.Round(pars.First().AsDouble() * 304.8);
                    double symB = Math.Round(pars.Last().AsDouble() * 304.8);
                    if (symH == voidTypeH && symB == voidTypeB)
                    {
                        voidType = sym;
                        break;
                    }
                }
                if (voidType == null)
                {
                    string voidTypeName = voidTypeB.ToString() + "x" + voidTypeH.ToString() + "(h)";
                    voidType = syms.Last().Duplicate(voidTypeName) as FamilySymbol;
                    List<Parameter> pars = GetHBParameters(voidType);
                    pars.First().Set(Geom.Dims.H);
                    pars.Last().Set(Geom.Dims.B);
                }

                return voidType;
            }
            return null;
        }
        public static FamilySymbol GetOpeningTypeFromFamily(Document doc, int familyIntId)
        {
#if R2023
            Family fam = doc.GetElement(new ElementId(familyIntId)) as Family;
#else
            Family fam = doc.GetElement(new ElementId((long)familyIntId)) as Family;
#endif
            if (fam != null)
            {
                List<FamilySymbol> syms = (from id in fam.GetFamilySymbolIds()
                                           select doc.GetElement(id) as FamilySymbol).ToList();
                FamilySymbol openingType = (from sym in syms
                                            where sym.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString() == "Стандарт"
                                            select sym).FirstOrDefault();
                if (openingType == null) openingType = syms.Last().Duplicate("Стандарт") as FamilySymbol;
                return openingType;
            }
            return null;
        }
        public double GetRemaningOfWallHeight()
        {
            if (HostCache == null) HostCache = new WallCache(Host);
            double remaning = HostCache.Geom.Dims.ZTop - Geom.Dims.ZTop;
            return remaning;
        }
        public Solid GetWallRegionSolid()
        {
            if (HostCache == null) HostCache = new WallCache(Host);
            XYZ p0 = Geom.Origins.CenterMiddleBottom + Geom.Dirs.Z * 10 / 304.8 - Geom.Dirs.X * (Geom.Dims.B / 2 + 10 / 304.8);
            XYZ p1 = Geom.Origins.CenterMiddleBottom + Geom.Dirs.Z * 10 / 304.8 + Geom.Dirs.X * (Geom.Dims.B / 2 * 10 / 304.8);
            Line cutLine = Line.CreateBound(p0, p1);
            foreach (WallCache.RegionCache regionCache in (HostCache as WallCache).Regions)
            {
                if (regionCache.Geom.Solid == null) regionCache.Geom.GetSolidData();
                List<Curve> spotLines = regionCache.Geom.Solid.IntersectWithCurve(cutLine, null).ToList();
                if (spotLines.Count > 0) return regionCache.Geom.Solid;
            }
            return null;
        }


        private List<Parameter> GetHBParameters(FamilySymbol sym)
        {
            List<Parameter> pars = new List<Parameter>();

            Parameter parH = null;
            if (sym.get_Parameter(new Guid(p_Dims_Height)) != null) parH = sym.get_Parameter(new Guid(p_Dims_Height));
            else if (sym.get_Parameter(BuiltInParameter.GENERIC_HEIGHT) != null) parH = sym.get_Parameter(BuiltInParameter.GENERIC_HEIGHT);
            else if (sym.get_Parameter(BuiltInParameter.FAMILY_ROUGH_HEIGHT_PARAM) != null) parH = sym.get_Parameter(BuiltInParameter.FAMILY_ROUGH_HEIGHT_PARAM);
            pars.Add(parH);

            Parameter parB = null;
            if (sym.get_Parameter(new Guid(p_Dims_Width)) != null) parB = sym.get_Parameter(new Guid(p_Dims_Width));
            else if (sym.get_Parameter(BuiltInParameter.DOOR_WIDTH) != null) parH = sym.get_Parameter(BuiltInParameter.DOOR_WIDTH);
            else if (sym.get_Parameter(BuiltInParameter.FAMILY_ROUGH_WIDTH_PARAM) != null) parH = sym.get_Parameter(BuiltInParameter.FAMILY_ROUGH_WIDTH_PARAM);
            pars.Add(parH);

            return pars;
        }
        private Solid GetExtendedSolidFromFace(PlanarFace face, double dstX, double dstY, double extrudeDst, bool inversed)
        {
            if (Geom.Solid == null) Geom.GetSolidData();
            if (Geom.Solid != null)
            {
                XYZ xDir = Geom.Dirs.X;
                XYZ yDir = Geom.Dirs.Y;
                if (Host is Wall) yDir = Geom.Dirs.Z;

                List<CurveLoop> cls = face.GetEdgesAsCurveLoops().ToList();
                List<CurveLoop> newCLs = new List<CurveLoop>();
                foreach (CurveLoop cl in cls) 
                {
                    XYZ clNormal = cl.GetPlane().Normal;
                    List<double> offsetDsts = new List<double>();
                    foreach (Curve curve in cl)
                    {
                        if (curve is Line)
                        {
                            Line line = curve as Line;
                            XYZ lineYDir = line.Direction.CrossProduct(clNormal);
                            if (lineYDir.IsAlmostEqualTo(xDir) || lineYDir.IsAlmostEqualTo(-xDir)) offsetDsts.Add(dstX);
                            else if (lineYDir.IsAlmostEqualTo(yDir) || lineYDir.IsAlmostEqualTo(-yDir)) offsetDsts.Add(dstY);
                            else offsetDsts.Add(0);
                        }
                        else offsetDsts.Add(0);
                    }
                    CurveLoop newCL = CurveLoop.CreateViaOffset(cl, offsetDsts, clNormal);
                    newCLs.Add(newCL);
                }
                XYZ extrudeDir = face.FaceNormal;
                if (inversed) extrudeDir = -face.FaceNormal;
                Solid solid = GeometryCreationUtilities.CreateExtrusionGeometry(newCLs, extrudeDir, extrudeDst);
                return solid;
            }
            return null;
        }

        //Свойства
        public GeometryVoidCache Geom { get; set; }
        public ReinforcementVoidCache Reinf { get; set; }
        public FamilyInstance Elem { get; set; }
        public FamilySymbol ElemType { get; set; }
        public Element Host { get; set; }
        public RebarHostCache HostCache { get; set; }
        public AttachedElements AttachedElems { get; set; }
        public LintelCache LintelCache { get; set; }
        public bool IsOpening { get; private set; }
    }
    
    public class LintelCache
    {
        //Поля
        private protected Document doc;
        private protected static List<RevitLinkInstance> links;
        private protected LintelElementData lintelElementData;
        
        public static FilteredElementCollector linkCollector;

        //Конструкторы

        public LintelCache(VoidCache voidCache)
        {
            doc = voidCache.Elem.Document;
            if (linkCollector == null)
            {
                linkCollector = new FilteredElementCollector(doc).OfClass(typeof(RevitLinkInstance));
                foreach (string sheetSetName in new List<string> { "КЖ" })
                {
                    links = (from link in linkCollector
                             where (link.Name.Contains(sheetSetName) && (link as RevitLinkInstance).GetLinkDocument() != null)
                             select link as RevitLinkInstance).ToList();
                    if (links != null && links.Count > 0) break;
                }
            }    

            VoidCache = voidCache;
            WCache = new WallCache (VoidCache.Elem.Host);

            CornerElementsData = new LintelCornerElementsData
            {
                PlatesAlign = 5 / 304.8,
                PlatesStep = 400 / 304.8,
                PlatesN = (int)Math.Floor((VoidCache.Geom.Dims.B - 80/304.8) / (400 / 304.8)) + 1,
                PlateL = WCache.Geom.Dims.T - 10 / 304.8,
                PlateB = 80 / 304.8,
                PlateT = 4 / 304.8
            };

            ElementsPlacementData = new Dictionary<string, double>
            {
                { "Перемычка 1_Привязка снаружи", 0 },
                { "от 1й до 2й", 130/304.8 },
                { "от 2й до 3й", 130/304.8 },
                { "от 3й до 4й", 130/304.8 },
                { "от 4й до 5й", 130/304.8 },
                { "от 5й до 6й", 130/304.8 },
                { "от 6й до 7й", 130/304.8 },
                { "от 7й до 8й", 130/304.8 },
                { "от 8й до 9й", 130/304.8 },
                { "Перемычка 1_Смещение вниз", 0 }
            };

            Boardering = LintelBoardering.Nothing;
        }

        //Методы
        public void GetRequiredLintelData()
        {
            lintelElementData = new LintelElementData
            {
                H = 10000/304.8,
                MaxVoidWidth1 = 10000/304.8,
                LsupportLeft = 10000/304.8,
                LsupportRight = 10000/304.8,
            };
            GetLintelBoardering();

            string wallMaterial1Name = doc.GetElement(WCache.Layers.First().MaterialId).Name;
            string wallMaterial2Name = doc.GetElement(WCache.Layers.Last().MaterialId).Name;

            bool condition1 = wallMaterial1Name.Contains("Кирпич") && wallMaterial2Name.Contains("Кирпич");
            bool condition2 = wallMaterial1Name.Contains("Керамзитобетон") && wallMaterial2Name.Contains("Керамзитобетон");
            bool condition3 = Math.Round(VoidCache.Geom.Dims.B * 304.8) > 400;
            bool condition4 = Math.Round(VoidCache.Geom.Dims.B * 304.8) < 4000;
            bool condition5 = Boardering != LintelBoardering.Both || Math.Round(WCache.Geom.Dims.T*304.8) == 250;
            bool condition6 = Math.Round(VoidCache.Geom.Dims.B * 304.8) <= 400;

            if ((condition1 || condition2) && condition3 && condition4 && condition5)
            {
                SectionType = CrossSectionType.Bar;
                FillLintelElementDataForBar();
            }
            else if (condition6)
            {
                SectionType = CrossSectionType.Rebar;
                FillLintelElementDataForRebar();
            }
            else
            {
                SectionType = CrossSectionType.Corner;
                FillLintelElementDataForCorner();
            }
            GetNLintelElements();
            UpdateElementsData();
        }

        private void GetNLintelElements()
        {
            switch (SectionType)
            {
                case CrossSectionType.Corner: NLintelElements = 2; break;
                case CrossSectionType.Bar:
                    int i = 1;
                    double T = ElementsPlacementData.Values.ToList()[i];
                    while (T <= WCache.Geom.Dims.T && i <= 9)
                    {
                        T += ElementsPlacementData.Values.ToList()[i];
                        i++;
                    }
                    NLintelElements = i;
                    break;
                case CrossSectionType.Rebar:
                    NLintelElements = 0;
                    foreach (CompoundStructureLayer layer in WCache.Layers)
                    {
                        if (AcceptMaterialCondition(layer))
                        {
                            int n = (int)Math.Round(layer.Width * 304.8 / 50) + 1;
                            if (n < 2) n = 2;
                            NLintelElements += n;
                        }
                    }
                    break;
            }
        }
        private void FillLintelElementDataForBar()
        {
            double RH = VoidCache.GetRemaningOfWallHeight();
            lintelElementData.Section = CrossSectionType.Bar;
            lintelElementData.L = VoidCache.Geom.Dims.B + lintelElementData.LsupportLeft + lintelElementData.LsupportRight;

            List<LintelElementData> allAvailableLintelData = new List<LintelElementData>();

            lintelElementData.MaterialName = doc.GetElement(WCache.Layers.First().MaterialId).Name;

            if (lintelElementData.MaterialName.Contains("Керамзитобетон"))
            {
                lintelElementData.T = VoidCache.HostCache.Geom.Dims.T;
                allAvailableLintelData.AddRange((from data in LintelUtils.GetAvailableBarData(doc)
                                                 where data.TypeName.Contains("ПБк")
                                                 select data).ToList());
            }
            else
            {
                lintelElementData.T = 120 / 304.8;
                allAvailableLintelData.AddRange(SerialElementsData.LintelElements);
                allAvailableLintelData.AddRange((from data in LintelUtils.GetAvailableBarData(doc)
                                                 where !data.TypeName.Contains("ПБк")
                                                 select data).ToList());
            }
            allAvailableLintelData = allAvailableLintelData.Distinct().ToList();

            foreach (LintelElementData allLintelData in allAvailableLintelData)
            {
                double currentH = Math.Round(allLintelData.H * 304.8);
                double remaningH = Math.Round(RH * 304.8);
                if (currentH < remaningH)
                {
                    if ((remaningH - currentH) < 20 / 304.8) { lintelElementData.H = allLintelData.H; break; }
                    if (currentH < Math.Round(lintelElementData.H * 304.8)) lintelElementData.H = allLintelData.H;
                }
            }

            if (Boardering != LintelBoardering.Both)
            {
                foreach (LintelElementData availableLintelData in allAvailableLintelData)
                {
                    switch (Boardering)
                    {
                        case LintelBoardering.Left:
                            double currentLsupportRight = availableLintelData.L - (lintelElementData.LsupportLeft + VoidCache.Geom.Dims.B);
                            if (Math.Round(availableLintelData.H * 304.8) == Math.Round(lintelElementData.H * 304.8)
                                && Math.Round(currentLsupportRight * 304.8) >= Math.Round(availableLintelData.LsupportMin * 304.8)
                                && Math.Round(currentLsupportRight * 304.8) < Math.Round(lintelElementData.LsupportRight) * 304.8)
                            {
                                lintelElementData.L = availableLintelData.L;
                                lintelElementData.TypeName = availableLintelData.TypeName;
                                lintelElementData.ScheduleName = availableLintelData.TypeName;
                                lintelElementData.LsupportRight = currentLsupportRight;
                            }
                            break;

                        case LintelBoardering.Right:
                            double currentLsupportLeft = availableLintelData.L - (lintelElementData.LsupportRight + VoidCache.Geom.Dims.B);
                            if (Math.Round(availableLintelData.H * 304.8) == Math.Round(lintelElementData.H * 304.8)
                                && Math.Round(currentLsupportLeft * 304.8) >= Math.Round(availableLintelData.LsupportMin * 304.8)
                                && Math.Round(currentLsupportLeft * 304.8) < Math.Round(lintelElementData.LsupportLeft * 304.8))
                            {
                                lintelElementData.L = availableLintelData.L;
                                lintelElementData.TypeName = availableLintelData.TypeName;
                                lintelElementData.ScheduleName = availableLintelData.TypeName;
                                lintelElementData.LsupportLeft = currentLsupportLeft;
                            }
                            break;

                        case LintelBoardering.Nothing:
                            double currentLsupport = (availableLintelData.L - VoidCache.Geom.Dims.B) / 2;
                            if (Math.Round(availableLintelData.H * 304.8) == Math.Round(lintelElementData.H * 304.8)
                                && Math.Round(currentLsupport*304.8) >= Math.Round(availableLintelData.LsupportMin*304.8) && Math.Round(currentLsupport*304.8) < Math.Round(lintelElementData.LsupportLeft*304.8))
                            {
                                lintelElementData.L = availableLintelData.L;
                                lintelElementData.TypeName = availableLintelData.TypeName;
                                lintelElementData.ScheduleName = availableLintelData.TypeName;
                                lintelElementData.LsupportLeft = currentLsupport;
                                lintelElementData.LsupportRight = lintelElementData.LsupportLeft;
                            }
                            break;
                    }
                }

                if (lintelElementData.MaterialName.Contains("Керамзитобетон") && string.IsNullOrEmpty(lintelElementData.TypeName))
                {
                    lintelElementData.H = 190 / 304.8;
                    lintelElementData.L = VoidCache.Geom.Dims.B + 2 * 100 / 304.8;
                    string L = ((int)Math.Round(lintelElementData.L * 304.8)).ToString();
                    int key = (int)(Math.Round(lintelElementData.T * 304.8) * Math.Pow(10, 3) + Math.Round(lintelElementData.H * 304.8));

                    lintelElementData.TypeName = SerialElementsData.LintelSectionTypes[key][0] + "-" + L;
                    lintelElementData.ScheduleName = lintelElementData.TypeName;
                    lintelElementData.LsupportLeft = 100 / 304.8;
                    lintelElementData.LsupportRight = lintelElementData.LsupportLeft;
                }

            }
            else
            {
                if (lintelElementData.MaterialName.Contains("Керамзитобетон"))
                {
                    lintelElementData.H = 190 / 304.8;
                    string L = ((int)(Math.Round(lintelElementData.L * 304.8))).ToString();
                    int key = (int)(Math.Round(lintelElementData.T * 304.8) * Math.Pow(10, 3) + Math.Round(lintelElementData.H * 304.8));
                    lintelElementData.TypeName = SerialElementsData.LintelSectionTypes[key][0] + "-" + L;
                    lintelElementData.ScheduleName = lintelElementData.TypeName;
                }
                else
                {
                    double maxL = 10000 / 304.8;
                    string nearestSerialLintelTypeName = null;
                    foreach (LintelElementData availableLintelData in allAvailableLintelData)
                    {
                        double currentL = availableLintelData.L;
                        if (availableLintelData.H == lintelElementData.H && (currentL > lintelElementData.L & currentL < maxL))
                        {
                            maxL = currentL;
                            nearestSerialLintelTypeName = availableLintelData.TypeName;
                        }
                    }
                    if (nearestSerialLintelTypeName != null)
                    {
                        string L = ((int)(Math.Round(lintelElementData.L * 304.8))).ToString();
                        lintelElementData.TypeName = nearestSerialLintelTypeName + "(L=" + L + " мм)";
                        lintelElementData.ScheduleName = lintelElementData.TypeName;
                    }
                }
            }

            lintelElementData.Type = LintelUtils.GetOrCreateLintelElementType(doc, lintelElementData);
        }
        private void FillLintelElementDataForRebar()
        {
            lintelElementData.Section = CrossSectionType.Rebar;
            lintelElementData.H = 10 / 304.8;
            lintelElementData.T = 10 / 304.8;
            double lSupport = GetLSupport();

            switch (Boardering)
            {
                case LintelBoardering.Left:
                    lintelElementData.LsupportRight = lSupport*2;
                    lintelElementData.LsupportLeft = 0;
                    break;

                case LintelBoardering.Right:
                    lintelElementData.LsupportLeft = lSupport*2;
                    lintelElementData.LsupportRight = 0;
                    break;

                case LintelBoardering.Nothing:
                    lintelElementData.LsupportLeft = lSupport;
                    lintelElementData.LsupportRight = lSupport;
                    break;
            }

            lintelElementData.L = VoidCache.Geom.Dims.B + lintelElementData.LsupportLeft + lintelElementData.LsupportRight;

            string L = ((int)Math.Round(lintelElementData.L * 304.8)).ToString();
            string D = ((int)Math.Round(lintelElementData.T * 304.8)).ToString();
            lintelElementData.TypeName = D + "-А500С L=" + L;
            lintelElementData.ScheduleName = D + "-А500С";

            lintelElementData.Type =  LintelUtils.GetOrCreateLintelElementType(doc, lintelElementData);
        }
        private void FillLintelElementDataForCorner()
        {
            lintelElementData.Section = CrossSectionType.Corner;
            if (WCache.Geom.Dims.T*304.8 <= 100)
            {
                if (VoidCache.Geom.Dims.B*304.8 <= 1500)
                {
                    lintelElementData.H = 32 / 304.8;
                    lintelElementData.T = 4 / 304.8;
                    lintelElementData.LsupportMin = 150 / 304.8;
                }
                else 
                {
                    lintelElementData.H = 50 / 304.8;
                    lintelElementData.T = 5 / 304.8;
                    lintelElementData.LsupportMin = 150 / 304.8;
                }
                LintelCornerElementsData redefinedCornerElementsData = CornerElementsData;
                redefinedCornerElementsData.PlatesStep = 300 / 304.8;
                redefinedCornerElementsData.PlatesN = 3;
                redefinedCornerElementsData.PlateB = 60/304.8;
                CornerElementsData = redefinedCornerElementsData;
            }
            else
            {
                if (VoidCache.Geom.Dims.B * 304.8 <= 2000)
                {
                    lintelElementData.H = 50 / 304.8;
                    lintelElementData.T = 5 / 304.8;
                    lintelElementData.LsupportMin = 150 / 304.8;
                }
                else if (VoidCache.Geom.Dims.B * 304.8 <= 3000)
                {
                    lintelElementData.H = 63 / 304.8;
                    lintelElementData.T = 5 / 304.8;
                    lintelElementData.LsupportMin = 250 / 304.8;
                }
                else
                {
                    lintelElementData.H = 100 / 304.8;
                    lintelElementData.T = 8 / 304.8;
                    lintelElementData.LsupportMin = 250 / 304.8;
                }
            }

            switch (Boardering)
            {
                case LintelBoardering.Left:
                    lintelElementData.LsupportRight = lintelElementData.LsupportMin;
                    break;

                case LintelBoardering.Right:
                    lintelElementData.LsupportLeft = lintelElementData.LsupportMin;
                    break;

                case LintelBoardering.Nothing:
                    lintelElementData.LsupportLeft = lintelElementData.LsupportMin;
                    lintelElementData.LsupportRight = lintelElementData.LsupportMin;
                    break;
            }

            lintelElementData.L = VoidCache.Geom.Dims.B + lintelElementData.LsupportLeft + lintelElementData.LsupportRight;

            string L = ((int)Math.Round(lintelElementData.L * 304.8)).ToString();
            string H = ((int)Math.Round(lintelElementData.H * 304.8)).ToString();
            string T = ((int)Math.Round(lintelElementData.T * 304.8)).ToString();

            lintelElementData.TypeName = "L" + H + "x" + T + " L=" + L;
            lintelElementData.ScheduleName = H + "x" + T;

            lintelElementData.Type = LintelUtils.GetOrCreateLintelElementType(doc, lintelElementData);
        }
        private void UpdateElementsData()
        {
            ElementsData = new List<LintelElementData>();
            switch (SectionType)
            {
                case CrossSectionType.Bar:
                    for (int i = 0; i < NLintelElements; i++) ElementsData.Add(lintelElementData); break;
                case CrossSectionType.Rebar:
                    int startN = 0;
                    double startPosition = 10 / 304.8;
                    foreach (CompoundStructureLayer layer in WCache.Layers)
                    {
                        if (AcceptMaterialCondition(layer) && startN < NLintelElements)
                        {
                            int n = (int)Math.Round(layer.Width * 304.8 / 50);
                            if (n < 1) n = 1;
                            double step = (layer.Width - 2 * 10/304.8) / n;

                            for (int i = startN; i < NLintelElements; i++)
                            {
                                string key = FamilyStandardParameters.LintelElementPositionParameterNames[i];
                                if (i == 0) ElementsPlacementData[key] = -startPosition;
                                else if (i == startN) ElementsPlacementData[key] = startPosition;
                                else ElementsPlacementData[key] = step;
                                ElementsData.Add(lintelElementData);
                            }
                            startN += n + 1;
                            startPosition = 10 / 304.8;
                        }
                        else startPosition += layer.Width + 10 / 304.8;
                    };

                    for (int i = NLintelElements; i < 10; i++)
                    {
                        string key = FamilyStandardParameters.LintelElementPositionParameterNames[i];
                        ElementsPlacementData[key] = 0;
                    }
                    break;
                    

                case CrossSectionType.Corner:
                    LintelElementData mirroredLintelElementData = lintelElementData;
                    mirroredLintelElementData.Section = CrossSectionType.CornerMirrored;
                    mirroredLintelElementData.TypeName = lintelElementData.TypeName + " зеркально";
                    mirroredLintelElementData.Type = LintelUtils.GetOrCreateLintelElementType(doc, mirroredLintelElementData);
                    ElementsData.Add(mirroredLintelElementData);
                    ElementsData.Add(lintelElementData);
                    ElementsPlacementData["Перемычка 1_Привязка снаружи"] = lintelElementData.T;
                    ElementsPlacementData["от 1й до 2й"] = WCache.Geom.Dims.T + 2 * lintelElementData.T;
                    break;
            }
        }
        private void GetLintelBoardering()
        {
            VoidCache.Geom.GetWallVoidSolid(WCache);
            List<List<PlanarFace>> faceSets = new List<List<PlanarFace>>
            {
                VoidCache.Geom.Faces.Left,
                VoidCache.Geom.Faces.Right
            };
            
            Dictionary<LintelBoardering, double> result = new Dictionary<LintelBoardering, double>();

            for (int i = 0; i < faceSets.Count; i++)
            {
                List<PlanarFace> faces = faceSets[i];
                List<Element> concrete = new List<Element>();
                foreach (PlanarFace face in faces)
                {
                    List<CurveLoop> cls = face.GetEdgesAsCurveLoops().ToList();
                    Solid catchSolid = null;
                    try { catchSolid = GeometryCreationUtilities.CreateExtrusionGeometry(cls, face.FaceNormal.Normalize(), 250 / 304.8); }
                    catch { };
                    if (catchSolid != null)
                    {
                        foreach (RevitLinkInstance link in links)
                        {
                            Document linkDoc = link.GetLinkDocument();
                            concrete.AddRange(new ExtractingTools.ConcreteExtractor(linkDoc, catchSolid, StructureElementFilters.ColumnsOrWalls).ToElements());
                            if (concrete.Count > 0)
                            {
                                VoidCache.HostCache.Geom.GetSolidData();
                                Solid supportSolid = BooleanOperationsUtils.ExecuteBooleanOperation(VoidCache.HostCache.Geom.Solid, catchSolid, BooleanOperationsType.Intersect);
                                double lsup = supportSolid.Volume / (WCache.Geom.Dims.T * VoidCache.Geom.Dims.H) - 10 / 304.8;
                                result.Add((LintelBoardering)i, lsup);
                                
                            }
                            break;
                        }
                    }
                }
            }
            switch (result.Count)
            {
                case 1: 
                    Boardering = result.Keys.First();
                    switch (Boardering)
                    {
                        case LintelBoardering.Left:
                            lintelElementData.LsupportLeft = result.Values.First();
                            break;

                        case LintelBoardering.Right:
                            lintelElementData.LsupportRight = result.Values.First();
                            break;
                    }
                    break;
                case 2: 
                    Boardering = LintelBoardering.Both;
                    lintelElementData.LsupportLeft = result[LintelBoardering.Left];
                    lintelElementData.LsupportRight = result[LintelBoardering.Right];
                    break;
            }
        }

        private double GetLSupport()
        {
            double lSupport = 0;
            double currentLSupport;

            foreach (CompoundStructureLayer layer in (VoidCache.HostCache as WallCache).Layers)
            {
                double t = Math.Round(layer.Width*304.8);
                if (t <= 65) currentLSupport = 65 / 304.8;
                else currentLSupport = 120 / 304.8;

                if (lSupport < currentLSupport) lSupport = currentLSupport;
            }
            return lSupport;
        }

        private protected bool AcceptMaterialCondition(CompoundStructureLayer layer)
        {
            string materialName = doc.GetElement(layer.MaterialId).Name;
            bool condition1 = materialName.Contains("ирпич");
            bool condition2 = materialName.Contains("азобетон");
            bool condition3 = materialName.Contains("азогребн");
            bool condition4 = materialName.Contains("ерамзит");
            return condition1 || condition2 || condition3 || condition4;
        }

        //Структуры
        public struct LintelCornerElementsData
        {
            public double PlateL { get; set; }
            public double PlateB { get; set; }
            public double PlateT { get; set; }
            public int PlatesN { get; set; }
            public double PlatesStep { get; set; }
            public double PlatesAlign { get; set; }
        }

        //Свойства
        public FamilySymbol Type { get; set; }
        public VoidCache VoidCache { get; set; }
        public WallCache WCache { get; set; }
        public int NLintelElements { get; set; }
        public List<LintelElementData> ElementsData { get; set; }
        public LintelCornerElementsData CornerElementsData { get; set; }
        public Dictionary<string, double> ElementsPlacementData { get; set; }
        public LintelBoardering Boardering { get; set; }
        public CrossSectionType SectionType { get; set; }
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

    #region Drawings
    public class ViewCache
    {
        private static readonly ElementFilter windowFilter = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_Windows));
        private static readonly ElementFilter doorFilter = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_Doors));
        private static readonly ElementFilter voidFilter = new LogicalOrFilter(windowFilter, doorFilter);
        private readonly Document doc;
        private string[] nameParts;
        public View View { get; }
        public string Name { get; }
        public string ElemMark { get; }
        public GeometryCache.Directions Dirs { get; }
        public CropBoxCache CropBox { get; }
        public int Scale { get; }
        internal ViewCollectors Collectors { get; set; }
        public string ViewportSheetName { get; set; }
        public Element MainElement { get; set; }
        public ViewFunctionalType FunctionalType { get; private set; }
        public Level Level { get; set; }

        public ViewCache(View view)
        {
            View = view;
            doc = View.Document;
            Name = View.Name;
            ElemMark = GetMainElementMark();
            Dirs = new GeometryCache.Directions
            {
                X = view.RightDirection,
                Y = view.UpDirection,
                Z = view.ViewDirection
            };

            if (View is ViewPlan)
            {
                Level = view.GenLevel;
                PlanViewRange viewRange = (View as ViewPlan).GetViewRange();
                BoundingBoxXYZ bbox = new BoundingBoxXYZ
                {
                    Min = new XYZ(View.CropBox.Min.X, View.CropBox.Min.Y, Level.Elevation + viewRange.GetOffset(PlanViewPlane.BottomClipPlane)),
                    Max = new XYZ(View.CropBox.Max.X, View.CropBox.Max.Y, Level.Elevation + viewRange.GetOffset(PlanViewPlane.TopClipPlane))
                };
                CropBox = new CropBoxCache(bbox, Dirs);
            }
            else CropBox = new CropBoxCache(View.CropBox, Dirs);

            Scale = View.Scale;
            //UpdateViewCollectors();
            UpdateViewportSheetName();
            IdentifyViewFunctionalType();
        }

        private string GetMainElementMark()
        {
            ResourceSet emDescriptions = ElemMarkDescriptions.ResourceManager.GetResourceSet(CultureInfo.CurrentCulture, true, true);
            foreach (string namePart in Name.Split(new string[] { "_", " ", ", " }, StringSplitOptions.RemoveEmptyEntries))
            {
                foreach (DictionaryEntry emDescription in emDescriptions)
                {
                    string prefix = emDescription.Key.ToString();
                    if (namePart.Split('-').First() == prefix) return namePart;
                }
            }
            return "";
        }
        private void SetMainElementByMark()
        {
            if (Collectors == null) UpdateViewCollectors();
            foreach (Element elem in Collectors.Union)
            {
                string mark = elem.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).AsString();
                if (mark == ElemMark) MainElement = elem;
            }
        }
        private void IdentifyViewFunctionalType()
        {
            FunctionalType = ViewFunctionalType.Unknow;
            nameParts = Name.Split('_');
            foreach (string namePart in nameParts)
            {
                TrySetViewFunctionalType(namePart);
                if (FunctionalType != ViewFunctionalType.Unknow) break;
                else
                {
                    foreach (string subNamePart in namePart.Split(' '))
                    {
                        TrySetViewFunctionalType(subNamePart);
                        if (FunctionalType != ViewFunctionalType.Unknow) break;
                    }
                    if (FunctionalType != ViewFunctionalType.Unknow) break;
                }
            }
        }
        private void TrySetViewFunctionalType(string sourceString)
        {
            if (ViewNameStrings.GeneralArrangements.Contains(sourceString)
                && !ViewNameStrings.Sections.Contains(sourceString)
                && !ViewNameStrings.Details.Contains(sourceString)) FunctionalType = ViewFunctionalType.GeneralArrangement;
            else if (ViewNameStrings.GeneralArrangements.Contains(sourceString)
                && ViewNameStrings.Sections.Contains(sourceString)) FunctionalType = ViewFunctionalType.GeneralArrangementSection;
            else if (ViewNameStrings.GeneralArrangements.Contains(sourceString)
                && ViewNameStrings.Details.Contains(sourceString)) FunctionalType = ViewFunctionalType.GeneralArrangementDetail;

            else if (ViewNameStrings.Formworks.Contains(sourceString)
                && !ViewNameStrings.Sections.Contains(sourceString)
                && !ViewNameStrings.Details.Contains(sourceString)) FunctionalType = ViewFunctionalType.Formwork;
            else if (ViewNameStrings.Formworks.Contains(sourceString)
                && ViewNameStrings.Sections.Contains(sourceString)) FunctionalType = ViewFunctionalType.FormworkSection;
            else if (ViewNameStrings.Formworks.Contains(sourceString)
                && ViewNameStrings.Details.Contains(sourceString)) FunctionalType = ViewFunctionalType.FormworkDetail;

            else if (ViewNameStrings.Reinforcement.Contains(sourceString)
                && !ViewNameStrings.Sections.Contains(sourceString)
                && !ViewNameStrings.Details.Contains(sourceString)) FunctionalType = ViewFunctionalType.Reinforcement;
            else if (ViewNameStrings.Reinforcement.Contains(sourceString)
                && ViewNameStrings.Sections.Contains(sourceString)) FunctionalType = ViewFunctionalType.ReinforcementSection;
            else if (ViewNameStrings.Reinforcement.Contains(sourceString)
                && ViewNameStrings.Details.Contains(sourceString)) FunctionalType = ViewFunctionalType.ReinforcementDetail;
        }

        public bool ShouldHideGridBubbles()
        {
            bool condition1 = !Dirs.Z.IsAlmostEqualTo(XYZ.BasisZ) && !Dirs.Z.IsAlmostEqualTo(-XYZ.BasisZ);
            bool condition2 = !Name.Contains("рмирован");
            if (condition1 && condition2) return true;
            else return false;
        }
        public void UpdateViewportSheetName()
        {
            Parameter vpSheetNameParameter = View.get_Parameter(BuiltInParameter.VIEWPORT_SHEET_NAME);
            if (vpSheetNameParameter.HasValue) ViewportSheetName = vpSheetNameParameter.AsString();
        }
        public void UpdateViewCollectors() { Collectors = new ViewCollectors(View); }
        public void SetMainElementFromView()
        {
            SetMainElementByMark();
            if (MainElement == null)
            {
                Options optForElems = new Options();
                List<List<double>> linearParameterPairs = new List<List<double>>()
                {
                new List<double> { 0, 0 },
                new List<double> { -0.25, 0 },
                new List<double> { 0.25, 0 },
                new List<double> { 0, -0.25 },
                new List<double> { 0, 0.25 }
                };
                foreach (Element elem in Collectors.Union)
                {
                    Solid solid = GeometryTools.GetSolid(elem, true);
                    List<Element> voids = (from elemId in elem.GetDependentElements(voidFilter) select doc.GetElement(elemId)).ToList();

                    if (solid != null || voids.Count > 0)
                    {
                        foreach (List<double> i in linearParameterPairs)
                        {
                            Transform transform = Transform.CreateTranslation(Dirs.X * CropBox.Dims.L * i.First() + Dirs.Y * CropBox.Dims.H * i.Last());
                            Curve line = CropBox.Lines.CentroidDepth.CreateTransformed(transform);

                            List<ElementFilter> filters = new List<ElementFilter>();
                            for (int j = 0; j < 10; j++) filters.Add(new BoundingBoxContainsPointFilter(line.Evaluate(j * 0.1, true)));
                            ElementFilter filter = new LogicalOrFilter(filters);

                            if (solid.IntersectWithCurve(line, null).Count() > 0
                                || (from voi in voids where filter.PassesFilter(voi) select voi).ToList().Count() > 0) MainElement = elem;
                        }
                    }
                }
            }

        }

        internal class ViewCollectors
        {
            private readonly Document doc;
            internal FilteredElementCollector Floors { get; }
            internal FilteredElementCollector Columns { get; }
            internal FilteredElementCollector Walls { get; }
            internal FilteredElementCollector Beams { get; }
            internal FilteredElementCollector Stairs { get; }
            internal FilteredElementCollector Foundation { get; }
            internal FilteredElementCollector GenericModel { get; }
            internal FilteredElementCollector Union { get; }
            internal FilteredElementCollector Rebars { get; }
            internal FilteredElementCollector Containers { get; }
            internal FilteredElementCollector Grids { get; }

            internal ViewCollectors(View view)
            {
                doc = view.Document;
                Floors = new FilteredElementCollector(doc, view.Id).WherePasses(StructureElementFilters.Floors);
                Columns = new FilteredElementCollector(doc, view.Id).WherePasses(StructureElementFilters.Columns);
                Walls = new FilteredElementCollector(doc, view.Id).WherePasses(StructureElementFilters.Walls);
                Beams = new FilteredElementCollector(doc, view.Id).WherePasses(StructureElementFilters.Beams);
                Stairs = new FilteredElementCollector(doc, view.Id).WherePasses(StructureElementFilters.Stairs);
                Foundation = new FilteredElementCollector(doc, view.Id).WherePasses(StructureElementFilters.Foundations);
                GenericModel = new FilteredElementCollector(doc, view.Id).WherePasses(StructureElementFilters.GMs);
                Union = new FilteredElementCollector(doc, view.Id).WherePasses(StructureElementFilters.Union);
                Rebars = new FilteredElementCollector(doc, view.Id).WherePasses(RebarFilters.RebarsExtended);
                Containers = new FilteredElementCollector(doc, view.Id).WherePasses(RebarFilters.Containers);
                Grids = new FilteredElementCollector(doc, view.Id).OfClass(typeof(Grid));
            }
        }

        private static class ViewNameStrings
        {
            internal static readonly List<string> GeneralArrangements = new List<string>
                {
                    "План",
                    "Схема расположения",
                    "схема",
                    "план",
                    "схема расположения",
                    "схема"
                };
            internal static readonly List<string> Sections = new List<string>
                {
                    "Разрезы",
                    "Разрез",
                    "Сечения",
                    "Сечение",
                    "Виды",
                    "Вид",
                    "разрезы",
                    "разрез",
                    "сечения",
                    "сечение",
                    "виды",
                    "вид"
                };
            internal static readonly List<string> Details = new List<string>
                {
                    "Узлы",
                    "Узел",
                    "Фрагменты",
                    "фрагменты",
                    "Обрамление",
                    "обрамление"
                };
            internal static readonly List<string> Formworks = new List<string>
                {
                    "Опалубочные чертежи",
                    "Опалубочный чертеж",
                    "Опалубка",
                    "опалубочные чертежи",
                    "опалубочный чертеж",
                    "опалубка"
                };
            internal static readonly List<string> Reinforcement = new List<string>
                {
                    "Схемы армирования",
                    "Схема армирования",
                    "Армирование",
                    "схемы армирования",
                    "схема армирования",
                    "армирование"
                };
        };
    }

    public class ScheduleCache
    {
        private Document doc;
        private Dictionary<ScheduleFieldId, Dictionary<string, string>> calculatedValuesDicts;

        public ViewSchedule Schedule { get; }
        public string Name { get; }
        public bool WithTitle { get; }
        public FieldLists Fields { get; set; }
        public List<FilterData> FiltersData { get; set; }
        public List<SortGroupFieldData> SGFsData { get; set; }
        public ScheduleSheetInstanceData SSIData { get; set; }

        public struct FieldLists
        {
            public List<ScheduleField> All;
            public List<ScheduleField> Qunatity;
            public List<ScheduleField> Visible;
        }
        public struct FilterData
        {
            public ScheduleFilter Filter;
            public ScheduleField Field;
            public ScheduleFilterType FilterType;
            public ElementId ParId;
            public object Value;
            public FilterRule Rule;
        }
        public struct SortGroupFieldData
        {
            public ScheduleSortGroupField SGF;
            public ScheduleField Field;
            public string Name;
            public bool IsCalculated;
            public Dictionary<string, string> CalculatedValues;
            public ScheduleSortOrder Order;
            public ForgeTypeId DataType;
        }
        public struct ScheduleSheetInstanceData
        {
            public ScheduleSheetInstance SSI;
            public double W;
            public double H;
            public Outline BoxOutline;
        }

        public ScheduleCache(ViewSchedule schedule)
        {
            doc = schedule.Document;
            Schedule = schedule;
            Name = Schedule.Name;
            WithTitle = Schedule.Definition.ShowTitle;
            //UpdateData(false);
        }

        public void SetSSIDdata(ScheduleSheetInstance ssi)
        {
            ViewSheet sheet = doc.GetElement(ssi.OwnerViewId) as ViewSheet;
            XYZ minP = ssi.get_BoundingBox(sheet).Min;
            XYZ maxP = ssi.get_BoundingBox(sheet).Max;
            double h;
            if (WithTitle) h = Math.Abs(maxP.Y - minP.Y) - 2.1 / 304.8;
            else h = Math.Abs(maxP.Y - minP.Y) - 4.2 / 304.8;
            SSIData = new ScheduleSheetInstanceData
            {
                SSI = ssi,
                W = Math.Abs(maxP.X - minP.X) - 4.2 / 304.8,
                H = h,
                BoxOutline = new Outline(minP, maxP)
            };
        }
        public void UpdateData(bool includeCalculatedValues)
        {
            SGFsData = GetSGFsData(includeCalculatedValues);
            Fields = GetFieldLists();
            FiltersData = GetFiltersData();
        }

        private List<FilterData> GetFiltersData()
        {
            List<FilterData> filteresData = new List<FilterData>();
            foreach (ScheduleFilter filter in Schedule.Definition.GetFilters().ToList())
            {
                FilterData filterData = new FilterData
                {
                    Filter = filter,
                    Field = Schedule.Definition.GetField(filter.FieldId),
                };
                if (filterData.Field.HasSchedulableField)
                {
                    filterData.FilterType = filter.FilterType;
                    filterData.ParId = filterData.Field.GetSchedulableField().ParameterId;
                    filterData.Value = GetFilterValue(filter);
                    filterData.Rule = GetFilterRule(filterData);
                };
                filteresData.Add(filterData);
            }
            return filteresData;
        }
        private List<SortGroupFieldData> GetSGFsData(bool includeCalculatedValues)
        {
            if (includeCalculatedValues) GetCalculatedValuesDicts();
            List<SortGroupFieldData> sgfsData = new List<SortGroupFieldData>();
            foreach (ScheduleSortGroupField sgf in Schedule.Definition.GetSortGroupFields().ToList())
            {
                SortGroupFieldData sgfData = new SortGroupFieldData
                {
                    SGF = sgf,
                    Field = Schedule.Definition.GetField(sgf.FieldId),
                    Order = sgf.SortOrder
                };
                sgfData.Name = sgfData.Field.GetName();
                sgfData.IsCalculated = sgfData.Field.IsCalculatedField;
                if (includeCalculatedValues && sgfData.IsCalculated)
                    sgfData.CalculatedValues = calculatedValuesDicts[sgf.FieldId];

                if (sgfData.Field.ParameterId != ElementId.InvalidElementId)
                {
#if R2023
                    if (sgfData.Field.ParameterId.IntegerValue < 0)
#else
                    if (sgfData.Field.ParameterId.Value < 0)
#endif
                    {
                        Element elem = new FilteredElementCollector(doc, Schedule.Id).WhereElementIsNotElementType().First();
                        if (sgfData.Name.Split(':').First() == "Материал")
                            elem = doc.GetElement(elem.GetMaterialIds(false).First());
#if R2023
                        Parameter par = elem.get_Parameter((BuiltInParameter)sgfData.Field.ParameterId.IntegerValue);
#else
                        Parameter par = ElementParametersAssistant.GetParameterFromElement(elem, sgfData.Field.ParameterId);
#endif
                        sgfData.DataType = par.Definition.GetDataType();
                    }
                    else
                    {
                        ParameterElement parElem = doc.GetElement(sgfData.Field.ParameterId) as ParameterElement;
                        InternalDefinition def = parElem.GetDefinition();
                        sgfData.DataType = def.GetDataType();
                    }
                }
                sgfsData.Add(sgfData);
            }
            return sgfsData;
        }
        private void GetCalculatedValuesDicts()
        {
            List<ScheduleSortGroupField> calculatedSGFs = (from sgf in Schedule.Definition.GetSortGroupFields()
                                                           where Schedule.Definition.GetField(sgf.FieldId).IsCalculatedField
                                                           select sgf).ToList();
            if (calculatedSGFs.Count > 0)
            {
                calculatedValuesDicts = new Dictionary<ScheduleFieldId, Dictionary<string, string>>();
                TableSectionData tsd = Schedule.GetTableData().GetSectionData(SectionType.Body);
#if R2023
                SchedulableField schedulableIFCGuidField = (from field in Schedule.Definition.GetSchedulableFields()
                                                            where field.ParameterId.IntegerValue == (int)BuiltInParameter.IFC_GUID
                                                            select field).FirstOrDefault();
#else
                SchedulableField schedulableIFCGuidField = (from field in Schedule.Definition.GetSchedulableFields()
                                                     where field.ParameterId.Value == (long)BuiltInParameter.IFC_GUID
                                                     select field).FirstOrDefault();
#endif

                using (SubTransaction subTx = new SubTransaction(doc))
                {
                    subTx.Start();

                    //Подготовка
                    ScheduleField tempScheduleField = Schedule.Definition.AddField(schedulableIFCGuidField);
                    tempScheduleField.IsHidden = false;
                    Schedule.Definition.ShowTitle = false;
                    Schedule.Definition.ShowHeaders = false;
                    Schedule.Definition.IsItemized = true;
                    foreach (ScheduleSortGroupField sgf in calculatedSGFs)
                    {
                        ScheduleField field = Schedule.Definition.GetField(sgf.FieldId);
                        field.IsHidden = false;
                    }
                    Schedule.RefreshData();
                    int nCol2 = tsd.LastColumnNumber;
                    List<ScheduleField> visibleFields = (from id in Schedule.Definition.GetFieldOrder()
                                                         where Schedule.Definition.GetField(id).IsHidden == false
                                                         select Schedule.Definition.GetField(id)).ToList();

                    //Считывание данных
                    foreach (ScheduleSortGroupField sgf in calculatedSGFs)
                    {
                        Dictionary<string, string> calculatedValues = new Dictionary<string, string>();
                        ScheduleField field = Schedule.Definition.GetField(sgf.FieldId);
                        int nCol1 = (from i in Enumerable.Range(0, visibleFields.Count)
                                     where visibleFields[i].FieldId.IntegerValue == field.FieldId.IntegerValue
                                     select i).First();
                        for (int i = 0; i < tsd.NumberOfRows; i++)
                        {
                            string key = Schedule.GetCellText(SectionType.Body, i, nCol2);
                            if (!calculatedValues.Keys.Contains(key))
                                calculatedValues.Add(key, Schedule.GetCellText(SectionType.Body, i, nCol1));
                        }    
                            
                        calculatedValuesDicts.Add(sgf.FieldId, calculatedValues);
                    }

                    subTx.RollBack();
                }
            }
        }
        private FieldLists GetFieldLists()
        {
            FieldLists fieldLists = new FieldLists
            {
                All = (from id in Schedule.Definition.GetFieldOrder()
                       select Schedule.Definition.GetField(id)).ToList(),
                Qunatity = (from id in Schedule.Definition.GetFieldOrder()
                            where Schedule.Definition.GetField(id).GetName().StartsWith("Количество ")
                            select Schedule.Definition.GetField(id)).ToList(),
                Visible = (from id in Schedule.Definition.GetFieldOrder()
                           where Schedule.Definition.GetField(id).IsHidden == false
                           select Schedule.Definition.GetField(id)).ToList()
            };

            return fieldLists;
        }
        private object GetFilterValue(ScheduleFilter filter)
        {
            if (filter.IsDoubleValue) return filter.GetDoubleValue();
            else if (filter.IsElementIdValue) return filter.GetElementIdValue();
            else if (filter.IsIntegerValue) return filter.GetIntegerValue();
            else if (filter.IsStringValue) return filter.GetStringValue();
            else return null;
        }
        private FilterRule GetFilterRule(FilterData filterData)
        {
            FilterRule filterRule = null;
            //if (filterData.Value != null && double.TryParse(filterData.Value.ToString(), out double parsedNumber))
#if R2023
            if (filterData.Filter.IsDoubleValue || filterData.Filter.IsIntegerValue 
                || filterData.ParId.IntegerValue == (int)BuiltInParameter.PHASE_CREATED
                || filterData.ParId.IntegerValue == (int)BuiltInParameter.SCHEDULE_LEVEL_PARAM)
#else
            if (filterData.Filter.IsDoubleValue || filterData.Filter.IsIntegerValue
                || filterData.ParId.Value == (int)BuiltInParameter.PHASE_CREATED
                || filterData.ParId.Value == (int)BuiltInParameter.SCHEDULE_LEVEL_PARAM)
#endif
            {
                FilterNumericRuleEvaluator re = null;
                switch (filterData.FilterType) 
                {
                    case ScheduleFilterType.Equal: re = new FilterNumericEquals(); break;
                    case ScheduleFilterType.NotEqual: re = new FilterNumericEquals(); break;
                    case ScheduleFilterType.GreaterThan: re = new FilterNumericGreater(); break;
                    case ScheduleFilterType.GreaterThanOrEqual: re = new FilterNumericGreaterOrEqual(); break;
                    case ScheduleFilterType.LessThan: re = new FilterNumericLess(); break;
                    case ScheduleFilterType.LessThanOrEqual: re = new FilterNumericLessOrEqual(); break;
                }
                if (re != null)
                {
                    ParameterValueProvider pvp = new ParameterValueProvider(filterData.ParId);
                    if (filterData.Value is double) filterRule = new FilterDoubleRule(pvp, re, (double)filterData.Value, double.Epsilon);
                    else if (filterData.Value is ElementId) filterRule = new FilterElementIdRule(pvp, re, (ElementId)filterData.Value);
                    else if (filterData.Value is int) filterRule = new FilterIntegerRule(pvp, re, (int)filterData.Value);
                }
            }
            //else if (filterData.Value != null)
            else if (filterData.Filter.IsStringValue || filterData.Filter.IsElementIdValue)
            {
                FilterStringRuleEvaluator re = null;
                switch (filterData.FilterType) 
                {
                    case ScheduleFilterType.BeginsWith: re = new FilterStringBeginsWith(); break;
                    case ScheduleFilterType.NotBeginsWith: re = new FilterStringBeginsWith(); break;
                    case ScheduleFilterType.Contains: re = new FilterStringContains(); break;
                    case ScheduleFilterType.NotContains: re = new FilterStringContains(); break;
                    case ScheduleFilterType.EndsWith: re = new FilterStringEndsWith(); break;
                    case ScheduleFilterType.NotEndsWith: re = new FilterStringEndsWith(); break;
                    case ScheduleFilterType.Equal: re = new FilterStringEquals(); break;
                    case ScheduleFilterType.NotEqual: re = new FilterStringEquals(); break;
                    case ScheduleFilterType.GreaterThan:
                        if (string.IsNullOrEmpty(filterData.Value.ToString())) filterRule = new HasValueFilterRule(filterData.ParId);
                        else re = new FilterStringGreater(); 
                        break;

                    case ScheduleFilterType.GreaterThanOrEqual:
                        if (string.IsNullOrEmpty(filterData.Value.ToString())) filterRule = new HasValueFilterRule(filterData.ParId);
                        else re = new FilterStringGreaterOrEqual();
                        break;

                    case ScheduleFilterType.LessThan:
                        //if (string.IsNullOrEmpty(filterData.Value.ToString())) filterRule = new HasNoValueFilterRule(filterData.ParId);
                        //else re = new FilterStringLess(); 
                        re = new FilterStringLess();
                        break;

                    case ScheduleFilterType.LessThanOrEqual:
                        //if (string.IsNullOrEmpty(filterData.Value.ToString())) filterRule = new HasNoValueFilterRule(filterData.ParId);
                        //else re = new FilterStringLessOrEqual();
                        re = new FilterStringLessOrEqual();
                        break;
                }
                if (re != null) 
                {
                    ParameterValueProvider pvp = new ParameterValueProvider(filterData.ParId);
                    filterRule = new FilterStringRule(pvp, re, filterData.Value.ToString());

                }
            }
            if (filterRule != null && filterData.FilterType.ToString().Contains("Not")) filterRule = new FilterInverseRule(filterRule);
            else if (filterRule == null)
            {
                switch (filterData.FilterType) 
                {
                    case ScheduleFilterType.HasValue: filterRule = new HasValueFilterRule(filterData.ParId); break;
                    case ScheduleFilterType.HasNoValue: filterRule = new HasNoValueFilterRule(filterData.ParId); break;
                }
            }
            return filterRule;
        }
    }

    public class ViewSheetCache
    {
        private readonly Document doc;
        private static readonly ResourceSet elemMarkDesrictions = ElemMarkDescriptions.ResourceManager.GetResourceSet(CultureInfo.CurrentCulture, true, true);

        public ViewSheet Sheet { get; }
        public string SheetSetMark { get; set; }
        public string Name { get; set; }
        public string SheetNumber { get; set; }
        public Dimensions Dims { get; set; }
        public List<Viewport> Viewports { get; set;  }
        public ViewCacheLists VCs { get; set; }
        public List<ScheduleSheetInstance> SSIs { get; set; }
        public List<ScheduleCache> SCs { get; set; }
        public AssemblyInstance AI { get; set; }
        public List<string> ElemMarks { get; set; }
        public string ElemMarksString { get; set; }

        public struct Dimensions
        {
            public double W;
            public double H;
        }
        public struct ViewCacheLists
        {
            public List<ViewCache> All;
            public List<ViewCache> Formworks;
        }

        public ViewSheetCache(ViewSheet sheet)
        {
            doc = sheet.Document;
            Sheet = sheet;
            if (Sheet.get_Parameter(Guid.Parse(p_TitleBlock_SheetSet)) != null)
                SheetSetMark = Sheet.get_Parameter(Guid.Parse(p_TitleBlock_SheetSet)).AsString();
            else
                SheetSetMark = null;
            Name = Sheet.Name;
            UpdateOwnedViews();
            UpdateOwnedSchedules();
            ElemMarks = (from vc in VCs.All select vc.ElemMark).Distinct().ToList();
            
            if (ElementParametersAssistant.IsParameterExistAndHasValue(Sheet, p_TitleBlock_SheetNumber))
                SheetNumber = Sheet.get_Parameter(new Guid(p_TitleBlock_SheetNumber)).AsString();
            else
                SheetNumber = Sheet.SheetNumber.Split('-').Last();
        }

        public void UpdateOwnedViews()
        {
            Viewports = (from id in Sheet.GetAllViewports() 
                         select doc.GetElement(id) as Viewport).ToList();
            
            List<ViewCache> vcs = (from viewport in Viewports select new ViewCache(doc.GetElement(viewport.ViewId) as View)).ToList();
            VCs = new ViewCacheLists
            {
                All = vcs,
                Formworks = (from vc in vcs
                             where vc.FunctionalType == ViewFunctionalType.Formwork
                             select vc).OrderBy(ElemMarkNs).ToList()
            };

        }
        public void UpdateSheetName()
        {
            ElemMarks = (from vc in VCs.Formworks select vc.ElemMark).ToList();
            if (ElemMarks.Count() > 0)
            {
                ElemMarksString = string.Join(", ", ElemMarks);
                string[] prefixes = elemMarkDesrictions.GetString(ElemMarks[0].Split('-')[0]).Split(';');
                if (ElemMarks.Count() == 1) Name = prefixes[2] + " " + ElemMarks[0];
                else Name = prefixes[3] + " " + ElemMarksString;

                if (SheetNameAllowed(Name)) Sheet.Name = Name;
                else Name = Sheet.Name;
            }
        }
        public void UpdateOwnedSchedules()
        {
            /**SSIs = (from elem in new FilteredElementCollector(doc, Sheet.Id).OfClass(typeof(ScheduleSheetInstance))
                                                where !(elem as ScheduleSheetInstance).IsTitleblockRevisionSchedule
                                                select elem as ScheduleSheetInstance).ToList();*/
            SSIs = (from id in Sheet.GetDependentElements(new ElementClassFilter(typeof(ScheduleSheetInstance)))
                    where !(doc.GetElement(id) as ScheduleSheetInstance).IsTitleblockRevisionSchedule
                    select doc.GetElement(id) as ScheduleSheetInstance).ToList();

            SCs = (from ssi in SSIs
                   select new ScheduleCache(doc.GetElement(ssi.ScheduleId) as ViewSchedule)).ToList();
            SCs = SCs.Distinct().ToList();
        }
        public void UpdateDims()
        {
            Dims = new Dimensions
            {
                W = Sheet.Outline.Max.U - Sheet.Outline.Min.U,
                H = Sheet.Outline.Max.V - Sheet.Outline.Min.V
            };
        }

        private double ElemMarkNs(ViewCache vc)
        {
            double ns = 0;
            if (vc.ElemMark != null
                && vc.ElemMark.Split('-').Count() == 2)
            {
                string[] markNumberParts = vc.ElemMark.Split('-').Last().Split('.');
                for (int i = 0; i < markNumberParts.Count(); i++)
                    if (int.TryParse(markNumberParts[i], out int N)) ns += N * Math.Pow(0.01, i);
            }
            return ns;
        }
        private bool SheetNameAllowed(string name)
        {
            List<string> existSheetNames = (from sheet in new FilteredElementCollector(doc).OfClass(typeof(ViewSheet))
                                        select sheet.Name).ToList();
            if (existSheetNames.Contains(name)) return false;
            else return true;
        }
    }
#endregion

    #region Annotations
    public class GridCache
    {
        private readonly Document doc;
        private readonly Options opt = new Options();

        public GridCache (Grid grid)
        {
            doc = grid.Document;
            Grid = grid;
            Names = new List<string> { Grid.Name };
            Lines = new List<Line> { Grid.Curve as Line, null };
            Centers = new List<XYZ> { Lines[0].Evaluate(0.5, true), null };
            Origin = Lines[0].Origin;
            Dirs = new GeometryCache.Directions
            {
                X = Lines[0].Direction,
                Y = Lines[0].Direction.CrossProduct(XYZ.BasisZ),
                Z = XYZ.BasisZ
            };
            CenterPlane = Plane.CreateByOriginAndBasis(Origin, Dirs.X, Dirs.Z);
        }

        public Grid Grid { get; }
        public View View { get; set; }
        public List<string> Names { get; set; }
        public List<Line> Lines { get; set; }
        public List<XYZ> Centers { get; set; }
        public XYZ Origin { get; }
        public GeometryCache.Directions Dirs { get; }
        public Plane CenterPlane { get; }
        public List<bool> HasBubbles { get; set; }
        public XYZ RayWhereGridHasBeenCatchedDir { get; set; }

        public Line GetViewGridLine(ViewCache vc)
        {
            Solid solid = vc.CropBox.CreateBoxSolid(vc.CropBox.Dims.H);
            List<Curve> spotlines = solid.IntersectWithCurve(Lines[1], null).ToList();
            if (spotlines.Count > 0)
            {
                Line line = spotlines.First() as Line;
                XYZ dir = line.Direction;
                XYZ p0 = line.GetEndPoint(0) - AnnSettings.Default.gridTail_l0 / 304.8 * dir;
                XYZ p1 = line.GetEndPoint(1) + AnnSettings.Default.gridTail_l0 / 304.8 * dir;
                line = Line.CreateBound(p0, p1);
                return line;
            }
            return null;   
        }
        public void UpdateViewGeometrics(View view)
        {
            doc.Regenerate();
            View = view;
            opt.View = View;
            Lines[1] = Grid.get_Geometry(opt).First() as Line;
            Centers[1] = Lines[1].Evaluate(0.5, true);
            HasBubbles = new List<bool>
            {
                Grid.IsBubbleVisibleInView(DatumEnds.End0, View),
                Grid.IsBubbleVisibleInView(DatumEnds.End1, View)
            };
        }
    }
    #endregion
}
