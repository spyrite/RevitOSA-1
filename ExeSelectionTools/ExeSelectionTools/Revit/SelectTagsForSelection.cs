using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeSelectionTools
{
    [Transaction(TransactionMode.ReadOnly)]
    public class SelectTagsForSelection : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
#if R2022 || R2023 || R2024 || R2025

            InputData inputData = new InputData(commandData);
            List<ElementId> tagIds = (from tag in new FilteredElementCollector(inputData.Doc, inputData.View.Id).OfClass(typeof(IndependentTag)).Cast<IndependentTag>()
                                      where inputData.SelectedElemIds.Intersect(tag.GetTaggedLocalElementIds()).Any()
                                      select tag.Id).ToList();
            inputData.SelectedElemIds.AddRange(tagIds);

            inputData.UISel.SetElementIds(inputData.SelectedElemIds);
# endif

            return Result.Succeeded;
        }
    }

}
