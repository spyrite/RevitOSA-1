using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using RevitOSA.ExeProjectTools.Customs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeProjectTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class MoveValuesFromSymParsToInstPars : IExternalCommand
    {
        private UIDocument _uidoc;
        private Document _doc;

        private FamilyInstance _sourceInst;
        private FamilyInstance _targetInst;

        private Dictionary<string, object> _movingParameterData;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            _uidoc = commandData.Application.ActiveUIDocument;
            _doc = _uidoc.Document;

            try { _sourceInst = _doc.GetElement(_uidoc.Selection.PickObject(ObjectType.Element, "Выберете элемент, с которых будут считаны параметры ТИПА")) as FamilyInstance; }
            catch { return Result.Cancelled; }

            try { _targetInst = _doc.GetElement(_uidoc.Selection.PickObject(ObjectType.Element, "Выберете элемент, для которых будут заполняться параметры ЭКЗЕМПЛЯРА")) as FamilyInstance; }
            catch { return Result.Cancelled; }

            _movingParameterData = _sourceInst.Symbol.Parameters.Cast<Parameter>()
                .Where(p1 => !p1.IsShared
                && (p1.Definition as InternalDefinition).BuiltInParameter == BuiltInParameter.INVALID
                && _targetInst.Parameters.Cast<Parameter>().Select(p2 => p2.Definition.Name).Contains(p1.Definition.Name))
                .ToDictionary(p => p.Definition.Name, p => GetParameterValue(p));

            using (Transaction tx = new (_doc, "RevitOSA: Перемещение значений параметров типа в параметры экземпляра"))
            {
                tx.Start();

                foreach (string parName in _movingParameterData.Keys)
                    _targetInst.Parameters.Cast<Parameter>().ToList().Find(p => p.Definition.Name == parName)?.SetObjectValue(_movingParameterData[parName]);

                tx.Commit();
            }    


            return Result.Succeeded;
        }

        private object GetParameterValue(Parameter par)
        {
            return par.StorageType switch
            {
                StorageType.Integer => par.AsInteger(),
                StorageType.Double => par.AsDouble(),
                StorageType.String => par.AsString(),
                StorageType.ElementId => par.AsElementId(),
                _ => null,
            };
        }
    }
}
