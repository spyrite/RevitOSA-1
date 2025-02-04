using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExtensibleStorage;
using Autodesk.Revit.Exceptions;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreSettings.Properties;
using RevitOSA.ExeScheduleTools.Resources;
using RevitOSA.ExeScheduleTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace RevitOSA.ExeScheduleTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class SetScheduleFilterOfLink : IExternalCommand
    {
        //private InternalDefinition _definition;
        public static string LinkName { get; set; }

        public struct FilterData
        {
            public ScheduleFilter Filter;
            public ScheduleField Field;
            public string FieldName;
            public ScheduleFilterType FilterType;
            public ElementId ParId;
            public object Value;
            public FilterRule Rule;
            public int Index;
        }

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            if (inputData.SelectedElemIds.Count == 0)
            {
                message = "Не выбрано ни одной спецификации в диспетчере проекта. Команда отменена";
                return Result.Cancelled;
            }

            List<ViewSchedule> viewSchedules = (from id in inputData.SelectedElemIds
                                               where inputData.Doc.GetElement(id) is ViewSchedule
                                               select inputData.Doc.GetElement(id) as ViewSchedule).ToList();
            if (viewSchedules.Count == 0)
            {
                message = "Не выбрано ни одной спецификации в диспетчере проекта. Команда отменена";
                return Result.Cancelled;
            }

            bool? result = new SelectLinkView(inputData.Doc).ShowDialog();

            if (result == true && LinkName != null)
            {
                using (Transaction tx = new(inputData.Doc, "RevitOSA: Включить в спецификациях связи"))
                {
                    tx.Start();

                    foreach (ViewSchedule viewSchedule in viewSchedules)
                    {
                        viewSchedule.ViewTemplateId = ElementId.InvalidElementId;
                        ReplaceOLPRoomTypeByRoomTypeFilter(viewSchedule);
                        FixSquareAccuracy(viewSchedule);
                        FixNSectionAccuracy(viewSchedule);
                        FixNLevelAccuracy(viewSchedule);
                        FixLevelFilter(viewSchedule);
                        SetScheduleName(viewSchedule);

                        viewSchedule.Definition.IncludeLinkedFiles = true;
                        AddOfLinkFilter(viewSchedule);
                    }

                    tx.Commit();
                }

                return Result.Succeeded;
            }

            else if (result == true && LinkName == null)
            {
                message = "Не выбрана связь. Команда отменена";
                return Result.Cancelled;
            }

            return Result.Cancelled;
        }

        private void ReplaceOLPRoomTypeByRoomTypeFilter(ViewSchedule schedule)
        {
            List<FilterData> filtersData = GetFiltersData(schedule);
            FilterData sourceFilterData = filtersData.Find(data => data.FieldName == "OLP_Тип помещения");

            if (sourceFilterData.Value != null)
            {
                List<ScheduleField> fields = schedule.Definition.GetFieldOrder().Select(id => schedule.Definition.GetField(id)).ToList();
                ScheduleField targetScheduleField;

                if (!fields.Select(x => x.ParameterId.IntegerValue).Contains(25914973))
                {
                    targetScheduleField = schedule.Definition.AddField(ScheduleFieldType.Instance, new ElementId(25914973));
                    targetScheduleField.IsHidden = true;
                }
                else
                {
                    targetScheduleField = fields.Find(x => x.ParameterId.IntegerValue == 25914973);
                }

                int.TryParse(schedule.Document.GetElement(sourceFilterData.Value as ElementId).Name.Split('_')[0], out int filterValue);

                ScheduleFilter scheduleFilter = new(targetScheduleField.FieldId, sourceFilterData.FilterType, filterValue);
                schedule.Definition.InsertFilter(scheduleFilter, sourceFilterData.Index);
            }
        }


        private void AddOfLinkFilter(ViewSchedule schedule)
        {
            ElementId parId = new ElementId(BuiltInParameter.RVT_LINK_INSTANCE_NAME);
            List<ScheduleField> fields = schedule.Definition.GetFieldOrder().Select(id => schedule.Definition.GetField(id)).ToList();
            ScheduleField scheduleField;
            if (!fields.Select(x => x.ParameterId.IntegerValue).Contains(parId.IntegerValue))
            {
                scheduleField = schedule.Definition.AddField(ScheduleFieldType.RevitLinkInstance, parId);
                scheduleField.IsHidden = true;
            }
            else
            {
                scheduleField = fields.Find(x => x.ParameterId.IntegerValue == parId.IntegerValue);
            }

            List<FilterData> filtersData = GetFiltersData(schedule);
            FilterData sourceFilterData = filtersData.Find(data => data.ParId.IntegerValue == parId.IntegerValue);
            ScheduleFilter scheduleFilter = new(scheduleField.FieldId, ScheduleFilterType.Equal, LinkName);

            if (sourceFilterData.Value != null)
            {
                schedule.Definition.RemoveFilter(sourceFilterData.Index);
                schedule.Definition.InsertFilter(scheduleFilter, sourceFilterData.Index);
            }
            else
            {    
                schedule.Definition.AddFilter(scheduleFilter);
            }
        }

        private List<FilterData> GetFiltersData(ViewSchedule schedule)
        {
            List<FilterData> filtersData = new List<FilterData>();
            int i = 0;
            foreach (ScheduleFilter filter in schedule.Definition.GetFilters().ToList())
            {
                FilterData filterData = new FilterData
                {
                    Filter = filter,
                    Field = schedule.Definition.GetField(filter.FieldId),
                    FieldName = schedule.Definition.GetField(filter.FieldId).GetName(),
                    Index = i++
                };
                if (filterData.Field.HasSchedulableField)
                {
                    filterData.FilterType = filter.FilterType;
                    filterData.ParId = filterData.Field.GetSchedulableField().ParameterId;
                    filterData.Value = GetFilterValue(filter);
                };
                filtersData.Add(filterData);
            }
            return filtersData;
        }

        private object GetFilterValue(ScheduleFilter filter)
        {
            if (filter.IsDoubleValue) return filter.GetDoubleValue();
            else if (filter.IsElementIdValue) return filter.GetElementIdValue();
            else if (filter.IsIntegerValue) return filter.GetIntegerValue();
            else if (filter.IsStringValue) return filter.GetStringValue();
            else return null;
        }

        private void FixSquareAccuracy(ViewSchedule schedule)
        {
            InternalDefinition definition = (from s in new FilteredElementCollector(schedule.Document).OfClass(typeof(SharedParameterElement)).Cast<SharedParameterElement>()
                                            where s.GetDefinition().Name == "OLP_Площадь"
                                            select s.GetDefinition()).FirstOrDefault();
            if (definition != null)
            {
                List<ScheduleField> fields = schedule.Definition.GetFieldOrder().Select(id => schedule.Definition.GetField(id)).ToList();
                ScheduleField field = fields.Find(x => x.ParameterId.IntegerValue == definition.Id.IntegerValue);
                if (field != null)
                {
                    FormatOptions options = field.GetFormatOptions();
                    if (options.UseDefault == true)
#if REVIT2019
                        options = schedule.Document.GetUnits().GetFormatOptions(UnitType.UT_Area);
                        options.UnitSymbol = UnitSymbolType.UST_NONE;
#else
                        options = schedule.Document.GetUnits().GetFormatOptions(SpecTypeId.Area);
                        options.SetSymbolTypeId(new ForgeTypeId());
#endif

                    options.UseDefault = false;
                    options.Accuracy = 0.01;
                    options.SuppressTrailingZeros = true;
                    
                    field.SetFormatOptions(options);
                }
            }
        }

        private void FixNSectionAccuracy(ViewSchedule schedule)
        {
            InternalDefinition definition = (from s in new FilteredElementCollector(schedule.Document).OfClass(typeof(SharedParameterElement)).Cast<SharedParameterElement>()
                                             where s.GetDefinition().Name == "OLP_Номер секции"
                                             select s.GetDefinition()).FirstOrDefault();
            if (definition != null)
            {
                List<ScheduleField> fields = schedule.Definition.GetFieldOrder().Select(id => schedule.Definition.GetField(id)).ToList();
                ScheduleField field = fields.Find(x => x.ParameterId.IntegerValue == definition.Id.IntegerValue);
                if (field != null)
                {
                    FormatOptions options = field.GetFormatOptions();
                    if (options.UseDefault == true)
#if REVIT2019
                        options = schedule.Document.GetUnits().GetFormatOptions(UnitType.UT_Currency);
#else
                        options = schedule.Document.GetUnits().GetFormatOptions(SpecTypeId.Currency);
#endif

                    options.UseDefault = false;
                    options.Accuracy = 0.01;
                    options.SuppressTrailingZeros = true;

                    field.SetFormatOptions(options);
                }
            }
        }

        private void FixNLevelAccuracy(ViewSchedule schedule)
        {
            InternalDefinition definition = (from s in new FilteredElementCollector(schedule.Document).OfClass(typeof(SharedParameterElement)).Cast<SharedParameterElement>()
                                             where s.GetDefinition().Name == "OLP_Этаж"
                                             select s.GetDefinition()).FirstOrDefault();
            if (definition != null)
            {
                List<ScheduleField> fields = schedule.Definition.GetFieldOrder().Select(id => schedule.Definition.GetField(id)).ToList();
                ScheduleField field = fields.Find(x => x.ParameterId.IntegerValue == definition.Id.IntegerValue);
                if (field != null)
                {
                    FormatOptions options = field.GetFormatOptions();
                    if (options.UseDefault == true)
#if REVIT2019
                        options = schedule.Document.GetUnits().GetFormatOptions(UnitType.UT_Currency);
#else
                        options = schedule.Document.GetUnits().GetFormatOptions(SpecTypeId.Currency);
#endif

                    options.UseDefault = false;
                    options.Accuracy = 0.01;
                    options.SuppressTrailingZeros = true;

                    field.SetFormatOptions(options);
                }
            }
        }

        private void FixLevelFilter(ViewSchedule schedule)
        {
            InternalDefinition definition = (from s in new FilteredElementCollector(schedule.Document).OfClass(typeof(SharedParameterElement)).Cast<SharedParameterElement>()
                                             where s.GetDefinition().Name == "OLP_Этаж"
                                             select s.GetDefinition()).FirstOrDefault();
            if (definition != null)
            {
                List<ScheduleField> fields = schedule.Definition.GetFieldOrder().Select(id => schedule.Definition.GetField(id)).ToList();
                ScheduleField field = fields.Find(x => x.ParameterId.IntegerValue == definition.Id.IntegerValue);
                if (field == null)
                {
                    field = schedule.Definition.AddField(ScheduleFieldType.Instance, definition.Id);
                    field.IsHidden = true;
                }
                List<FilterData> filtersData = GetFiltersData(schedule);
                FilterData sourceFilterData = filtersData.Find(data => data.ParId.IntegerValue == definition.Id.IntegerValue);
                double levelValue = LevelKeyWords.FromScheduleName[LevelKeyWords.FromScheduleName.Keys.ToList().Find(key => schedule.Name.Contains(key))];


                ScheduleFilter scheduleFilter = new(field.FieldId, ScheduleFilterType.Equal, levelValue);

                if (sourceFilterData.Value != null)
                {
                    schedule.Definition.RemoveFilter(sourceFilterData.Index);
                    schedule.Definition.InsertFilter(scheduleFilter, sourceFilterData.Index);
                }
                else
                {
                    schedule.Definition.AddFilter(scheduleFilter);
                }

            }
        }

        private void SetScheduleName(ViewSchedule schedule)
        {
            TableSectionData tsd = schedule.GetTableData().GetSectionData(0);
            tsd.SetCellText(0, 0, schedule.Name.Substring(10));

            /*TableCellStyle cs = tsd.GetTableCellStyle(0, 0);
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
                cs.BorderBottomLineStyle = (doc.GetElement(new ElementId(ScheduleSettings.Default.scheduleBorderLineStyle_IntId)) as GraphicsStyle).GraphicsStyleCategory.Id;
            }

            tsd.SetCellStyle(0, 0, cs);*/
        }

        
    }
}
