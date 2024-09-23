using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeScheduleTools
{
    [Transaction(TransactionMode.Manual)]
    public class SetScheduleFilterByMarkFromScheduleName : IExternalCommand
    {
        private readonly List<int> markParameterIntIds =
            [
                (int)BuiltInParameter.REBAR_ELEM_HOST_MARK,
            ];

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            if (inputData.SelectedElemIds.Any())
            {
                FilteredElementCollector collector = new FilteredElementCollector(inputData.Doc, inputData.SelectedElemIds).OfClass(typeof(ViewSchedule));

                using (Transaction tx = new(inputData.Doc, "RevitOSA: Корректировка фильтра марки по имени спецификации"))
                {
                    tx.Start();

                    
                    foreach (Element elem in collector)
                    {
                        ScheduleCache sc = new(elem as ViewSchedule);
                        string mark = sc.Name.Split('_').Last();
                        sc.UpdateData(false);

                        foreach (ScheduleCache.FilterData filterData in sc.FiltersData)
                        {
                            if (markParameterIntIds.Contains(filterData.ParId.IntegerValue))
                            {
                                filterData.Filter.SetValue(mark);
                                sc.Schedule.Definition.SetFilter(sc.FiltersData.IndexOf(filterData), filterData.Filter);
                            }
                                
                        }
                    }    

                    tx.Commit();
                }
                return Result.Succeeded;
            }

            else
            {
                message = "Не выбрано ни одной спецификации в диспетчере проекта. Команда отменена.";
                return Result.Failed;
            }
        }
    }
}
