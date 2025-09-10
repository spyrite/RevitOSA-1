using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeSelectionTools
{

    [Transaction(TransactionMode.ReadOnly)]
    public class SelectLevelDependentElems : IExternalCommand
    {
        private List<BuiltInParameter> _levelParametersIds = 
            [
            BuiltInParameter.WALL_BASE_CONSTRAINT,
            BuiltInParameter.FAMILY_BASE_LEVEL_PARAM,
            BuiltInParameter.LEVEL_PARAM,
            BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM
            ];

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            List<ElementId> levelDependentIds = new List<ElementId>();
            foreach (ElementId levelId in inputData.SelectedElemIds.FindAll(id => inputData.Doc.GetElement(id) is Level))
            {
                List<Element> elems = new FilteredElementCollector(inputData.Doc, inputData.View.Id).WherePasses(StructureElementFilters.Union).ToElements().ToList();
                levelDependentIds.AddRange(from elem in elems
                                           where IsElemBelongToLevel(elem, levelId)
                                           select elem.Id);
            }

            if (levelDependentIds.Any()) { inputData.UISel.SetElementIds(levelDependentIds); return Result.Succeeded; }
            else { TaskDialog.Show("RevitOSA - Выбор зависимых от уровня элементов", "Зависимые от выбранного уровня элементы не найдены.");  return Result.Cancelled; }

            }

        private bool IsElemBelongToLevel(Element elem, ElementId lvlId)
        {
            bool condition = false;

            foreach (BuiltInParameter parId in _levelParametersIds)
                if (elem.get_Parameter(parId) != null)
                {
                    condition = elem.get_Parameter(parId).AsElementId() == lvlId;
                    break;
                }

            if (condition) return true;

            return false;
        }
    }
}
