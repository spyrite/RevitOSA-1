using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeProjectTools.Revit
{

    public class DeleteAllOutOfVolumeOfInterest : IExternalCommand
    {
        private UIDocument _uidoc;
        private Document _doc;


        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            _uidoc = commandData.Application.ActiveUIDocument;
            _doc = _uidoc.Document;

            Floor floor = new FilteredElementCollector(_doc).OfClass(typeof(Floor)).Cast<Floor>().First();
            //Sketch sketch = _doc.GetElement(floor.SketchId) as Sketch;
            //SketchEditScope scketchEditor = new(_doc, "tx");


            return Result.Succeeded;
        }
    }
}
