using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.DB.Visual;
using Autodesk.Revit.UI;
using RevitOSA.Caching.ElementCaching;
using RevitOSA.FunctionalBase.Tools;
using RevitOSA.Properties;
using RevitOSA.Resources;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using static RevitOSA.Resources.RevitParameters;

using Document = Autodesk.Revit.DB.Document;
using ElementParametersAssistant = RevitOSA.FunctionalBase.Tools.ElementParametersAssistant;
using ModelSettings = RevitOSA.Properties.Modelling;

namespace RevitOSA.FunctionalBase.Modelling
{
    public static class LintelUtils
    {
        private static Document doc;
        private static LintelElementData lintelElementData;

        public static List<Family> families;
        public static List<FamilySymbol> defaultlintelSyms;

        public static FamilySymbol GetOrCreateLintelElementType(Document document, LintelElementData led)
        {
            doc = document;
            lintelElementData = led;
            FamilySymbol linetelElementType = null;

            if (families == null) GetFamiliesAndDefaultFamilyTypes();
            int i = -1;
            switch (lintelElementData.Section)
            {
                case CrossSectionType.Bar: i = 1; break;
                case CrossSectionType.Rebar: i = 2; break;
                case CrossSectionType.Corner: i = 3; break;
                case CrossSectionType.CornerMirrored: i = 3; break;
            }

            if (i != -1 && families[i] != null)
            {
                linetelElementType = (from id in families[i].GetFamilySymbolIds()
                                          where (doc.GetElement(id) as FamilySymbol).get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString() == lintelElementData.TypeName
                                          select doc.GetElement(id) as FamilySymbol).FirstOrDefault();
                if (linetelElementType == null)
                {
                    linetelElementType = (FamilySymbol)defaultlintelSyms[i].Duplicate(lintelElementData.TypeName);
                    doc.Regenerate();
                    if (linetelElementType != null) FillParametersForCreatedLintelElementType(linetelElementType);
                }

                AssociateMatarialParWithGlobalPar(linetelElementType);
            }
            return linetelElementType;
        }
        public static FamilySymbol GetLintelType(Document doc, VoidCache voidCache)
        {
            if (defaultlintelSyms == null) GetFamiliesAndDefaultFamilyTypes();
            List<FamilySymbol> existLintelSyms = (from id in families[0].GetFamilySymbolIds()
                                                  select doc.GetElement(id) as FamilySymbol).ToList();

            foreach (FamilySymbol existLintelSym in existLintelSyms)
            {
                if (existLintelSym.GetParameters("Количество перемычек").First().AsInteger() != voidCache.LintelCache.NLintelElements) continue;

                bool next = false;
                for (int i = 0; i < voidCache.LintelCache.NLintelElements; i++)
                {
                    string parName1 = FamilyStandardParameters.LintelElementTypeParameterNames[i];
                    string parName2 = FamilyStandardParameters.LintelElementPositionParameterNames[i];
                    LintelElementData lintelElementData = voidCache.LintelCache.ElementsData[i];
                    if (existLintelSym.GetParameters(parName1).First().AsElementId() != lintelElementData.Type.Id)
                    {
                        next = true;
                        break;
                    }

                    if (Math.Round(existLintelSym.GetParameters(parName2).First().AsDouble()*304.8) != Math.Round(voidCache.LintelCache.ElementsPlacementData[parName2]*304.8))
                    {
                        next = true;
                        break;
                    }
                }
                if (next) continue;

                if (voidCache.LintelCache.SectionType == CrossSectionType.Corner)
                {
                    if (Math.Round(existLintelSym.GetParameters("Пластины_Длина").First().AsDouble()*304.8) != Math.Round(voidCache.LintelCache.CornerElementsData.PlateL * 304.8)) continue;
                    if (Math.Round(existLintelSym.GetParameters("Пластины_Ширина").First().AsDouble() * 304.8) != Math.Round(voidCache.LintelCache.CornerElementsData.PlateB * 304.8)) continue;
                    if (Math.Round(existLintelSym.GetParameters("Пластины_Толщина").First().AsDouble() * 304.8) != Math.Round(voidCache.LintelCache.CornerElementsData.PlateT * 304.8)) continue;
                    if (Math.Round(existLintelSym.GetParameters("Пластины_Привязка").First().AsDouble() * 304.8) != Math.Round(voidCache.LintelCache.CornerElementsData.PlatesAlign * 304.8)) continue;
                    if (Math.Round(existLintelSym.GetParameters("Пластины_Шаг").First().AsDouble() * 304.8) != Math.Round(voidCache.LintelCache.CornerElementsData.PlatesStep * 304.8)) continue;
                    if (existLintelSym.GetParameters("Пластины_Количество").First().AsInteger() != voidCache.LintelCache.CornerElementsData.PlatesN) continue;
                }
                    
                return existLintelSym;
            }
            return null;
        }
        public static FamilySymbol CreateLintelType(Document doc, VoidCache voidCache)
        {
            if (defaultlintelSyms == null) GetFamiliesAndDefaultFamilyTypes();
            
            string lintelTypeName = GetNewLintelTypeName(voidCache.LintelCache.SectionType);
            FamilySymbol lintelType = defaultlintelSyms.First().Duplicate(lintelTypeName) as FamilySymbol;

            lintelType.GetParameters("Количество перемычек").First().Set(voidCache.LintelCache.NLintelElements);
            for (int i = 0; i < voidCache.LintelCache.NLintelElements; i++)
            {
                string parName1 = FamilyStandardParameters.LintelElementTypeParameterNames[i];
                string parName2 = FamilyStandardParameters.LintelElementPositionParameterNames[i];
                LintelElementData lintelElementData = voidCache.LintelCache.ElementsData[i];
                lintelType.GetParameters(parName1).First().Set(lintelElementData.Type.Id);
                lintelType.GetParameters(parName2).First().Set(voidCache.LintelCache.ElementsPlacementData[parName2]);
            }

            if (voidCache.LintelCache.SectionType == CrossSectionType.Corner)
            {
                lintelType.GetParameters("Пластины").First().Set(1);
                lintelType.GetParameters("Пластины_Длина").First().Set(voidCache.LintelCache.CornerElementsData.PlateL);
                lintelType.GetParameters("Пластины_Ширина").First().Set(voidCache.LintelCache.CornerElementsData.PlateB);
                lintelType.GetParameters("Пластины_Толщина").First().Set(voidCache.LintelCache.CornerElementsData.PlateT);
                lintelType.GetParameters("Пластины_Привязка").First().Set(voidCache.LintelCache.CornerElementsData.PlatesAlign);
                lintelType.GetParameters("Пластины_Шаг").First().Set(voidCache.LintelCache.CornerElementsData.PlatesStep);
                lintelType.GetParameters("Пластины_Количество").First().Set(voidCache.LintelCache.CornerElementsData.PlatesN);
            }

            doc.Regenerate();

            if (lintelType.get_Parameter(new Guid(p_Mark_Construction)) != null) lintelType.get_Parameter(new Guid(p_Mark_Construction)).Set(lintelTypeName);
            if (lintelType.get_Parameter(new Guid(p_Identity_Name)) != null) lintelType.get_Parameter(new Guid(p_Identity_Name)).Set("Перемычка");
            if (lintelType.get_Parameter(new Guid(p_Identity_SheetReference)) != null) lintelType.get_Parameter(new Guid(p_Identity_SheetReference)).Set("");




            doc.Regenerate();

            return lintelType;
        }
        public static List<LintelElementData> GetAvailableBarData(Document document)
        {
            doc = document;
            List<LintelElementData> availabeBarData = new List<LintelElementData>();
            if (families == null) GetFamiliesAndDefaultFamilyTypes();
            List<FamilySymbol> barSyms = (from id in families[1].GetFamilySymbolIds()
                                       select doc.GetElement(id) as FamilySymbol).ToList();

            foreach (FamilySymbol barSym in barSyms)
            {
                int key = (int)Math.Round(barSym.GetParameters("Высота").First().AsDouble() * 304.8);

                if (barSym.GetParameters("Материал перемычек") != null && barSym.GetParameters("Материал перемычек").Count() > 0)
                {
                    Parameter par = barSym.GetParameters("Материал перемычек").First();
                    if (par.AsElementId() != ElementId.InvalidElementId)
                    {
                        string materialName = doc.GetElement(par.AsElementId()).Name;
                        if (materialName != null && (materialName.Contains("Керамзитобетон") || materialName.Contains("Газобетон")))
                            key = (int)(key + Math.Round(barSym.GetParameters("Ширина").First().AsDouble() * 304.8)*Math.Pow(10, 3));
                    }
                }
                
                LintelElementData barData = new LintelElementData()
                {
                    TypeName = barSym.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString(),
                    L = barSym.GetParameters("Длина").First().AsDouble(),
                    T = barSym.GetParameters("Ширина").First().AsDouble(),
                    H = barSym.GetParameters("Высота").First().AsDouble(),                    
                    LsupportMin = (int)SerialElementsData.LintelSectionTypes[key][1] / 304.8
                };
                availabeBarData.Add(barData);
            }
            return availabeBarData;
        }

        private static void GetFamiliesAndDefaultFamilyTypes()
        {
            families = new List<Family>();
            List<int> familyIntIds = new List<int> 
            {
                ModelSettings.Default.lintelFamily_IntId,
                ModelSettings.Default.lintelElementBarFamily_IntId,
                ModelSettings.Default.lintelElementRebarFamily_IntId,
                ModelSettings.Default.lintelElementCornerFamily_IntId
            };
            foreach (int familyIntId in familyIntIds)
            {
                if (ModelSettings.Default.lintelFamily_IntId != -1)
#pragma warning disable CS0618 // Тип или член устарел
                    families.Add(doc.GetElement(new ElementId(familyIntId)) as Family);
#pragma warning restore CS0618 // Тип или член устарел
                else
                    families.Add(null);
            };
            defaultlintelSyms = new List<FamilySymbol>();
            foreach (Family family in families)
            {
                ElementId id = family.GetFamilySymbolIds().FirstOrDefault();
                if (id != null) defaultlintelSyms.Add(doc.GetElement(id) as FamilySymbol);
                else defaultlintelSyms.Add(null);
            }
        }
        private static void FillParametersForCreatedLintelElementType(FamilySymbol linetelElementType)
        {
            linetelElementType.Activate();

            if (linetelElementType.get_Parameter(new Guid(p_Identity_Name)) != null)
                linetelElementType.get_Parameter(new Guid(p_Identity_Name)).Set(lintelElementData.ScheduleName);

            if (lintelElementData.Section == CrossSectionType.Bar
                & (lintelElementData.TypeName.Contains("L=") || lintelElementData.TypeName.Contains("ПБк")))
            {
                if (linetelElementType.GetParameters("Высота_Ручной ввод").Count > 0)
                    linetelElementType.GetParameters("Высота_Ручной ввод").First().Set(lintelElementData.H);
                if (linetelElementType.GetParameters("Длина_Ручной ввод").Count > 0)
                    linetelElementType.GetParameters("Длина_Ручной ввод").First().Set(lintelElementData.L);
                if (linetelElementType.GetParameters("Ширина_Ручной ввод").Count > 0)
                    linetelElementType.GetParameters("Ширина_Ручной ввод").First().Set(lintelElementData.T);
            }

            if (lintelElementData.Section == CrossSectionType.Corner
                || lintelElementData.Section == CrossSectionType.CornerMirrored)
            {
                if (linetelElementType.GetParameters("hw").Count > 0)
                    linetelElementType.GetParameters("hw").First().Set(lintelElementData.H);
                if (linetelElementType.GetParameters("bf").Count > 0)
                    linetelElementType.GetParameters("bf").First().Set(lintelElementData.H);
                if (linetelElementType.GetParameters("t").Count > 0)
                    linetelElementType.GetParameters("t").First().Set(lintelElementData.T);
                if (linetelElementType.GetParameters("Длина").Count > 0)
                    linetelElementType.GetParameters("Длина").First().Set(lintelElementData.L);
            }

            if (lintelElementData.Section == CrossSectionType.CornerMirrored)
                if (linetelElementType.GetParameters("Зеркально").Count > 0)
                    linetelElementType.GetParameters("Зеркально").First().Set(1);

            if (lintelElementData.Section == CrossSectionType.Rebar)
            {
                if (linetelElementType.GetParameters("Длина").Count > 0)
                    linetelElementType.GetParameters("Длина").First().Set(lintelElementData.L);
                if (linetelElementType.get_Parameter(new Guid(p_Dims_Diameter)) != null)
                    linetelElementType.get_Parameter(new Guid(p_Dims_Diameter)).Set(lintelElementData.T);
            }
        }
        private static string GetNewLintelTypeName(CrossSectionType lintelSectionType)
        {
            string name = "ПР-";
            switch (lintelSectionType)
            {
                case CrossSectionType.Bar:
                    if (lintelElementData.MaterialName != null && lintelElementData.MaterialName.Contains("Керамзитобетон")) name = "ПРк-";
                    else name = "ПРб-"; 
                    break;
                case CrossSectionType.Rebar: name = "ПРа-"; break;
                case CrossSectionType.Corner: name = "ПРу-"; break;
            }
            List<double> lintelTypeOrderNs = (from id in families[0].GetFamilySymbolIds()
                                              where (doc.GetElement(id) as FamilySymbol).get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString().StartsWith(name)
                                              && double.TryParse((doc.GetElement(id) as FamilySymbol).get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString().Split('-').Last(), out _)
                                              select double.Parse((doc.GetElement(id) as FamilySymbol).get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString().Split('-').Last())).ToList();
            if (lintelTypeOrderNs.Count > 0)
            {
                int maxOrderN = (int)lintelTypeOrderNs.Max();
                name += (maxOrderN + 1).ToString();
            }
            else name += "1";
            return name;
        }

        private static void AssociateMatarialParWithGlobalPar(FamilySymbol linetelElementType)
        {
            ElementId globalMaterialParId1 = (from id in GlobalParametersManager.GetAllGlobalParameters(doc)
                                              where (doc.GetElement(id) as GlobalParameter).Name == "Материал_Перемычки_Брусковые_Тип 1"
                                              select id).FirstOrDefault();
            ElementId globalMaterialParId2 = (from id in GlobalParametersManager.GetAllGlobalParameters(doc)
                                              where (doc.GetElement(id) as GlobalParameter).Name == "Материал_Перемычки_Брусковые_Тип 2"
                                              select id).FirstOrDefault();
            List<Parameter> materialParameters = linetelElementType.GetParameters("Материал перемычек").ToList();

            if (materialParameters.Count > 0 && materialParameters.First().GetAssociatedGlobalParameter() == ElementId.InvalidElementId)
            {
                string typeName = linetelElementType.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString();
                if (typeName.Contains("ПБк")) materialParameters.First().AssociateWithGlobalParameter(globalMaterialParId1);
                else linetelElementType.GetParameters("Материал перемычек").First().AssociateWithGlobalParameter(globalMaterialParId2);
            }
        }
    }

    public static class ElementTransfer
    {
        private static Document doc;
        private static List<RevitLinkInstance> links;
        private static SlabCache targetSlabCache;
        private static WallCache targetWallCache;

        private static List<SlabCache> sourceSlabCaches;
        private static List<WallCache> sourceWallCaches;

        public static FilteredElementCollector linkCollector;
        public static Dictionary<ElementId, List<ElementId>> allLinkedSlabIds;
        public static Dictionary<ElementId, List<ElementId>> allLinkedWallIds;
        

        public static void ExtractSlabVoidsFromLink(Floor slab)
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
        }

        public static void ExtractWallVoidsFromLink(Wall wall)
        {
            GetLinks(wall);
            if (links != null && links.Count > 0)
            {
                List<FamilyInstance> targetVoids = new List<FamilyInstance>();
                targetWallCache = new WallCache(wall);

                if (allLinkedWallIds == null) GetAllLinkedWallIds();

                foreach (RevitLinkInstance link in links)
                {
                    Document linkDoc = link.GetLinkDocument();
                    targetWallCache.Geom.GetSolidData(linkDoc);
                    ElementFilter filter = new ElementIntersectsSolidFilter(targetWallCache.Geom.Solid);
                    List<WallCache> linkedWallCaches = (from elem in new FilteredElementCollector(linkDoc, allLinkedWallIds[link.Id]).WherePasses(filter).ToElements()
                                                        where elem is Wall
                                                        select new WallCache(elem as Wall)).ToList();
                    if (linkedWallCaches != null && linkedWallCaches.Count > 0)
                    {
                        Level targetVoidLvl = doc.GetElement(targetWallCache.Geom.LvlIds.Bot) as Level;
                        List<VoidCache> sourceVoidCaches = new List<VoidCache>();
                        GetSourceWallCaches(linkedWallCaches);
                        foreach (WallCache sourceWallCache in sourceWallCaches)
                            sourceVoidCaches.AddRange((from id in sourceWallCache.Wall.FindInserts(false, false, false, false)
                                                where linkDoc.GetElement(id) is FamilyInstance
                                                && (linkDoc.GetElement(id) as FamilyInstance).Host.Id == sourceWallCache.Wall.Id
                                                select new VoidCache(linkDoc.GetElement(id) as FamilyInstance)).ToList());

                        foreach (VoidCache vCache in sourceVoidCaches)
                        {
                            XYZ insertPoint = GeometryTools.ConvertPointToCurrentDocCoordinateSystem(doc, link, vCache.Geom.Origins.CenterMiddleBottom);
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
                                targetOpening.get_Parameter(new Guid(p_Dims_Width))?.Set(vCache.Geom.Dims.B);

                                targetVoids.Add(targetOpening);
                            }
                            else if (vCache.Elem.Category.BuiltInCategory == BuiltInCategory.OST_Doors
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
                doc.Regenerate();
                foreach (Element elem in targetVoids)
                {
                    elem.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).Set(RevitWorksets.RC_WallsAndColumns_Concrete);
                    ElementParametersAssistant.InheritValuesFromHost(wall, elem, true);
                }
            }
        }

        private static void GetLinks(Element elem)
        {
            doc = elem.Document;
            if (linkCollector == null) linkCollector = new FilteredElementCollector(doc).OfClass(typeof(RevitLinkInstance));

            foreach (string sheetSetName in new List<string> { "АС", "АР", "AS", "AR" })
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
                    List<Solid> linkedWallSolids = SolidUtils.SplitVolumes(linkedWallCache.Geom.Solid).ToList();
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

    public static class ElementGeometryModifying
    {
        public static void CutByConcreteInserts(Element host)
        {
            if (InstanceVoidCutUtils.CanBeCutWithVoid(host))
            {
                Document doc = host.Document;
                List<FamilyInstance> cis = new ExtractingTools.ConcreteInsertExtractor(doc, host).ToElements();
                foreach (FamilyInstance ci in cis)
                {
                    bool condition1 = InstanceVoidCutUtils.IsVoidInstanceCuttingElement(ci);
                    bool condition2 = !InstanceVoidCutUtils.InstanceVoidCutExists(host, ci);
                    if (condition1 && condition2) InstanceVoidCutUtils.AddInstanceVoidCut(doc, host, ci);
                }
            }           
        }

        public static void CutByScrewsInConnection(Element host)
        {
            Document doc = host.Document;
            List<FamilyInstance> connections = ExtractingTools.SteelExtractor.GetSteelConnections(host).Cast<FamilyInstance>().ToList();
            foreach (FamilyInstance connection in connections)
            {
                bool condition1 = InstanceVoidCutUtils.IsVoidInstanceCuttingElement(connection);
                bool condition2 = !InstanceVoidCutUtils.InstanceVoidCutExists(host, connection);
                if (condition1 && condition2) InstanceVoidCutUtils.AddInstanceVoidCut(doc, host, connection);
            }
        }

        public static void UncutByInstances(Element host)
        {
            Document doc = host.Document;
            List<FamilyInstance> cuttingFIs = (from id in InstanceVoidCutUtils.GetCuttingVoidInstances(host)
                                               where InstanceVoidCutUtils.InstanceVoidCutExists(host, doc.GetElement(id))
                                               select doc.GetElement(id) as FamilyInstance).ToList();
            foreach (FamilyInstance fi in cuttingFIs) InstanceVoidCutUtils.RemoveInstanceVoidCut(doc, host, fi);
        }
    }
}
