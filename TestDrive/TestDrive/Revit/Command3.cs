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
using System.Windows;

namespace RevitOSA.TestDrive
{
    [Transaction(TransactionMode.Manual)]
    public class Command3 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            double sumX = 0;
            double sumY = 0;
            double sumOther = 0;

            foreach (ElementId id in inputData.SelectedElemIds)
            {
                Element elem = inputData.Doc.GetElement(id);
                if (elem is ModelCurve)
                {
                    Curve curve = (elem as ModelCurve).GeometryCurve;
                    if (curve is Line line)
                    {
                        XYZ dir = GeometryTools.VecABS(line.Direction);
                        if (dir.IsAlmostEqualTo(XYZ.BasisX)) sumX += Math.Round(line.Length*304.8);
                        else if (dir.IsAlmostEqualTo(XYZ.BasisY)) sumY += Math.Round(line.Length * 304.8);
                    }
                    else sumOther += Math.Round(curve.Length * 304.8);
                }
            }
            string info = string.Format("Суммарная длина выбранных линий составляет:\nвдоль оси X: {0} мм;\nвдоль оси Y: {1} мм;\nпрочее: {2} мм",
                sumX.ToString(), sumY.ToString(), sumOther.ToString());

            MessageBox.Show(messageBoxText: info);

            return Result.Succeeded;
        }
    }
}
