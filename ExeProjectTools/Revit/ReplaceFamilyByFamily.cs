using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.ExeProjectTools.ViewModels;
using RevitOSA.ExeProjectTools.Views;
using System;
using System.Collections.Generic;
using System.Drawing.Design;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Markup;
using System.Xml.Linq;
using Group = Autodesk.Revit.DB.Group;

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

        private class LostData(Element elem)
        {
            public ElementId Id = elem.Id;
            public ElementId OldTypeId = elem.GetTypeId();
            public Dictionary<Parameter, object> ParValues = [];
            public Group Group = Doc.GetElement(elem.GroupId) as Group;
            public ElementId OldGroupTypeId = elem.GroupId != ElementId.InvalidElementId ? (Doc.GetElement(elem.GroupId) as Group).GroupType.Id : null;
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
                    LostData lostData = new(elem);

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

            /*using (TransactionGroup tGroup = new(Doc, "RevitOSA: Замена семейства"))
            {

                tGroup.Start();*/

                /*using (Transaction tx = new(Doc, "RevitOSA: Копирование типов групп"))
                {
                    tx.Start();

                    foreach (LostData lostData in _lostDatas)
                    {

                    }

                    tx.Commit();
                }*/

            using (Transaction tx = new(Doc, "RevitOSA: Смена типа, восстановление параметров"))
            {
                FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                failureHandlingOptions.SetDelayedMiniWarnings(false);
                failureHandlingOptions.SetFailuresPreprocessor(new SupressWarnings());
                tx.SetFailureHandlingOptions(failureHandlingOptions);

                tx.Start();

                //Обработка элементов внутри групп
                List<GroupType> oldGroupTypes = [.. _lostDatas.Where(data => data.Group != null).Select(data => data.OldGroupTypeId).Distinct().Select(id => Doc.GetElement(id) as GroupType)];
                foreach (var oldGroupType in oldGroupTypes)
                {
                    //Переименование старого типа группы
                    RenameOldGroupType(oldGroupType, out string sourceGroupTypeName);

                    //Создание нового типа группы с одним единственным экземпляром
                    ElementId newGroupTypeId = oldGroupType.Duplicate(sourceGroupTypeName).Id;
                    List<Group> groups = [.. oldGroupType.Groups.OfType<Group>().Where(group => _lostDatas.Select(data => data.Group?.Id).Contains(group.Id))];
                    Group group = groups.First();
                    group.ChangeTypeId(newGroupTypeId);

                    //Редактирование элементов, входящих в группу. Это допустимо, так как группа находится в единственном экземпляре
                    List<LostData> groupLostDatas = [.. _lostDatas.FindAll(data => data.Group?.Id.IntegerValue == group.Id.IntegerValue)];
                    Element.ChangeTypeId(Doc, [.. groupLostDatas.Select(data => data.Id)], new ElementId(ViewModel.SelectedSym));
                    groupLostDatas.ForEach(data => RecoverData(data));

                    //Смена типа группы со старого на новый - для оставшихся экземпляров
                    groups.ForEach(group => group.ChangeTypeId(newGroupTypeId));

                    //Исключение из обработки данных с элементами, входящих в оставшиеся экземпляры данного типа группы
                    _lostDatas.RemoveAll(data => data.OldGroupTypeId?.IntegerValue == oldGroupType.Id.IntegerValue);
                }

                //Удаление старых типов групп
                Doc.Delete([.. oldGroupTypes.Where(gt => gt.Groups.Size < 1).Select(gt => gt.Id)]);


                //Обработка элементов вне групп
                var test = Element.ChangeTypeId(Doc, [.. _lostDatas.Where(data => data.Group == null).Select(data => data.Id)], new ElementId(ViewModel.SelectedSym));
                Doc.Regenerate();
                _lostDatas.Where(data => data.Group == null).ToList().ForEach(data => RecoverData(data));

                tx.Commit();
            }

            UIDoc.Selection.SetElementIds([.. UIDoc.Selection.GetElementIds().Except(_selectedIds)]);

                /*tGroup.Assimilate();
            }*/



            /*MessageBox.Show("Выбрано элементов: " + _selectedIdsCount + ";\n"
                            +"Обработано элементов: " + _successIdsCount + ";\n"
                            + "Не обработано элементов: " + _failedIdsCount + ".\n");*/

            return Result.Succeeded;
        }

        public static Result SelectFamInstances()
        {
            if (ViewModel.SelectedFamily != -1)
            {
                FamilySymbolFilter symFilter = new(new ElementId(ViewModel.SelectedFamily));
                List<FamilySymbol> syms = [.. new FilteredElementCollector(Doc).OfClass(typeof(FamilySymbol)).WherePasses(symFilter).Cast<FamilySymbol>()];
                LogicalOrFilter instFilter = new([.. syms.Select(s => new FamilyInstanceFilter(Doc, s.Id))]);

                List<ElementId> ids = [.. new FilteredElementCollector(Doc).OfClass(typeof(FamilyInstance)).WherePasses(instFilter).ToElementIds()];
                


                if (ids.Any()) UIDoc.Selection.SetElementIds(ids);
            }

            else
                MessageBox.Show("Не выбрано семейcтво. Выбор экземпляров невозможен.");

            return Result.Succeeded;
        }

        public static Result FindSuperComponents()
        {
            
            TaskDialog dialog = new("RevitOSA: Поиск родительских семейств");

            if (ViewModel.SelectedFamily != -1)
            {
                List<string> superComponenetNames = [];
                Family selectedFamily = Doc.GetElement(new ElementId(ViewModel.SelectedFamily)) as Family;
                foreach (int currentFamilyId in ViewModel.AvailableFamilies.Values)
                {
                    Family currentFamily = Doc.GetElement(new ElementId(currentFamilyId)) as Family;
                    Document famDoc = Doc.EditFamily(currentFamily);

                    List<string> subComponentFamNames = [.. new FilteredElementCollector(famDoc).OfClass(typeof(Family)).Select(elem => elem.Name)];
                    if (subComponentFamNames.Contains(selectedFamily.Name)) superComponenetNames.Add(currentFamily.Name);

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
                dialog.MainInstruction = "Не выбрано семейcтво. Поиск родительских семейств невозможен.";
            }

            dialog.Show();

            return Result.Succeeded;
        }

        //Для выполнения метода необходима открытая транзакция
        private static void RecoverData (LostData lostData)
        {
            Element elem = Doc.GetElement(lostData.Id);

            if (elem != null)
            {
                //Восстановление значений параметров
                List<Parameter> targetPars;
                foreach (Parameter sourcePar in lostData.ParValues.Keys)
                {
                    targetPars = [.. elem.GetParameters(sourcePar.Definition.Name).Where(p => !p.IsReadOnly)];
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

        //Для выполнения метода необходима открытая транзакция
        private static void RenameOldGroupType(GroupType oldGroupType, out string sourceGroupTypeName)
        {
            sourceGroupTypeName = oldGroupType.Name;
            Regex regex = new(@"\d{4}-\d{2}-\d{2}[TТ]\d{6}");
            string oldSuffix = regex.Matches(sourceGroupTypeName).OfType<Match>().FirstOrDefault()?.Value;
            string newSuffix = DateTime.Now.ToString("s").Replace(":", "");
            oldGroupType.Name = oldSuffix != null && sourceGroupTypeName.Contains(oldSuffix) ? sourceGroupTypeName.Replace(oldSuffix, newSuffix)
                : sourceGroupTypeName + "_OLD_" + newSuffix;
        }

    }
}