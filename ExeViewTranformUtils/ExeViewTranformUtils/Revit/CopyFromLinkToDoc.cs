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

        public List<ViewSection> SourceViewPlans;

        private List<ViewSection> _sourceViewSections;
        private List<ViewSchedule> _sourceViewSchedules;
        private ElementFilter viewerFilter = new ElementCategoryFilter(BuiltInCategory.OST_Viewers);
        private ElementFilter viewSectionFilter = new ElementClassFilter(typeof(ViewSection));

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
                message = "Для выполнения команды активный документ должен содержать хотя бы одну связь Revit.";
                return Result.Failed;
            }

            View = new CopyRVTViewView();
            ViewModel = View.DataContext as CopyRVTViewVM;
            try
            {
                View.Show();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Ошибка запуска", ex.StackTrace);
                return Result.Failed;
            }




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
        public static Result CopyViews()
        {
            Document linkDoc = ViewModel.SelectedRVTLinkDoc;

#if R2019
            YZ movementVec = (new FilteredElementCollector(linkDoc).OfCategory(BuiltInCategory.OST_ProjectBasePoint).FirstElement() as BasePoint).SharedPosition;
#else
            XYZ movementVec = BasePoint.GetProjectBasePoint(linkDoc).SharedPosition;
#endif               
            Transform transform = Transform.CreateTranslation(movementVec);

            using (Transaction tx = new Transaction(Doc, "RevitOSA: Копирование видов"))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start();

     

                tx.Commit();
            }
            return Result.Succeeded;
        }
    }
}
