using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.ExeViewTranformUtils.ViewModels;
using RevitOSA.ExeViewTranformUtils.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeViewTranformUtils
{
    [Transaction(TransactionMode.Manual)]
    public class CopyFromLinkToDoc : IExternalCommand
    {
        public static Autodesk.Revit.ApplicationServices.Application App;
        public static Document Doc;
        public static List<Document> RVTLinks;

        internal static CopyRVTViewVM ViewModel;
        internal static CopyRVTViewView View;

        private static List<Level> _levels;

        //Поля от старого кода
        /*private List<ViewSection> _sourceViewSections;
        private List<ViewSchedule> _sourceViewSchedules;
        private ElementFilter viewerFilter = new ElementCategoryFilter(BuiltInCategory.OST_Viewers);
        private ElementFilter viewSectionFilter = new ElementClassFilter(typeof(ViewSection));*/

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);
            App = inputData.App;
            Doc = inputData.Doc;
            RVTLinks = new FilteredElementCollector(Doc).OfClass(typeof(RevitLinkInstance))
                                                        .Cast<RevitLinkInstance>()
                                                        .Select(link => link.GetLinkDocument())
                                                        .Distinct()
                                                        .Where(doc => doc != null)
                                                        .ToList();

            if (!RVTLinks.Any())
            {
                TaskDialog.Show("RevitOSA: Копирование видов",
                                "Для выполнения команды активный документ должен содержать хотя бы одну загруженную связь Revit.",
                                TaskDialogCommonButtons.Ok);
                return Result.Cancelled;
            }

            View = new CopyRVTViewView();
            ViewModel = View.DataContext as CopyRVTViewVM;
            try
            {
                View.ShowDialog();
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

            //Старый код
            /*List<RevitLinkInstance> links = (from id in inputData.SelectedElemIds
                                             where inputData.Doc.GetElement(id) is RevitLinkInstance
                                             select inputData.Doc.GetElement(id) as RevitLinkInstance).ToList();

            if (!links.Any())
            {
                message = "Для выполненения команды необходимо выбрать хотя бы один экземляр связи.";
                return Result.Failed;
            }

            else
            {
                TaskDialogResult dialogResult = TaskDialog.Show("RevitOSA: Копирование видов",
                                                "Данная команда скопирует все сечения и спецификации из выбранных связей в активный документ. Желаете продолжить?",
                                                TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No);
                if (dialogResult == TaskDialogResult.No) { return Result.Cancelled; }
            }

            _sourceViewSections = [];
            _sourceViewSchedules = [];

            using (Transaction tx = new Transaction(inputData.Doc, "RevitOSA: Копирование видов"))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start();

                foreach (RevitLinkInstance link in links)
                {
                    Document linkDoc = link.GetLinkDocument();

#if R2019
                    XYZ movementVec = (new FilteredElementCollector(linkDoc).OfCategory(BuiltInCategory.OST_ProjectBasePoint).FirstElement() as BasePoint).SharedPosition;
#else

                    XYZ movementVec = BasePoint.GetProjectBasePoint(linkDoc).SharedPosition;
#endif                    

                    Transform transform = Transform.CreateTranslation(movementVec);

                    
                    _sourceViewSections = new FilteredElementCollector(linkDoc).OfClass(typeof(ViewSection)).Cast<ViewSection>().Where(v => !v.IsTemplate).ToList();
                    _sourceViewSchedules = new FilteredElementCollector(linkDoc).OfClass(typeof(ViewSchedule)).Cast<ViewSchedule>().Where(v => !v.IsTemplate && !v.ViewSpecific).ToList();

                    List<ElementId> sourceViewerIds = new List<ElementId>();
                    foreach (ViewSection sourceViewSection in _sourceViewSections)
                    {
                        sourceViewerIds.Add((from id in sourceViewSection.GetDependentElements(viewerFilter)
                                             where linkDoc.GetElement(id).OwnerViewId.IntegerValue == -1
                                             select id).First());
                    }

                    List<ElementId> sourceViewScheduleIds = (from view in _sourceViewSchedules select view.Id).ToList();

                    List<ElementId> targetViewerIds = [.. ElementTransformUtils.CopyElements(linkDoc, sourceViewerIds, inputData.Doc, transform, null)];
                    List<ElementId> targetScheduleIds = [.. ElementTransformUtils.CopyElements(linkDoc, sourceViewScheduleIds, inputData.Doc, null, null)];

                    foreach (ElementId scheduleId in targetScheduleIds)
                    {
                        ViewSchedule schedule = inputData.Doc.GetElement(scheduleId) as ViewSchedule;
                        schedule.Definition.IncludeLinkedFiles = true;
                        ScheduleField linkInstanceNameField = schedule.Definition.InsertField(ScheduleFieldType.RevitLinkInstance, new ElementId(BuiltInParameter.RVT_LINK_INSTANCE_NAME), schedule.Definition.GetFieldCount());
                        linkInstanceNameField.IsHidden = true;
                        ScheduleFilter linkInstanceNameFilter = new ScheduleFilter(linkInstanceNameField.FieldId, ScheduleFilterType.Equal, link.get_Parameter(BuiltInParameter.RVT_LINK_INSTANCE_NAME).AsString());
                        schedule.Definition.InsertFilter(linkInstanceNameFilter, 0);
                    }
                }

                tx.Commit();
            }

            return Result.Succeeded;*/
        }

        public static Result CopyViewSections()
        {
            int copiedViewsSuccess = 0;
            int copiedViewsFailed = 0;
            Document linkDoc = ViewModel.SelectedRVTLinkDoc;


            return Result.Succeeded;
        }

        public static Result CopyViewPlans()
        {
            View.Close();
            int copiedViewsSuccess = 0;
            int copiedViewsFailed = 0;
            Document linkDoc = ViewModel.SelectedRVTLinkDoc;
            List<ViewPlan> sourceViewPlans = ViewModel.SelectedRVTViews;
            _levels = new FilteredElementCollector(Doc).OfClass(typeof(Level)).Cast<Level>().ToList();

            //Надо ли?
/*#if R2019
            XYZ movementVec1 = (new FilteredElementCollector(linkDoc).OfCategory(BuiltInCategory.OST_ProjectBasePoint).FirstElement() as BasePoint).SharedPosition;
#else
            XYZ movementVec1 = BasePoint.GetProjectBasePoint(linkDoc).SharedPosition;
#endif*/

            

            using (Transaction tx = new Transaction(Doc, "RevitOSA: Копирование видов"))
            {
                FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                failureHandlingOptions.SetDelayedMiniWarnings(false);
                failureHandlingOptions.SetFailuresPreprocessor(new SupressWarnings());
                tx.SetFailureHandlingOptions(failureHandlingOptions);

                tx.Start();

                foreach (ViewPlan sourceViewPlan in sourceViewPlans)
                {
                    
                    try
                    {
                        Transform transform = Transform.CreateTranslation(GetMovementVec2(sourceViewPlan));
                        ElementTransformUtils.CopyElements(linkDoc, [sourceViewPlan.Id], Doc, transform, null);
                        copiedViewsSuccess++;
                    }
                    catch (Exception ex) { copiedViewsFailed++; }
                }
                

                tx.Commit();
            }

            TaskDialog.Show("RevitOSA: Копирование видов",
                            $"Скопированных успешно видов: {copiedViewsSuccess}\n" +
                            $"Нескопированных видов: {copiedViewsFailed}\n",
                            TaskDialogCommonButtons.Ok);

            return Result.Succeeded;
        }


        private static XYZ GetMovementVec2(ViewPlan sourceViewPlan)
        {
            Guid levelParGuid = new ("f59036bb-fa3d-40a8-bcf6-f6bbc54f26b6");
            Guid buildingParGuid = new("eaa57141-68d3-4f89-8272-246328f8e77b");
            Level sourceLevel = sourceViewPlan.GenLevel;
            double n_Level = sourceLevel.get_Parameter(levelParGuid).AsDouble();
            string n_Building = sourceLevel.get_Parameter(buildingParGuid).AsString();
            Level targetLevel = _levels.Find(l => l.get_Parameter(levelParGuid).AsDouble() == n_Level
                                                  && l.get_Parameter(buildingParGuid).AsString() == n_Building);

            if (targetLevel != null)
            {
                XYZ movementVec = new (0, 0, targetLevel.Elevation - sourceLevel.Elevation);
                return movementVec;
            }

            else return new XYZ();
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
