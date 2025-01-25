using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;

using ReinfSettings = RevitOSA.CoreSettings.Properties.Reinforcement;
using Rebar = Autodesk.Revit.DB.Structure.Rebar;

#if COMPANY_FP
using static RevitOSA.CoreSettings.ResourcesFP.RevitParameters;

#else
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;

#endif

using RevitOSA.CoreMain.FB;
using RevitOSA.CoreMain.Assistants;

namespace RevitOSA.CoreMain.Caching
{
    public struct ReinforcementData
    {
        public List<Curve> CenterLines { get; set; }
        public double OffsetDst { get; set; }
        public double D { get; set; }
        public double Step { get; set; }
        public int N { get; set; }
        public string RClass { get; set; }
        public double Bend { get; set; }
        public XYZ Dir { get; set; }
        public XYZ StartPoint { get; set; }
        public RebarBarType BarType { get; set; }
        public bool InRunningMeters { get; set; }
    }
    public enum RebarAnchorType
    {
        FromColumn,
        FromWall
    }

    #region Standard Data
    internal static class RebarStandardData
    {
        internal static readonly Dictionary<double, double> StirrupDiameters = new Dictionary<double, double>
        {
            {16, 6/304.8},
            {18, 6/304.8},
            {20, 6/304.8},
            {22, 6/304.8},
            {25, 8/304.8},
            {28, 8/304.8},
            {32, 8/304.8},
            {36, 10/304.8}
        };
    }

    #endregion

    #region Reinforcement
    public class ReinforcementCache
    {
        //Поля
        private protected static Document doc;
        private protected List<object> preCalculations;

        //Конструкторы
        public ReinforcementCache(Element elem)
        {
            doc = elem.Document;
            Elem = elem;
            RClass = ReinfSettings.Default.reinf_RClass;
        }

        //Методы
        public void GetAnchors(GeometryCache geomCache)
        {
            // Инициализация
            Anchors = new List<RebarAnchorCache>();
            if (geomCache.Solid == null) geomCache.GetSolidData();
            double deep = 500 / 304.8;
            ElementFilter vFilter = new BoundingBoxIntersectsFilter(geomCache.Outline);
            List<RebarHostCache> analyzedBottomHostCaches = new List<RebarHostCache>();

            while (Anchors.Count == 0)
            {
                // Поиск нижележащих хостов с армированием
                List<RebarHostCache> bottomHostCaches = ExtractingTools.GetNearestHostCaches(geomCache, geomCache.Faces.Bottom, Side.Bottom, deep);
                bottomHostCaches = (from hostCache in bottomHostCaches
                                    where RebarHostTools.IsHostIsReinforced(hostCache.Elem)
                                    && !analyzedBottomHostCaches.Contains(hostCache)
                                    select hostCache).ToList();
                if (bottomHostCaches.Count == 0) break;

                // Поиск анкеров
                List<ElementId> rebarIds = new List<ElementId>();
                foreach (RebarHostCache hostCache in bottomHostCaches)
                {
                    if (!RebarHostData.IsValidHost(hostCache.Elem)) continue;
                    RebarHostData hostData = RebarHostData.GetRebarHostData(hostCache.Elem);

                    // Кэширование отдельных арматурных стержней
                    List<RebarCache> rebarCaches = (from rebar in hostData.GetRebarsInHost()
                                                    where vFilter.PassesFilter(hostCache.Elem)
                                                    select new RebarCache(rebar)).ToList();

                    // Кэширование стержней арматурных контейнеров
                    List<RebarContainerCache> containerCaches = (from container in hostData.GetRebarContainersInHost()
                                                                 where vFilter.PassesFilter(hostCache.Elem)
                                                                 select new RebarContainerCache(container)).ToList();
                    foreach (RebarContainerCache containerCache in containerCaches)
                        rebarCaches.AddRange(containerCache.RCICs);
                    
                    // Фильтрация и сбор данных
                    foreach (RebarCache rebarCache in rebarCaches)
                    {
                        RebarCache.LineSetData data = rebarCache.GetLineSetsData().First();
                        List<ElementFilter> filters = new List<ElementFilter>
                        {
                            new BoundingBoxContainsPointFilter(data.Points.First()),
                            new BoundingBoxContainsPointFilter(data.Points.Last()),
                        };
                        ElementFilter filter = new LogicalOrFilter(filters);
                        if (filter.PassesFilter(hostCache.Elem))
                        {
                            RebarAnchorCache anchorCache = rebarCache as RebarAnchorCache;
                            anchorCache.AnchoredHostCache = hostCache;
                            Anchors.Add(anchorCache);
                        }
                    }
                }
                if (Anchors.Count > 0) break;

                // Продолжение цикла
                List<double> heights = (from hostCache in bottomHostCaches
                                        where hostCache.Geom.Dims.H > 0
                                        select hostCache.Geom.Dims.H).ToList();
                if (heights.Count > 0)
                {
                    deep += heights.Max();
                    analyzedBottomHostCaches.AddRange(bottomHostCaches);
                }
                else break;
            }
        }

        //Свойства
        public Element Elem { get; set; }
        public RebarHostCache HostCache { get; set; }
        public string ReinforcementFor { get; set; }
        public string RClass { get; set; }
        public List<ReinforcementData> DataPStirrupSet { get; set; }
        public List<RebarAnchorCache> Anchors { get; set; }
        protected CoverData CovData { get; set; }

        //Структуры, классы-структуры
        protected class CoverData
        {
            protected Item All { get; set; }
            protected Item Bot { get; set; }
            protected Item Top { get; set; }
            protected Item Oth { get; set; }
            protected Item Int { get; set; }
            protected Item Ext { get; set; }

            protected class Item
            {
                public double Dst { get; set; }
                public RebarCoverType CoverType { get; set; }
            }

        }

        //Свойства
        public ReinforcementData DataX { get; set; }
        public ReinforcementData DataY { get; set; }
    }
    public class ReinforcementVoidCache : ReinforcementCache
    {
        //Конструкторы
        public ReinforcementVoidCache(FamilyInstance voidInst) : base(voidInst)
        {
            Void = voidInst;
        }

        //Методы
        public void GetDataXSet(GeometryFamilyInstanceCache geom)
        {
            if (geom.Solid == null)
            {
               if (Void.Host is Wall) geom.GetWallVoidSolid(HostCache as WallCache);
            }
            if (geom.Solid != null)
            {
                List<ReinforcementData> reinfDataXSet = new List<ReinforcementData>();
                List<PlanarFace> faces = new List<PlanarFace>();
                faces.AddRange(geom.Faces.Top);
                faces.AddRange(geom.Faces.Bottom);
                foreach (PlanarFace face in faces) 
                {
                    ReinforcementData reinfData = GetPrimaryDataX();
                    reinfData.Dir = face.FaceNormal.Normalize();
                    reinfData.StartPoint = face.Project(geom.Origins.CenterMiddleMiddle).XYZPoint + reinfData.Dir * 50 / 304.8;
                    reinfDataXSet.Add(reinfData);
                }
                DataXSet = reinfDataXSet;
            }
        }
        public void GetDataYSet(GeometryFamilyInstanceCache geom)
        {
            if (geom.Solid == null)
            {
                if (Void.Host is Wall) geom.GetWallVoidSolid(HostCache as WallCache);
            }
            if (geom.Solid != null)
            {
                List<ReinforcementData> reinfDataYSet = new List<ReinforcementData>();
                List<PlanarFace> faces = new List<PlanarFace>();
                faces.AddRange(geom.Faces.Left);
                faces.AddRange(geom.Faces.Right);
                foreach (PlanarFace face in faces)
                {
                    ReinforcementData reinfData = GetPrimaryDataY();
                    reinfData.Dir = face.FaceNormal.Normalize();
                    reinfData.StartPoint = face.Project(geom.Origins.CenterMiddleMiddle).XYZPoint + reinfData.Dir * 50 / 304.8;
                    reinfDataYSet.Add(reinfData);
                }
                DataYSet = reinfDataYSet;
            }
        }

        private ReinforcementData GetPrimaryDataX()
        {
            ReinforcementData reinfData = new ReinforcementData()
            {
                RClass = ReinfSettings.Default.reinf_RClass,
                InRunningMeters = false
            };

            if (ElementParametersAssistant.IsParameterExistAndHasValue(Void, pp_Reinf_X_D) && Void.GetParameters(pp_Reinf_X_D).First().AsDouble() > 0)
            {
                reinfData.D = Void.GetParameters(pp_Reinf_X_D).First().AsDouble();
                reinfData.Bend = ReinforcementTools.ComputeBendDiameter(reinfData.D, reinfData.RClass);
                reinfData.BarType = RebarBarTypeAssistant.GetOrCreateRebarBarType(doc, reinfData.D, 0, reinfData.RClass, false);
            }
            else if (ReinfSettings.Default.reinf_Voids_X_Type_IntId != -1)

 
            {
#if R2023
                reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Voids_X_Type_IntId)) as RebarBarType;
                reinfData.D = reinfData.BarType.BarNominalDiameter;
#elif R2024 || R2025
                reinfData.BarType = doc.GetElement(new ElementId((long)ReinfSettings.Default.reinf_Voids_X_Type_IntId)) as RebarBarType;
                reinfData.D = reinfData.BarType.BarNominalDiameter;
#else
                reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Voids_X_Type_IntId)) as RebarBarType;
                reinfData.D = reinfData.BarType.BarDiameter;
#endif
                reinfData.Bend = reinfData.BarType.StandardBendDiameter;
            }

            if (ElementParametersAssistant.IsParameterExistAndHasValue(Void, pp_Reinf_X_Step) && Void.GetParameters(pp_Reinf_X_Step).First().AsDouble() > 0)
                reinfData.Step = Void.GetParameters(pp_Reinf_X_Step).First().AsDouble();
            else reinfData.Step = ReinfSettings.Default.reinf_Voids_X_Step / 304.8;

            if (ElementParametersAssistant.IsParameterExistAndHasValue(Void, pp_Reinf_X_N) && Void.GetParameters(pp_Reinf_X_N).First().AsInteger() > 0)
                reinfData.N = Void.GetParameters(pp_Reinf_X_N).First().AsInteger();
            else reinfData.N = ReinfSettings.Default.reinf_Voids_X_N;

            return reinfData;
        }
        private ReinforcementData GetPrimaryDataY()
        {
            ReinforcementData reinfData = new ReinforcementData()
            {
                RClass = ReinfSettings.Default.reinf_RClass,
                InRunningMeters = false
            };

            if (ElementParametersAssistant.IsParameterExistAndHasValue(Void, pp_Reinf_Y_D) && Void.GetParameters(pp_Reinf_Y_D).First().AsDouble() > 0)
            {
                reinfData.D = Void.GetParameters(pp_Reinf_Y_D).First().AsDouble();
                reinfData.Bend = ReinforcementTools.ComputeBendDiameter(reinfData.D, reinfData.RClass);
                reinfData.BarType = RebarBarTypeAssistant.GetOrCreateRebarBarType(doc, reinfData.D, 0, reinfData.RClass, false);
            }
            else if (ReinfSettings.Default.reinf_Voids_Y_Type_IntId != -1)
            {
#if R2023
                reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Voids_Y_Type_IntId)) as RebarBarType;
                reinfData.D = reinfData.BarType.BarNominalDiameter;
#elif R2024 || R2025
                reinfData.BarType = doc.GetElement(new ElementId((long)ReinfSettings.Default.reinf_Voids_Y_Type_IntId)) as RebarBarType;
                reinfData.D = reinfData.BarType.BarNominalDiameter;
#else
                reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Voids_Y_Type_IntId)) as RebarBarType;
                reinfData.D = reinfData.BarType.BarDiameter;
#endif
                reinfData.Bend = reinfData.BarType.StandardBendDiameter;
            }

            if (ElementParametersAssistant.IsParameterExistAndHasValue(Void, pp_Reinf_Y_Step) && Void.GetParameters(pp_Reinf_Y_Step).First().AsDouble() > 0)
                reinfData.Step = Void.GetParameters(pp_Reinf_Y_Step).First().AsDouble();
            else reinfData.Step = ReinfSettings.Default.reinf_Voids_Y_Step /304.8;

            if (ElementParametersAssistant.IsParameterExistAndHasValue(Void, pp_Reinf_Y_N) && Void.GetParameters(pp_Reinf_Y_N).First().AsInteger() > 0)
                reinfData.N = Void.GetParameters(pp_Reinf_Y_N).First().AsInteger();
            else reinfData.N = ReinfSettings.Default.reinf_Voids_Y_N;

            return reinfData;
        }

        //Свойства
        public FamilyInstance Void { get; set; }
        public List<ReinforcementData> DataXSet { get; set; }
        public List<ReinforcementData> DataYSet { get; set; }
    }
    public class ReinforcementWallCache : ReinforcementCache
    {
        // Конструкторы
        public ReinforcementWallCache(Wall wall) : base(wall) 
        {
            Elem = wall;
            DataX = GetPrimaryDataX();
        }

        // Методы
        private ReinforcementData GetPrimaryDataX()
        {
            ReinforcementData reinfData = new ReinforcementData()
            {
                RClass = ReinfSettings.Default.reinf_RClass,
            };

            if (ElementParametersAssistant.IsParameterExistAndHasValue(Elem, pp_Reinf_X_D) && Elem.GetParameters(pp_Reinf_X_D).First().AsDouble() > 0)
            {
                reinfData.D = Elem.GetParameters(pp_Reinf_X_D).First().AsDouble();
                reinfData.Bend = ReinforcementTools.ComputeBendDiameter(reinfData.D, reinfData.RClass);
                reinfData.BarType = RebarBarTypeAssistant.GetOrCreateRebarBarType(doc, reinfData.D, 0, reinfData.RClass, false);
            }
            else if (ReinfSettings.Default.reinf_Walls_X_Type_IntId != -1)
            {
#if R2023
                reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Walls_X_Type_IntId)) as RebarBarType;
                reinfData.D = reinfData.BarType.BarNominalDiameter;
#elif R2024 || R2025
                reinfData.BarType = doc.GetElement(new ElementId((long)ReinfSettings.Default.reinf_Walls_X_Type_IntId)) as RebarBarType;
                reinfData.D = reinfData.BarType.BarNominalDiameter;
#else
                reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Walls_X_Type_IntId)) as RebarBarType;
                reinfData.D = reinfData.BarType.BarDiameter;
#endif
                reinfData.Bend = reinfData.BarType.StandardBendDiameter;
            }

            if (ElementParametersAssistant.IsParameterExistAndHasValue(Elem, pp_Reinf_X_Step) && Elem.GetParameters(pp_Reinf_X_Step).First().AsDouble() > 0)
                reinfData.Step = Elem.GetParameters(pp_Reinf_X_Step).First().AsDouble();
            else reinfData.Step = ReinfSettings.Default.reinf_Walls_X_Step / 304.8;

            return reinfData;
        }

        // Подклассы
        public class RegionCache : ReinforcementCache
        {
            // Конструкторы
            public RegionCache(Wall wall) : base(wall)
            {
                Elem = wall;
                DataY = GetPrimaryDataY();
            }

            // Методы
            private ReinforcementData GetPrimaryDataY()
            {
                ReinforcementData reinfData = new ReinforcementData()
                {
                    RClass = ReinfSettings.Default.reinf_RClass,
                };

                if (ElementParametersAssistant.IsParameterExistAndHasValue(Elem, pp_Reinf_Y_D) && Elem.GetParameters(pp_Reinf_Y_D).First().AsDouble() > 0)
                {
                    reinfData.D = Elem.GetParameters(pp_Reinf_Y_D).First().AsDouble();
                    reinfData.Bend = ReinforcementTools.ComputeBendDiameter(reinfData.D, reinfData.RClass);
                    reinfData.BarType = RebarBarTypeAssistant.GetOrCreateRebarBarType(doc, reinfData.D, 0, reinfData.RClass, false);
                }
                else if (ReinfSettings.Default.reinf_Walls_Y_Type_IntId != -1)
                {
#if R2023
                    reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Walls_Y_Type_IntId)) as RebarBarType;
                    reinfData.D = reinfData.BarType.BarNominalDiameter;
#elif R2024 || R2025
                    reinfData.BarType = doc.GetElement(new ElementId((long)ReinfSettings.Default.reinf_Walls_Y_Type_IntId)) as RebarBarType;
                    reinfData.D = reinfData.BarType.BarNominalDiameter;
#else
                    reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Walls_Y_Type_IntId)) as RebarBarType;
                    reinfData.D = reinfData.BarType.BarDiameter;
#endif
                    reinfData.Bend = reinfData.BarType.StandardBendDiameter;
                }

                if (ElementParametersAssistant.IsParameterExistAndHasValue(Elem, pp_Reinf_Y_Step) && Elem.GetParameters(pp_Reinf_Y_Step).First().AsDouble() > 0)
                    reinfData.Step = Elem.GetParameters(pp_Reinf_Y_Step).First().AsDouble();
                else reinfData.Step = ReinfSettings.Default.reinf_Walls_Y_Step / 304.8;

                return reinfData;
            }

            // Свойства
        }
        public class IntersectionCache : ReinforcementCache
        {
            //Конструкторы
            public IntersectionCache(Wall wall) : base(wall)
            {
                Elem = wall;
                DataY = GetPrimaryDataY();
                PlaceRebars = false;
            }

            //Методы
            private ReinforcementData GetPrimaryDataY()
            {
                ReinforcementData reinfData = new ReinforcementData()
                {
                    RClass = ReinfSettings.Default.reinf_RClass
                };

                if (ElementParametersAssistant.IsParameterExistAndHasValue(Elem, pp_Reinf_Edge_D) && Elem.GetParameters(pp_Reinf_Edge_D).First().AsDouble() > 0)
                {
                    reinfData.D = Elem.GetParameters(pp_Reinf_Edge_D).First().AsDouble();
                    reinfData.Bend = ReinforcementTools.ComputeBendDiameter(reinfData.D, reinfData.RClass);
                    reinfData.BarType = RebarBarTypeAssistant.GetOrCreateRebarBarType(doc, reinfData.D, 0, reinfData.RClass, false);
                }
                else if (ReinfSettings.Default.reinf_Walls_Y_Type_IntId != -1)
                {
#if R2023
                    reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Walls_Y_Type_IntId)) as RebarBarType;
                    reinfData.D = reinfData.BarType.BarNominalDiameter;
#elif R2024 || R2025
                    reinfData.BarType = doc.GetElement(new ElementId((long)ReinfSettings.Default.reinf_Walls_Y_Type_IntId)) as RebarBarType;
                    reinfData.D = reinfData.BarType.BarNominalDiameter;
#else
                    reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Walls_X_Type_IntId)) as RebarBarType;
                    reinfData.D = reinfData.BarType.BarDiameter;
#endif
                    reinfData.Bend = reinfData.BarType.StandardBendDiameter;
                }

                if (ReinfSettings.Default.reinf_Walls_Y_Edge_Step > 0)
                    reinfData.Step = ReinfSettings.Default.reinf_Walls_Y_Edge_Step / 304.8;

                else if (ElementParametersAssistant.IsParameterExistAndHasValue(Elem, pp_Reinf_X_Step) && Elem.GetParameters(pp_Reinf_X_Step).First().AsDouble() > 0)
                    reinfData.Step = Elem.GetParameters(pp_Reinf_X_Step).First().AsDouble();

                else
                    reinfData.Step = 50 / 304.8;

                return reinfData;
            }

            //Свойства
            public bool PlaceRebars { get; set; }
        }
        public class EndCache : ReinforcementCache
        {
            //Конструкторы
            public EndCache(Wall wall) : base(wall)
            {
                Elem = wall;
                DataY = GetPrimaryDataY();
            }

            //Методы
            private ReinforcementData GetPrimaryDataY()
            {
                ReinforcementData reinfData = new ReinforcementData()
                {
                    RClass = ReinfSettings.Default.reinf_RClass
                };

                if (ElementParametersAssistant.IsParameterExistAndHasValue(Elem, pp_Reinf_Edge_D) && Elem.GetParameters(pp_Reinf_Edge_D).First().AsDouble() > 0)
                {
                    reinfData.D = Elem.GetParameters(pp_Reinf_Edge_D).First().AsDouble();
                    reinfData.Bend = ReinforcementTools.ComputeBendDiameter(reinfData.D, reinfData.RClass);
                    reinfData.BarType = RebarBarTypeAssistant.GetOrCreateRebarBarType(doc, reinfData.D, 0, reinfData.RClass, false);
                }
                else if (ReinfSettings.Default.reinf_Walls_Y_Type_IntId != -1)
                {
#if R2023
                    reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Walls_Y_Type_IntId)) as RebarBarType;
                    reinfData.D = reinfData.BarType.BarNominalDiameter;
#elif R2024 || R2025
                    reinfData.BarType = doc.GetElement(new ElementId((long)ReinfSettings.Default.reinf_Walls_Y_Type_IntId)) as RebarBarType;
                    reinfData.D = reinfData.BarType.BarNominalDiameter;
                
#else
                    reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Walls_X_Type_IntId)) as RebarBarType;
                    reinfData.D = reinfData.BarType.BarDiameter;
#endif

                    reinfData.Bend = reinfData.BarType.StandardBendDiameter;
                }

                if (ReinfSettings.Default.reinf_Walls_Y_Edge_Step > 0)
                    reinfData.Step = ReinfSettings.Default.reinf_Walls_Y_Edge_Step / 304.8;

                else if (ElementParametersAssistant.IsParameterExistAndHasValue(Elem, pp_Reinf_X_Step) && Elem.GetParameters(pp_Reinf_X_Step).First().AsDouble() > 0)
                    reinfData.Step = Elem.GetParameters(pp_Reinf_X_Step).First().AsDouble();

                else 
                    reinfData.Step = 50 / 304.8;

                return reinfData;
            }
        }

    }
    public class ReinforcementColumnCache : ReinforcementCache
    {
        // Конструкторы
        public ReinforcementColumnCache(FamilyInstance inst) : base(inst) 
        {
            Elem = inst;
            DataX = GetPrimaryXData();
            DataY = GetPrimaryYData();
        }

        // Методы
        private ReinforcementData GetPrimaryXData()
        {
            ReinforcementData reinfData = new ReinforcementData()
            {
                RClass = ReinfSettings.Default.reinf_RClass
            };
            if (ElementParametersAssistant.IsParameterExistAndHasValue(Elem, pp_Reinf_Y_D) && Elem.GetParameters(pp_Reinf_Y_D).First().AsDouble() > 0)
            {
                reinfData.D = RebarStandardData.StirrupDiameters[Math.Round(Elem.GetParameters(pp_Reinf_Y_D).First().AsDouble() * 304.8)];
                reinfData.Bend = Elem.GetParameters(pp_Reinf_Y_D).First().AsDouble();
                reinfData.BarType = RebarBarTypeAssistant.GetOrCreateRebarBarType(doc, reinfData.D, reinfData.Bend, reinfData.RClass, false);
            }
            else if (ReinfSettings.Default.reinf_Columns_Stirrup_Type_IntId != -1)
            {
#if R2023
                reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Columns_Stirrup_Type_IntId)) as RebarBarType;
                RebarBarType yBarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Columns_Y_Type_IntId)) as RebarBarType;
                reinfData.D = reinfData.BarType.BarNominalDiameter;
                reinfData.Bend = yBarType.BarNominalDiameter;
#elif R2024 || R2025
                reinfData.BarType = doc.GetElement(new ElementId((long)ReinfSettings.Default.reinf_Columns_Stirrup_Type_IntId)) as RebarBarType;
                RebarBarType yBarType = doc.GetElement(new ElementId((long)ReinfSettings.Default.reinf_Columns_Y_Type_IntId)) as RebarBarType;
                reinfData.D = reinfData.BarType.BarNominalDiameter;
                reinfData.Bend = yBarType.BarNominalDiameter;
#else
                reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Walls_X_Type_IntId)) as RebarBarType;
                RebarBarType yBarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Walls_X_Type_IntId)) as RebarBarType;
                reinfData.D = reinfData.BarType.BarDiameter;
                reinfData.Bend = yBarType.BarDiameter;
#endif
            }

            if (ElementParametersAssistant.IsParameterExistAndHasValue(Elem, pp_Reinf_X_Step) && Elem.GetParameters(pp_Reinf_X_Step).First().AsDouble() > 0)
                reinfData.Step = Elem.GetParameters(pp_Reinf_X_Step).First().AsDouble();
            else reinfData.Step = ReinfSettings.Default.reinf_Columns_Stirrup_Step / 304.8;

            return reinfData;
        }
        private ReinforcementData GetPrimaryYData()
        {
            ReinforcementData reinfData = new ReinforcementData()
            {
                RClass = ReinfSettings.Default.reinf_RClass
            };
            if (ElementParametersAssistant.IsParameterExistAndHasValue(Elem, pp_Reinf_Y_D) && Elem.GetParameters(pp_Reinf_Y_D).First().AsDouble() > 0)
            {
                reinfData.D = Elem.GetParameters(pp_Reinf_Y_D).First().AsDouble();
                reinfData.Bend = ReinforcementTools.ComputeBendDiameter(reinfData.D, reinfData.RClass);
                reinfData.BarType = RebarBarTypeAssistant.GetOrCreateRebarBarType(doc, reinfData.D, 0, reinfData.RClass, false);
            }
            else if (ReinfSettings.Default.reinf_Columns_Stirrup_Type_IntId != -1)
            {
#if R2023
                reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Columns_Y_Type_IntId)) as RebarBarType;
                reinfData.D = reinfData.BarType.BarNominalDiameter;
#elif R2024 || R2025
                reinfData.BarType = doc.GetElement(new ElementId((long)ReinfSettings.Default.reinf_Columns_Y_Type_IntId)) as RebarBarType;
                reinfData.D = reinfData.BarType.BarNominalDiameter;
#else
                reinfData.BarType = doc.GetElement(new ElementId(ReinfSettings.Default.reinf_Walls_Y_Type_IntId)) as RebarBarType;
                reinfData.D = reinfData.BarType.BarDiameter;
#endif
            }

            if (ElementParametersAssistant.IsParameterExistAndHasValue(Elem, pp_Reinf_Y_N) && Elem.GetParameters(pp_Reinf_Y_N).First().AsInteger() > 0)
                reinfData.N = Elem.GetParameters(pp_Reinf_Y_N).First().AsInteger();
            else reinfData.N = ReinfSettings.Default.reinf_Columns_Y_N;

            return reinfData;
        }
    }
    #endregion

    #region Rebars
    public class RebarContainerCache
    {
        // Поля
        private protected Document doc;

        // Конструкторы
        public RebarContainerCache(RebarContainer container)
        {
            doc = container.Document;
            Elem = container;
            ElemType = (RebarContainerType)doc.GetElement(container.GetTypeId());
            ElemTypeName = ElemType.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_NAME).AsString();
            BBox = container.get_BoundingBox(doc.ActiveView);
            Transform = BBox.Transform;
            Origin = Transform.OfPoint(BBox.Min);
            Center = Line.CreateBound(Transform.OfPoint(BBox.Min), Transform.OfPoint(BBox.Max)).Evaluate(0.5, true);
            PhaseId = container.get_Parameter(BuiltInParameter.PHASE_CREATED).AsElementId();
            Host = doc.GetElement(container.GetHostId());
            if (ElemType.get_Parameter(Guid.Parse(p_Dims_InRunningMeters)) != null
                && ElemType.get_Parameter(Guid.Parse(p_Dims_InRunningMeters)).AsInteger() == 1) InMeters = true;
            else InMeters = false;
            ATMark = null;

            RCICs = new List<RebarCache>();
            for (int i = 0; i < container.ItemsCount; i++)
            {
                RCICs.Add(new RebarCache(doc, container.GetItem(i)));
            };

            if (container.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).HasValue && container.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).AsString() != "")
                Mark = container.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).AsString();
            else Mark = null;

            if (container.AssemblyInstanceId != ElementId.InvalidElementId) AIName = doc.GetElement(container.AssemblyInstanceId).Name;
            else AIName = null;

            if (container.get_Parameter(new Guid(p_Identity_Zone)) != null) Zone = container.get_Parameter(new Guid(p_Identity_Zone)).AsString();
            else Zone = null;
        }
        public DirectShape CreateHost(Document doc, Category cat, string name, XYZ origin)
        {
            Solid hostSolid = GeometryTools.CreateSolidFromBBox(BBox, origin);
            DirectShape host = DirectShape.CreateElement(doc, cat.Id);
            host.SetShape(new List<GeometryObject> { hostSolid });
            host.SetName(name);
            doc.Regenerate();
            RebarCoverAssistant.SetRebarCoversToHost(host, doc, 0);
            host.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set(name);
            return host;
        }
        public double CalculateMass()
        {
            double volume = 0;
            if (InMeters)
            {
                foreach (RebarCache rp in RCICs)
                {
                    if (rp.PrimaryData.InRunningMeters) volume += rp.Volume / rp.Ltot * (1000 / 304.8);
                    else if (rp.Rule != RebarLayoutRule.Single) volume += rp.Volume / rp.PrimaryData.N * Math.Round((1000 / 304.8) / rp.PrimaryData.Step);
                    else volume += rp.Volume;
                }
            }
            else foreach (RebarCache rp in RCICs) { volume += rp.Volume; };
            double mass = 7850 * (volume * Math.Pow(304.8, 3)) / Math.Pow(10, 9);
            return mass;
        }
        public double GetAmount()
        {
            double amount = 1 / (double)Elem.ItemsCount;
            if (InMeters) foreach (RebarCache rp in RCICs) { if (rp.PrimaryData.InRunningMeters) amount = Math.Round(rp.Ltot * 304.8) / 1000 / (double)Elem.ItemsCount; break; };
            return amount;
        }
        public string GetPartitionName()
        {
            bool condition1 = Host is FamilyInstance;
            bool condition2 = false;
            bool condition3 = false;
            if (condition1)
            {
                condition2 = (Host as FamilyInstance).Symbol.get_Parameter(Guid.Parse(p_Dims_Width)) != null;
                condition3 = (Host as FamilyInstance).Symbol.get_Parameter(Guid.Parse(p_Dims_Height)) != null;
            }
            string suffix = "";
            if (condition1 & condition2 & condition3)
            {
                string hostB = (Host as FamilyInstance).Symbol.get_Parameter(Guid.Parse(p_Dims_Width)).AsValueString();
                string hostH = (Host as FamilyInstance).Symbol.get_Parameter(Guid.Parse(p_Dims_Height)).AsValueString();
                suffix = "_" + hostB + "x" + hostH + "(h)";
            }
            return "03_Каркасы" + suffix;
        }

        public RebarContainer Elem { get; private set; }
        public RebarContainerType ElemType { get; private set; }
        public string ElemTypeName { get; private set; }
        public BoundingBoxXYZ BBox { get; private set; }
        public Transform Transform { get; private set; }
        public XYZ Origin { get; private set; }
        public XYZ Center { get; private set; }
        public ElementId PhaseId { get; private set; }
        public Element Host { get; set; }
        public string ATMark { get; set; }
        public List<RebarCache> RCICs { get; private set; }
        public string Mark { get; private set; }
        public string AIName { get; private set; }
        public bool InMeters { get; }
        public string Zone { get; private set; }


    }
    public class RebarCache
    {
        // Поля
        private protected Document doc;

        // Конструкторы
        public RebarCache(Rebar rebar)
        {
            this.doc = rebar.Document;
            Rebar = rebar;
            Host = doc.GetElement(rebar.GetHostId());
            GetPrimaryData(rebar);

            // Данные по параметрам
            Partition = rebar.get_Parameter(BuiltInParameter.NUMBER_PARTITION_PARAM).AsString();
            PhaseId = Host.get_Parameter(BuiltInParameter.PHASE_CREATED).AsElementId();

            Normal = rebar.GetShapeDrivenAccessor().Normal;
            Rule = rebar.LayoutRule;
            HookTypes = new List<RebarHookType> { (RebarHookType)doc.GetElement(rebar.GetHookTypeId(0)), (RebarHookType)doc.GetElement(rebar.GetHookTypeId(1)) };
            HookOrients = new List<RebarHookOrientation> { rebar.GetHookOrientation(0), rebar.GetHookOrientation(1) };
#if R2023 || R2024 || R2025
            HookAngles = new List<double> { rebar.GetHookRotationAngle(0), rebar.GetHookRotationAngle(1) };
#else
            HookAngles = new List<double> 
            { 
                rebar.get_Parameter(BuiltInParameter.REBAR_HOOK_ANGLE).AsDouble(),
                rebar.get_Parameter(BuiltInParameter.REBAR_HOOK_ANGLE).AsDouble()
            };
#endif

            Shape = (RebarShape)doc.GetElement(rebar.GetShapeId());
            if (Shape.SimpleLine && HookTypes[0] == null && HookTypes[1] == null) IsSimple = true;
            else IsSimple = false;
            Style = Shape.RebarStyle;

            // Данные по сборкам
            if (rebar.AssemblyInstanceId != ElementId.InvalidElementId)
            {
                AIName = doc.GetElement(rebar.AssemblyInstanceId).Name;
                ParentId = rebar.AssemblyInstanceId;
                ATMark = doc.GetElement(doc.GetElement(rebar.AssemblyInstanceId).GetTypeId()).get_Parameter(BuiltInParameter.WINDOW_TYPE_ID).AsString();
            }
            else
            {
                AIName = null;
                ParentId = Host.Id;
                ATMark = null;
            }

            CenterLineSets = new List<List<Curve>>();
#if R2024 || R2025
            for (int i = 0; i < rebar.Quantity; i++) CenterLineSets.Add(
                rebar.GetTransformedCenterlineCurves(false, true, true, MultiplanarOption.IncludeOnlyPlanarCurves, i).ToList());
#else
            for (int i = 0; i < rebar.Quantity; i++) CenterLineSets.Add(
                rebar.GetCenterlineCurves(false, true, true, MultiplanarOption.IncludeOnlyPlanarCurves, i).ToList());
#endif
        }
        public RebarCache(Document doc, RebarContainerItem rci)
        {
            this.doc = doc;
            RCI = rci;
            GetPrimaryData(rci);

            Normal = rci.Normal;
            Rule = rci.LayoutRule;
            HookTypes = new List<RebarHookType> { (RebarHookType)doc.GetElement(rci.GetHookTypeId(0)), (RebarHookType)doc.GetElement(rci.GetHookTypeId(1)) };
            HookOrients = new List<RebarHookOrientation> { rci.GetHookOrientation(0), rci.GetHookOrientation(1) };
            Shape = (RebarShape)doc.GetElement(rci.RebarShapeId);
            Style = Shape.RebarStyle;

            Ltot = PrimaryData.CenterLines.Sum(line => line.Length);
            Volume = rci.Volume;
        }

        // Методы
        public void MatchLayoutRuleFromRebar(RebarContainerItem targetRCI, int n)
        {
            if (Rebar != null)
            {
                if (Rule == RebarLayoutRule.Single | n == 1) targetRCI.SetLayoutAsSingle();
                else
                {
                    double step = Rebar.MaxSpacing;
                    double L = (n - 1) * step;
                    bool side = Rebar.GetShapeDrivenAccessor().BarsOnNormalSide;
                    List<bool> includings = new List<bool> { Rebar.IncludeFirstBar, Rebar.IncludeLastBar };
                    switch (Rule)
                    {
                        case RebarLayoutRule.FixedNumber:
                            targetRCI.SetLayoutAsFixedNumber(n, L, side, includings[0], includings[1]);
                            break;
                        case RebarLayoutRule.MaximumSpacing:
                            targetRCI.SetLayoutAsMaximumSpacing(step, L, side, includings[0], includings[1]);
                            break;
                        case RebarLayoutRule.NumberWithSpacing:
                            targetRCI.SetLayoutAsNumberWithSpacing(n, step, side, includings[0], includings[1]);
                            break;
                    }
                };
            }
        }
        public void MatchLayoutRuleFromRCI(Rebar targetRebar)
        {
            if (RCI != null)
            {
                if (Rule == RebarLayoutRule.Single) targetRebar.GetShapeDrivenAccessor().SetLayoutAsSingle();
                else
                {
                    int n = RCI.Quantity;
                    double L = RCI.ArrayLength;
                    double step = RCI.MaxSpacing;
                    bool side = RCI.BarsOnNormalSide;
                    List<bool> includings = new List<bool> { RCI.IncludeFirstBar, RCI.IncludeLastBar };

                    if (Rule == RebarLayoutRule.FixedNumber || n == 1)
                        targetRebar.GetShapeDrivenAccessor().SetLayoutAsFixedNumber(n, L, side, includings[0], includings[1]);
                    else if (Rule == RebarLayoutRule.MaximumSpacing)
                        targetRebar.GetShapeDrivenAccessor().SetLayoutAsMaximumSpacing(step, L, side, includings[0], includings[1]);
                    else if (Rule == RebarLayoutRule.NumberWithSpacing && 1 <= PrimaryData.N && PrimaryData.N <= 1002)
                        targetRebar.GetShapeDrivenAccessor().SetLayoutAsNumberWithSpacing(n, step, side, includings[0], includings[1]);
                }
            }
        }
        public void MatchLayoutRuleFromRCI(RebarContainerItem targetRCI)
        {
            if (RCI != null)
            {
                if (Rule == RebarLayoutRule.Single) targetRCI.SetLayoutAsSingle();
                else
                {
                    int n = RCI.Quantity;
                    double L = RCI.ArrayLength;
                    double step = RCI.MaxSpacing;
                    bool side = RCI.BarsOnNormalSide;
                    List<bool> includings = new List<bool> { RCI.IncludeFirstBar, RCI.IncludeLastBar };

                    switch (Rule)
                    {
                        case RebarLayoutRule.FixedNumber:
                            targetRCI.SetLayoutAsFixedNumber(n, L, side, includings[0], includings[1]);
                            break;
                        case RebarLayoutRule.MaximumSpacing:
                            targetRCI.SetLayoutAsMaximumSpacing(step, L, side, includings[0], includings[1]);
                            break;
                        case RebarLayoutRule.NumberWithSpacing:
                            targetRCI.SetLayoutAsNumberWithSpacing(n, step, side, includings[0], includings[1]);
                            break;
                    }
                }
            }
        }

        public List<LineSetData> GetLineSetsData()
        {
            Rebar rebar = Rebar;
#if R2024 || R2025
            XYZ startOrigin = rebar.GetMovedBarTransform(0).Origin;
            IList<Curve> startLines = rebar.GetTransformedCenterlineCurves(false, true, true, MultiplanarOption.IncludeOnlyPlanarCurves, 0);
#else
            IList<Curve> startLines = rebar.GetCenterlineCurves(false, true, true, MultiplanarOption.IncludeOnlyPlanarCurves, 0);
            XYZ startOrigin = startLines.First().GetEndPoint(0);
#endif
            List<LineSetData> data = new List<LineSetData> { new LineSetData(startLines, startOrigin) };
            Transform negativeStepTransform = Transform.CreateTranslation(-PrimaryData.Dir * rebar.MaxSpacing);


            if (rebar.Quantity > 1)
            {
                for (int i = 1; i < rebar.Quantity; i++)
                {
                    if (rebar.DoesBarExistAtPosition(i))
                    {
#if R2024 || R2025
                        XYZ currentOrigin = rebar.GetMovedBarTransform(i).Origin;
#else
                        XYZ currentOrigin = rebar.GetCenterlineCurves(false, true, true, MultiplanarOption.IncludeOnlyPlanarCurves, i).First().GetEndPoint(0);
#endif
                        bool condition1 = currentOrigin.IsAlmostEqualTo(data[data.Count() - 1].Origin);
                        bool condition2 = currentOrigin.IsAlmostEqualTo(data[data.Count() - 1].Origin + PrimaryData.Dir * rebar.MaxSpacing * data[data.Count() - 1].N);
                        bool condition3 = currentOrigin.IsAlmostEqualTo(data[data.Count() - 1].Origin - PrimaryData.Dir * rebar.MaxSpacing * 2 * data[data.Count() - 1].N);
                        if (condition1 | condition2 | condition3)
                        {
                            data[data.Count - 1].N += 1;
                            if (condition3)
                            {
                                IList<Curve> lines = new List<Curve>();
                                foreach (Curve line in data[data.Count - 1].Curves)
                                {
                                    line.CreateTransformed(negativeStepTransform);
                                    lines.Add(line);
                                }
                                data[data.Count - 1].Curves = lines;
                            }
                        }
#if R2024 || R2025
                        else data.Add(new LineSetData(rebar.GetTransformedCenterlineCurves(false, true, true, MultiplanarOption.IncludeOnlyPlanarCurves, i), currentOrigin));
#else
                        else data.Add(new LineSetData(rebar.GetCenterlineCurves(false, true, true, MultiplanarOption.IncludeOnlyPlanarCurves, i), currentOrigin));
#endif
                    }
                }
            }
            return data;
        }
        public bool HasMovedBar()
        {
            Rebar rebar = Rebar;
            for (int i = 0; i < rebar.Quantity; i++)
            {
#if R2024 || R2025
                XYZ barOrigin = rebar.GetMovedBarTransform(i).Origin;
#else
                XYZ barOrigin = rebar.GetCenterlineCurves(false, true, true, MultiplanarOption.IncludeOnlyPlanarCurves, i).First().GetEndPoint(0);
#endif
                bool check = rebar.DoesBarExistAtPosition(i);
                if (!barOrigin.IsAlmostEqualTo(new XYZ()) | !check) return true;
            }
            return false;
        }

        private void GetPrimaryData(Rebar rebar)
        {
            ReinforcementData data = new ReinforcementData
            {
                BarType = (RebarBarType)doc.GetElement(rebar.GetTypeId()),
                Dir = rebar.GetShapeDrivenAccessor().GetDistributionPath().Direction,
#if R2024 || R2025
                CenterLines = rebar.GetTransformedCenterlineCurves(false, true, true, MultiplanarOption.IncludeOnlyPlanarCurves, 0).ToList(),
#else
                CenterLines = rebar.GetCenterlineCurves(false, true, true, MultiplanarOption.IncludeOnlyPlanarCurves, 0).ToList(),
#endif
            };

#if R2023 || R2024 || R2025
            data.D = data.BarType.BarNominalDiameter;
#else
            data.D = data.BarType.BarDiameter;
#endif

            if (data.BarType.get_Parameter(Guid.Parse(p_Dims_InRunningMeters)) != null
                && data.BarType.get_Parameter(Guid.Parse(p_Dims_InRunningMeters)).AsInteger() == 1)
                data.InRunningMeters = true;
            else
                data.InRunningMeters = false;
            PrimaryData = data;
        }
        private void GetPrimaryData(RebarContainerItem rci)
        {
            ReinforcementData data = new ReinforcementData
            {
                BarType = (RebarBarType)doc.GetElement(rci.BarTypeId),
                Dir = rci.GetDistributionPath().Direction,
                CenterLines = rci.GetCenterlineCurves(false, true, true).ToList(),
                N = rci.Quantity,
            };

#if R2023 || R2024 || R2025
            data.D = data.BarType.BarNominalDiameter;
#else
            data.D = data.BarType.BarDiameter;
#endif

            if (data.BarType.get_Parameter(Guid.Parse(p_Dims_InRunningMeters)) != null
                && data.BarType.get_Parameter(Guid.Parse(p_Dims_InRunningMeters)).AsInteger() == 1)
                data.InRunningMeters = true;
            else
                data.InRunningMeters = false;

            if (Rule != RebarLayoutRule.Single) data.Step = rci.MaxSpacing;
            else data.Step = 0;
            PrimaryData = data;
        }

        // Свойства
        public Rebar Rebar { get; private set; }
        public RebarContainerItem RCI { get; private set; }
        public string Partition { get; private set; }
        public XYZ Normal { get; private set; }
        public RebarLayoutRule Rule { get; private set; }
        public List<RebarHookType> HookTypes { get; private set; }
        public List<RebarHookOrientation> HookOrients { get; private set; }
        public List<double> HookAngles { get; private set; }
        public RebarShape Shape { get; private set; }
        public bool IsSimple { get; private set; }
        public RebarStyle Style { get; private set; }
        public Element Host { get; private set; }
        public ElementId PhaseId { get; private set; }
        public string AIName { get; private set; }
        public ElementId ParentId { get; private set; }
        public string ATMark { get; private set; }
        public List<List<Curve>> CenterLineSets { get; private set; }
        public ReinforcementData PrimaryData { get; private set; }
        public double Ltot { get; }
        public double Volume { get; }

        // Подклассы
        public class LineSetData
        {
            public LineSetData(IList<Curve> curves, XYZ origin)
            {
                Curves = curves;
                N = 1;
                Origin = origin;

                Points = (from curve in curves
                          where curve is Line
                          select (curve as Line).GetEndPoint(0)).ToList();
                Points.Add((from curve in curves
                            where curve is Line
                            select (curve as Line).GetEndPoint(1)).Last());
            }
            public IList<Curve> Curves { get; set; }
            public int N { get; set; }
            public XYZ Origin { get; set; }
            public List<XYZ> Points { get; set; }
        }
    }
    public class RebarAnchorCache : RebarCache
    {
        // Конструкторы
        public RebarAnchorCache(Rebar rebar, RebarHostCache anchoredHostCache) : base(rebar)
        {
            AnchoredHostCache = anchoredHostCache;
            GetAnchorPartsData();
        }

        public RebarAnchorCache(Document doc, RebarContainerItem rci, RebarHostCache anchoredHostCache) : base(doc, rci)
        {
            AnchoredHostCache = anchoredHostCache;
            GetAnchorPartsData();
        }

        // Методы
        private void GetAnchorPartsData()
        {
            if (AnchoredHostCache != null)
            {
                if (AnchoredHostCache.Geom.Solid == null) AnchoredHostCache.Geom.GetSolidData();
                
                AnchorPartDatas = new List<AnchorPartData>();
                foreach (List<Curve> lines in CenterLineSets)
                {
                    AnchorPartData data = new AnchorPartData();
                    data.Lines = new List<Curve>();
                    foreach (Curve cutLine in PrimaryData.CenterLines)
                    {
                        List<Curve> spotLines = AnchoredHostCache.Geom.Solid.IntersectWithCurve(cutLine, null).ToList();
                        if (spotLines.Count > 0) data.Lines.AddRange(spotLines);
                    }
                    data.Length = data.Lines.Sum(line => line.Length);

                    List<XYZ> points = (from line in data.Lines
                                        select line.GetEndPoint(0)).ToList();
                    points.Add((from line in data.Lines
                                select line.GetEndPoint(1)).Last());
                    points = points.OrderBy(point => point, new Sorting.XYZCoordsComparer()).ToList();
                    data.BottomPoint = points.First();
                    data.TopPoint = points.Last();
                    AnchorPartDatas.Add(data);
                }
            }
        }

        // Структуры
        public struct AnchorPartData
        {
            public List<Curve> Lines;
            public XYZ BottomPoint;
            public XYZ TopPoint;
            public double Length;
        }

        // Свойства
        public RebarHostCache AnchoredHostCache { get; set; }
        public List<AnchorPartData> AnchorPartDatas { get; set; }
    }
#endregion
}
