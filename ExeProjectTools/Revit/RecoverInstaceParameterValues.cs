using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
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
    public class RecoverInstaceParameterValues : IExternalCommand
    {

        public static UIApplication UIApp;
        public static UIDocument UIDoc;
        public static Autodesk.Revit.ApplicationServices.Application App;
        public static Document Doc;

        internal static ReplaceFamilyByFamilyVM ViewModel;
        internal static ReplaceFamilyByFamilyView View;

        private static Element _sourceElem;
        private static Element _targetElem;
        
        private static LostData _lostData;
        private static int _lostDataCount;
        private static int _successIdsCount;
        private static int _failedIdsCount;

        private struct LostData
        {
            public ElementId Id;
            public Dictionary<Parameter, object> ParValues;
        }

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDoc = commandData.Application.ActiveUIDocument;
            Doc = UIDoc.Document;

            try { _sourceElem = Doc.GetElement(UIDoc.Selection.PickObject(Autodesk.Revit.UI.Selection.ObjectType.Element, "Выберите элемент-источник значений параметров экземпляра")); }
            catch { return Result.Cancelled; }

            LostData lostData = new() { Id = _sourceElem.Id, ParValues = [] };
            foreach (Parameter par in _sourceElem.Parameters.Cast<Parameter>().Where(p => !p.IsShared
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
            }

            try { _targetElem = Doc.GetElement(UIDoc.Selection.PickObject(Autodesk.Revit.UI.Selection.ObjectType.Element, "Выберите целевой элемент")); }
            catch { return Result.Cancelled; }

            using (Transaction tx = new(Doc, "RevitOSA: Восстановление значений параметров экземляра"))
            {
                /*FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                failureHandlingOptions.SetDelayedMiniWarnings(false);
                failureHandlingOptions.SetFailuresPreprocessor(new SupressWarnings());
                tx.SetFailureHandlingOptions(failureHandlingOptions);*/

                tx.Start();

                List<Parameter> targetPars;
                foreach (Parameter sourcePar in lostData.ParValues.Keys.Where(par => !par.IsReadOnly))
                {
                    targetPars = [.. _targetElem.GetParameters(sourcePar.Definition.Name).Where(par => !par.IsReadOnly)];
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
                }

                Doc.Delete(_sourceElem.Id);
               
                tx.Commit();

            }

            return Result.Succeeded;
        }
    }
}
