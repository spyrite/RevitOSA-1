using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace RevitOSA.ExeProjectTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class DisableAnalyticalModel : IExternalCommand
    {
#if REVIT2019 || REVIT2020 || REVIT2021 || REVIT2022
        List<AnalyticalModel> _analyticalModels;
#endif

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
#if REVIT2019 || REVIT2020 || REVIT2021 || REVIT2022
            InputData inputData = new(commandData);

            if (!inputData.SelectedElemIds.Any())
            {
                TaskDialog dialog = new TaskDialog("RevitOSA: Отключение аналитической модели");
                dialog.MainInstruction = "Не выбрано ни одного элемента. Данная команда будет выполнена для всех элементов аналитической модели, видимых на активном виде. Продолжить?";
                dialog.CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No;
                switch (dialog.Show())
                {
                    case TaskDialogResult.Yes:
                        _analyticalModels = new FilteredElementCollector(inputData.Doc, inputData.View.Id).OfClass(typeof(AnalyticalModel)).Cast<AnalyticalModel>().ToList();
                        break;
                    case TaskDialogResult.No:
                        return Result.Cancelled;
                }
            }
            else 
                _analyticalModels = new FilteredElementCollector(inputData.Doc, inputData.SelectedElemIds).OfClass(typeof(AnalyticalModel)).Cast<AnalyticalModel>().ToList();

            if (!_analyticalModels.Any())
            {
                message = "Не найдено ни одного элемента аналитической модели ни на активном виде, ни среди выбранных элементов. Команда отменена.";
                return Result.Cancelled;
            }

            using (Transaction tx = new(inputData.Doc, "RevitOSA: Отключение аналитической модели"))
            {
                tx.Start();

                foreach (AnalyticalModel analyticalModel in _analyticalModels)
                {
                    Element host = inputData.Doc.GetElement(analyticalModel.GetElementId());
                    Parameter par = host.get_Parameter(BuiltInParameter.STRUCTURAL_ANALYTICAL_MODEL);

                    if (par != null && !par.IsReadOnly) par.Set(0);
                }

                tx.Commit();
            }
#else
            MessageBox.Show("Данная команда не поддерживается текущей версией REVIT");
#endif

            return Result.Succeeded;
        }
    }
}
