using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeViewTranformUtils.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class CreateViewSectionByElement : IExternalCommand
    {
        private const string viewFamilyTypeName = "1П_Изделия_Плиты шахт лифтов_Опалубка";

        private UIDocument _uidoc;
        private Document _doc;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            _uidoc = commandData.Application.ActiveUIDocument;
            _doc = _uidoc.Document;
            
            List<ElementId> selectedIds = [.. _uidoc.Selection.GetElementIds()];
            if (!selectedIds.Any() ) { return Result.Cancelled; }

            List<Element> selectedElems = [.. selectedIds.Select(id => _doc.GetElement(id))];

            ElementId viewFamilyTypeId = new FilteredElementCollector(_doc).OfClass(typeof(ViewFamilyType)).
                Where(x => x.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_NAME).AsString() == viewFamilyTypeName).FirstOrDefault()?.Id;

            if (viewFamilyTypeId == null || selectedElems.FindAll(elem => elem.get_BoundingBox(null) == null).Any()) { return Result.Cancelled; }

            List<BoundingBoxXYZ> bboxes = selectedElems.Select(elem => elem.get_BoundingBox(null).GetExtendedBBox(50)).ToList();
            foreach (BoundingBoxXYZ bbox in bboxes)
                bbox.Transform = Transform.CreateReflection(Plane.CreateByNormalAndOrigin(XYZ.BasisZ, 
                    new XYZ(0, 0, bbox.Min.Z + (bbox.Max.Z - bbox.Min.Z)/2 ) ));
            

            using (Transaction tx = new(_doc, "RevitOSA: Создание сечения"))
            {
                tx.Start();

                foreach (BoundingBoxXYZ bbox in bboxes)
                    ViewSection.CreateDetail(_doc, viewFamilyTypeId, bbox);

                tx.Commit();
            }


            return Result.Succeeded;
        }

        
    }

    public static class Extensions
    {
        public static BoundingBoxXYZ GetExtendedBBox(this BoundingBoxXYZ sourceBBox, double ext)
        {
            sourceBBox.Min = new XYZ(sourceBBox.Min.X - ext / 308.4, sourceBBox.Min.Y - ext / 304.8, sourceBBox.Min.Z - ext / 304.8);
            sourceBBox.Max = new XYZ(sourceBBox.Max.X + ext / 308.4, sourceBBox.Max.Y + ext / 304.8, sourceBBox.Max.Z + ext / 304.8);
            return sourceBBox;
        }
    }
}

