using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace RevitOSA.ExeBaseManageTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class GridExtends : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            List<GridCache> gridCaches = (from id in inputData.SelectedElemIds
                                where inputData.Doc.GetElement(id) is Grid
                                select new GridCache(inputData.Doc.GetElement(id) as Grid)).ToList();

            string scopeBoxName = "П set_0";
            ElementId scopeBoxId = (from elem in new FilteredElementCollector(inputData.Doc).OfCategory(BuiltInCategory.OST_VolumeOfInterest)
                                   where elem.Name == scopeBoxName
                                   select elem.Id).FirstOrDefault();

            if (gridCaches.Count > 0 ) 
            {
                using(Transaction tx = new Transaction(inputData.Doc, "RevitOSA: Корректировка вертикальных границ осей"))
                {
                    tx.Start();

                    foreach (GridCache gridCache in gridCaches) gridCache.Grid.get_Parameter(BuiltInParameter.DATUM_VOLUME_OF_INTEREST).Set(scopeBoxId);
                    inputData.Doc.Regenerate();
                    foreach (GridCache gridCache in gridCaches)
                    {
                        gridCache.Grid.get_Parameter(BuiltInParameter.DATUM_VOLUME_OF_INTEREST).Set(ElementId.InvalidElementId);
                        gridCache.Grid.SetCurveInView(DatumExtentType.Model, inputData.Doc.ActiveView, gridCache.Lines.First());
                    }
                        
                    tx.Commit();
                }    
            }

            return Result.Succeeded;
        }
    }
}
