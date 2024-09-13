using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeSelectionTools.Revit
{
    [Transaction(TransactionMode.ReadOnly)]
    public class SelectOutOfGroupElements : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            if (!inputData.SelectedElemIds.Any())
            {
                TaskDialog.Show("RevitOSA: Выбор элементов", "Для выполнения команды выберете типы семейств в диспетчере проекта (один или несколько), либо элементы на активном виде.");
                return Result.Succeeded;
            }

            List<ElementType> types = new FilteredElementCollector(inputData.Doc, inputData.SelectedElemIds).WhereElementIsElementType().Cast<ElementType>().ToList();

            types.AddRange((from elem in new FilteredElementCollector(inputData.Doc, inputData.SelectedElemIds).WhereElementIsNotElementType()
                       select inputData.Doc.GetElement(elem.GetTypeId()) as ElementType).Distinct());


            List < ElementId > elemIdsToSelect = new List<ElementId>();
            ElementFilter filter = new ElementIsElementTypeFilter(true);

            foreach (ElementType type in types)
            {
                List<ElementId> allElemIds = type.GetDependentElements(filter).ToList();
                List<ElementId> outOfGroupElemIds = allElemIds.FindAll(id => (inputData.Doc.GetElement(id).GetTypeId().IntegerValue == type.Id.IntegerValue
                                                                                && inputData.Doc.GetElement(id).GroupId == ElementId.InvalidElementId)).ToList();
                elemIdsToSelect.AddRange(outOfGroupElemIds);
            }

            if (elemIdsToSelect.Any())
            {
                inputData.UISel.SetElementIds(elemIdsToSelect);
                inputData.UIDoc.RefreshActiveView();
            }
            else TaskDialog.Show("RevitOSA: Выбор элементов", "Элементов выбранных типов вне групп не обнаружено.");

            return Result.Succeeded;
        }
    }
}
