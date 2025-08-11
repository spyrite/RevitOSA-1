using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Mechanical;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeSteelTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class CreateSimilarSubComponent : IExternalCommand
    {
        private Document _doc;
        private UIDocument _uidoc;
        private ElementId _selectedElemId;
        private Element _selectedElem;

        private Dictionary<Parameter, object> _parameterData;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            _uidoc = commandData.Application.ActiveUIDocument;
            _doc = _uidoc.Document;
            
            _selectedElemId = _uidoc.Selection.GetElementIds().FirstOrDefault();
            if (_selectedElemId == null) return Result.Cancelled;
            _selectedElem = _doc.GetElement(_selectedElemId);

            _parameterData = [];
            foreach (Parameter par in _selectedElem.Parameters)
            {
                if (!_parameterData.ContainsKey(par))
                    switch (par.StorageType)
                    {
                        case StorageType.Integer:
                            _parameterData[par] = par.AsInteger();
                            break;
                        case StorageType.Double:
                            _parameterData[par] = par.AsDouble();
                            break;
                        case StorageType.String:
                            _parameterData[par] = par.AsString();
                            break;
                        case StorageType.ElementId:
                            _parameterData[par] = par.AsElementId();
                            break;
                        default:
                            _parameterData[par] = null;
                            break;
                }
            }
            


            return Result.Succeeded;
        }
    }
}
