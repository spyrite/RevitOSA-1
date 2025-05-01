using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using RevitOSA.ExeDimsChecker.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using static RevitOSA.ExeDimsChecker.Resources.DataStructs;

namespace RevitOSA.ExeDimsChecker.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class RecoverDimsForElementFromLink : IExternalCommand
    {
        private readonly ElementFilter dimsFilter = new LogicalAndFilter([new ElementClassFilter(typeof(Dimension)), new ElementClassFilter(typeof(SpotDimension), true)]);
        public static Document SourceDoc { get; set; }
        public static List<Document> AllDocs { get; set; }

        private Element _selectedElem;

        private List<ElementId> _failedElemIds;



        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            AllDocs = (from doc in commandData.Application.Application.Documents.Cast<Document>()
                       where doc.IsLinked == true
                       select doc).ToList();

            if (inputData.SelectedElemId == null)
            {
                message = "Не выбран целевой элемент в активном документе. Команда отменена";
                return Result.Cancelled;
            }

            _selectedElem = inputData.Doc.GetElement(inputData.SelectedElemId);

            if (_selectedElem is not Floor)
            {
                message = "Выбранный элемент - НЕ плита. Команда отменена";
                return Result.Cancelled;
            }

            bool? result = new SelectDocumentView().ShowDialog();

            if (result == true && SourceDoc != null)
            {
                Solid catchSolid = GeometryTools.GetSolid(_selectedElem, true);
                ElementFilter filter = new ElementIntersectsSolidFilter(catchSolid);
                Element sourceElem = new FilteredElementCollector(SourceDoc).OfClass(typeof(Floor)).WherePasses(filter).FirstElement();
                if (sourceElem == null)
                {
                    message = "Для выбранной плиты не найдена эквивалентая плита в выбранном документе. Команда отменена";
                    return Result.Cancelled;
                }

                List<DimData> dimDatas = sourceElem.GetDependentElements(dimsFilter).Select(id => new DimData { Id = id, ViewId = SourceDoc.GetElement(id).OwnerViewId}).ToList();
                CopyPasteOptions opt = new();
                _failedElemIds = [];

                using (Transaction tx = new(inputData.Doc, "RevitOSA: Восстановление размеров"))
                {
                    tx.Start();

                    foreach (DimData dimData in dimDatas)
                    {
                        if (SourceDoc.GetElement(dimData.ViewId) is View sourceView && inputData.Doc.GetElement(dimData.ViewId) is View targetView)
                        {
                            ElementTransformUtils.CopyElements(sourceView, [ dimData.Id ], targetView, null, opt);
                        }
                        else _failedElemIds.Add(dimData.Id);
                    }

                    tx.Commit();
                }

                if (_failedElemIds.Any())
                    MessageBox.Show("Не удалось скопировать следующие размеры:\n" + _failedElemIds);

                return Result.Succeeded;
            }

            return Result.Cancelled;
        }
    }
}
