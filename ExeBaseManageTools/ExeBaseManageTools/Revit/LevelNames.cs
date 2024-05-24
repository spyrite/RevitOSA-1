using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreSettings.ResourcesOLP;
using System;
using System.Collections.Generic;
using System.Linq;

using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;

namespace RevitOSA.ExeBaseManageTools
{
    [Transaction(TransactionMode.Manual)]
    public class LevelNames : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new InputData(commandData);

            List<Level> levels = (from id in inputData.SelectedElemIds
                                  where inputData.Doc.GetElement(id) is Level
                                  select inputData.Doc.GetElement(id) as Level).ToList();

            


            if (levels.Count > 0 ) 
            {
                List<string> existLvlNames = (from lvl in new FilteredElementCollector(inputData.Doc).OfClass(typeof(Level))
                                             select lvl.Name).ToList();

                string prefix = "L";
                string suffix = "_К1";
                int n = 2;

                levels = levels.OrderBy(lvl => Math.Round(lvl.Elevation*304.8)).ToList();
                List<string> newNames = new List<string>();
                foreach (Level lvl in levels) 
                {
                    string elev = Math.Round(lvl.Elevation * 304.8, 3).ToString();
                    string newName = prefix + n.ToString() + "_" + elev.Insert(elev.Count() - 3, ".") + suffix;
                    newNames.Add(newName);
                    n++;
                }

                using(Transaction tx = new Transaction(inputData.Doc, "RevitOSA: Переименование уровней"))
                {
                    tx.Start();

                    for (int i = 0; i < levels.Count; i++) levels[i].Name = newNames[i] + "_temp";

                    inputData.Doc.Regenerate();

                    for (int i = 0; i < levels.Count; i++)
                    {
                        levels[i].Name = newNames[i];
                        string lvlNStr = newNames[i].Split('_')[0].Substring(prefix.Count());

                        //Заполнение параметров
                        if (double.TryParse(lvlNStr, out double lvlN)) levels[i].get_Parameter(new Guid(p_Identity_Level)).Set(lvlN);
                        //levels[i].get_Parameter(new Guid(p_Identity_Building)).Set(suffix.Split('_').Last());
                    }
                    
                    tx.Commit();
                } 

                if (elementSet.IsEmpty) return Result.Succeeded;
                else
                {
                    message = "Не удалось переименовать некоторые уровни - имена уже существуют.";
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
