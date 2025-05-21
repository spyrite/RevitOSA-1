using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using static RevitOSA.CoreMain.FB.ExtractingTools;
using Autodesk.Revit.Creation;

using Document = Autodesk.Revit.DB.Document;

using Rebar = Autodesk.Revit.DB.Structure.Rebar;
using ReinfSettings = RevitOSA.CoreSettings.Properties.Reinforcement;
using ReinforcementData = RevitOSA.CoreMain.Caching.ReinforcementData;

using static RevitOSA.CoreSettings.ResourcesFP.RevitParameters;
using static RevitOSA.CoreSettings.ResourcesFP.ReinforcementPartitionNames;
using RevitOSA.CoreSettings.ResourcesFP;
using RevitOSA.CoreMain.Caching;

namespace RevitOSA.CoreMain.FB
{
    public enum TransferMode
    {
        Copy,
        Move
    }

    public enum AnchorMode
    {
        AnchorCompress,
        AnchorTense,
        OverlapCompress,
        OverlapTense
    }

    #region CreateReinforcement
    public static class BeamReinforcement
    {

    }
    public static class CageReinforcement
    {
        public static void CreateX()
        {

        }
        public static void CreateY()
        {

        }
        public static void CreateZ()
        {

        }
    }
    public static class ColumnReinforcement
    {
        public static void CreateVertical()
        {

        }
        public static void CreateVerticalStirrups()
        {

        }
        public static void CreateHorizontalSirrups()
        {

        }
    }
    public static class FoundationReinforcement
    {

    }
    public static class VoidReinforcement
    {
        private static Document doc;
        private static VoidCache vCache;
        private static RebarHostCache hostCache;
        private static List<RebarCache> RCs;
        private static List<Rebar> createdRebars;

        public static VoidCache GetWallVoidCacheWithReinfData(FamilyInstance wallVoid)
        {
            if (wallVoid.Host is Wall)
            {
                //Инициализация
                doc = wallVoid.Document;
                vCache = new VoidCache(wallVoid);
                hostCache = new WallCache(wallVoid.Host as Wall);
                vCache.HostCache = hostCache;
                vCache.Reinf.HostCache = hostCache;
                RCs = (from rebar in hostCache.ExistReinfData.GetRebarsInHost()
                       select new RebarCache(rebar)).ToList();

                //Получение первичных данных по армированию
                vCache.Reinf.GetDataXSet(vCache.Geom);
                vCache.Reinf.GetDataYSet(vCache.Geom);

                //Построение вспомогательных твёрдых тел - солидов
                double rebarDX = vCache.Reinf.DataXSet.First().D;
                double rebarAncX = ReinforcementTools.ComputeAorOVLength(rebarDX, hostCache.BClass, vCache.Reinf.RClass, AnchorMode.AnchorTense);
                double rebarDZ = vCache.Reinf.DataYSet.First().D;
                double rebarAncZ = ReinforcementTools.ComputeAorOVLength(rebarDZ, hostCache.BClass, vCache.Reinf.RClass, AnchorMode.AnchorCompress);

                vCache.GetAttachedElemsForWallVoid(rebarAncX, rebarAncZ);
                Solid solid = vCache.GetSolidAroundVoid(rebarAncX, rebarAncZ);

                //Построение линий
                double offsetDst = 0;
                for (int i = 0; i < vCache.Reinf.DataYSet.Count; i++)
                {
                    ReinforcementData reinfData = vCache.Reinf.DataYSet[i];
                    XYZ p0 = reinfData.StartPoint - hostCache.Geom.Dirs.Z * (hostCache.Geom.Dims.H / 2 + rebarAncZ);
                    XYZ p1 = reinfData.StartPoint + hostCache.Geom.Dirs.Z * (hostCache.Geom.Dims.H / 2 + rebarAncZ);
                    Line centerCutline = Line.CreateBound(p0, p1);
                    Line centerSpotline = solid.IntersectWithCurve(centerCutline, null).ToList().First() as Line;
                    if (offsetDst == 0)
                    {
                        RebarCache nearestRC = RebarTools.GetNearestRebarCache(RCs, centerSpotline, hostCache.Geom.Dirs.Y, out offsetDst);
                        offsetDst -= nearestRC.PrimaryData.D / 2 + reinfData.D / 2;
                    }
                    reinfData.CenterLines = new List<Curve> { centerSpotline };
                    reinfData.OffsetDst = offsetDst;
                    vCache.Reinf.DataYSet[i] = reinfData;
                }
                for (int i = 0; i < vCache.Reinf.DataXSet.Count; i++)
                {
                    ReinforcementData reinfData = vCache.Reinf.DataXSet[i];
                    XYZ p0 = reinfData.StartPoint - hostCache.Geom.Dirs.X * (hostCache.Geom.Dims.L / 2 + rebarAncX);
                    XYZ p1 = reinfData.StartPoint + hostCache.Geom.Dirs.X * (hostCache.Geom.Dims.L / 2 + rebarAncX);
                    Line centerCutline = Line.CreateBound(p0, p1);
                    Line centerSpotline = solid.IntersectWithCurve(centerCutline, null).ToList().First() as Line;
                    reinfData.CenterLines = new List<Curve> { centerSpotline };
                    reinfData.OffsetDst = offsetDst - vCache.Reinf.DataYSet.First().D / 2 - reinfData.D / 2;
                    vCache.Reinf.DataXSet[i] = reinfData;
                }

                //Получение данных для создания П-образных хомутов
                vCache.Reinf.DataPStirrupSet = new List<ReinforcementData>();
                foreach (PlanarFace face in vCache.Geom.Faces.FrontContour)
                {
                    double extrudeDst = hostCache.Geom.Dims.T * 2;
                    Solid catchSolid = GeometryTools.GetExtendedSolidFromFace(face, 0, 0, extrudeDst, false);
                    if (catchSolid != null)
                    {
                        List<RebarCache> filteredRCs = (from rc in RCs
                                                        where rc.Style != RebarStyle.StirrupTie
                                                        && rc.Partition != reinfPartName_PStirrups
                                                        && ((rc.CenterLineSets.First().First() as Line).Direction.IsAlmostEqualTo(face.FaceNormal)
                                                        || (rc.CenterLineSets.First().Last() as Line).Direction.IsAlmostEqualTo(face.FaceNormal)
                                                        || (-(rc.CenterLineSets.First().First() as Line).Direction).IsAlmostEqualTo(face.FaceNormal)
                                                        || (-(rc.CenterLineSets.First().Last() as Line).Direction).IsAlmostEqualTo(face.FaceNormal))
                                                        select rc).ToList();

                        List<RebarCache> catchedRCs = new List<RebarCache>();
                        List<List<List<Curve>>> lineSets = new List<List<List<Curve>>>();
                        List<ElementId> usedIds = new List<ElementId>();

                        //Поиск элементов несущей арматуры и стержней внутри этого элемента, которые пересекаются с твёрдым телом,
                        //полученным путём выдавливания текущей грани на расстояние 2 толщины железобетонного элемента
                        foreach (RebarCache rc in filteredRCs)
                        {
                            if (!usedIds.Contains(rc.Rebar.Id))
                            {
                                bool next = false;
                                List<Curve> cutlines1 = new List<Curve>();
                                List<Curve> cutlines2 = new List<Curve>();

                                if (rc.IsSimple)
                                {
                                    cutlines1.AddRange(from lineSet in rc.CenterLineSets select lineSet.First());
                                }

                                else
                                {
                                    cutlines1.AddRange(from lineSet in rc.CenterLineSets select lineSet.First());
                                    cutlines2.AddRange(from lineSet in rc.CenterLineSets select lineSet.Last());
                                }
                                RebarCache catchedRC = null;

                                List<Curve> lines1 = new List<Curve>();
                                List<Curve> lines2 = new List<Curve>();
                                XYZ offsetDir;
                                if (rc.Rule == RebarLayoutRule.Single) offsetDir = rc.Normal;
                                else offsetDir = rc.PrimaryData.Dir;

                                Transform transform = Transform.CreateTranslation(offsetDir * rc.PrimaryData.D + face.FaceNormal * (rc.PrimaryData.D / 2 + 15 / 304.8));

                                for (int i = 0; i < cutlines1.Count; i++)
                                {
                                    List<Curve> spotlines1 = catchSolid.IntersectWithCurve(cutlines1[i], null).ToList();
                                    if (spotlines1.Count > 0)
                                    {
                                        lines1.Add(spotlines1.First().CreateTransformed(transform));
                                        if (catchedRC == null)
                                        {
                                            catchedRC = rc;
                                            if (rc.IsSimple)
                                            {
                                                RebarCache counterpartRC = GetCounterpartRebarCache(rc, filteredRCs);
                                                if (counterpartRC == null) { next = true; break; }
                                                usedIds.Add(counterpartRC.Rebar.Id);
                                                cutlines2.AddRange(from lineSet in counterpartRC.CenterLineSets select lineSet.First());
                                            }
                                        }
                                        List<Curve> spotlines2 = catchSolid.IntersectWithCurve(cutlines2[i], null).ToList();
                                        if (spotlines2.Count > 0) lines2.Add(spotlines2.First().CreateTransformed(transform));
                                    }
                                }
                                if (next) continue;
                                if (catchedRC != null) { catchedRCs.Add(catchedRC); lineSets.Add(new List<List<Curve>> { lines1, lines2 }); }
                            }
                        }

                        //Сбор данных для построения П-образных хомутов
                        for (int i = 0; i < catchedRCs.Count; i++)
                        {
                            RebarCache rc = catchedRCs[i];
                            ReinforcementData reinfData = new ReinforcementData
                            {
                                D = rc.PrimaryData.D,
                                RClass = ReinfSettings.Default.reinf_RClass,
                                InRunningMeters = false,
                                N = lineSets[i][0].Count
                            };

                            if (rc.Rule == RebarLayoutRule.Single) { reinfData.Step = 0; reinfData.Dir = rc.Normal; }
                            else { reinfData.Step = rc.Rebar.MaxSpacing; reinfData.Dir = rc.PrimaryData.Dir; }

                            List<Curve> lines = new List<Curve> { lineSets[i][0][0], lineSets[i][1][0] };

                            List<XYZ> points = new List<XYZ>();
                            Line line1 = lines.First() as Line;
                            Line line2 = lines.Last() as Line;
                            if (line1.Direction.IsAlmostEqualTo(face.FaceNormal)) { points.Add(line1.GetEndPoint(1) - face.FaceNormal * reinfData.D / 2); points.Add(line1.GetEndPoint(0)); }
                            else { points.Add(line1.GetEndPoint(0) - face.FaceNormal * reinfData.D / 2); points.Add(line1.GetEndPoint(1)); }

                            if (line2.Direction.IsAlmostEqualTo(face.FaceNormal)) { points.Add(line2.GetEndPoint(0)); points.Add(line2.GetEndPoint(1) - face.FaceNormal * reinfData.D / 2); }
                            else { points.Add(line2.GetEndPoint(1)); points.Add(line2.GetEndPoint(0) - face.FaceNormal * reinfData.D / 2); }

                            reinfData.CenterLines = new List<Curve>();
                            for (int j = 0; j < points.Count - 1; j++) reinfData.CenterLines.Add(Line.CreateBound(points[j], points[j + 1]));
                            reinfData.BarType = RebarBarTypeAssistant.GetOrCreateRebarBarType(doc, reinfData.D, 0, reinfData.RClass, false);
                            vCache.Reinf.DataPStirrupSet.Add(reinfData);
                        }
                    }
                }
            }
            return vCache;
        }
        public static List<Rebar> CreateWallVoidRebars(VoidCache wallVoidCache)
        {
            doc = wallVoidCache.Elem.Document;
            vCache = wallVoidCache;
            hostCache = vCache.HostCache;
            createdRebars = new List<Rebar>();
            List<ReinforcementData> reinfDataSet = new List<ReinforcementData>();
            if (vCache.Reinf.DataYSet != null) reinfDataSet.AddRange(vCache.Reinf.DataYSet);
            if (vCache.Reinf.DataXSet != null) reinfDataSet.AddRange(vCache.Reinf.DataXSet);

            foreach (ReinforcementData reinfData in reinfDataSet)
            {
                for (int i = -1; i < 2; i += 2)
                {
                    Transform transform = Transform.CreateTranslation(hostCache.Geom.Dirs.Y * i * reinfData.OffsetDst);
                    List<Curve> lines = (from line in reinfData.CenterLines
                                         select line.CreateTransformed(transform)).ToList();
                    CreateRebarFromReinfData(reinfData, lines);
                }
            }

            foreach (ReinforcementData reinfData in vCache.Reinf.DataPStirrupSet) CreateRebarFromReinfData(reinfData, reinfData.CenterLines);
            foreach (Rebar rebar in createdRebars) SetRebarParameters(rebar);
            return createdRebars;
        }
        private static void CreateRebarFromReinfData(ReinforcementData reinfData, List<Curve> lines)
        {
            Rebar rebar = Rebar.CreateFromCurves(doc, RebarStyle.Standard, reinfData.BarType, null, null, hostCache.Elem, reinfData.Dir,
                                     lines, RebarHookOrientation.Left, RebarHookOrientation.Left, true, false);
            doc.Regenerate();
            if (reinfData.N > 1) rebar.GetShapeDrivenAccessor().SetLayoutAsNumberWithSpacing(reinfData.N, reinfData.Step, true, true, true);
            createdRebars.Add(rebar);
        }
        private static RebarCache GetCounterpartRebarCache(RebarCache sourceRC, List<RebarCache> RCs)
        {
            if (sourceRC.IsSimple)
            {
                Line line1 = sourceRC.CenterLineSets.First().First() as Line;
                XYZ planeDir;
                if (sourceRC.Rule == RebarLayoutRule.Single) planeDir = sourceRC.Normal;
                else planeDir = sourceRC.PrimaryData.Dir;
                Plane plane = Plane.CreateByNormalAndOrigin(planeDir, line1.Origin);

                foreach (RebarCache rc in RCs)
                {
                    if (rc.IsSimple && rc.Rebar.Id != sourceRC.Rebar.Id)
                    {
                        Line line2 = rc.CenterLineSets.First().First() as Line;
                        plane.Project(line2.Origin, out _, out double dst);
                        if (dst == 0) return rc;
                    }
                }
            }
            return null;
        }
        private static void SetRebarParameters(Rebar rebar)
        {
            rebar.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).Set(RevitWorksets.RC_WallsAndColumns_Reinf);
            rebar.get_Parameter(BuiltInParameter.NUMBER_PARTITION_PARAM).Set(reinfPartName_DetailReinf);
        }
    }
    public static class SlabReinforcement
    {

    }
    public static class StairsReinforcement
    {

    }
    public static class WallReinforcement
    {
        public static void CreateVerticalLong()
        {

        }
        public static void CreateVerticalShort()
        {

        }
        public static void CreateVerticalStirrups()
        {

        }
        public static void CreateHorizontalLong()
        {

        }
        public static void CreateHorizontalShort()
        {

        }
        public static void CreateHorizontalStirrups()
        {

        }
        public static void CreateStuds()
        {

        }
    }
    #endregion

    #region Assistants
    public static class RebarBarTypeAssistant
    {
        private static readonly List<BuiltInParameter> builtInParameterNames = new List<BuiltInParameter>
            {
                BuiltInParameter.MATERIAL_ID_PARAM,
                BuiltInParameter.REBAR_BAR_DIAMETER,
                BuiltInParameter.REBAR_BAR_STIRRUP_BEND_DIAMETER,
                BuiltInParameter.REBAR_BAR_STYLE,
                BuiltInParameter.REBAR_STANDARD_BEND_DIAMETER,
                BuiltInParameter.REBAR_STANDARD_HOOK_BEND_DIAMETER,
                BuiltInParameter.SYMBOL_NAME_PARAM,
                BuiltInParameter.REBAR_BAR_DEFORMATION_TYPE,
#if R2024 || R2025
                BuiltInParameter.REBAR_MODEL_BAR_DIAMETER
#else
                BuiltInParameter.REBAR_BAR_DIAMETER
#endif
        };
        private static readonly List<string> userParameterNames = new List<string>
            {
                "1П_Размер_В погонных метрах",
                "1П_Арм_Класс",
                "1П_Обозначение",
                "1П_Наименование",
                "1П_Арм_Семейство",
            };

        public static RebarBarType GetOrCreateRebarBarType(Document doc, double d1, double d2, string rClass, bool inRM)
        {
            FilteredElementCollector allBarTypes = new FilteredElementCollector(doc).OfClass(typeof(RebarBarType));
            foreach (RebarBarType barType in allBarTypes.Cast<RebarBarType>())
            {
                string currentName = barType.get_Parameter(builtInParameterNames[6]).AsString();
                double currentD = Math.Round(barType.get_Parameter(builtInParameterNames[1]).AsDouble() * 304.8);
                double currentDBend = Math.Round(barType.get_Parameter(builtInParameterNames[2]).AsDouble() * 304.8);
                bool currentInRM = false;
                if (barType.GetParameters(userParameterNames[0]).Count > 0
                    && barType.GetParameters(userParameterNames[0])[0].HasValue
                    && barType.GetParameters(userParameterNames[0])[0].AsInteger() == 1)
                    currentInRM = true;
                bool bendCondition = true;
                if (d2 > 0) bendCondition = currentDBend == Math.Round(d2 * 304.8);
                if (currentName.Contains(rClass)
                    && currentD == Math.Round(d1 * 304.8)
                    && currentInRM == inRM
                    && int.TryParse(currentName.Split('_').Last(), out _)
                    && bendCondition)
                    return barType;
            }
            RebarBarType newBarType = null;
            string suffix = string.Empty;
            using (Transaction tx = new Transaction(doc))
            {
                tx.Start("Создание нового типа арматурного стержня");
                newBarType = RebarBarType.Create(doc);
                if (d2 > 0) suffix += "_Загиб D" + ((int)Math.Round(d2 * 304.8)).ToString();
                if (inRM) suffix += "_ПМ";
                newBarType.Name = ((int)Math.Round(d1 * 304.8)).ToString() + '-' + rClass + suffix;
                SetRebarBarTypeParameters(doc, newBarType, d1, d2, rClass, inRM);
                tx.Commit();
            }
            return newBarType;
        }
        private static void SetRebarBarTypeParameters(Document doc, RebarBarType barType, double d1, double d2, string rClass, bool inRM)
        {
            List<string> values = new List<string>()
                {
                    (inRM ? 1 : 0).ToString(),
                    rClass.Split('А').Last().Split('С').First(),
                    "ГОСТ 34028-2016",
                    rClass,
                    "0",
                };
            for (int i = 0; i < values.Count; i++)
            {
                if (barType.GetParameters(userParameterNames[i]).Count > 0)
                    barType.GetParameters(userParameterNames[i])[0].SetValueString(values[i]);
            }

            if (rClass == "А240") barType.get_Parameter(builtInParameterNames[7]).Set(1);
            else barType.get_Parameter(builtInParameterNames[7]).Set(0);

            barType.get_Parameter(builtInParameterNames[1]).Set(d1);
            barType.get_Parameter(builtInParameterNames[8]).Set(d1);

            double db;
            if (d2 > 0) db = d2;
            else db = ReinforcementTools.ComputeBendDiameter(d1, rClass);
            barType.get_Parameter(builtInParameterNames[2]).Set(db);
            barType.get_Parameter(builtInParameterNames[4]).Set(db);
            barType.get_Parameter(builtInParameterNames[5]).Set(db);

            FilteredElementCollector col = new FilteredElementCollector(doc).OfClass(typeof(Material));
            ElementId materialId = (from material in col
                                    where material.Name.StartsWith("Арматура D")
                                    && int.Parse(material.Name.Split('D').Last()) == (int)Math.Round(d1 * 304.8)
                                    select material.Id).First();
            if (materialId != null) barType.get_Parameter(builtInParameterNames[0]).Set(materialId);

            ElementId subCatId = (from Category subCat in Category.GetCategory(doc, BuiltInCategory.OST_Rebar).SubCategories
                                  where subCat.Name == "D" + ((int)Math.Round(d1 * 304.8)).ToString()
                                  select subCat.Id).First();
            if (subCatId != null) barType.get_Parameter(builtInParameterNames[3]).Set(subCatId);
        }
    }
    public static class RebarContainerAssistant
    {
        private static readonly Dictionary<string, string> containerNames = new Dictionary<string, string>
        {
            {"Несущие колонны", "Колонна"},
            {"Стены", "Диафрагма"},
            {"Каркас несущий", "Армирование балок"},
            {"Перекрытия", "Армирование плит"}
        };

        private static bool RebarsOnly;

        public static List<ElementId> Assemble(Document doc, List<ElementId> elemIds, bool rebarsOnly)
        {
            RebarsOnly = rebarsOnly;
            List<RebarCache> rcs = ExtractRCs(doc, elemIds);

#if R2024 || R2025
            List<int> parentIdIntegerValues = (from rc in rcs
                                               select (int)rc.ParentId.Value).Distinct().ToList();
#else
            List<int> parentIdIntegerValues = (from rc in rcs
                                               select rc.ParentId.IntegerValue).Distinct().ToList();

#endif
            List<List<RebarCache>> rcSets = new List<List<RebarCache>>();
            foreach (int idInt in parentIdIntegerValues)
            {
#if R2024 || R2025
                List<RebarCache> rcSet = (from rc in rcs
                                          where (int)rc.ParentId.Value == idInt
                                          select rc).ToList();
#else
                List<RebarCache> rcSet = (from rc in rcs
                                          where rc.ParentId.IntegerValue == idInt
                                          select rc).ToList();
#endif
                rcSets.Add(rcSet);
            }

            List<RebarContainer> rebarContainers = new List<RebarContainer>();

            foreach (List<RebarCache> rcSet in rcSets)
            {
                RebarContainerType containerType = GetType(rcSet);
                RebarContainer container = RebarContainer.Create(doc, rcSet[0].Host, containerType.Id);
                rebarContainers.Add(container);
            }

            for (int i = 0; i < rebarContainers.Count; i++)
            {
                RebarContainer container = rebarContainers[i];
                List<RebarCache> filteredRCs = rcSets[i];
                //SetRebarContainerEntity(container, filteredRCs);
                for (int j = 0; j < filteredRCs.Count; j++)
                {
                    RebarCache rc = filteredRCs[j];
                    if (!rc.Partition.Contains("Фрагмент"))
                    {
                        if (rc.HasMovedBar()) AppendDividedRCIs(j, rc, container);
                        else if (rc.Rebar.DistributionType == DistributionType.VaryingLength) AppendDividedVaryingLengthRebar(rc, container);
                        else container.AppendItemFromRebar(rc.Rebar);
                    }
                    else { rcs.Remove(rc); };
                }
                doc.Regenerate();
                container.SetUnobscuredInView(doc.ActiveView, true);
                RebarContainerCache rcc = new RebarContainerCache(container);
                SetMark(rcc, filteredRCs[0]);
                SetParameters(rcc);
            }

            if (ReinfSettings.Default.container_KeepSourceRebars == false)
            {
                List<ElementId> ids = new List<ElementId>();
                foreach (RebarCache rc in rcs) { ids.Add(rc.Rebar.Id); };
                doc.Delete(ids);
            }

            List<ElementId> rebarContainerIds = (from container in rebarContainers select container.Id).ToList();
            return rebarContainerIds;
        }
        public static List<ElementId> Disassemble(Document doc, List<ElementId> elemIds, bool saveContainer)
        {
            List<RebarContainerCache> RCCs = ExtractRCCs(doc, elemIds);
            List<ElementId> extractedRebarIds = new List<ElementId>();

            foreach (RebarContainerCache rcc in RCCs)
            {
                /*Schema schema = (from guid in rcc.Elem.GetEntitySchemaGuids()
                                   where guid.ToString() == RevitSchemas.RebarData_Guid.ToLower()
                                   select Schema.Lookup(guid)).FirstOrDefault();
                IList<string> partitions = new List<string>();
                if (schema != null)
                {
                    Entity entity = rcc.Elem.GetEntity(schema);
                    partitions = entity.Get<IList<string>>("Partitions");
                }*/

                for (int i = 0; i < rcc.RCICs.Count; i++)
                {
                    RebarCache rcic = rcc.RCICs[i];
                    Rebar rebar = Rebar.CreateFromCurvesAndShape(doc, rcic.Shape, rcic.PrimaryData.BarType,
                        rcic.HookTypes[0], rcic.HookTypes[1], rcc.Host, rcic.Normal,
                        rcic.PrimaryData.CenterLines, rcic.HookOrients[0], rcic.HookOrients[1]) ?? Rebar.CreateFromCurves(doc, rcic.Style, rcic.PrimaryData.BarType,
                        rcic.HookTypes[0], rcic.HookTypes[1], rcc.Host, rcic.Normal,
                        rcic.PrimaryData.CenterLines, rcic.HookOrients[0], rcic.HookOrients[1], true, true);
                    if (!(rebar == null))
                    {
                        rcic.MatchLayoutRuleFromRCI(rebar);
                        rebar.get_Parameter(BuiltInParameter.PHASE_CREATED).Set(rcc.PhaseId);
                        //if (partitions.Count > 0) rebar.get_Parameter(BuiltInParameter.NUMBER_PARTITION_PARAM).Set(partitions[i]);
                        if (doc.ActiveView != null) rebar.SetUnobscuredInView(doc.ActiveView, true);
                        rebar.get_Parameter(new Guid(p_Identity_Zone)).Set(rcc.Zone);
                    }
                    extractedRebarIds.Add(rebar.Id);
                }
                if (!saveContainer) doc.Delete(rcc.Elem.Id);
            }
            return extractedRebarIds;
        }

        public static ElementId RebarContainerToAssembly(Document doc, ElementId elemId, bool newHost, bool saveContainer, out string failureMessage)
        {
            Element elem = doc.GetElement(elemId);
            if (!(elem is RebarContainer))
            {
                failureMessage = "Элемент не является арматурным контейнером";
                return null;
            }

            RebarContainerCache rcc = new RebarContainerCache(elem as RebarContainer);
            Element host = rcc.Host;
            if (newHost)
            {
                host = rcc.CreateHost(doc, rcc.Host.Category, rcc.Mark, rcc.Origin);
                ReinforcementTransfer.SetCopyHostParameters(host as DirectShape, rcc.Host);
            }

            RebarHostCache rHC = new RebarHostCache(host);

            if (rHC.HostMark == null)
            {
                failureMessage = "Арматурный контейнер не промаркирован (не заполнен встроенный параметр 'Марка'";
                return null;
            }

            if (rHC.HostMark.Split('.').Count() == 3)
            {
                rHC.HostMark = rHC.HostMark.Split('.').First() + "." + rHC.HostMark.Split('.').Last();
                rHC.Elem.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set(rHC.HostMark);
            }

            if (AssemblyTools.ExistAssemblyTypeNames == null) AssemblyTools.UpdateExistAssemblyTypeList(doc);
            string atName = rHC.SheetSetNames.Split(';').Last() + "_" + rHC.HostMark;

            if (AssemblyTools.ExistAssemblyTypeNames.Contains(atName))
            {
                failureMessage = "Сборка с таким именем (" + atName + ") уже существует";
                return null;
            }

            AssemblyTools.ExistAssemblyTypeNames.Add(atName);
            ElementId aiCatId = Category.GetCategory(doc, BuiltInCategory.OST_Rebar).Id;

            List<ElementId> memberIds = new List<ElementId>();
            if (newHost)
            {
                RebarCoverAssistant.SetRebarCoversToHost(rHC.Elem, doc, 0);
                memberIds.Add(host.Id);
            }
            List<ElementId> containerIds = new List<ElementId> { rcc.Elem.Id };
            List<ElementId> rebarIds = Disassemble(doc, containerIds, true);
            foreach (ElementId id in rebarIds)
            {
                Rebar rebar = doc.GetElement(id) as Rebar;
                rebar.SetHostId(doc, host.Id);
            }
            memberIds.AddRange(rebarIds);

            doc.Regenerate();
            AssemblyInstance ai = AssemblyInstance.Create(doc, memberIds, aiCatId);
            doc.Regenerate();

            AssemblyTools.SetAIParameters(ai);
            failureMessage = null;

            if (!saveContainer) doc.Delete(elemId);

            return ai.Id;
        }


        /*public static void UpdateRCHost(RebarContainerCache rcp, List<ElementId> allConcreteIds)
        {
            Document doc = rcp.Elem.Document;
            Element newHost = null;
            ElementFilter filter = new BoundingBoxContainsPointFilter(rcp.Center);
            List<Element> concretes = (List<Element>)new FilteredElementCollector(doc, allConcreteIds).WherePasses(filter).ToElements();
            List<Curve> lines = new List<Curve>();
            foreach (RebarContainerItemCache rci in rcp.RPs) { lines.AddRange(rci.Lines); };
            foreach (Element elem in concretes)
            {
                Solid solid = GeometryTools.GetSolid(elem);
                foreach (Curve line in lines)
                {
                    List<Curve> cutLines = solid.IntersectWithCurve(line, null).ToList();
                    if (cutLines.Count > 0)
                    {
                        newHost = elem;
                        rcp.Elem.SetHostId(doc, newHost.Id);
                        rcp.Host = newHost;
                        break;
                    }
                }
                if (newHost != null) break;
            }
            SetContainerParameters(rcp);
        }
        public static List<ElementId> UpdateRCHost2(Document doc, RebarContainerCache rcp, List<ElementId> allConcreteIds)
        {
            ElementId oldHostId = rcp.Host.Id;
            List<ElementId> hostIds = new List<ElementId> { oldHostId, oldHostId };
            List<Curve> lines = new List<Curve>();
            foreach (RebarContainerItemCache rp in rcp.RPs) lines.AddRange(rp.Lines);

            ElementFilter filter = new BoundingBoxContainsPointFilter(rcp.Center);
            List<ElementId> filteredConcreteIds = new FilteredElementCollector(doc, allConcreteIds).WherePasses(filter).ToElementIds().ToList();

            foreach (ElementId id in filteredConcreteIds)
            {
                GeometryTools.GetModifiedGeometry(doc, id);
                Element elem = doc.GetElement(id);
                Solid solid = GeometryTools.GetSolid(elem);
                foreach (Curve line in lines)
                {
                    List<Curve> cutLines = solid.IntersectWithCurve(line, null).ToList();
                    if (cutLines.Count > 0)
                    {
                        rcp.Elem.SetHostId(doc, id);
                        rcp.Host = elem;
                        hostIds[1] = id;
                    }
                }
            }
            return hostIds;
        }*/

        public static void SetNewHost(Document doc, ElementId newHostId, List<ElementId> containerIds)
        {
            foreach (ElementId containerId in containerIds)
            {
                RebarContainer container = doc.GetElement(containerId) as RebarContainer;
                ElementId oldHostId = container.GetHostId();

                /*if (oldHostId != newHostId)
                {
                    container.SetHostId(doc, newHostId);
                    if (containerIds.Count == 1)
                    {
                        FailureMessage fm = new FailureMessage(App.UserNotificationIds[NotificationName.RCChangingHost]);
                        fm.SetFailingElement(container.Id);
                        fm.SetAdditionalElements(new List<ElementId> { oldHostId, newHostId });
                        doc.PostFailure(fm);
                    }
                }*/

                RebarContainerCache rcc = new RebarContainerCache(container);
                SetParameters(rcc);
            }

        }
        public static void SetParameters(RebarContainerCache rcc)
        {
            rcc.Elem.PresentItemsAsSubelements = true;

            RebarContainerParameterManager overrideMan = rcc.Elem.GetParametersManager();
            overrideMan.ClearOverrides();
            ElementId partParId = rcc.Elem.get_Parameter(BuiltInParameter.NUMBER_PARTITION_PARAM).Id;
            overrideMan.AddOverride(partParId, ReinfSettings.Default.container_PartitionName);

            ElementId phaseId = rcc.Host.get_Parameter(BuiltInParameter.PHASE_CREATED).AsElementId();
            if (!rcc.Elem.get_Parameter(BuiltInParameter.PHASE_CREATED).IsReadOnly) rcc.Elem.get_Parameter(BuiltInParameter.PHASE_CREATED).Set(phaseId);

            List<string> userParameterNames = new List<string>()
            {
                "1П_Марка конструкции",
                "1П_Количество",
                "1П_Масса",
                "1П_Зона",
                "1Пп_Наименование контейнера"
            };

            IList<Parameter> parameters;

            if (rcc.Host.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).HasValue)
            {
                string hostMark = rcc.Host.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).AsString();
                parameters = rcc.Elem.GetParameters(userParameterNames[0]);
                if (parameters.Count > 0 && !parameters[0].IsReadOnly) parameters[0].Set(hostMark);
            }

            double n = rcc.GetAmount();
            parameters = rcc.Elem.GetParameters(userParameterNames[1]);
            if (parameters.Count > 0 && !parameters[0].IsReadOnly) parameters[0].Set(n);

            double mass = rcc.CalculateMass();
            parameters = rcc.Elem.GetParameters(userParameterNames[2]);
            if (parameters.Count > 0 && !parameters[0].IsReadOnly) parameters[0].Set(mass);

            if (rcc.Elem.GetParameters(userParameterNames[3]).Count > 0)
            {
                string zone = rcc.Host.GetParameters(userParameterNames[3])[0].AsString();
                parameters = rcc.Elem.GetParameters(userParameterNames[3]);
                if (parameters.Count > 0 && !parameters[0].IsReadOnly) parameters[0].Set(zone);
            }

            parameters = rcc.Elem.GetParameters(userParameterNames[4]);
            if (parameters.Count > 0 && !parameters[0].IsReadOnly)
                if (RebarsOnly && !string.IsNullOrEmpty(ReinfSettings.Default.container_Name)) parameters[0].Set(ReinfSettings.Default.container_Name);
                else parameters[0].Set(rcc.ElemTypeName);
        }
        public static void SetMark(RebarContainerCache rcc, RebarCache rc)
        {
            Document doc = rc.Rebar.Document;
            Element parent = doc.GetElement(rc.ParentId);
            if (parent is AssemblyInstance)
            {
                rcc.ATMark = rc.ATMark;
                rcc.Elem.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set(rc.ATMark);
                rcc.Elem.get_Parameter(BuiltInParameter.REBAR_ELEM_SCHEDULE_MARK).Set(rc.ATMark);
            }
            else if (RebarsOnly)
            {
                rcc.Elem.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set(ReinfSettings.Default.container_Mark);
                rcc.Elem.get_Parameter(BuiltInParameter.REBAR_ELEM_SCHEDULE_MARK).Set(ReinfSettings.Default.container_Mark);
            }
        }

        private static void AppendDividedRCIs(int j, RebarCache rc, RebarContainer container)
        {
            //Entity entity = SchemaCreator.GetEntityBySchemaGuid(container, new Guid(RevitSchemas.RebarData_Guid));
            //IList<string> partitions = entity.Get<IList<string>>("Partitions");
            //partitions.RemoveAt(j);
            List<RebarCache.LineSetData> lineSet = rc.GetLineSetsData();
            for (int k = 0; k < lineSet.Count; k++)
            {
                RebarCache.LineSetData data = lineSet[k];
                RebarContainerItem item = container.AppendItemFromCurvesAndShape(rc.Shape, rc.PrimaryData.BarType, rc.HookTypes[0], rc.HookTypes[1], rc.Normal, data.Curves, rc.HookOrients[0], rc.HookOrients[1]);
                rc.MatchLayoutRuleFromRebar(item, data.N);
                //partitions.Insert(j + k, rc.Partition);
            }
            //entity.Set("Partitions", partitions);
            //container.SetEntity(entity);
        }

        private static void AppendDividedVaryingLengthRebar(RebarCache rc, RebarContainer container)
        {
            List<RebarCache.LineSetData> lineSet = rc.GetLineSetsData();
        }

        private static bool IsInRunningMeters(List<RebarCache> rcs)
        {
            foreach (RebarCache rc in rcs) { if (rc.PrimaryData.InRunningMeters) return true; };
            return false;
        }
        private static string GetTypeName(RebarCache rc)
        {
            if (!RebarsOnly)
            {
                Document doc = rc.Rebar.Document;
                Element parent = doc.GetElement(rc.ParentId);
                if (parent is AssemblyInstance)
                {
                    AssemblyType at = doc.GetElement(parent.GetTypeId()) as AssemblyType;
                    bool condition1 = at.GetParameters("1П_Наименование").Count() > 0;
                    bool condition2 = at.GetParameters("1П_Наименование")[0].HasValue;
                    bool condition3 = at.GetParameters("1П_Наименование")[0].AsString() != "";
                    if (condition1 & condition2 & condition3) { return at.GetParameters("1П_Наименование")[0].AsString(); }
                    else return "Каркас";
                }
                else if (containerNames.ContainsKey(parent.Category.Name)) { return containerNames[parent.Category.Name]; }
                else return "Контейнер";
            }
            else return ReinfSettings.Default.container_TypeName;
        }
        private static RebarContainerType GetType(List<RebarCache> rcs)
        {
            Document doc = rcs[0].Rebar.Document;
            bool isRCInMeters = IsInRunningMeters(rcs);
            string suffix = "";
            int n = 0;
            if (isRCInMeters) { suffix = "_ПМ"; n = 1; }
            string containerTypeName = GetTypeName(rcs[0]) + suffix;
            ElementId containerTypeId = RebarContainerType.GetOrCreateRebarContainerType(doc, containerTypeName);
            RebarContainerType containerType = doc.GetElement(containerTypeId) as RebarContainerType;
            if (containerType.GetParameters("1П_Размер_В погонных метрах").Count() > 0) containerType.GetParameters("1П_Размер_В погонных метрах")[0].Set(n);
            return containerType;
        }
        /*private static void SetRebarContainerEntity(RebarContainer container, List<RebarCache> rcs)
        {
            Entity entity;
            try { entity = new Entity(new Guid(RevitSchemas.RebarData_Guid)); }
            catch 
            {
                Schema schema = SchemaCreator.CreateRebarSchema();
                entity = new Entity(schema);
            }
            Field field = entity.Schema.GetField("Partitions");
            IList<string> partitions = (from rc in rcs select rc.Partition).ToList();
            entity.Set(field, partitions);
            container.SetEntity(entity);
        }*/
    }
    public static class RebarCoverAssistant
    {
        private static readonly List<BuiltInParameter> parameterNames = new List<BuiltInParameter>()
            {
                BuiltInParameter.CLEAR_COVER,
                BuiltInParameter.CLEAR_COVER_BOTTOM,
                BuiltInParameter.CLEAR_COVER_TOP,
                BuiltInParameter.CLEAR_COVER_OTHER,
                BuiltInParameter.CLEAR_COVER_INTERIOR,
                BuiltInParameter.CLEAR_COVER_EXTERIOR
            };

        public static ElementId GetOrCreateRebarCoverIdByDistance(Document doc, double dst)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(RebarCoverType));
            foreach (RebarCoverType cover in collector.Cast<RebarCoverType>())
            {
                if (Math.Round(cover.CoverDistance * 304.8) == dst) return cover.Id;
            }
            RebarCoverType newCover = null;
            using (Transaction tx = new Transaction(doc))
            {
                tx.Start("Создание нового типа защитного слоя");
                newCover = RebarCoverType.Create(doc, ((int)Math.Round(dst)).ToString(), dst / 304.8);
                tx.Commit();
            }
            return newCover.Id;
        }
        public static List<ElementId> GetHostRebarCoverIds(Element elem)
        {
            List<ElementId> coverIds = new List<ElementId>();
            foreach (BuiltInParameter parameterName in parameterNames)
            {
                Parameter coverParameter = elem.get_Parameter(parameterName);
                if (coverParameter != null && !coverParameter.IsReadOnly) coverIds.Add(coverParameter.AsElementId());
                else coverIds.Add(null);
            }
            return coverIds;
        }
        public static void SetRebarCoversToHost(Element elem, List<ElementId> coverIds)
        {
            for (int i = 0; i < parameterNames.Count; i++)
            {
                Parameter coverParameter = elem.get_Parameter(parameterNames[i]);
                if (coverParameter != null && !coverParameter.IsReadOnly && coverIds[i] != null) coverParameter.Set(coverIds[i]);
            }
        }
        public static void SetRebarCoversToHost(Element elem, Document doc, List<double> dsts)
        {
            for (int i = 0; i < parameterNames.Count; i++)
            {
                Parameter coverParameter = elem.get_Parameter(parameterNames[i]);
                if (coverParameter != null && !coverParameter.IsReadOnly)
                {
                    ElementId coverId = GetOrCreateRebarCoverIdByDistance(doc, dsts[i]);
                    coverParameter.Set(coverId);
                }
            }
        }
        public static void SetRebarCoversToHost(Element elem, Document doc, double dst)
        {
            for (int i = 0; i < parameterNames.Count; i++)
            {
                Parameter coverParameter = elem.get_Parameter(parameterNames[i]);
                if (coverParameter != null && !coverParameter.IsReadOnly)
                {
                    ElementId coverId = GetOrCreateRebarCoverIdByDistance(doc, dst);
                    coverParameter.Set(coverId);
                }
            }
        }
        public static void RebarCoversToZero(Element elem)
        {
            if (RebarHostData.IsValidHost(elem))
            {
                Document doc = elem.Document;
                RebarHostData hostData = RebarHostData.GetRebarHostData(elem);
                RebarCoverType rebarCoverType = doc.GetElement(GetOrCreateRebarCoverIdByDistance(doc, 0)) as RebarCoverType;
                hostData.SetCommonCoverType(rebarCoverType);
            }
        }

    }
#endregion

    public static class ReinforcementTransfer
    {
        private static Document doc;
        private static Dictionary<Type, List<ElementId>> sourceRebarHostMembers;
        private static Dictionary<Type, List<ElementId>> targetRebarHostMembers;
        private static Dictionary<Type, int> sourceWorksets;
        private static List<ElementId> sourceCoverIds;
        private static RebarHostCache sourceRHC;
        private static RebarHostCache targetRHC;
        private static List<RebarHostCache> tempRHCs;
        private static List<double> tempFloorHostAngleData;
        private static CopyPasteOptions cpo;
        private static GeometryTools.Translation movement;

        public static void CopyFromHostToHosts(Element elem, List<Element> targetHosts)
        {
            // Инициализация
            sourceRHC = GetHostCache(elem);
            doc = sourceRHC.Elem.Document;
            sourceRebarHostMembers = GetRebarHostMembers(sourceRHC.Elem);
            GetSourceWorksets();
            sourceCoverIds = RebarCoverAssistant.GetHostRebarCoverIds(sourceRHC.Elem);
            cpo = new CopyPasteOptions();
            cpo.SetDuplicateTypeNamesHandler(new DTNHadler());

            foreach (Element targetHost in targetHosts)
            {
                targetRHC = GetHostCache(targetHost);

                // Сопоставление защитных слоёв исходного хоста и целевого хоста
                if (sourceRHC.Elem.GetType() == targetHost.GetType()) RebarCoverAssistant.SetRebarCoversToHost(targetHost, sourceCoverIds);

                // Получение данных по перемещению (вектор и углы поворота)
                movement = new GeometryTools.Translation(sourceRHC.Elem, targetHost);

                // Создание временного хоста 1 поверх исходного хоста
                tempRHCs = new List<RebarHostCache>();
                CreateTempHost1AsFloor();

                //tempHost = doc.GetElement(ElementTransformUtils.CopyElements(doc, new List<ElementId> { sourceHost.Id }, doc, movement.AsTransform(), cpo).ToList().FirstOrDefault());

                if (tempRHCs.First().Elem != null)
                {
                    // Временный рехост арматуры, контейнеров и сборок из арматуры на временный хост 1
                    if (ReinfSettings.Default.reinf_Tranfer_Rebars) SetRebarsToHost(sourceRebarHostMembers[typeof(Rebar)], tempRHCs.First(), false);
                    if (ReinfSettings.Default.reinf_Tranfer_RebarContainers) SetRebarsToHost(sourceRebarHostMembers[typeof(RebarContainer)], tempRHCs.First(), false);
                    if (ReinfSettings.Default.reinf_Tranfer_AIs) SetAIsToHost(sourceRebarHostMembers[typeof(AssemblyInstance)], tempRHCs.First(), false);

                    // Копирование временного хоста 2 вместе с арматурой (получение временного хоста 2 поверх целевого хоста)
                    ElementId tempHost2Id = ElementTransformUtils.CopyElement(doc, tempRHCs.First().Elem.Id, movement.AsVec()).ToList().First();
                    tempRHCs.Add(new RebarHostCache(doc.GetElement(tempHost2Id)));

                    // Вращение временного хоста 2 
                    //PerformRotation(tempRHCs.Last().Elem);

                    // Перенос арматуры с временного хоста 2 на целевой
                    targetRebarHostMembers = GetRebarHostMembers(tempRHCs.Last().Elem);

                    //if (StructureElementFilters.Columns.PassesFilter(tempHost))
                    //{
                    //    ElementId tempGroupId = CreateTempGroup(targetRebarHostMembers, null);
                    //    doc.Regenerate();
                    //    ElementTransformUtils.MoveElement(doc, tempGroupId, new XYZ(0, 0, movement.AsVec().Z));
                    //    (doc.GetElement(tempGroupId) as Group).UngroupMembers();
                    //}


                    if (ReinfSettings.Default.reinf_Tranfer_Rebars) SetRebarsToHost(targetRebarHostMembers[typeof(Rebar)], targetRHC, true);
                    if (ReinfSettings.Default.reinf_Tranfer_RebarContainers) SetRebarsToHost(targetRebarHostMembers[typeof(RebarContainer)], targetRHC, true);
                    if (ReinfSettings.Default.reinf_Tranfer_AIs) SetAIsToHost(targetRebarHostMembers[typeof(AssemblyInstance)], targetRHC, true);
                    if (ReinfSettings.Default.reinf_Tranfer_ARs) CopyMembersToTargetHost(typeof(AreaReinforcement));
                    if (ReinfSettings.Default.reinf_Tranfer_CIs && sourceRebarHostMembers.ContainsKey(typeof(FamilyInstance))) CreateNewCIsOnTargetHost();
                    //CopyMembersToTargetHost(typeof(FamilyInstance)); 

                    // Перенос арматуры с временного хоста 1 на исходный
                    if (ReinfSettings.Default.reinf_Tranfer_Rebars) SetRebarsToHost(sourceRebarHostMembers[typeof(Rebar)], sourceRHC, false);
                    if (ReinfSettings.Default.reinf_Tranfer_RebarContainers) SetRebarsToHost(sourceRebarHostMembers[typeof(RebarContainer)], sourceRHC, false);
                    if (ReinfSettings.Default.reinf_Tranfer_AIs) SetAIsToHost(sourceRebarHostMembers[typeof(AssemblyInstance)], sourceRHC, false);

                    // Удаление временного хостов
                    foreach (RebarHostCache tempRHC in tempRHCs)
                        doc.Delete(tempRHC.Elem.Id);
                }
            }
        }
        public static void MoveFromHostToHost(Element elem, Element targetHost)
        {
            doc = targetHost.Document;
            sourceRHC = new RebarHostCache(elem);

            GetSourceWorksets();
            movement = new GeometryTools.Translation(sourceRHC.Elem, targetHost);

            targetRebarHostMembers = GetRebarHostMembers(sourceRHC.Elem);
            targetRHC = new RebarHostCache(targetHost);

            ElementId tempGroupId = CreateTempGroup(targetRebarHostMembers, null);
            ElementTransformUtils.MoveElement(doc, tempGroupId, movement.AsVec());
            SetRebarsToHost(targetRebarHostMembers[typeof(Rebar)], targetRHC, true);
            SetRebarsToHost(targetRebarHostMembers[typeof(RebarContainer)], targetRHC, true);
            SetAIsToHost(targetRebarHostMembers[typeof(AssemblyInstance)], targetRHC, true);
            (doc.GetElement(tempGroupId) as Group).UngroupMembers();
        }
        public static void SetCopyHostParameters(DirectShape copyHost, Element sourceHost)
        {
            if (!sourceHost.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).HasValue)
                copyHost.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set(sourceHost.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).AsString());
            if (sourceHost.get_Parameter(Guid.Parse(p_Identity_Zone)) != null && copyHost.get_Parameter(Guid.Parse(p_Identity_Zone)) != null)
                copyHost.get_Parameter(Guid.Parse(p_Identity_Zone)).Set(sourceHost.get_Parameter(Guid.Parse(p_Identity_Zone)).AsString());
            if (sourceHost.get_Parameter(Guid.Parse(p_Identity_Section)) != null && copyHost.get_Parameter(Guid.Parse(p_Identity_Section)) != null)
                copyHost.get_Parameter(Guid.Parse(p_Identity_Section)).Set(sourceHost.get_Parameter(Guid.Parse(p_Identity_Section)).AsString());
        }
        private static Dictionary<Type, List<ElementId>> GetRebarHostMembers(Element host)
        {
            Dictionary<Type, List<ElementId>> rebarHostMembers = new Dictionary<Type, List<ElementId>>();
            List<ElementId> memberIds;
            if (RebarHostData.IsValidHost(host))
            {
                RebarHostData hostData = RebarHostData.GetRebarHostData(host);
                memberIds = (from rebar in hostData.GetRebarsInHost()
                             where rebar.AssemblyInstanceId == ElementId.InvalidElementId
                             select rebar.Id).ToList();
                rebarHostMembers.Add(typeof(Rebar), memberIds);
                memberIds = (from rebar in hostData.GetRebarsInHost()
                             where rebar.AssemblyInstanceId != ElementId.InvalidElementId
                             select rebar.AssemblyInstanceId).Distinct().ToList();
                rebarHostMembers.Add(typeof(AssemblyInstance), memberIds);
                memberIds = (from ar in hostData.GetAreaReinforcementsInHost()
                             select ar.Id).ToList();
                rebarHostMembers.Add(typeof(AreaReinforcement), memberIds);
                memberIds = (from container in hostData.GetRebarContainersInHost()
                             select container.Id).ToList();
                rebarHostMembers.Add(typeof(RebarContainer), memberIds);
            }
            memberIds = new ConcreteInsertExtractor(doc, host).ToElementIds();
            if (memberIds.Count > 0) rebarHostMembers.Add(typeof(FamilyInstance), memberIds);

            return rebarHostMembers;
        }
        private static ElementId CreateTempGroup(Dictionary<Type, List<ElementId>> rebarHostMembers, Element host)
        {
            List<ElementId> tempGroupMemberIds = new List<ElementId>();
            if (host != null) tempGroupMemberIds.Add(host.Id);
            foreach (KeyValuePair<Type, List<ElementId>> entity in rebarHostMembers)
            {
                if (entity.Key == typeof(AssemblyInstance))
                    foreach (ElementId id in entity.Value)
                        tempGroupMemberIds.AddRange((doc.GetElement(id) as AssemblyInstance).GetMemberIds());
                else tempGroupMemberIds.AddRange(entity.Value);
            }
            Group tempGroup = doc.Create.NewGroup(tempGroupMemberIds);
            return tempGroup.Id;
        }
        private static void GetSourceWorksets()
        {
            int worksetId;
            sourceWorksets = new Dictionary<Type, int>();
            foreach (KeyValuePair<Type, List<ElementId>> entity in sourceRebarHostMembers)
            {
                if (entity.Value.Count > 0)
                {
                    Element elem = doc.GetElement(entity.Value.First());
                    worksetId = elem.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).AsInteger();
                }
                else worksetId = -1;
                sourceWorksets.Add(entity.Key, worksetId);
            };
        }
        private static void SetRebarsToHost(List<ElementId> rebarIds, RebarHostCache hostCache, bool allowSettingHostParameters)
        {
            foreach (ElementId id in rebarIds)
            {
                Element member = doc.GetElement(id);
                switch (member.GetType().Name)
                {
                    case "Rebar": (member as Rebar).SetHostId(doc, hostCache.Elem.Id); break;
                    case "RebarContainer": (member as RebarContainer).SetHostId(doc, hostCache.Elem.Id); break;
                };

                if (allowSettingHostParameters) RebarHostTools.SetHostParameters(member, hostCache, sourceWorksets[member.GetType()]);
            }
        }
        private static void SetAIsToHost(List<ElementId> aiIds, RebarHostCache hostCache, bool allowSettingHostParameters)
        {
            foreach (ElementId id in aiIds)
            {
                AssemblyInstance ai = doc.GetElement(id) as AssemblyInstance;
                foreach (ElementId subId in ai.GetMemberIds())
                {
                    Rebar rebar = doc.GetElement(subId) as Rebar;
                    rebar.SetHostId(doc, hostCache.Elem.Id);
                }
                RebarHostTools.SetHostParameters(ai, hostCache, sourceWorksets[typeof(AssemblyInstance)]);
            }
        }
        /*private static void CopyMembersToTempHost(Type membersType)
        {
            if (sourceRebarHostMembers.ContainsKey(membersType) && sourceRebarHostMembers[membersType].Count > 0)
            {
                List<ElementId> ids = ElementTransformUtils.CopyElements(doc, sourceRebarHostMembers[membersType], new XYZ()).ToList();
                foreach (ElementId id in ids)
                {
                    Element member = doc.GetElement(id);
                    switch (membersType.Name)
                    {
                        case "Rebar": (member as Rebar).SetHostId(doc, tempHost.Id); break;
                        case "RebarContainer": (member as RebarContainer).SetHostId(doc, tempHost.Id); break;
                        case "AssemblyInstance": AssemblyTools.SetAIToHost(member as AssemblyInstance, tempHost); break;
                    }
                }
            }
        }*/
        private static void CopyMembersToTargetHost(Type membersType)
        {
            if (sourceRebarHostMembers.ContainsKey(membersType) && sourceRebarHostMembers[membersType].Count > 0)
            {
                List<ElementId> ids = ElementTransformUtils.CopyElements(doc, sourceRebarHostMembers[membersType], doc, movement.AsTransform(), cpo).ToList();
                foreach (ElementId id in ids)
                {
                    Element member = doc.GetElement(id);
                    PerformRotation(member);
                    RebarHostTools.SetHostParameters(member, targetRHC, sourceWorksets[membersType]);
                }
            }
        }
        private static void CreateNewCIsOnTargetHost()
        {
            List<FamilyInstanceCreationData> fiCreationDatas = new List<FamilyInstanceCreationData>();
            targetRHC.Geom.GetSolidData();
            foreach (ElementId sourceCIId in sourceRebarHostMembers[typeof(FamilyInstance)])
            {
                FamilyInstance fi = doc.GetElement(sourceCIId) as FamilyInstance;
                if (ConcreteInsertExtractor.CheckAndAddConcreteInsert(fi))
                {
                    XYZ loc = (fi.Location as LocationPoint).Point;
                    loc = movement.AsTransform().OfPoint(loc);
                    XYZ dir = fi.GetTransform().BasisX;
                    foreach (Transform rotationTransform in movement.AsRotationTransforms())
                    {
                        loc = rotationTransform.OfPoint(loc);
                        dir = rotationTransform.OfVector(dir);
                    }
                    Face targetFace = (from face in targetRHC.Geom.Faces.All
                                       where face.Project(loc) != null && Math.Round(face.Project(loc).Distance * 304.8) == 0
                                       select face).ToList().FirstOrDefault();
                    if (targetFace != null)
                    {
                        FamilySymbol fs = fi.Symbol;
                        FamilyInstanceCreationData fiCreationData = new FamilyInstanceCreationData(targetFace, loc, dir, fs);
                        fiCreationDatas.Add(fiCreationData);
                    }
                }
            }
            if (fiCreationDatas.Count > 0)
            {
                List<ElementId> ids = doc.Create.NewFamilyInstances2(fiCreationDatas).ToList();
                foreach (ElementId id in ids)
                {
                    Element ci = doc.GetElement(id);
                    RebarHostTools.SetHostParameters(ci, targetRHC, sourceWorksets[typeof(FamilyInstance)]);
                }
            }
        }
        private static void PerformRotation(Element elem)
        {
            ElementTransformUtils.RotateElement(doc, elem.Id, movement.RD.Axis1, movement.RD.Angle1);
            if (elem is Floor && tempFloorHostAngleData != null)
            {
                string degrees = Math.Round(180 / Math.PI * tempFloorHostAngleData.First(), 2).ToString();
                (elem as Floor).get_Parameter(BuiltInParameter.ROOF_SLOPE).SetValueString(degrees);
            }
            else
            {
                ElementTransformUtils.RotateElement(doc, elem.Id, movement.RD.Axis2, movement.RD.Angle2);
                ElementTransformUtils.RotateElement(doc, elem.Id, movement.RD.Axis3, movement.RD.Angle3);
            }
        }
        private static void CreateTempHost1AsFloor()
        {           
            Solid sourceSolid = GeometryTools.GetSolid(sourceRHC.Elem, false);
            XYZ origin = sourceSolid.ComputeCentroid();
            List<XYZ> points = new List<XYZ>
            {
                origin - XYZ.BasisX * 10 - XYZ.BasisY * 10,
                origin - XYZ.BasisX * 10 + XYZ.BasisY * 10,
                origin + XYZ.BasisX * 10 + XYZ.BasisY * 10,
                origin + XYZ.BasisX * 10 - XYZ.BasisY * 10
            };
#if R2023 || R2024 || R2025
            List<CurveLoop> tempHostProfile = new List<CurveLoop> { new CurveLoop() };
            tempHostProfile.First().Append(Line.CreateBound(points[0], points[1]));
            tempHostProfile.First().Append(Line.CreateBound(points[1], points[2]));
            tempHostProfile.First().Append(Line.CreateBound(points[2], points[3]));
            tempHostProfile.First().Append(Line.CreateBound(points[3], points[0]));
            ElementId floorTypeId = Floor.GetDefaultFloorType(doc, false);
            ElementId levelId = Level.GetNearestLevelId(doc, origin.Z);
#else
            CurveArray tempHostProfile = new CurveArray();
            tempHostProfile.Append(Line.CreateBound(points[0], points[1]));
            tempHostProfile.Append(Line.CreateBound(points[1], points[2]));
            tempHostProfile.Append(Line.CreateBound(points[2], points[3]));
            tempHostProfile.Append(Line.CreateBound(points[3], points[0]));
            FloorType floorType = new FilteredElementCollector(doc).OfClass(typeof(FloorType)).FirstElement() as FloorType;
            double min = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().Min(lvl => lvl.Elevation - origin.Z);
            Level level = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().Select(lvl => lvl.Elevation - origin.Z == min) as Level;
#endif

            tempFloorHostAngleData = GeometryTools.SummaryXYAngleData(movement.RD.Angle3, movement.RD.Angle2);
            double tokenX = 1;
            if (movement.RD.Angle3 < 0) tokenX = -1;
            double tokenY = 1;
            if (movement.RD.Angle2 < 0) tokenY = -1;
            Line slopeArrow = Line.CreateBound(origin, origin + XYZ.BasisX * Math.Cos(tempFloorHostAngleData.Last()) * tokenX + XYZ.BasisY * Math.Sin(tempFloorHostAngleData.Last()) * tokenY);
#if R2023 || R2024 || R2025
            Floor tempFloorHost = Floor.Create(doc, tempHostProfile, floorTypeId, levelId, true, slopeArrow, 0);
#else
            Floor tempFloorHost = doc.Create.NewFloor(tempHostProfile, floorType, level, true);
#endif
            doc.Regenerate();

            tempRHCs.Add(new RebarHostCache(tempFloorHost));
        }

        /*private static void CreateTempHostAsFamilyInstance()
        {
            Solid sourceSolid = GeometryTools.GetSolid(sourceHost, false);
            XYZ origin = sourceSolid.ComputeCentroid();
            FamilySymbol tempSym = (from sym in new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>()
                                    where sym.FamilyName.StartsWith("322_Временный хост")
                                    select sym).FirstOrDefault();
            if (tempSym != null) tempHost = doc.Create.NewFamilyInstance(origin, tempSym, StructuralType.NonStructural);
        }*/

        private class DTNHadler : IDuplicateTypeNamesHandler
        {
            public DuplicateTypeAction OnDuplicateTypeNamesFound(DuplicateTypeNamesHandlerArgs args)
            {
                return DuplicateTypeAction.UseDestinationTypes;
            }
        }

        /*public struct SketchData
        {
            public CurveArrArray CurveSets { get; set; }
            public Plane Plane { get; set; }
        }*/
    }

    public static class ReinforcementTools
    {
        private static readonly Dictionary<string, double> RbtValues = new Dictionary<string, double>
        {
            { "B15", 0.75 },
            { "B20", 0.9 },
            { "B25", 1.05 },
            { "B30", 1.15 },
            { "B35", 1.3 },
            { "B40", 1.4 },
            { "B45", 1.5 }
        };
        private static readonly Dictionary<string, double> RsValues = new Dictionary<string, double>
        {
            { "A240", 210 },
            { "A400", 340 },
            { "A500", 435 }
        };
        private static readonly Dictionary<AnchorMode, double> alpha12Values = new Dictionary<AnchorMode, double>
        {
            { AnchorMode.AnchorCompress, 0.75 },
            { AnchorMode.AnchorTense, 1 },
            { AnchorMode.OverlapCompress, 0.9 },
            { AnchorMode.OverlapTense, 1.2 }
        };

        public static double ComputeBendDiameter(double d, string rClass)
        {
            double db;
            if (rClass == "А240") { if (Math.Round(d * 304.8) < 20) db = 2.5 * d; else db = 4 * d; }
            else { if (Math.Round(d * 304.8) < 20) db = 5 * d; else db = 8 * d; };
            return db;
        }

        public static double ComputeAorOVLength(double d, string bClass, string rClass, AnchorMode ancMode)
        {
            double l0an = ComputeBaseAnchorLength(d, bClass, rClass);
            double lan = alpha12Values[ancMode] * l0an;
            List<double> values = new List<double> { 0.3 * l0an, 15 * d, 200 / 304.8, lan };
            double roundedLan = Math.Ceiling(values.Max() * 304.8 / 10) * 10 / 304.8;
            return roundedLan;
        }

        private static double ComputeBaseAnchorLength(double d, string bClass, string rClass)
        {
            double Rbt = RbtValues[bClass];
            double Rs = RsValues[rClass];
            double Rbond = Rbt * 2.5 * 1;
            double As = Math.PI * Math.Pow(d, 2) / 4;
            double us = Math.PI * d;
            double l0an = Rs * As / (Rbond * us);
            return l0an;
        }
    }

}
