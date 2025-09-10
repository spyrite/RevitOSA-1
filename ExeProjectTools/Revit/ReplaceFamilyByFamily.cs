using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.ExeProjectTools.ViewModels;
using RevitOSA.ExeProjectTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Xml.Linq;

namespace RevitOSA.ExeProjectTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class ReplaceFamilyByFamily : IExternalCommand
    {
        public static UIApplication UIApp;
        public static UIDocument UIDoc;
        public static Autodesk.Revit.ApplicationServices.Application App;
        public static Document Doc;

        internal static ReplaceFamilyByFamilyVM ViewModel;
        internal static ReplaceFamilyByFamilyView View;

        private static List<ElementId> _selectedIds;
        private static int _selectedIdsCount;
        private static List<LostData> _lostDatas;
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
            UIApp = commandData.Application;
            UIDoc = commandData.Application.ActiveUIDocument;
            App = commandData.Application.Application;
            Doc = commandData.Application.ActiveUIDocument.Document;

            View = new();
            ViewModel = View.DataContext as ReplaceFamilyByFamilyVM;
            try
            {
                View.Show();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                TaskDialog taskDialog = new TaskDialog("RevitOSA: Замена семейств");
                taskDialog.MainContent = "Ошибка запуска: " + ex.Message;
                taskDialog.MainInstruction = ex.StackTrace;
                taskDialog.Show();
                return Result.Failed;
            }
        }

        public static Result ForSelectedIds()
        {
            _selectedIds = [.. UIDoc.Selection.GetElementIds().Take(ViewModel.SelectedInstancesLimit)];
            _selectedIdsCount = _selectedIds.Count;
            _lostDatas = [];

            foreach (ElementId id in _selectedIds)
            {
                Element elem = Doc.GetElement(id);
                if (elem != null)
                {
                    LostData lostData = new() { Id = id, ParValues = [] };
                    foreach (Parameter par in elem.Parameters.Cast<Parameter>().Where(p => !p.IsShared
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
                    _lostDatas.Add(lostData);
                }
            }

            _lostDataCount = _lostDatas.Count;
            _successIdsCount = 0;
            _failedIdsCount = 0;

            using (Transaction tx = new(Doc, "RevitOSA: Замена семейства"))
            {
                /*FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                failureHandlingOptions.SetDelayedMiniWarnings(false);
                failureHandlingOptions.SetFailuresPreprocessor(new SupressWarnings());
                tx.SetFailureHandlingOptions(failureHandlingOptions);*/

                tx.Start();

                var test = Element.ChangeTypeId(Doc, [.. _lostDatas.Select(data => data.Id)], ViewModel.SelectedSym.Id);
                Doc.Regenerate();

                foreach (LostData lostData in _lostDatas)
                {
                    Element elem = Doc.GetElement(lostData.Id);
                    if (elem != null)
                    {
                        List<Parameter> targetPars;
                        foreach (Parameter sourcePar in lostData.ParValues.Keys)
                        {
                            targetPars = [.. elem.GetParameters(sourcePar.Definition.Name)];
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
                    }
                }

                tx.Commit();

            }

            /*MessageBox.Show("Выбрано элементов: " + _selectedIdsCount + ";\n"
                            +"Обработано элементов: " + _successIdsCount + ";\n"
                            + "Необработано элементов: " + _failedIdsCount + ".\n");*/

            return Result.Succeeded;
        }

        public static Result SelectFamInstances()
        {
            if (ViewModel.SelectedFamily != null)
            {
                FamilySymbolFilter symFilter = new(ViewModel.SelectedFamily.Id);
                List<FamilySymbol> syms = [.. new FilteredElementCollector(Doc).OfClass(typeof(FamilySymbol)).WherePasses(symFilter).Cast<FamilySymbol>()];
                LogicalOrFilter instFilter = new([.. syms.Select(s => new FamilyInstanceFilter(Doc, s.Id))]);

                List<ElementId> ids = [.. new FilteredElementCollector(Doc).OfClass(typeof(FamilyInstance)).WherePasses(instFilter).ToElementIds()];
                


                if (ids.Any()) UIDoc.Selection.SetElementIds(ids);
            }

            else
                MessageBox.Show("Не выбрано семейтво. Выбор экземпляров невозможен.");

            return Result.Succeeded;
        }

        public static Result FindSuperComponents()
        {
            
            TaskDialog dialog = new("RevitOSA: Поиск родительских семейств");

            if (ViewModel.SelectedFamily != null)
            {
                List<string> superComponenetNames = [];
                foreach (Family currentFamily in ViewModel.AvailableFamilies)
                {
                    Document famDoc = Doc.EditFamily(currentFamily);

                    List<string> subComponentFamNames = [.. new FilteredElementCollector(famDoc).OfClass(typeof(Family)).Select(elem => elem.Name)];
                    if (subComponentFamNames.Contains(ViewModel.SelectedFamily.Name)) superComponenetNames.Add(currentFamily.Name);

                    famDoc.Close(false);
                }

                if (superComponenetNames.Any())
                {
                    dialog.MainInstruction = "Выбранное семейство вложено в следующие семейства, доступные в активном проекте:\n\n";
                    dialog.MainContent = string.Join(";\n", superComponenetNames);
                }
                else
                {
                    dialog.MainInstruction = "Выбранное семейство не вложено ни в одно из доступных семейств в активном проекте.";
                }
            }

            else 
            {
                dialog.MainInstruction = "Не выбрано семейтво. Поиск родительских семейств невозможен.";
            }

            dialog.Show();

            return Result.Succeeded;
        }
    }
}