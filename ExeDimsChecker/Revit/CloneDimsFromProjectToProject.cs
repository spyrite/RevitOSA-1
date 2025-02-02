using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.ExeScheduleTools.Models;
using RevitOSA.ExeScheduleTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace RevitOSA.ExeScheduleTools.Revit
{

    [Transaction(TransactionMode.Manual)]
    public class CloneDimsFromProjectToProject : IExternalCommand
    {
        private readonly ElementFilter filter = new LogicalAndFilter([new ElementClassFilter(typeof(Dimension)), new ElementClassFilter(typeof(SpotDimension), true)]);
        public static Document SourceDoc { get; set; }
        public static List<Document> AllDocs { get; set; }
        


        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new(commandData);

            AllDocs = (from doc in commandData.Application.Application.Documents.Cast<Document>()
                       where doc.IsLinked == false && doc.PathName != inputData.Doc.PathName
                       select doc).ToList();

            List<ViewSheet> selectedSheets = (from id in inputData.SelectedElemIds
                                              where inputData.Doc.GetElement(id) is ViewSheet
                                              select inputData.Doc.GetElement(id) as ViewSheet).ToList();

            if (selectedSheets.Count == 0)
            {
                message = "Для выполнения команды необходимо выбрать хотя бы один лист в диспетчере проекта. Команда отменена.";
                return Result.Cancelled;
            }

            bool? result = new SelectDocumentView().ShowDialog();

            if (result == true && SourceDoc != null)
            {
                List<ElementId> dimIds = [];
               

                foreach (ViewSheet sheet in selectedSheets)
                {
                    List<View> views = (from id in sheet.GetAllPlacedViews()
                                        where inputData.Doc.GetElement(id) is View
                                        select inputData.Doc.GetElement(id) as View).ToList();

                    foreach (View view in views) dimIds.AddRange(view.GetDependentElements(filter));    
                }

                List<DimensionModel> dimSourceData = [];
                foreach (ElementId id in dimIds)
                    if (SourceDoc.GetElement(id) is Dimension dim) 
                        dimSourceData.Add(new DimensionModel(dim));


                using (Transaction tx = new(inputData.Doc, "RevitOSA: Восстановление сегментов размеров"))
                {
                    tx.Start();

                    foreach (DimensionModel dimModel in dimSourceData)
                    {
                        
                        Dimension targetDimension = inputData.Doc.GetElement(dimModel.Id) as Dimension;

                        if (targetDimension.NumberOfSegments == 0 && dimModel.TextPositions != null)
                        {
                            targetDimension.TextPosition = dimModel.TextPositions[0];
                        }

                        else if (targetDimension.NumberOfSegments > 0 && targetDimension.NumberOfSegments == dimModel.TextPositions.Count)
                            for (int i = 0; i < targetDimension.NumberOfSegments; i++)
                            {
                                DimensionSegment sourceSeg = targetDimension.Segments.get_Item(i);
                                try { sourceSeg.TextPosition = dimModel.TextPositions[i]; }
                                catch { }
                            }
                        
                    }

                    tx.Commit();
                }

                return Result.Succeeded;
            }

            else if (result == true && SourceDoc == null)
            {
                message = "Не выбран проект-источник. Команда отменена";
                return Result.Cancelled;
            }

            return Result.Cancelled;
        }
    }
}
