using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Visual;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using RevitOSA.ExeConcreteTools.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace RevitOSA.ExeConcreteTools.Revit
{

    [Transaction(TransactionMode.Manual)]
    public class AutoVHConnection : IExternalCommand
    {
        private static readonly List<string> _worksetNameParts = ["Опалубка", "ЖБК", "Лестниц"];

        private List<Element> _selectedVerticalElems;
        private List<ElementId> _horizontalElemIds;
        private List<int> _worksetIdsInt;
        private List<DataStructs.ConcreteData> _data;
        private List<ElementId> _failedElemIds;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new(commandData);

            _selectedVerticalElems = [];
            _worksetIdsInt = new FilteredWorksetCollector(inputData.Doc).OfKind(WorksetKind.UserWorkset)
                                .ToList().FindAll(w => _worksetNameParts.Any(np => w.Name.Contains(np))).Select(w => w.Id.IntegerValue).ToList();

            if (!inputData.SelectedElemIds.Any())
            {
                TaskDialog taskDialog = new("RevitOSA: Автосоединение VH")
                {
                    MainInstruction = "Не выбрано ни одного вертикального бетонного элемента (стена или колонна). Команда будет выполнена для всех таких элементов на активном виде. Продолжить?",
                    CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No
                };
                switch (taskDialog.Show())
                {
                    case TaskDialogResult.Yes:
                        _selectedVerticalElems = [.. new FilteredElementCollector(inputData.Doc, inputData.View.Id).WherePasses(StructureElementFilters.ColumnsOrWalls)
                                                        .ToList().FindAll(elem => _worksetIdsInt.Contains(elem.WorksetId.IntegerValue))];
                        break;
                    case TaskDialogResult.No:
                        return Result.Cancelled;
                }

            }

            else _selectedVerticalElems = inputData.SelectedElemIds.Select(id => inputData.Doc.GetElement(id))
                                                    .Where(elem => StructureElementFilters.ColumnsOrWalls.PassesFilter(elem) 
                                                    && _worksetIdsInt.Contains(elem.WorksetId.IntegerValue))
                                                    .ToList();

            if (!_selectedVerticalElems.Any())
            {
                message = "Не найдено ни одного вертикального бетонного элемента (стена или колонна). Команда отменена.";
                return Result.Cancelled;
            }

            ElementFilter horizontalElemsFilter = new LogicalOrFilter(StructureElementFilters.Floors, StructureElementFilters.Beams);
            _horizontalElemIds = [.. new FilteredElementCollector(inputData.Doc).WherePasses(horizontalElemsFilter)
                                    .ToList().FindAll(elem => _worksetIdsInt.Contains(elem.WorksetId.IntegerValue))
                                    .Select(elem => elem.Id)];
            _data = [];

            foreach (Element verticalElem in _selectedVerticalElems)
            {
                BoundingBoxXYZ verticalBBox = verticalElem.get_BoundingBox(null);


                /*Solid verticalSolid = GeometryTools.CreateSolidFromBBox(verticalBBox, verticalBBox.Min);
                ElementFilter filter = new ElementIntersectsSolidFilter(verticalSolid);*/

                Outline verticalOutline = new(verticalBBox.Min, verticalBBox.Max);
                ElementFilter filter = new BoundingBoxIntersectsFilter(verticalOutline);

                DataStructs.ConcreteData data = new()
                {
                    VerticalElement = verticalElem,
                    HorizontalElements = [.. new FilteredElementCollector(inputData.Doc, _horizontalElemIds).WherePasses(filter)]
                };
                _data.Add(data);
            }

            _failedElemIds = [];

            using (Transaction tx = new(inputData.Doc, "RevitOSA: Автосоединение VH"))
            {
                tx.Start();

                foreach (DataStructs.ConcreteData data in _data)
                {
                    foreach (Element horizontalElem in  data.HorizontalElements)
                    {
                        if (!JoinGeometryUtils.AreElementsJoined(inputData.Doc, data.VerticalElement, horizontalElem))
                        {
                            try { JoinGeometryUtils.JoinGeometry(inputData.Doc, data.VerticalElement, horizontalElem); }
                            catch { _failedElemIds.Add(data.VerticalElement.Id); }
                        }
                    }
                }

                tx.Commit();
            }

            if (_failedElemIds.Any())
                MessageBox.Show("Не удалось выполнить автосоединение VH для следующих вертикальных элементов:\n" + _failedElemIds);

            return Result.Succeeded;
        }
    }
}
