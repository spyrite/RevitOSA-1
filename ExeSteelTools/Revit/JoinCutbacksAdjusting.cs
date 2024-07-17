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

namespace RevitOSA.ExeSteelTools.Revit
{
    [Transaction (TransactionMode.Manual)]
    public class JoinCutbacksAdjusting : IExternalCommand
    {
        private List<BuiltInParameter> _cutbackParameterIds =
        [
            BuiltInParameter.START_JOIN_CUTBACK,
            BuiltInParameter.END_JOIN_CUTBACK,
            BuiltInParameter.START_EXTENSION,
            BuiltInParameter.END_EXTENSION
        ];

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new InputData(commandData);

            FilteredElementCollector collector;
            if (inputData.SelectedElemIds.Count > 0)
                collector = new FilteredElementCollector(inputData.Doc, inputData.SelectedElemIds).WherePasses(StructureElementFilters.Beams);
            else
                collector = new FilteredElementCollector(inputData.Doc, inputData.View.Id).WherePasses(StructureElementFilters.Beams);

            using (Transaction tx = new Transaction(inputData.Doc, "RevitOSA: Настройка сокращений/примыканий"))
            {
                tx.Start();

                foreach (Element elem in collector)
                {
                    if (elem.Location is LocationCurve)
                    {
                        FamilyInstance beam = elem as FamilyInstance;
                        GeometryBeamCache geomBeamCache = new GeometryBeamCache(beam);
                        geomBeamCache.GetSolidData();
                        switch (beam.get_Parameter(BuiltInParameter.INSTANCE_STRUCT_USAGE_PARAM).AsInteger())
                        {
                            case 3:
                                break;

                            case 4:
                                List<FamilyInstance> connectedBeams = (beam.Location as LocationCurve).get_ElementsAtJoin(0).OfType<FamilyInstance>().ToList();
                                connectedBeams.Remove(beam);
                                foreach (FamilyInstance connectedBeam in connectedBeams)
                                {
                                    GeometryBeamCache geomConnectedBeamCache = new GeometryBeamCache(connectedBeam);
                                    geomConnectedBeamCache.GetSolidData();
                                    foreach (Plane plane in geomConnectedBeamCache.UnboundFaces.SideLong)
                                    {

                                    }
                                    geomConnectedBeamCache.UnboundFaces.Front.First().Project(geomBeamCache.Faces.Left.First().Origin, out _, out double dst1);
                                    
                                }


                                break;
                            default: break;
                        }
                    }
                }    

                tx.Commit();
            }


            return Result.Succeeded;
        }
    }
}
