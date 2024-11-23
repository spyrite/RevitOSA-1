using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.Selection;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeWoodenTools
{
    [Transaction(TransactionMode.Manual)]
    public class AlignBeamtoSelectedEdge : IExternalCommand
    {
        Reference _reference;
        Element _elem;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            try { _reference = inputData.UISel.PickObject(ObjectType.Edge, "Выберите линию модели, линию детализации, либо ребро трёхмерного элемента"); }
            catch { return Result.Cancelled; }

            if (_reference == null) return Result.Cancelled;

            _elem = inputData.Doc.GetElement(_reference);
            GeometryObject geometryElement = _elem.GetGeometryObjectFromReference(_reference);
            Curve selectedCurve = (_elem.GetGeometryObjectFromReference(_reference) as Edge).AsCurve();
            
            if (selectedCurve == null )
            {
                TaskDialog.Show("RevitOSA: Выравнивание балок по линии", "Не удалось определить линию");
                return Result.Cancelled;
            }

            _reference = inputData.UISel.PickObject(ObjectType.Element, new LineElementSelectionFilter(), "Выберите балку");
            _elem = inputData.Doc.GetElement(_reference);

            using (Transaction tx = new(inputData.Doc, "RevitOSA: Выравнивание балок по линии"))
            {
                try
                {
                    tx.Start();
                    (_elem.Location as LocationCurve).Curve = selectedCurve;
                    tx.Commit();
                }

                catch (Exception ex)
                {
                    TaskDialog td = new TaskDialog("RevitOSA: Выравнивание балок по линии");
                    td.MainInstruction = "Не удалось выровнять балку.";
                    td.MainContent = ex.Message;
                    td.Show();
                    return Result.Cancelled;
                }
            }

            return Result.Succeeded;
        }
    }

    public class EdgeSelectionFilter : ISelectionFilter
    {
        private Element _elem;

        public bool AllowElement(Element elem)
        {
            _elem = elem;
            return false;
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            GeometryObject geometryObject = _elem.GetGeometryObjectFromReference(reference);
            return true;
        }
    }
}
