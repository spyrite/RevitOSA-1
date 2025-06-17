using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Microsoft.SqlServer.Server;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreSettings.ResourcesOLP;
using RevitOSA.ExeBaseManageTools.Resources;
using RevitOSA.ExeBaseManageTools.Views;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;

#if REVIT2023 || REVIT2024 || REVIT2025
using static Autodesk.Revit.DB.SpecTypeId;
#endif

using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;
using Settings = RevitOSA.ExeBaseManageTools.Properties.LevelNames;

namespace RevitOSA.ExeBaseManageTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class LevelNames : IExternalCommand
    {
        public static UIApplication UIApp;
        public static Autodesk.Revit.ApplicationServices.Application App;
        public static Document Doc;

        private static List<Level> _levels;
        private static List<ElementId> _failedLevelIds;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            UIApp = commandData.Application;
            App = commandData.Application.Application;
            Doc = commandData.Application.ActiveUIDocument.Document;
            try
            {
                new LevelNamesInputWindow().Show();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Ошибка запуска", ex.StackTrace);
                return Result.Failed;
            }
        }

        public static Result RenameLevels()
        {
            if (Initialize(false))
            {
                int n = 0;
                if (Settings.Default.AllowN) n = Settings.Default.StartN;
                List<string> oldNames = [];
                List<string> newNames = [];
                foreach (Level lvl in _levels)
                {
                    oldNames.Add(lvl.Name);

                    string nStr = string.Empty;
                    if (Settings.Default.AllowN) nStr = string.Format("{0:d2}", n);

                    string newElevStr = GetLevelElevationStr(lvl);

                    string newName = (nStr + (Settings.Default.WhiteSpace ? " " : string.Empty) + Settings.Default.Prefix + Settings.Default.WordSeparator + newElevStr 
                                        + Settings.Default.WordSeparator + Settings.Default.Suffix).Trim(Settings.Default.WordSeparator.ToCharArray());
                    newNames.Add(newName);
                    n++;
                }

                using (Transaction tx = new Transaction(Doc, "RevitOSA: Переименование уровней"))
                {
                    DisableTransactionWarnings(tx);

                    tx.Start();

                    for (int i = 0; i < _levels.Count; i++) _levels[i].Name = newNames[i] + "_temp";
                    Doc.Regenerate();

                    for (int i = 0; i < _levels.Count; i++)
                    {
                        try { _levels[i].Name = newNames[i]; }
                        catch 
                        {
                            _levels[i].Name = oldNames[i];
                            _failedLevelIds.Add(_levels[i].Id); 
                        }
                    }

                    tx.Commit();
                }

                if (_failedLevelIds.Any())
                {
                    TaskDialog dialog = new("RevitOSA: Переименование уровней")
                    {
                        MainInstruction = "Не удалось переименовать следующие уровни - имена уже существуют.",
                        MainContent = string.Join(", ", _failedLevelIds)
                    };
                    dialog.Show();
                }    
            }
            return Result.Succeeded;
        }

        public static Result UpdateElevationNameForLevels()
        {
            if (Initialize(true))
            {
                using (Transaction tx = new Transaction(Doc, "RevitOSA: Обновление отметок в именах уровней"))
                {
                    DisableTransactionWarnings(tx);

                    tx.Start();

                    for (int i = 0; i < _levels.Count; i++)
                    {
                        try { UpdateLevelElevationName(_levels[i]); }
                        catch { _failedLevelIds.Add(_levels[i].Id); }
                    }

                    tx.Commit();
                }
            }

            return Result.Succeeded;
        }


        private static bool Initialize(bool getAllLevels)
        {
            _failedLevelIds = [];
            List<ElementId> selectedElemIds = UIApp.ActiveUIDocument.Selection.GetElementIds().ToList();
            if (selectedElemIds.Any())
            {

                _levels = [.. (from id in selectedElemIds
                           where Doc.GetElement(id) is Level
                           select Doc.GetElement(id) as Level)
                               .OrderBy(lvl => Math.Round(lvl.Elevation * 304.8))];
                return true;
            }
            else if (getAllLevels)
            {
                //switch(TaskDialog.Show("RevitOSA: Переименование уровней", "Данная команда обновит отметки в именах всех уровней в активном документе. Желаете продолжить?",
                //                TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No, TaskDialogResult.No))
                switch(MessageBox.Show("Данная команда обновит отметки в именах всех уровней в активном документе. Желаете продолжить?", "RevitOSA: Переименование уровней",
                                MessageBoxButton.YesNo))
                {
                    case MessageBoxResult.Yes:
                        _levels = new FilteredElementCollector(Doc).OfClass(typeof(Level)).Cast<Level>().ToList();
                        return true;
                    default:
                        return false;
                }
            }
            else
            {
                MessageBox.Show("Для выполнения команды выберете хотя бы один уровень в активном документе.", "RevitOSA: Переименование уровней");
                //TaskDialog.Show("RevitOSA: Переименование уровней", "Для выполнения команды выберете хотя бы один уровень в активном документе.");
                return false;
            }
        }

        private static void DisableTransactionWarnings(Transaction tx)
        {
            FailureHandlingOptions opt = tx.GetFailureHandlingOptions();
            opt.SetDelayedMiniWarnings(false);
            opt.SetForcedModalHandling(false);
            tx.SetFailureHandlingOptions(opt);
        }

        private static void UpdateLevelElevationName(Level lvl)
        {
            if (lvl.Document.IsModifiable)
            {
                Regex regex = new(@"[-+]?\d+[" + string.Join("", ComboBoxItems.DecimalSeparators.Values) + @"]\d{3}");
                string oldElevStr = regex.Matches(lvl.Name).Cast<Match>().FirstOrDefault()?.Value;
                string newElevStr = GetLevelElevationStr(lvl);
                lvl.Name = lvl.Name.Replace(oldElevStr, newElevStr);
            }
        }

        private static string GetLevelElevationStr(Level lvl)
        {
            double newElev = Math.Round(lvl.Elevation * 304.8 / 1000, 3);
            string newElevStr = newElev.ToString(((Settings.Default.Plus & newElev > 0) ? "+" : "") + "0.000", CultureInfo.InvariantCulture);
            newElevStr = newElevStr.Replace('.', Settings.Default.DecimalSeparator);
            return newElevStr;
        }
    }
}
