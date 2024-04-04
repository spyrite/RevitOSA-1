using Autodesk.Revit.Attributes;
using Autodesk.Revit.Creation;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.Executing.Common;
using RevitOSA.Executing.SelectionTools;
using System.Collections.Generic;
using System.Linq;
using RevitOSA.Caching.ElementCaching;
using RevitOSA.FunctionalBase.Tools;
using RevitOSA.FunctionalBase.Modelling;
using RevitOSA.AppServices;

namespace RevitOSA.Executing.Modelling
{
    [Transaction(TransactionMode.Manual)]
    public class ReplacingSystemOpeningsByFamilies : IExternalCommand
    {
        private List<Element> sourceElems = new List<Element>();
        private List<Element> newElems = new List<Element>();
        private List<List<object>> values = new List<List<object>>();

        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.SelectedElemIds.Count > 0) SetElems.DoorsOrWindowsFromSelection
                    (inputData, out sourceElems);
            else try
                {
                    SetElems.DoorsOrWindowsByUser
                        (inputData, out sourceElems);
                }
                catch { return Result.Cancelled; }

            if (sourceElems != null && sourceElems.Count > 0)
            {
                List<FamilyInstanceCreationData> fiCreationDatas = new List<FamilyInstanceCreationData>();
                foreach (Element elem in sourceElems)
                {
                    FamilyInstance fi = elem as FamilyInstance;
                    XYZ loc = (fi.Location as LocationPoint).Point;
                    Level lvl = inputData.Doc.GetElement(fi.Host.LevelId) as Level;
                    FamilyInstanceCreationData fiCreationData = new FamilyInstanceCreationData(loc, fi.Symbol, fi.Host, lvl, StructuralType.NonStructural);
                    fiCreationDatas.Add(fiCreationData);
                }

                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureOpt);

                    tx.Start("Корректировка уровней в окнах и дверях");


                    foreach (Element elem in sourceElems)
                    {
                        List<object> subValues = new List<object>
                        {
                            elem.GetParameters("Перемычка")[0].AsInteger(),
                            elem.GetParameters("Пластины_Раскладка_Смещение")[0].AsDouble(),
                            elem.GetParameters("Смещение перемычки 1 по длине")[0].AsDouble(),
                            elem.GetParameters("Смещение перемычки 2-7 по длине")[0].AsDouble(),
                            elem.GetParameters("Тип перемычки")[0].AsElementId(),
                            elem.GetParameters("Уголок длина")[0].AsDouble(),
                            elem.GetParameters("Уголок слева")[0].AsInteger(),
                            elem.GetParameters("Уголок слева_Смещение по длине")[0].AsDouble(),
                            elem.GetParameters("Уголок справа")[0].AsInteger(),
                            elem.GetParameters("Уголок справа_Смещение по длине")[0].AsDouble(),
                            elem.GetParameters("1П_Зона")[0].AsString(),
                            elem.GetParameters("Стадия возведения")[0].AsElementId()
                        };

                        if (elem.GetParameters("1П_Размер_Высота").Count > 0) subValues.Add(elem.GetParameters("1П_Размер_Высота")[0].AsDouble());
                        if (elem.GetParameters("1П_Размер_Ширина").Count > 0) subValues.Add(elem.GetParameters("1П_Размер_Ширина")[0].AsDouble());

                        values.Add(subValues);

                        inputData.Doc.Delete(elem.Id);
                    }

                    newElems = (from id in inputData.Doc.Create.NewFamilyInstances2(fiCreationDatas)
                                select inputData.Doc.GetElement(id)).ToList();

                    for (int i = 0; i < newElems.Count; i++)
                    {
                        Element elem = newElems[i];
                        List<object> subValues = values[i];
                        elem.GetParameters("Перемычка")[0].Set((int)subValues[0]);
                        elem.GetParameters("Пластины_Раскладка_Смещение")[0].Set((double)subValues[1]);
                        elem.GetParameters("Смещение перемычки 1 по длине")[0].Set((double)subValues[2]);
                        elem.GetParameters("Смещение перемычки 2-7 по длине")[0].Set((double)subValues[3]);
                        elem.GetParameters("Тип перемычки")[0].Set(subValues[4] as ElementId);
                        elem.GetParameters("Уголок длина")[0].Set((double)subValues[5]);
                        elem.GetParameters("Уголок слева")[0].Set((int)subValues[6]);
                        elem.GetParameters("Уголок слева_Смещение по длине")[0].Set((double)subValues[7]);
                        elem.GetParameters("Уголок справа")[0].Set((int)subValues[8]);
                        elem.GetParameters("Уголок справа_Смещение по длине")[0].Set((double)subValues[9]);
                        elem.GetParameters("1П_Зона")[0].Set((string)subValues[10]);
                        elem.GetParameters("Стадия возведения")[0].Set(subValues[11] as ElementId);

                        if (elem.GetParameters("1П_Размер_Высота").Count > 0) elem.GetParameters("1П_Размер_Высота")[0].Set((double)subValues[12]);
                        if (elem.GetParameters("1П_Размер_Ширина").Count > 0) elem.GetParameters("1П_Размер_Ширина")[0].Set((double)subValues[13]);

                    }

                    tx.Commit();
                }
            }

            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class CuttingWallBySlab : IExternalCommand
    {
        private struct SolidBoxData
        {
            internal XYZ Origin;
            internal double L;
            internal double H;
        }

        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            Element wall;
            Element floor;
            try { SetElems.WallThenSlabByUser(inputData, out wall, out floor); }
            catch { return Result.Cancelled; }
            Solid wallSolid = GeometryTools.GetSolid(wall, true);
            Solid floorSolid = GeometryTools.GetSolid(floor, true);
            Solid intersectedSolid = BooleanOperationsUtils.ExecuteBooleanOperation(wallSolid, floorSolid, BooleanOperationsType.Intersect);

            if (intersectedSolid != null)
            {
                FamilySymbol openingType = (from elem in new FilteredElementCollector(inputData.Doc).OfClass(typeof(FamilySymbol))
                                            where (elem as FamilySymbol).FamilyName.StartsWith("231_Ниша прямоугольная")
                                            && (elem as FamilySymbol).get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString() == "Стандарт"
                                            select elem as FamilySymbol).ToList().First();
                WallCache wallC = new WallCache(wall);
                wallC.Geom.GetSolidData();
                XYZ startPoint = intersectedSolid.ComputeCentroid();

                foreach (PlanarFace face in wallC.Geom.Faces.SideLong)
                {
                    IntersectionResult intersectionResult = face.Project(startPoint);
                    if (intersectionResult != null)
                    {
                        using (Transaction tx = new Transaction(inputData.Doc))
                        {
                            tx.Start("Вырезание стены плитой");
                            List<Solid> solids = SolidUtils.SplitVolumes(intersectedSolid).ToList();
                            foreach (Solid solid in solids)
                            {

                                SolidBoxData solidData = GetSolidData(solid, wallC);
                                Transform transform = Transform.CreateTranslation(solidData.Origin - startPoint);

                                XYZ insertPoint = transform.OfPoint(intersectionResult.XYZPoint) - wallC.Geom.Dirs.X * solidData.L / 2
                                    - wallC.Geom.Dirs.Z * solidData.H / 2;
                                FamilyInstance opening = inputData.Doc.Create.NewFamilyInstance(face, insertPoint, wallC.Geom.Dirs.X, openingType);
                                opening.GetParameters("Длина")[0].Set(solidData.L);
                                opening.GetParameters("Ширина")[0].Set(solidData.H);
                                opening.GetParameters("Глубина")[0].Set(wallC.Geom.Dims.T);
                                opening.get_Parameter(BuiltInParameter.PHASE_CREATED).Set(wallC.PhaseId);
                            }
                            tx.Commit();
                            break;
                        }
                    }
                }
            }
            return Result.Succeeded;
        }

        private SolidBoxData GetSolidData(Solid solid, WallCache wallC)
        {
            SolidBoxData data = new SolidBoxData();
            foreach (Edge edge in solid.Edges) 
            { 
                Curve curve = edge.AsCurve();
                if (curve is Line
                    && data.L == 0
                    && ((curve as Line).Direction.IsAlmostEqualTo(wallC.Geom.Dirs.X)
                    || (curve as Line).Direction.IsAlmostEqualTo(-wallC.Geom.Dirs.X))) data.L = curve.Length;
                else if (curve is Line
                    && data.H == 0
                    && ((curve as Line).Direction.IsAlmostEqualTo(wallC.Geom.Dirs.Z)
                    || (curve as Line).Direction.IsAlmostEqualTo(-wallC.Geom.Dirs.Z))) data.H = curve.Length;
                if (data.L != 0 & data.H != 0) break;
            }
            data.Origin = solid.ComputeCentroid();
            return data;
        }

    }

    [Transaction(TransactionMode.Manual)]
    public class CutElementByVoids : IExternalCommand
    {
        private List<Element> elems = new List<Element>();

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.SelectedElemIds.Count > 0) elems = (from id in inputData.SelectedElemIds
                                                              select inputData.Doc.GetElement(id)).ToList();
            else try { SetElems.AllByUser(inputData, out elems); }
                 catch { return Result.Cancelled; }

            if (elems != null && elems.Count > 0)
            {
                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureOpt);

                    tx.Start("Вырезание целевой геометрии элементов полостями");

                    foreach (Element elem in elems)
                        if (ExtractingTools.ConcreteExtractor.IsConcrete(elem)) ElementGeometryModifying.CutByConcreteInserts(elem);
                        else if (ExtractingTools.SteelExtractor.IsSteel(elem)) ElementGeometryModifying.CutByScrewsInConnection(elem);

                    tx.Commit();
                }
            }
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class UncutElementByVoids : IExternalCommand
    {
        private List<Element> elems = new List<Element>();

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.SelectedElemIds.Count > 0) elems = (from id in inputData.SelectedElemIds
                                                              select inputData.Doc.GetElement(id)).ToList();
            else try { SetElems.AllByUser(inputData, out elems); }
                catch { return Result.Cancelled; }

            if (elems != null && elems.Count > 0)
            {
                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureOpt);

                    tx.Start("Отмена вырезания целевой геометрии элементов полостями");

                    foreach (Element elem in elems) ElementGeometryModifying.UncutByInstances(elem);

                    tx.Commit();
                }
            }
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class MassUnjoinGeometry : IExternalCommand
    {
        private List<Element> elems = new List<Element>();

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.SelectedElemIds.Count > 0) SetElems.ColumnsOrWallsFromSelection
                    (inputData, out elems);
            else try
                {
                    SetElems.ColumnsOrWallsByUser
                        (inputData, out elems);
                }
                catch { return Result.Cancelled; }

            if (elems != null && elems.Count > 0)
            {
                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureOpt);

                    tx.Start("Массовое отсоединение геометрии");

                    foreach (Element elem in elems)
                    {
                        List<ElementId> joinedElemIds = JoinGeometryUtils.GetJoinedElements(inputData.Doc, elem).ToList();
                        foreach (ElementId elemId in joinedElemIds)
                        {
                            Element joinedElem = inputData.Doc.GetElement(elemId);
                            JoinGeometryUtils.UnjoinGeometry(inputData.Doc, elem, joinedElem);
                        }

                        if (elem is Wall)
                        {
                            Wall wall = elem as Wall;
                            WallUtils.DisallowWallJoinAtEnd(wall, 0);
                            WallUtils.DisallowWallJoinAtEnd(wall, 1);
                        }
                    }

                    tx.Commit();
                }
            }
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class FamilyToAssembly : IExternalCommand
    {
        private List<Element> elems = new List<Element>();
        private List<AssemblyInstance> ais = new List<AssemblyInstance>();
        private List<ElementId> atIds;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count > 0)
            {
                SetElems.FamilyInstancesFromSelection(inputData, out elems);
                if (elems.Count == 0) SetElems.FamilyInstancesFromFamilySymbolSelection(inputData, out elems);
            }
            else try
                {
                    SetElems.FamilyInstancesByUser
                        (inputData, out elems);
                }
                catch { return Result.Cancelled; }


            if (elems != null && elems.Count > 0)
            {


                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureOpt);

                    tx.Start("Создание сборок из компонентов семейства");

                    foreach (Element elem in elems)
                    {
                        FamilyInstance instance = elem as FamilyInstance;
                        AssemblyInstance ai = null;

                        if (RibbonTabConfiguration.AICreationModeSwitch.Current == RibbonTabConfiguration.AICreationModeSwitch.GetItems()[0])
                            ai = AssemblyTools.CreateAIFromFamilyInstanceComponents(instance);
                        else
                            ai = AssemblyTools.CreateAIFromFamilyInstanceWithAttachedComponents(instance);
                        if (ai != null) ais.Add(ai);
                    }

                    tx.Commit();

                    if (ais.Count > 0)
                        atIds = (from ai in ais
                                 select ai.GetTypeId()).ToList();

                    
                    
                    if (atIds != null && atIds.Count > 0)
                    {
                        tx.Start("Переименование типов сборок");

                        List<ElementId> renamedATs = new List<ElementId>();
                        for (int i = 0; i < atIds.Count; i++)
                        {
                            ElementId atId = atIds[i];
                            if (!renamedATs.Contains(atId))
                            {
                                AssemblyType at = inputData.Doc.GetElement(atId) as AssemblyType;
                                string mark = ElementParametersAssistant.GetElementMark(elems[i]);
                                if (!string.IsNullOrEmpty(mark)) AssemblyTools.SetATName(at, mark);
                            }
                        }

                        tx.Commit();
                    }

                    //tx.Start("Создание спецификаций и маркировка элементов");

                    

                    //tx.Commit();

                }
            }

            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class SetElemPhase : IExternalCommand
    {
        private List<Element> elems = new List<Element>();

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count > 0) elems = (from id in inputData.SelectedElemIds select inputData.Doc.GetElement(id)).ToList();
            else try
                {
                    SetElems.AllByUser
                        (inputData, out elems);
                }
                catch { return Result.Cancelled; }

            if (elems != null && elems.Count > 0)
            {
                PhaseAssistant.Initialize(inputData.Doc);

                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureOpt);

                    tx.Start("Определение стадий для элементов");

                    foreach (Element elem in elems)
                    {
                        PhaseAssistant.SetElemPhaseByLevel(elem);
                        if (elem is Group)
                        {
                            Group gr = elem as Group;
                            foreach (ElementId subId in gr.GetMemberIds())
                            {
                                Element subElem = inputData.Doc.GetElement(subId);
                                if (!elems.Contains(subElem)) PhaseAssistant.SetElemPhaseByLevel(subElem);
                            }
                        }
                    }

                    tx.Commit();
                }
                inputData.UIDoc.Selection.SetElementIds(new List<ElementId>());
                PhaseAssistant.IsInitialized = false;
            }
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class ExtractVoidsFromLink : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count > 0) SetElemIds.HostsFromSelection(inputData);
            else try { SetElemIds.HostsByUser(inputData); }
                catch { return Result.Cancelled; }

            if (inputData.SelectedElemIds.Count > 0)
            {
                ElementTransfer.linkCollector = null;
                ElementTransfer.allLinkedWallIds = null;
                ElementTransfer.allLinkedSlabIds = null;

                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                    failureOpt.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureOpt);

                    tx.Start("Трансфер отверстий из связанных моделей АС, АР");
                    foreach (ElementId id in inputData.SelectedElemIds)
                    {
                        Element elem = inputData.Doc.GetElement(id);
                        if (elem is Wall) ElementTransfer.ExtractWallVoidsFromLink(elem as Wall);
                        if (elem is Floor) ElementTransfer.ExtractSlabVoidsFromLink(elem as Floor);
                    }
                    tx.Commit();
                }
            }
            return Result.Succeeded;
        }
    }
}
