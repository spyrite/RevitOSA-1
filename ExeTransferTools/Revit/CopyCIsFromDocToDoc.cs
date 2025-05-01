using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.ExeTransferTools.Models;
using RevitOSA.ExeTransferTools.ViewModels;
using RevitOSA.ExeTransferTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeTransferTools.Revit
{
    [Transaction (TransactionMode.Manual)]
    public class CopyCIsFromDocToDoc : IExternalCommand
    {
        public static UIApplication UIApp;
        public static Autodesk.Revit.ApplicationServices.Application App;
        public static Document Doc;

        public static List<Document> RVTLinks;

        internal static CopyRVTElemsVM ViewModel;
        internal static CopyRVTElemsView View;

        private static CopyPasteOptions _copyPasteOptions = new();

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIApp = commandData.Application;
            App = commandData.Application.Application;
            Doc = commandData.Application.ActiveUIDocument.Document;
            RVTLinks = new FilteredElementCollector(Doc).OfClass(typeof(RevitLinkInstance))
                                                        .Cast<RevitLinkInstance>()
                                                        .Select(link => link.GetLinkDocument())
                                                        .Distinct()
                                                        .Where(doc => doc != null)
                                                        .ToList();

            if (!RVTLinks.Any())
            {
                TaskDialog.Show("RevitOSA: Копирование элементов",
                                "Для выполнения команды активный документ должен содержать хотя бы одну загруженную связь Revit.",
                                TaskDialogCommonButtons.Ok);
                return Result.Cancelled;
            }

            View = new CopyRVTElemsView();
            ViewModel = View.DataContext as CopyRVTElemsVM;
            try
            {
                View.Show();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                TaskDialog taskDialog = new TaskDialog("RevitOSA: Копирование видов");
                taskDialog.MainContent = "Ошибка запуска: " + ex.Message;
                taskDialog.MainInstruction = ex.StackTrace;
                taskDialog.Show();
                return Result.Failed;
            }
        }

        public static Result CopyCIs()
        {

            using (Transaction tx = new (Doc, "RevitOSA: Копирование видов"))
            {
                FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                failureHandlingOptions.SetDelayedMiniWarnings(false);
                failureHandlingOptions.SetFailuresPreprocessor(new SupressWarnings());
                tx.SetFailureHandlingOptions(failureHandlingOptions);

                tx.Start();

                foreach (RVTCIFamModel famModel in ViewModel.SelectedSourceCIFams)
                {
                    try
                    {
                        //TRANSFORM???
                        ElementTransformUtils.CopyElements(famModel.Doc, famModel.CIIds, Doc, null, _copyPasteOptions);
                    }
                    catch { }
                }

                tx.Commit();

                return Result.Succeeded;
            }
        }

        public class SupressWarnings : IFailuresPreprocessor
        {
            public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
            {
                IList<FailureMessageAccessor> failures = failuresAccessor.GetFailureMessages();

                foreach (FailureMessageAccessor fail in failures)
                    if (fail.GetSeverity() == FailureSeverity.Warning || fail.GetSeverity() == FailureSeverity.None)
                        failuresAccessor.DeleteWarning(fail);

                return FailureProcessingResult.Continue;
            }
        }
    }
}
