using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;

namespace RevitOSA.ExeSteelTools
{
    [Transaction(TransactionMode.Manual)]
    public class JoinCutbacksToZero : IExternalCommand
    {
        private List<BuiltInParameter> _cutbackParameterIds =
            [
            BuiltInParameter.START_JOIN_CUTBACK,
            BuiltInParameter.END_JOIN_CUTBACK,
            BuiltInParameter.START_EXTENSION,
            BuiltInParameter.END_EXTENSION
            ];

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new InputData(commandData);

            FilteredElementCollector collector;
            if (inputData.SelectedElemIds.Count > 0)
                collector = new FilteredElementCollector(inputData.Doc, inputData.SelectedElemIds).WherePasses(StructureElementFilters.Beams);
            else
                collector = new FilteredElementCollector(inputData.Doc, inputData.View.Id).WherePasses(StructureElementFilters.Beams);

            using (Transaction tx = new Transaction(inputData.Doc, "RevitOSA: Обнуление сокращений/примыканий"))
            {
                tx.Start();

                foreach (Element elem in collector)
                    foreach (BuiltInParameter parId in _cutbackParameterIds)
                        if (elem.get_Parameter(parId) != null && !elem.get_Parameter(parId).IsReadOnly)
                            elem.get_Parameter(parId).Set(0);

                tx.Commit();
            }


            return Result.Succeeded;
        }
    }
}
