using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeReinforcementTools
{
    [Transaction(TransactionMode.Manual)]
    public class SelectedReinfAmount : IExternalCommand
    {
        private double _reinfTotalMass;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            _reinfTotalMass = 0;

            if (inputData.SelectedElemIds.Any())
            {
                FilteredElementCollector collector = new FilteredElementCollector(inputData.Doc, inputData.SelectedElemIds).WherePasses(RebarFilters.All);
                foreach (Element elem in collector)
                {
                    switch (elem.GetType().Name)
                    {
                        case "Rebar":
                            double vol = (elem as Rebar).get_Parameter(BuiltInParameter.REINFORCEMENT_VOLUME).AsDouble() * Math.Pow(304.8, 3) / Math.Pow(10, 9);
                            _reinfTotalMass += Math.Round(vol * 7850, 3);
                            break;
                    }
                }
            }

            TaskDialog.Show("RevitOSA: Подсчет массы", "Общая масса выделенного армирования составляет: " 
                + _reinfTotalMass + " кг");

            return Result.Succeeded;
        }
    }
}
