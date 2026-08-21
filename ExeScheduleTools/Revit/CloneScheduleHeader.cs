using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.ExeScheduleTools.Customs;
using RevitOSA.ExeScheduleTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeScheduleTools.Revit
{
    [Transaction (TransactionMode.Manual)]
    public class CloneScheduleHeader : IExternalCommand
    {
        public static UIDocument UIDoc;
        public static Document Doc;

        private List<ElementId> _selectedElemIds;

        private ViewSchedule _sourceSchedule;
        private List<ViewSchedule> _targetSchedules;

        private TableSectionData _sourceHeaderData;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            //Инициализация
            UIDoc = commandData.Application.ActiveUIDocument;
            Doc = commandData.Application.ActiveUIDocument.Document;
            

            if (Doc.IsFamilyDocument)
            {
                message = "Активный документ является семейством. Данная команда не поддерживает работу с семействами. Отмена.";
                return Result.Cancelled;
            }

            _selectedElemIds = [.. UIDoc.Selection.GetElementIds()];

            _targetSchedules = [];
            if (Doc.ActiveView is ViewSchedule) _targetSchedules.Add(Doc.ActiveView as ViewSchedule);
            else if (_selectedElemIds.Any())
            {
                _targetSchedules.AddRange(new FilteredElementCollector(Doc, _selectedElemIds).OfClass(typeof(ViewSchedule)).Cast<ViewSchedule>());
                _targetSchedules.AddRange(new FilteredElementCollector(Doc, _selectedElemIds).OfClass(typeof(ScheduleSheetInstance)).Cast<ScheduleSheetInstance>()
                                    .Select(ssi => ssi.ScheduleId.GetElement(Doc) as ViewSchedule));
            }

            if (!_targetSchedules.Any())
            {
                message = "Активный вид не является спецификацией и не выбрано ни одной спецификации ни на листе, ни в диспетчере проекта. Команда отменена.";
                return Result.Cancelled;
            }

            SelectSourceScheduleView selectView = new(Doc);
            if (selectView.ShowDialog() != true)
                return Result.Cancelled;

            _sourceSchedule = new FilteredElementCollector(Doc).OfClass(typeof(ViewSchedule))
                .FirstOrDefault(schedule => schedule.Name == Properties.CloneScheduleHeader.Default.SourceScheduleName)
                as ViewSchedule;

            if (_sourceSchedule == null)
            {
                message = "Не найдена исходная спецификация для копирования заголовка. Команда отменена.";
                return Result.Cancelled;
            }

            _sourceHeaderData = _sourceSchedule.GetTableData().GetSectionData(SectionType.Header);

            if (_sourceHeaderData == null)
            {
                message = "Выбранная исходная спецификация не имеет заголовка. Копирование невозможно. Команда отменена";
                return Result.Cancelled;
            }

            using(Transaction tx = new(Doc, "RevitOSA: Копирование заголовка спецификации"))
            {
                tx.Start();

                foreach (ViewSchedule targetSchedule in _targetSchedules)
                {
                    //Сброс заголовка целевой спецификации
                    targetSchedule.Definition.ShowHeaders = true;
                    TableSectionData targetHeaderData = targetSchedule.GetTableData().GetSectionData(SectionType.Header);
                    int nRows = targetHeaderData.NumberOfRows;
                    int nCols = targetHeaderData.NumberOfColumns;

                    for (int i = nRows - 1; i > 0; i--) targetHeaderData.RemoveRow(i);
                    for (int i = nCols - 1; i > 0; i--) targetHeaderData.RemoveColumn(i);
                    targetHeaderData.ClearCell(0, 0);
                    targetHeaderData.ResetCellOverride(0, 0);

                    //Сопоставление количества строк и столбцов исходной и целевой спецификаций
                    for (int i = 1; i < _sourceHeaderData.NumberOfRows; i++) targetHeaderData.InsertRow(i);
                    for (int i = 1; i < _sourceHeaderData.NumberOfColumns; i++) targetHeaderData.InsertColumn(i);

                    //Поиск объединенных ячеек исходной спецификации
                    List<TableMergedCell> sourceMergedCells = [];
                    for (int i = 0; i < _sourceHeaderData.NumberOfRows; i++)
                        for (int j = 0; j < _sourceHeaderData.NumberOfColumns; j++)
                        {
                            TableMergedCell mergedCell = _sourceHeaderData.GetMergedCell(i, j);
                            if (!sourceMergedCells.Contains(mergedCell)) sourceMergedCells.Add(mergedCell);
                        }

                    //Объединение ячеек целевой спецификации в соответствии с найденными ячейками исходной спецификации
                    foreach (TableMergedCell sourceMergeCell in sourceMergedCells) targetHeaderData.MergeCells(sourceMergeCell);

                    //Сопоставление стиля и текста ячеек целевой спецификации с ячейками исходной спецификации
                    double columnWidthScale = targetSchedule.GetScheduleWidth() / _sourceSchedule.GetScheduleWidth();

                    for (int i = 0; i < _sourceHeaderData.NumberOfRows; i++)
                    {
                        targetHeaderData.SetRowHeight(i, _sourceHeaderData.GetRowHeight(i));

                        for (int j = 0; j < _sourceHeaderData.NumberOfColumns; j++)
                        {
                            if (i == 0) targetHeaderData.SetColumnWidth(j, _sourceHeaderData.GetColumnWidth(j) * columnWidthScale);

                            targetHeaderData.SetCellStyle(i, j, _sourceHeaderData.GetTableCellStyle(i, j));
                            targetHeaderData.SetCellText(i, j, _sourceHeaderData.GetCellText(i, j));
                        }
                    }
                }

                tx.Commit();
            }    

            return Result.Succeeded;
        }
    }
}
