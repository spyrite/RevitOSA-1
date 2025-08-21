using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.ExeProjectTools.Customs;
using System;
using System.Collections.Generic;
using System.Linq;
using RevitOSA.ExeProjectTools.Revit;

namespace RevitOSA.ExeProjectTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class ReloadProjectBindings : IExternalCommand
    {
        public static Document Doc;
        public static List<SharedParameterElement> SPEs;

        private List<ProjectParameterData> _ppDatas;
        private List<ProjectParameterData> _succeededPPDs;
        private Dictionary<string, string> _failedPPDs;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            Doc = commandData.Application.ActiveUIDocument.Document;
            SPEs = [.. new FilteredElementCollector(Doc).OfClass(typeof(SharedParameterElement)).Cast<SharedParameterElement>()];

            //Информация об общих параметрах
            /*DefinitionFile sharedParsFile = doc.Application.OpenSharedParameterFile();
            List<Definition> definitions = [];
	        foreach (DefinitionGroup group in sharedParsFile.Groups) 
                definitions.AddRange(group.Definitions);
            */

            if (Doc.IsFamilyDocument)
            {
                TaskDialog.Show("RevitOSA: Перезагрузка параметров", "Данная команда не работает с файлами семейств. Команда отменена.");
                return Result.Cancelled;
            }

            TaskDialogResult dialogReuslt = TaskDialog.Show("RevitOSA: Перезагрузка параметров", 
                "Внимание! Будет выполнена перезагрузка параметров проекта для категории Несущая арматура (только параметры _типа_). " +
                "Данная операция может занять длительное время. Желаете продолжить?", 
                TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No, TaskDialogResult.No);

            if (dialogReuslt == TaskDialogResult.No) { return Result.Cancelled; }

            int startTime = DateTime.Now.Hour * 60 + DateTime.Now.Minute;

            //Сбор данных по параметрам проекта
            _ppDatas = [];
            var map = Doc.ParameterBindings;
            var iterator = map.ForwardIterator();
            iterator.Reset();
            while (iterator.MoveNext()) 
                if (iterator.Current is TypeBinding)
                    _ppDatas.Add(new ProjectParameterData(iterator));


            _ppDatas = _ppDatas.FindAll(ppd => ppd.IsShared & ppd.Cats.Contains(BuiltInCategory.OST_Rebar));

            if (!_ppDatas.Any())
            {
                TaskDialog.Show("RevitOSA: Перезагрузка параметров", "Не найдено ни одного параметра проекта, распространенного" +
                    " на категорию \"Несущая арматура\" и являющегося общим параметром. Команда отменена.");
                return Result.Cancelled;
            }

            foreach (ProjectParameterData ppd in _ppDatas) ppd.SaveValues();

            _succeededPPDs = [];
            _failedPPDs = [];

            //Перезагрузка
            using (Transaction tx = new(Doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                failureOpt.SetDelayedMiniWarnings(true);
                failureOpt.SetFailuresPreprocessor(new SupressWarnings());
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start("RevitOSA: Перезагрузка параметров");

                foreach (ProjectParameterData ppd in _ppDatas)
                {
                    try
                    {
                        map.ReInsert(ppd.Definition, ppd.Binding);
                        _succeededPPDs.Add(ppd);
                    }

                    catch (Exception ex)
                    {
                        _failedPPDs[ppd.Name] = ex.Message;
                        continue;
                    }
                }

                if (_failedPPDs.Any())
                {
                    switch (TaskDialog.Show("RevitOSA: Перезагрузка параметров",
                            $"Внимание! Не удалось перезагрузить параметры в количестве: {_failedPPDs.Keys.Count} из {_ppDatas.Count}. " +
                            "Продолжить выполнение команды?",
                            TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No, TaskDialogResult.No))
                    {
                        case TaskDialogResult.No: tx.RollBack(); ShowFailedDialog(); return Result.Cancelled;
                    }
                }
                tx.Commit();

                tx.Start("RevitOSA: Восстановление значений параметров");

                foreach (ProjectParameterData ppd in _succeededPPDs)
                    foreach (ElementId id in ppd.SavedValues.Keys)
                        Doc.GetElement(id).get_Parameter(ppd.Definition).SetObjectValue(ppd.SavedValues[id]);

                tx.Commit();
            }

            int endTime = DateTime.Now.Hour * 60 + DateTime.Now.Minute;

            if (_failedPPDs.Any()) ShowFailedDialog();
            else TaskDialog.Show("RevitOSA: Перезагрузка параметров", $"Все параметры проекта успешно перезагружены. Затраченное время: {endTime-startTime} мин.");

            return Result.Succeeded;
        }



        private void ShowFailedDialog()
        {
            TaskDialog diag = new TaskDialog("RevitOSA: Перезагрузка параметров");
            diag.MainInstruction = "В ходе выполнения команды cледующие параметры не были перезагружены из-за ошибок:";

            string failContent = string.Empty;
            foreach (string key in _failedPPDs.Keys)
            {
                failContent += $"{key}: {_failedPPDs[key]};\n";
            }

            diag.MainContent = failContent;
            diag.Show();
        }
    }


    public class SupressWarnings : IFailuresPreprocessor
    {
        public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
        {
            IList<FailureMessageAccessor> failures = failuresAccessor.GetFailureMessages();

            foreach (FailureMessageAccessor fail in failures)
                if (fail.GetSeverity() == FailureSeverity.Warning)
                    failuresAccessor.DeleteWarning(fail);

            return FailureProcessingResult.Continue;
        }
    }
}
