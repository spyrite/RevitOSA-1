using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using RevitOSA.Executing.Common;
using RevitOSA.Executing.SelectionTools;
using System.Collections.Generic;
using Autodesk.Revit.Creation;
using Document = Autodesk.Revit.DB.Document;
using System.Linq;
using RevitOSA.FunctionalBase.Tools;
using System;
using RevitOSA.Caching.ElementCaching;
using RevitOSA.Properties;
using RevitOSA.Caching.GeometryCaching;

using ModelSettings = RevitOSA.Properties.Modelling;
using static RevitOSA.Resources.RevitParameters;
using RevitOSA.Resources;
using System.Xml.Schema;

namespace RevitOSA.ProgrammingServices
{
    public static class TempGraphicTools
    {
        public static void CreateDirectShapeFromGeomCache(Document doc, GeometryCache geomCache)
        {
            DirectShape tempHost = DirectShape.CreateElement(doc, geomCache.Elem.Category.Id);
            tempHost.SetShape(new List<GeometryObject> {geomCache.Solid });
            doc.Regenerate();
        }
        public static void CreateDirectShapeFromSolid(Document doc, Solid solid)
        {
            Category cat = Category.GetCategory(doc, BuiltInCategory.OST_GenericModel);
            DirectShape tempHost = DirectShape.CreateElement(doc, cat.Id);
            tempHost.SetShape(new List<GeometryObject> { solid });
            doc.Regenerate();
        }
        public static void CreateLine(Document doc, XYZ p0, XYZ p1, XYZ yVec)
        {
            Line line = Line.CreateBound(p0, p1);
            Plane plane = Plane.CreateByNormalAndOrigin(yVec, p0);
            SketchPlane sketchPlane = SketchPlane.Create(doc, plane);
            doc.Create.NewModelCurve(line, sketchPlane);
            //234
        }
    }

    //Очистка модели от арматуры

    /*[Transaction(TransactionMode.Manual)]
    public class TestBlock : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            Document doc = inputData.Doc;

            //Очистка сборок
            List<ElementId> aiIds = (from elem in new FilteredElementCollector(doc).OfClass(typeof(ViewSection))
                                     where (elem as ViewSection).IsAssemblyView & elem.get_Parameter(BuiltInParameter.VIEWPORT_SHEET_NUMBER).HasValue
                                     select (elem as ViewSection).AssociatedAssemblyInstanceId).ToList();

            List<ElementId> aiIdsToDelete = new FilteredElementCollector(doc).OfClass(typeof(AssemblyInstance)).Excluding(aiIds).ToElementIds().ToList();

            List<ElementId> rebarIdsToDelete = (from elem in new FilteredElementCollector(doc).WherePasses(RebarFilters.All)
                                                where elem.AssemblyInstanceId == ElementId.InvalidElementId
                                                select elem.Id).ToList();

            List<ElementId> elemIdsToDelete = (from elem in new FilteredElementCollector(doc).WherePasses(StructureElementFilters.Union)
                                               where !RebarHostData.IsValidHost(elem) || (RebarHostData.IsValidHost(elem) && RebarHostData.GetRebarHostData(elem).GetRebarsInHost().Count == 0)
                                               select elem.Id).ToList();

            ElementFilter viewFilter = new ElementMulticlassFilter(new List<Type> { typeof(ViewPlan), typeof(ViewSection), typeof(ViewSchedule), typeof(View3D) });
            List<ElementId> viewIdsToDelete = (from elem in new FilteredElementCollector(doc).WherePasses(viewFilter).WhereElementIsNotElementType()
                                               where !(elem as View).IsAssemblyView & elem.get_Parameter(BuiltInParameter.VIEWPORT_SHEET_NUMBER).HasValue
                                               select elem.Id).ToList();


            using (Transaction tx = new Transaction(doc))
            {
                tx.Start("Очистка от лишней арматуры и хостов");

                //doc.Delete(aiIdsToDelete);
                //doc.Delete(rebarIdsToDelete);
                //doc.Delete(elemIdsToDelete);
                //doc.Delete(viewIdsToDelete);

                tx.Commit();
            }


            


            return Result.Succeeded;
        }
    }*/

    /*[Transaction(TransactionMode.Manual)]
    public class TestBlock : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            XYZ p0 = new XYZ(10, 0, 0);
            XYZ p1 = new XYZ(20, 0, 0);
            Line line = Line.CreateBound(p0, p1);

            XYZ p2 = new XYZ(0, 10, 0);

            IntersectionResult proj = line.Project(p2);
            double normPar = line.ComputeNormalizedParameter(proj.Parameter);

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                tx.Start("ТЕСТ");

                FamilyInstance wallvoid = inputData.Doc.GetElement(inputData.SelectedElemId) as FamilyInstance;
                VoidCache vCache = new VoidCache(wallvoid);
                vCache.HostCache = new WallCache(wallvoid.Host);
                vCache.GetAttachedElemsForWallVoid(610 / 304.8, 460 / 304.8);
                vCache.GetSolidAroundVoid(610/304.8, 460 / 304.8);

                tx.Commit();
            }


                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    tx.Start("ТЕСТ");
                    foreach (ElementId id in inputData.SelectedElemIds)
                    {
                        Element elem = inputData.Doc.GetElement(id);
                        Options opt = new Options();
                        opt.IncludeNonVisibleObjects = true;

                        List<GeometryObject> geometry = elem.get_Geometry(opt).ToList();
                        List<GeometryObject> geomInst = (geometry.Find(geom => geom is GeometryInstance) as GeometryInstance).GetInstanceGeometry().ToList();
                        List<Line> lines = (from geom in geomInst
                                            where geom is Line
                                            select geom as Line).ToList();


                        foreach (Line line in lines)
                        {
                            Plane plane1 = Plane.CreateByNormalAndOrigin(line.Direction, line.Origin);
                            Plane plane2 = Plane.CreateByThreePoints(line.GetEndPoint(0), line.GetEndPoint(1), line.Origin + plane1.XVec * 10);
                            SketchPlane sketchPlane = SketchPlane.Create(inputData.Doc, plane2);
                            inputData.Doc.Create.NewModelCurve(line, sketchPlane);
                        }

                        List<Solid> solids = (from geom in geomInst
                                              where geom is Solid
                                              select geom as Solid).ToList();

                        BoundingBoxXYZ bbox = (elem as FamilyInstance).get_BoundingBox(inputData.View);
                        Line line = Line.CreateBound(bbox.Min, bbox.Max);
                        Plane plane1 = Plane.CreateByNormalAndOrigin(line.Direction, line.Origin);
                        Plane plane2 = Plane.CreateByThreePoints(line.GetEndPoint(0), line.GetEndPoint(1), line.Origin + plane1.XVec * 10);
                        SketchPlane sketchPlane = SketchPlane.Create(inputData.Doc, plane2);
                        inputData.Doc.Create.NewModelCurve(line, sketchPlane);


                    }
                    tx.Commit();

                }



                return Result.Succeeded;
        }
    }*/


    [Transaction(TransactionMode.Manual)]
    public class TestBlock : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            /*ElementId rightTagTypeId = (from sym in new FilteredElementCollector(inputData.Doc).OfClass(typeof(FamilySymbol)).OfCategory(BuiltInCategory.OST_MultiCategoryTags).Cast<FamilySymbol>()
                                        where sym.FamilyName == "040_Общ_Марка_Без поворота (ВсеКатегории)" && sym.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString() == "С линией"
                                        select sym.Id).FirstOrDefault();

            if (rightTagTypeId != null) 
            {

                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    tx.Start("Корректировка выносок");

                    foreach (ElementId id in inputData.SelectedElemIds)
                    {
                        Element elem = inputData.Doc.GetElement(id);
                        if (elem is View)
                        {
                            View view = elem as View;
                            List<IndependentTag> wrongTags = (from tag in new FilteredElementCollector(inputData.Doc, view.Id).OfClass(typeof(IndependentTag)).Cast<IndependentTag>()
                                                              where tag.get_Parameter(BuiltInParameter.ELEM_FAMILY_PARAM).AsValueString().Contains("040_Общ_Имя типа")
                                                              select tag).ToList();
                            foreach (IndependentTag tag in wrongTags) tag.ChangeTypeId(rightTagTypeId);
                        }
                    }

                    tx.Commit();

                }
            }*/

            Element elem = inputData.Doc.GetElement(inputData.SelectedElemId);
            if (elem is RebarContainer)
            {
                RebarContainer container = elem as RebarContainer;

                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    tx.Start("test");

                    container.PresentItemsAsSubelements = false;

                    tx.Commit();
                }

            }


            return Result.Succeeded;
        }
    }


    //Эталон
    /*
    [Transaction(TransactionMode.Manual)]
        public class TestBlock : IExternalCommand
        {
            public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
            {
                InputData inputData = new InputData(commandData);

                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    tx.Start("Эталон");

                    foreach (ElementId id in inputData.SelectedElemIds)
                    {
                        Element elem = inputData.Doc.GetElement(id);
                        if (elem is FamilyInstance)
                        {
                            FamilyInstance inst = elem as FamilyInstance;
                            List<FamilyInstance> members = (from subId in ExtractingTools.ExtractFamilyInstanceSubComponents(inputData.Doc, inst)
                                                            select inputData.Doc.GetElement(subId) as FamilyInstance).ToList();
                            foreach (FamilyInstance member in members) 
                            {
                                if (member.GetParameters(pp_StandartItem).Count > 0) member.GetParameters(pp_StandartItem).First().Set(1);
                            }
                        }
                    }

                    tx.Commit();
                }
                return Result.Succeeded;
            }
        }
     */


    //Сброс перемычек
    /*
    [Transaction(TransactionMode.Manual)]
    public class TestBlock : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            FilteredElementCollector collector = new FilteredElementCollector(inputData.Doc).WherePasses(VoidFilters.Union);
            Family lintelFamily = inputData.Doc.GetElement(new ElementId(ModelSettings.Default.lintelFamily_IntId)) as Family;
            ElementId defaultLintelTypeId = (from id in lintelFamily.GetFamilySymbolIds()
                                             where (inputData.Doc.GetElement(id) as FamilySymbol).get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString() == "! Нет перемычки !"
                                             select id).FirstOrDefault();
            

            
            if (defaultLintelTypeId != null)
            {
                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    tx.Start("Сброс перемычек для ВСЕХ отверстий и проёмов");

                    foreach (Element elem in collector)
                    {
                        FamilyInstance inst = elem as FamilyInstance;
                        if (inst.Host is Wall)
                        {
                            if (inst.GetParameters("Тип перемычки").Count > 0)
                                inst.GetParameters("Тип перемычки").First().Set(defaultLintelTypeId);

                            if (inst.GetParameters("Перемычка").Count > 0)
                                inst.GetParameters("Перемычка").First().Set(0);
                        }
                    }

                    tx.Commit();
                }
                return Result.Succeeded;
            }

            else
            {
                message = "Не найден тип перемычки '! Нет перемычки !'";
                return Result.Failed;
            
        }
    }
    }*/

    //Очистка модели от ГЗД
    /*[Transaction(TransactionMode.Manual)]
    public class TestBlock : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            List<ElementId> ids = (from elem in new FilteredElementCollector(inputData.Doc).OfClass(typeof(Group))
                                   where (elem as Group).Name.Contains("ГЗД-")
                                   select elem.Id).ToList();
            ids.AddRange((from elem in new FilteredElementCollector(inputData.Doc).OfClass(typeof(GroupType))
                          where (elem as GroupType).Name.Contains("ГЗД-")
                          select elem.Id).ToList());

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                tx.Start("Тест");

                inputData.Doc.Delete(ids);

                tx.Commit();
            }
            return Result.Succeeded;
        }
    }*/


    //Разборка сборок

    /*[Transaction(TransactionMode.Manual)]
    public class TestBlock : IExternalCommand
    {
        private Document doc;
        private List<Element> failedElems;

        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            ElementFilter filter = new ElementClassFilter(typeof(AssemblyInstance));

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureHandlingOptions);

                tx.Start("Разборка сборок");
                foreach (ElementId id in inputData.SelectedElemIds)
                {
                    Element elem = inputData.Doc.GetElement(id);
                    if (elem is AssemblyType)
                    {
                        AssemblyType at = elem as AssemblyType;
                        foreach (ElementId id2 in at.GetDependentElements(filter))
                        {
                            AssemblyInstance ai = inputData.Doc.GetElement(id2) as AssemblyInstance;
                            ai.Disassemble();
                        }
                    }
                }
                tx.Commit();
            }
            return Result.Succeeded;
        }
    }*/

    //Сброс зависимостей для арматурных стержней

    /*[Transaction(TransactionMode.Manual)]
    public class TestBlock : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            FilteredElementCollector collector = new FilteredElementCollector(inputData.Doc, inputData.View.Id).OfClass(typeof(Rebar));

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureHandlingOptions);

                tx.Start("Сброс зависимостей");

                foreach (Element elem in collector)
                {
                    Rebar rebar = elem as Rebar;
                    RebarConstraintsManager conMan = rebar.GetRebarConstraintsManager();
                    foreach (RebarConstrainedHandle hand in conMan.GetAllConstrainedHandles())
                        conMan.RemovePreferredConstraintFromHandle(hand);
                }
                
                tx.Commit();
            }
            return Result.Succeeded;
        }
    }*/

    /*[Transaction(TransactionMode.Manual)]
    public class TestBlock : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            Document doc = commandData.Application.ActiveUIDocument.Document;
            IList<Schema> schemas = Schema.ListSchemas();
            //List<string> names = (from schema in schemas select schema.SchemaName).ToList();
            //List<string> vendors = (from schema in schemas select schema.VendorId).ToList();
            //List<string> docs = (from schema in schemas select schema.Documentation).ToList();
            //List<IList<Field>> fields = (from schema in schemas where schema.ReadAccessGranted() select schema.ListFields()).ToList();
            //List<bool> readGranted = (from schema in schemas select schema.ReadAccessGranted()).ToList();
            //List<bool> writeGranted = (from schema in schemas select schema.WriteAccessGranted()).ToList();

            using (Transaction tx = new Transaction(doc))
            {
                tx.Start("Очистка неизвестных схем");
                foreach (Schema schema in schemas) 
                    if (string.IsNullOrEmpty(schema.VendorId) && schema.WriteAccessGranted() == true)
                    {
                        doc.EraseSchemaAndAllEntities(schema);
                        
                    }
                        
                tx.Commit();
            }

            return Result.Succeeded;
        }
    }*/

    /*[Transaction(TransactionMode.Manual)]
    public class TestBlock : IExternalCommand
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
  
                    tx.Commit();
                }
            }

            return Result.Succeeded;
        }
    }*/






    // Удаление лишних параметров-элементов, типов арматурных стержней, замена дублирующихся форм на активном виде

    /*[Transaction(TransactionMode.Manual)]
    public class TestBlock : IExternalCommand
    {
        private Document doc;
        private List<Element> failedElems;

        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            doc = inputData.Doc;
            failedElems = new List<Element>();

            //DeleteUnusedBarTypes();
            //ReplacingDuplicateRebarShapes(inputData.View);
            DeleteForeignSPEs();

            foreach (Element elem in failedElems) elements.Insert(elem);
            if (elements.Size > 0)
            {
                message = "Не удалось удалить следующие элементы. Неизвестная ошибка.";
                return Result.Failed;
            }

            return Result.Succeeded;
        }

        private void DeleteUnusedBarTypes()
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(RebarBarType));
            List<ElementId> idsToDelete = new List<ElementId>();
            foreach (Element elem in collector)
            {
                RebarBarType barType = elem as RebarBarType;
                List<ElementId> rebarIds = barType.GetDependentElements(RebarFilters.RebarsExtended).ToList();
                if (rebarIds.Count == 0) idsToDelete.Add(barType.Id);
            }
            if (idsToDelete.Count > 0)
            {
                List<Element> elems = ConformToDelete(idsToDelete, "неиспользуемых типов арматурных стержней");
                if (elems.Count > 0) failedElems.AddRange(elems);
            }
        }

        private void DeleteForeignSPEs()
        {
            //Поиск GUID'ов общих параметрах в загруженных в текущий документ семействах
            Dictionary<string, List<string>> famSPGuidStrs = new Dictionary<string, List<string>>();
            FilteredElementCollector collector1 = new FilteredElementCollector(doc).OfClass(typeof(Family));
            foreach (Element elem1 in collector1)
            {
                Family fam = elem1 as Family;
                if (fam != null && fam.IsEditable && !famSPGuidStrs.Keys.Contains(fam.Name))
                {
                    List<string> spGuids = (from elem2 in new FilteredElementCollector(doc.EditFamily(fam)).OfClass(typeof(SharedParameterElement))
                                            select (elem2 as SharedParameterElement).GuidValue.ToString()).ToList();
                    famSPGuidStrs.Add(fam.Name, spGuids);
                }
            }

            //Поиск семейств, в которые загружены инородные общие параметры текущего документа
            Dictionary<string, List<string>> docSPInFams = new Dictionary<string, List<string>>();
            FilteredElementCollector collector2 = new FilteredElementCollector(doc).OfClass(typeof(SharedParameterElement));
            List<ElementId> idsToDelete = new List<ElementId>();

            foreach (Element elem in collector2)
            {
                SharedParameterElement spe = elem as SharedParameterElement;
                if (!spe.Name.Contains("1П"))
                {
                    KeyValuePair<string, List<string>> entry1 = new KeyValuePair<string, List<string>>(spe.Name, new List<string>());
                    foreach (KeyValuePair<string, List<string>> entry2 in famSPGuidStrs)
                        if (entry2.Value.Contains(spe.GuidValue.ToString())) entry1.Value.Add(entry2.Key);
                    if (entry1.Value.Count > 0) docSPInFams.Add(entry1.Key, entry1.Value);
                    else idsToDelete.Add(spe.Id);
                }
            }


            if (idsToDelete.Count > 0)
            {
                List<Element> elems = ConformToDelete(idsToDelete, "инородных параметров-элементов");
                if (elems.Count > 0) failedElems.AddRange(elems);
            }
        }

        private void ReplacingDuplicateRebarShapes(View view)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc, view.Id).OfClass(typeof(Rebar));
            Dictionary<string, ElementId> originalShapesDict = new Dictionary<string, ElementId>();
            List<Rebar> rebarsWithDuplicateShape = new List<Rebar>();
            foreach(Element elem in collector)
            {
                Rebar rebar = elem as Rebar;
                RebarShape shape = doc.GetElement(rebar.GetShapeId()) as RebarShape;
                if (shape.Name.Split(' ').Count() == 2) rebarsWithDuplicateShape.Add(rebar);
                else if(!originalShapesDict.ContainsKey(shape.Name)) originalShapesDict.Add(shape.Name, shape.Id);                   
            }
            if (rebarsWithDuplicateShape.Count > 0)
            {
                TaskDialogResult tdResult = TaskDialog.Show("Очистка", "Будет произведена замена формы арматурного стержня для " + rebarsWithDuplicateShape.Count + " стержней на активном виде. Продолжить?", TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No);
                if (tdResult == TaskDialogResult.Yes)
                {
                    using (Transaction tx = new Transaction(doc))
                    {
                        tx.Start("Замена дублирующихся форм арматурных стернжей");
                        foreach (Rebar rebar in rebarsWithDuplicateShape)
                        {
                            RebarShape shape = doc.GetElement(rebar.GetShapeId()) as RebarShape;
                            string key = shape.Name.Split(' ').First();
                            if (originalShapesDict.ContainsKey(key)) rebar.GetShapeDrivenAccessor().SetRebarShapeId(originalShapesDict[key]);
                        }
                        tx.Commit();
                    }
                }    
            }
        }

        private List<Element> ConformToDelete(List<ElementId> idsToDelete, string description)
        {
            int N = idsToDelete.Count;
            List<Element> failedElems = new List<Element>();

            TaskDialogResult tdResult = TaskDialog.Show("Очистка", "Будет удалено " + N + " " + description + ". Продолжить?", TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No);
            if (tdResult == TaskDialogResult.Yes)
            {


                using (Transaction tx = new Transaction(doc))
                {
                    tx.Start("Очистка " + description);
                    foreach (ElementId id in idsToDelete)
                    {
                        try { doc.Delete(id); }
                        catch { failedElems.Add(doc.GetElement(id)); }
                    }
                    tx.Commit();
                }
            }
            return failedElems;
        }
    }*/



    // ЭТОТ КОД РАБОТАЕТ (Отображение/скрытие категории аннотаций 'Разрезы')

    /*[Transaction(TransactionMode.Manual)]
    public class TestBlock : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            Category viewSectionCat = Category.GetCategory(inputData.Doc, BuiltInCategory.OST_Sections);
            bool hideCat = !inputData.View.GetCategoryHidden(viewSectionCat.Id);

            using(Transaction tx = new Transaction(inputData.Doc))
            {
                tx.Start("Отображение/скрытие категории аннотаций 'Разрезы'");
                if (inputData.View.CanCategoryBeHidden(viewSectionCat.Id)) inputData.View.SetCategoryHidden(viewSectionCat.Id, hideCat);
                else
                {
                    Element elem = inputData.Doc.GetElement(inputData.View.ViewTemplateId);
                    View template = elem as View;
                    template.SetCategoryHidden(viewSectionCat.Id, hideCat);
                }
                tx.Commit();
            }
            return Result.Succeeded;
        }
    }*/

    //Получение ссылки из КЖИ - ТЕСТ

    /*[Transaction(TransactionMode.Manual)]
    public class TestBlock : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (string.IsNullOrEmpty(Default.TransferFile_Path))
            {
                message = "Не задан файл-источник КЖИ. Команда отменена.";
                return Result.Failed;
            }
            Document sourceDoc = inputData.UIApp.Application.OpenDocumentFile(Default.TransferFile_Path);
            string sourceDocProjectNumber = (from elem in new FilteredElementCollector(inputData.Doc).OfClass(typeof(ProjectInfo))
                                             select (elem as ProjectInfo).Number).FirstOrDefault();
            if (sourceDocProjectNumber == null)
            {
                message = "В сведениях о проекте файла КЖИ не задан номер проекта. Команда отменена.";
                return Result.Failed;
            }

            List<ViewSheet> sheets = (from elem in new FilteredElementCollector(sourceDoc).OfClass(typeof(ViewSheet))
                                        where (elem as ViewSheet).get_Parameter(Guid.Parse(p_TitleBlock_SheetSet)).AsString() == Default.sheetSetCurrent_Mark
                                        select elem as ViewSheet).ToList();
            if (sheets.Count == 0)
            {
                message = "Чертежи (листы) заданной марки комплекта чертежей в файле КЖИ не найдены. Команда отменена.";
                return Result.Failed;
            }

            FilteredElementCollector collector = new FilteredElementCollector(inputData.Doc, inputData.View.Id).OfClass(typeof(RebarContainer));
            using (Transaction tx = new Transaction(inputData.Doc))
            {
                tx.Start("Получение ссылки из КЖИ");

                FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureHandlingOptions);

                foreach (Element elem in collector)
                {
                    RebarContainer container = elem as RebarContainer;
                    Element host = inputData.Doc.GetElement(container.GetHostId());
                    string hostMark = host.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).AsString();
                    if (hostMark.Split('.').Count() == 3) hostMark = hostMark.Split('.').First() + '.' + hostMark.Split('.').Last();
                    container.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set(hostMark);
                    string sheetReference = (from sheet in sheets
                                                where sheet.Name.Contains(hostMark)
                                                select sourceDocProjectNumber + '-' + Default.sheetSetCurrent_Mark + '-' + sheet.SheetNumber.Split('-').Last()).FirstOrDefault();
                    if (sheetReference != null && container.GetParameters(pp_Container_SheetReference).Count > 0)
                        container.GetParameters(pp_Container_SheetReference).First().Set(sheetReference);
                }

                tx.Commit();
                }

            return Result.Succeeded;
        }
    }*/




    // ЭТОТ КОД РАБОТАЕТ (Нанесение выносок для арматурных стержней)

    /*[Transaction(TransactionMode.Manual)]
    public class TestBlock : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.SelectedElemId != null)
            {
                Element elem = inputData.Doc.GetElement(inputData.SelectedElemId);
                if (elem is Rebar)
                {
                    RebarCache rc = new RebarCache(inputData.Doc, elem as Rebar);
                    ViewCache vc = new ViewCache(inputData.View);
                    using (Transaction tx = new Transaction(inputData.Doc))
                    {
                        tx.Start("Нанесение выносок для арматурных стержней");
                        DrawingDesign.ReinforcePresintationDesigner.CreateRebarTags(rc, vc);
                        tx.Commit();
                    }
                }
            }
            return Result.Succeeded;
        }
    }*/



    // ЭТОТ КОД РАБОТАЕТ (Выделение дверных проемов по названию типа хоста (стены))

    /*[Transaction(TransactionMode.Manual)]
    public class TestBlock : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            ElementFilter filter = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_Doors));
            FilteredElementCollector col = new FilteredElementCollector(inputData.Doc).WherePasses(filter);
            List<ElementId> gazoDoorIds = (from elem in col
                                           where (elem as FamilyInstance).Host != null
                                           && (elem as FamilyInstance).Host.Name.Contains("Керамзитобетон")
                                           select elem.Id).ToList();

            inputData.UISel.SetElementIds(gazoDoorIds);
            return Result.Succeeded;
        }
    }*/

    // ЭТОТ КОД РАБОТАЕТ (Восстановление армирования из резервной копии)

    /*[Transaction(TransactionMode.Manual)]
    public class TestBlock : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            Document targetDoc = inputData.Doc;
            Document sourceDoc;
            foreach (Document doc in inputData.App.Application.Documents)
                if (doc.Title.Contains("30Nov2022_164553"))
                {
                    sourceDoc = doc;
                    Transform transform = Transform.CreateTranslation(new XYZ());
                    CopyPasteOptions cpo = new CopyPasteOptions();
                    List<ElementId> sourceElemIds = inputData.SelectedElemIds;

                    using (Transaction tx = new Transaction(targetDoc))
                    {
                        tx.Start("Копирование армирования из проекта в проект");
                        List<ElementId> newElemIds = ElementTransformUtils.CopyElements(sourceDoc, sourceElemIds, targetDoc, transform, cpo).ToList();
                        for (int i = 0; i < newElemIds.Count; i++)
                        {
                            Element newHost = targetDoc.GetElement(newElemIds[i]);
                            List<ElementId> sourceReinforcementIds = newHost.GetDependentElements(new ElementCategoryFilter(BuiltInCategory.OST_Rebar)).ToList();
                            Element targetHost = targetDoc.GetElement(sourceElemIds[i]);
                            foreach (ElementId reinfId in sourceReinforcementIds)
                            {
                                Element reinf = targetDoc.GetElement(reinfId);
                                if (reinf is RebarContainer) (reinf as RebarContainer).SetHostId(targetDoc, sourceElemIds[i]);
                                if (reinf is Rebar) (reinf as Rebar).SetHostId(targetDoc, sourceElemIds[i]);

                                //Стадии
                                ElementId phaseId = targetHost.get_Parameter(BuiltInParameter.PHASE_CREATED).AsElementId();
                                reinf.get_Parameter(BuiltInParameter.PHASE_CREATED).Set(phaseId);
                            }
                            targetDoc.Delete(newElemIds[i]);
                        }
                        tx.Commit();
                    }
                    break;
                }

            return Result.Succeeded;
        }
    }*/


    // ЭТОТ КОД РАБОТАЕТ (Фокусировка на текущей стадии)

    /*    [Transaction(TransactionMode.Manual)]
    public class FocusOnCurrentPhase : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            using (Transaction tx = new Transaction(inputData.Doc))
            {
                tx.Start("Фокусировка активного вида на текущей стадии");
                UIFocusTools.GoToCurrentPhase(inputData.View);
                tx.Commit();
            }

            return Result.Succeeded;
        }
    }*/
}
