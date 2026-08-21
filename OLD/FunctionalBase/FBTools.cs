using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.DB;
using RevitOSA.Caching.ElementCaching;
using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.UI.Selection;
using System.Globalization;
using System.Resources;
using RevitOSA.Resources;
using static RevitOSA.Resources.RevitParameters;
using RevitOSA.FunctionalBase.Docs;
using RevitOSA.FunctionalBase.Reinforcement;
using RevitOSA.Caching.GeometryCaching;

using Parameter = Autodesk.Revit.DB.Parameter;
using Transform = Autodesk.Revit.DB.Transform;
using Floor = Autodesk.Revit.DB.Floor;
using Line = Autodesk.Revit.DB.Line;
using Rebar = Autodesk.Revit.DB.Structure.Rebar;
using View = Autodesk.Revit.DB.View;
using DocSettings = RevitOSA.Properties.Docs;
using DrawSettings = RevitOSA.Properties.Drawings;
using RevitOSA.Caching.DocCaching;
using static RevitOSA.Caching.ElementCaching.ScheduleCache;
using System.Text;
using System.Runtime.InteropServices;
using System.Collections;
using RevitOSA.Caching.ReinforcementCaching;
using Autodesk.Revit.DB.ExtensibleStorage;

namespace RevitOSA.FunctionalBase.Tools
{
    #region Filters
    internal static class StructureElementFilters
    {
        internal static readonly ElementFilter Floors = new LogicalAndFilter(new LogicalOrFilter(new ElementClassFilter(typeof(Floor)), new ElementClassFilter(typeof(FamilyInstance))), new ElementCategoryFilter(BuiltInCategory.OST_Floors));
        internal static readonly ElementFilter Columns = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_StructuralColumns));
        internal static readonly ElementFilter Walls = new ElementClassFilter(typeof(Wall));
        internal static readonly ElementFilter ColumnsOrWalls = new LogicalOrFilter(Columns, Walls);
        internal static readonly ElementFilter Beams = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_StructuralFraming));
        internal static readonly ElementFilter Stairs = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_Stairs));
        internal static readonly ElementFilter Foundations = new LogicalAndFilter(new ElementCategoryFilter(BuiltInCategory.OST_StructuralFoundation), new LogicalOrFilter(new ElementClassFilter(typeof(Floor)), new ElementClassFilter(typeof(FamilyInstance))));
        internal static readonly ElementFilter GMs = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_GenericModel));
        internal static readonly ElementFilter Railings = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_StairsRailing));
        internal static readonly ElementFilter Union = new LogicalOrFilter(new List<ElementFilter> { Floors, Columns, Walls, Beams, Stairs, Foundations, Railings, GMs });
    }
    internal static class RebarFilters
    {
        internal static readonly ElementFilter All = new ElementMulticlassFilter(new List<Type> { typeof(Rebar), typeof(RebarContainer), typeof(AreaReinforcement) });
        internal static readonly ElementFilter ARs = new ElementClassFilter(typeof(AreaReinforcement));
        internal static readonly ElementFilter Containers = new ElementClassFilter(typeof(RebarContainer));
        internal static readonly ElementFilter Rebars = new ElementClassFilter(typeof(Rebar));
        internal static readonly ElementFilter RebarsInSystem = new ElementClassFilter(typeof(RebarInSystem));
        internal static readonly ElementFilter RebarsExtended = new ElementMulticlassFilter(new List<Type> { typeof(Rebar), typeof(RebarInSystem) });
    }
    internal static class VoidFilters
    {
        internal static readonly ElementFilter Windows = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_Windows));
        internal static readonly ElementFilter Doors = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_Doors));
        internal static readonly ElementFilter Union = new LogicalOrFilter(new List<ElementFilter> { Windows, Doors });
    }
    internal class FamilyInstanceFilters
    {
        internal static readonly ElementFilter All = new ElementClassFilter(typeof(FamilyInstance));
    }
    #endregion

    #region Standard Data
    internal static class ProjectStandardParameters
    {
        internal static readonly List<string> RoomWallDecorAreaParameterNames = new List<string>()
        {
            pp_Decor_Wall_Area1,
            pp_Decor_Wall_Area2,
            pp_Decor_Wall_Area3,
            pp_Decor_Wall_Area4,
            pp_Decor_Wall_Area5
        };

        internal static readonly List<string> RoomWallDecorDescriptionParameterNames = new List<string>()
        {
            pp_Decor_Wall_Description1,
            pp_Decor_Wall_Description2,
            pp_Decor_Wall_Description3,
            pp_Decor_Wall_Description4,
            pp_Decor_Wall_Description5
        };
    }
    internal static class FamilyStandardParameters
    {
        internal static readonly List<string> LintelElementTypeParameterNames = new List<string>
        {
            "Перемычка 1",
            "Перемычка 2",
            "Перемычка 3",
            "Перемычка 4",
            "Перемычка 5",
            "Перемычка 6",
            "Перемычка 7",
            "Перемычка 8",
            "Перемычка 9"
        };

        internal static readonly List<string> LintelElementPositionParameterNames = new List<string>
        {
            "Перемычка 1_Привязка снаружи",
            "от 1й до 2й",
            "от 2й до 3й",
            "от 3й до 4й",
            "от 4й до 5й",
            "от 5й до 6й",
            "от 6й до 7й",
            "от 7й до 8й",
            "от 8й до 9й",
            "Перемычка 1_Смещение вниз"
        };

        internal static FamilyParameterData MassDensity = new FamilyParameterData
        {
            SourceName = "Плотность материала",
            GroupTypeId = GroupTypeId.Materials,
            SpecTypeId = SpecTypeId.MassDensity
        };
        internal static FamilyParameterData SectionArea = new FamilyParameterData
        {
            SourceName = "Площадь сечения",
            GroupTypeId = GroupTypeId.AnalysisResults,
            SpecTypeId = SpecTypeId.Area,
        };
        internal static FamilyParameterData SubComponentVisibility = new FamilyParameterData
        {
            SourceName = "Видимость деталей",
            GroupTypeId = GroupTypeId.Visibility,
            SpecTypeId = SpecTypeId.Boolean.YesNo,
        };
        internal static FamilyParameterData SubComponentMaterial = new FamilyParameterData
        {
            SourceName = "Материал деталей",
            GroupTypeId = GroupTypeId.Materials,
            SpecTypeId = SpecTypeId.Reference.Material,
        };
        internal static FamilyParameterData Material = new FamilyParameterData
        {
            SourceName = "Материал",
            GroupTypeId = GroupTypeId.Materials,
            SpecTypeId = SpecTypeId.Reference.Material
        };
        internal static FamilyParameterData Length_Nominal = new FamilyParameterData
        {
            SourceName = "Длина_Номинальная",
            GroupTypeId = GroupTypeId.Geometry,
            SpecTypeId = SpecTypeId.Length,
        };
        internal static FamilyParameterData Length_Model = new FamilyParameterData
        {
            SourceName = "Длина_Конструктивная",
            GroupTypeId = GroupTypeId.Geometry,
            SpecTypeId = SpecTypeId.Length,
        };
        internal static FamilyParameterData Width_Nominal = new FamilyParameterData
        {
            SourceName = "Ширина_Номинальная",
            GroupTypeId = GroupTypeId.Geometry,
            SpecTypeId = SpecTypeId.Length,
        };
        internal static FamilyParameterData Width_Model = new FamilyParameterData
        {
            SourceName = "Ширина_Конструктивная",
            GroupTypeId = GroupTypeId.Geometry,
            SpecTypeId = SpecTypeId.Length,
        };
        internal static FamilyParameterData Height = new FamilyParameterData
        {
            SourceName = "Высота",
            GroupTypeId = GroupTypeId.Geometry,
            SpecTypeId = SpecTypeId.Length,
        };

        private static readonly Dictionary<string, ForgeTypeId> definitionGroupTypeIds = new Dictionary<string, ForgeTypeId>
        {
            { p_Mark_Complicate_Length1, GroupTypeId.OverallLegend },
            { p_Mark_Complicate_Length2, GroupTypeId.OverallLegend },
            { p_Mark_Complicate_Length3, GroupTypeId.OverallLegend },
            { p_Mark_Complicate_Text1, GroupTypeId.OverallLegend },
            { p_Mark_Complicate_Text2, GroupTypeId.OverallLegend },
            { p_Identity_Zone, GroupTypeId.IdentityData },
            { p_Identity_Section, GroupTypeId.IdentityData },
            { p_Amount, GroupTypeId.Constraints },
            { p_Dims_InRunningMeters, GroupTypeId.Geometry },
            { p_Dims_Length, GroupTypeId.Geometry },
            { p_Mass, GroupTypeId.Data },
            { p_Mark_Construction, GroupTypeId.IdentityData },
            { p_Mark_Item, GroupTypeId.IdentityData },
            { p_Material, GroupTypeId.Materials },
            { p_Identity_Name, GroupTypeId.OverallLegend },
            { p_Identity_SheetReference, GroupTypeId.OverallLegend }
        };

        private static Dictionary<string, Definition> definitionsByGuid;

        internal static void InitializeForShared(Document doc)
        {
            DefinitionFile spf = doc.Application.OpenSharedParameterFile();
            if (spf != null && spf.Filename == "P:\\Общие параметры\\1П_Общие параметры.txt")
            {
                definitionsByGuid = AdaptUtils.GetDefinitionsByGuids(spf);
            }    
        }
        internal static FamilyParameterData GetFPDOfGuid(string guid, bool isInstance)
        {
            FamilyParameterData fpd = new FamilyParameterData();
            if (Guid.TryParse(guid, out _) && definitionsByGuid != null && definitionsByGuid.ContainsKey(guid))
            {
                fpd.ExternalDefinition = definitionsByGuid[guid] as ExternalDefinition;
                fpd.GroupTypeId = definitionGroupTypeIds[guid];
                fpd.IsInstance = isInstance;
            }
            return fpd;
        }
    }
    internal static class SerialElementsData
    {
        internal static readonly Dictionary<int, List<object>> LintelSectionTypes = new Dictionary<int, List<object>>
        {
            { 140, new List<object>()  { "2ПБ", 100, 4 } },
            { 220, new List<object>()  { "3ПБ", 170, 8 } },
            { 290, new List<object>()  { "4ПБ", 210, 8 } },
            { 90190, new List<object>()  { "1ПБк", 100, null } },
            { 190190, new List<object>()  { "2ПБк", 100, null } },
            { 200250, new List<object>()  { "ПР", 100, null } },
            { 100300, new List<object>()  { "ПР", 100, null } }
        };

        internal static readonly List<LintelElementData> LintelElements = new List<LintelElementData>
        {
            new LintelElementData
            {
                TypeName = "2ПБ10-1",
                L = 1030/304.8,
                T = 120/304.8,
                H = 140/304.8,
                LsupportMin = 100/304.8,
                MaxVoidWidth1 = 830/304.8,
                MaxVoidWidth2 = 930/304.8,
            },
            new LintelElementData
            {
                TypeName = "2ПБ13-1",
                L = 1290/304.8,
                T = 120/304.8,
                H = 140/304.8,
                LsupportMin = 100/304.8,
                MaxVoidWidth1 = 1090/304.8,
                MaxVoidWidth2 = 1190/304.8,
            },
            new LintelElementData
            {
                TypeName = "2ПБ16-2",
                L = 1550/304.8,
                T = 120/304.8,
                H = 140/304.8,
                LsupportMin = 100/304.8,
                MaxVoidWidth1 = 1350/304.8,
                MaxVoidWidth2 = 1480/304.8,
            },
            new LintelElementData
            {
                TypeName = "2ПБ17-2",
                L = 1680/304.8,
                T = 120/304.8,
                H = 140/304.8,
                LsupportMin = 100/304.8,
                MaxVoidWidth1 = 1480/304.8,
                MaxVoidWidth2 = 1580/304.8,
            },
            new LintelElementData
            {
                TypeName = "2ПБ19-3",
                L = 1940/304.8,
                T = 120/304.8,
                H = 140/304.8,
                LsupportMin = 100/304.8,
                MaxVoidWidth1 = 1740/304.8,
                MaxVoidWidth2 = 1840/304.8,
            },
            new LintelElementData
            {
                TypeName = "2ПБ22-3",
                L = 2200/304.8,
                T = 120/304.8,
                H = 140/304.8,
                LsupportMin = 100/304.8,
                MaxVoidWidth1 = 2000/304.8,
                MaxVoidWidth2 = 2100/304.8,
            },
            new LintelElementData
            {
                TypeName = "2ПБ25-3",
                L = 2460/304.8,
                T = 120/304.8,
                H = 140/304.8,
                LsupportMin = 100/304.8,
                MaxVoidWidth1 = 2260/304.8,
                MaxVoidWidth2 = 2360/304.8,
            },
            new LintelElementData
            {
                TypeName = "2ПБ26-4",
                L = 2590/304.8,
                T = 120/304.8,
                H = 140/304.8,
                LsupportMin = 100/304.8,
                MaxVoidWidth1 = 2390/304.8,
                MaxVoidWidth2 = 2490/304.8,
            },
            new LintelElementData
            {
                TypeName = "2ПБ29-4",
                L = 2850/304.8,
                T = 120/304.8,
                H = 140/304.8,
                LsupportMin = 100/304.8,
                MaxVoidWidth1 = 2650/304.8,
                MaxVoidWidth2 = 2750/304.8,
            },
            new LintelElementData
            {
                TypeName = "2ПБ30-4",
                L = 2980/304.8,
                T = 120/304.8,
                H = 140/304.8,
                LsupportMin = 150/304.8,
                MaxVoidWidth1 = 2680/304.8,
                MaxVoidWidth2 = 2830/304.8,
            },
            new LintelElementData
            {
                TypeName = "3ПБ18-8",
                L = 1810/304.8,
                T = 120/304.8,
                H = 220/304.8,
                LsupportMin = 170/304.8,
                MaxVoidWidth1 = 1470/304.8,
                MaxVoidWidth2 = 1640/304.8,
            },
            new LintelElementData
            {
                TypeName = "3ПБ21-8",
                L = 2070/304.8,
                T = 120/304.8,
                H = 220/304.8,
                LsupportMin = 170/304.8,
                MaxVoidWidth1 = 1730/304.8,
                MaxVoidWidth2 = 1900/304.8,
            },
            new LintelElementData
            {
                TypeName = "3ПБ27-8",
                L = 2720/304.8,
                T = 120/304.8,
                H = 220/304.8,
                LsupportMin = 170/304.8,
                MaxVoidWidth1 = 2380/304.8,
                MaxVoidWidth2 = 2550/304.8,
            },
            new LintelElementData
            {
                TypeName = "3ПБ30-8",
                L = 2980/304.8,
                T = 120/304.8,
                H = 220/304.8,
                LsupportMin = 210/304.8,
                MaxVoidWidth1 = 2560/304.8,
                MaxVoidWidth2 = 2770/304.8,
            },
            new LintelElementData
            {
                TypeName = "3ПБ34-4",
                L = 3370/304.8,
                T = 120/304.8,
                H = 220/304.8,
                LsupportMin = 100/304.8,
                MaxVoidWidth1 = 3170/304.8,
                MaxVoidWidth2 = 3270/304.8,
            },
            new LintelElementData
            {
                TypeName = "3ПБ36-4",
                L = 3630/304.8,
                T = 120/304.8,
                H = 220/304.8,
                LsupportMin = 100/304.8,
                MaxVoidWidth1 = 3430/304.8,
                MaxVoidWidth2 = 3530/304.8,
            },
            new LintelElementData
            {
                TypeName = "3ПБ39-8",
                L = 3890/304.8,
                T = 120/304.8,
                H = 220/304.8,
                LsupportMin = 210/304.8,
                MaxVoidWidth1 = 3470/304.8,
                MaxVoidWidth2 = 3680/304.8,
            },
            new LintelElementData
            {
                TypeName = "3ПБ13-37",
                L = 3890/304.8,
                T = 120/304.8,
                H = 220/304.8,
                LsupportMin = 170/304.8,
                MaxVoidWidth1 = 950/304.8,
                MaxVoidWidth2 = 1120/304.8,
            },
            new LintelElementData
            {
                TypeName = "3ПБ16-37",
                L = 1550/304.8,
                T = 120/304.8,
                H = 220/304.8,
                LsupportMin = 170/304.8,
                MaxVoidWidth1 = 1210/304.8,
                MaxVoidWidth2 = 1380/304.8,
            },
            new LintelElementData
            {
                TypeName = "3ПБ18-37",
                L = 1810/304.8,
                T = 120/304.8,
                H = 220/304.8,
                LsupportMin = 200/304.8,
                MaxVoidWidth1 = 1410/304.8,
                MaxVoidWidth2 = 1610/304.8,
            },
            new LintelElementData
            {
                TypeName = "4ПБ30-4",
                L = 2980/304.8,
                T = 120/304.8,
                H = 290/304.8,
                LsupportMin = 100/304.8,
                MaxVoidWidth1 = 2780/304.8,
                MaxVoidWidth2 = 2880/304.8,
            },
            new LintelElementData
            {
                TypeName = "4ПБ44-8",
                L = 4410/304.8,
                T = 120/304.8,
                H = 290/304.8,
                LsupportMin = 210/304.8,
                MaxVoidWidth1 = 3990/304.8,
                MaxVoidWidth2 = 4200/304.8,
            },
            new LintelElementData
            {
                TypeName = "4ПБ48-8",
                L = 4800/304.8,
                T = 120/304.8,
                H = 290/304.8,
                LsupportMin = 210/304.8,
                MaxVoidWidth1 = 4380/304.8,
                MaxVoidWidth2 = 4590/304.8,
            },
            new LintelElementData
            {
                TypeName = "4ПБ60-8",
                L = 5960/304.8,
                T = 120/304.8,
                H = 290/304.8,
                LsupportMin = 250/304.8,
                MaxVoidWidth1 = 5460/304.8,
                MaxVoidWidth2 = 5710/304.8,
            }
    };
    }
    #endregion

    #region Extracting
    public class Extractor
    {
        private protected Document doc;
        private protected List<Element> elems;
        private protected List<ElementId> elemIds;
        private protected FilteredElementCollector collector;
        private protected ElementFilter defaultFilter;

        public Extractor() { }
        public Extractor(Document doc)
        {
            Initialize(doc);
            collector = new FilteredElementCollector(doc).WhereElementIsNotElementType();
        }
        public Extractor(Document doc, ElementId viewId)
        {
            Initialize(doc);
            collector = new FilteredElementCollector(doc, viewId).WhereElementIsNotElementType();
        }
        public Extractor(Document doc, List<ElementId> elemSetIds)
        {
            Initialize(doc);
            collector = new FilteredElementCollector(doc, elemSetIds).WhereElementIsNotElementType();
        }
        public Extractor(Document doc, AssemblyInstance ai)
        {
            Initialize(doc);
            collector = new FilteredElementCollector(doc, ai.GetMemberIds()).WhereElementIsNotElementType();
        }
        public Extractor(Document doc, Solid solid)
        {
            Initialize(doc);
            ElementFilter filter = new ElementIntersectsSolidFilter(solid);
            collector = new FilteredElementCollector(doc).WherePasses(filter).WhereElementIsNotElementType();
        }
        public Extractor(Document doc, List<ElementId> elemSetIds, Solid solid)
        {
            Initialize(doc);
            ElementFilter filter = new ElementIntersectsSolidFilter(solid);
            collector = new FilteredElementCollector(doc, elemSetIds).WherePasses(filter).WhereElementIsNotElementType();
        }

        private protected void Initialize(Document doc)
        {
            this.doc = doc;
            defaultFilter = StructureElementFilters.Union;
            elems = new List<Element>();
            elemIds = new List<ElementId>();
        }
        private protected void SetDefaultFilter(ElementFilter filter)
        {
            defaultFilter = filter;
            collector.WherePasses(defaultFilter);
        }
        private protected List<string> GetMaterialNames(Element elem)
        {
            List<string> materialNames = new List<string>();
            if (elem is HostObject)
            {
                HostObjAttributes elemType = doc.GetElement(elem.GetTypeId()) as HostObjAttributes;
                if ((elemType is WallType && (elemType as WallType).Kind != WallKind.Curtain) || elemType is FloorType)
                {
                    CompoundStructure cs = elemType.GetCompoundStructure();
                    foreach (CompoundStructureLayer layer in cs.GetLayers())
                    {
                        if (doc.GetElement(layer.MaterialId) is Material material)
                            materialNames.Add(material.Name);
                        else continue;
                    }
                }
            }
            else if (elem is FamilyInstance)
            {
                Parameter materialParameter3 = null;
                if ((elem as FamilyInstance).Symbol.GetParameters("1П_Материал").Count > 0) materialParameter3 = (elem as FamilyInstance).Symbol.GetParameters("1П_Материал")[0];
                Parameter materialParameter4 = null;
                if (elem.GetParameters("1П_Материал").Count > 0) materialParameter4 = elem.GetParameters("1П_Материал")[0];
                List<Parameter> materialParameters = new List<Parameter>()
                    {
                        (elem as FamilyInstance).Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_MATERIAL_PARAM),
                        (elem as FamilyInstance).get_Parameter(BuiltInParameter.STRUCTURAL_MATERIAL_PARAM),
                        materialParameter3,
                        materialParameter4
                    };
                foreach (Parameter materialParameter in materialParameters)
                {
                    if (materialParameter != null && materialParameter.AsElementId() != ElementId.InvalidElementId)
                    {
                        ElementId materialId = materialParameter.AsElementId();
                        Material material = doc.GetElement(materialId) as Material;
                        materialNames.Add(material.Name);
                        break;
                    }
                }
            }
            return materialNames;
        }

        public List<Element> ToElements() { return elems; }
        public List<ElementId> ToElementIds() { return elemIds; }
    }
    public static class ExtractingTools
    {
        #region Reinforcement caches
        public static List<RebarCache> ExtractRCs(Document doc, List<ElementId> elemIds)
        {
            List<int> allRebarIdIntegerValues = new List<int>();
            foreach (ElementId id in elemIds)
            {
                Element elem = doc.GetElement(id);
#if R2023
                if (elem is Rebar) allRebarIdIntegerValues.Add(id.IntegerValue);
#else
                if (elem is Rebar) allRebarIdIntegerValues.Add((int)id.Value);
#endif
                else if (elem is AssemblyInstance)
                {
#if R2023
                    List<int> subRebarIdIntegerValues = (from subId in (elem as AssemblyInstance).GetMemberIds()
                                                        where RebarFilters.Rebars.PassesFilter(doc, subId)
                                                        select subId.IntegerValue).ToList();
#else
                    List<int> subRebarIdIntegerValues = (from subId in (elem as AssemblyInstance).GetMemberIds()
                                                         where RebarFilters.Rebars.PassesFilter(doc, subId)
                                                         select (int)subId.Value).ToList();
#endif
                    allRebarIdIntegerValues.AddRange(subRebarIdIntegerValues);

                    List<ElementId> subRebarContainerIds = (from subId in (elem as AssemblyInstance).GetMemberIds()
                                                            where RebarFilters.Containers.PassesFilter(doc, subId)
                                                            select subId).ToList();
                    foreach (ElementId containerId in subRebarContainerIds)
#if R2023
                        allRebarIdIntegerValues.AddRange(from subId in RebarContainerAssistant.Disassemble(doc, new List<ElementId> { containerId }, false)
                                                         select subId.IntegerValue);
#else
                        allRebarIdIntegerValues.AddRange(from subId in RebarContainerAssistant.Disassemble(doc, new List<ElementId> { containerId }, false)
                                                         select (int)subId.Value);
#endif
                }
                else
                {
#if R2023
                    List<int> subRebarIdIntegerValues = (from subId in elem.GetDependentElements(RebarFilters.Rebars)
                                             select subId.IntegerValue).ToList();
#else
                    List<int> subRebarIdIntegerValues = (from subId in elem.GetDependentElements(RebarFilters.Rebars)
                                                         select (int)subId.Value).ToList();
#endif
                    allRebarIdIntegerValues.AddRange(subRebarIdIntegerValues);

                    List<ElementId> subRebarContainerIds = (from subId in elem.GetDependentElements(RebarFilters.Containers)
                                                            select subId).ToList();
                    foreach (ElementId containerId in subRebarContainerIds)
#if R2023
                        allRebarIdIntegerValues.AddRange(from subId in RebarContainerAssistant.Disassemble(doc, new List<ElementId> { containerId }, false)
                                                         select subId.IntegerValue);
#else
                        allRebarIdIntegerValues.AddRange(from subId in RebarContainerAssistant.Disassemble(doc, new List<ElementId> { containerId }, false)
                                                         select (int)subId.Value);
#endif
                }
            }
            allRebarIdIntegerValues = allRebarIdIntegerValues.Distinct().ToList();
#if R2023
            List<RebarCache> RPs = (from intId in allRebarIdIntegerValues
                                    select new RebarCache(doc.GetElement(new ElementId(intId)) as Rebar)).ToList();
#else
            List<RebarCache> RPs = (from intId in allRebarIdIntegerValues
                                    select new RebarCache(doc.GetElement(new ElementId((long)intId)) as Rebar)).ToList();
#endif
            return RPs;
        }
        public static List<RebarContainerCache> ExtractRCCs(Document doc, List<ElementId> elemIds)
        {
            List<RebarContainer> allContainers = new List<RebarContainer>();
            ElementFilter containerFilter = new ElementClassFilter(typeof(RebarContainer));
            foreach (ElementId id in elemIds)
            {
                Element elem = doc.GetElement(id);
                if (elem is RebarContainer) allContainers.Add(elem as RebarContainer);
                else if (elem is AssemblyInstance)
                {
                    AssemblyInstance ai = elem as AssemblyInstance;
                    List<Element> subElems = new List<Element>();
                    foreach (ElementId subId in ai.GetMemberIds()) { subElems.Add(doc.GetElement(subId)); };
                    List<RebarContainer> subContainers = new List<RebarContainer>();
                    foreach (Element subElem in subElems) { subContainers.Add(subElem as RebarContainer); };
                    allContainers.AddRange(subContainers);
                }
                else
                {
                    List<RebarContainer> subContainers = new List<RebarContainer>();
                    foreach (ElementId subId in elem.GetDependentElements(containerFilter)) { subContainers.Add(doc.GetElement(subId) as RebarContainer); };
                    allContainers.AddRange(subContainers);
                }
            }

            List<RebarContainerCache> RCPs = new List<RebarContainerCache>();
            foreach (RebarContainer container in allContainers) { RCPs.Add(new RebarContainerCache(container)); }
            return RCPs;
        }
        #endregion

        /*public static Wall GetMainWallFromView(ViewCache vp)
        {
            foreach (Element elem in vp.Collectors.Walls)
            {
                WallCache wCache = new WallCache(elem);
                wCache.Geom.GetSolidData();
                Solid solid = wCache.Geom.Solid;
                List<FamilyInstance> openings = wCache.Geom.GetOpenings();
                foreach ( double i in new List<double> { -0.25, 0, 0.25 } )
                {
                    Transform transform = Transform.CreateTranslation(vp.Dirs.X * vp.CropBox.Dims.L * i);
                    Curve line = vp.CropBox.Lines.CentroidDepth.CreateTransformed(transform);
                    List<ElementFilter> filters = new List<ElementFilter>();
                    for (int j = 0; j < 10; j++) filters.Add(new BoundingBoxContainsPointFilter(line.Evaluate(j * 0.1, true)));
                    ElementFilter filter = new LogicalOrFilter(filters);
                    if (solid.IntersectWithCurve(line, null).ToList().Count > 0
                        || (from opening in openings where filter.PassesFilter(opening) select openings).ToList().Count > 0)
                        return wCache.Elem as Wall;
                }
            }
            return null;
        }*/

        #region Elements
        public static List<ElementId> ExtractFamilyInstanceSubComponents(Document doc, FamilyInstance sourceInst)
        {
            /*List<ElementId> primarySubComponentIds = sourceInst.GetSubComponentIds().ToList();
            List<ElementId> subComponentIds = primarySubComponentIds;
            int beforeCount = subComponentIds.Count;
            int afterCount = subComponentIds.Count;
            foreach (ElementId subId in primarySubComponentIds)
            {
                while (beforeCount < afterCount)
                {

                }
            }*/

            List<ElementId> subComponentIds = sourceInst.GetSubComponentIds().ToList();
            int i = 0;
            while (i < subComponentIds.Count)
            {
                FamilyInstance subComponent = doc.GetElement(subComponentIds[i]) as FamilyInstance;
                List<ElementId> additionalSubComponentIds = subComponent.GetSubComponentIds().ToList();
                subComponentIds.AddRange(additionalSubComponentIds);
                i++;
            }
            return subComponentIds;
        }
        public static Dictionary<Group, CICache> ExtractCIGroupsDict(View view)
        {
            Document doc = view.Document;
            Dictionary<Group, CICache> ciGroupsDict = new Dictionary<Group, CICache>();
            List<Group> ciGroups = (from elem in new FilteredElementCollector(doc, view.Id).OfClass(typeof(Group))
                                    where (elem as Group).GroupType.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_MARK).AsString().Contains("ГЗД")
                                    select elem as Group).ToList();
            ElementFilter filter = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new VisibleInViewFilter(doc, view.Id));
            foreach (Group ciGroup in ciGroups)
            {
                FamilyInstance visibleCI = (from id in ciGroup.GetMemberIds()
                                            where filter.PassesFilter(doc.GetElement(id))
                                            select doc.GetElement(id) as FamilyInstance).FirstOrDefault();
                if (visibleCI != null) ciGroupsDict.Add(ciGroup, new CICache(visibleCI));
            }
            return ciGroupsDict;
        }
        #endregion

        #region Materials
        public static List<string> GetMaterialNames(Element elem)
        {
            Document doc = elem.Document;
            List<string> materialNames = new List<string>();
            if (elem is HostObject)
            {
                HostObjAttributes elemType = doc.GetElement(elem.GetTypeId()) as HostObjAttributes;
                if ((elemType is WallType && (elemType as WallType).Kind != WallKind.Curtain) || elemType is FloorType)
                {
                    CompoundStructure cs = elemType.GetCompoundStructure();
                    foreach (CompoundStructureLayer layer in cs.GetLayers())
                    {
                        Material material = doc.GetElement(layer.MaterialId) as Material;
                        materialNames.Add(material.Name);
                    }
                }
            }
            else if (elem is FamilyInstance)
            {
                Parameter materialParameter3 = null;
                if ((elem as FamilyInstance).Symbol.GetParameters("1П_Материал").Count > 0) materialParameter3 = (elem as FamilyInstance).Symbol.GetParameters("1П_Материал")[0];
                if (materialParameter3 == null && (elem as FamilyInstance).Symbol.GetParameters("Материал").Count > 0)
                    materialParameter3 = (elem as FamilyInstance).Symbol.GetParameters("Материал")[0];

                Parameter materialParameter4 = null;
                if (elem.GetParameters("1П_Материал").Count > 0) materialParameter4 = elem.GetParameters("1П_Материал")[0];
                if (materialParameter4 == null && elem.GetParameters("Материал").Count > 0)
                    materialParameter4 = elem.GetParameters("Материал")[0];

                List<Parameter> materialParameters = new List<Parameter>()
                    {
                        (elem as FamilyInstance).Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_MATERIAL_PARAM),
                        (elem as FamilyInstance).get_Parameter(BuiltInParameter.STRUCTURAL_MATERIAL_PARAM),
                        materialParameter3,
                        materialParameter4
                    };
                foreach (Parameter materialParameter in materialParameters)
                {
                    if (materialParameter != null && materialParameter.AsElementId() != ElementId.InvalidElementId)
                    {
                        ElementId materialId = materialParameter.AsElementId();
                        Material material = doc.GetElement(materialId) as Material;
                        materialNames.Add(material.Name);
                        break;
                    }
                }
            }
            return materialNames;
        }
        public static List<Material> GetMaterials(Element elem)
        {
            Document doc = elem.Document;
            List<Material> materials = new List<Material>();
            if (elem is HostObject)
            {
                HostObjAttributes elemType = doc.GetElement(elem.GetTypeId()) as HostObjAttributes;
                if ((elemType is WallType && (elemType as WallType).Kind != WallKind.Curtain) || elemType is FloorType)
                {
                    CompoundStructure cs = elemType.GetCompoundStructure();
                    foreach (CompoundStructureLayer layer in cs.GetLayers())
                    {
                        Material material = doc.GetElement(layer.MaterialId) as Material;
                        materials.Add(material);
                    }
                }
            }
            else if (elem is FamilyInstance)
            {
                Parameter materialParameter3 = null;
                if ((elem as FamilyInstance).Symbol.GetParameters("1П_Материал").Count > 0) materialParameter3 = (elem as FamilyInstance).Symbol.GetParameters("1П_Материал")[0];
                Parameter materialParameter4 = null;
                if (elem.GetParameters("1П_Материал").Count > 0) materialParameter4 = elem.GetParameters("1П_Материал")[0];
                List<Parameter> materialParameters = new List<Parameter>()
                    {
                        (elem as FamilyInstance).Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_MATERIAL_PARAM),
                        (elem as FamilyInstance).get_Parameter(BuiltInParameter.STRUCTURAL_MATERIAL_PARAM),
                        materialParameter3,
                        materialParameter4
                    };
                foreach (Parameter materialParameter in materialParameters)
                {
                    if (materialParameter != null && materialParameter.AsElementId() != ElementId.InvalidElementId)
                    {
                        ElementId materialId = materialParameter.AsElementId();
                        Material material = doc.GetElement(materialId) as Material;
                        materials.Add(material);
                        break;
                    }
                }
            }
            return materials;
        }
        #endregion

        #region Caches
        public static List<VoidCache> ExtractVoidCaches(Element elem)
        {
            Document doc = elem.Document;
            List<VoidCache> voidCaches = new List<VoidCache>();
            switch (elem.GetType().Name)
            {
                case "Wall":
                    Wall wall = elem as Wall;
                    voidCaches = (from id in wall.FindInserts(false, false, false, false)
                                  where doc.GetElement(id) is FamilyInstance
                                  && (doc.GetElement(id) as FamilyInstance).Host.Id == wall.Id
                                  select new VoidCache(doc.GetElement(id))).ToList();
                    break;
                case "Floor":
                    Floor slab = elem as Floor;
                    voidCaches = (from id in slab.FindInserts(false, false, false, false)
                                  where doc.GetElement(id) is FamilyInstance
                                  && (doc.GetElement(id) as FamilyInstance).Host.Id == slab.Id
                                  select new VoidCache(doc.GetElement(id))).ToList();
                    break;
            }
            return voidCaches;
        }
        public static List<GridCache> GetNearestGridCaches(GridCache sourceGC)
        {
            Document doc = sourceGC.Grid.Document;
            List<GridCache> nearGPs = new List<GridCache>() { null, null };
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(Grid));

            List<GridCache> otherGCs = (from elem in collector.Excluding(new List<ElementId> { sourceGC.Grid.Id })
                                        where ((elem as Grid).Curve as Line).Direction.IsAlmostEqualTo(sourceGC.Dirs.X)
                                        || ((elem as Grid).Curve as Line).Direction.IsAlmostEqualTo(-sourceGC.Dirs.X)
                                        select new GridCache(elem as Grid)).ToList();

            List<Plane> planes = (from gp in otherGCs select gp.CenterPlane).ToList();
            List<XYZ> points = new List<XYZ>();
            foreach (Plane plane in planes)
            {
                plane.Project(sourceGC.Centers[0], out UV uv, out double dst);
                points.Add(plane.Origin + plane.XVec * uv.U + plane.YVec * uv.V);
            }
            List<XYZ> dirs = new List<XYZ> { -sourceGC.Dirs.Y, sourceGC.Dirs.Y };
            List<Line> rays = (from dir in dirs select Line.CreateBound(sourceGC.Centers[0], sourceGC.Centers[0] + 100000 * dir)).ToList();

            for (int i = 0; i < 2; i++)
            {
                List<double> projectPars = (from point in points select Math.Round(rays[i].Project(point).Parameter, 5)).ToList();
                List<double> dsts = (from dst in projectPars where dst > 0 select dst).ToList();
                if (dsts.Count > 0)
                {
                    nearGPs[i] = otherGCs[projectPars.IndexOf(dsts.Min())];
                    nearGPs[i].RayWhereGridHasBeenCatchedDir = rays[i].Direction.Normalize();
                }
            }
            return nearGPs;
        }
        public static List<RebarHostCache> GetNearestHostCaches(GeometryCache geomCache, List<PlanarFace> faces, Side side, double dst)
        {
            Document doc = geomCache.Elem.Document;
            List<RebarHostCache> hostCaches = new List<RebarHostCache>();
            ElementFilter lvlFilter = null;
            switch (side)
            {
                case Side.Bottom: lvlFilter = new ElementLevelFilter(geomCache.LvlIds.Bot); break;
                case Side.Top: lvlFilter = new ElementLevelFilter(geomCache.LvlIds.Top); break;
            }
            List<ElementFilter> filters = new List<ElementFilter>
            {
                new LogicalOrFilter(new List<ElementFilter> { StructureElementFilters.ColumnsOrWalls, StructureElementFilters.Floors, StructureElementFilters.Beams }),
                lvlFilter,
            };
            ElementFilter filter = new LogicalAndFilter(filters);
            FilteredElementCollector collector = new FilteredElementCollector(doc).WherePasses(filter);

            foreach (PlanarFace face in faces) 
                hostCaches.AddRange(from elem in GetAttachedElements(face, collector, dst)
                                    select GetHostCache(elem));
            return hostCaches;
        }
        public static List<SlabCache> GetNearestSlabCaches(GeometryCache geomCache, Side side)
        {
            Document doc = geomCache.Elem.Document;
            List<SlabCache> slabCaches = new List<SlabCache>();
            ElementFilter filter;
            switch (side)
            {
                case Side.Bottom: filter = new ElementLevelFilter(geomCache.LvlIds.Bot); break;
                case Side.Top: filter = new ElementLevelFilter(geomCache.LvlIds.Top); break;
                default: return slabCaches;
            }
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(Floor)).WherePasses(filter);
		    foreach (Element elem in collector)
            {
                SlabCache slabCache = new SlabCache(elem as Floor);
                switch (side)
                {
                    case Side.Bottom:
                        slabCache.GetSupportLines(geomCache, Side.Top);
                        if (slabCache.SupportLines.AllTop.Count > 0) slabCaches.Add(slabCache);
                        break;
                    case Side.Top:
                        slabCache.GetSupportLines(geomCache, Side.Bottom);
                        if (slabCache.SupportLines.AllBottom.Count > 0) slabCaches.Add(slabCache);
                        break;
                }
            }
            return slabCaches;
        }
        public static List<WallCache> GetNearestWallCaches(GeometryCache geomCache, Side side)
        {
            Document doc = geomCache.Elem.Document;
            List<WallCache> wallCaches = new List<WallCache>();
            Transform transform0;
            List<XYZ> points;

            switch (side)
            {
                case Side.Bottom:
                    transform0 = Transform.CreateTranslation(-geomCache.Dirs.Z * 500 / 304.8);
                    points = new List<XYZ>
                    {
                        transform0.OfPoint(geomCache.Origins.CenterStartBottom),
                        transform0.OfPoint(geomCache.Origins.CenterEndBottom)
                    };
                    break;
                case Side.Top:
                    transform0 = Transform.CreateTranslation(geomCache.Dirs.Z * 500 / 304.8);
                    points = new List<XYZ>
                    {
                        transform0.OfPoint(geomCache.Origins.CenterStartTop),
                        transform0.OfPoint(geomCache.Origins.CenterEndTop)
                    };
                    break;
                default: return wallCaches;
            }

            Transform transform1 = Transform.CreateTranslation(-geomCache.Dirs.Z * 10 / 304.8);
            Transform transform2 = Transform.CreateTranslation(geomCache.Dirs.Z * 10 / 304.8);

            ElementFilter filter1 = StructureElementFilters.Walls;
            points = points.OrderBy(p => p, new Sorting.XYZCoordsComparer()).ToList();
            Outline outline = new Outline(transform1.OfPoint(points.First()), transform2.OfPoint(points.Last()));
            ElementFilter filter2 = new BoundingBoxIntersectsFilter(outline);
            ElementFilter filter = new LogicalAndFilter(filter1, filter2);
            FilteredElementCollector collector = new FilteredElementCollector(doc).WherePasses(filter);
            Line cutLine = geomCache.Lines.CenterBot.CreateTransformed(transform0) as Line;
            
            foreach (Element elem in collector)
            {
                WallCache wallCache = new WallCache(elem as Wall);
                if (wallCache.Geom.Solid == null) wallCache.Geom.GetSolidData();
                List<Curve> spotLines = wallCache.Geom.Solid.IntersectWithCurve(cutLine, null).ToList();
                if (spotLines.Count > 0)
                {
                    if (geomCache is GeometryWallCache || geomCache is GeometryColumnCache)
                    {
                        if (wallCache.Geom.Dirs.X.IsAlmostEqualTo(geomCache.Dirs.X) || wallCache.Geom.Dirs.X.IsAlmostEqualTo(-geomCache.Dirs.X))
                            wallCaches.Add(wallCache);
                    }
                    else wallCaches.Add(wallCache);
                }
            }
            return wallCaches;
        }
        public static List<ColumnCache> GetNearestColumnCaches(GeometryCache geomCache, Side side)
        {
            Document doc = geomCache.Elem.Document;
            List<ColumnCache> colCaches = new List<ColumnCache>();
            Transform transform0;
            List<XYZ> points;

            switch (side)
            {
                case Side.Bottom:
                    transform0 = Transform.CreateTranslation(-geomCache.Dirs.Z * 500 / 304.8);
                    points = new List<XYZ>
                    {
                        transform0.OfPoint(geomCache.Origins.CenterStartBottom),
                        transform0.OfPoint(geomCache.Origins.CenterEndBottom)
                    };
                    break;
                case Side.Top:
                    transform0 = Transform.CreateTranslation(geomCache.Dirs.Z * 500 / 304.8);
                    points = new List<XYZ>
                    {
                        transform0.OfPoint(geomCache.Origins.CenterStartTop),
                        transform0.OfPoint(geomCache.Origins.CenterEndTop)
                    };
                    break;
                default: return colCaches;
            }

            Transform transform1 = Transform.CreateTranslation(-geomCache.Dirs.Z * 10 / 304.8);
            Transform transform2 = Transform.CreateTranslation(geomCache.Dirs.Z * 10 / 304.8);

            ElementFilter filter1 = StructureElementFilters.Columns;
            points = points.OrderBy(p => p, new Sorting.XYZCoordsComparer()).ToList();
            Outline outline = new Outline(transform1.OfPoint(points.First()), transform2.OfPoint(points.Last()));
            ElementFilter filter2 = new BoundingBoxIntersectsFilter(outline);
            ElementFilter filter = new LogicalAndFilter(filter1, filter2);
            FilteredElementCollector collector = new FilteredElementCollector(doc).WherePasses(filter);
            Line cutLine = geomCache.Lines.CenterBot.CreateTransformed(transform0) as Line;

            foreach (Element elem in collector)
            {
                ColumnCache colCache = new ColumnCache(elem);
                if (colCache.Geom.Solid == null) colCache.Geom.GetSolidData();
                List<Curve> spotLines = colCache.Geom.Solid.IntersectWithCurve(cutLine, null).ToList();
                if (spotLines.Count > 0)
                {
                    if (geomCache is GeometryWallCache || geomCache is GeometryColumnCache)
                    {
                        if (colCache.Geom.Dirs.X.IsAlmostEqualTo(geomCache.Dirs.X) || colCache.Geom.Dirs.X.IsAlmostEqualTo(-geomCache.Dirs.X))
                            colCaches.Add(colCache);
                    }
                    else colCaches.Add(colCache);
                }
            }
            return colCaches;
        }
        public static List<WallCache.IntersectionCache> GetWallIntersectionCaches(GeometryWallCache geomWallCache)
        {
            // Инициализация
            Document doc = geomWallCache.Elem.Document;
            List<WallCache.IntersectionCache> intersectionCaches = new List<WallCache.IntersectionCache>();
            List<ElementFilter> filters = new List<ElementFilter>
            {
                StructureElementFilters.ColumnsOrWalls,
                new ElementLevelFilter(geomWallCache.LvlIds.Bot),
            };
            ElementFilter filter = new LogicalAndFilter(filters);
            FilteredElementCollector collector = new FilteredElementCollector(doc).WherePasses(filter);

            // Поиск примыкающих элементов и точек пересечений
            if (geomWallCache.Solid == null) geomWallCache.GetSolidData();
            List<GeometryCache> allAttachedGeomCaches = new List<GeometryCache>();
            Dictionary <XYZ, XYZ> intersectionOriginsData = new Dictionary<XYZ, XYZ>();
            foreach (PlanarFace face in geomWallCache.Faces.SideLong)
            {
                List<GeometryCache> attachedGeomCaches = (from elem in GetAttachedElements(face, collector, 10/304.8)
                                                          select GetGeometryCache(elem)).ToList();
                allAttachedGeomCaches.AddRange(attachedGeomCaches);
                Plane plane = geomWallCache.UnboundFaces.Center;
                foreach (GeometryCache attachedGeomCache in attachedGeomCaches)
                {
                    plane.Project(attachedGeomCache.Origins.CenterMiddleBottom, out UV uv, out _);
                    XYZ origin = new XYZ(plane.Origin.X + uv.U, plane.Origin.Y + uv.V, geomWallCache.Dims.ZBot);
                    if (!intersectionOriginsData.Keys.Contains(origin)) intersectionOriginsData.Add(origin, face.FaceNormal);
                }
            }
            foreach (PlanarFace face in geomWallCache.Faces.SideShort)
            {
                List<GeometryCache> attachedGeomCaches = (from elem in GetAttachedElements(face, collector, 10/304.8)
                                                          select GetGeometryCache(elem)).ToList();
                allAttachedGeomCaches.AddRange(attachedGeomCaches);
                foreach (GeometryCache attachedGeomCache in attachedGeomCaches)
                {
                    XYZ origin = face.Project(attachedGeomCache.Origins.CenterMiddleBottom).XYZPoint;
                    if (!intersectionOriginsData.Keys.Contains(origin)) intersectionOriginsData.Add(origin, face.FaceNormal);
                }
            }   
                
            // Сбор данных по пересечниям
            foreach (XYZ origin in intersectionOriginsData.Keys)
            {
                List<XYZ> points = new List<XYZ>
                {
                    origin - GeometryTools.VecABS(intersectionOriginsData[origin]) * 10 / 304.8,
                    origin + GeometryTools.VecABS(intersectionOriginsData[origin]) * 10 / 304.8 + geomWallCache.Dirs.Z * geomWallCache.Dims.H
                };
                Outline outline = new Outline(points.First(), points.Last());
                filter = new BoundingBoxIntersectsFilter(outline);
                List<GeometryCache> attachedGeometryCaches = (from geomCache in allAttachedGeomCaches
                                                              where filter.PassesFilter(geomCache.Elem)
                                                              select geomCache).ToList();
                intersectionCaches.Add(new WallCache.IntersectionCache(geomWallCache, attachedGeometryCaches, origin));
            }
            return intersectionCaches;
        }
        public static List<WallCache.EndCache> GetWallEndCaches(GeometryWallCache geomWallCache)
        {
            Document doc = geomWallCache.Elem.Document;
            List<WallCache.EndCache> endCaches = new List<WallCache.EndCache> { null, null };
            List<ElementFilter> filters = new List<ElementFilter>
            {
                StructureElementFilters.ColumnsOrWalls,
                new ElementLevelFilter(geomWallCache.LvlIds.Bot),
            };
            ElementFilter filter = new LogicalAndFilter(filters);
            FilteredElementCollector collector = new FilteredElementCollector(doc).WherePasses(filter);
            List<XYZ> endPoints = new List<XYZ>
            {
                geomWallCache.Origins.CenterStartBottom,
                geomWallCache.Origins.CenterEndBottom
            };
            List<int> tokens = new List<int> { 1, -1 };
            for (int i = 0; i < 2; i++)
            {
                filters = new List<ElementFilter>
                {
                    new BoundingBoxContainsPointFilter(endPoints[i] + geomWallCache.Dirs.X * 10 / 304.8 * tokens[i] - geomWallCache.Dirs.Y * (geomWallCache.Dims.T / 2 + 10 / 304.8) + geomWallCache.Dirs.Z * 10 / 304.8),
                    new BoundingBoxContainsPointFilter(endPoints[i] + geomWallCache.Dirs.X * 10 / 304.8 * tokens[i] + geomWallCache.Dirs.Y * (geomWallCache.Dims.T / 2 + 10 / 304.8) + geomWallCache.Dirs.Z * 10 / 304.8),
                    new BoundingBoxContainsPointFilter(endPoints[i] - geomWallCache.Dirs.X * 10 / 304.8 * tokens[i] - geomWallCache.Dirs.Y * (geomWallCache.Dims.T / 2 + 10 / 304.8) + geomWallCache.Dirs.Z * 10 / 304.8),
                    new BoundingBoxContainsPointFilter(endPoints[i] - geomWallCache.Dirs.X * 10 / 304.8 * tokens[i] + geomWallCache.Dirs.Y * (geomWallCache.Dims.T / 2 + 10 / 304.8) + geomWallCache.Dirs.Z * 10 / 304.8)
                };
                ElementFilter filter1 = new LogicalOrFilter(filters[0], filters[1]);
                ElementFilter filter2 = new LogicalOrFilter(filters[2], filters[3]);

                List<Element> attachedElements = (from elem in collector
                                                  where filter1.PassesFilter(elem)
                                                  || filter2.PassesFilter(elem)
                                                  select elem).ToList();
                if (attachedElements.Count > 0)
                {
                    XYZ origin = endPoints[i];
                    XYZ xDir = geomWallCache.Dirs.X * tokens[i];
                    WallCache.EndCache endCache = new WallCache.EndCache(geomWallCache, origin, xDir);
                }
            };
            return endCaches;
        }
        public static List<VoidCache> GetEqualUpperVoids(VoidCache voidCache)
        {
            List<VoidCache> equalUpperVoidAtEnds = new List<VoidCache>() { null, null };
            List<XYZ> checkPoints1 = new List<XYZ>
            {
                voidCache.Geom.Origins.CenterStartBottom,
                voidCache.Geom.Origins.CenterEndBottom
            };
            List<WallCache> upperWallCaches = GetNearestHostCaches(voidCache.HostCache.Geom, voidCache.HostCache.Geom.Faces.Top, Side.Top, 500 / 304.8).OfType<WallCache>().ToList();
            foreach ( WallCache upperWallCache in upperWallCaches) 
            {
                List<VoidCache> upperVoidCaches = ExtractVoidCaches(upperWallCache.Elem);
                foreach (VoidCache upperVoidCache in upperVoidCaches)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        List<XYZ> checkPoints2 = new List<XYZ>
                        {
                            upperVoidCache.Geom.Origins.CenterStartBottom,
                            upperVoidCache.Geom.Origins.CenterEndBottom
                        };
                        Line checkLine = Line.CreateBound(checkPoints1[i], checkPoints2[i]);
                        if (GeometryTools.VecABS(checkLine.Direction).IsAlmostEqualTo(GeometryTools.VecABS(voidCache.Geom.Dirs.Z)))
                            equalUpperVoidAtEnds[i] = upperVoidCache;
                    }
                    if (!equalUpperVoidAtEnds.Contains(null)) break;
                }
            }
            return equalUpperVoidAtEnds;
        }
        public static RebarHostCache GetHostCache(Element elem)
        {
            if (StructureElementFilters.Walls.PassesFilter(elem))
                return new WallCache(elem as Wall);
            else if (StructureElementFilters.Columns.PassesFilter(elem))
                return new ColumnCache(elem as FamilyInstance);
            else if (StructureElementFilters.Floors.PassesFilter(elem))
                return new SlabCache(elem as Floor);
            else if (StructureElementFilters.Beams.PassesFilter(elem))
                return new BeamCache(elem as FamilyInstance);
            else
                return null;
        }

        private static List<Element> GetAttachedElements(PlanarFace face, FilteredElementCollector collector, double dst)
        {
            Solid catchSolid = GeometryCreationUtilities.CreateExtrusionGeometry(face.GetEdgesAsCurveLoops(), face.FaceNormal, dst);
            ElementFilter secondaryFilter = new ElementIntersectsSolidFilter(catchSolid);
            List<Element> attachedElems = (from elem in collector
                                    where secondaryFilter.PassesFilter(elem)
                                    select elem).ToList();
            return attachedElems;
        }

        private static GeometryCache GetGeometryCache(Element elem)
        {
            if (StructureElementFilters.Walls.PassesFilter(elem))
                return new GeometryWallCache(elem as Wall);
            else if (StructureElementFilters.Columns.PassesFilter(elem))
                return new GeometryColumnCache(elem as FamilyInstance);
            else if (StructureElementFilters.Floors.PassesFilter(elem))
                return new GeometrySlabCache(elem as Floor);
            else if (StructureElementFilters.Beams.PassesFilter(elem))
                return new GeometryBeamCache(elem as FamilyInstance);
            else
                return null;
        }
        #endregion

        #region Extractors
        public class ConcreteExtractor
        {
            private Document doc;
            private static List<Element> elems;
            private static List<ElementId> elemIds;
            private static FilteredElementCollector collector;
            private static ElementFilter defaultFilter;
            
            public ConcreteExtractor(Document doc)
            {
                Initialize(doc, true);
                foreach (Element elem in collector) CheckAndAddConcrete(elem);
            }
            public ConcreteExtractor(Document doc, ElementId viewId)
            {
                Initialize(doc, false);
                collector = new FilteredElementCollector(doc, viewId).WherePasses(defaultFilter).WhereElementIsNotElementType();
                foreach (Element elem in collector) CheckAndAddConcrete(elem);
            }
            public ConcreteExtractor(Document doc, List<ElementId> elemSetIds)
            {
                Initialize(doc, false);
                collector = new FilteredElementCollector(doc, elemSetIds).WherePasses(defaultFilter).WhereElementIsNotElementType();
                foreach (Element elem in collector) CheckAndAddConcrete(elem);
            }
            public ConcreteExtractor(Document doc, AssemblyInstance ai)
            {
                Initialize(doc, false);
                collector = new FilteredElementCollector(doc, ai.GetMemberIds()).WherePasses(defaultFilter).WhereElementIsNotElementType();
                foreach (Element elem in collector) CheckAndAddConcrete(elem);
            }
            public ConcreteExtractor(Document doc, Solid solid)
            {
                Initialize(doc, false);
                defaultFilter = new ElementIntersectsSolidFilter(solid);
                collector = new FilteredElementCollector(doc).WherePasses(defaultFilter);
                foreach (Element elem in collector) CheckAndAddConcrete(elem);
            }
            public ConcreteExtractor(Document doc, Solid solid, ElementFilter filter)
            {
                Initialize(doc, false);
                defaultFilter = new LogicalAndFilter(filter, new ElementIntersectsSolidFilter(solid));
                collector = new FilteredElementCollector(doc).WherePasses(defaultFilter);
                foreach (Element elem in collector) CheckAndAddConcrete(elem);
            }
            public ConcreteExtractor(Document doc, ElementFilter filter)
            {
                Initialize(doc, false);
                collector = new FilteredElementCollector(doc).WherePasses(filter).WhereElementIsNotElementType();
                foreach (Element elem in collector) CheckAndAddConcrete(elem);
            }

            private void Initialize(Document doc, bool setDefaultCollector)
            {
                this.doc = doc;
                defaultFilter = StructureElementFilters.Union;
                elems = new List<Element>();
                elemIds = new List<ElementId>();
                if (setDefaultCollector) collector = new FilteredElementCollector(doc).WherePasses(defaultFilter).WhereElementIsNotElementType();
            }
            
            private void CheckAndAddConcrete(Element elem)
            {
                List<string> materialNames = GetMaterialNames(elem);
                foreach (string materialName in materialNames)
                {
                    if (materialName.StartsWith("Бетон"))
                    {
                        elems.Add(elem);
                        elemIds.Add(elem.Id);
                        break;
                    }
                }
            }

            public static bool IsConcrete(Element elem)
            {
                List<string> materialNames = GetMaterialNames(elem);
                foreach (string materialName in materialNames)
                    if (materialName.StartsWith("Бетон")) return true;
                return false;
            }

            public List<Element> ToElements() { return elems; }
            public List<ElementId> ToElementIds() { return elemIds; }
            public List<ElementId> ToFloorIds() { return new FilteredElementCollector(doc, elemIds).WherePasses(StructureElementFilters.Floors).ToElementIds().ToList(); }
            public List<ElementId> ToColumnIds() { return new FilteredElementCollector(doc, elemIds).WherePasses(StructureElementFilters.Columns).ToElementIds().ToList(); }
            public List<ElementId> ToWallIds() { return new FilteredElementCollector(doc, elemIds).WherePasses(StructureElementFilters.Walls).ToElementIds().ToList(); }
            public List<ElementId> ToBeamIds() { return new FilteredElementCollector(doc, elemIds).WherePasses(StructureElementFilters.Beams).ToElementIds().ToList(); }
            public List<ElementId> ToStairIds() { return new FilteredElementCollector(doc, elemIds).WherePasses(StructureElementFilters.Stairs).ToElementIds().ToList(); }
            public List<ElementId> ToFoundationIds() { return new FilteredElementCollector(doc, elemIds).WherePasses(StructureElementFilters.Foundations).ToElementIds().ToList(); }
            public List<ElementId> ToGMIds() { return new FilteredElementCollector(doc, elemIds).WherePasses(StructureElementFilters.GMs).ToElementIds().ToList(); }
        }
        public class ConcreteInsertExtractor
        {
            private static List<FamilyInstance> cis;
            private static List<ElementId> ciIds;
            private static FilteredElementCollector collector;
            private static readonly ElementFilter instanceFilter = new LogicalAndFilter(
                new ElementClassFilter(typeof(FamilyInstance)),
                new LogicalOrFilter(new ElementCategoryFilter(BuiltInCategory.OST_GenericModel),
                                    new ElementCategoryFilter(BuiltInCategory.OST_StructConnections)));
            
            public ConcreteInsertExtractor(Document doc)
            {
                Initialize(doc, true);
                foreach (Element elem in collector) CheckAndAddConcreteInsert(elem);
            }
            public ConcreteInsertExtractor(Document doc, Element host)
            {
                Initialize(doc, true);
                foreach (Element elem in collector)
                {
                    if ((elem as FamilyInstance).Host != null
                        && (elem as FamilyInstance).Host.Id == host.Id)
                        CheckAndAddConcreteInsert(elem);
                }
            }
            public ConcreteInsertExtractor(Document doc, ElementId viewId)
            {
                Initialize(doc, false);
                collector = new FilteredElementCollector(doc, viewId).WherePasses(instanceFilter);
                foreach (Element elem in collector) CheckAndAddConcreteInsert(elem);
            }
            public ConcreteInsertExtractor(Document doc, AssemblyInstance ai)
            {
                Initialize(doc, false);
                collector = new FilteredElementCollector(doc, ai.GetMemberIds()).WherePasses(instanceFilter);
                foreach (Element elem in collector) CheckAndAddConcreteInsert(elem);
            }

            private static void Initialize(Document doc, bool setDefaultCollector)
            {
                cis = new List<FamilyInstance>();
                ciIds = new List<ElementId>();
                if (setDefaultCollector) collector = new FilteredElementCollector(doc).WherePasses(instanceFilter);
            }
            public static bool CheckAndAddConcreteInsert(Element elem)
            {
                FamilyInstance inst = elem as FamilyInstance;
                if (IsConcreteInsert(inst))
                {
                    cis.Add(inst);
                    ciIds.Add(inst.Id);
                    return true;
                }
                else return false;
            }

            public static bool IsConcreteInsert(Element elem)
            {
                if (elem is FamilyInstance)
                {
                    FamilyInstance inst = elem as FamilyInstance;
                    bool condition1 = inst.Symbol.FamilyName.StartsWith("220_");
                    bool condition2 = inst.Symbol.FamilyName.StartsWith("261_Монтажная петля");
                    if (condition1 || condition2) return true;
                }
                return false;
            }

            public List<FamilyInstance> ToElements() { return cis; }
            public List<ElementId> ToElementIds() { return ciIds; }
        }
        public class VoidExtractor : Extractor
        {
            public VoidExtractor(Document doc) : base(doc) 
            { 
                SetDefaultFilter(VoidFilters.Union);
                elems = collector.ToElements().ToList();
                elemIds = collector.ToElementIds().ToList();
            }
            public VoidExtractor(Document doc, ElementId viewId) : base(doc, viewId) 
            { 
                SetDefaultFilter(VoidFilters.Union);
                elems = collector.ToElements().ToList();
                elemIds = collector.ToElementIds().ToList();
            }
            public VoidExtractor(Document doc, List<ElementId> elemSetIds) : base(doc, elemSetIds) 
            { 
                SetDefaultFilter(VoidFilters.Union);
                elems = collector.ToElements().ToList();
                elemIds = collector.ToElementIds().ToList();
            }
            public VoidExtractor(Document doc, AssemblyInstance ai) : base(doc, ai)
            { 
                SetDefaultFilter(VoidFilters.Union);
                elems = collector.ToElements().ToList();
                elemIds = collector.ToElementIds().ToList();
            }
            public VoidExtractor(Wall wall)
            {
                doc = wall.Document;
                SetDefaultFilter(VoidFilters.Union);
                elemIds = wall.FindInserts(false, false, false, false).ToList();
                elems =(from id in elemIds
                        select doc.GetElement(id)).ToList();
            }
        }
        public class ReinforcementExtractor
        {

        }
        public class PartitionExtractor : Extractor
        {
            public PartitionExtractor(Document doc, Solid solid) : base(doc, solid) 
            {
                SetDefaultFilter(StructureElementFilters.Walls);
                foreach (Element elem in collector) CheckAndAddPartition(elem);
            }
            public PartitionExtractor(Document doc, List<ElementId> elemSetIds, Solid solid) : base(doc, elemSetIds, solid)
            {
                SetDefaultFilter(StructureElementFilters.Walls);
                foreach (Element elem in collector) CheckAndAddPartition(elem);
            }

            private void CheckAndAddPartition(Element elem)
            {
                List<string> materialNames = GetMaterialNames(elem);
                foreach (string materialName in materialNames)
                {
                    if (materialName.StartsWith("Кирпич") || materialName.StartsWith("Газобетон") || materialName.StartsWith("Керамзит") || materialName.StartsWith("Пазогребнеевые плиты"))
                    {
                        elems.Add(elem);
                        elemIds.Add(elem.Id);
                        break;
                    }
                }
            }
        }
        public class SteelExtractor
        {
            private static Document doc;
            private static List<Element> elems;
            private static FilteredElementCollector collector;

            public static bool IsSteel(Element elem)
            {
                List<string> materialNames = GetMaterialNames(elem);
                foreach (string materialName in materialNames)
                    if (materialName.StartsWith("С245")) return true;
                return false;
            }

            public static List<Element> GetSteelConnections(Element elem)
            {
                doc = elem.Document;
                ElementFilter filter = new ElementIntersectsElementFilter(elem);
                collector = new FilteredElementCollector(doc).OfClass(typeof(FamilyInstance)).OfCategory(BuiltInCategory.OST_GenericModel)
                    .WherePasses(filter);
                elems = (from inst in collector.Cast<FamilyInstance>()
                         where inst.Symbol.get_Parameter(BuiltInParameter.SYMBOL_FAMILY_NAME_PARAM).AsString().StartsWith("30")
                         select inst as Element).ToList();
                return elems; 
            }
        }
        #endregion
    }
    #endregion

    #region ElementTools
    public static class AssemblyTools
    {
        internal static List<ElementId> ExistAssemblyTypeIds;
        internal static List<string> ExistAssemblyTypeNames;
        private static Document doc;
        private static ResourceSet markDescriptions;
        private static List<int> userWorksetIntIds;
        private static readonly List<string> userWorkserSuffixes = new List<string>{ "Сборки", "Бетон", "Армирование", "Закладные" };


        public static AssemblyInstance CreateAIFromFamilyInstanceComponents(FamilyInstance sourceInst)
        {
            doc = sourceInst.Document;
            List<ElementId> memberIds = ExtractingTools.ExtractFamilyInstanceSubComponents(doc, sourceInst);
            if (memberIds.Count > 0)
            {
                ElementId categoryId = doc.GetElement(memberIds[0]).Category.Id;
                AssemblyInstance ai = AssemblyInstance.Create(doc, memberIds, categoryId);
                return ai;
            }
            else return null;
        }
        public static AssemblyInstance CreateAIFromFamilyInstanceWithAttachedComponents(FamilyInstance sourceInst)
        {
            doc = sourceInst.Document;
            ElementId categoryId = sourceInst.Category.Id;
            AssemblyInstance ai = AssemblyInstance.Create(doc, new List<ElementId> { sourceInst.Id }, categoryId);
            if (ai != null)
            {
                Solid sourceSolid = GeometryTools.GetSolid(sourceInst, false);

                if (sourceSolid != null)
                {
                    Transform sourceTransform = sourceInst.GetTransform();
                    List<Transform> scaleTransforms = new List<Transform> { sourceTransform.ScaleBasis(1.05), sourceTransform.ScaleBasis(0.95) };
                    List<ElementFilter> filters = new List<ElementFilter>();
                    foreach (Transform scaleTransform in scaleTransforms)
                    {
                        Solid catchSolid = SolidUtils.CreateTransformed(sourceSolid, scaleTransform);
                        GeometryTools.Translation translation = new GeometryTools.Translation(sourceInst, catchSolid);
                        List<Transform> transforms = new List<Transform> { translation.AsTransform() };
                        transforms.AddRange(translation.AsRotationTransforms());

                        foreach (Transform transform in transforms) 
                            catchSolid = SolidUtils.CreateTransformed(catchSolid, transform);

                        ProgrammingServices.TempGraphicTools.CreateDirectShapeFromSolid(doc, catchSolid);

                        filters.Add(new ElementIntersectsSolidFilter(catchSolid));
                    }

                    ElementFilter filter = new LogicalOrFilter(filters);

                    FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(FamilyInstance)).WherePasses(filter);
                    List<ElementId> attachedComponentIds = (from subInst in collector.Cast<FamilyInstance>()
                                                            where subInst.Symbol.get_Parameter(BuiltInParameter.ALL_MODEL_MODEL).AsString() != "Узел"
                                                            select subInst.Id).ToList();
                    List<FamilyInstance> nodes = (from subInst in collector.Cast<FamilyInstance>()
                                                      where subInst.Symbol.get_Parameter(BuiltInParameter.ALL_MODEL_MODEL).AsString() == "Узел"
                                                      select subInst).ToList();
                    foreach (FamilyInstance node in nodes) attachedComponentIds.AddRange(node.GetSubComponentIds());

                    if (attachedComponentIds.Count > 0) ai.AddMemberIds(attachedComponentIds);
                    return ai;
                }
            }
            return null;
        }

        public static bool IsAIConsistOfRebarOnly(AssemblyInstance ai)
        {
            Document doc = ai.Document;
            List<ElementId> memberIds = ai.GetMemberIds().ToList();
            foreach(ElementId id in memberIds) { if (!(doc.GetElement(id) is Rebar)) return false; }
            return true;
        }
        public static double CalculateMass(AssemblyInstance ai)
        {
            Document doc = ai.Document;
            double mass = 0;
            foreach (ElementId elemId in ai.GetMemberIds()) 
            { 
                Element elem = doc.GetElement(elemId);
                if (elem is Rebar)
                    mass += 7850 * ((elem as Rebar).Volume * Math.Pow(304.8, 3)) / Math.Pow(10, 9);
                else if (ElementParametersAssistant.IsParameterExistAndHasValue(elem, p_Mass))
                    mass += elem.get_Parameter(Guid.Parse(p_Mass)).AsDouble();
            }
            return mass;
        }
        public static void SetAIParameters(AssemblyInstance ai)
        {
            doc = ai.Document;
            ai.get_Parameter(Guid.Parse(p_Amount))?.Set(1);
            ai.get_Parameter(Guid.Parse(p_Mass))?.Set(CalculateMass(ai));

            if (ai.Document.IsWorkshared)
            {
                SetUserWorksetIntIds();
                if (userWorksetIntIds[0] != -1) ai.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).Set(userWorksetIntIds[0]);
                foreach (Element elem in new ExtractingTools.ConcreteExtractor(doc, ai).ToElements())
                {
                    if (userWorksetIntIds[1] != -1 && !elem.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).IsReadOnly)
                        elem.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).Set(userWorksetIntIds[1]);
                    if (userWorksetIntIds[2] != -1 && RebarHostData.IsValidHost(elem))
                    {
                        RebarHostData rhd = RebarHostData.GetRebarHostData(elem);
                        foreach (Rebar rebar in rhd.GetRebarsInHost())
                            if (!rebar.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).IsReadOnly)
                                rebar.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).Set(userWorksetIntIds[2]);
                        foreach (RebarContainer container in rhd.GetRebarContainersInHost())
                            if (!container.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).IsReadOnly)
                                container.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).Set(userWorksetIntIds[2]);
                    }
                }

                if (userWorksetIntIds[3] != -1)
                    foreach (Element elem in new ExtractingTools.ConcreteInsertExtractor(doc, ai).ToElements())
                        if (!elem.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).IsReadOnly)
                            elem.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).Set(userWorksetIntIds[3]);
            }

        }
        public static void SetATParameters(AssemblyType at, RebarHostCache rHC)
        {
            if (at.get_Parameter(Guid.Parse(p_Identity_Name)) != null && rHC.HostMark != null)
            {
                at.get_Parameter(BuiltInParameter.WINDOW_TYPE_ID).Set(rHC.HostMark);
                if (markDescriptions == null) markDescriptions = ElemMarkDescriptions.ResourceManager.GetResourceSet(CultureInfo.CurrentCulture, true, true);
                at.get_Parameter(Guid.Parse(p_Identity_Name)).Set(markDescriptions.GetString(rHC.HostMark.Split('-')[0]).Split(';')[2]);
            }
        }
        public static void SetATName(AssemblyType at, RebarHostCache rHC)
        {
            bool condition1 = !ExistAssemblyTypeIds.Contains(at.Id);
            bool condition2 = rHC.SheetSetNames != null;
            bool condition3 = rHC.HostMark != null;
            if (condition1 && condition2 && condition3)
            {
                if (rHC.HostMark.Split('.').Count() == 3)
                    rHC.HostMark = rHC.HostMark.Split('.').First() + "." + rHC.HostMark.Split('.').Last();
                string name = rHC.SheetSetNames.Split(';').Last() + "_" + rHC.HostMark;
                at.Name = name;
            }
        }
        public static void SetATName(AssemblyType at, ViewSheetCache vSC)
        {
            bool condition1 = !ExistAssemblyTypeIds.Contains(at.Id);
            bool condition2 = !string.IsNullOrEmpty(vSC.SheetSetMark);
            bool condition3 = !string.IsNullOrEmpty(vSC.ElemMarksString);
            if (condition1 && condition2 && condition3)
            {
                string name = vSC.SheetSetMark + "_" + vSC.ElemMarksString;
                at.Name = name;
            }
        }
        public static void SetATName(AssemblyType at, string name)
        {
            doc = at.Document;
            UpdateExistAssemblyTypeList(doc);
            bool condition1 = !string.IsNullOrEmpty(name);
            bool condition2 = !ExistAssemblyTypeNames.Contains(name);
            if (condition1 && condition2) at.Name = name;
        }
        public static void SetAIToHost(AssemblyInstance ai, Element host)
        {
            bool condition1 = IsAIConsistOfRebarOnly(ai);
            bool condition2 = RebarHostData.IsValidHost(host);
            if (condition1 && condition2)
            {
                foreach (ElementId subId in ai.GetMemberIds())
                {
                    Rebar rebar = doc.GetElement(subId) as Rebar;
                    rebar.SetHostId(doc, host.Id);
                }
            }
        }


        internal static void UpdateExistAssemblyTypeList(Document doc)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(AssemblyType));
            ExistAssemblyTypeIds = collector.ToElementIds().ToList();
            ExistAssemblyTypeNames = (from elem in collector
                                     select elem.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_NAME).AsString()).ToList();
        }
        private static void SetUserWorksetIntIds()
        {
            userWorksetIntIds = new List<int>();
            foreach (string suffix in userWorkserSuffixes)
                userWorksetIntIds.Add(WorksetAssistant.GetOrCreateUserWorksetBySurnameIntId
                    (doc, DocSettings.Default.user_Surname + "_" + suffix));
        }


    }
    public static class GeometryTools
    {
        //Поля 
        private static XYZ centerPoint;
        private static Plane workPlane;

        #region Solids
        public static Solid CreateSolidFromBBox(BoundingBoxXYZ box, XYZ origin)
        {
            XYZ minPoint = box.Transform.OfPoint(box.Min);
            XYZ maxPoint = box.Transform.OfPoint(box.Max);
            XYZ diagonal = maxPoint - minPoint;
            double diagonalL = minPoint.DistanceTo(maxPoint);
            Transform transform = box.Transform;

            List<XYZ> dirs = new List<XYZ> { transform.BasisX, transform.BasisY, transform.BasisZ };
            var dims = new List<double>();
            for (int i = 0; i < dirs.Count; i++)
            {
                dims.Add(diagonalL * Math.Cos(diagonal.AngleTo(dirs[i])));
            }
            XYZ p1 = origin + dirs[0] * dims[0];
            XYZ p2 = p1 + dirs[1] * dims[1];
            XYZ p3 = p2 - dirs[0] * dims[0];
            List<XYZ> points = new List<XYZ> { origin, p1, p2, p3 };

            List<Curve> lines = new List<Curve>
            {
                Line.CreateBound(points[3], points[0]),
                Line.CreateBound(points[0], points[1]),
                Line.CreateBound(points[1], points[2]),
                Line.CreateBound(points[2], points[3])
            };

            List<CurveLoop> cls = new List<CurveLoop> { CurveLoop.Create(lines) };
            Solid solid = GeometryCreationUtilities.CreateExtrusionGeometry(cls, dirs[2], dims[2]);
            return solid;
        }
        public static Solid GetSolid(Element elem, bool cloneSolid)
        {
            Solid solid = null;
            Options opt = new Options();
            if (!cloneSolid) opt.ComputeReferences = true;
            List<GeometryObject> geometry = elem.get_Geometry(opt).ToList();

            if (elem is FamilyInstance)
            {
                FamilyInstance fi = elem as FamilyInstance;
                List<GeometryObject> geomInst = (geometry.Find(geom => geom is GeometryInstance) as GeometryInstance).GetInstanceGeometry().ToList();
                
                if (fi.Symbol.Family.IsInPlace) solid = geomInst.Find(geom => (geom is Solid) && ((geom as Solid).Volume > 0)) as Solid;
                else if (fi.HasModifiedGeometry()) solid = geometry.Find(geom => (geom is Solid) && ((geom as Solid).Volume > 0)) as Solid;
                else 
                {
                    try 
                    { 
                        GetModifiedGeometry(elem.Document, elem.Id);
                        elem.Document.Regenerate();
                        geometry = elem.get_Geometry(opt).ToList();
                        solid = geometry.Find(geom => (geom is Solid) && ((geom as Solid).Volume > 0)) as Solid;
                    }
                    catch { solid = geomInst.Find(geom => (geom is Solid) && ((geom as Solid).Volume > 0)) as Solid; }
                }
            }

            if (solid == null) solid = geometry.Find(geom => (geom is Solid) && ((geom as Solid).Volume > 0)) as Solid;
            if (cloneSolid && solid != null) solid = SolidUtils.Clone(solid);

            return solid;
        }
        public static Solid GetSolidInTargetDoc(Element elem, Document targetDoc)
        {
            Solid solid = null;
            Options opt = new Options();
            List<GeometryObject> geometry = elem.get_Geometry(opt).ToList();

            if (elem is FamilyInstance)
            {
                FamilyInstance fi = elem as FamilyInstance;
                List<GeometryObject> geomInst = (geometry.Find(geom => geom is GeometryInstance) as GeometryInstance).GetInstanceGeometry().ToList();

                if (fi.Symbol.Family.IsInPlace) solid = geomInst.Find(geom => (geom is Solid) && ((geom as Solid).Volume > 0)) as Solid;
                else if (!fi.HasModifiedGeometry())
                {
                    try { GetModifiedGeometry(elem.Document, elem.Id); }
                    catch { solid = geomInst.Find(geom => (geom is Solid) && ((geom as Solid).Volume > 0)) as Solid; }
                }
            }

            if (solid == null) solid = geometry.Find(geom => (geom is Solid) && ((geom as Solid).Volume > 0)) as Solid;

            BasePoint sourceBasePoint = BasePoint.GetProjectBasePoint(elem.Document);
            BasePoint targetBasePoint = BasePoint.GetProjectBasePoint(targetDoc);

            Transform transform = Transform.CreateTranslation(sourceBasePoint.SharedPosition - targetBasePoint.SharedPosition);
            solid = SolidUtils.CreateTransformed(solid, transform);
            return solid;
        }

        public static Solid GetSolidInTargetDoc(Solid solid, Document sourceDoc, Document targetDoc)
        {
            //BasePoint sourceBasePoint = (new FilteredElementCollector(sourceDoc).OfCategory(BuiltInCategory.OST_ProjectBasePoint).FirstElement() as BasePoint);
            //BasePoint targetBasePoint = (new FilteredElementCollector(targetDoc).OfCategory(BuiltInCategory.OST_ProjectBasePoint).FirstElement() as BasePoint);

            BasePoint sourceBasePoint = BasePoint.GetProjectBasePoint(sourceDoc);
            BasePoint targetBasePoint = BasePoint.GetProjectBasePoint(targetDoc);

            Transform transform = Transform.CreateTranslation(sourceBasePoint.SharedPosition - targetBasePoint.SharedPosition);
            solid = SolidUtils.CreateTransformed(solid, transform);
            return solid;
        }


        public static Solid GetClonedSolidForComplicateFI(FamilyInstance fi)
        {
            Document doc = fi.Document;
            Solid solid = null;
            Options opt = new Options();
            foreach (ElementId subId in fi.GetSubComponentIds())
            {
                FamilyInstance subFI = doc.GetElement(subId) as FamilyInstance;
                List<GeometryObject> geometry = subFI.get_Geometry(opt).ToList();
                List<GeometryObject> geomInst = (geometry.Find(geom => geom is GeometryInstance) as GeometryInstance).GetInstanceGeometry().ToList();

                List<Solid> subSolids = geomInst.FindAll(geom => (geom is Solid) && ((geom as Solid).Volume > 0)).Cast<Solid>().ToList();
                if (solid == null) solid = SolidUtils.Clone(subSolids.First());
                foreach (Solid subSolid in subSolids)
                    BooleanOperationsUtils.ExecuteBooleanOperationModifyingOriginalSolid(solid, subSolid, BooleanOperationsType.Union);
            }
            return solid;
        }
        public static double GetSolidHeight(Solid solid)
        {
            List<double> zs = new List<double>();
            foreach (PlanarFace face in solid.Faces) zs.Add(face.Origin.Z);
            double H = zs.Max() - zs.Min();
            return H;
        }
        public static Solid GetScaledSolid(Element elem, double scale)
        {
            Solid sourceSolid = GetSolid(elem, false);
            double H = GetSolidHeight(sourceSolid);
            Solid scaledSolid = null;
            List<PlanarFace> faces = new List<PlanarFace>();
            foreach (PlanarFace face in sourceSolid.Faces)
            {
                if (face.FaceNormal.Normalize().IsAlmostEqualTo(-XYZ.BasisZ))
                {
                    List<CurveLoop> cls = face.GetEdgesAsCurveLoops().ToList();
                    List<CurveLoop> newCLs = (from cl in cls
                                              select CurveLoop.CreateViaOffset(cl, scale / 304.8, -XYZ.BasisZ)).ToList();
                    Solid newSolid = GeometryCreationUtilities.CreateExtrusionGeometry(newCLs, XYZ.BasisZ, H);
                    if (scaledSolid == null)
                    {
                        scaledSolid = newSolid;
                        continue;
                    }
                    BooleanOperationsUtils.ExecuteBooleanOperationModifyingOriginalSolid(scaledSolid, newSolid, BooleanOperationsType.Union);
                }
            }
            return scaledSolid;
        }
        public static Solid GetExtendedSolidFromFace(PlanarFace face, double dstX, double dstY, double extrudeDst, bool inversed)
        {
            XYZ xDir = face.XVector;
            XYZ yDir = face.YVector;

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
            try { Solid solid = GeometryCreationUtilities.CreateExtrusionGeometry(newCLs, extrudeDir, extrudeDst); return solid; }
            catch { return null; }
        }
        public static void GetModifiedGeometry(Document doc, ElementId id)
        {
            FamilySymbol tempSymbol = (from sym in new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol))
                                       where (sym as FamilySymbol).FamilyName == "Семейство1"
                                       select sym as FamilySymbol).FirstOrDefault();
            Element elem = doc.GetElement(id);
            if (!(tempSymbol is null) && elem is FamilyInstance && !(elem as FamilyInstance).Symbol.Family.IsInPlace && !(elem as FamilyInstance).HasModifiedGeometry())
            {
                if (!tempSymbol.IsActive) tempSymbol.Activate();
                List<XYZ> insertPoints = GetBBoxVertices(elem);
                ElementId tempId = null;

                using (SubTransaction subTx = new SubTransaction(doc))
                {
                    foreach (XYZ point in insertPoints)
                    {
                        subTx.Start();
                        Element tempElem = doc.Create.NewFamilyInstance(point, tempSymbol, StructuralType.NonStructural);
                        try
                        {
                            InstanceVoidCutUtils.AddInstanceVoidCut(doc, elem, tempElem);
                            tempId = tempElem.Id;
                            subTx.Commit();
                            break;
                        }
                        catch { subTx.RollBack(); continue; };
                    }
                    if (tempId != null) { subTx.Start(); doc.Delete(tempId); subTx.Commit(); }
                }
            }
        }
        #endregion

        #region Points and vectors
        public static XYZ VecABS(XYZ vec)
        {
            double x = Math.Abs(vec.X);
            double y = Math.Abs(vec.Y);
            double z = Math.Abs(vec.Z);
            return new XYZ(x, y, z);
        }
        public static List<XYZ> GetBBoxVertices(Element elem)
        {
            Document doc = elem.Document;
            BoundingBoxXYZ box = elem.get_BoundingBox(doc.ActiveView);
            XYZ diagonal = box.Max - box.Min;
            double diagonalL = box.Min.DistanceTo(box.Max);
            double L = diagonalL * Math.Cos(diagonal.AngleTo(XYZ.BasisX));
            double B = diagonalL * Math.Cos(diagonal.AngleTo(XYZ.BasisY));
            double H = diagonalL * Math.Cos(diagonal.AngleTo(XYZ.BasisZ));
            List<XYZ> vertices = new List<XYZ>
            {
                box.Min,
                box.Min + XYZ.BasisX*L,
                box.Min + XYZ.BasisY*B,
                box.Min + XYZ.BasisZ*H,
                box.Max,
                box.Max - XYZ.BasisX*L,
                box.Max - XYZ.BasisY*B,
                box.Max - XYZ.BasisZ*H
            };
            return vertices;
        }
        public static XYZ GetElementOrientation(Element elem)
        {
            XYZ dir = new XYZ();
            if (elem is FamilyInstance) dir = (elem as FamilyInstance).GetTransform().BasisY;
            else if (elem is Wall) dir = (elem as Wall).Orientation;
            else if (elem is Floor) dir = Transform.CreateRotation(XYZ.BasisZ, (elem as Floor).SpanDirectionAngle).OfVector(dir);
            return dir;
        }
        public static object GetElementZValue(Element elem)
        {
            Document doc = elem.Document;
            if (elem is Group) elem = (from id in (elem as Group).GetMemberIds()
                                       where !doc.GetElement(id).get_Parameter(BuiltInParameter.PHASE_CREATED).IsReadOnly
                                       select doc.GetElement(id)).ToList().FirstOrDefault();
            else if (elem is AssemblyInstance) elem = (from id in (elem as AssemblyInstance).GetMemberIds()
                                       where !doc.GetElement(id).get_Parameter(BuiltInParameter.PHASE_CREATED).IsReadOnly
                                       select doc.GetElement(id)).ToList().FirstOrDefault();
            
            if (elem is Rebar) elem = doc.GetElement((elem as Rebar).GetHostId());
            else if (elem is RebarContainer) elem = doc.GetElement((elem as RebarContainer).GetHostId());
            else if (elem is AreaReinforcement) elem = doc.GetElement((elem as AreaReinforcement).GetHostId());

            double z;
            if (elem is FamilyInstance)
            {
                if (StructureElementFilters.Columns.PassesFilter(elem))
                {
                    GeometryColumnCache cGeomCache = new GeometryColumnCache(elem as FamilyInstance);
                    z = cGeomCache.Origins.CenterMiddleMiddle.Z;
                }
                else if (StructureElementFilters.Beams.PassesFilter(elem))
                {
                    GeometryBeamCache cBeamCache = new GeometryBeamCache(elem as FamilyInstance);
                    z = cBeamCache.Origins.CenterMiddleBottom.Z;
                }    
                else if (VoidFilters.Union.PassesFilter(elem))
                {
                    VoidCache voidCache = new VoidCache(elem as FamilyInstance);
                    if (voidCache.Host is Floor)
                    {
                        GeometrySlabCache slabCache = new GeometrySlabCache(voidCache.Host as Floor);
                        z = slabCache.Dims.ZBot;
                        if (Math.Round(voidCache.Host.get_Parameter(BuiltInParameter.FLOOR_HEIGHTABOVELEVEL_PARAM).AsDouble() * 304.8)
                            == Math.Round((slabCache.Dims.T * 304.8))) z -= 10 / 304.8;
                    }    
                    else
                        z = voidCache.Geom.Origins.CenterMiddleMiddle.Z;
                }
                else
                {
                    z = (elem as FamilyInstance).GetTransform().Origin.Z;
                }
            }
            else if (elem is Wall)
            {
                GeometryWallCache wCache = new GeometryWallCache(elem as Wall);
                z = wCache.Origins.CenterMiddleMiddle.Z;
            }
            else if (elem is Floor)
            {
                GeometrySlabCache slabCache = new GeometrySlabCache(elem as Floor);
                z = slabCache.Dims.ZBot;
                if (Math.Round(elem.get_Parameter(BuiltInParameter.FLOOR_HEIGHTABOVELEVEL_PARAM).AsDouble() *304.8)
                    == Math.Round(slabCache.Dims.T*304.8)) z -= 10 / 304.8;
            }
            else return null;
            return z;
        }
        public static double GetPointArrayLength(List<XYZ> points)
        {
            List<double> dsts = new List<double>();
            foreach (XYZ point1 in points) { foreach (XYZ point2 in points) { dsts.Add(point1.DistanceTo(point2)); } }
            return dsts.Max();
        }
        public static List<XYZ> GetOrderedVerticesFromLineSet(List<Line> lines)
        {
            if (lines.Count > 1)
            {
                List<XYZ> points = (from line in lines
                                    select line.GetEndPoint(0)).ToList();
                foreach (Line line in lines)
                {
                    XYZ p1 = line.GetEndPoint(1);
                    bool next = false;
                    foreach (XYZ point in points)
                        if (point.IsAlmostEqualTo(p1)) { next = true; break; }

                    if (next) continue;
                    else { points.Add(p1); }
                }

                centerPoint = new XYZ(points.Sum(p => p.X) / points.Count,
                                     points.Sum(p => p.Y) / points.Count,
                                     points.Sum(p => p.Z) / points.Count);
                workPlane = Plane.CreateByThreePoints(points[0], points[1], points[2]);
                points = points.OrderBy(AngleBetweenPointAndCenterPoint).ToList();
                return points;
            }
            return null;
        }
        public static XYZ ConvertPointToCurrentDocCoordinateSystem(Document currentDoc, RevitLinkInstance link, XYZ sourcePoint)
        {
            XYZ currentDocBasePoint = BasePoint.GetProjectBasePoint(currentDoc).Position;
            XYZ linkDocBasePoint = BasePoint.GetProjectBasePoint(link.GetLinkDocument()).Position;
            XYZ linkLocationPoint = link.GetTransform().Origin;
            XYZ movement = (linkDocBasePoint + linkLocationPoint) + currentDocBasePoint;
            XYZ convertedPoint = sourcePoint + movement;
            return convertedPoint;
        }
        public static List<XYZ> GetFilteredPointsInSightOfHostCache(List<XYZ> pointCandidates, GeometryCache geomCache)
        {
            Plane plane = Plane.CreateByOriginAndBasis(geomCache.Origins.CenterMiddleBottom, geomCache.Dirs.X, geomCache.Dirs.Y);
            List<XYZ> filteredPoints = new List<XYZ>();
            foreach (XYZ point in pointCandidates)
            {
                plane.Project(point, out UV uv, out _);
                if (uv.U > -geomCache.Dims.L / 2 & uv.U < geomCache.Dims.L / 2)
                    filteredPoints.Add(point);
            }
            return filteredPoints;
        }
        public static XYZ ProjectPointOntoPlane(Plane plane, XYZ point)
        {
            plane.Project(point, out UV uv, out _);
            XYZ projectPoint = plane.Origin + plane.XVec * uv.U + plane.YVec * uv.V;
            return projectPoint;
        }
        #endregion

        #region Faces
        public static List<PlanarFace> GetOutsideFaces(GeometryCache geomCache, ReferenceIntersector intersector)
        {
            List<PlanarFace> outsideFaces = new List<PlanarFace>();
            List<PlanarFace> faces;
            switch (geomCache.GetType().Name)
            {
                case "WallCache":
                    faces = geomCache.Faces.SideLong;
                    break;
                case "ColumnCache":
                    faces = geomCache.Faces.Sides;
                    break;
                default: return outsideFaces;
            }

            List<UV> uvs = new List<UV>
            {
                new UV (10/304.8, 10/304.8),
                new UV (geomCache.Lines.CenterBot.Length/2, 10/304.8),
                new UV (geomCache.Lines.CenterBot.Length - 10/304.8, 10/304.8),
            };

            foreach (PlanarFace face in faces)
            {
                XYZ normal = face.FaceNormal.Normalize();
                foreach (UV uv in uvs)
                {
                    XYZ origin = face.Evaluate(uv);
                    ReferenceWithContext targets = intersector.FindNearest(origin, normal);
                    if (targets == null)
                    {
                        outsideFaces.Add(face);
                        continue;
                    }
                }                               
            }
            return outsideFaces;
        }
        #endregion

        #region Angles
        private static double AngleBetweenPointAndCenterPoint(XYZ point) { return workPlane.XVec.AngleOnPlaneTo((point - centerPoint), workPlane.Normal); }
        #endregion

        public static List<double> SummaryXYAngleDataOld(double alphaX, double alphaY)
        {
            double modX = Math.Round(Math.Round(alphaX, 5) % Math.Round(Math.PI, 5),1);
            double modY = Math.Round(Math.Round(alphaY, 5) % Math.Round(Math.PI, 5),1);

            if (modX == 0 & modY == 0) return new List<double> { 0, 0 };
            else if (modX == 0) return new List<double> { alphaY, Math.PI / 2 };
            else if (modY == 0) return new List<double> { alphaX, 0 };
            else
            {
                double b = Math.Sqrt(2 + Math.Pow(Math.Tan(alphaX) - Math.Tan(alphaY), 2));
                double halfP = (1 / Math.Cos(alphaX) + 1 / Math.Cos(alphaY) + b) / 2;
                double h = 2 * Math.Sqrt(halfP * (halfP - 1 / Math.Cos(alphaX)) * (halfP - 1 / Math.Cos(alphaY)) * (halfP - b)) / b;
                double bx = Math.Sqrt(Math.Pow(1 / Math.Cos(alphaX), 2) - Math.Pow(h, 2));
                double by = Math.Sqrt(Math.Pow(1 / Math.Cos(alphaY), 2) - Math.Pow(h, 2));
                double hsum = by * (Math.Tan(alphaX) - Math.Tan(alphaY)) / b + Math.Tan(alphaY);
                double alphaSum = Math.Asin(hsum / h);

                double m = h * Math.Cos(alphaSum);
                double mx = Math.Sqrt(Math.Pow(bx, 2) - Math.Pow(Math.Tan(alphaX) - hsum, 2));
                double betta = Math.Asin(mx * Math.Sin(Math.PI / 4) / m);
                return new List<double> { alphaSum, betta };
            }
        }

        public static List<double> SummaryXYAngleData(double alphaX, double alphaY)
        {
            double betta = Math.Atan2(alphaY, alphaX);
            double alphaSum = alphaX / Math.Cos(betta);
            return new List<double> { alphaSum, betta };
        }

        public class Translation
        {
            private static Element sourceElement;
            private static Element targetElement;
            private readonly XYZ sourcePoint;
            private readonly XYZ targetPoint;
            public RotationData RD;

            public Translation(Element sourceElem, Element targetElem)
            {
                sourceElement = sourceElem;
                targetElement = targetElem;

                Solid sourceSolid = GetSolid(sourceElem, false);
                sourcePoint = sourceSolid.ComputeCentroid();
                Solid targetSolid = GetSolid(targetElem, false);
                targetPoint = targetSolid.ComputeCentroid();

                GetRotationData();
            }

            public Translation(FamilyInstance sourceInst, Solid sourceSolid)
            {
                Solid targetSolid = GetSolid(sourceInst, false);
                GeometryCache targetGeomCache = new GeometryFamilyInstanceCache(sourceInst);
                sourcePoint = sourceSolid.ComputeCentroid();
                targetPoint = targetSolid.ComputeCentroid();
                RD = new RotationData
                {
                    Angle1 = XYZ.BasisX.AngleOnPlaneTo(targetGeomCache.Dirs.X, XYZ.BasisZ),
                    Angle2 = XYZ.BasisY.AngleOnPlaneTo(targetGeomCache.Dirs.Y, XYZ.BasisZ),
                    Angle3 = 0,
                    Axis1 = Line.CreateBound(targetPoint, targetPoint + XYZ.BasisZ),
                    Axis2 = Line.CreateBound(targetPoint, targetPoint + XYZ.BasisZ),
                    Axis3 = Line.CreateBound(targetPoint, targetPoint + XYZ.BasisX),
                    Dir1 = XYZ.BasisZ,
                    Dir2 = XYZ.BasisZ,
                    Dir3 = XYZ.BasisX,
                };
            }

            public Translation(Solid sourceSolid, Solid targetSolid)
            {
                sourcePoint = sourceSolid.ComputeCentroid();
                targetPoint = targetSolid.ComputeCentroid();
            }

            public Transform AsTransform() { return Transform.CreateTranslation(targetPoint - sourcePoint); }
            public List<Transform> AsRotationTransforms()
            {
                List<Transform> transforms = new List<Transform>()
                {
                    Transform.CreateRotationAtPoint(RD.Dir1, RD.Angle1, targetPoint),
                    Transform.CreateRotationAtPoint(RD.Dir2, RD.Angle2, targetPoint),
                    Transform.CreateRotationAtPoint(RD.Dir3, RD.Angle3, targetPoint)
                };
                return transforms;
            }
            public XYZ AsVec() { return targetPoint - sourcePoint; }

            private void GetRotationData()
            {
                RD = new RotationData
                {
                    Angle1 = 0,
                    Angle2 = 0,
                    Angle3 = 0,
                    Axis1 = Line.CreateBound(targetPoint, targetPoint + XYZ.BasisZ),
                    Axis2 = Line.CreateBound(targetPoint, targetPoint + XYZ.BasisX),
                    Axis3 = Line.CreateBound(targetPoint, targetPoint + XYZ.BasisY),
                    Dir1 = XYZ.BasisZ,
                    Dir2 = XYZ.BasisX,
                    Dir3 = XYZ.BasisY,
                };

                GeometryCache sourceGeomCache = null;
                if (sourceElement is FamilyInstance) sourceGeomCache = new GeometryFamilyInstanceCache(sourceElement as FamilyInstance);
                else if (sourceElement is Wall) sourceGeomCache = new GeometryWallCache(sourceElement as Wall);
                else if (sourceElement is Floor) sourceGeomCache = new GeometrySlabCache(sourceElement as Floor);

                GeometryCache targetGeomCache = null;
                if (targetElement is FamilyInstance) targetGeomCache = new GeometryFamilyInstanceCache(targetElement as FamilyInstance);
                else if (targetElement is Wall) targetGeomCache = new GeometryWallCache(targetElement as Wall);
                else if (targetElement is Floor) targetGeomCache = new GeometrySlabCache(targetElement as Floor);

                if (sourceGeomCache != null && targetGeomCache != null)
                {
                    RD.Angle1 = sourceGeomCache.Dirs.X.AngleOnPlaneTo(targetGeomCache.Dirs.X, XYZ.BasisZ);
                    RD.Angle2 = CutPeriodsFromAngle(sourceGeomCache.Dirs.Z.AngleOnPlaneTo(targetGeomCache.Dirs.Z, XYZ.BasisX));
                    RD.Angle3 = CutPeriodsFromAngle(sourceGeomCache.Dirs.Z.AngleOnPlaneTo(targetGeomCache.Dirs.Z, -XYZ.BasisY));
                }
            }

            public struct RotationData
            {
                public double Angle1 { get; set; }
                public double Angle2 { get; set; }
                public double Angle3 { get; set; }
                public Line Axis1 { get; set; }
                public Line Axis2 { get; set; }
                public Line Axis3 { get; set; }
                public XYZ Dir1 { get; set; }
                public XYZ Dir2 { get; set; }
                public XYZ Dir3 { get; set; }
            }

            private double CutPeriodsFromAngle(double sourceAngle)
            {
                double newAngle;
                if (sourceAngle >= 0 & sourceAngle <= Math.PI / 2) newAngle = sourceAngle;
                else if (sourceAngle > Math.PI / 2 & sourceAngle < Math.PI) newAngle = -(Math.PI - sourceAngle);
                else if (Math.Round(sourceAngle, 5) == Math.Round(Math.PI, 5)) newAngle = 0;
                else if (sourceAngle > Math.PI & sourceAngle <= 3 * Math.PI / 2) newAngle = sourceAngle - Math.PI;
                else if (sourceAngle > 3 * Math.PI / 2 & sourceAngle <= 2 * Math.PI) newAngle = -(2 * Math.PI - sourceAngle);
                else newAngle = sourceAngle;
                return newAngle;
            }

        }
    }
    public static class RebarHostTools
    {
        public static bool IsHostIsConcrete(Element elem)
        {
            bool condition1 = StructureElementFilters.Union.PassesFilter(elem);
            bool condition2 = false;
            List<string> materialNames = ExtractingTools.GetMaterialNames(elem);
            foreach (string materialName in materialNames)
                if (materialName.StartsWith("Бетон"))
                {
                    condition2 = true;
                    break;
                }
            if (condition1 && condition2) return true;
            else return false;
        }

        public static bool IsHostIsReinforced(Element elem)
        {
            if (RebarHostData.IsValidHost(elem))
            {
                RebarHostData hostData = RebarHostData.GetRebarHostData(elem);
                List<bool> conditions = new List<bool>
            {
                hostData.GetRebarsInHost().Count > 0,
                hostData.GetRebarContainersInHost().Count > 0,
                hostData.GetAreaReinforcementsInHost().Count > 0
            };
                foreach (bool condition in conditions) { if (condition) return true; }
                return false;
            }
            else return false;
        }

        public static bool IsHostIsReinforcedWithOneRCOnly(Element elem)
        {
            if (RebarHostData.IsValidHost(elem))
            {
                RebarHostData hostData = RebarHostData.GetRebarHostData(elem);
                List<bool> conditions = new List<bool>
            {
                hostData.GetRebarsInHost().Count == 0,
                hostData.GetRebarContainersInHost().Count == 1,
                hostData.GetAreaReinforcementsInHost().Count == 0
            };
                foreach (bool condition in conditions) { if (!condition) return false; }
                return true;
            }
            else return false;
        }

        public static bool IsHostIsReinforcedWithOneRCAndDetails(Element elem)
        {
            if (RebarHostData.IsValidHost(elem))
            {
                RebarHostData hostData = RebarHostData.GetRebarHostData(elem);
                List<Rebar> nonDetailRebars = (from rebar in hostData.GetRebarsInHost()
                                               where !rebar.get_Parameter(BuiltInParameter.NUMBER_PARTITION_PARAM).AsString().Contains("Фрагмент")
                                               select rebar).ToList();
                List<bool> conditions = new List<bool>
            {
                nonDetailRebars.Count == 0,
                hostData.GetRebarContainersInHost().Count == 1,
                hostData.GetAreaReinforcementsInHost().Count == 0
            };
                foreach (bool condition in conditions) { if (!condition) return false; }
                return true;
            }
            else return false;
        }

        public static void SetHostParameters(Element targetElem, RebarHostCache sourceHP, int worksetId)
        {
            Document doc = targetElem.Document;
            if (targetElem is Rebar) (targetElem as Rebar).SetHostId(doc, sourceHP.Elem.Id);
            else if (targetElem is RebarContainer) (targetElem as RebarContainer).SetHostId(doc, sourceHP.Elem.Id);

            if (!targetElem.get_Parameter(BuiltInParameter.PHASE_CREATED).IsReadOnly)
                targetElem.get_Parameter(BuiltInParameter.PHASE_CREATED).Set(sourceHP.PhaseId);

            List<List<string>> parametersData = new List<List<string>>()
            {
                new List<string>{"1П_Марка конструкции", sourceHP.HostMark },
                new List<string>{"1П_Зона", sourceHP.Zone },
                new List<string>{"1П_Блок", sourceHP.Section }
            };

            for (int i = 0; i < parametersData.Count; i++)
                if (targetElem.GetParameters(parametersData[i][0]).Count > 0 & parametersData[i][1] != null)
                    targetElem.GetParameters(parametersData[i][0])[0].Set(parametersData[i][1]);

            if (!targetElem.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).IsReadOnly & worksetId > 0)
                targetElem.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).Set(worksetId);
        }

        public static void HostsHighlight(Selection uiSel, List<Element> reinf) 
        {
            List<ElementId> hostIds = new List<ElementId>();
            foreach (Element elem in reinf)
            {
                if (elem is Rebar) hostIds.Add((elem as Rebar).GetHostId());
                else if (elem is RebarInSystem) hostIds.Add((elem as RebarInSystem).GetHostId());
                else if (elem is RebarContainer) hostIds.Add((elem as RebarContainer).GetHostId());
            }
            hostIds = hostIds.Distinct().ToList();
            List<ElementId> ids = hostIds;
            ids.AddRange(uiSel.GetElementIds());
            uiSel.SetElementIds(ids);
        }


        /*public static List<Element> GetOtherPartsForMainElementAsWall(Wall mainWall)
        {
            WallCache wCache = new WallCache(mainWall);
            if (wCache.Geom.Solid == null) wCache.Geom.GetSolidData();
            List<Element> attWalls = (from host in wCache.GetAttachedRebarHosts() 
                                      where host.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).HasValue
                                      && host.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).AsString() == wCache.HostMark
                                      select host).ToList();
            if (attWalls.Count > 0)
            {
                int i = 0;
                while (i < attWalls.Count)
                {
                    wCache = new WallCache(attWalls[i]);
                    if (wCache.Geom.Solid == null) wCache.Geom.GetSolidData();
                    List<Element> nextAttWalls = wCache.GetAttachedRebarHosts();
                    foreach (Element wall in nextAttWalls)
                        if (attWalls.Contains(wall) && wall != mainWall)
                            attWalls.Add(wall);
                    i++;
                }
            }
            return attWalls;
        }*/

        public static List<Element> GetOtherPartsForMainElement(Element mainElem)
        {
            List<Element> otherParts = new List<Element> { mainElem };
            List<ElementId> otherPartIds = new List<ElementId>();
            List<Element> catchedElems;
            RebarHostCache rhc;
            int i = 0;
            while (i < otherParts.Count)
            {
                if (StructureElementFilters.Beams.PassesFilter(otherParts[i])) rhc = new BeamCache(otherParts[i]);
                else if (StructureElementFilters.Walls.PassesFilter(otherParts[i])) rhc = new WallCache(otherParts[i]);
                else if (StructureElementFilters.Floors.PassesFilter(otherParts[i])) rhc = new SlabCache(otherParts[i]);
                else { i++; continue; }

                if (rhc.Geom.Solid == null) rhc.Geom.GetSolidData();
                catchedElems = (from host in rhc.GetAttachedRebarHosts()
                                where host.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).HasValue
                                && host.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).AsString() == rhc.HostMark
                                select host).ToList();
                foreach (Element elem in catchedElems)
                    if (!otherPartIds.Contains(elem.Id) && elem.Id != mainElem.Id)
                    {
                        otherParts.Add(elem);
                        otherPartIds.Add(elem.Id);
                    }  
                i++;
            }
            otherParts.Remove(mainElem);
            return otherParts;
        }

        public class Reinforcement
        {
            private readonly List<Element> hosts;
            private readonly List<ElementId> reinfIds = new List<ElementId>();
            private RebarHostData hostData;

            public Reinforcement(Element elem) { hosts = new List<Element> { elem } ; SetReinfIds(); }
            public Reinforcement(List<Element> elems) { hosts = elems; SetReinfIds(); }

            public void Delete() 
            { 
                if (reinfIds.Count > 0) hosts[0].Document.Delete(reinfIds); 
            }
            public void Highlight(Selection uiSel) { uiSel.SetElementIds(reinfIds); }

            private void SetReinfIds()
            {
                foreach (Element elem in hosts)
                {
                    if (RebarHostData.IsValidHost(elem))
                    {
                        hostData = RebarHostData.GetRebarHostData(elem);
                        foreach (AreaReinforcement ar in hostData.GetAreaReinforcementsInHost()) reinfIds.Add(ar.Id);
                        foreach (AreaReinforcement ar in hostData.GetAreaReinforcementsInHost()) reinfIds.AddRange(ar.GetRebarInSystemIds());
                        foreach (Rebar rebar in hostData.GetRebarsInHost()) reinfIds.Add(rebar.Id);
                        foreach (RebarContainer container in hostData.GetRebarContainersInHost()) reinfIds.Add(container.Id);
                    }
                }
            }
        }  
    }
    public static class RebarTools
    {
        public static void CopyRebarLayoutRule(Rebar sourceRebar, Rebar targetRebar)
        {
            RebarLayoutRule rule = sourceRebar.LayoutRule;

            if (rule == RebarLayoutRule.Single) targetRebar.GetShapeDrivenAccessor().SetLayoutAsSingle();
            else if (rule == RebarLayoutRule.FixedNumber)
            {
                int n = sourceRebar.Quantity;
                double step = sourceRebar.MaxSpacing;
                targetRebar.GetShapeDrivenAccessor().SetLayoutAsFixedNumber(n, step, false, true, true);
            }
            else if (rule == RebarLayoutRule.MaximumSpacing | rule == RebarLayoutRule.NumberWithSpacing)
            {
                double step = sourceRebar.MaxSpacing;
                int n = sourceRebar.Quantity;
                //double L = step * (n - 1);
                targetRebar.GetShapeDrivenAccessor().SetLayoutAsNumberWithSpacing(n, step, false, true, true);
            }
        }

        public static bool RebarIsOutOfViewPlane(RebarCache rc, ViewCache vp)
        {
            List<Line> lines = rc.CenterLineSets.First().Cast<Line>().ToList();

            foreach (Line line in lines)
            {
                double angle = Math.Round(line.Direction.AngleTo(vp.Dirs.Z), 3);
                if (!(angle == Math.Round(Math.PI / 2, 3)) && !(angle == Math.Round(Math.PI / 2, 3))) return true;
            }
            return false;
        }

        public static RebarCache GetNearestRebarCache(List<RebarCache> hostRCs, Line sourceLine, XYZ catchDir, out double dst)
        {
            XYZ p0 = sourceLine.GetEndPoint(0);
            XYZ p1 = sourceLine.GetEndPoint(1);
            XYZ p2 = sourceLine.Evaluate(0.5, true) + catchDir;
            Line sourceUnboundLine = Line.CreateUnbound(sourceLine.Origin, sourceLine.Direction);

            Plane catchPlane = Plane.CreateByThreePoints(p0, p1, p2);
            List<double> targetDsts = new List<double>();
            List<RebarCache> targetRCs = new List<RebarCache>();
            foreach (RebarCache hostRC in hostRCs)
            {
                if (hostRC.Style == RebarStyle.StirrupTie) continue;
                List<Curve> centerLines = hostRC.CenterLineSets.First();
                List<Line> targetLines = (from curve in centerLines
                                          where curve is Line && ((curve as Line).Direction.IsAlmostEqualTo(catchPlane.Normal) || (curve as Line).Direction.IsAlmostEqualTo(-catchPlane.Normal))
                                          select curve as Line).ToList();
                if (targetLines != null && targetLines.Count > 0)
                {
                    List<XYZ> targetPoints = new List<XYZ>();
                    foreach (Line line in targetLines)
                    {
                        catchPlane.Project(line.Origin, out UV uv, out double dst2);
                        XYZ targetPoint = catchPlane.Origin + catchPlane.XVec * uv.U + catchPlane.YVec * uv.V;
                        targetPoints.Add(targetPoint);
                    }
                    double targetDst = (from point in targetPoints
                                        where sourceUnboundLine.Project(point) != null
                                        select sourceUnboundLine.Project(point).Distance).ToList().Min();
                    targetDsts.Add(targetDst);
                    targetRCs.Add(hostRC);
                }
            }
            if (targetDsts.Count > 0)
            {
                dst = targetDsts.Min();
                RebarCache nearestRebarCache = targetRCs[targetDsts.IndexOf(dst)];
                return nearestRebarCache;
            }
            else
            {
                dst = 0;
                return null;
            }
        }

        public static List<Rebar> DecomposeToRebarSegments(Rebar rebar)
        {
            Document doc = rebar.Document;
            List<Rebar> rebarSegments = new List<Rebar>();
            RebarCache rc = new RebarCache(rebar);
            foreach (Curve line in rc.CenterLineSets.First())
            {
                Rebar rebarSegment = Rebar.CreateFromCurves(doc, rc.Style, rc.PrimaryData.BarType, rc.HookTypes.First(), rc.HookTypes.Last(), rc.Host, rc.Normal,
                                                            new List<Curve> { line }, rc.HookOrients.First(), rc.HookOrients.Last(), true, false);
                CopyRebarLayoutRule(rebar, rebarSegment);
                ElementParametersAssistant.InheritValuesFromHost(rc.Host, rebarSegment, true);
                rebarSegments.Add(rebarSegment);
            }
            doc.Delete(rebar.Id);
            return rebarSegments;
        }

        public static Rebar ComposeFromRebarSegements(List<Rebar> rebarSegments)
        {
            Document doc = rebarSegments.First().Document;
            Rebar rebar = null;
            RebarCache rc = new RebarCache(rebarSegments.First());
            List<Curve> firstCenterLineSet = (from rebarSegment in rebarSegments
                                              select rebarSegment.GetCenterlineCurves(false, true, true, 
                                              MultiplanarOption.IncludeOnlyPlanarCurves, 0).First()).ToList();
            try
            {
                rebar = Rebar.CreateFromCurves(doc, rc.Style, rc.PrimaryData.BarType, rc.HookTypes.First(), rc.HookTypes.Last(), rc.Host, rc.Normal,
                                               firstCenterLineSet, rc.HookOrients.First(), rc.HookOrients.Last(), true, false);
                CopyRebarLayoutRule(rebarSegments.First(), rebar);
                ElementParametersAssistant.InheritValuesFromHost(rc.Host, rebar, true);
            }
            catch { }
            doc.Delete((from rebarSegment in rebarSegments 
                        select rebarSegment.Id).ToList());
            return rebar;
        }

        


        /*public static Rebar GetOverlappingRebars(Rebar sourceRebar, List<Rebar> rebars)
        {
            Rebar overlappingRebar;
            Document doc = sourceRebar.Document;
            RebarCache sourceRC = new RebarCache(doc, sourceRebar);
            foreach (Rebar rebar in rebars)
            {
                RebarCache rc = new RebarCache(doc, rebar);
                for (int i = -1; i < 2; i += 2)
                {
                    Transform transform = Transform.CreateTranslation(sourceRC.Dir * i * sourceRC.D);
                    foreach (Curve curve1 in sourceRC.CenterLineSets[0])
                    {
                        Line line1 = curve1 as Line;
                        foreach (Curve curve2 in rc.CenterLineSets)
                        Line line2 = 
                    }
                }
            }
            return overlappingRebar
        }*/

    }
    public static class ViewTools
    {
        public static CurveLoop CreateCropCurveLoop(List<Curve> lines, ViewCache vc, double offset)
        {
            CurveLoop cl = CurveLoop.Create(lines);
            cl = CurveLoop.CreateViaOffset(cl, offset / 304.8, vc.Dirs.Z);
            Transform transform = Transform.CreateTranslation(vc.Dirs.Z * (vc.CropBox.Dims.H));
            cl = CurveLoop.CreateViaTransform(cl, transform);
            return cl;
        }

        public static Solid CreateConcreteViewSolid(ViewCache vc, out List<Element> concrete)
        {
            Options opt = new Options();
            Document doc = vc.View.Document;
            concrete = new ExtractingTools.ConcreteExtractor(doc, vc.View.Id).ToElements();
            XYZ p0 = BasePoint.GetProjectBasePoint(doc).Position;

            Solid viewSolid = vc.CropBox.CreateBoxSolid(vc.CropBox.Dims.H);
            FilteredElementCollector linkCollector = new FilteredElementCollector(doc, vc.View.Id).OfClass(typeof(RevitLinkInstance));
            List<Document> linkDocs = new List<Document>();
            foreach (RevitLinkInstance link in linkCollector.Cast<RevitLinkInstance>())
            {
                XYZ p1 = link.GetTransform().Origin;
                Transform transform = Transform.CreateTranslation(p1 - p0);
                Solid catchSolid = SolidUtils.CreateTransformed(viewSolid, transform);
                linkDocs.Add(link.GetLinkDocument());
                concrete.AddRange(new ExtractingTools.ConcreteExtractor(linkDocs.Last(), catchSolid).ToElements());
            }

            List<Solid> solids = new List<Solid>();
            foreach (Element elem in concrete)
            {
                List<Solid> elemSolids = (from geom in elem.get_Geometry(opt) where geom is Solid && (geom as Solid).Volume > 0 select geom as Solid).ToList();
                if (elemSolids.Count == 0) elemSolids.Add(GeometryTools.GetSolid(elem, false));
                foreach (Solid elemSolid in elemSolids)
                {
                    Solid solid = elemSolid;
                    if (elem.Document.IsLinked)
                    {
                        RevitLinkInstance link = linkCollector.ToElements()[linkDocs.IndexOf(elem.Document)] as RevitLinkInstance;
                        XYZ p1 = link.GetTransform().Origin;
                        Transform transform = Transform.CreateTranslation(p1 - p0);
                        solid = SolidUtils.CreateTransformed(elemSolid, transform);
                    }
                    solids.Add(BooleanOperationsUtils.ExecuteBooleanOperation(viewSolid, solid, BooleanOperationsType.Intersect));
                }
            }
            try
            {
                for (int i = 1; i < solids.Count; i++) BooleanOperationsUtils.ExecuteBooleanOperationModifyingOriginalSolid(solids.First(), solids[i], BooleanOperationsType.Union);
            }
            catch { };

            if (solids.Count > 0) return solids.First();
            else return null;
        }

        public static void HideNonHostCIs(View view, Element mainElement)
        {
            Document doc = view.Document;
            List<FamilyInstance> CIs = new ExtractingTools.ConcreteInsertExtractor(doc, view.Id).ToElements();
            List<ElementId> embIdsToHide = new List<ElementId>();

            foreach (FamilyInstance ci in CIs)
            {
                ElementFilter filter = new BoundingBoxContainsPointFilter(ci.GetTransform().Origin - (10 / 304.8) * ci.GetTransform().BasisZ);
                if (!filter.PassesFilter(mainElement))
                {
                    embIdsToHide.Add(ci.Id);
                    embIdsToHide.AddRange(ci.GetSubComponentIds());
                }
            }
            if (embIdsToHide.Count > 0) view.HideElements(embIdsToHide);
        }

        public static void SetViewParameters(View view, RebarHostCache mainElemCache, string viewName)
        {
            Document doc = view.Document;
            if (ViewSectionNameIsAvailable(doc, viewName)) view.Name = viewName;
            if (mainElemCache.HostMark != null)
            {
                ResourceSet markDescriptions = Resources.ElemMarkDescriptions.ResourceManager.GetResourceSet(CultureInfo.CurrentCulture, true, true);
                string viewDescription = markDescriptions.GetString(mainElemCache.HostMark.Split('-').First()).Split(';')[2] + " " + mainElemCache.HostMark;
                view.get_Parameter(BuiltInParameter.VIEW_DESCRIPTION).Set(viewDescription);
            }

            if (!view.get_Parameter(BuiltInParameter.PHASE_CREATED).IsReadOnly)
                view.get_Parameter(BuiltInParameter.VIEW_PHASE).Set(mainElemCache.PhaseId);

            view.get_Parameter(BuiltInParameter.VIEWER_CROP_REGION_VISIBLE).Set(0);

            if (view.GetParameters("1П_Штамп_Раздел проекта").Count > 0 && !view.GetParameters("1П_Штамп_Раздел проекта")[0].IsReadOnly)
                view.GetParameters("1П_Штамп_Раздел проекта")[0].Set(DrawSettings.Default.sheetSetCurrent_Mark);
        }

        public static bool ViewSectionNameIsAvailable(Document doc, string viewName)
        {
            List<string> allViewSectionNames = (from elem in new FilteredElementCollector(doc).OfClass(typeof(ViewSection))
                                                select elem.Name).ToList();

            if (!allViewSectionNames.Contains(viewName)) return true;
            else return false;
        }

        
    }
    public static class ScheduleTools
    {
        public static Dictionary<string, string> GetCalculatedValuesDictionary(ScheduleCache sc, SortGroupFieldData sgf)
        {
            Document doc = sc.Schedule.Document;
            if (sgf.IsCalculated)
            {
                TableSectionData tsd = sc.Schedule.GetTableData().GetSectionData(SectionType.Body);
#if R2023
                SchedulableField schedulableField = (from field in sc.Schedule.Definition.GetSchedulableFields()
                                                     where field.ParameterId.IntegerValue == (int)BuiltInParameter.IFC_GUID
                                                     select field).FirstOrDefault();
#else
                SchedulableField schedulableField = (from field in sc.Schedule.Definition.GetSchedulableFields()
                                                     where field.ParameterId.Value == (long)BuiltInParameter.IFC_GUID
                                                     select field).FirstOrDefault();
#endif
                Dictionary<string, string> calculatedValues = new Dictionary<string, string>();

                using (SubTransaction subTx = new SubTransaction(doc))
                {
                    subTx.Start();

                    sgf.Field.IsHidden = false;
                    List<ScheduleField> visibleFields = (from id in sc.Schedule.Definition.GetFieldOrder()
                                                            where sc.Schedule.Definition.GetField(id).IsHidden == false
                                                            select sc.Schedule.Definition.GetField(id)).ToList();
                    int nCol1 = -1;
                    for (int i = 0; i < visibleFields.Count; i++)
                    {
                        ScheduleField field = visibleFields[i];
                        if (field.FieldId.IntegerValue == sgf.Field.FieldId.IntegerValue)
                        {
                            nCol1 = i;
                            break;
                        }
                    }

                    if (nCol1 > -1)
                    {
                        ScheduleField tempScheduleField = sc.Schedule.Definition.AddField(schedulableField);
                        tempScheduleField.IsHidden = false;
                        sc.Schedule.Definition.ShowTitle = false;
                        sc.Schedule.Definition.ShowHeaders = false;
                        sc.Schedule.Definition.IsItemized = true;
                        sc.Schedule.RefreshData();
                        int nCol2 = tsd.LastColumnNumber;

                        for (int i = 0; i < tsd.NumberOfRows; i++)
                            calculatedValues.Add(sc.Schedule.GetCellText(SectionType.Body, i, nCol2), sc.Schedule.GetCellText(SectionType.Body, i, nCol1));
                    }
                    subTx.RollBack();
                }

                sc.UpdateData(false);
                return calculatedValues;
            }
            return null;
        }
    }
    public static class SheetTools
    {
        public static void InsertScheduleSet(ViewSheetCache vSC, List<ScheduleCache> SCs)
        {
            Document doc = vSC.Sheet.Document;
            vSC.UpdateDims();
            double totalScheduleHeight1 = 0;
            double totalScheduleHeight2 = 0;
            List<List<XYZ>> insertPoints = new List<List<XYZ>> { new List<XYZ>(), new List<XYZ>(), new List<XYZ>(), new List<XYZ>() };
            foreach (ScheduleCache sc in SCs) 
            {
                ScheduleSheetInstance ssi = ScheduleSheetInstance.Create(doc, vSC.Sheet.Id, sc.Schedule.Id, new XYZ());
                sc.SetSSIDdata(ssi);
                totalScheduleHeight1 += sc.SSIData.H;
                insertPoints[0].Add(new XYZ(-(vSC.Dims.W - 20 / 304.8), totalScheduleHeight1 + 5 / 304.8, 0));
                insertPoints[1].Add(new XYZ(-(sc.SSIData.W + 5 / 304.8), totalScheduleHeight1 + (5+80) / 304.8, 0));
                insertPoints[2].Add(new XYZ(-(sc.SSIData.W + 5 / 304.8), vSC.Dims.H - (totalScheduleHeight2 + 5 / 304.8), 0));
                insertPoints[3].Add(new XYZ(-(vSC.Dims.W - 20 / 304.8), vSC.Dims.H - (totalScheduleHeight2 + 5 / 304.8), 0));
                totalScheduleHeight2 += sc.SSIData.H;
            }
            int i = 0;
            while (i < 4)
            {
                bool checking = true;
                foreach (Viewport vp in vSC.Viewports)
                {
                    foreach (ScheduleCache sc in SCs)
                    {
                        if (sc.SSIData.BoxOutline.Intersects(GetViewportOutline(vp), 0))
                        {
                            checking = false;
                            break;
                        }
                    }
                    if (!checking) break;
                }
                if (checking) break;
                else i++;
            }
            if (i < 4)
            {
                for (int j = 0; j < SCs.Count; j++)
                {
                    ScheduleCache sc = SCs[j];
                    sc.SSIData.SSI.Point = insertPoints[i][j];
                }
            }
        }

        public static string GetSheetSetMarkOrPrefix(ViewSheet sheet)
        {
            string prefix;
            if (ElementParametersAssistant.IsParameterExistAndHasValue(sheet, p_TitleBlock_SheetSet))
                prefix = sheet.get_Parameter(new Guid(p_TitleBlock_SheetSet)).AsString();
            else
                prefix = sheet.get_Parameter(BuiltInParameter.SHEET_NUMBER).AsString().Split('-').First();
            return prefix;
        }
        public static string GetSheetSuffix(ViewSheet sheet)
        {
            string suffix = sheet.get_Parameter(BuiltInParameter.SHEET_NUMBER).AsString().Split('.').Last();
            return suffix;
        }

        private static Outline GetViewportOutline(Viewport vp)
        {
            Outline sourceOutline = vp.GetBoxOutline();
            XYZ minP = new XYZ(sourceOutline.MinimumPoint.X, sourceOutline.MinimumPoint.Y, 0);
            XYZ maxP = new XYZ(sourceOutline.MaximumPoint.X, sourceOutline.MaximumPoint.Y, 0);
            Outline viewportOutline = new Outline(minP, maxP);
            return viewportOutline;
        }
    }

    public static class RoomTools
    {
        public static void SetDecorArea(RoomCache roomCache)
        {
            double area;
            string description;
            int i = 0;
            foreach (ElementId id in roomCache.Decors.Walls.Keys)
            {
                WallType wallType = roomCache.Room.Document.GetElement(id) as WallType;
                List<Wall> walls = roomCache.Decors.Walls[id];
                area = 0;
                foreach (Wall wall in walls) area += wall.get_Parameter(BuiltInParameter.HOST_AREA_COMPUTED).AsDouble();
                if (roomCache.Room.GetParameters(ProjectStandardParameters.RoomWallDecorAreaParameterNames[i]).Count > 0)
                    roomCache.Room.GetParameters(ProjectStandardParameters.RoomWallDecorAreaParameterNames[i]).First().Set(area);
                description = wallType.get_Parameter(BuiltInParameter.ALL_MODEL_DESCRIPTION).AsString();
                if (roomCache.Room.GetParameters(ProjectStandardParameters.RoomWallDecorDescriptionParameterNames[i]).Count > 0)
                    roomCache.Room.GetParameters(ProjectStandardParameters.RoomWallDecorDescriptionParameterNames[i]).First().Set(description);
                i++;
                if (i > 4) break;
            }

            if (roomCache.Decors.Floor != null)
            {
                area = roomCache.Decors.Floor.get_Parameter(BuiltInParameter.HOST_AREA_COMPUTED).AsDouble();
                if (roomCache.Room.GetParameters(pp_Decor_Floor_Area).Count > 0)
                    roomCache.Room.GetParameters(pp_Decor_Floor_Area).First().Set(area);
            }

            if (roomCache.Decors.Ceil != null)
            {
                area = roomCache.Decors.Ceil.get_Parameter(BuiltInParameter.HOST_AREA_COMPUTED).AsDouble();
                if (roomCache.Room.GetParameters(pp_Decor_Ceiling_Area).Count > 0)
                    roomCache.Room.GetParameters(pp_Decor_Ceiling_Area).First().Set(area);
            }
        }
    }
    #endregion

    #region Assistants
    public static class Sorting
    {
        /*public static double ElemMarkNs(ViewCache vc)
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
        }*/
        public static double ElemMarkNs(string elemMark)
        {
            double ns = 0;
            if (elemMark.Split('-').Count() == 2)
            {
                string[] markNumberParts = elemMark.Split('-').Last().Split('.');
                for (int i = 0; i < markNumberParts.Count(); i++)
                    if (int.TryParse(markNumberParts[i], out int N)) ns += N * Math.Pow(0.01, i);
            }
            return ns;
        }

        #region Comparers
        public class SemiNumericComparer : IComparer<string>
        {
            public int Compare(string s1, string s2)
            {
                if (double.TryParse(s1, out var i1) 
                    && double.TryParse(s2, out var i2))
                {
                    if (i1 > i2)
                    {
                        return 1;
                    }

                    if (i1 < i2)
                    {
                        return -1;
                    }

                    if (i1 == i2)
                    {
                        return 0;
                    }
                }

                var text1 = SplitCharsAndNums(s1);
                var text2 = SplitCharsAndNums(s2);

                if (text1.Length > 1 && text2.Length > 1)
                {
                    for (var i = 0; i < Math.Max(text1.Length, text2.Length); i++)
                    {
                        if (text1[i] != null && text2[i] != null)
                        {
                            var pos = Compare(text1[i], text2[i]);
                            if (pos != 0)
                            {
                                return pos;
                            }
                        }
                        else
                        {
                            //text1[i] is null there for the string is shorter and comes before a longer string.
                            if (text1[i] == null)
                            {
                                return -1;
                            }
                            if (text2[i] == null)
                            {
                                return 1;
                            }
                        }
                    }
                }

                int acceptCase = string.Compare(s1, s2, false);
                int ignoreCase = string.Compare(s1, s2, true);
                if (acceptCase != ignoreCase) acceptCase *= -1;
                return acceptCase;
            }

            private string[] SplitCharsAndNums(string text)
            {
                if (!string.IsNullOrEmpty(text))
                {
                    var sb = new StringBuilder();
                    for (var i = 0; i < text.Length - 1; i++)
                    {
                        if ((!char.IsDigit(text[i]) && char.IsDigit(text[i + 1])) ||
                            (char.IsDigit(text[i]) && !char.IsDigit(text[i + 1])))
                        {
                            sb.Append(text[i]);
                            sb.Append(" ");
                        }
                        else
                        {
                            sb.Append(text[i]);
                        }
                    }

                    sb.Append(text[text.Length - 1]);

                    return sb.ToString().Split(' ');
                }
                else return new string[] { };
            }
        }
        public class StrCmpLogicalComparer : Comparer<string>
        {
            [DllImport("Shlwapi.dll", CharSet = CharSet.Unicode)]
            private static extern int StrCmpLogicalW(string x, string y);

            public override int Compare(string x, string y)
            {
                return StrCmpLogicalW(x, y);
            }
        }
        public class AlphaNumericComparer : IComparer
        {
            public int Compare(object x, object y)
            {
                if (!(x is string s1))
                {
                    return 0;
                }
                if (!(y is string s2))
                {
                    return 0;
                }

                int len1 = s1.Length;
                int len2 = s2.Length;
                int marker1 = 0;
                int marker2 = 0;

                // Walk through two the strings with two markers.
                while (marker1 < len1 && marker2 < len2)
                {
                    char ch1 = s1[marker1];
                    char ch2 = s2[marker2];

                    // Some buffers we can build up characters in for each chunk.
                    char[] space1 = new char[len1];
                    int loc1 = 0;
                    char[] space2 = new char[len2];
                    int loc2 = 0;

                    // Walk through all following characters that are digits or
                    // characters in BOTH strings starting at the appropriate marker.
                    // Collect char arrays.
                    do
                    {
                        space1[loc1++] = ch1;
                        marker1++;

                        if (marker1 < len1)
                        {
                            ch1 = s1[marker1];
                        }
                        else
                        {
                            break;
                        }
                    } while (char.IsDigit(ch1) == char.IsDigit(space1[0]));

                    do
                    {
                        space2[loc2++] = ch2;
                        marker2++;

                        if (marker2 < len2)
                        {
                            ch2 = s2[marker2];
                        }
                        else
                        {
                            break;
                        }
                    } while (char.IsDigit(ch2) == char.IsDigit(space2[0]));

                    // If we have collected numbers, compare them numerically.
                    // Otherwise, if we have strings, compare them alphabetically.
                    string str1 = new string(space1);
                    string str2 = new string(space2);

                    int result;

                    if (char.IsDigit(space1[0]) && char.IsDigit(space2[0]))
                    {
                        int thisNumericChunk = int.Parse(str1);
                        int thatNumericChunk = int.Parse(str2);
                        result = thisNumericChunk.CompareTo(thatNumericChunk);
                    }
                    else
                    {
                        result = str1.CompareTo(str2);
                    }

                    if (result != 0)
                    {
                        return result;
                    }
                }
                return len1 - len2;
            }
        }
        public class SemiNumericComparer2 : IComparer<string>
        {
            public int Compare(string s1, string s2)
            {
                if (IsNumeric(s1) && IsNumeric(s2))
                    return Convert.ToInt32(s1) - Convert.ToInt32(s2);
        
                if (IsNumeric(s1) && !IsNumeric(s2))
                            return -1;

                if (!IsNumeric(s1) && IsNumeric(s2))
                    return 1;

                return string.Compare(s1, s2, true);
            }

            public static bool IsNumeric(object value)
            {
                return int.TryParse(value.ToString(), out _);
            }
        }

        public class XYZCoordsComparer : IComparer<XYZ>
        {
            public int Compare(XYZ p0, XYZ p1)
            {
                bool condition1 = Math.Round(p0.X * 304.8) <= Math.Round(p1.X * 304.8);
                bool condition2 = Math.Round(p0.Y * 304.8) <= Math.Round(p1.Y * 304.8);
                bool condition3 = Math.Round(p0.Z * 304.8) <= Math.Round(p1.Z * 304.8);

                if (condition1 && condition2 && condition3) return -1;
                else if (p0.IsAlmostEqualTo(p1)) return 0;
                else return 1;
            }
        }
        #endregion
    }
    public static class ElementParametersAssistant
    {
        private static Document doc;
        private static Element mainHost;
        private static List<Element> subElems;
        private static Dictionary<object, object> inheritParameters;
        private static Dictionary<object, object> otherParameters;
        private static Dictionary<ElementId, int> levelDict;

        public static List<ElementId> SelectedElemIds;

        public static void InheritValuesFromHost(Element host, Element elem, bool CheckInheritParametersDict)
        {
            mainHost = host;
            if (CheckInheritParametersDict) FillInheritParametersDict();
            doc = host.Document;
            foreach (KeyValuePair<object, object> entity in inheritParameters)
            {
                Parameter par;
                switch (entity.Key)
                {
                    case BuiltInParameter _:
                        par = elem.get_Parameter((BuiltInParameter)entity.Key);
                        break;
                    case string _:
                        {
                            if (Guid.TryParse(entity.Key as string, out Guid guid)) par = elem.get_Parameter(guid);
                            else par = elem.GetParameters(entity.Key as string).First();
                            break;
                        }

                    default:
                        par = null;
                        break;
                }
                if (par != null && !par.IsReadOnly)
                {
                    switch (par.StorageType)
                    {
                        case StorageType.Integer: par.Set((int)entity.Value); break;
                        case StorageType.Double: par.Set((double)entity.Value); break;
                        case StorageType.String: par.Set((string)entity.Value); break;
                        case StorageType.ElementId:
                        {
                            if (entity.Value.GetType() == typeof(string)) par.Set((string)entity.Value);
                            else par.Set((ElementId)entity.Value); 
                            break;
                        }
                    }
                }
            }
            if (Properties.ElementParametersAssistant.Default.bip_Identity_Workset_AllowToSetValue) SetDefaultWorkset(elem);
        }

        public static void InheritValuesForSubsFromHost(Element host)
        {
            mainHost = host;
            FillInheritParametersDict();
            doc = host.Document;
            GetSubElems();
            foreach (Element elem in subElems) InheritValuesFromHost(host, elem, false);
        }

        public static void InheritValuesForSubsFromGroup(Group gr)
        {
            mainHost = gr;
            FillInheritParametersDict();
            doc = gr.Document;
            subElems = (from id in gr.GetMemberIds()
                        select doc.GetElement(id)).ToList();
            foreach (Element elem in subElems) InheritValuesFromHost(gr, elem, false);
        }

        public static void AssignValuesFromLevel(Element elem)
        {
            mainHost = elem;
            doc = elem.Document;
            FillOtherParametersDict();
            if (levelDict == null) FillLevelDict(doc);

            if (mainHost.LevelId != null)
            {
                Level level = doc.GetElement(mainHost.LevelId) as Level;

                if (otherParameters.ContainsKey(pp_Number_OfLevel))
                {
                    int nLvl = 0;
                    if (levelDict.Keys.Contains(mainHost.LevelId)) nLvl = levelDict[mainHost.LevelId];
                    else if (otherParameters[pp_Number_OfLevel] != null) int.TryParse(otherParameters[pp_Number_OfLevel].ToString(), out nLvl);
                    
                    if (nLvl != 0)
                    {
                        if (elem.GetParameters(pp_Number_OfLevel).Count() > 0)
                            elem.GetParameters(pp_Number_OfLevel).First().Set(nLvl);
                        GetSubElems();
                        foreach (Element subElem in subElems)
                            if (!SelectedElemIds.Contains(subElem.Id) && subElem.GetParameters(pp_Number_OfLevel).Count() > 0)
                                subElem.GetParameters(pp_Number_OfLevel).First().Set(nLvl);
                    }
                }

                if (otherParameters.ContainsKey(p_Dims_Elevation) && elem.get_Parameter(Guid.Parse(p_Dims_Elevation)) != null)
                {
                    Parameter par1 = elem.get_Parameter(BuiltInParameter.INSTANCE_SILL_HEIGHT_PARAM) 
                        ?? elem.get_Parameter(BuiltInParameter.GROUP_OFFSET_FROM_LEVEL);
                    if (par1 != null)
                    {
                        double elev = LevelElevationMM(level)/304.8 + par1.AsDouble();
                        elem.get_Parameter(Guid.Parse(p_Dims_Elevation)).Set(elev);
                    }
                }
            }
        }

        public static List<object> GetParameterKeyValuePairAsList(Element elem, object parameterIdent)
        {
            Parameter par = null;
            switch (parameterIdent)
            {
                case BuiltInParameter _:
                    par = elem.get_Parameter((BuiltInParameter)parameterIdent);
                    break;
                case string _:
                    {
                        try
                        {
                            Guid guid = Guid.Parse((string)parameterIdent);
                            par = elem.get_Parameter(guid);
                        }
                        catch
                        {
                            List<Parameter> pars = elem.GetParameters((string)parameterIdent).ToList();
                            if (pars.Count > 0) par = pars.First();
                        }

                        break;
                    }
            }
            if (par != null) return new List<object> { parameterIdent, GetParameterValue(par, elem) };
            else return new List<object> { null, null };
        }

        public static List<object> GetParameterKeyValuePairAsList(Element elem, object parameterIdent, Parameter par2)
        {
            Parameter par = null;
            switch (parameterIdent)
            {
                case BuiltInParameter _:
                    par = elem.get_Parameter((BuiltInParameter)parameterIdent);
                    break;
                case string _:
                    {
                        try
                        {
                            Guid guid = Guid.Parse((string)parameterIdent);
                            par = elem.get_Parameter(guid);
                        }
                        catch
                        {
                            List<Parameter> pars = elem.GetParameters((string)parameterIdent).ToList();
                            if (pars.Count > 0) par = pars.First();
                        }

                        break;
                    }
            }
            if (par != null) return new List<object> { parameterIdent, GetParameterValue(par2, elem) };
            else return new List<object> { null, null };
        }

        public static object GetParameterValue(Parameter par, Element sourceElem)
        {
            object value = null;
            switch (par.StorageType)
            {
                case StorageType.Integer: value = par.AsInteger(); break;
                case StorageType.Double:
                    value = Math.Round(par.AsDouble() * (par.Definition.GetDataType() == SpecTypeId.Length ? 304.8 : 1));
                    break;
                case StorageType.String: value = par.AsString(); break;
                case StorageType.ElementId:
                    {
                        doc = sourceElem.Document;
                        Element valueElem = doc.GetElement(par.AsElementId());
                        if (valueElem is ImageType) value = (valueElem as ImageType).Name;
                        else value = par.AsElementId();
                        break;
                    }
            }
            return value;
        }

        public static string GetElementMark(Element elem)
        {
            if (doc == null) doc = elem.Document;

            List<Parameter> pars = new List<Parameter>
            {
                elem.get_Parameter(BuiltInParameter.ALL_MODEL_MARK),
                elem.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_MARK),
                elem.get_Parameter(new Guid(p_Mark_Item)),
                elem.get_Parameter(new Guid(p_Mark_Construction))
            };
            if (elem is FamilyInstance)
            {
                FamilySymbol sym = (elem as FamilyInstance).Symbol;
                pars.Add(sym.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_MARK));
                pars.Add(sym.get_Parameter(new Guid(p_Mark_Item)));
                pars.Add(sym.get_Parameter(new Guid(p_Mark_Construction)));
            }
            else if (elem is AssemblyInstance)
            {
                AssemblyType at = doc.GetElement((elem as AssemblyInstance).GetTypeId()) as AssemblyType;
                pars.Add(at.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_MARK));
                pars.Add(at.get_Parameter(new Guid(p_Mark_Item)));
                pars.Add(at.get_Parameter(new Guid(p_Mark_Construction)));
            }

                string mark = (from par in pars
                           where par != null && !string.IsNullOrEmpty((string)GetParameterValue(par, elem))
                           select (string)GetParameterValue(par, elem)).FirstOrDefault();
            return mark;
        }

        public static void FillLevelDict(Document doc)
        {
            List<Level> levels = new FilteredElementCollector(doc).OfClass(typeof(Level)).ToElements().Cast<Level>().ToList();
            levels = levels.OrderBy(LevelElevationMM).ToList();
            List<Level> levelsSub0 = (from level in levels
                                         where LevelElevationMM(level) < -500
                                      select level).ToList();
            int nLvlSub0 = -1*levelsSub0.Count;
            int nLvl = 1;
            double currentElev = LevelElevationMM(levels.First());

            levelDict = new Dictionary<ElementId, int>();
            
            foreach (Level level in levels)
            {
                if (levelsSub0.Contains(level))
                {
                    levelDict.Add(level.Id, nLvlSub0);
                    if (level != levels.First() && Math.Abs(LevelElevationMM(level) - currentElev) > 500)
                    {
                        nLvlSub0 += 1;
                        currentElev = LevelElevationMM(level);
                    }
                }
                else
                {
                    levelDict.Add(level.Id, nLvl);
                    if (level != levels.First() && Math.Abs(LevelElevationMM(level) - currentElev) > 500)
                    {
                        nLvl += 1;
                        currentElev = LevelElevationMM(level);
                    } 
                }
                //if (int.TryParse(level.Name.Split(' ').Last(), out int nLvl)) levelDict.Add(level.Id, nLvl);
            }
        }

        public static bool IsParameterExistAndHasValue(Element elem, string parName)
        {
            if (Guid.TryParse(parName, out Guid guid))
            {
                Parameter par = elem.get_Parameter(guid);
                if (par != null && par.HasValue) return true;
                else return false;
            }
            else
            {
                List<Parameter> pars = elem.GetParameters(parName).ToList();
                if (pars != null && pars.Count > 0 && pars.First().HasValue) return true;
                else return false;
            }
        }

        public static Parameter GetParameterFromElement(Element elem, ElementId parId)
        {
            Document doc = elem.Document;
            Parameter par;
#if R2023
            par = elem.get_Parameter((BuiltInParameter)parId.IntegerValue);
            if (par == null) par = doc.GetElement(elem.GetTypeId()).get_Parameter((BuiltInParameter)parId.IntegerValue);
#else
            par = elem.get_Parameter((BuiltInParameter)parId.Value);
            if (par == null) par = doc.GetElement(elem.GetTypeId()).get_Parameter((BuiltInParameter)parId.Value);
#endif
            if (par == null)
            {
                List<Material> mats = ExtractingTools.GetMaterials(elem);
                foreach (Material mat in mats)
                {
#if R2023
                    par = mat.get_Parameter((BuiltInParameter)parId.IntegerValue);
#else
                    par = mat.get_Parameter((BuiltInParameter)parId.Value);
#endif
                    if (par != null) break;
                } 
            }
            return par;
        }

        private static void FillInheritParametersDict()
        {
            inheritParameters = new Dictionary<object, object>();
            //Стадия
            if (Properties.ElementParametersAssistant.Default.bip_Phases_PhaseCreated_AllowToSetValue
                && !Properties.ElementParametersAssistant.Default.bip_Identity_Workset_EnableDefaultValue)
            {
                List<object> keyValuePair = GetParameterKeyValuePairAsList(mainHost, BuiltInParameter.PHASE_CREATED);
                inheritParameters.Add(keyValuePair.First(), keyValuePair.Last());
            }       
            //Блок
            if (Properties.ElementParametersAssistant.Default.p_Identity_Section_AllowToSetValue
                && !Properties.ElementParametersAssistant.Default.p_Identity_Section_EnableDefaultValue
                && IsParameterExistAndHasValue(mainHost, p_Identity_Section))
            {
                List<object> keyValuePair = GetParameterKeyValuePairAsList(mainHost, p_Identity_Section);
                inheritParameters.Add(keyValuePair.First(), keyValuePair.Last());
            }
            //Зона
            if (Properties.ElementParametersAssistant.Default.p_Identity_Zone_AllowToSetValue
               && !Properties.ElementParametersAssistant.Default.p_Identity_Zone_EnableDefaultValue
               && IsParameterExistAndHasValue(mainHost, p_Identity_Zone))
            {
                List<object> keyValuePair = GetParameterKeyValuePairAsList(mainHost, p_Identity_Zone);
                inheritParameters.Add(keyValuePair.First(), keyValuePair.Last());
            }
            //Марка конструкции
            if (Properties.ElementParametersAssistant.Default.p_Mark_Construction_AllowToSetValue
                && !Properties.ElementParametersAssistant.Default.p_Mark_Construction_EnableDefaultValue)
            {
                List<object> keyValuePair = GetParameterKeyValuePairAsList(mainHost, p_Mark_Construction, mainHost.get_Parameter(BuiltInParameter.ALL_MODEL_MARK));
                inheritParameters.Add(keyValuePair.First(), keyValuePair.Last());
            }
            //Эталон
            if (Properties.ElementParametersAssistant.Default.pp_StandartItem_AllowToSetValue
               && !Properties.ElementParametersAssistant.Default.pp_StandartItem_EnableDefaultValue
               && IsParameterExistAndHasValue(mainHost, pp_StandartItem))
            {
                List<object> keyValuePair = GetParameterKeyValuePairAsList(mainHost, pp_StandartItem);
                inheritParameters.Add(keyValuePair.First(), keyValuePair.Last());
            }
            //Этаж
            if (Properties.ElementParametersAssistant.Default.p_Identity_Level_AllowToSetValue
                && !Properties.ElementParametersAssistant.Default.p_Identity_Level_EnableDefaultValue
                && IsParameterExistAndHasValue(mainHost, p_Identity_Level))
            {
                List<object> keyValuePair = GetParameterKeyValuePairAsList(mainHost, p_Identity_Level);
                inheritParameters.Add(keyValuePair.First(), keyValuePair.Last());
            }
            //Номер столбца
            if (Properties.ElementParametersAssistant.Default.pp_Number_OfCol_AllowToSetValue
                && !Properties.ElementParametersAssistant.Default.pp_Number_OfCol_EnableDefaultValue
                && IsParameterExistAndHasValue(mainHost, pp_Number_OfCol))
            {
                List<object> keyValuePair = GetParameterKeyValuePairAsList(mainHost, pp_Number_OfCol);
                inheritParameters.Add(keyValuePair.First(), keyValuePair.Last());
            }
            //Размер_Отметка расположения
            if (Properties.ElementParametersAssistant.Default.p_Dims_Elevation_AllowToSetValue)
                otherParameters.Add(p_Dims_Elevation, null);
        }

        private static void FillOtherParametersDict()
        {
            otherParameters = new Dictionary<object, object>();
            //Рабочий набор
            if (Properties.ElementParametersAssistant.Default.bip_Identity_Workset_AllowToSetValue
                && Properties.ElementParametersAssistant.Default.bip_Identity_Workset_EnableDefaultValue)
                    otherParameters.Add(BuiltInParameter.ELEM_PARTITION_PARAM, Properties.ElementParametersAssistant.Default.bip_Identity_Workset_DefaultValue);
            //Стадия
            if (Properties.ElementParametersAssistant.Default.bip_Phases_PhaseCreated_AllowToSetValue
                && Properties.ElementParametersAssistant.Default.bip_Identity_Workset_EnableDefaultValue)
                    otherParameters.Add(BuiltInParameter.PHASE_CREATED, Properties.ElementParametersAssistant.Default.bip_Phases_PhaseCreated_DefaultValue);
            //Блок
            if (Properties.ElementParametersAssistant.Default.p_Identity_Section_AllowToSetValue
                && Properties.ElementParametersAssistant.Default.p_Identity_Section_EnableDefaultValue)
                    otherParameters.Add(Guid.Parse(p_Identity_Section), Properties.ElementParametersAssistant.Default.p_Identity_Section_DefaultValue);
            //Зона
            if (Properties.ElementParametersAssistant.Default.p_Identity_Zone_AllowToSetValue
                && Properties.ElementParametersAssistant.Default.p_Identity_Zone_EnableDefaultValue)
                    otherParameters.Add(Guid.Parse(p_Identity_Zone), Properties.ElementParametersAssistant.Default.p_Identity_Zone_DefaultValue);
            //Марка конструкции
            if (Properties.ElementParametersAssistant.Default.p_Mark_Construction_AllowToSetValue
                && Properties.ElementParametersAssistant.Default.p_Mark_Construction_EnableDefaultValue)
                    otherParameters.Add(Guid.Parse(p_Mark_Construction), Properties.ElementParametersAssistant.Default.p_Mark_Construction_DefaultValue);
            //Наименование
            if (Properties.ElementParametersAssistant.Default.p_Identity_Name_AllowToSetValue
                && Properties.ElementParametersAssistant.Default.p_Identity_Name_EnableDefaultValue)
                    otherParameters.Add(Guid.Parse(p_Identity_Name), Properties.ElementParametersAssistant.Default.p_Identity_Name_DefaultValue);
            //Главная деталь
            if (Properties.ElementParametersAssistant.Default.p_Identity_MainElement_AllowToSetValue)
            {
                if (Properties.ElementParametersAssistant.Default.p_Identity_MainElement_EnableDefaultValue)
                    otherParameters.Add(Guid.Parse(p_Identity_MainElement), Properties.ElementParametersAssistant.Default.p_Identity_MainElement_DefaultValue);
                else
                    otherParameters.Add(Guid.Parse(p_Identity_MainElement), false);
            }
            //Эталон
            if (Properties.ElementParametersAssistant.Default.pp_StandartItem_AllowToSetValue
                && Properties.ElementParametersAssistant.Default.pp_StandartItem_EnableDefaultValue)
                    otherParameters.Add(pp_StandartItem, Properties.ElementParametersAssistant.Default.pp_StandartItem_DefaultValue);
            //Этаж
            if (Properties.ElementParametersAssistant.Default.p_Identity_Level_AllowToSetValue
                && Properties.ElementParametersAssistant.Default.p_Identity_Level_EnableDefaultValue)
                    otherParameters.Add(Guid.Parse(p_Identity_Level), Properties.ElementParametersAssistant.Default.p_Identity_Level_DefaultValue);
            //Номер этажа
            if (Properties.ElementParametersAssistant.Default.pp_Number_OfLevel_AllowToSetValue)
            {
                object defaultValue = null;
                if (Properties.ElementParametersAssistant.Default.pp_Number_OfLevel_EnableDefaultValue)
                    defaultValue = Properties.ElementParametersAssistant.Default.pp_Number_OfLevel_DefaultValue;
                otherParameters.Add(pp_Number_OfLevel, defaultValue);
            }
            //Размер_Отметка расположения
            if (Properties.ElementParametersAssistant.Default.p_Dims_Elevation_AllowToSetValue)
                otherParameters.Add(p_Dims_Elevation, null);
            //Номер столбца
            if (Properties.ElementParametersAssistant.Default.pp_Number_OfCol_AllowToSetValue)
            {
                object defaultValue = null;
                if (Properties.ElementParametersAssistant.Default.pp_Number_OfCol_EnableDefaultValue)
                    defaultValue = Properties.ElementParametersAssistant.Default.pp_Number_OfCol_DefaultValue;
                otherParameters.Add(pp_Number_OfCol, defaultValue);
            }
        }

        private static void GetSubElems()
        {
            subElems = new List<Element>();
            if (RebarHostData.IsValidHost(mainHost))
            {
                RebarHostData hostData = RebarHostData.GetRebarHostData(mainHost);
                subElems.AddRange(hostData.GetRebarsInHost());
                subElems.AddRange(hostData.GetRebarContainersInHost());
                List<AreaReinforcement> ars = hostData.GetAreaReinforcementsInHost().ToList();
                subElems.AddRange(ars);
                foreach (AreaReinforcement ar in ars)
                {
                    List<RebarInSystem> rebarsInSystem = (from id in ar.GetRebarInSystemIds()
                                                          select doc.GetElement(id) as RebarInSystem).ToList();
                    subElems.AddRange(rebarsInSystem);
                }
            }
            List<FamilyInstance> cis = new ExtractingTools.ConcreteInsertExtractor(doc, mainHost).ToElements();
            if (cis != null && cis.Count > 0) subElems.AddRange(cis);
            foreach (FamilyInstance ci in cis)
            {
                List<FamilyInstance> subs = (from id in ExtractingTools.ExtractFamilyInstanceSubComponents(doc, ci as FamilyInstance)
                                             select doc.GetElement(id) as FamilyInstance).ToList();
                if (subs != null && subs.Count > 0) subElems.AddRange(subs);
            }

            if (mainHost is FamilyInstance)
            {
                List<FamilyInstance> subs = (from id in ExtractingTools.ExtractFamilyInstanceSubComponents(doc, mainHost as FamilyInstance)
                                             select doc.GetElement(id) as FamilyInstance).ToList();
                if (subs != null && subs.Count > 0) subElems.AddRange(subs);
            }

            if (mainHost is Wall)
            {
                List<FamilyInstance> subs = (from id in (mainHost as Wall).FindInserts(false, false, false, false)
                                             where doc.GetElement(id) is FamilyInstance 
                                             && (doc.GetElement(id) as FamilyInstance).Host != null
                                             && (doc.GetElement(id) as FamilyInstance).Host.Id == mainHost.Id
                                             select doc.GetElement(id) as FamilyInstance).ToList();
                if (subs != null && subs.Count > 0) subElems.AddRange(subs);
            }

            if (mainHost is AssemblyInstance)
            {
                List<Element> subs = (from id in (mainHost as AssemblyInstance).GetMemberIds()
                                      select doc.GetElement(id)).ToList();
                if (subs != null && subs.Count > 0) subElems.AddRange(subs);
            }
        }

        private static int LevelElevationMM(Level level)
        {
            return (int)Math.Round(level.Elevation * 304.8);
        }

        private static void SetDefaultWorkset(Element elem)
        {
            string hostWorksetName = mainHost.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).AsValueString();
            string sheetSet = hostWorksetName.Split('_').First();
            if (sheetSet == "КЖ") 
            {
                string structureName = hostWorksetName.Split('_')[1];
                string suffix = null;
                
                if (RebarFilters.All.PassesFilter(elem))
                {
                    string partition = elem.get_Parameter(BuiltInParameter.NUMBER_PARTITION_PARAM).AsString();
                    switch (partition)
                    {
                        case "04_Выпуски": suffix = WorksetAssistant.StructureSuffixes[WorksetStructureSuffix.anchors]; break;
                        default: suffix = WorksetAssistant.StructureSuffixes[WorksetStructureSuffix.reinf]; break;
                    }
                }
                else if (ExtractingTools.ConcreteInsertExtractor.IsConcreteInsert(elem)) suffix = WorksetAssistant.StructureSuffixes[WorksetStructureSuffix.cis];
                else if (elem is AssemblyInstance) suffix = WorksetAssistant.StructureSuffixes[WorksetStructureSuffix.ais];
                else if (VoidFilters.Union.PassesFilter(elem)) suffix = WorksetAssistant.StructureSuffixes[WorksetStructureSuffix.concrete];


                if (!string.IsNullOrEmpty(suffix))
                {
                    string subWorksetName = sheetSet + "_" + structureName + "_" + suffix;
                    Workset defaultWorkset = (from workset in new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset)
                                                where workset.Name == subWorksetName
                                                select workset).FirstOrDefault();
                    if (defaultWorkset != null)
                        elem.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).Set(defaultWorkset.Id.IntegerValue);
                }              
            }
        }

    }
    public static class PhaseAssistant
    {
        private static Document doc;
        private static List<ElementId> allPhaseIds;
        private static List<double> phaseLevelZs;
        private static object elemZ;
        private static List<Parameter> phasePars;

        public static bool IsInitialized = false;

        public static void SetElemPhaseByLevel(Element elem)
        {
            if (!IsInitialized) Initialize(elem.Document);
            elemZ = GeometryTools.GetElementZValue(elem);

            if (elemZ != null)
            {
                GetPhaseParameters(elem);
                ElementId phaseId = null;
                if ((double)elemZ <= phaseLevelZs.First()) phaseId = allPhaseIds.First();
                else if ((double)elemZ > phaseLevelZs.Last()) phaseId = allPhaseIds.Last();
                else
                {
                    for (int i = 0; i < allPhaseIds.Count - 1; i++)
                    {
                        double botLevelZ = phaseLevelZs[i];
                        double topLevelZ = phaseLevelZs[i + 1];
                        if (i < allPhaseIds.Count() && (botLevelZ <= (double)elemZ & (double)elemZ < topLevelZ))
                        {
                            phaseId = allPhaseIds[i];
                            break;
                        }
                    }
                }
                foreach (Parameter phasePar in phasePars) if (phasePar != null && phaseId != null && !phasePar.IsReadOnly) phasePar.Set(phaseId);
            }
        }

        public static void Initialize(Document currentDoc)
        {
            doc = currentDoc;

            allPhaseIds = new FilteredElementCollector(doc).OfClass(typeof(Phase)).ToElementIds().ToList();
            allPhaseIds = allPhaseIds.OrderBy(id => (doc.GetElement(id) as Phase).get_Parameter(BuiltInParameter.PHASE_SEQUENCE_NUMBER).AsInteger()).ToList();
            List<string> allPhaseNames = (from id in allPhaseIds
                             select (doc.GetElement(id) as Phase).Name).ToList();
            phaseLevelZs = (from lvl in new FilteredElementCollector(doc).OfClass(typeof(Level))
                            where allPhaseNames.Contains(lvl.Name)
                            select Math.Round((lvl as Level).Elevation*304.8)).ToList();
            phaseLevelZs = phaseLevelZs.Distinct().ToList();
            phaseLevelZs.Sort();
            phaseLevelZs = (from z in phaseLevelZs
                          select z / 304.8).ToList();
            IsInitialized = true;
        }

        private static void GetPhaseParameters(Element elem)
        {
            phasePars = new List<Parameter>();
            if (elem is Group)
            {
                phasePars = (from id in (elem as Group).GetMemberIds()
                        where !doc.GetElement(id).get_Parameter(BuiltInParameter.PHASE_CREATED).IsReadOnly
                        select doc.GetElement(id).get_Parameter(BuiltInParameter.PHASE_CREATED)).ToList();
            }
            else if (elem is FamilyInstance)
            {
                FamilyInstance parentFI = elem as FamilyInstance;
                while (parentFI != null)
                {
                    parentFI = (elem as FamilyInstance).SuperComponent as FamilyInstance;
                    if (parentFI != null) elem = parentFI;
                }
            }
            if (phasePars.Count == 0 && elem != null) phasePars.Add(elem.get_Parameter(BuiltInParameter.PHASE_CREATED));
        }
    }
#endregion
}
