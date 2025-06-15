using Autodesk.Revit.DB;
using RevitOSA.Caching.ElementCaching;
using RevitOSA.Caching.GeometryCaching;
using RevitOSA.FunctionalBase.Tools;
using System.Collections.Generic;
using System.Linq;
using Line = Autodesk.Revit.DB.Line;
using Transform = Autodesk.Revit.DB.Transform;
using Autodesk.Revit.DB.Structure;
using System;
using Rebar = Autodesk.Revit.DB.Structure.Rebar;
using RevitOSA.FunctionalBase.Reinforcement;
using RevitOSA.Resources;
using System.Globalization;
using System.Resources;
using Parameter = Autodesk.Revit.DB.Parameter;
using static RevitOSA.Resources.RevitParameters;
using System.Data;
using RevitOSA.CoreResponding;

using AnnSettings = RevitOSA.Properties.Annotations;
using DrawSettings = RevitOSA.Properties.Drawings;
using ScheduleSettings = RevitOSA.Properties.Schedules;
using System.Collections;
using static RevitOSA.Caching.ElementCaching.ScheduleCache;
using System.Windows.Forms;
using Autodesk.Revit.UI;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Input;
using System.Windows.Media.TextFormatting;
using RevitOSA.Caching.ReinforcementCaching;
using RevitOSA.Properties;
using ElementParametersAssistant = RevitOSA.FunctionalBase.Tools.ElementParametersAssistant;
using System.ComponentModel;

namespace RevitOSA.FunctionalBase.Drawings
{
    public enum SheetEnumeratorResponse
    {
        OK,
        FailedGettingOldNumbers,
        FailedSettingNewNumbers
    }

    public static class DrawingDesign
    {
        #region Annotations
        public static void AdjustGridEnds(ViewCache vc)
        {
            if (vc.Collectors == null) vc.UpdateViewCollectors();
            List<GridCache> GCs = (from elem in vc.Collectors.Grids select new GridCache(elem as Grid)).ToList();
            foreach (GridCache gc in GCs)
            {
                gc.UpdateViewGeometrics(vc.View);
                Line line = gc.GetViewGridLine(vc);
                if (line != null) gc.Grid.SetCurveInView(DatumExtentType.ViewSpecific, vc.View, line);
                if (vc.ShouldHideGridBubbles())
                {
                    gc.Grid.HideBubbleInView(DatumEnds.End0, vc.View);
                    gc.Grid.HideBubbleInView(DatumEnds.End1, vc.View);
                }
            }           
        }
        public static void DrawAreaReinforcementBorders(RebarCache rc, ViewCache vc)
        {
            Document doc = rc.Rebar.Document;
            
            bool condition1 = rc.Shape.SimpleLine;
            bool condition2 = !RebarTools.RebarIsOutOfViewPlane(rc, vc);
            bool condition3 = rc.Shape.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_NAME).AsString().Contains("_Ск");
            bool condition4 = rc.Shape.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_NAME).AsString().Contains("_Хм");
            bool condition5 = rc.Shape.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_NAME).AsString().Contains("_СГ");

            if (condition1 && condition2)
            {
                if (AnnSettings.Default.rebarBoundLineStyle_IntId != -1)
                {
                    rc.Rebar.SetPresentationMode(vc.View, RebarPresentationMode.All);
                    doc.Regenerate();
                    List<Line> lines = new List<Line>
                    {
                        rc.CenterLineSets.First().First() as Line,
                        rc.CenterLineSets.Last().First() as Line
                    };
                    for (int i = 0; i < 2; i++) lines.Add(Line.CreateBound(lines[0].GetEndPoint(i), lines[1].GetEndPoint(i)));
                    foreach (Line line in lines)
                    {
                        DetailCurve dLine = doc.Create.NewDetailCurve(vc.View, line);
#if R2023
                        dLine.LineStyle = doc.GetElement(new ElementId(AnnSettings.Default.rebarBoundLineStyle_IntId));
#elif R2024
                        dLine.LineStyle = doc.GetElement(new ElementId((long)AnnSettings.Default.rebarBoundLineStyle_IntId));
#endif
                    }
                    
                }
                else Responder.RaiseNotification(doc, NotificationName.UnableToDrawAreaReinforcementBorders, null, null);
                rc.Rebar.SetPresentationMode(vc.View, RebarPresentationMode.Middle);
            }

            else if (condition3 || condition4 || condition5)
            {
                rc.Rebar.SetPresentationMode(vc.View, RebarPresentationMode.Select);
                for (int i = 0; i < rc.Rebar.Quantity; i++)
                {
                    if (i == 0 || i == rc.Rebar.Quantity - 1 || i == (int)Math.Round(Convert.ToDouble((rc.Rebar.Quantity - 1) / 2)))
                        rc.Rebar.SetBarHiddenStatus(vc.View, i, false);
                    else rc.Rebar.SetBarHiddenStatus(vc.View, i, true);
                }
            }
        }
        public static void DrawViewBorders(ViewCache vc)
        {
            Document doc = vc.View.Document;
#if R2023
            if (doc.GetElement(new ElementId(AnnSettings.Default.cropLineType_IntId)) is FamilySymbol viewBorderAnnotationType)
#elif R2024
            if (doc.GetElement(new ElementId((long)AnnSettings.Default.cropLineType_IntId)) is FamilySymbol viewBorderAnnotationType)
#endif
            {
                List<Element> concrete;
                Solid solid = ViewTools.CreateConcreteViewSolid(vc, out concrete);
                if (solid != null)
                {
                    List<Curve> lines = new List<Curve>
                    {
                        vc.CropBox.Lines.Left,
                        vc.CropBox.Lines.Top,
                        vc.CropBox.Lines.Right.CreateReversed(),
                        vc.CropBox.Lines.Bot.CreateReversed()
                    };
                    CurveLoop cl = ViewTools.CreateCropCurveLoop(lines, vc, AnnSettings.Default.cropLine_a0);
                    doc.Regenerate();
                    Transform transform = Transform.CreateTranslation(-vc.Dirs.Z * vc.CropBox.Dims.H / 2);
                    foreach (Curve skecthLine in cl)
                    {
                        Curve cutline = skecthLine.CreateTransformed(transform);
                        List<Curve> spotlines = solid.IntersectWithCurve(cutline, null).ToList();
                        foreach (Curve spotline in spotlines)
                        {
                            Line cropLine = spotline.CreateTransformed(transform.Inverse) as Line;
                            FamilyInstance viewBorder = doc.Create.NewFamilyInstance(cropLine, viewBorderAnnotationType, vc.View);
                            viewBorder.GetParameters("Глубина")[0].Set(AnnSettings.Default.cropLine_a1 / 304.8);
                            viewBorder.GetParameters("Выступы области")[0].Set(AnnSettings.Default.cropLine_a2 / 304.8);
                        }
                    }
                }
            }
        }

        public class AnnotationCreator
        {
            private protected static Document doc;
            private protected static FamilySymbol annotationType;
            private protected static Element annotation;
            private protected static ViewCache VC;
            private protected static XYZ insertPoint;
            private protected static Line baseLine;
            private protected static Reference reference;

            private protected void GetAnnotationType(string familyName, string symbolName)
            {
                annotationType = (from elem in new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol))
                                  where (elem as FamilySymbol).FamilyName == familyName
                                  && elem.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_NAME).AsString() == symbolName
                                  select elem as FamilySymbol).ToList().First();
            }
        }
        
        public class ReinforcePresintationDesigner
        {
            private static Document _doc;
            private static List<ElementId> _visibleRebarIds;
            private static List<ElementId> _invisibleRebarIds;
            private static ViewCache _vc;
            private static List<RebarCache> _rcs;
            private static List<RebarContainerCache> _rccs;
            private static Solid _viewSolid;
            private static MRAData _mra;

            private class MRAData
            {
                private RebarCache _rc;
                private MultiReferenceAnnotationType _type;
                private MultiReferenceAnnotationOptions _opt;
                private MultiReferenceAnnotation _mra;
                private Dimension _dim;
                private List<Reference> _tagRefs;
                internal IndependentTag Tag;
                internal XYZ TagInsertPoint;

                internal MRAData(int mraTypeIntId, RebarCache rc)
                {
                    _rc = rc;
#if R2023
                    _type = _doc.GetElement(new ElementId(mraTypeIntId)) as MultiReferenceAnnotationType;
#elif R2024
                    Type = doc.GetElement(new ElementId((long)mraTypeIntId)) as MultiReferenceAnnotationType;
#endif
                    _opt = new MultiReferenceAnnotationOptions(_type);
                    _opt.SetElementsToDimension(new List<ElementId> { rc.Rebar.Id });
                    _opt.DimensionLineDirection = rc.PrimaryData.Dir;
                    _opt.DimensionPlaneNormal = _vc.Dirs.Z;
                    int i = GetVisibleBarIndex();
                    Line line = (from curve in rc.CenterLineSets[i]
                                 where curve is Line && !(curve as Line).Direction.IsAlmostEqualTo(_vc.Dirs.Z)
                                 select curve as Line).ToList().First();
                    _opt.DimensionLineOrigin = line.Evaluate(0.5, true);
                    _mra = MultiReferenceAnnotation.Create(_doc, _vc.View.Id, _opt);
                    _dim = _doc.GetElement(_mra.DimensionId) as Dimension;
                    Tag = _doc.GetElement(_mra.TagId) as IndependentTag;
                    TagInsertPoint = _opt.DimensionLineOrigin;
                    _tagRefs = Tag.GetTaggedReferences().ToList();
                    Tag.LeaderEndCondition = LeaderEndCondition.Free;
                    Tag.SetLeaderEnd(_tagRefs.First(), TagInsertPoint);
                }
                private int GetVisibleBarIndex()
                {
                    if (_rc.Rebar.Quantity > 3)
                        for (int i = 1; i < _rc.Rebar.Quantity - 1; i++)
                            if (!_rc.Rebar.IsBarHidden(_vc.View, i)) return i;
                    return 0;
                }
            }

            public static void DesignForRebarContainer(ViewCache vc, RebarContainer container)
            {
                if (_vc == null || _vc.View.Id.IntegerValue != vc.View.Id.IntegerValue)
                    InitializeForView(vc);
                if (_vc.MainElement != null)
                {
                    RebarContainerCache rcc = new RebarContainerCache(container);
                    HideInvisibleRebarContanerItems(rcc);
                    if (rcc.Host.Id.IntegerValue != vc.MainElement.Id.IntegerValue)
                        SetRebarSecondaryGraphics(rcc.Elem);
                }
                else Responder.RaiseNotification(_doc, NotificationName.UnableToDesignRebarNotification, new List<ElementId> { vc.View.Id }, null);
            }
            public static void DesignForRebar(ViewCache vc, Rebar rebar)
            {
                if (_vc == null || _vc.View.Id.IntegerValue != vc.View.Id.IntegerValue)
                    InitializeForView(vc);
                if (_vc.MainElement != null)
                {
                    RebarCache rc = new RebarCache(rebar);

                    if (rc.Host.Id.IntegerValue != _vc.MainElement.Id.IntegerValue) SetRebarSecondaryGraphics(rc.Rebar);
                    else if (RebarIsVisible(rc))
                    {
                        if (rc.Rebar.Quantity > 2) DrawAreaReinforcementBorders(rc, _vc);
                        CreateRebarTags(rc, _vc);
                    }
                    else _vc.View.HideElements(new List<ElementId> { rc.Rebar.Id });
                }
                else Responder.RaiseNotification(_doc, NotificationName.UnableToDesignRebarNotification, new List<ElementId> { vc.View.Id }, null);
            }
            public static void DesignForRebarHost(ViewCache vc, Element host)
            {
                if (_vc == null || _vc.View.Id.IntegerValue != vc.View.Id.IntegerValue)
                    InitializeForView(vc);
                if (_vc.MainElement != null)
                {
                    _rcs = (from rebar in RebarHostData.GetRebarHostData(host).GetRebarsInHost() select new RebarCache(rebar)).ToList();
                    if (_rcs.Count > 0)
                    {
                        DivideVisibleInvisibleRebarIds();
                        if (_invisibleRebarIds.Count > 0) _vc.View.HideElements(_invisibleRebarIds);
                        HideInvisibleRebarContanerItems(null);

                        foreach (RebarCache rc in _rcs.Where(rc => _visibleRebarIds.Contains(rc.Rebar.Id)))
                            if (rc.Host.Id.IntegerValue != _vc.MainElement.Id.IntegerValue) SetRebarSecondaryGraphics(rc.Rebar);
                            else
                            {
                                CreateRebarTags(rc, _vc);
                                if (AnnSettings.Default.rebarBoundLineStyle_IntId != -1 && rc.Rebar.Quantity > 2) DrawAreaReinforcementBorders(rc, _vc);
                            }
                    }

                    List<RebarContainer> containers = RebarHostData.GetRebarHostData(host).GetRebarContainersInHost().ToList();
                    foreach (RebarContainer container in containers) DesignForRebarContainer(vc, container);
                }
                else Responder.RaiseNotification(_doc, NotificationName.UnableToDesignRebarNotification, new List<ElementId> { vc.View.Id }, null);
            }


            public static void DesignForWallMainView(ViewCache vc)
            {
                InitializeForView(vc);
                if (_vc.MainElement != null)
                {
                    DeleteExistLinesAndTags();
                    DisassembleContainersForWallsOrColumns();
                    _rcs = (from elem in _vc.Collectors.Rebars
                            where elem is Rebar
                            select new RebarCache(elem as Rebar)).ToList();
                    if (_rcs.Count > 0)
                    {
                        DivideVisibleInvisibleRebarIds();
                        if (_invisibleRebarIds.Count > 0) _vc.View.HideElements(_invisibleRebarIds);
                        
                        ElementFilter filter = new ElementIdSetFilter(_visibleRebarIds);
                        List<ElementId> mainRebarIds = _vc.MainElement.GetDependentElements(filter).ToList();
                        if (mainRebarIds.Count > 0)
                        {
                            List<RebarCache> mainRCs = (from id in mainRebarIds select new RebarCache(_doc.GetElement(id) as Rebar)).ToList();
                            foreach (RebarCache rc in mainRCs)
                            {
                                if (rc.Rebar.Quantity > 2) DrawAreaReinforcementBorders(rc, _vc);
                                CreateRebarTags(rc, _vc);
                            }
                            foreach (Element elem in _vc.Collectors.Rebars.Excluding(mainRebarIds)
                                    .WherePasses(new ElementClassFilter(typeof(RebarInSystem), true)))
                                SetRebarSecondaryGraphics(elem);
                        }
                    }

                    _rccs = (from elem in _vc.Collectors.Containers
                             where elem is RebarContainer
                             select new RebarContainerCache(elem as RebarContainer)).ToList();
                    if (_rccs.Count > 0)
                    {
                        foreach (RebarContainerCache rcc in _rccs)
                        {
                            HideInvisibleRebarContanerItems(rcc);
                            SetRebarSecondaryGraphics(rcc.Elem);
                        }
                    }
                }
                else Responder.RaiseNotification(_doc, NotificationName.UnableToDesignRebarNotification, new List<ElementId> { vc.View.Id }, null);
            }
            public static void DesignForSlabMainView(ViewCache vc)
            {
                InitializeForView(vc);
                if (_vc.MainElement != null)
                {
                    DeleteExistLinesAndTags();
                    _rcs = (from elem in _vc.Collectors.Rebars
                            where elem is Rebar
                            select new RebarCache(elem as Rebar)).ToList();
                    if (_rcs.Count > 0)
                    {
                        DivideVisibleInvisibleRebarIds();
                        if (_invisibleRebarIds.Count > 0) _vc.View.HideElements(_invisibleRebarIds);

                        ElementFilter filter = new ElementIdSetFilter(_visibleRebarIds);
                        List<ElementId> mainRebarIds = _vc.MainElement.GetDependentElements(filter).ToList();
                        if (mainRebarIds.Count > 0)
                        {
                            List<RebarCache> mainRCs = (from id in mainRebarIds select new RebarCache(_doc.GetElement(id) as Rebar)).ToList();
                            foreach (RebarCache rc in mainRCs)
                            {
                                if (rc.Rebar.Quantity > 2) DrawAreaReinforcementBorders(rc, _vc);
                                CreateRebarTags(rc, _vc);
                            }

                            foreach (Element elem in _vc.Collectors.Rebars.Excluding(mainRebarIds)
                                .WherePasses(new ElementClassFilter(typeof(RebarInSystem), true))
                                .UnionWith(_vc.Collectors.Containers)) SetRebarSecondaryGraphics(elem);
                        }
                    }
                }
                else Responder.RaiseNotification(_doc, NotificationName.UnableToDesignRebarNotification, new List<ElementId> { vc.View.Id }, null);
            }

            public static void CreateRebarTags(RebarCache rc, ViewCache vc)
            {
                bool condition = !rc.Shape.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_NAME).AsString().Contains("_Ш");
                if (condition)
                {
                    if (rc.Rebar.Quantity == 1 && AnnSettings.Default.rebarTagType_Single_IntId != 0) TagsCreator.CreateRebarTag(vc, rc);

                    else if (rc.Rebar.Quantity > 3 && AnnSettings.Default.rebarTagType_Arrows1_IntId != 0)
                    {
                        _mra = new MRAData(AnnSettings.Default.rebarTagType_Arrows1_IntId, rc);
                        _mra.Tag.TagHeadPosition = _mra.TagInsertPoint;
                        _mra.Tag.LeaderEndCondition = LeaderEndCondition.Free;
                    }

                    else if (rc.Rebar.Quantity < 4 && AnnSettings.Default.rebarTagType_Arrows2_IntId != 0)
                    {
                        _mra = new MRAData(AnnSettings.Default.rebarTagType_Arrows2_IntId, rc);
                        _mra.Tag.TagHeadPosition = _mra.TagInsertPoint;
                    }
                }
            }

            private static void InitializeForView(ViewCache vc)
            {
                _vc = vc;
                _doc = _vc.View.Document;
                _visibleRebarIds = new List<ElementId>();
                _invisibleRebarIds = new List<ElementId>();
                _vc.SetMainElementFromView();
                _viewSolid = _vc.CropBox.CreateBoxSolid(_vc.CropBox.Dims.H / 2);
            }
            private static void DisassembleContainersForWallsOrColumns()
            {
                ElementFilter filter = new LogicalOrFilter(StructureElementFilters.Walls, StructureElementFilters.Columns);
                if (filter.PassesFilter(_vc.MainElement))
                {
                    List<ElementId> containerIds = _vc.MainElement.GetDependentElements(RebarFilters.Containers).ToList();
                    if (containerIds.Count > 0)
                    {
                        RebarContainerAssistant.Disassemble(_doc, containerIds, false);
                        _doc.Regenerate();
                        _vc.UpdateViewCollectors();
                    }
                }
            }

            private static bool RebarIsVisible(RebarCache rc)
            {
                List<Curve> centerLines = rc.CenterLineSets.First();
                foreach (Curve line in centerLines)
                    if (_viewSolid.IntersectWithCurve(line, null).Count() > 0)
                        return true;
                return false;
            }
            private static void DivideVisibleInvisibleRebarIds()
            {
                foreach (RebarCache rc in _rcs)
                {
                    if (RebarIsVisible(rc)) _visibleRebarIds.Add(rc.Rebar.Id);
                    else _invisibleRebarIds.Add(rc.Rebar.Id);
                }
            }
            private static void HideInvisibleRebarContanerItems(RebarContainerCache rcc)
            {
                for (int i = 0; i < rcc.RCICs.Count; i++)
                {
                    RebarCache rcic = rcc.RCICs[i];
                    bool hideItem = true;
                    foreach (Curve line in rcic.PrimaryData.CenterLines)
                        if (_viewSolid.IntersectWithCurve(line, null).Count() > 0) { hideItem = false; break; }
                    rcc.Elem.SetItemHiddenStatus(_vc.View, i, hideItem);
                }
            }
            private static void SetRebarSecondaryGraphics(Element elem)
            {
                OverrideGraphicSettings rebOverrides = _vc.View.GetElementOverrides(elem.Id);
                rebOverrides.SetHalftone(true);
                rebOverrides.SetSurfaceForegroundPatternVisible(false);
                rebOverrides.SetSurfaceBackgroundPatternVisible(false);
                rebOverrides.SetCutForegroundPatternVisible(false);
                rebOverrides.SetCutBackgroundPatternVisible(false);
                rebOverrides.SetProjectionLineWeight(2);
                rebOverrides.SetProjectionLinePatternId(new ElementId(AnnSettings.Default.rebarHiddenPattern_IntId));
                _vc.View.SetElementOverrides(elem.Id, rebOverrides);
            }
            
            private static void DeleteExistLinesAndTags()
            {
                ElementFilter filter = new ElementMulticategoryFilter(
                    new List<BuiltInCategory> { BuiltInCategory.OST_Lines, BuiltInCategory.OST_RebarTags, BuiltInCategory.OST_MultiReferenceAnnotations }, false);
                List<ElementId> idsToDelete = new FilteredElementCollector(_doc, _vc.View.Id).WherePasses(filter).ToElementIds().ToList();
                if (idsToDelete.Any()) _doc.Delete(idsToDelete);
            }
        }

        public class TagsCreator : AnnotationCreator
        {
            private static GeometryCache.Directions dirs;
            private static List<XYZ> additionalPoints;

            public static void CreateCITags(ViewCache vc)
            {
                VC = vc;
                doc = vc.View.Document;
#pragma warning disable CS0618 // Тип или член устарел
                annotationType = doc.GetElement(new ElementId(AnnSettings.Default.ciTagType_IntId)) as FamilySymbol;
#pragma warning restore CS0618 // Тип или член устарел

                List<FamilyInstance> CIs = new ExtractingTools.ConcreteInsertExtractor(doc, vc.View.Id).ToElements();
                foreach(FamilyInstance ci in CIs) 
                {
                    GetDirections(ci);
                    GetPoints(ci); 
                    reference = new Reference(ci);
                    annotation = IndependentTag.Create(doc, annotationType.Id, VC.View.Id,
                        reference, false, TagOrientation.Horizontal, insertPoint);
                    (annotation as IndependentTag).HasLeader = true;
                    (annotation as IndependentTag).LeaderEndCondition = LeaderEndCondition.Attached;
                    (annotation as IndependentTag).SetLeaderElbow(reference, additionalPoints[1]);
                }
            }

            public static void CreateCIGroupTags(ViewCache vc)
            {
                VC = vc;
                doc = vc.View.Document;
#pragma warning disable CS0618 // Тип или член устарел
                annotationType = doc.GetElement(new ElementId(AnnSettings.Default.ciGroupTagType_IntId)) as FamilySymbol;
#pragma warning restore CS0618 // Тип или член устарел
                Dictionary<Group, CICache> ciGroupsDict = ExtractingTools.ExtractCIGroupsDict(vc.View);
                foreach(Group ciGroup in ciGroupsDict.Keys)
                {
                    reference = new Reference(ciGroup);

                }

            }

            public static void CreateRebarTag(ViewCache vc, RebarCache rc)
            {
                VC = vc;
                doc = VC.View.Document;
                reference = rc.Rebar.GetSubelements().First().GetReference();
                if (reference != null)
                {
#pragma warning disable CS0618 // Тип или член устарел
                    annotationType = doc.GetElement(new ElementId(AnnSettings.Default.rebarTagType_Single_IntId)) as FamilySymbol;
#pragma warning restore CS0618 // Тип или член устарел
                    Line line = (from curve in rc.CenterLineSets.First()
                                 where curve is Line && !(curve as Line).Direction.IsAlmostEqualTo(VC.Dirs.Z)
                                 select curve as Line).ToList().First();
                    insertPoint = line.Evaluate(0.5, true);
                    annotation = IndependentTag.Create(doc, annotationType.Id, VC.View.Id,
                        reference, false, TagOrientation.Horizontal, insertPoint);
                    (annotation as IndependentTag).HasLeader = true;
                    (annotation as IndependentTag).LeaderEndCondition = LeaderEndCondition.Free;
                    (annotation as IndependentTag).SetLeaderEnd(reference, insertPoint);
                }
            }

            private static void GetDirections(FamilyInstance ci) 
            {
                XYZ ciNormal = ci.GetTransform().BasisZ;
                if (ciNormal.IsAlmostEqualTo(VC.Dirs.Z) || ciNormal.IsAlmostEqualTo(-VC.Dirs.Z))
                    dirs = new GeometryCache.Directions { X = VC.Dirs.Y, Y = VC.Dirs.X, Z = -VC.Dirs.X };
                else
                {
                    dirs = new GeometryCache.Directions { X = ciNormal, Y = ciNormal.CrossProduct(VC.Dirs.Z) };
                    if (ciNormal.IsAlmostEqualTo(VC.Dirs.X) || ciNormal.IsAlmostEqualTo(-VC.Dirs.X)) dirs.Z = -dirs.X;
                    else dirs.Z = -dirs.Y;
                }
            }
            private static void GetPoints(FamilyInstance ci)
            {
                additionalPoints = new List<XYZ> { ci.GetTransform().Origin };
                insertPoint = additionalPoints[0] + (dirs.X * AnnSettings.Default.ciTagOffset_a0 / 304.8) + (dirs.Y * AnnSettings.Default.ciTagOffset_a1 / 304.8);
                additionalPoints.Add(insertPoint + (dirs.Z * AnnSettings.Default.ciTagOffset_a2 / 304.8));
            }

        }
        public class GridBubblesByAnnotationsCreator : AnnotationCreator
        {
            private static List<int> n;
            private static List<DatumEnds> des = new List<DatumEnds> { DatumEnds.End0, DatumEnds.End1 };

            public static void Create(ViewCache vc)
            {
                VC = vc;
                doc = VC.View.Document;
                vc.UpdateViewCollectors();
#pragma warning disable CS0618 // Тип или член устарел
                annotationType = doc.GetElement(new ElementId(AnnSettings.Default.gridAnnBubbleType_IntId)) as FamilySymbol;
#pragma warning restore CS0618 // Тип или член устарел
                if (!(!VC.Dirs.Z.IsAlmostEqualTo(XYZ.BasisZ) && !VC.Dirs.Z.IsAlmostEqualTo(-XYZ.BasisZ)))
                {
                    List<GridCache> GCs = (from elem in VC.Collectors.Grids select new GridCache(elem as Grid)).ToList();
                    CalculateAmountOfGrids(GCs);
                    foreach(GridCache gc in GCs)
                    {
                        if (AllowToSetGridAnnotation(gc))
                        {
                            gc.UpdateViewGeometrics(VC.View);
                            SetGridAnnotationInsteadBubble(gc);
                            SetGridAnnotationParameters(gc);
                        }
                    }
                }
            }

            private static void SetGridAnnotationInsteadBubble(GridCache gc)
            {
                for (int i = 0; i < 2; i++)
                {
                    if (gc.HasBubbles[i])
                    {
                        gc.Grid.HideBubbleInView(des[i], gc.View);
                        XYZ point = gc.Lines[1].GetEndPoint(i);
                        annotation = doc.Create.NewFamilyInstance(point, annotationType, gc.View);
                        doc.Regenerate();
                    }
                }
            }
            private static void SetGridAnnotationParameters(GridCache gc)
            {
                List<XYZ> annDirs = new List<XYZ>
                {
                    (annotation as FamilyInstance).GetTransform().BasisX.Normalize(),
                    (annotation as FamilyInstance).GetTransform().BasisY.Normalize()
                };

                annotation.GetParameters("Ось_Название")[0].Set(gc.Names[0]);

                if (gc.Dirs.X.IsAlmostEqualTo(gc.View.RightDirection) || gc.Dirs.X.IsAlmostEqualTo(-gc.View.RightDirection))
                {
                    annotation.GetParameters("Вертикально")[0].Set(1);
                    doc.Regenerate();
                }

                List<GridCache> nearGPs = ExtractingTools.GetNearestGridCaches(gc);

                for (int i = 0; i < 2; i++)
                {
                    if (nearGPs[i] != null)
                    {
                        if (annotation.GetParameters("Вертикально")[0].AsInteger() == 1)
                        {
                            if (nearGPs[i].RayWhereGridHasBeenCatchedDir.IsAlmostEqualTo(annDirs[1]))
                            {
                                annotation.GetParameters("Стрелка_Сверху")[0].Set(1);
                                annotation.GetParameters("Ось_Название_Сверху")[0].Set(nearGPs[i].Names[0]);
                            }
                            if (nearGPs[i].RayWhereGridHasBeenCatchedDir.IsAlmostEqualTo(-annDirs[1]))
                            {
                                annotation.GetParameters("Стрелка_Снизу")[0].Set(1);
                                annotation.GetParameters("Ось_Название_Снизу")[0].Set(nearGPs[i].Names[0]);
                            }
                        }
                        else
                        {
                            if (nearGPs[i].RayWhereGridHasBeenCatchedDir.IsAlmostEqualTo(annDirs[0]))
                            {
                                annotation.GetParameters("Стрелка_Справа")[0].Set(1);
                                annotation.GetParameters("Ось_Название_Справа")[0].Set(nearGPs[i].Names[0]);
                            }
                            if (nearGPs[i].RayWhereGridHasBeenCatchedDir.IsAlmostEqualTo(-annDirs[0]))
                            {
                                annotation.GetParameters("Стрелка_Слева")[0].Set(1);
                                annotation.GetParameters("Ось_Название_Слева")[0].Set(nearGPs[i].Names[0]);
                            }
                        }
                    }
                }
            }
            private static void CalculateAmountOfGrids(List<GridCache> GCs)
            {
                n = new List<int> { 0, 0, 0 };
                foreach (GridCache gp in GCs)
                {
                    if (gp.Dirs.X.IsAlmostEqualTo(VC.Dirs.X) || gp.Dirs.X.IsAlmostEqualTo(-VC.Dirs.X)) n[0] += 1;
                    else if (gp.Dirs.X.IsAlmostEqualTo(VC.Dirs.Y) || gp.Dirs.X.IsAlmostEqualTo(-VC.Dirs.Y)) n[1] += 1;
                    else n[2] += 1;
                }
            }
            private static bool AllowToSetGridAnnotation(GridCache gc)
            {
                bool condition1 = (gc.Dirs.X.IsAlmostEqualTo(VC.Dirs.X) || gc.Dirs.X.IsAlmostEqualTo(-VC.Dirs.X)) && n[0] == 1;
                bool condition2 = (gc.Dirs.X.IsAlmostEqualTo(VC.Dirs.Y) || gc.Dirs.X.IsAlmostEqualTo(-VC.Dirs.Y)) && n[1] == 1;
                return condition1 || condition2;
            } 
        }
#endregion Annotations

        public static class ViewSectionCreator
        {
            private static Document doc;
            private static BoundingBoxXYZ sectionBox = new BoundingBoxXYZ();
            private static Transform transform;
            private static RebarHostCache mainElemCache;
            private static ElementId viewSectionTypeId;
            private static ElementId templateId;
            private static readonly ElementFilter ciFilter = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)),
                new LogicalOrFilter(new ElementCategoryFilter(BuiltInCategory.OST_Rebar), new ElementCategoryFilter(BuiltInCategory.OST_GenericModel)));
            private static ViewSection view;
            private static string viewName;
            private static ControlOffsets offsets;
            private static ViewCache VC;

            public static ViewCache CreateHorizontal(RebarHostCache elemCache, string vsNumberStr, double zLocation)
            {
                Initialize(elemCache);

                offsets = new ControlOffsets
                {
                    Side = DrawSettings.Default.horizViewSectionOffset_Side / 304.8,
                    Bottom = DrawSettings.Default.horizViewSectionOffset_Bot / 304.8,
                    Front = zLocation / 304.8,
                    Top = DrawSettings.Default.horizViewSectionOffset_Top / 304.8,
                    Rear = DrawSettings.Default.horizViewSectionOffset_Rear / 304.8
                };

                transform.BasisY = -GetViewDirection();
                transform.BasisZ = -XYZ.BasisZ;
                transform.BasisX = transform.BasisY.CrossProduct(transform.BasisZ);
                transform.Origin = mainElemCache.Geom.Origins.CenterMiddleMiddle - transform.BasisZ * offsets.Front;

                sectionBox.Transform = transform;
                sectionBox.Min = -XYZ.BasisX * (mainElemCache.Geom.Dims.L / 2 + offsets.Side) - XYZ.BasisY * (mainElemCache.Geom.Dims.T / 2 + offsets.Bottom);
                sectionBox.Max = XYZ.BasisX * (mainElemCache.Geom.Dims.L / 2 + offsets.Side) + XYZ.BasisY * (mainElemCache.Geom.Dims.T / 2 + offsets.Top) + XYZ.BasisZ * offsets.Rear;

#pragma warning disable CS0618 // Тип или член устарел
                viewSectionTypeId = new ElementId(DrawSettings.Default.horizViewSectionType_IntId);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                templateId = new ElementId(DrawSettings.Default.horizViewSectionTemplate_IntId);
#pragma warning restore CS0618 // Тип или член устарел
                viewName = DrawSettings.Default.sheetSetCurrent_Mark + "_" + mainElemCache.HostMark + "_" + doc.GetElement(templateId).Name.Split('_').Last() + " - Сечение " + vsNumberStr;

                CreateViewSection();
                VC = new ViewCache(view);
                return VC;
            }
            public static ViewCache CreateVertical(RebarHostCache elemCache)
            {
                Initialize(elemCache);

                offsets = new ControlOffsets
                {
                    Side = DrawSettings.Default.vertViewSectionOffset_Side / 304.8,
                    Bottom = DrawSettings.Default.vertViewSectionOffset_Bot / 304.8,
                    Top = DrawSettings.Default.vertViewSectionOffset_Top / 304.8,
                    Front = DrawSettings.Default.vertViewSectionOffset_Front / 304.8,
                    Rear = DrawSettings.Default.vertViewSectionOffset_Rear / 304.8
                };

                transform.BasisZ = GetViewDirection();
                transform.BasisY = XYZ.BasisZ;
                transform.BasisX = transform.BasisY.CrossProduct(transform.BasisZ);
                transform.Origin = mainElemCache.Geom.Origins.CenterMiddleMiddle - transform.BasisZ * offsets.Front;

                sectionBox.Transform = transform;
                sectionBox.Min = -XYZ.BasisX * (mainElemCache.Geom.Dims.L / 2 + offsets.Side) - XYZ.BasisY * (mainElemCache.Geom.Dims.H / 2 + offsets.Bottom);
                sectionBox.Max = XYZ.BasisX * (mainElemCache.Geom.Dims.L / 2 + offsets.Side) + XYZ.BasisY * (mainElemCache.Geom.Dims.H / 2 + offsets.Top) + XYZ.BasisZ * (offsets.Front + offsets.Rear);

                viewSectionTypeId = new ElementId(DrawSettings.Default.vertViewSectionType_IntId);
                templateId = new ElementId(DrawSettings.Default.vertViewSectionTemplate_IntId);
                viewName = DrawSettings.Default.sheetSetCurrent_Mark + "_" + mainElemCache.HostMark + "_" + doc.GetElement(templateId).Name.Split('_').Last();

                CreateViewSection();
                VC = new ViewCache(view);
                return VC;
            }

            private struct ControlOffsets
            {
                internal double Side { get; set; }
                internal double Bottom { get; set; }
                internal double Top { get; set; }
                internal double Front { get; set; }
                internal double Rear { get; set; }
            }

            private static void Initialize(RebarHostCache elemCache)
            {
                mainElemCache = elemCache;
                for (int i = 0; i < 3; i++) { sectionBox.set_MinEnabled(i, true); sectionBox.set_MaxEnabled(i, true); }
                transform = sectionBox.Transform;
                doc = mainElemCache.Elem.Document;
            }
            private static void CreateViewSection()
            {
                ViewFamilyType vft = doc.GetElement(viewSectionTypeId) as ViewFamilyType;
                if (vft.ViewFamily == ViewFamily.Section) view = ViewSection.CreateSection(doc, viewSectionTypeId, sectionBox);
                else view = ViewSection.CreateDetail(doc, viewSectionTypeId, sectionBox);
                doc.Regenerate();
                SetTemplate();
                ViewTools.SetViewParameters(view, mainElemCache, viewName);
                doc.Regenerate();
                ViewTools.HideNonHostCIs(view, mainElemCache.Elem);
            }
            private static XYZ GetViewDirection()
            {
                double angle = Math.Round(XYZ.BasisX.AngleOnPlaneTo(mainElemCache.Geom.Dirs.Y, XYZ.BasisZ), 3);
                if (angle > 0 && angle <= Math.Round(Math.PI, 3)) return mainElemCache.Geom.Dirs.Y;
                else return -mainElemCache.Geom.Dirs.Y;
            }
            private static void SetTemplate()
            {
                if (!view.get_Parameter(BuiltInParameter.VIEW_TEMPLATE).IsReadOnly) 
                    view.get_Parameter(BuiltInParameter.VIEW_TEMPLATE).Set(templateId);
            } 
        }

        public static class ViewSectionDesigner
        {
            public static void DesignColumnOfWallVerticalSection(ViewCache vc)
            {
                if (DrawSettings.Default.vertViewSectionAllow_AdjustGrids) AdjustGridEnds(vc);
                if (DrawSettings.Default.vertViewSectionAllow_CreateCITags) TagsCreator.CreateCITags(vc);
                if (DrawSettings.Default.vertViewSectionAllow_AdjustRebarPresentation) ReinforcePresintationDesigner.DesignForWallMainView(vc);
                if (DrawSettings.Default.vertViewSectionAllow_CreateViewBorders) DrawViewBorders(vc);
            }

            public static void DesignColumnOfWallHorizontalSection(ViewCache vc)
            {
                if (DrawSettings.Default.horizViewSectionAllow_AdjustGrids) AdjustGridEnds(vc);
                if (DrawSettings.Default.horizViewSectionAllow_CreateCITags) TagsCreator.CreateCITags(vc);
                if (DrawSettings.Default.horizViewSectionAllow_ReplaceGridBubblesByAnnotations) GridBubblesByAnnotationsCreator.Create(vc);
                if (DrawSettings.Default.horizViewSectionAllow_CreateViewBorders) DrawViewBorders(vc);
            }
        }

        public static class ViewPlanCreator
        {

        }

        public static class ViewPlanDesigner
        {
            private static Document doc;
            private static Dictionary <Group, CICache> ciGroupsDict;
            private static List<FamilyInstance> cis;
            private static ViewCache vc;

            public static void DesignCIGeneralArragement(ViewPlan vPlan)
            {
                Initialize(vPlan);
                CreateCITags();
                CreateCIDimensionBindigns();
            }

            private static void Initialize(ViewPlan vPlan)
            {
                doc = vPlan.Document;
                vc = new ViewCache(vPlan);
                ciGroupsDict = new Dictionary<Group, CICache>();
                List<Group> ciGroups = (from elem in new FilteredElementCollector(doc, vc.View.Id).OfClass(typeof(Group))
                                        where (elem as Group).GroupType.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_MARK).AsString().Contains("ГЗД")
                                        select elem as Group).ToList();
                ElementFilter filter = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new VisibleInViewFilter(doc, vc.View.Id));
                foreach (Group ciGroup in ciGroups)
                {
                    FamilyInstance visibleCI = (from id in ciGroup.GetMemberIds()
                                                where filter.PassesFilter(doc.GetElement(id))
                                                select doc.GetElement(id) as FamilyInstance).FirstOrDefault();
                    if (visibleCI != null) ciGroupsDict.Add(ciGroup, new CICache(visibleCI));
                }
                cis = new ExtractingTools.ConcreteInsertExtractor(doc, vc.View.Id).ToElements().Cast<FamilyInstance>().ToList();
            }

            private static void CreateCITags()
            {
                foreach (KeyValuePair<Group, CICache> keyValuePair in ciGroupsDict)
                {
                    Group ciGroup = keyValuePair.Key;
                    CICache visibleCICache = keyValuePair.Value;
                    Reference reference = new Reference(ciGroup);
                    XYZ insertPoint = (ciGroup.Location as LocationPoint).Point + visibleCICache.Geom.Dirs.Z * AnnSettings.Default.ciTagOffset_a1; 
#pragma warning disable CS0618 // Тип или член устарел
                    IndependentTag.Create(doc, new ElementId(AnnSettings.Default.ciGroupTagType_IntId), vc.View.Id, reference, true, TagOrientation.Horizontal, insertPoint);
#pragma warning restore CS0618 // Тип или член устарел
                }
                foreach (FamilyInstance ci in cis)
                {
                    CICache ciCache = new CICache(ci);
                    Reference reference = new Reference(ci);
                    XYZ insertPoint = ciCache.Geom.Origins.CenterMiddleBottom + ciCache.Geom.Dirs.Z * AnnSettings.Default.ciTagOffset_a1;
#pragma warning disable CS0618 // Тип или член устарел
                    IndependentTag.Create(doc, new ElementId(AnnSettings.Default.ciTagType_IntId), vc.View.Id, reference, true, TagOrientation.Horizontal, insertPoint);
#pragma warning restore CS0618 // Тип или член устарел
                }
            }

            private static void CreateCIDimensionBindigns()
            {

            }

        }

        public static void CreateViewsForAssembly(AssemblyInstance ai)
        {
            Document doc = ai.Document;
            string mark = ai.Name.Split('_').Last();
            string viewTitle = mark;
            List<ElementId> viewTemplateIds = new List<ElementId>() { null, null };
            if (DrawSettings.Default.vertViewSectionTemplate_IntId != -1)
#pragma warning disable CS0618 // Тип или член устарел
                viewTemplateIds[0] = new ElementId(DrawSettings.Default.vertViewSectionTemplate_IntId);
#pragma warning restore CS0618 // Тип или член устарел
            if (DrawSettings.Default.horizViewSectionTemplate_IntId != -1)
#pragma warning disable CS0618 // Тип или член устарел
                viewTemplateIds[1] = new ElementId(DrawSettings.Default.horizViewSectionTemplate_IntId);
#pragma warning restore CS0618 // Тип или член устарел

            List<ViewSection> views = new List<ViewSection>
            {
               AssemblyViewUtils.CreateDetailSection(doc, ai.Id, AssemblyDetailViewOrientation.ElevationFront),
               AssemblyViewUtils.CreateDetailSection(doc, ai.Id, AssemblyDetailViewOrientation.ElevationLeft),
               AssemblyViewUtils.CreateDetailSection(doc, ai.Id, AssemblyDetailViewOrientation.ElevationTop)
            };
            if (viewTemplateIds[0] != null)
            {
                views[0].ViewTemplateId = viewTemplateIds[0];
                views[1].ViewTemplateId = viewTemplateIds[0];
            }
            if (viewTemplateIds[1] != null) views[2].ViewTemplateId = viewTemplateIds[1];
            foreach (ViewSection view in views) view.get_Parameter(BuiltInParameter.VIEW_DESCRIPTION).Set(viewTitle);
        }
    }
    public static class ScheduleDesign
    {
        public static List<ViewSheetCache> ViewSheetCaches { get; set; }
        public static ViewSheetCache VSC { get; set; }

        private struct ScheduleData
        {
            public string Name;
            public string SheetNumber;
        }
        private struct ElementSheetReferenceData
        {
#pragma warning disable CS0649 // Полю "ScheduleDesign.ElementSheetReferenceData.Prefix" нигде не присваивается значение, поэтому оно всегда будет иметь значение по умолчанию null.
            public string Prefix;
#pragma warning restore CS0649 // Полю "ScheduleDesign.ElementSheetReferenceData.Prefix" нигде не присваивается значение, поэтому оно всегда будет иметь значение по умолчанию null.
#pragma warning disable CS0649 // Полю "ScheduleDesign.ElementSheetReferenceData.SheetNumbers" нигде не присваивается значение, поэтому оно всегда будет иметь значение по умолчанию null.
            public List<string> SheetNumbers;
#pragma warning restore CS0649 // Полю "ScheduleDesign.ElementSheetReferenceData.SheetNumbers" нигде не присваивается значение, поэтому оно всегда будет иметь значение по умолчанию null.
#pragma warning disable CS0649 // Полю "ScheduleDesign.ElementSheetReferenceData.Separator" нигде не присваивается значение, поэтому оно всегда будет иметь значение по умолчанию null.
            public string Separator;
#pragma warning restore CS0649 // Полю "ScheduleDesign.ElementSheetReferenceData.Separator" нигде не присваивается значение, поэтому оно всегда будет иметь значение по умолчанию null.
        }

        public static class ScheduleFiller
        {
            public enum MarkingMode
            {
                NumericAll,
                NumericForSimpleLineRebars,
                NumericForRebarsByPrefix,
                NumericForAllRebars
            }

            public enum MarkingParameterName
            {
                markElement,
                markElementType,
                markVoid
            }

            public static List<object> AllMarkingParameters = new List<object>
            {
                BuiltInParameter.ALL_MODEL_MARK,
                BuiltInParameter.ALL_MODEL_TYPE_MARK,
                p_Mark_Void
            };

            private static Document doc;
            private static ScheduleCache SC;
            private static SortGroupFieldData sgfData;
            private static FilteredElementCollector collector;
            private static List<Element> elems;
            private static List<string> parameterLengthStrGuids = new List<string>
            {
                p_Mark_Complicate_Length1,
                p_Mark_Complicate_Length2,
                p_Mark_Complicate_Length3
            };
            private static List<string> parameterReinfLengthStrGuids = new List<string>
            {
                p_Reinf_A,
                p_Reinf_B
            };

            private static object parDef;
            private static object defaultValue;

            private struct ElemMassMapping
            {
                public List<Element> Elems;
                public double MaxMass { get; set; }
            }
   

            public static void NumericMarkingForAll(ScheduleCache sc)
            {
                Initialize(sc);
                elems = collector.ToElements().ToList();
                Sorting();
                Marking();
            }
            public static void NumericMarkingForSimpleLineRebars(ScheduleCache sc)
            {
                Initialize(sc);
                List<RebarCache> rcs = (from elem in collector
                         where RebarFilters.Rebars.PassesFilter(elem)
                         select new RebarCache(elem as Rebar)).ToList();
                elems = (from rc in rcs
                         where rc.IsSimple || rc.PrimaryData.InRunningMeters
                         select rc.Rebar as Element).ToList();
                elems.AddRange(from elem in collector
                               where RebarFilters.RebarsInSystem.PassesFilter(elem)
                               select elem);
                Sorting();
                Marking();
            }
            public static void NumericMarkingForRebarsByPrefix(ScheduleCache sc, bool includeSimpleLineRebars)
            {
                Initialize(sc);
                elems = (from elem in collector
                         where RebarFilters.RebarsExtended.PassesFilter(elem)
                         select elem).ToList();
                Sorting();
                List<string> prefixes = new List<string>();
                if (includeSimpleLineRebars)
                {
                    foreach (Element elem in elems)
                    {
                        Parameter prefixPar = elem.get_Parameter(Guid.Parse(p_Reinf_Prefix));
                        if (prefixPar != null) prefixes.Add(prefixPar.AsString());
                        else prefixes.Add(null);
                    }           
                }
                    
                else prefixes = (from elem in elems
                                where elem.get_Parameter(Guid.Parse(p_Reinf_Prefix)) != null
                                select elem.get_Parameter(Guid.Parse(p_Reinf_Prefix)).AsString()).ToList();
                prefixes = prefixes.Distinct().ToList();

                List<Element> allElems = elems;
                foreach (string prefix in prefixes)
                {
                    elems = (from elem in allElems
                                  where (elem.get_Parameter(Guid.Parse(p_Reinf_Prefix)) != null
                                  && elem.get_Parameter(Guid.Parse(p_Reinf_Prefix)).AsString() == prefix)
                                  || (elem.get_Parameter(Guid.Parse(p_Reinf_Prefix)) == null && prefix == null)
                                  select elem).ToList();
                    Marking();
                }
            }
            public static void SummaryMassCalculation(ScheduleCache sc)
            {
                Initialize(sc);
                elems = collector.ToElements().ToList();
                Dictionary<string, ElemMassMapping> elemMassMapDict = new Dictionary<string, ElemMassMapping>();

                foreach (Element elem in elems)
                {
                    double mass = 0;
                    if (elem is AssemblyInstance) mass = AssemblyTools.CalculateMass(elem as AssemblyInstance);

                    if (mass > 0)
                    {
                        string mark = ElementParametersAssistant.GetElementMark(elem);
                        if (!string.IsNullOrEmpty(mark))
                        {
                            ElemMassMapping elemMassMap;
                            if (!elemMassMapDict.ContainsKey(mark))
                            {
                                elemMassMap = new ElemMassMapping()
                                {
                                    Elems = new List<Element> { elem },
                                    MaxMass = mass
                                };
                                elemMassMapDict.Add(mark, elemMassMap);
                            }
                            else
                            {
                                elemMassMap = elemMassMapDict[mark];
                                elemMassMap.Elems.Add(elem);
                                if (elemMassMapDict[mark].MaxMass < mass) elemMassMap.MaxMass = mass;
                                elemMassMapDict[mark] = elemMassMap;
                            }
                        }    
                        else elem.get_Parameter(Guid.Parse(p_Mass))?.Set(mass);
                    }
                }
                foreach (ElemMassMapping elemMassMap in elemMassMapDict.Values)
                    foreach (Element elem in elemMassMap.Elems)
                        elem.get_Parameter(Guid.Parse(p_Mass))?.Set(elemMassMap.MaxMass);
            }


            private static void Initialize(ScheduleCache sc)
            {
                SC = sc;
                doc = SC.Schedule.Document;
                sc.UpdateData(true);
                SetCollector();
                
            }
            private static void SetCollector()
            {
                List<FilterRule> frs = new List<FilterRule>();
                foreach (FilterData filterData in SC.FiltersData) if (filterData.Rule != null) frs.Add(filterData.Rule);
                collector = new FilteredElementCollector(doc, SC.Schedule.Id);
                int n1 = collector.Count();
                if (frs.Count > 0)
                {
                    foreach (FilterRule fr in frs)
                    {
                        ElementFilter elemFilter = new ElementParameterFilter(fr);
                        collector.WherePasses(elemFilter);
                        int n = collector.Count();
                    }
                }
                if (SC.Schedule.IsAssemblyView)
                {
                    ElementFilter elemFilter = new ElementClassFilter(typeof(AssemblyInstance), true);
                    collector.WherePasses(elemFilter);
                }
            }
            private static void Sorting()
            {
                List<Dictionary<string,string>> calculatedValueSets = new List<Dictionary<string,string>>();
                for (int i = SC.SGFsData.Count-1; i>=0; i--)
                {
                    sgfData = SC.SGFsData[i];
                    if (sgfData.IsCalculated)
                    {
                        if (sgfData.Order == ScheduleSortOrder.Descending) 
                            elems = elems.OrderByDescending(elem => CalculatedValue(elem).ToString(), new Sorting.SemiNumericComparer()).ToList();
                        else 
                            elems = elems.OrderBy(elem => CalculatedValue(elem).ToString(), new Sorting.SemiNumericComparer()).ToList();
                    /*
                        switch (sgfData.Name)
                        {
                            case "Сортировка 1":
                                if (sgfData.Order == ScheduleSortOrder.Descending) elems = elems.OrderByDescending(Summary1).ToList();
                                else elems = elems.OrderBy(Summary1).ToList(); 
                                break;
                            case "Сортировка":
                                if (sgfData.Order == ScheduleSortOrder.Descending) elems = elems.OrderByDescending(Summary2).ToList();
                                else elems = elems.OrderBy(Summary2).ToList(); 
                                break;
                            case "Сортировка 3":
                                if (sgfData.Order == ScheduleSortOrder.Descending) elems = elems.OrderByDescending(Summary3).ToList();
                                else elems = elems.OrderBy(Summary3).ToList();
                                break;
                            case "Сортировка 4":
                                if (sgfData.Order == ScheduleSortOrder.Descending) elems = elems.OrderByDescending(Summary4).ToList();
                                else elems = elems.OrderBy(Summary4).ToList();
                                break;
                            case "Длина":
                                if (sgfData.Order == ScheduleSortOrder.Descending) elems = elems.OrderByDescending(LengthCalculated).ToList();
                                else elems = elems.OrderBy(LengthCalculated).ToList();
                                break;
                            case "Сортировка по А":
                                if (sgfData.Order == ScheduleSortOrder.Descending) elems = elems.OrderByDescending(A).ToList();
                                else elems = elems.OrderBy(A).ToList(); 
                                break;
                            case "Сортировка по Б":
                                if (sgfData.Order == ScheduleSortOrder.Descending) elems = elems.OrderByDescending(B).ToList();
                                else elems = elems.OrderBy(B).ToList(); 
                                break;
                            case "Сортировка по В":
                                if (sgfData.Order == ScheduleSortOrder.Descending) elems = elems.OrderByDescending(V).ToList();
                                else elems = elems.OrderBy(V).ToList();
                                break;
                        }
                    */
                    }
                    else
                    {
                        calculatedValueSets.Add(null);
                        SetParDef(sgfData.Field);
                        if (sgfData.DataType == SpecTypeId.String.Text)
                        {
                            if (sgfData.Order == ScheduleSortOrder.Descending) 
                                elems = elems.OrderByDescending(elem => ParameterValue(elem).ToString(), new Sorting.SemiNumericComparer()).ToList();
                            else 
                                elems = elems.OrderBy(elem => ParameterValue(elem).ToString(), new Sorting.SemiNumericComparer()).ToList();
                        }
                        else
                        {
                            if (sgfData.Order == ScheduleSortOrder.Descending)
                                elems = elems.OrderByDescending(ParameterValue).ToList();
                            else
                                elems = elems.OrderBy(ParameterValue).ToList();
                        }
                    }
                }
            }
            private static void Marking()
            {
                List<string> keys = new List<string>();
                List<ElementId> uniqueElemTypeIds = new List<ElementId>();

                string prefix = "";
                if (ScheduleSettings.Default.scheduleMarking_Prefix_AllowToSetValue)
                {
                    prefix = ScheduleSettings.Default.scheduleMarking_Prefix_DefaultValue;
                    if (ScheduleSettings.Default.scheduleMarking_Prefix_AllowDash) prefix += "-";
                }

                object scheduleMarkingParemeterDef = AllMarkingParameters[ScheduleSettings.Default.scheduleMarking_Parameter];

                foreach (Element elem in elems)
                {
                    string key = GetKey(elem);

                    switch (ScheduleSettings.Default.scheduleMarking_Parameter)
                    {
                        case (int)MarkingParameterName.markElement:
                            if (!keys.Contains(key)) keys.Add(key);
                            elem.get_Parameter((BuiltInParameter)scheduleMarkingParemeterDef).Set(prefix + keys.Count.ToString());
                            break;

                        case (int)MarkingParameterName.markElementType:
                            if (!uniqueElemTypeIds.Contains(elem.GetTypeId()))
                            {
                                uniqueElemTypeIds.Add(elem.GetTypeId());
                                if (!keys.Contains(key)) keys.Add(key);
                                doc.GetElement(elem.GetTypeId()).get_Parameter((BuiltInParameter)scheduleMarkingParemeterDef).Set(prefix + keys.Count.ToString());
                            }
                            break;

                        case (int)MarkingParameterName.markVoid:
                            Parameter elemPar = elem.get_Parameter(Guid.Parse((string)scheduleMarkingParemeterDef));
                            Parameter elemTypePar = doc.GetElement(elem.GetTypeId()).get_Parameter(Guid.Parse((string)scheduleMarkingParemeterDef));

                            if (elemPar != null && !elemPar.IsReadOnly) elemPar.Set(prefix + keys.Count.ToString());
                            else if (elemTypePar != null
                                     && !uniqueElemTypeIds.Contains(elem.GetTypeId())
                                     && !elemTypePar.IsReadOnly)
                            {
                                uniqueElemTypeIds.Add(elem.GetTypeId());
                                if (!keys.Contains(key)) keys.Add(key);
                                elemTypePar.Set(prefix + keys.Count.ToString());
                            }     
                            break;
                    }
                }
            }
            private static string GetKey(Element elem)
            {
                List<object> subKeys = new List<object>();
                for (int i = 0; i < SC.SGFsData.Count; i++)
                {
                    sgfData = SC.SGFsData[i];
                    if (sgfData.IsCalculated) subKeys.Add(CalculatedValue(elem));
                  
                        /*
                        switch (sgfData.Name)
                        {
                            case "--- Сортировка": subKeys.Add(Summary1(elem)); break;
                            case "Сортировка 1": subKeys.Add(Summary1(elem)); break;
                            case "Сортировка": subKeys.Add(Summary2(elem)); break;
                            case "Сортировка 3": subKeys.Add(Summary3(elem)); break;
                            case "Сортировка 4": subKeys.Add(Summary4(elem)); break;
                            case "Длина": subKeys.Add(LengthCalculated(elem)); break;
                            case "Сортировка по А": subKeys.Add(A(elem)); break;
                            case "Сортировка по Б": subKeys.Add(B(elem)); break;
                            case "Сортировка по В": subKeys.Add(V(elem)); break;
                        }
                        */

                    else
                    {
                        SetParDef(sgfData.Field);
                        subKeys.Add(ParameterValue(elem));
                    }
                }
                return string.Join(",", subKeys);
            }
            private static void SetParDef(ScheduleField field)
            {
                ElementId parId = field.ParameterId;
#if R2023
                if (parId.IntegerValue < 0)
                {
                    parDef = (BuiltInParameter)parId.IntegerValue;
                    defaultValue = string.Empty;
                }
#elif R2024
                if (parId.Value < 0)
                {
                    parDef = (BuiltInParameter)parId.Value;
                    defaultValue = string.Empty;
                }
#endif

                else
                {
                    ParameterElement parElem = doc.GetElement(parId) as ParameterElement;
                    InternalDefinition def = parElem.GetDefinition();
                    ForgeTypeId dt = def.GetDataType();
                    parDef = def.Name;
                    if (dt == SpecTypeId.Length || dt == SpecTypeId.ReinforcementLength) defaultValue = (double)0;
                    else if (dt == SpecTypeId.Number) defaultValue = (int)0;
                    else defaultValue = string.Empty;
                }
            }

            private static object CalculatedValue(Element elem)
            {
                string ifcGuid = elem.get_Parameter(BuiltInParameter.IFC_GUID).AsString();
                string calculatedValueStr = sgfData.CalculatedValues[ifcGuid];
                //if (double.TryParse(calculatedValueStr, out double calculatedValueDouble))
                //    return calculatedValueDouble;
                //else return calculatedValueStr;
                return calculatedValueStr;
            }
            /*
            private static double Summary1(Element elem)
            {
                List<double> ls = new List<double>();
                foreach (string strGuid in parameterLengthStrGuids)
                {
                    if (elem.get_Parameter(Guid.Parse(strGuid)) != null)
                        ls.Add(Math.Round(Math.Round((double)Tools.ElementParametersAssistant.GetParameterValue(elem.get_Parameter(Guid.Parse(strGuid)), elem))));
                    else return 0;
                }
                double value = ls[0] * Math.Pow(10, 11) + ls[1] * Math.Pow(10, 6) + ls[2] * Math.Pow(10, 2);
                return value;
            }
            private static double Summary2(Element elem)
            {
                double D = Math.Round(doc.GetElement(elem.GetTypeId()).get_Parameter(BuiltInParameter.REBAR_BAR_DIAMETER).AsDouble() * 304.8);
                int inMeteres = doc.GetElement(elem.GetTypeId()).get_Parameter(Guid.Parse(p_Dims_InRunningMeters)).AsInteger();
                double sumLen;
                if (inMeteres == 1) sumLen = 10000;
                else
                {
                    double L = Math.Round(elem.get_Parameter(BuiltInParameter.REBAR_ELEM_LENGTH).AsDouble() * 304.8);
                    sumLen = 0.00001 * Math.Round(L / 5) * 5;
                }
                double value = D + sumLen;
                return value;
            }
            private static double Summary3(Element elem)
            {
                List<double> ls = new List<double>
                {
                    Math.Round(Math.Round((double)Tools.ElementParametersAssistant.GetParameterValue(elem.get_Parameter(BuiltInParameter.REBAR_BAR_DIAMETER), elem))),
                    Math.Round(Math.Round((double)Tools.ElementParametersAssistant.GetParameterValue(elem.get_Parameter(Guid.Parse(p_Reinf_A)), elem))),
                    Math.Round(Math.Round((double)Tools.ElementParametersAssistant.GetParameterValue(elem.get_Parameter(Guid.Parse(p_Reinf_B)), elem)))
                };
                double value = ls[0] * Math.Pow(10, 15) + ls[1] * Math.Pow(10, 10) + ls[2];
                return value;
            }
            private static double Summary4(Element elem)
            {
                List<double> ls = new List<double>
                {
                    Math.Round(Math.Round((double)Tools.ElementParametersAssistant.GetParameterValue(elem.get_Parameter(Guid.Parse(p_Dims_Elevation)), elem))),
                    Math.Round(Math.Round((double)Tools.ElementParametersAssistant.GetParameterValue(elem.get_Parameter(Guid.Parse(p_Dims_Height)), elem))),
                    Math.Round(Math.Round((double)Tools.ElementParametersAssistant.GetParameterValue(elem.get_Parameter(Guid.Parse(p_Dims_Width)), elem)))
                };
                double value = ls[1] * Math.Pow(10, 4) + ls[2] + ls[0] * Math.Pow(10, -5);
                return value;
            }
            private static double LengthCalculated(Element elem)
            {
                Element elemType = doc.GetElement(elem.GetTypeId());
                if ((ElementParametersAssistant.IsParameterExistAndHasValue(elem, p_Dims_InRunningMeters)
                    || ElementParametersAssistant.IsParameterExistAndHasValue(elemType, p_Dims_InRunningMeters))
                    && ElementParametersAssistant.IsParameterExistAndHasValue(elem, p_Dims_Length))
                {
                    if (elem.get_Parameter(Guid.Parse(p_Dims_InRunningMeters)).AsInteger() == 1) return 0;
                    else return Math.Round(elem.get_Parameter(Guid.Parse(p_Dims_Length)).AsDouble() * 304.8);
                }
                else return 0;
            }
            private static double A(Element elem)
            {
                int inMeteres = doc.GetElement(elem.GetTypeId()).get_Parameter(Guid.Parse(p_Dims_InRunningMeters)).AsInteger();
                if (elem.get_Parameter(Guid.Parse(p_Reinf_A)) != null && inMeteres != 1)
                    return Math.Round(elem.get_Parameter(Guid.Parse(p_Reinf_A)).AsDouble() * 304.8);
                else return 0;
            }
            private static double B(Element elem)
            {
                int inMeteres = doc.GetElement(elem.GetTypeId()).get_Parameter(Guid.Parse(p_Dims_InRunningMeters)).AsInteger();
                if (elem.get_Parameter(Guid.Parse(p_Reinf_B)) != null && inMeteres != 1)
                    return Math.Round(elem.get_Parameter(Guid.Parse(p_Reinf_B)).AsDouble() * 304.8);
                else return 0;
            }
            private static double V (Element elem)
            {
                int inMeteres = doc
                    
                    
                    .GetElement(elem.GetTypeId()).get_Parameter(Guid.Parse(p_Dims_InRunningMeters)).AsInteger();
                if (elem.get_Parameter(Guid.Parse(p_Reinf_V)) != null && inMeteres != 1)
                {
                    double value = Math.Round(elem.get_Parameter(Guid.Parse(p_Reinf_V)).AsDouble() * 304.8 / 5) * 5;
                    return value;
                }
                else return 0;
            }
            */
            private static object ParameterValue(Element elem)
            {
                Parameter parInst = null;
                Parameter parSym = null;
                object valueInst = null;
                object valueSym = null;

                if (parDef is BuiltInParameter)
                {
                    parInst = elem.get_Parameter((BuiltInParameter)parDef);
                    parSym = doc.GetElement(elem.GetTypeId()).get_Parameter((BuiltInParameter)parDef);
                }
                else
                {
                    if (elem.GetParameters(parDef.ToString()).Count > 0) parInst = elem.GetParameters(parDef.ToString()).First();
                    if (doc.GetElement(elem.GetTypeId()).GetParameters(parDef.ToString()).Count > 0) parSym = doc.GetElement(elem.GetTypeId()).GetParameters(parDef.ToString()).First();
                }
                if (parInst != null)
                {
#if R2023
                    if (parInst.Id.IntegerValue == (int)BuiltInParameter.SCHEDULE_LEVEL_PARAM)
                        valueInst = Math.Round((doc.GetElement(parInst.AsElementId()) as Level).Elevation * 304.8);
                    else
                    {
                        valueInst = Tools.ElementParametersAssistant.GetParameterValue(parInst, elem);
                        if (valueInst is ElementId) valueInst = (valueInst as ElementId).IntegerValue;
                    }
#else
                   if (parInst.Id.Value == (int)BuiltInParameter.SCHEDULE_LEVEL_PARAM)
                        valueInst = Math.Round((doc.GetElement(parInst.AsElementId()) as Level).Elevation * 304.8);
                    else
                    {
                        valueInst = Tools.ElementParametersAssistant.GetParameterValue(parInst, elem);
                        if (valueInst is ElementId) valueInst = (valueInst as ElementId).Value;
                    }
#endif
                }
                if (parSym != null)
                {
#if R2023
                    valueSym = Tools.ElementParametersAssistant.GetParameterValue(parSym, elem);
                    if (valueSym is ElementId) valueSym = (valueSym as ElementId).IntegerValue;
#else
                    valueSym = Tools.ElementParametersAssistant.GetParameterValue(parSym, elem);
                    if (valueSym is ElementId) valueSym = (valueSym as ElementId).Value;
#endif
                }
                if (valueInst != null & valueSym == null) return valueInst;
                else if (valueSym != null & valueInst == null) return valueSym;
                else if (valueInst != null & valueSym != null)
                {
#if R2023

                    if (parInst.Id.IntegerValue == (int)BuiltInParameter.IFC_GUID) return valueInst;
#else

                    if (parInst.Id.Value == (int)BuiltInParameter.IFC_GUID) return valueInst;
#endif
                    else if (double.TryParse(valueInst.ToString(), out double valueInstDouble) & double.TryParse(valueSym.ToString(), out double valueSymDouble) & valueInstDouble == valueSymDouble) return valueInst;
                    else if (double.TryParse(valueInst.ToString(), out valueInstDouble) & valueInstDouble == 0) return valueSym;
                    else if (double.TryParse(valueSym.ToString(), out valueSymDouble) & valueSymDouble == 0) return valueInst;

                }
                return defaultValue;
            }
        }

        public static class ScheduleCreator
        {
            private static Document doc;
            private static AssemblyInstance AI;
            private static AssemblyType AT;
            private static List<ViewSchedule> schedules;
            private static List<ScheduleCache> SCs;
            private static List<string> elemMarks;
            private static List<string> existScheduleNames;
            private static string scheduleElemName;
            private static Category rebarCat;
            private static readonly ResourceSet elemMarkDesrictions = ElemMarkDescriptions.ResourceManager.GetResourceSet(CultureInfo.CurrentCulture, true, true);

            public static List<ScheduleCache> CreateSetForAssembly(AssemblyInstance ai)
            {
                AI = ai;
                doc = AI.Document;
                rebarCat = Category.GetCategory(doc, BuiltInCategory.OST_Rebar);
                AT = doc.GetElement(AI.GetTypeId()) as AssemblyType;
                existScheduleNames = (from id in AI.GetDependentElements(new ElementClassFilter(typeof(ViewSchedule)))
                                      select doc.GetElement(id).Name).ToList();
                SetElemMarks();
                SetScheduleElemName();
                schedules = new List<ViewSchedule>();
                if (ScheduleSettings.Default.materialScheduleTemplate_IntId != -1)
                {
                    ViewSchedule schedule = AssemblyViewUtils.CreateMaterialTakeoff(doc, ai.Id, new ElementId(ScheduleSettings.Default.materialScheduleTemplate_IntId), false);
                    string name = "Спецификация_Материалы";
                    schedule.Definition.ClearFilters();
                    SetMaterialFilter(schedule);
                    if (!existScheduleNames.Contains(name)) schedule.Name = name;
                    schedules.Add(schedule);
                }
                if (ScheduleSettings.Default.ciScheduleTemplate_IntId != -1)
                {
                    ViewSchedule schedule = AssemblyViewUtils.CreatePartList(doc, ai.Id, new ElementId(ScheduleSettings.Default.ciScheduleTemplate_IntId), false);
                    string name = "Спецификация_Закладные детали";
                    int i = schedule.Definition.GetFilterCount() - 1;
                    while (i > 1)
                    {
                        schedule.Definition.RemoveFilter(i);
                        i--;
                    }
                    if (!existScheduleNames.Contains(name)) schedule.Name = name;
                    schedules.Add(schedule);
                }
                if (ScheduleSettings.Default.containerScheduleTemplate_IntId != -1)
                {
                    ViewSchedule schedule = AssemblyViewUtils.CreateSingleCategorySchedule(doc, ai.Id, rebarCat.Id, new ElementId(ScheduleSettings.Default.containerScheduleTemplate_IntId), false);
                    string name = "Спецификация_Арматурные каркасы";
                    if (!existScheduleNames.Contains(name)) schedule.Name = name;
                    schedules.Add(schedule);
                }
                if (ScheduleSettings.Default.rebarScheduleTemplate_IntId != -1)
                {
                    ViewSchedule schedule = AssemblyViewUtils.CreateSingleCategorySchedule(doc, ai.Id, rebarCat.Id, new ElementId(ScheduleSettings.Default.rebarScheduleTemplate_IntId), false);
                    string name = "Спецификация элементов" + scheduleElemName;
                    schedule.Definition.ClearFilters();
                    SetContainerFilter(schedule);
                    if (!existScheduleNames.Contains(name)) schedule.Name = name;
                    EditScheduleTitle(schedule);
                    schedules.Add(schedule);
                }
                SCs = new List<ScheduleCache>();
                foreach (ViewSchedule schedule in schedules)
                {
                    schedule.get_Parameter(BuiltInParameter.VIEW_PHASE_FILTER).Set(ElementId.InvalidElementId);
                    ScheduleCache sc = new ScheduleCache(schedule);
                    if (sc.Name.StartsWith("Спецификация элементов")) sc.UpdateData(true);
                    else sc.UpdateData(false);
                    SCs.Add(sc);
                }
                AdjustQuantityFields(elemMarks.Count);
                return SCs;
            }

            public static ScheduleCache CreatePartListForAssembly(AssemblyInstance ai)
            {
                AI = ai;
                doc = AI.Document;
                ViewSchedule schedule = AssemblyViewUtils.CreatePartList(doc, ai.Id);
                if (ScheduleSettings.Default.itemScheduleTemplate_IntId != -1)
                {
#if R2023
                    ElementId scheduleTemplateId = new ElementId(ScheduleSettings.Default.itemScheduleTemplate_IntId);
#elif R2024
                    ElementId scheduleTemplateId = new ElementId((long)ScheduleSettings.Default.itemScheduleTemplate_IntId);
#endif
                    schedule.ApplyViewTemplateParameters(doc.GetElement(scheduleTemplateId) as ViewSchedule);
                }
                string mark = ai.Name.Split('_').Last();
                schedule.Name = "Спецификация элементов " + mark;
                ScheduleCache sc = new ScheduleCache(schedule);
                sc.UpdateData(true);
                if (schedule.Definition.ShowHeaders)
                {
                    TableSectionData tableData = schedule.GetTableData().GetSectionData(SectionType.Body);
                    if (tableData.NumberOfColumns > 3)
                    {

                        string colHeadName = tableData.GetCellText(0, 4);
                        ScheduleField field = (from f in sc.Fields.All
                                               where f.GetName() == colHeadName
                                               select f).FirstOrDefault();
                        if (field != null) field.ColumnHeading = mark;
                    }
                }
                EditScheduleTitle(schedule);

                AT = doc.GetElement(AI.GetTypeId()) as AssemblyType;
                existScheduleNames = (from id in AI.GetDependentElements(new ElementClassFilter(typeof(ViewSchedule)))
                                      select doc.GetElement(id).Name).ToList();
                SetElemMarks();
                SetScheduleElemName();
                return sc;
            }

            private static void SetElemMarks()
            {
                elemMarks = new List<string>();
                List<Element> concrete = (from id in AI.GetMemberIds()
                                          where StructureElementFilters.Union.PassesFilter(doc, id)
                                          select doc.GetElement(id)).ToList();
                foreach (Element elem in concrete)
                {
                    if (elem.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).HasValue)
                    {
                        string mark = elem.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).AsString();
                        if (mark != "" && !elemMarks.Contains(mark)) elemMarks.Add(mark);
                    }
                }
                if (elemMarks.Count == 0 && AT.get_Parameter(BuiltInParameter.WINDOW_TYPE_ID).HasValue)
                {
                    string mark = AT.get_Parameter(BuiltInParameter.WINDOW_TYPE_ID).AsString();
                    if (mark != "") elemMarks.Add(mark);
                }
                if (elemMarks.Count == 0) elemMarks.Add(null);
                else elemMarks = elemMarks.OrderBy(Sorting.ElemMarkNs).ToList();
            }
            private static void SetScheduleElemName()
            {
                if (elemMarks[0] == null) scheduleElemName = "";
                else
                {
                    string elemName = elemMarkDesrictions.GetString(elemMarks[0].Split('-').First());
                    if (elemName == null) elemName = "";
                    else if (elemMarks.Count == 1) elemName = " " + elemName.Split(';')[0];
                    else elemName = " " + elemName.Split(';')[1];
                    string elemMarksAsString = string.Join(", ", elemMarks);
                    scheduleElemName = elemName + " " + elemMarksAsString;
                }
            }
            private static void EditScheduleTitle(ViewSchedule schedule)
            {
                doc.Regenerate();
                TableSectionData tsd = schedule.GetTableData().GetSectionData(0);

                TableCellStyle cs = tsd.GetTableCellStyle(0, 0);
                TableCellStyleOverrideOptions overrides = cs.GetCellStyleOverrideOptions();

                overrides.BorderLeftLineStyle = true;
                overrides.BorderRightLineStyle = true;
                overrides.BorderTopLineStyle = true;
                overrides.BorderBottomLineStyle = true;
                cs.SetCellStyleOverrideOptions(overrides);

                cs.BorderLeftLineStyle = ElementId.InvalidElementId;
                cs.BorderRightLineStyle = ElementId.InvalidElementId;
                cs.BorderTopLineStyle = ElementId.InvalidElementId;
                if (ScheduleSettings.Default.scheduleBorderLineStyle_IntId != -1)
                {
#pragma warning disable CS0618 // Тип или член устарел
                    cs.BorderBottomLineStyle = (doc.GetElement(new ElementId(ScheduleSettings.Default.scheduleBorderLineStyle_IntId)) as GraphicsStyle).GraphicsStyleCategory.Id;
#pragma warning restore CS0618 // Тип или член устарел
                }

                tsd.SetCellStyle(0, 0, cs);
            }
            private static void AdjustQuantityFields(int qColumnsCount)
            {
                foreach (ScheduleCache sc in SCs)
                {
                    foreach (ScheduleField field in sc.Fields.Qunatity)
                    {
                        /*FormatOptions opt = field.GetFormatOptions();
                        opt.UseDefault = false;
                        opt.SuppressTrailingZeros = true;
                        opt.RoundingMethod = RoundingMethod.Nearest;
                        opt.Accuracy = 0.01;
                        field.SetFormatOptions(opt);*/

                        string ending = field.GetName().Split(' ').Last();
                        if (qColumnsCount == 1)
                        {
                            if (int.TryParse(ending, out _)) field.IsHidden = true;
                            else field.IsHidden = false;
                        }
                        else if (qColumnsCount > 1)
                        {
                            if (int.TryParse(ending, out var parsedNumber) && parsedNumber <= qColumnsCount)
                            {
                                field.IsHidden = false;
                                if (sc.WithTitle) field.ColumnHeading = elemMarks[parsedNumber - 1];
                            }
                            else field.IsHidden = true;
                        }
                    }     
                }
            }
            private static void SetContainerFilter(ViewSchedule schedule)
            {
#if R2024
                ScheduleFieldId fieldId = (from id in schedule.Definition.GetFieldOrder()
                                           where schedule.Definition.GetField(id).ParameterId.Value == (long)BuiltInParameter.REBAR_ELEM_HOST_MARK
                                           select id).FirstOrDefault();
#else
                ScheduleFieldId fieldId = (from id in schedule.Definition.GetFieldOrder()
                                           where schedule.Definition.GetField(id).ParameterId.IntegerValue == (int)BuiltInParameter.REBAR_ELEM_HOST_MARK
                                           select id).FirstOrDefault();
#endif

                if (fieldId != null) 
                {
                    ScheduleFilter filter = new ScheduleFilter(fieldId, ScheduleFilterType.HasValue);
                    schedule.Definition.AddFilter(filter);
                }
            }
            private static void SetMaterialFilter(ViewSchedule schedule)
            {
#if R2024
                ScheduleFieldId fieldId = (from id in schedule.Definition.GetFieldOrder()
                                           where schedule.Definition.GetField(id).ParameterId.Value == (long)BuiltInParameter.MATERIAL_VOLUME
                                           select id).FirstOrDefault();
#else
                ScheduleFieldId fieldId = (from id in schedule.Definition.GetFieldOrder()
                                           where schedule.Definition.GetField(id).ParameterId.IntegerValue == (int)BuiltInParameter.MATERIAL_VOLUME
                                           select id).FirstOrDefault();
#endif

                if (fieldId != null)
                {
                    ScheduleFilter filter = new ScheduleFilter(fieldId, ScheduleFilterType.GreaterThan, 0.0);
                    schedule.Definition.AddFilter(filter);
                }
            }
        }

        public static void FillSchedulesList(ViewSchedule sl)
        {
            Document doc = sl.Document;
            if (sl.get_Parameter(new Guid(p_TitleBlock_SheetSet)) != null)
            {
                //Сбор данных
                string sheetSetName = sl.get_Parameter(new Guid(p_TitleBlock_SheetSet)).AsString();
                List<ViewSheet> sheets = (from elem in new FilteredElementCollector(doc).OfClass(typeof(ViewSheet))
                                          where elem.get_Parameter(new Guid(p_TitleBlock_SheetSet)) != null && elem.get_Parameter(new Guid(p_TitleBlock_SheetSet)).AsString() == sheetSetName
                                          select elem as ViewSheet).ToList();

                sheets = sheets.OrderBy(SheetDesign.SheetNumber).ToList();

                ElementFilter filter = new ElementClassFilter(typeof(ScheduleSheetInstance));
                List<ScheduleData> sds = new List<ScheduleData>();
                foreach (ViewSheet sheet in sheets) 
                {
                    List<ScheduleSheetInstance> ssis = (from id in sheet.GetDependentElements(filter)
                                                        select doc.GetElement(id) as ScheduleSheetInstance).ToList();
                    foreach (ScheduleSheetInstance ssi in ssis)
                    {
                        if (!ssi.IsTitleblockRevisionSchedule)
                        {
                            ScheduleData sd = new ScheduleData { SheetNumber = SheetDesign.SheetNumber(sheet).ToString() };
                            ViewSchedule schedule = doc.GetElement(ssi.ScheduleId) as ViewSchedule;
                            if (schedule.Definition.ShowTitle) sd.Name = schedule.GetCellText(SectionType.Header, 0, 0);
                            else if (schedule.Definition.ShowHeaders) sd.Name = schedule.GetCellText(SectionType.Body, 0, 0);
                            if (sd.Name != null && sd.Name.Contains("Спецификация")) sds.Add(sd);
                        }
                    }
                }

                // Настройка внешнего вида ведомости спецификаций, заполнение
                TableSectionData slData = sl.GetTableData().GetSectionData(SectionType.Header);
                TableCellStyle slStyle = GetSchedulesListCellStyle(doc);
                for (int i = 0; i < sds.Count; i++)
                {
                    slData.InsertRow(2 + i);
                    slData.SetRowHeight(2 + i, 0.02625);
                    slStyle.FontHorizontalAlignment = HorizontalAlignmentStyle.Center;
                    slData.SetCellStyle(2 + i, 0, slStyle);
                    slStyle.FontHorizontalAlignment = HorizontalAlignmentStyle.Left;
                    slData.SetCellStyle(2 + i, 1, slStyle);
                    slStyle.FontHorizontalAlignment = HorizontalAlignmentStyle.Center;
                    slData.SetCellStyle(2 + i, 2, slStyle);
                    slData.SetCellText(2 + i, 0, sds[i].SheetNumber);
                    slData.SetCellText(2 + i, 1, sds[i].Name);
                }
            }
        }

        public static void FillScheduleRefColumn(ViewSchedule schedule)
        {
            if (VSC != null && ViewSheetCaches != null && ViewSheetCaches.Count > 0)
            {
                //Определение констант и переменных
                Document doc = schedule.Document;
                Parameter checkPar;
                List<Parameter> targetPars;
                string elemRef;

                //Заполнение параметра "1Пп_Обозначение" для экземляров несущих конструкций (см. состав фильтра Union) 
                FilteredElementCollector collector = new FilteredElementCollector(doc, schedule.Id).WherePasses(StructureElementFilters.Union);
                foreach (Element elem in collector)
                {
                    targetPars = elem.GetParameters(pp_SheetReference).ToList();
                    if (targetPars.Count > 0)
                    {
                        checkPar = elem.get_Parameter(BuiltInParameter.ALL_MODEL_MARK);
                        elemRef = GetElementSheetReference(elem, checkPar, false);
                        if (!string.IsNullOrEmpty(elemRef))
                            targetPars.First().Set(elemRef);
                    }
                }

                //Заполнение параметра "1П_Обозначение" для типоразмеров изделий, таких как арматурные каркасы, закладные детали, группы закладных деталей
                collector = new FilteredElementCollector(doc, schedule.Id).OfClass(typeof(Group));
                List<ElementId> typeIds = new List<ElementId>();
                foreach (Element elem in collector.OfType<Group>())
                {
                    ElementId typeId = elem.GetTypeId();

                    if (typeIds.Contains(typeId)) continue;
                    
                    typeIds.Add(typeId);
                    Element type = doc.GetElement(typeId);
                    targetPars = new List<Parameter> { type.get_Parameter(Guid.Parse(p_Identity_SheetReference)) };
                    if (targetPars.First() != null)
                    {
                        checkPar = type.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_MARK);
                        elemRef = GetElementSheetReference(type, checkPar, false);
                        if (!string.IsNullOrEmpty(elemRef))
                            targetPars.First().Set(elemRef);
                    }
                }

                //Заполнение параметра "1Пп_Обозначение контейнера"
                collector = new FilteredElementCollector(doc, schedule.Id).OfClass(typeof(RebarContainer));
                foreach (Element elem in collector.OfType<RebarContainer>())
                {
                    targetPars = elem.GetParameters(pp_Container_SheetReference).ToList();
                    if (targetPars.First() != null)
                    {
                        checkPar = elem.get_Parameter(BuiltInParameter.ALL_MODEL_MARK);
                        elemRef = GetElementSheetReference(elem, checkPar, true);
                        if (!string.IsNullOrEmpty(elemRef))
                            targetPars.First().Set(elemRef);
                    }
                }
            }
        }

        private static TableCellStyle GetSchedulesListCellStyle(Document doc)
        {
#pragma warning disable CS0618 // Тип или член устарел
            GraphicsStyle lineStyle = doc.GetElement(new ElementId(ScheduleSettings.Default.scheduleBorderLineStyle_IntId)) as GraphicsStyle;
#pragma warning restore CS0618 // Тип или член устарел

            TableCellStyleOverrideOptions overrides = new TableCellStyleOverrideOptions();
            overrides.BorderLeftLineStyle = true;
            overrides.BorderRightLineStyle = true;
            overrides.HorizontalAlignment = true;
            overrides.VerticalAlignment = true;
            overrides.Font = true;
            overrides.FontSize = true;
            overrides.Bold = true;
            overrides.Italics = true;
            overrides.Underline = true;

            TableCellStyle tosStyle = new TableCellStyle();
            tosStyle.SetCellStyleOverrideOptions(overrides);
            tosStyle.FontVerticalAlignment = VerticalAlignmentStyle.Middle;
            tosStyle.BorderLeftLineStyle = lineStyle.GraphicsStyleCategory.Id;
            tosStyle.BorderRightLineStyle = lineStyle.GraphicsStyleCategory.Id;
            tosStyle.FontName = "Mipgost";
            tosStyle.TextSize = 9.448223734;
            tosStyle.IsFontBold = true;
            tosStyle.IsFontItalic = false;
            tosStyle.IsFontUnderline = false;

            return tosStyle;
        }

        private static string GetElementSheetReference(Element elem, Parameter par, bool excludeSameSheetSet)
        {
            string mark = par.AsString();
            List<string> elemRefs = new List<string>();
            foreach (ViewSheetCache vsCache in ViewSheetCaches)
            {
                if (excludeSameSheetSet & VSC.SheetSetMark == vsCache.SheetSetMark) continue;

                if (vsCache.ElemMarks.Contains(mark))
                {
                    string sheetRef;
                    if (VSC.SheetSetMark != vsCache.SheetSetMark)
                        sheetRef = vsCache.Sheet.Document.ProjectInformation.get_Parameter(BuiltInParameter.PROJECT_NUMBER).AsString()
                                    + "-" + vsCache.SheetSetMark
                                    + "-";
                    else
                        sheetRef = "лист ";
                    sheetRef += vsCache.SheetNumber;
                    elemRefs.Add(sheetRef);
                }
            }
                
            if (elemRefs.Count > 0) return string.Join(", ", elemRefs);
            else return string.Empty;
        }
    }
    public static class SheetDesign
    {
        private static Document doc;
        private static string hostMark;

        private struct SheetReferenceData
        {
#pragma warning disable CS0649 // Полю "SheetDesign.SheetReferenceData.SheetNumber" нигде не присваивается значение, поэтому оно всегда будет иметь значение по умолчанию null.
            public string SheetNumber;
#pragma warning restore CS0649 // Полю "SheetDesign.SheetReferenceData.SheetNumber" нигде не присваивается значение, поэтому оно всегда будет иметь значение по умолчанию null.
            public List<string> GeneralSections;
            public List<string> Sections;
            public List<string> Details;
            public List<string> Fragments;
        }


        public static class SheetCreator
        {
            private static ViewSheet sheet;
            private static string sheetNumber;

            public static List<string> NewSheetNumbers { get; set; }
            public static List<string> FailedSheetNumbers { get; set; }
            public static string NewSheetsSize { get; set; }
            public static bool NewSheetsPortrait { get; set; }
            public static int NewSheetsCount { get; set; }
            public static int NewSheetsStartNumber { get; set; }
            public static string NewSheetsNumberPrefix;
            public static string NewSheetsNumberSuffix;

            public static void CreateAmount(Document currentDoc)
            {
                doc = currentDoc;
                foreach (string newSheetNumber in NewSheetNumbers)
                {
#pragma warning disable CS0618 // Тип или член устарел
                    sheet = ViewSheet.Create(doc, new ElementId(DrawSettings.Default.user_TitleBlockType_IntId));
#pragma warning restore CS0618 // Тип или член устарел
                    sheetNumber = newSheetNumber;
                    SetSheetParameters();
                }
            }

            private static void SetSheetParameters()
            {
                sheet.SheetNumber = sheetNumber;
                string trimmedSheetNumber = sheetNumber.Split('-').LastOrDefault();
                if (sheet.get_Parameter(Guid.Parse(p_TitleBlock_SheetNumber)) != null && trimmedSheetNumber != null)
                    sheet.get_Parameter(Guid.Parse(p_TitleBlock_SheetNumber)).Set(trimmedSheetNumber);
                if (!string.IsNullOrEmpty(DrawSettings.Default.sheetSetCurrent_Mark))
                {
                    if (sheet.get_Parameter(Guid.Parse(p_TitleBlock_SheetSet)) != null) 
                        sheet.get_Parameter(Guid.Parse(p_TitleBlock_SheetSet)).Set(DrawSettings.Default.sheetSetCurrent_Mark);
                }
                Element titleBlock = (from id in sheet.GetDependentElements(new ElementCategoryFilter(BuiltInCategory.OST_TitleBlocks))
                                      select doc.GetElement(id)).FirstOrDefault();

                if (titleBlock != null)
                {
                    if (titleBlock.GetParameters("А").Count() > 0)
                    {
                        if (NewSheetsSize.Contains("x"))
                            titleBlock.GetParameters("А").First().Set(int.Parse(NewSheetsSize.Substring(1).Split('x')[0]));
                        else
                            titleBlock.GetParameters("А").First().Set(int.Parse(NewSheetsSize.Substring(1)));
                    }
                        
                    if (titleBlock.GetParameters("х").Count() > 0)
                    {
                        if (NewSheetsSize.Contains("x"))
                            titleBlock.GetParameters("х").First().Set(int.Parse(NewSheetsSize.Substring(1).Split('x')[1]));
                    }
                    if (titleBlock.GetParameters("Книжный").Count() > 0)
                    {
                        if (NewSheetsPortrait) titleBlock.GetParameters("Книжный").First().Set(1);
                        else titleBlock.GetParameters("Книжный").First().Set(0);
                    }
                }
            }
        }
        
        public static void CreateAIForSheet(ViewSheetCache vsc)
        {
            doc = vsc.Sheet.Document;
            List<List<Element>> hosts = new List<List<Element>>();
            List<ElementId> allMemberIds = new List<ElementId>();

            foreach (ViewCache vp in vsc.VCs.Formworks) 
            {
                vp.SetMainElementFromView();
                if (vp.MainElement != null && RebarHostData.IsValidHost(vp.MainElement))
                {
                    hosts.Add(new List<Element> { vp.MainElement });
                    List<Element> attHosts = RebarHostTools.GetOtherPartsForMainElement(vp.MainElement);
                    hosts.Last().AddRange(attHosts);
                }
            }
            for (int j = 0; j < hosts.Count; j++)
            {
                List<Element> hostFull = hosts[j];
                List<ElementId> memberIds = new List<ElementId>();
                hostMark = hostFull.First().get_Parameter(BuiltInParameter.ALL_MODEL_MARK).AsString();
                foreach (Element hostPart in hostFull)
                {
                    if (hostPart.AssemblyInstanceId == ElementId.InvalidElementId) memberIds.Add(hostPart.Id);
                    if (hostPart is FamilyInstance) 
                    {
                        foreach (ElementId id in (hostPart as FamilyInstance).GetSubComponentIds())
                        {                            
                            Element sub = doc.GetElement(id);
                            if (sub.AssemblyInstanceId == ElementId.InvalidElementId) memberIds.Add(id);
                            if (sub is FamilyInstance)
                            {
                                List<ElementId> subIds = (sub as FamilyInstance).GetSubComponentIds().ToList();
                                if (subIds != null) memberIds.AddRange(subIds.Where(subId => doc.GetElement(subId).AssemblyInstanceId == ElementId.InvalidElementId));
                            }
                        }
                    }

                    RebarHostData rhd = RebarHostData.GetRebarHostData(hostPart);
                    foreach (Rebar rebar in rhd.GetRebarsInHost())
                    {
                        if (rebar.AssemblyInstanceId == ElementId.InvalidElementId) memberIds.Add(rebar.Id);
                        for (int i = 0; i < 2; i++)
                        {
                            ElementId couplerId = rebar.GetCouplerId(i);
                            if (couplerId != ElementId.InvalidElementId)
                            {
                                if (doc.GetElement(couplerId).AssemblyInstanceId == ElementId.InvalidElementId) memberIds.Add(couplerId);
                                SetPMarkConstructionValue(couplerId);
                            }
                        }
                    }
                    foreach (RebarContainer container in rhd.GetRebarContainersInHost())
                    {
                        if (container.AssemblyInstanceId == ElementId.InvalidElementId) memberIds.Add(container.Id);
                        if (StructureElementFilters.Walls.PassesFilter(hostPart) || StructureElementFilters.Columns.PassesFilter(hostPart))
                            SetMarkForColumnOrWallContainers(container);

                    }
                    

                    foreach (Element ci in new ExtractingTools.ConcreteInsertExtractor(doc, hostPart).ToElements())
                    {
                        if (ci.AssemblyInstanceId == ElementId.InvalidElementId) memberIds.Add(ci.Id);
                        SetPMarkConstructionValue(ci.Id);
                        List<ElementId> subIds = (ci as FamilyInstance).GetSubComponentIds().ToList();
                        foreach (ElementId subId in subIds)
                        {
                            if (doc.GetElement(subId).AssemblyInstanceId == ElementId.InvalidElementId) memberIds.Add(subId);
                            SetPMarkConstructionValue(subId);
                        }
                    }
                }
                if (memberIds.Count > 0)
                {
                    foreach (ElementId id in memberIds)
                    {
                        List<Parameter> nColParameters = doc.GetElement(id).GetParameters(pp_Number_OfCol).ToList();
                        if (nColParameters.Count > 0 ) nColParameters.First().Set(j + 1);
                    }
                    allMemberIds.AddRange(memberIds);
                }
            }
            if (allMemberIds.Count > 0)
                try
                { vsc.AI = AssemblyInstance.Create(doc, allMemberIds, hosts.First().First().Category.Id); }
                catch
                { vsc.AI = null;  }
        }

        public static double SheetNumber(ViewSheet sheet)
        {
            string sheetNumberStr = sheet.SheetNumber;
            Parameter sheetNumberPar = sheet.get_Parameter(new Guid(p_TitleBlock_SheetNumber));
            if (sheetNumberPar != null && !string.IsNullOrEmpty(sheetNumberPar.AsString()))
                sheetNumberStr = sheetNumberPar.AsString();

            bool result = double.TryParse(string.Join("", sheetNumberStr.Where(n => char.IsNumber(n) | n == '.')),
                NumberStyles.Float, CultureInfo.InvariantCulture, out double sheetNumberNum);

            if (result) return sheetNumberNum;
            else return -1;
        }

        public static void CreateSheetRefTextNote(ViewSheetCache vsc)
        {
            //Сбор данных по ссылкам
            doc = vsc.Sheet.Document;
            List<Element> sheetViewers = new List<Element>();
            foreach (ViewCache vc in vsc.VCs.All)
            {
                List<Element> viewers = (from elem in new FilteredElementCollector(doc, vc.View.Id).OfCategory(BuiltInCategory.OST_Viewers)
                                         where elem.get_Parameter(BuiltInParameter.VIEWPORT_SHEET_NUMBER).AsString() != vsc.Sheet.SheetNumber
                                         select elem).ToList();
                sheetViewers.AddRange(viewers);
            }

            sheetViewers = sheetViewers.OrderBy(viewer =>
                                                viewer.get_Parameter(BuiltInParameter.VIEWPORT_SHEET_NUMBER).AsString(), 
                                                new Sorting.SemiNumericComparer()).ToList();

            Dictionary<string, SheetReferenceData> refs = new Dictionary<string, SheetReferenceData>();

            foreach (Element viewer in sheetViewers)
            {
                string viewerSheetN = viewer.get_Parameter(BuiltInParameter.VIEWPORT_SHEET_NUMBER).AsString().Split('-').Last();

                if (!refs.ContainsKey(viewerSheetN))
                {
                    SheetReferenceData data = new SheetReferenceData
                    {
                        GeneralSections = new List<string>(),
                        Sections = new List<string>(),
                        Details = new List<string>(),
                        Fragments = new List<string>()
                    };
                    refs.Add(viewerSheetN, data);
                }

                string viewerN = viewer.get_Parameter(BuiltInParameter.VIEWER_DETAIL_NUMBER).AsString();
                ViewFunctionalType viewerType = GetViewerType(viewer);
                SheetReferenceData sheetRefData = refs[viewerSheetN];
                string name;

                switch (viewerType)
                {
                    case ViewFunctionalType.GeneralSection:
                        name = viewerN + "-" + viewerN;
                        if (!sheetRefData.GeneralSections.Contains(name)) sheetRefData.GeneralSections.Add(name);
                        break;
                    case ViewFunctionalType.Section:
                        name = viewerN + "-" + viewerN;
                        if (!sheetRefData.Sections.Contains(name)) sheetRefData.Sections.Add(name);
                        break;
                    case ViewFunctionalType.Detail:
                        name = viewerN;
                        if (!sheetRefData.Details.Contains(name)) sheetRefData.Details.Add(name);
                        break;
                    case ViewFunctionalType.Fragment:
                        name = viewerN;
                        if (!sheetRefData.Fragments.Contains(name)) sheetRefData.Fragments.Add(name);
                        break;
                }
            }

            //Формирование текста примечания
            List<string> textRefs = new List<string>();
            foreach (string sheetN in refs.Keys)
            {
                string names = string.Empty;

                switch (refs[sheetN].GeneralSections.Count)
                {
                    case 0: break;
                    case 1: names = "Разрез " + refs[sheetN].GeneralSections.First(); break;
                    default: names = "Разрезы " + string.Join(", ", refs[sheetN].GeneralSections.OrderBy(n => n, new Sorting.SemiNumericComparer())); break;
                }

                switch (refs[sheetN].Sections.Count)
                {
                    case 0: break;
                    case 1:
                        if (refs[sheetN].GeneralSections.Count > 0)
                            names += ", сечение " + refs[sheetN].Sections.First();
                        else
                            names = "Сечение " + refs[sheetN].Sections.First();
                        break;
                    default:
                        if (refs[sheetN].GeneralSections.Count > 0)
                            names += ", сечения " + string.Join(", ", refs[sheetN].Sections.OrderBy(n => n, new Sorting.SemiNumericComparer()));
                        else
                            names = "Сечения " + string.Join(", ", refs[sheetN].Sections.OrderBy(n => n, new Sorting.SemiNumericComparer()));
                        break;
                }

                switch (refs[sheetN].Details.Count)
                {
                    case 0: break;
                    case 1: 
                        if (refs[sheetN].GeneralSections.Count > 0 || refs[sheetN].Sections.Count > 0)
                            names += ", узел " + refs[sheetN].Details.First();
                        else
                            names = "Узел " + refs[sheetN].Details.First();
                        break;
                    default:
                        if (refs[sheetN].GeneralSections.Count > 0 || refs[sheetN].Sections.Count > 0)
                            names += ", узлы " + string.Join(", ", refs[sheetN].Details.OrderBy(n => n, new Sorting.SemiNumericComparer()));
                        else
                            names = "Узлы " + string.Join(", ", refs[sheetN].Details.OrderBy(n => n, new Sorting.SemiNumericComparer()));
                        break;
                }

                switch (refs[sheetN].Fragments.Count)
                {
                    case 0: break;
                    case 1:
                        if (refs[sheetN].GeneralSections.Count > 0 || refs[sheetN].Sections.Count > 0 || refs[sheetN].Details.Count > 0)
                            names += ", фрагмент " + refs[sheetN].Fragments.First();
                        else
                            names = "Фрагмент " + refs[sheetN].Fragments.First();
                        break;
                    default:
                        if (refs[sheetN].GeneralSections.Count > 0 || refs[sheetN].Sections.Count > 0 || refs[sheetN].Details.Count > 0)
                            names += ", фрагменты " + string.Join(", ", refs[sheetN].Fragments.OrderBy(n => n, new Sorting.SemiNumericComparer()));
                        else
                            names = "Фрагменты " + string.Join(", ", refs[sheetN].Fragments.OrderBy(n => n, new Sorting.SemiNumericComparer()));
                        break;
                }

                if (!string.IsNullOrEmpty(names)) textRefs.Add(names + " cм. лист " + sheetN + ".");
            }

            //Размещение текста примечания на текущем листе
            if (textRefs.Count > 0)
            {
                TextNote textNote = (from id in vsc.Sheet.GetDependentElements(new ElementClassFilter(typeof(TextNote)))
                                     select doc.GetElement(id) as TextNote).FirstOrDefault();
                if (textNote == null) 
                {
                    XYZ placementPoint = new XYZ(-180 / 304.8, 95 / 304.8, 0);
#if R2023
                    textNote = TextNote.Create(doc, vsc.Sheet.Id, placementPoint, "Примечание", new ElementId(AnnSettings.Default.textNoteType_IntId));
#else
                    textNote = TextNote.Create(doc, vsc.Sheet.Id, placementPoint, "Примечание", new ElementId((long)AnnSettings.Default.textNoteType_IntId));
#endif
                    textNote.Text = string.Join("\n", textRefs);
                    FormattedText ft = textNote.GetFormattedText();
                    ft.SetListType(ft.AsTextRange(), ListType.ArabicNumbers);
                    textNote.SetFormattedText(ft);
                }
                else textNote.Text += "\n" + string.Join("\n", textRefs);
            }
        }

        private static void SetPMarkConstructionValue(ElementId elemId)
        {
            Element elem = doc.GetElement(elemId);
            if (elem.get_Parameter(Guid.Parse(p_Mark_Construction)) != null
                && !elem.get_Parameter(Guid.Parse(p_Mark_Construction)).IsReadOnly
                && string.IsNullOrEmpty(hostMark))
                elem.get_Parameter(Guid.Parse(p_Mark_Construction)).Set(hostMark);
        }

        private static void SetMarkForColumnOrWallContainers(Element container)
        {
            string mark = hostMark;
            if (hostMark.Split('.').Count() == 3)
                mark = hostMark.Split('.').First() + "." + hostMark.Split('.').Last();
            container.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set(mark);
        }

        private static ViewFunctionalType GetViewerType(Element viewer)
        {
            string viewName = viewer.get_Parameter(BuiltInParameter.VIEW_NAME).AsString();
            if (viewName.Contains("Разрез") || viewName.Contains("разрез")) return ViewFunctionalType.GeneralSection;
            else if (viewName.Contains("Сечение") || viewName.Contains("сечение")) return ViewFunctionalType.Section;
            else if (viewName.Contains("Узел") || viewName.Contains("узел")) return ViewFunctionalType.Detail;
            else if (viewName.Contains("Фрагмент") || viewName.Contains("фрагмент")) return ViewFunctionalType.Fragment;
            else return ViewFunctionalType.Unknow;
        }


    }
    public static class SheetEnumerator
    {
        public static int StartNumber { get; set; }
        public static string SheetSetName { get; set; }
        public static string NumberPrefix { get; set; }
        public static string NumberSuffix { get; set; }

        private static List<ViewSheet> sheets;
        private static Dictionary<ViewSheet, double> oldSheetNumbers;
        private static Dictionary<ViewSheet, List<string>> newSheetNumbers;
        private static string sheetNumberStr;
        private static double sheetNumberNum;
        private static bool result;

        public static SheetEnumeratorResponse EnumerateSheets(List<ViewSheet> selectedSheets)
        {
            sheets = selectedSheets;
            GetOldSheetNumbers();
            if (oldSheetNumbers.Count == 0) return SheetEnumeratorResponse.FailedGettingOldNumbers;
            
            sheets = sheets.OrderBy(sheet => oldSheetNumbers[sheet]).ToList();
            GetNewSheetNumbers();
            return SetNewSheetNumbers();
        }

        private static void GetOldSheetNumbers()
        {
            oldSheetNumbers = new Dictionary<ViewSheet, double>();
            foreach (ViewSheet sheet in sheets) 
            {
                sheetNumberStr = sheet.SheetNumber;

                /*if (sheetNumberStr.Split('-').Count() > 1)
                {
                    result = double.TryParse(sheetNumberStr.Split('-').ElementAt(1).Split('_').First(), out sheetNumberNum);
                    if (!result) result = double.TryParse(sheetNumberStr.Split('_').ElementAt(1).Split('∙').First(), out sheetNumberNum);
                }
                else
                {
                    result = double.TryParse(sheetNumberStr.Split('_').First(), out sheetNumberNum);
                    if (!result) result = double.TryParse(sheetNumberStr.Split('∙').First(), out sheetNumberNum);
                }*/

                result = double.TryParse(string.Join("", sheetNumberStr.Where(n => char.IsNumber(n) | n == '.')), 
                    NumberStyles.Float, CultureInfo.InvariantCulture, out sheetNumberNum);

                if (!result)
                {
                    oldSheetNumbers.Clear();
                    break;
                }
                else oldSheetNumbers.Add(sheet, sheetNumberNum);
            }
        }
        private static void GetNewSheetNumbers()
        {
            newSheetNumbers = new Dictionary<ViewSheet, List<string>>();
            for (int i = 0; i < sheets.Count; i++)
            {
                sheetNumberNum = i + StartNumber;
                sheetNumberStr = sheetNumberNum.ToString();

                if (!string.IsNullOrEmpty(NumberPrefix)) sheetNumberStr = NumberPrefix + '-' + sheetNumberStr;
                if (!string.IsNullOrEmpty(NumberSuffix)) sheetNumberStr = sheetNumberStr + '.' + NumberSuffix;

                newSheetNumbers.Add(sheets[i], new List<string> { sheetNumberNum.ToString(), sheetNumberStr });
            }
        }
        private static SheetEnumeratorResponse SetNewSheetNumbers()
        {
            try
            {
                foreach (ViewSheet sheet in sheets) sheet.SheetNumber = newSheetNumbers[sheet].Last() + "_temp";
                foreach (ViewSheet sheet in sheets)
                {
                    sheet.SheetNumber = newSheetNumbers[sheet].Last();
                    sheet.get_Parameter(new Guid(p_TitleBlock_SheetNumber)).Set(newSheetNumbers[sheet].First());
                }
                return SheetEnumeratorResponse.OK;
            }
            catch { return SheetEnumeratorResponse.FailedSettingNewNumbers; }
        }
    }
}
