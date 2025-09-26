using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeProjectTools.Revit
{
    [Transaction (TransactionMode.Manual)]
    public class MoveValuesFromParToPar : IExternalCommand
    {
        private static readonly Guid _sourceParGuid = new ("9efabda1-111e-4056-9782-3077cba88c84"); // OLP_Тип армирования "неправильный", с типом данных "строка"
        private static readonly Guid _targetParGuid = new ("04ca4827-8e5b-4dcc-94ba-38203605bc19"); // OLP_Тип армирования "правильный", с типом данных "целое"

        private UIDocument _uidoc;
        private Document _doc;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            _uidoc = commandData.Application.ActiveUIDocument;
            _doc = _uidoc.Document;

            ElementFilter filter = new ElementMulticategoryFilter([BuiltInCategory.OST_StructuralColumns, BuiltInCategory.OST_Walls]);

            using (Transaction tx = new (_doc, "RevitOSA: Перенос значений параметров"))
            {
                tx.Start();

                foreach (Element elem in new FilteredElementCollector(_doc).WherePasses(filter))
                {
                    string sourceValue = elem.get_Parameter(_sourceParGuid).AsString();

                    if (int.TryParse(sourceValue, out int targetValue))
                        elem.get_Parameter(_targetParGuid).Set(targetValue);
                }

                tx.Commit();
            }    

            return Result.Succeeded;
        }
    }
}
