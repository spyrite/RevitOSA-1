using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using ConnectionSettings = RevitOSA.ExeSteelTools.Properties.ColumnBaseConnection;

using static RevitOSA.ExeSteelTools.Resources.ColumnBaseConnetion;

namespace RevitOSA.ExeSteelTools
{
    [Transaction (TransactionMode.Manual)]
    public class CreateColumnBaseConnection : IExternalCommand
    {
        private List<GeometryColumnCache> _columnGeomCaches;
        private FamilySymbol _columnBaseConnectionFamilySym;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            GeometryColumnCache test = new GeometryColumnCache(inputData.Doc.GetElement(inputData.SelectedElemId) as FamilyInstance);

            ElementId columnBaseConnectionFamilyId = (from fam in new FilteredElementCollector(inputData.Doc).OfClass(typeof(Family)).Cast<Family>()
                                                     where fam.Name == ConnectionSettings.Default.familyConnetionsName
                                                     select fam.Id).FirstOrDefault();
            if (columnBaseConnectionFamilyId != null)
            {
                _columnBaseConnectionFamilySym = (from sym in new FilteredElementCollector(inputData.Doc).WherePasses(new FamilySymbolFilter(columnBaseConnectionFamilyId)).Cast<FamilySymbol>()
                                                              where sym.Name == ConnectionSettings.Default.familySymbolConnetionsName
                                                              select sym).FirstOrDefault();

                if (_columnBaseConnectionFamilySym != null)
                {
                    if (inputData.SelectedElemIds.Count > 0)
                        _columnGeomCaches = (from id in inputData.SelectedElemIds
                                            where StructureElementFilters.Columns.PassesFilter(inputData.Doc.GetElement(id))
                                            select new GeometryColumnCache(inputData.Doc.GetElement(id) as FamilyInstance)).ToList();
                    else
                        _columnGeomCaches = (from inst in new FilteredElementCollector(inputData.Doc, inputData.View.Id).WherePasses(StructureElementFilters.Columns).Cast<FamilyInstance>()
                                             select new GeometryColumnCache(inst)).ToList();

                    if (_columnGeomCaches.Count > 0)
                    {
                        using (Transaction tx = new Transaction(inputData.Doc, "RevitOSA: Расстановка баз колонн)"))
                        {
                            tx.Start();

                            foreach (GeometryColumnCache geomColumnCache in _columnGeomCaches)
                            {
                                geomColumnCache.GetSolidData();
                                PlanarFace targetFace = geomColumnCache.Faces.Bottom.First();
                                FamilyInstance connection = inputData.Doc.Create.NewFamilyInstance(targetFace, geomColumnCache.Origins.CenterStartBottom, geomColumnCache.Dirs.X, _columnBaseConnectionFamilySym);
                                SetConnectionParameters(connection);
                            }

                            tx.Commit();
                        }
                    }
                    else
                    {
                        message = "На активном виде колонн не обнаружено";
                        return Result.Failed;
                    }
                }
                else
                {
                    message = "Не найден выбранный тип семейства узлов КМ";
                    return Result.Failed;
                }
            }
            else
            {
                message = "Не найдено выбранное семейство узлов КМ";
                return Result.Failed;
            }
                
            return Result.Succeeded;
        }

        private void SetConnectionParameters(FamilyInstance connection)
        {
            if (connection.GetParameters(anchors_cx).Count > 0) connection.GetParameters(anchors_cx)[0].Set(ConnectionSettings.Default.anchors_cx);
            if (connection.GetParameters(anchors_cy).Count > 0) connection.GetParameters(anchors_cy)[0].Set(ConnectionSettings.Default.anchors_cy);
            if (connection.GetParameters(anchors_D).Count > 0) connection.GetParameters(anchors_D)[0].Set(ConnectionSettings.Default.anchors_D);
            if (connection.GetParameters(anchors_L).Count > 0) connection.GetParameters(anchors_L)[0].Set(ConnectionSettings.Default.anchors_L);
            if (connection.GetParameters(anchors_Loffset).Count > 0) connection.GetParameters(anchors_Loffset)[0].Set(ConnectionSettings.Default.anchors_Loffset);
            if (connection.GetParameters(basePlate_B).Count > 0) connection.GetParameters(basePlate_B)[0].Set(ConnectionSettings.Default.basePlate_B);
            if (connection.GetParameters(basePlate_H).Count > 0) connection.GetParameters(basePlate_H)[0].Set(ConnectionSettings.Default.basePlate_H);
            if (connection.GetParameters(basePlate_t).Count > 0) connection.GetParameters(basePlate_t)[0].Set(ConnectionSettings.Default.basePlate_t);
            if (connection.GetParameters(stiffeners_edgeOffset).Count > 0) connection.GetParameters(stiffeners_edgeOffset)[0].Set(ConnectionSettings.Default.stiffeners_edgeOffset);
            if (connection.GetParameters(stiffeners_H).Count > 0) connection.GetParameters(stiffeners_H)[0].Set(ConnectionSettings.Default.stiffeners_H);
            if (connection.GetParameters(stiffeners_t).Count > 0) connection.GetParameters(stiffeners_t)[0].Set(ConnectionSettings.Default.stiffeners_t);
            if (connection.GetParameters(stiffners_chamfer).Count > 0) connection.GetParameters(stiffners_chamfer)[0].Set(ConnectionSettings.Default.stiffners_chamfer);
            if (connection.GetParameters(stiffners_cutbackBOffset).Count > 0) connection.GetParameters(stiffners_cutbackBOffset)[0].Set(ConnectionSettings.Default.stiffners_cutbackBOffset);
            if (connection.GetParameters(stiffners_cutbackBOffset).Count > 0) connection.GetParameters(stiffners_cutbackBOffset)[0].Set(ConnectionSettings.Default.stiffners_cutbackBOffset);
        }
    }
}
