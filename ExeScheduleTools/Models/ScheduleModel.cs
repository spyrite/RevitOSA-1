using Autodesk.Revit.DB;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Autodesk.Revit.DB.SpecTypeId;

namespace RevitOSA.ExeScheduleTools.Models
{
    public class ScheduleModel : BindableBase
    {
        private static readonly Guid _dirParameterGUID = new("f3ce110c-806b-4581-82fa-17fe5fd900b2"); //Директория
        private static readonly Guid _sheetSetParameterGUID = new ("22c659e7-53b7-42b6-b73c-839c152b907b"); //Раздел
        private static readonly Guid _sheetSetParameterGUID2 = new("fde0eeec-96b1-43ab-bfc7-e9725052835e"); //OLP_Ш_Комплект чертежей

        private string _dir;
        private string _sheetSet;


        public string Name { get; private set; }
        public Document Doc { get; private set; }
        public ElementId Id { get; private set; }
        public Dictionary<string, ViewSheet> AvailableSheets { get; private set; }
        public ViewSchedule Schedule { get; private set; }


        private bool _scheduleChecked;
        public bool ScheduleChecked { get => _scheduleChecked; set => SetProperty(ref _scheduleChecked, value); }

        private ViewSheet _selectedSheet;
        public ViewSheet SelectedSheet
        {
            get => _selectedSheet;
            set
            {
                SetProperty(ref _selectedSheet, value);
            }
        }

        public ScheduleModel(ViewSchedule schedule)
        {
            Id = schedule.Id;
            Doc = schedule.Document;
            Name = schedule.Name;
            Schedule = schedule;

            _dir = schedule.get_Parameter(_dirParameterGUID).AsString();
            _sheetSet = schedule.get_Parameter(_sheetSetParameterGUID).AsString();
        }

        public void GetAvailableSheets(FilteredElementCollector sheetCollector)
        {
            AvailableSheets = (from sheet in sheetCollector.Cast<ViewSheet>().OrderBy(s => s.SheetNumber)
                               where sheet.get_Parameter(_dirParameterGUID).AsString() == _dir
                               && sheet.get_Parameter(_sheetSetParameterGUID2).AsString() == _sheetSet
                               select new KeyValuePair<string, ViewSheet>(sheet.SheetNumber + " : " + sheet.Name, sheet)).ToDictionary(x => x.Key, x => x.Value);
        }
    }
}
