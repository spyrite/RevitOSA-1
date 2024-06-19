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

namespace RevitOSA.ExeFamilyManageTools
{
    [Transaction(TransactionMode.Manual)]
    public class SetFamilyOriginToZero : IExternalCommand
    {
        private List<ReferencePlane> _allRPsPlan;
        private List<ElementId> _movingElemIds;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.Doc.IsFamilyDocument)
            {
                _allRPsPlan = (from rp in new FilteredElementCollector(inputData.Doc).OfClass(typeof(ReferencePlane)).Cast<ReferencePlane>()
                                                    where !GeometryTools.VecABS(rp.Normal).IsAlmostEqualTo(XYZ.BasisZ)
                                                    select rp).ToList();

                List <ReferencePlane> startRPs = (from rp in _allRPsPlan
                                                  where rp.get_Parameter(BuiltInParameter.DATUM_PLANE_DEFINES_ORIGIN).AsInteger() == 1
                                                  select rp).ToList();

                View viewPlan = new FilteredElementCollector(inputData.Doc).OfClass(typeof(ViewPlan)).First() as View;

                if (startRPs.Count == 2)
                {
                    Line line1 = startRPs.First().GetCurvesInView(DatumExtentType.Model, viewPlan).First() as Line;
                    Plane plane2 = startRPs.Last().GetPlane();
                    plane2.Project(line1.Origin, out UV uv, out _);
                    XYZ currentOrigin = plane2.Origin + plane2.XVec*uv.U + plane2.YVec*uv.V;

                    List<double> xyOffsets = [Math.Round(currentOrigin.X * 304.8), Math.Round(currentOrigin.Y * 304.8)];
                    TaskDialog td = new TaskDialog("RevitOSA: Выравнивание начальных ОП");

                    if (xyOffsets.First() != 0 && xyOffsets.Last() != 0)
                    {
                        td.MainInstruction = "Обнаружено смещение начальных опорных плоскостей активного семейства";
                        td.MainContent = "Текущая позиция: X = " + xyOffsets[0] + " мм; Y = " + xyOffsets[1] + " мм." +
                                        "\nБудет выполнено смещение в позицию X = 0; Y = 0." +
                                        "\nПродолжить?";
                        td.CommonButtons = TaskDialogCommonButtons.Yes |
                        TaskDialogCommonButtons.No;

                        TaskDialogResult result = td.Show();

                        if (result == TaskDialogResult.Yes)
                        {
                            _movingElemIds = (from rp in _allRPsPlan select rp.Id).ToList();
                            XYZ movingVec = new(-currentOrigin.X, -currentOrigin.Y, 0);
                            using (Transaction tx = new Transaction(inputData.Doc, "RevitOSA: Выравнивание начальных ОП по внутреннему началу"))
                            {
                                tx.Start();

                                ElementTransformUtils.MoveElements(inputData.Doc, _movingElemIds, movingVec);

                                tx.Commit();
                            }
                        }
                    }
                    else
                    {
                        td.MainInstruction = "Cмещение начальных опорных плоскостей активного семейства не обнаружено.";
                        td.Show();
                    }
                }

                return Result.Succeeded;
            }

            else
            {
                message = "Активный документ не является семейством";
                return Result.Failed;
            }
        }
    }
}
