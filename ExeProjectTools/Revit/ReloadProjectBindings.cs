using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RevitOSA.ExeProjectTools
{
    [Transaction(TransactionMode.Manual)]
    public class ReloadProjectBindings : IExternalCommand
    {
        private struct ProjectParameterData
        {
            public Definition Definition;
            public Binding Binding;
            public string Name;
            //public bool IsShared;
            //public Guid GUID;
        }

        private Dictionary<string, string> _failedPPD;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            Document doc = commandData.Application.ActiveUIDocument.Document;

            //Информация об общих параметрах
            /*DefinitionFile sharedParsFile = doc.Application.OpenSharedParameterFile();
            List<Definition> definitions = [];
	        foreach (DefinitionGroup group in sharedParsFile.Groups) 
                definitions.AddRange(group.Definitions);
            List<SharedParameterElement> spes = new FilteredElementCollector(doc).OfClass(typeof(SharedParameterElement)).Cast<SharedParameterElement>().ToList();*/

            if (doc.IsFamilyDocument)
            {
                TaskDialog.Show("RevitOSA: Перезагрузка параметров", "Данная команда не работает с файлами семейств. Команда отменена.");
                return Result.Succeeded;
            }

            TaskDialog.Show("RevitOSA: Перезагрузка параметров", "Внимание! Будет выполнена перезагрузка параметров проекта для категории Несущая арматура. Данная операция может занять длительное время. Желаете продолжить?", 
                TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No, TaskDialogResult.No);

            //Сбор данных по параметрам проекта
            List<ProjectParameterData> ppDatas = [];
            var map = doc.ParameterBindings;
            var iterator = map.ForwardIterator();
            iterator.Reset();
            while (iterator.MoveNext())
            {
                ProjectParameterData ppd = new ProjectParameterData
                {
                    Definition = iterator.Key,
                    Name = iterator.Key.Name,
                    Binding = iterator.Current as Binding
                };
                /*if (spes.Select(spe => spe.Name).Contains(ppd.Name))
                {
                    SharedParameterElement spe = spes.Find(x => x.Name == ppd.Name);
                    ppd.GUID = spe.GuidValue;
                    ppd.IsShared = true;
                }*/
                ppDatas.Add(ppd);
            }

            List<ProjectParameterData> filteredPPDatas = ppDatas.FindAll(ppd => ppd.Binding is ElementBinding
            && (ppd.Binding as ElementBinding).Categories.Contains(Category.GetCategory(doc, BuiltInCategory.OST_Rebar)));

            _failedPPD = new Dictionary<string, string>();

            //Перезагрузка
            /*using (Transaction tx = new(doc, "RevitOSA: Перезагрузка параметров"))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                failureOpt.SetDelayedMiniWarnings(true);
                failureOpt.SetFailuresPreprocessor(new SupressWarnings());
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start();

                
                foreach (ProjectParameterData ppd in filteredPPDatas)
                {

                    try
                    {
                        map.ReInsert(ppd.Definition, ppd.Binding);
                    }

                    catch (Exception ex)
                    {
                        _failedPPD[ppd.Name] = ex.Message;
                    }

                }

                tx.Commit();
            }*/

            if (_failedPPD.Any())
            {
                TaskDialog diag = new TaskDialog("RevitOSA: Перезагрузка параметров");
                diag.MainInstruction = "В ходе выполнения команды cледующие параметры не были перезагружены из-за ошибок:";

                string failContent = string.Empty;
                foreach (string key in _failedPPD.Keys)
                {
                    failContent += $"{key}: {_failedPPD[key]};\n";
                }

                diag.MainContent = failContent;
                diag.Show();                
            }

            else TaskDialog.Show("RevitOSA: Перезагрузка параметров", "Параметры проекта успешно перезагружены.");

            return Result.Succeeded;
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
