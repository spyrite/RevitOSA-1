using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.ExeProjectTools.ViewModels;
using RevitOSA.ExeProjectTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeProjectTools.Revit
{
    [Transaction (TransactionMode.Manual)]
    public class RecoverTags : IExternalCommand
    {

        public static UIApplication UIApp;
        public static UIDocument UIDoc;
        public static Autodesk.Revit.ApplicationServices.Application App;
        public static Document Doc;
        public static Document SourceDoc;

        private static List<IndependentTag> _sourceTags;
        private static List<IndependentTag> _targetTags;

        
        
        private static List<LostData> _lostDatas;
        private static int _lostDataCount;
        private static int _successIdsCount;
        private static int _failedIdsCount;

        private List<ElementId> _selectedElemIds;

        private struct LostData
        {
            public ElementId Id;
            public Element SourceElem;
            public Element TargetElem;
            public Dictionary<Parameter, object> ParValues;
            public IndependentTagCache Cache;
        }

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDoc = commandData.Application.ActiveUIDocument;
            Doc = UIDoc.Document;
            _selectedElemIds = [.. UIDoc.Selection.GetElementIds()];

            /*try { _sourceElem = Doc.GetElement(UIDoc.Selection.PickObject(Autodesk.Revit.UI.Selection.ObjectType.Element, "Выберите элемент-источник значений параметров экземпляра")); }
            catch { return Result.Cancelled; }*/



            if (_selectedElemIds.Count == 0)
            {
                try { _targetTags = [.. UIDoc.Selection.PickObjects(Autodesk.Revit.UI.Selection.ObjectType.Element, "Выберите элементы для восстановления значений параметров экземпляра")
                                                        .Select(r => Doc.GetElement(r)).Where(elem => elem is IndependentTag).Cast<IndependentTag>()]; }
                catch { return Result.Cancelled; }
            }

            else { _targetTags = [.. _selectedElemIds.Select(id => Doc.GetElement(id)).Where(elem => elem is IndependentTag).Cast<IndependentTag>()]; }

            if ( new SelectDocumentView([.. commandData.Application.Application.Documents.Cast<Document>()]).ShowDialog() != true) { return Result.Cancelled; }
            if ( SourceDoc == null) { return Result.Cancelled; }

            _sourceTags = [.. _targetTags.Select(elem => elem.Id).Select(id => SourceDoc.GetElement(id)).Where(elem => elem != null).Cast<IndependentTag>()];
            _lostDatas = [.. _sourceTags.Select(elem => new LostData() { Id = elem.Id, SourceElem = elem, TargetElem = Doc.GetElement(elem.Id), Cache = new(elem) })];
            
            /*foreach (LostData lostData in _lostDatas)
                foreach (Parameter par in lostData.SourceElem.Parameters.Cast<Parameter>().Where(p => !p.IsShared
                && !p.IsReadOnly
                && p.HasValue
                && (p.Definition as InternalDefinition).BuiltInParameter == BuiltInParameter.INVALID))
                {
                    switch (par.StorageType)
                    {
                        case StorageType.Integer:
                            lostData.ParValues[par] = par.AsInteger();
                            break;
                        case StorageType.Double:
                            lostData.ParValues[par] = par.AsDouble();
                            break;
                        case StorageType.String:
                            lostData.ParValues[par] = par.AsString();
                            break;
                        case StorageType.ElementId:
                            lostData.ParValues[par] = par.AsElementId();
                            break;
                        default: break;
                    }
                }*/

            /*try { _targetElem = Doc.GetElement(UIDoc.Selection.PickObject(Autodesk.Revit.UI.Selection.ObjectType.Element, "Выберите целевой элемент")); }
            catch { return Result.Cancelled; }*/

            using (Transaction tx = new(Doc, "RevitOSA: Восстановление значений параметров экземляра"))
            {
                /*FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                failureHandlingOptions.SetDelayedMiniWarnings(false);
                failureHandlingOptions.SetFailuresPreprocessor(new SupressWarnings());
                tx.SetFailureHandlingOptions(failureHandlingOptions);*/

                tx.Start();

                foreach(LostData lostData in _lostDatas)
                {
                    /*List<Parameter> targetPars;
                    foreach (Parameter sourcePar in lostData.ParValues.Keys.Where(par => !par.IsReadOnly))
                    {
                        targetPars = [.. lostData.TargetElem.GetParameters(sourcePar.Definition.Name).Where(par => !par.IsReadOnly)];
                        if (!targetPars.Any()) continue;

                        switch (targetPars.First().StorageType)
                        {
                            case StorageType.Integer:
                                targetPars.First().Set((int)lostData.ParValues[sourcePar]);
                                break;
                            case StorageType.Double:
                                targetPars.First().Set((double)lostData.ParValues[sourcePar]);
                                break;
                            case StorageType.String:
                                targetPars.First().Set((string)lostData.ParValues[sourcePar]);
                                break;
                            case StorageType.ElementId:
                                targetPars.First().Set((ElementId)lostData.ParValues[sourcePar]);
                                break;
                            default: break;
                        }
                    }*/
                    IndependentTag targetTag = lostData.TargetElem as IndependentTag;

                    targetTag.TagHeadPosition = lostData.Cache.HeadPosition;
                    if (targetTag.HasLeader)
                    {
                        targetTag.LeaderEnd = lostData.Cache.LeaderEnd;
                        if (targetTag.HasElbow)
                            targetTag.LeaderElbow = lostData.Cache.LeaderElbow;
                    }   
                }


                //Doc.Delete(_sourceElem.Id);
               
                tx.Commit();

            }

            return Result.Succeeded;
        }
    }
}
