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
using System.Windows;
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;
using Settings = RevitOSA.ExeBaseManageTools.Properties.LevelNames;

namespace RevitOSA.ExeBaseManageTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class GridNames : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new(commandData);

            List<Grid> grids = (from id in inputData.SelectedElemIds
                                  where inputData.Doc.GetElement(id) is Grid
                                  select inputData.Doc.GetElement(id) as Grid).ToList();

            if (grids.Count > 0)
            {  
                using (Transaction tx = new Transaction(inputData.Doc, "RevitOSA: Переименование осей"))
                {
                    FailureHandlingOptions opt = tx.GetFailureHandlingOptions();
                    opt.SetDelayedMiniWarnings(false);
                    opt.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(opt);

                    tx.Start();


                    foreach (Grid grid in grids)
                    {
                        try
                        {
                            //string gridSection = string.Format("{0:0.##}", grid.get_Parameter(Guid.Parse(OLP_Identity_BuildingSection)).AsDouble().ToString());
                            string gridBuilding = grid.get_Parameter(Guid.Parse(p_Identity_Building)).AsString();
                            if (!grid.Name.Contains(gridBuilding))
                                grid.Name = gridBuilding + "#" + grid.Name;
                            else
                                elementSet.Insert(grid);
                        }
                        catch (Exception ex)
                        {
                            elementSet.Insert(grid);
                        }
                    }

                    tx.Commit();
                }

                if (elementSet.IsEmpty) return Result.Succeeded;
                else
                {
                    List<ElementId> failedGridIds = elementSet.Cast<Element>().Select(g => g.Id).ToList();
                    MessageBox.Show( "Не удалось переименовать следующие оси:\n" + failedGridIds);
                    return Result.Succeeded;
                }
            }

            else
            {
                message = "Не выбрано ни одной оси. Команда отменена.";
                return Result.Failed;
            }
            ;
        }
    }
}
