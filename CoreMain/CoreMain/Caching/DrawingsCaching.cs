using Autodesk.Revit.DB;
using RevitOSA.CoreMain.Assistants;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Resources;
using System.Text;
using System.Threading.Tasks;

#if COMPANY_FP
using RevitOSA.CoreSettings.ResourcesFP;
using static RevitOSA.CoreSettings.ResourcesFP.RevitParameters;

#else
using RevitOSA.CoreSettings.ResourcesOLP;
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;
#endif

namespace RevitOSA.CoreMain.Caching
{
    public class ViewCache
    {
        private readonly Document doc;
        private string[] nameParts;

        public View View { get; }
        public string Name { get; }
        public string ElemMark { get; }
        public GeometryCache.Directions Dirs { get; }
        public CropBoxCache CropBox { get; }
        public int Scale { get; }
        public ViewCollectors Collectors { get; set; }
        public string ViewportSheetName { get; set; }
        public Element MainElement { get; set; }
        public ViewFunctionalType FunctionalType { get; private set; }
        public List<ElementId> AnnotationIds { get; set; }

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
            CropBox = new CropBoxCache(View.CropBox, Dirs);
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
                    List<Element> voids = (from elemId in elem.GetDependentElements(VoidFilters.Union) select doc.GetElement(elemId)).ToList();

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
        public void GetAnnotationIds()
        {
            AnnotationIds = View.GetDependentElements(AnnotationFilters.AllForView).ToList();
        }

        public class ViewCollectors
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

#if R2023 || R2024 || R2025
            public ForgeTypeId DataType;
#else
            public ParameterType DataType;
#endif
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
                    {
                        Element elem = new FilteredElementCollector(doc, Schedule.Id).WhereElementIsNotElementType().First();
                        Parameter par = ElementParametersAssistant.GetParameterFromElement(elem, sgfData.Field.ParameterId);
                        sgfData.DataType = par.Definition.GetDataType();
                    }
                    else
                    {
                        ParameterElement parElem = doc.GetElement(sgfData.Field.ParameterId) as ParameterElement;
                        InternalDefinition def = parElem.GetDefinition();
                        sgfData.DataType = def.GetDataType();
                    }

#elif R2024 || R2025
                    if (sgfData.Field.ParameterId.Value < 0)
                    {
                        Element elem = new FilteredElementCollector(doc, Schedule.Id).WhereElementIsNotElementType().First();
                        Parameter par = ElementParametersAssistant.GetParameterFromElement(elem, sgfData.Field.ParameterId);
                        sgfData.DataType = par.Definition.GetDataType();
                    }
                    else
                    {
                        ParameterElement parElem = doc.GetElement(sgfData.Field.ParameterId) as ParameterElement;
                        InternalDefinition def = parElem.GetDefinition();
                        sgfData.DataType = def.GetDataType();
                    }

#else
                    if (sgfData.Field.ParameterId.IntegerValue < 0)
                    {
                        Element elem = new FilteredElementCollector(doc, Schedule.Id).WhereElementIsNotElementType().First();
                        Parameter par = elem.get_Parameter((BuiltInParameter)sgfData.Field.ParameterId.IntegerValue);
                        sgfData.DataType = par.Definition.ParameterType;
                    }
                    else
                    {
                        ParameterElement parElem = doc.GetElement(sgfData.Field.ParameterId) as ParameterElement;
                        InternalDefinition def = parElem.GetDefinition();
                        sgfData.DataType = def.ParameterType;
                    }
#endif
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
#if R2024 || R2025
                SchedulableField schedulableIFCGuidField = (from field in Schedule.Definition.GetSchedulableFields()
                                                            where field.ParameterId.Value == (long)BuiltInParameter.IFC_GUID
                                                            select field).FirstOrDefault();
#else
                SchedulableField schedulableIFCGuidField = (from field in Schedule.Definition.GetSchedulableFields()
                                                            where field.ParameterId.IntegerValue == (int)BuiltInParameter.IFC_GUID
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
                            calculatedValues.Add(Schedule.GetCellText(SectionType.Body, i, nCol2), Schedule.GetCellText(SectionType.Body, i, nCol1));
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
#if R2024 || R2025
            if (filterData.Filter.IsDoubleValue || filterData.Filter.IsIntegerValue
                || filterData.ParId.Value == (int)BuiltInParameter.PHASE_CREATED
                || filterData.ParId.Value == (int)BuiltInParameter.SCHEDULE_LEVEL_PARAM)
#else
            if (filterData.Filter.IsDoubleValue || filterData.Filter.IsIntegerValue
                || filterData.ParId.IntegerValue == (int)BuiltInParameter.PHASE_CREATED
                || filterData.ParId.IntegerValue == (int)BuiltInParameter.SCHEDULE_LEVEL_PARAM)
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
#if R2024 || R2025
                        if (string.IsNullOrEmpty(filterData.Value.ToString())) filterRule = new HasValueFilterRule(filterData.ParId);
                        else re = new FilterStringGreater(); 
#else
                        re = new FilterStringGreater();
#endif
                        break;

                    case ScheduleFilterType.GreaterThanOrEqual:
#if R2024 || R2025
                        if (string.IsNullOrEmpty(filterData.Value.ToString())) filterRule = new HasValueFilterRule(filterData.ParId);
                        else re = new FilterStringGreaterOrEqual();
#else
                        re = new FilterStringGreaterOrEqual();
#endif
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
#if R2023 || R2024 || R2025
                    filterRule = new FilterStringRule(pvp, re, filterData.Value.ToString());
#else
                    filterRule = new FilterStringRule(pvp, re, filterData.Value.ToString(), true);
#endif
                }
            }
            if (filterRule != null && filterData.FilterType.ToString().Contains("Not")) filterRule = new FilterInverseRule(filterRule);
            else if (filterRule == null)
            {
#if R2024 || R2025
                switch (filterData.FilterType) 
                {
                    case ScheduleFilterType.HasValue: filterRule = new HasValueFilterRule(filterData.ParId); break;
                    case ScheduleFilterType.HasNoValue: filterRule = new HasNoValueFilterRule(filterData.ParId); break;
                }
#endif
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
        public List<Viewport> Viewports { get; set; }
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
            if (Sheet.get_Parameter(new System.Guid(p_TitleBlock_SheetSet)) != null)
                SheetSetMark = Sheet.get_Parameter(new System.Guid(p_TitleBlock_SheetSet)).AsString();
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
}
