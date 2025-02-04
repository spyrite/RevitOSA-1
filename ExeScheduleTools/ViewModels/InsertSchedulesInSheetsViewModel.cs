using Autodesk.Revit.DB;
using Prism.Commands;
using Prism.Mvvm;
using RevitOSA.ExeScheduleTools.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace RevitOSA.ExeScheduleTools.ViewModels
{
    public class InsertSchedulesInSheetsViewModel : BindableBase
    {
        public string ProjectName { get => _doc.Title; }
        public string UserName { get => _doc.Application.Username; }

        private static FilteredElementCollector _rvtSheetCollector;
        private static List<ViewSchedule> _rvtSchedules;
        private static Document _doc;

        private ObservableCollection<ScheduleModel> _schedules;
        public ObservableCollection<ScheduleModel> Schedules { get => _schedules; set => SetProperty(ref _schedules, value); }

        private ScheduleModel _selectedSchedule;
        public ScheduleModel SelectedSchedule { get => _selectedSchedule; set => SetProperty(ref _selectedSchedule, value); }

        public InsertSchedulesInSheetsViewModel(Document doc, List<ViewSchedule> rvtSchedules)
        {
            _doc = doc;
            _rvtSchedules = rvtSchedules.OrderBy(x => x.Name).ToList();

            _rvtSheetCollector = new FilteredElementCollector(_doc).OfClass(typeof(ViewSheet));
            _schedules = new ObservableCollection<ScheduleModel>();
            foreach (ViewSchedule schedule in _rvtSchedules) _schedules.Add(new ScheduleModel(schedule));
            foreach (ScheduleModel scheduleModel in _schedules) scheduleModel.GetAvailableSheets(_rvtSheetCollector);
        }
    }
}
