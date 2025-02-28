using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Microsoft.SqlServer.Server;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreSettings.ResourcesOLP;
using RevitOSA.ExeBaseManageTools.Views;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;
using Settings = RevitOSA.ExeBaseManageTools.Properties.LevelNames;

namespace RevitOSA.ExeBaseManageTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class LevelNames : IExternalCommand
    {
        private NumberFormatInfo _format;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new(commandData);

            List<Level> levels = (from id in inputData.SelectedElemIds
                                  where inputData.Doc.GetElement(id) is Level
                                  select inputData.Doc.GetElement(id) as Level).ToList();

            


            if (levels.Count > 0 ) 
            {
                _format = new();

                bool? result = new LevelNamesInputWindow().ShowDialog();
                if (result != true) return Result.Cancelled;

                List<string> existLvlNames = (from lvl in new FilteredElementCollector(inputData.Doc).OfClass(typeof(Level))
                                             select lvl.Name).ToList();

                int n = Settings.Default.StartN;

                levels = levels.OrderBy(lvl => Math.Round(lvl.Elevation*304.8)).ToList();
                List<string> newNames = [];
                foreach (Level lvl in levels) 
                {
                    //string elev = Math.Round(lvl.Elevation * 304.8, 3).ToString();
                    //string newName = Settings.Default.Prefix + n.ToString() + "_" + elev.Insert(elev.Count() - 3, ".") + "_" + Settings.Default.Suffix;

                    string elev = Math.Round(lvl.Elevation * 304.8 / 1000, 3).ToString("0.000", _format);
                    string newName = Settings.Default.Prefix + n.ToString() + "_" + elev + "_" + Settings.Default.Suffix;
                    newNames.Add(newName);
                    n++;
                }

                using(Transaction tx = new Transaction(inputData.Doc, "RevitOSA: Переименование уровней"))
                {
                    FailureHandlingOptions opt = tx.GetFailureHandlingOptions();
                    opt.SetDelayedMiniWarnings(false);
                    opt.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(opt);

                    tx.Start();

                    for (int i = 0; i < levels.Count; i++) levels[i].Name = newNames[i] + "_temp";

                    inputData.Doc.Regenerate();

                    for (int i = 0; i < levels.Count; i++)
                    {
                        levels[i].Name = newNames[i];
                        string lvlNStr = newNames[i].Split('_')[0].Substring(Settings.Default.Prefix.Count());

                        //Заполнение параметров
                        if (double.TryParse(lvlNStr, out double lvlN)) levels[i].get_Parameter(new Guid(p_Identity_Level)).Set(lvlN);
                        //levels[i].get_Parameter(new Guid(p_Identity_Building)).Set(suffix.Split('_').Last());
                    }
                    
                    tx.Commit();
                } 

                if (elementSet.IsEmpty) return Result.Succeeded;
                else
                {
                    List<ElementId> failedLevelIds = elementSet.Cast<Level>().Select(l => l.Id).ToList();
                    message = "Не удалось переименовать следующие уровни - имена уже существуют:\n" + failedLevelIds;
                    return Result.Failed;
                }
            }

            else
            {
                message = "Не выбрано ни одного уровня. Команда отменена.";
                return Result.Failed;
            }
            ;
        }
    }
}
