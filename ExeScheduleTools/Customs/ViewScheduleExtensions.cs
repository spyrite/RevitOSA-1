using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeScheduleTools.Customs
{
    public static class ViewScheduleExtensions
    {
        public static double GetScheduleWidth (this ViewSchedule schedule)
        {
            double width = 0;
            TableSectionData scheduleBodyData = schedule.GetTableData().GetSectionData(SectionType.Body);
            for (int i = 0; i < scheduleBodyData.NumberOfColumns; i++) width += scheduleBodyData.GetColumnWidth(i);
            return width;
        }
    }
}
