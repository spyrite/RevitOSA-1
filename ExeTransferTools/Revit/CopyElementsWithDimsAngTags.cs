using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.ExeTransferTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace RevitOSA.ExeTransferTools.Revit
{
    public struct AnnData(Element ann)
    {
        public ElementId SourceViewId = ann.OwnerViewId;
        public ElementId Id = ann.Id;
    }

    [Transaction (TransactionMode.Manual)]
    public class CopyElementsWithDimsAngTags : IExternalCommand
    {
        private UIDocument _uidoc;
        private Document _sourceDoc;
        private List<ElementId> _selectedIds;

        private readonly ElementFilter annFilter = new LogicalOrFilter([new ElementClassFilter(typeof(Dimension))
            , new ElementClassFilter(typeof(SpotDimension))
            , new ElementClassFilter(typeof(IndependentTag))]);

        public static Document TargetDoc { get; set; }
        public static List<Document> AllDocs { get; set; }

        private List<ElementId> _failedElemIds;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            _uidoc = commandData.Application.ActiveUIDocument;
            _sourceDoc = _uidoc.Document;
            _selectedIds = [.. _uidoc.Selection.GetElementIds()];
            _failedElemIds = new List<ElementId>();

            if (!_selectedIds.Any()) { return Result.Cancelled; }

            AllDocs = [.. commandData.Application.Application.Documents.Cast<Document>()];

            bool? result = new SelectDocumentView().ShowDialog();
            if (result != true) return Result.Cancelled;

            List<AnnData> annDatas = [];

            using (Transaction tx = new(TargetDoc, "RevitOSA: Восстановление элементов с зависимыми элементами"))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start();

                foreach (ElementId id in _selectedIds)
                {
                    try
                    {
                        ElementTransformUtils.CopyElements(_sourceDoc, [id], TargetDoc, null, null);
                        annDatas.AddRange([.. _sourceDoc.GetElement(id).GetDependentElements(annFilter).Select(i => new AnnData(_sourceDoc.GetElement(i)))]);
                    }
                    catch { _failedElemIds.Add(id); }
                }

                foreach (AnnData annData in annDatas)
                {
                    if (_sourceDoc.GetElement(annData.SourceViewId) is View sourceView && TargetDoc.GetElement(annData.SourceViewId) is View targetView)
                        try
                        {
                            ElementTransformUtils.CopyElements(sourceView, [annData.Id], targetView, null, null);
                        }
                        catch { _failedElemIds.Add(annData.Id); }
                }

                tx.Commit();
            }    

            if (_failedElemIds.Any()) { MessageBox.Show($"Не удалось скопировать элементы: {string.Join(", ", _failedElemIds.Select(id => id.IntegerValue))}"); }

            return Result.Succeeded;
        }
    }
}
