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
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.SelectedElemId != null && inputData.Doc.GetElement(inputData.SelectedElemId) is Level)
            {
                List<Element> elems = new FilteredElementCollector(inputData.Doc, inputData.View.Id).WherePasses(StructureElementFilters.Union).ToElements().ToList();
                ElementId selectedLevelId = inputData.SelectedElemId;
                List<ElementId> levelDependentIds = (from elem in elems
                                                     where IsElemBelongToLevel(elem, selectedLevelId)
                                                     select elem.Id).ToList();

                inputData.UISel.SetElementIds(levelDependentIds);
            }

            return Result.Succeeded;
        }

        private bool IsElemBelongToLevel(Element elem, ElementId lvlId)
        {
            bool condition = false;

            if (elem.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT) != null) condition = elem.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT).AsElementId() == lvlId;
            else if (elem.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM) != null) condition = elem.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId() == lvlId;
            else if (elem.get_Parameter(BuiltInParameter.LEVEL_PARAM) != null) condition = elem.get_Parameter(BuiltInParameter.LEVEL_PARAM).AsElementId() == lvlId;

            if (condition) return true;

            return false;
        }
    }
}
