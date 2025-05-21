using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using RevitOSA.CoreMain.Selection;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

#if COMPANY_FP
using RevitOSA.CoreSettings.ResourcesFP;
using static RevitOSA.CoreSettings.ResourcesFP.RevitParameters;

#elif COMPANY_OLP
using RevitOSA.CoreSettings.ResourcesOLP;
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;

#else
#endif

using VoidCache = RevitOSA.ExeTransferTools.Caching.VoidCache;
using ElementParametersAssistant = RevitOSA.CoreMain.Assistants.ElementParametersAssistant;
using ModelSettings = RevitOSA.CoreSettings.Properties.Modelling;
using RevitOSA.Forms;

namespace RevitOSA.ExeTransferTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class ExtractVoidsFromLink : IExternalCommand
    {
        private static Document doc;
        private static List<RevitLinkInstance> links;
        private static SlabCache targetSlabCache;
        private static WallCache targetWallCache;

        private static List<SlabCache> sourceSlabCaches;
        private static List<WallCache> sourceWallCaches;

        private static Transform transform;

        public static FilteredElementCollector linkCollector;
        public static Dictionary<ElementId, List<ElementId>> allLinkedSlabIds;
        public static Dictionary<ElementId, List<ElementId>> allLinkedWallIds;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
    
            InputData inputData = new(commandData);
            if (inputData.SelectedElemIds.Count > 0) SetElemIds.HostsFromSelection(inputData);
            else try { SetElemIds.HostsByUser(inputData); }
                catch { return Result.Cancelled; }

            if (inputData.SelectedElemIds.Count > 0)
            {
                ElementTransferSettingsForm selectFamsForm = new(inputData.Doc);
                if (selectFamsForm.ShowDialog() == System.Windows.Forms.DialogResult.Cancel)
                    return Result.Cancelled;

                linkCollector = null;
                allLinkedWallIds = null;
                allLinkedSlabIds = null;

                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureOpt);

                    tx.Start("RevitOSA: Трансфер отверстий из связанных моделей АС, АР");
                    foreach (ElementId id in inputData.SelectedElemIds)
                    {
                        Element elem = inputData.Doc.GetElement(id);
                        if (elem is Wall) ExtractWallVoidsFromLink(elem as Wall);
                        //if (elem is Floor) ExtractSlabVoidsFromLink(elem as Floor);
                    }
                    tx.Commit();
                }
            }
            return Result.Succeeded;
        }

        /*public static void ExtractSlabVoidsFromLink(Floor slab)
        {
            GetLinks(slab);
            if (links != null && links.Count > 0)
            {
                List<FamilyInstance> targetVoids = new List<FamilyInstance>();
                targetSlabCache = new SlabCache(slab);

                if (allLinkedSlabIds == null) GetAllLinkedSlabIds();
                foreach (RevitLinkInstance link in links)
                {
                    Document linkDoc = link.GetLinkDocument();
                    targetSlabCache.Geom.GetSolidData(linkDoc);
                    ElementFilter filter = new ElementIntersectsSolidFilter(targetSlabCache.Geom.Solid);
                    List<SlabCache> linkedSlabCaches = (from elem in new FilteredElementCollector(linkDoc, allLinkedSlabIds[link.Id]).WherePasses(filter).ToElements()
                                                        where elem is Floor
                                                        select new SlabCache(elem as Floor)).ToList();

                    if (linkedSlabCaches != null && linkedSlabCaches.Count > 0)
                    {
                        Level targetVoidLvl = doc.GetElement(targetSlabCache.Geom.LvlIds.Base) as Level;
                        List<VoidCache> sourceVoidCaches = new List<VoidCache>();
                        GetSourceSlabCaches(linkedSlabCaches);
                        foreach (SlabCache sourceSlabCache in sourceSlabCaches)
                            sourceVoidCaches.AddRange((from id in sourceSlabCache.Slab.FindInserts(false, false, false, false)
                                                       where linkDoc.GetElement(id) is FamilyInstance
                                                       && (linkDoc.GetElement(id) as FamilyInstance).Host.Id == sourceSlabCache.Slab.Id
                                                       select new VoidCache(linkDoc.GetElement(id) as FamilyInstance)).ToList());

                        foreach (VoidCache vCache in sourceVoidCaches)
                        {
                            XYZ insertPoint = GeometryTools.ConvertPointToCurrentDocCoordinateSystem(doc, link, vCache.Geom.Origins.CenterMiddleMiddle);
                            if (vCache.Elem.get_Parameter(new Guid(p_Dims_Elevation)) != null) insertPoint += XYZ.BasisZ * vCache.Elem.get_Parameter(new Guid(p_Dims_Elevation)).AsDouble();

                            if ((vCache.ElemType.FamilyName.Contains("Отверстие")
                                || (vCache.Elem.get_Parameter(new Guid(p_Dims_Height)) != null && vCache.Elem.get_Parameter(new Guid(p_Dims_Height)) != null))
                                && ModelSettings.Default.slabOpeningFamily_IntId != -1)
                            {
                                FamilySymbol targetOpeningSym = VoidCache.GetOpeningTypeFromFamily(doc, ModelSettings.Default.slabOpeningFamily_IntId);
                                if (!targetOpeningSym.IsActive) targetOpeningSym.Activate();
                                FamilyInstance targetOpening = doc.Create.NewFamilyInstance(insertPoint, targetOpeningSym, targetSlabCache.Elem, targetVoidLvl, StructuralType.NonStructural);
                                //doc.Regenerate();

                                XYZ targetOpeningPoint = (targetOpening.Location as LocationPoint).Point;
                                //if (!targetOpeningPoint.IsAlmostEqualTo(insertPoint)) ElementTransformUtils.MoveElement(doc, targetOpening.Id, insertPoint - targetOpeningPoint);

                                targetOpening.get_Parameter(new Guid(p_Dims_Height))?.Set(vCache.Geom.Dims.H);
                                targetOpening.get_Parameter(new Guid(p_Dims_Width))?.Set(vCache.Geom.Dims.B);

                                targetVoids.Add(targetOpening);
                            }
                        }
                        break;
                    }
                }
                doc.Regenerate();
                foreach (Element elem in targetVoids)
                {
                    elem.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).Set(RevitWorksets.RC_SlabsAndBeams_Concrete);
                    ElementParametersAssistant.InheritValuesFromHost(slab, elem, true);
                }
            }
        }*/

        public static void ExtractWallVoidsFromLink(Wall wall)
        {
            GetLinks(wall);
            if (links != null && links.Count > 0)
            {
                List<FamilyInstance> targetVoids = [];
                targetWallCache = new WallCache(wall);

                if (allLinkedWallIds == null) GetAllLinkedWallIds();

                foreach (RevitLinkInstance link in links)
                {
                    Document linkDoc = link.GetLinkDocument();
                    targetWallCache.Geom.GetSolidData(linkDoc);

                    transform = Transform.CreateTranslation(BasePoint.GetProjectBasePoint(wall.Document).SharedPosition - BasePoint.GetProjectBasePoint(linkDoc).SharedPosition);
                    Solid catchSolid = SolidUtils.CreateTransformed(targetWallCache.Geom.Solid, transform);

                    //TempGraphicTools.CreateDirectShapeFromSolid(wall.Document, catchSolid);

                    ElementFilter filter = new ElementIntersectsSolidFilter(catchSolid);
                    List<WallCache> linkedWallCaches = [.. (from elem in new FilteredElementCollector(linkDoc, allLinkedWallIds[link.Id]).WherePasses(filter).ToElements()
                                                        where elem is Wall
                                                        select new WallCache(elem as Wall))];
                    if (linkedWallCaches != null && linkedWallCaches.Count > 0)
                    {
                        Level targetVoidLvl = doc.GetElement(targetWallCache.Geom.LvlIds.Bot) as Level;
                        GetSourceWallCaches(linkedWallCaches);

                        List<VoidCache> sourceVoidCaches = [];
                        foreach (WallCache sourceWallCache in sourceWallCaches)
                        {
                            List<Element> inserts = [.. sourceWallCache.Wall.FindInserts(false, false, true, false).Select(id => linkDoc.GetElement(id))];
                            sourceVoidCaches.AddRange(inserts
                                .Where(i => i is FamilyInstance && (i as FamilyInstance).Host.Id == sourceWallCache.Wall.Id)
                                .Select(i => new VoidCache(i as FamilyInstance, sourceWallCache)));

                            sourceVoidCaches.AddRange(inserts
                                .Where(i => i is Wall && (i as Wall).WallType.Kind == WallKind.Curtain)
                                .Select(i => new VoidCache(i as Wall, sourceWallCache)));
                        }

                        foreach (VoidCache vCache in sourceVoidCaches)
                        {
                            //XYZ insertPoint = GeometryTools.ConvertPointToCurrentDocCoordinateSystem(doc, link, vCache.Geom.Origins.CenterMiddleBottom);
                            
                            XYZ insertPoint = transform.Inverse.OfPoint(vCache.Geom.Origins.CenterMiddleBottom);

                            if (vCache.Elem.get_Parameter(new Guid(p_Dims_Elevation)) != null) insertPoint += XYZ.BasisZ * vCache.Elem.get_Parameter(new Guid(p_Dims_Elevation)).AsDouble();

                            if ((vCache.ElemType.FamilyName.Contains("Отверстие")
                                || (vCache.Elem.get_Parameter(new Guid(p_Dims_Height)) != null && vCache.Elem.get_Parameter(new Guid(p_Dims_Width)) != null))
                                && ModelSettings.Default.wallOpeningFamily_IntId != -1)
                            {
                                FamilySymbol targetOpeningSym = VoidCache.GetOpeningTypeFromFamily(doc, ModelSettings.Default.wallOpeningFamily_IntId);
                                if (!targetOpeningSym.IsActive) targetOpeningSym.Activate();
                                FamilyInstance targetOpening = doc.Create.NewFamilyInstance(insertPoint, targetOpeningSym, targetWallCache.Elem, targetVoidLvl, StructuralType.NonStructural);
                                doc.Regenerate();

                                XYZ targetOpeningPoint = (targetOpening.Location as LocationPoint).Point;
                                if (!targetOpeningPoint.IsAlmostEqualTo(insertPoint)) ElementTransformUtils.MoveElement(doc, targetOpening.Id, insertPoint - targetOpeningPoint);

                                targetOpening.get_Parameter(new Guid(p_Dims_Height))?.Set(vCache.Geom.Dims.H);
                                targetOpening.get_Parameter(new Guid(p_Dims_Width))?.Set(vCache.Geom.Dims.L);

                                targetVoids.Add(targetOpening);
                            }

                            else if ((vCache.Elem.Category.BuiltInCategory == BuiltInCategory.OST_Doors || vCache.Elem is Wall) 
                                    && ModelSettings.Default.doorVoidFamily_IntId != -1)
                            {
                                FamilySymbol targetVoidSym = vCache.GetVoidTypeFromFamily(doc, ModelSettings.Default.doorVoidFamily_IntId);
                                if (!targetVoidSym.IsActive) targetVoidSym.Activate();
                                FamilyInstance targetVoid = doc.Create.NewFamilyInstance(insertPoint, targetVoidSym, targetWallCache.Elem, targetVoidLvl, StructuralType.NonStructural);
                                targetVoids.Add(targetVoid);
                            }

                            else if (vCache.Elem.Category.BuiltInCategory == BuiltInCategory.OST_Windows
                                    && ModelSettings.Default.windowVoidFamily_IntId != -1)
                            {
                                FamilySymbol targetVoidSym = vCache.GetVoidTypeFromFamily(doc, ModelSettings.Default.windowVoidFamily_IntId);
                                if (!targetVoidSym.IsActive) targetVoidSym.Activate();
                                FamilyInstance targetVoid = doc.Create.NewFamilyInstance(insertPoint, targetVoidSym, targetWallCache.Elem, targetVoidLvl, StructuralType.NonStructural);
                                targetVoids.Add(targetVoid);
                            }
                        }
                        break;
                    }
                }
                //doc.Regenerate();
                foreach (Element elem in targetVoids)
                {
                    //elem.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).Set(RevitWorksets.RC_WallsAndColumns_Concrete);
                    ElementParametersAssistant.InheritValuesFromHost(wall, elem, true);
                }
            }
        }

        private static void GetLinks(Element elem)
        {
            doc = elem.Document;
            if (linkCollector == null) linkCollector = new FilteredElementCollector(doc).OfClass(typeof(RevitLinkInstance));

            foreach (string sheetSetName in new List<string> { "АС", "АР" })
            {
                links = (from link in linkCollector
                         where (link.Name.Contains(sheetSetName) && (link as RevitLinkInstance).GetLinkDocument() != null)
                         select link as RevitLinkInstance).ToList();
                if (links != null && links.Count > 0) break;
            }
        }

        private static void GetAllLinkedSlabIds()
        {
            allLinkedSlabIds = new Dictionary<ElementId, List<ElementId>>();
            foreach (RevitLinkInstance link in links)
            {
                Document linkDoc = link.GetLinkDocument();
                List<ElementId> ids = new FilteredElementCollector(linkDoc).WherePasses(StructureElementFilters.Floors).ToElementIds().ToList();
                allLinkedSlabIds.Add(link.Id, ids);
            }
        }

        private static void GetAllLinkedWallIds()
        {
            allLinkedWallIds = new Dictionary<ElementId, List<ElementId>>();
            foreach (RevitLinkInstance link in links)
            {
                Document linkDoc = link.GetLinkDocument();
                List<ElementId> ids = new FilteredElementCollector(linkDoc).WherePasses(StructureElementFilters.Walls).ToElementIds().ToList();
                allLinkedWallIds.Add(link.Id, ids);
            }
        }

        private static void GetSourceWallCaches(List<WallCache> linkedWallCaches)
        {
            sourceWallCaches = new List<WallCache>();
            List<Solid> targetSolids = SolidUtils.SplitVolumes(targetWallCache.Geom.Solid).ToList();
            foreach (Solid targetSolid in targetSolids)
            {
                List<double> checkSolidVolumes = new List<double>();
                bool failed = false;

                foreach (WallCache linkedWallCache in linkedWallCaches)
                {
                    linkedWallCache.Geom.GetSolidData();
                    List<Solid> linkedWallSolids = [.. SolidUtils.SplitVolumes(linkedWallCache.Geom.Solid).Select(s => SolidUtils.CreateTransformed(s, transform.Inverse))];
                    foreach (Solid linkedWallSolid in linkedWallSolids)
                    {
                        try
                        {
                            Solid checkSolid = BooleanOperationsUtils.ExecuteBooleanOperation(targetSolid, linkedWallSolid, BooleanOperationsType.Intersect);
                            //checkSolidVolumes.Add(checkSolid.Volume);
                            if (Math.Round(checkSolid.Volume * Math.Pow(304.8, 3)) == Math.Round(linkedWallSolid.Volume * Math.Pow(304.8, 3)))
                            {
                                sourceWallCaches.Add(linkedWallCache);
                                break;
                            }
                        }
                        catch
                        {
                            failed = true;
                            break;
                        }
                        if (failed) break;
                    }
                }
                //if (!failed) sourceWallCaches.Add(linkedWallCaches[checkSolidVolumes.IndexOf(checkSolidVolumes.Max())]);
            }
        }

        private static void GetSourceSlabCaches(List<SlabCache> linkedSlabCaches)
        {
            sourceSlabCaches = linkedSlabCaches;

            //sourceSlabCaches = new List<SlabCache>();

            /*List<Solid> targetSolids = SolidUtils.SplitVolumes(targetSlabCache.Geom.Solid).ToList();
            foreach (Solid targetSolid in targetSolids)
            {
                List<double> checkSolidVolumes = new List<double>();
                bool failed = false;

                foreach (SlabCache linkedSlabCache in linkedSlabCaches)
                {
                    linkedSlabCache.Geom.GetSolidData();
                    List<Solid> linkedSlabSolids = SolidUtils.SplitVolumes(linkedSlabCache.Geom.Solid).ToList();
                    foreach (Solid linkedSlabSolid in linkedSlabSolids)
                    {
                        try
                        {
                            Solid checkSolid = BooleanOperationsUtils.ExecuteBooleanOperation(targetSolid, linkedSlabSolid, BooleanOperationsType.Intersect);
                            if (Math.Round(checkSolid.Volume * Math.Pow(304.8, 3)) == Math.Round(linkedSlabSolid.Volume * Math.Pow(304.8, 3)))
                            {
                                sourceSlabCaches.Add(linkedSlabCache);
                                break;
                            }
                        }
                        catch
                        {
                            failed = true;
                            break;
                        }
                        if (failed) break;
                    }
                }
            }*/
        }


    }
}
