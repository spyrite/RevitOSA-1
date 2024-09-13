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
    public class SelectOutOfGroupElements : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            List<ElementType> types = new FilteredElementCollector(inputData.Doc, inputData.SelectedElemIds)
                .OfClass(typeof(ElementType)).Cast<ElementType>().ToList();

            if (!types.Any())
            {
                TaskDialog.Show("RevitOSA: Выбор элементов", "Для выполнения команды выберете типы семейств в диспетчере проекта (один или несколько).");
                return Result.Succeeded;
            }

            List<ElementId> elemsToSelect = new List<ElementId>();
            foreach (ElementType type in types)
            {
                
            }
        }
    }
}
