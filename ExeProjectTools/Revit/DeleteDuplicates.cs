using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeProjectTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class DeleteDuplicates : IExternalCommand
    {
        private readonly List<string> _warningDiscriptions = new List<string>
        {
            "В одном и том же месте имеются идентичные арматурные стержни. Это приведет к удвоению количества в спецификациях.",
            "В одном и том же месте имеются идентичные экземпляры. Это приведет к дублированию позиций в спецификациях.",
            "Выделенные стены перекрываются. Одна из них может быть проигнорирована при поиске границ помещения. Используйте команду \"Разрешить вырезание геометрии\" для внедрения одной стены в другую ."
        };

        private readonly string _helpText = "В каждой паре дублирующихся элементов будет произведена попытка сохранить тот элемент, который имеет зависимые размеры и марки на чертежах. " +
            "В случае неудачной попытки, либо наличия таких зависимых аннотаций у обоих элементов - будет удален элемент с \"младшим\" ID (численное значение которого больше).";

        private readonly ElementFilter _annFilter = new LogicalOrFilter(
        [
            new ElementClassFilter(typeof(Dimension)),
            new ElementClassFilter(typeof(SpotDimension)),
            new ElementClassFilter(typeof(IndependentTag))
        ]);
        

        private Document _doc;

        private List<FailureMessage> _allWarnings;
        private List<FailureMessage> _rebarWarnings;
        private List<FailureMessage> _instanceWarnings;
        private List<FailureMessage> _wallWarnings;

        private List<ElementId> _idsToDelete;

        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            _doc = uidoc.Document;

            _allWarnings = _doc.GetWarnings().ToList().FindAll(w => _warningDiscriptions.Contains(w.GetDescriptionText()));

            if (!_allWarnings.Any()) { TaskDialog.Show("RevitOSA - Очистка дубликтов", "Дубликаты в активном документе не обнаружены."); return Result.Cancelled; }

            _rebarWarnings = [.. _allWarnings.FindAll(w => w.GetDescriptionText() == _warningDiscriptions[0])];
            _instanceWarnings = [.. _allWarnings.FindAll(w => w.GetDescriptionText() == _warningDiscriptions[1])];
            _wallWarnings = [.. _allWarnings.FindAll(w => w.GetDescriptionText() == _warningDiscriptions[2])];
            _idsToDelete = [];

            //Обработка дубликатов "Несущей арматуры"
            if (_rebarWarnings.Any())
            {
                TaskDialog td = new("RevitOSA - Очистка дубликтов")
                {
                    MainInstruction = GetDuplicateStarting(_rebarWarnings.Count) + $" {_rebarWarnings.Count} " + GetDuplicateEnding(_rebarWarnings.Count) + " категории \"Несущая арматура\" в активном документе. " +
                    "Удалить дубликаты?",
                    MainContent = _helpText,
                    CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No
                };

                if (td.Show() == TaskDialogResult.Yes)
                    foreach (FailureMessage warning in _rebarWarnings)
                        _idsToDelete.Add(GetIdToDelete([.. warning.GetFailingElements()]));
            }

            //Обработка дубликатов экземпляров остальных категорий
            if (_instanceWarnings.Any())
            {
                TaskDialog td = new("RevitOSA - Очистка дубликтов")
                {
                    MainInstruction = GetDuplicateStarting(_instanceWarnings.Count) + $" {_instanceWarnings.Count} " + GetDuplicateEnding(_instanceWarnings.Count) + " прочих категорий в активном документе. " +
                    "Удалить дубликаты?",
                    MainContent = _helpText,
                    CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No
                };

                if (td.Show() == TaskDialogResult.Yes)
                    foreach (FailureMessage warning in _instanceWarnings)
                        _idsToDelete.Add(GetIdToDelete([.. warning.GetFailingElements()]));
            }

            //Обработка дубликатов "Стен" при наложении
            if (_wallWarnings.Any())
            {
                TaskDialog td = new("RevitOSA - Очистка дубликтов")
                {
                    MainInstruction = GetDuplicateStarting(_wallWarnings.Count) + $" {_wallWarnings.Count} " + GetDuplicateEnding(_wallWarnings.Count) + " категории \"Стена\" в активном документе. " +
                    "Удалить дубликаты?",
                    MainContent = _helpText,
                    CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No
                };

                if (td.Show() == TaskDialogResult.Yes)
                    foreach (FailureMessage warning in _wallWarnings)
                        _idsToDelete.Add(GetIdToDelete([.. warning.GetFailingElements()]));
            }

            if (_idsToDelete.Any())
            {
                using (Transaction tx = new(_doc, "Очистка дубликатов"))
                {
                    tx.Start();

                    try
                    {
                        _doc.Delete(_idsToDelete);
                        tx.Commit();
                        TaskDialog.Show("RevitOSA - Очистка дубликтов", $"Дубликаты успешно удалены в количестве: {_idsToDelete.Count}");
                    }
                    catch
                    {
                        tx.RollBack();
                        TaskDialog.Show("RevitOSA - Очистка дубликтов", "Сбой процесса удаления. Команада отменена.");
                    }
                }

                return Result.Succeeded;
            }

            else { TaskDialog.Show("RevitOSA - Очистка дубликтов", "Команда отменена пользователем."); return Result.Cancelled; }
        }

        private string GetDuplicateStarting(int n)
        {
            List<bool> conditions = new List<bool>
            {
                n.ToString().EndsWith("1"),
                n == 11,
            };

            if (conditions[0] & !conditions[1]) return "Обнаружен";
            else return "Обнаружено";
        }
        private string GetDuplicateEnding(int n)
        {
            List<bool> conditions = new List<bool>
            {
                n.ToString().EndsWith("1"),
                n.ToString().EndsWith("11"),
                n.ToString().EndsWith("2") | n.ToString().EndsWith("3") | n.ToString().EndsWith("4"),
                n.ToString().EndsWith("12") | n.ToString().EndsWith("13") | n.ToString().EndsWith("14")
            };
            if (conditions[0] & !conditions[1]) return "дубликат";
            else if (conditions[2] & !conditions[2]) return "дубликата";
            else return "дубликатов";
        }

        private ElementId GetIdToDelete(List<ElementId> ids)
        {
            List<bool> conditions =
            [
                ids.Count != 2,
                _doc.GetElement(ids[0]).GetDependentElements(_annFilter).Any(),
                _doc.GetElement(ids[1]).GetDependentElements(_annFilter).Any(),
            ];

            return (conditions[0], conditions[1], conditions[2]) switch
            {
                (true, _, _) => null,
                (false, true, false) => ids[0],
                (false, false, true) => ids[1],
                _ => ids.Find(id => id.IntegerValue == ids.Select(id => id.IntegerValue).Max()),
            };
        }
    }
}
