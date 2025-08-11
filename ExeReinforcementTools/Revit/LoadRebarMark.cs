using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeReinforcementTools.Revit
{
    [Transaction (TransactionMode.Manual)]
    public class LoadRebarMark : IExternalCommand
    {
        private readonly ElementFilter rebarFilter = new LogicalOrFilter(new ElementClassFilter(typeof(Rebar)), new ElementClassFilter(typeof(RebarContainer)));

        private UIDocument _uidoc;
        private Document _doc;
        private List<ElementId> _selectedElemIds;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            _uidoc = commandData.Application.ActiveUIDocument;
            _doc = _uidoc.Document;
            _selectedElemIds = [.. _uidoc.Selection.GetElementIds()];


            if (_selectedElemIds.Any())
            {
                using (Transaction tx = new Transaction(_doc, "RevitOSA: Сохранение марки арматуры"))
                {
                    tx.Start();

                    List<Element> rebars = [.. new FilteredElementCollector(_doc, _selectedElemIds).WherePasses(rebarFilter).ToElements()];
                    foreach (Element elem in rebars)
                    {
                        string mark = elem.get_Parameter(BuiltInParameter.REBAR_ELEM_SCHEDULE_MARK).AsString();
                        elem.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set(mark);
                    }

                    tx.Commit();
                }
            }

            return Result.Succeeded;
        }
    }
}
