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

namespace RevitOSA.ExeSelectionTools.Revit
{

    [Transaction(TransactionMode.ReadOnly)]
    public class SelectByExtrusionSolid : IExternalCommand
    {
        public double ExtrusionDistance { get; set; }

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            if (inputData.SelectedElemId == null)
            {
                message = "Не выбран элемент, из которого будет получено твердое тело для выбора других элементов. Команда отменена.";
                return Result.Cancelled;
            }

            Element selectedElem = inputData.Doc.GetElement(inputData.SelectedElemId);

            if (selectedElem is Floor)
            {
                ExtrusionDistance = 150000 / 304.8;

                //SlabCache slabCache = new(selectedElem);
                //slabCache.Geom.GetSolidData();


                Solid slabSolid = selectedElem.get_Geometry(new Options()).ToList().Find(geom => geom is Solid && (geom as Solid).Volume > 0) as Solid;
                List<PlanarFace> topFaces = new List<PlanarFace>();
                foreach (Face face in slabSolid.Faces) { if (face is PlanarFace && (face as PlanarFace).FaceNormal.IsAlmostEqualTo(XYZ.BasisZ)) topFaces.Add(face as PlanarFace); };

                Solid selectionSolid = GeometryTools.GetExtendedSolidFromFace(topFaces[0], 0, 0, ExtrusionDistance, false);
                if (topFaces.Count > 1)
                {
                    for (int i = 1; i < topFaces.Count; i++)
                    {
                        Solid additionalSolid = GeometryTools.GetExtendedSolidFromFace(topFaces[i], 0, 0, ExtrusionDistance, false);
                        BooleanOperationsUtils.ExecuteBooleanOperationModifyingOriginalSolid(selectionSolid, additionalSolid, BooleanOperationsType.Union);
                    }
                }

                List<ElementId> intesectedElemIds = [selectedElem.Id];
                ElementFilter filter = new ElementIntersectsSolidFilter(selectionSolid);
                intesectedElemIds.AddRange(new FilteredElementCollector(inputData.Doc, inputData.View.Id).WherePasses(filter).ToElementIds());

                inputData.UIDoc.Selection.SetElementIds(intesectedElemIds);
                return Result.Succeeded;
            }

            else
            {
                message = "Данная команда поддерживает только выбор плиты. Для выполнения выберете одну плиту и перезапустите команду.";
                return Result.Failed;
            }
        }
    }
}
