using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI.Selection;
using RevitOSA.FunctionalBase.Tools;
using RevitOSA.Executing.Common;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using Autodesk.Revit.DB.Architecture;

namespace RevitOSA.Executing.SelectionTools
{
    #region SelectionFilters

    internal class FamilyInstanceSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            return FamilyInstanceFilters.All.PassesFilter(elem);
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
    internal class DoorsOrWindowsSelectionFilter : ISelectionFilter

    {
        public bool AllowElement(Element elem)
        {
            return VoidFilters.Union.PassesFilter(elem);
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
    internal class ColumnOrWallSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            ElementFilter filter = new LogicalOrFilter(StructureElementFilters.Columns, StructureElementFilters.Walls);
            return filter.PassesFilter(elem);
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
    internal class FloorSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            return StructureElementFilters.Floors.PassesFilter(elem);
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
    internal class WallSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            return StructureElementFilters.Walls.PassesFilter(elem);
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
    internal class RebarSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            return elem is Rebar;
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
    internal class RebarOrContainerSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            bool condition1 = elem is Rebar;
            bool condition2 = elem is RebarInSystem;
            bool condition3 = elem is RebarContainer;
            return condition1 || condition2 || condition3;
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
    internal class RebarContainerSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            if (elem is RebarContainer) return true;
            else return false;
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
    internal class HostSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            ElementFilter filter = new LogicalOrFilter(StructureElementFilters.Union, new ElementClassFilter(typeof(DirectShape)));
            return filter.PassesFilter(elem);
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
    internal class HostReinforcedSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            bool condition = RebarHostTools.IsHostIsReinforced(elem);
            return condition;
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
    internal class HostNonReinforcedSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            ElementFilter filter = StructureElementFilters.Union;
            bool condition1 = filter.PassesFilter(elem);
            bool condition2 = !RebarHostTools.IsHostIsReinforced(elem);
            return condition1 && condition2;
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
    internal class HRCCombinedSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            bool condition1 = RebarHostTools.IsHostIsReinforcedWithOneRCOnly(elem);
            bool condition2 = elem is RebarContainer;
            return condition1 || condition2;
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
    internal class HAIRCombinedSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            bool condition1 = RebarHostTools.IsHostIsReinforced(elem);
            bool condition2 = (elem is AssemblyInstance) && AssemblyTools.IsAIConsistOfRebarOnly(elem as AssemblyInstance);
            bool condition3 = elem is Rebar;
            return condition1 || condition2 || condition3;
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
    internal class StructureElementSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            bool condition = StructureElementFilters.Union.PassesFilter(elem);
            return condition;
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }

    #endregion SelectionFilters

    internal static class SetElemIds
    {
        internal static void ColumnsOrWallsFromSelection(InputData inputData)
        {
            List<Element> concrete = new ExtractingTools.ConcreteExtractor(inputData.Doc, inputData.SelectedElemIds).ToElements();
            ElementFilter columnWallFilter = new LogicalOrFilter(StructureElementFilters.Columns, StructureElementFilters.Walls);
            inputData.SelectedElemIds = (from elem in concrete where columnWallFilter.PassesFilter(elem) select elem.Id).ToList();
        }
        internal static void RebarsOrContainersFromSelection(InputData inputData)
        {
            inputData.SelectedElemIds = (from id in inputData.SelectedElemIds
                                         where inputData.Doc.GetElement(id) is RebarContainer
                                         || inputData.Doc.GetElement(id) is Rebar
                                         || inputData.Doc.GetElement(id) is RebarInSystem
                                         select id).ToList();
        }
        internal static void HostsFromSelection(InputData inputData)
        {
            List<Element> concrete = new ExtractingTools.ConcreteExtractor(inputData.Doc, inputData.SelectedElemIds).ToElements();
            inputData.SelectedElemIds = (from id in inputData.SelectedElemIds
                                         where StructureElementFilters.Union.PassesFilter(inputData.Doc.GetElement(id))
                                         select id).ToList();
        }
        internal static void HostsReinforcedFromSelection(InputData inputData)
        {
            inputData.SelectedElemIds = (from id in inputData.SelectedElemIds
                                         where RebarHostTools.IsHostIsReinforced(inputData.Doc.GetElement(id)) 
                                         select id).ToList();
        }
        internal static void HRCFromSelection(InputData inputData)
        {
            List<Element> concrete = new ExtractingTools.ConcreteExtractor(inputData.Doc, inputData.SelectedElemIds).ToElements();
            List<ElementId> containerIds = (from id in inputData.SelectedElemIds
                                            where inputData.Doc.GetElement(id) is RebarContainer
                                            select id).ToList();
            inputData.SelectedElemIds = (from elem in concrete 
                                         where RebarHostTools.IsHostIsReinforcedWithOneRCAndDetails(elem)
                                         select elem.Id).ToList();
            if (containerIds.Count > 0) inputData.SelectedElemIds.AddRange(containerIds);
        }
        internal static void StructureElementsFromSelection(InputData inputData) 
        {
            inputData.SelectedElemIds = (from id in inputData.SelectedElemIds
                                         where StructureElementFilters.Union.PassesFilter(inputData.Doc.GetElement(id))
                                         select id).ToList();
        }

        internal static void AllByUser(InputData inputData)
        {
            List<Reference> elemRefs = inputData.UISel.PickObjects(ObjectType.Element,
                "Выберите элементы").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference elemRef in elemRefs) inputData.SelectedElemIds.Add(elemRef.ElementId);
        }
        internal static void ColumnsOrWallsByUser(InputData inputData)
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new ColumnOrWallSelectionFilter(),
                "Выберите один или несколько колонн или стен").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
        internal static void HostByUser(InputData inputData)
        {
            Reference hostRef = inputData.UISel.PickObject(ObjectType.Element, new HostSelectionFilter(), "Выберите один хост для арматурного контейнера");
            inputData.SelectedElemId = hostRef.ElementId;
        }
        internal static void HostsByUser(InputData inputData)
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new HostSelectionFilter(),
                "Выберите один или несколько хостов").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
        internal static void HostsReinforcedByUser(InputData inputData)
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new HostReinforcedSelectionFilter(),
                "Выберите один или несколько хостов с размещенной внутри хоста арматурой категорий 'Несущая арматура' и(или) 'Армирование по площади'").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
        internal static void HRCByUser(InputData inputData)
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new HRCCombinedSelectionFilter(),
                "Выберите один или несколько: хостов, арматурных контейнеров").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
        internal static void HAIRByUser(InputData inputData)
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new HAIRCombinedSelectionFilter(), 
                "Выберите один или несколько: хостов, отдельных стержней или сборок из арматурных стержней").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
        internal static void RebarsOrContainersByUser(InputData inputData)
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new RebarOrContainerSelectionFilter(), "Выберите один или несколько арматурных стержней или контейнеров").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
        internal static void RebarContainerByUser(InputData inputData)
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new RebarContainerSelectionFilter(), "Выберите один или несколько арматурных контейнеров").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
        internal static void RebarsOrContainersThenHostByUser(InputData inputData)
        {
            List<Reference> containerRefs = inputData.UISel.PickObjects(ObjectType.Element, new RebarOrContainerSelectionFilter(), "Выберите один или несколько арматурных контейнеров или арматурных стержней").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference containerRef in containerRefs) inputData.SelectedElemIds.Add(containerRef.ElementId);
            Reference hostRef = inputData.UISel.PickObject(ObjectType.Element, new HostSelectionFilter(), "Выберите один хост для арматурного контейнера");
            inputData.SelectedElemId = hostRef.ElementId;
        }
        internal static void RebarContainerThenHostsByUser(InputData inputData)
        {
            List<Reference> containerRefs = inputData.UISel.PickObjects(ObjectType.Element, new RebarContainerSelectionFilter(), "Выберите один или несколько арматурных контейнеров").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference containerRef in containerRefs) inputData.SelectedElemIds.Add(containerRef.ElementId);
            Reference hostRef = inputData.UISel.PickObject(ObjectType.Element, new HostSelectionFilter(), "Выберите один хост для арматурного контейнера");
            inputData.SelectedElemId = hostRef.ElementId;
        }
        internal static void StructureElementsByUsers(InputData inputData) 
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new StructureElementSelectionFilter(), "Выберите один или несколько элементов-конструкций").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
    }

    internal static class SetElems
    {
        internal static void FamilyInstancesFromSelection(InputData inputData, out List<Element> sourceElems)
        {
            List<Element> elems = (from id in inputData.SelectedElemIds select inputData.Doc.GetElement(id)).ToList();
            sourceElems = elems.FindAll(elem => FamilyInstanceFilters.All.PassesFilter(elem));
        }
        internal static void FamilyInstancesFromFamilySymbolSelection(InputData inputData, out List<Element> sourceElems)
        {
            List<Element> elems = (from id in inputData.SelectedElemIds select inputData.Doc.GetElement(id)).ToList();
            List<FamilySymbol> syms = elems.FindAll(elem => (elem is FamilySymbol)).Cast<FamilySymbol>().ToList();
            sourceElems = new List<Element>();
            foreach (FamilySymbol sym in syms)
            {
                ElementFilter filter = new FamilyInstanceFilter(inputData.Doc, sym.Id);
                sourceElems.Add(new FilteredElementCollector(inputData.Doc).WherePasses(filter).FirstElement());
            }
        }

        internal static void DoorsOrWindowsFromSelection(InputData inputData, out List<Element> sourceElems)
        {
            List<Element> elems = (from id in inputData.SelectedElemIds select inputData.Doc.GetElement(id)).ToList();
            sourceElems = elems.FindAll(elem => VoidFilters.Union.PassesFilter(elem));
        }
        internal static void ColumnsOrWallsFromSelection(InputData inputData, out List<Element> sourceElems)
        {
            List<Element> elems = (from id in inputData.SelectedElemIds select inputData.Doc.GetElement(id)).ToList();
            sourceElems = elems.FindAll(elem => new LogicalOrFilter(StructureElementFilters.Columns, StructureElementFilters.Walls).PassesFilter(elem));
        }
        internal static void HostReinforcedThenHostsNonReinforcedFromSelection(InputData inputData, out Element sourceElem, out List<Element> targetElems)
        {
            List<Element> concrete = new ExtractingTools.ConcreteExtractor(inputData.Doc, inputData.SelectedElemIds).ToElements();
            sourceElem = concrete.Find(elem => RebarHostTools.IsHostIsReinforced(elem));
            targetElems = concrete.FindAll(elem => !RebarHostTools.IsHostIsReinforced(elem));
        }
        internal static void HostReinforcedThenHostsFromSelection(InputData inputData, out Element sourceElem, out List<Element> targetElems)
        {
            List<Element> concrete = new ExtractingTools.ConcreteExtractor(inputData.Doc, inputData.SelectedElemIds).ToElements();
            sourceElem = concrete.Find(elem => RebarHostTools.IsHostIsReinforced(elem));
            int sourceElemIdInt = sourceElem.Id.IntegerValue;
            targetElems = concrete.FindAll(elem => elem.Id.IntegerValue != sourceElemIdInt);
        }
        internal static void HostsReinforcedThenHostNonReinforcedFromSelection(InputData inputData, out List<Element> sourceElems, out Element targetElem)
        {
            List<Element> concrete = new ExtractingTools.ConcreteExtractor(inputData.Doc, inputData.SelectedElemIds).ToElements();
            sourceElems = concrete.FindAll(elem => RebarHostTools.IsHostIsReinforced(elem));
            targetElem = concrete.Find(elem => !RebarHostTools.IsHostIsReinforced(elem));
        }
        internal static void HostReinforcedThenHostNonReinforcedFromSelection(InputData inputData, out Element sourceElem, out Element targetElem)
        {
            List<Element> concrete = new ExtractingTools.ConcreteExtractor(inputData.Doc, inputData.SelectedElemIds).ToElements();
            sourceElem = concrete.Find(elem => RebarHostTools.IsHostIsReinforced(elem));
            targetElem = concrete.Find(elem => !RebarHostTools.IsHostIsReinforced(elem));
        }
        internal static void RebarsFromSelection(InputData inputData, out List<Element> sourceElems)
        {
            List<Element> elems = (from id in inputData.SelectedElemIds select inputData.Doc.GetElement(id)).ToList();
            sourceElems = elems.FindAll(elem => RebarFilters.Rebars.PassesFilter(elem));
        }
        internal static void RoomsFromSelection(InputData inputData, out List<Element> sourceElems)
        {
            List<Element> elems = (from id in inputData.SelectedElemIds select inputData.Doc.GetElement(id)).ToList();
            sourceElems = elems.FindAll(elem => elem is Room);
        }

        internal static void AllByUser(InputData inputData, out List<Element> elems)
        {
            List<Reference> elemRefs = inputData.UISel.PickObjects(ObjectType.Element,
                "Выберите элементы").ToList();
            elems = new List<Element>();
            foreach (Reference elemRef in elemRefs) elems.Add(inputData.Doc.GetElement(elemRef));
        }
        internal static void ColumnsOrWallsByUser(InputData inputData, out List<Element> elems)
        {
            List<Reference> elemRefs = inputData.UISel.PickObjects(ObjectType.Element, new ColumnOrWallSelectionFilter(),
               "Выберите одну или несколько колонн или стен").ToList();
            elems = new List<Element>();
            foreach (Reference elemRef in elemRefs) elems.Add(inputData.Doc.GetElement(elemRef));
        }
        internal static void DoorsOrWindowsByUser(InputData inputData, out List<Element> sourceElems)
        {
            List<Reference> sourceElemRefs = inputData.UISel.PickObjects(ObjectType.Element, new DoorsOrWindowsSelectionFilter(),
                "Выберите один или несколько окон или дверей").ToList();
            sourceElems = new List<Element>();
            foreach (Reference targetElemRef in sourceElemRefs) sourceElems.Add(inputData.Doc.GetElement(targetElemRef));
        }
        internal static void FamilyInstancesByUser(InputData inputData, out List<Element> elems)
        {
            List<Reference> elemRefs = inputData.UISel.PickObjects(ObjectType.Element, new FamilyInstanceSelectionFilter(),
                "Выберите один или несколько экземпляров загружаемых семейств").ToList();
            elems = new List<Element>();
            foreach (Reference elemRef in elemRefs) elems.Add(inputData.Doc.GetElement(elemRef));
        }
        internal static void HostReinforcedThenHostsNonReinforcedByUser(InputData inputData, out Element sourceElem, out List<Element> targetElems)
        {
            Reference sourceElemRef = inputData.UISel.PickObject(ObjectType.Element, new HostReinforcedSelectionFilter(),
                "Выберите один хост с размещенной внутри хоста арматурой категорий 'Несущая арматура' и(или) 'Армирование по площади' ");
            sourceElem = inputData.Doc.GetElement(sourceElemRef);
            targetElems = new List<Element>();
            List<Reference> targetElemRefs = inputData.UISel.PickObjects(ObjectType.Element, new HostNonReinforcedSelectionFilter(),
                "Выберите один или несколько 'пустых' хостов без арматуры").ToList();
            foreach (Reference targetElemRef in targetElemRefs) targetElems.Add(inputData.Doc.GetElement(targetElemRef));
        }

        internal static void HostReinforcedThenHostsByUser(InputData inputData, out Element sourceElem, out List<Element> targetElems)
        {
            Reference sourceElemRef = inputData.UISel.PickObject(ObjectType.Element, new HostReinforcedSelectionFilter(),
                "Выберите один хост с размещенной внутри хоста арматурой категорий 'Несущая арматура' и(или) 'Армирование по площади' ");
            sourceElem = inputData.Doc.GetElement(sourceElemRef);
            targetElems = new List<Element>();
            List<Reference> targetElemRefs = inputData.UISel.PickObjects(ObjectType.Element, new HostSelectionFilter(),
                "Выберите один или несколько хостов").ToList();
            foreach (Reference targetElemRef in targetElemRefs) targetElems.Add(inputData.Doc.GetElement(targetElemRef));
        }
        internal static void HostsReinforcedThenHostNonReinforcedByUser(InputData inputData, out List<Element> sourceElems, out Element targetElem)
        {
            List<Reference> sourceElemRefs = inputData.UISel.PickObjects(ObjectType.Element, new HostReinforcedSelectionFilter(),
                "Выберите один или несколько 'пустых' хостов с размещенной внутри хоста арматурой категорий 'Несущая арматура' и(или) 'Армирование по площади' ").ToList();
            sourceElems = new List<Element>();
            foreach (Reference sourceElemRef in sourceElemRefs) sourceElems.Add(inputData.Doc.GetElement(sourceElemRef));
            Reference targetElemRef = inputData.UISel.PickObject(ObjectType.Element, new HostNonReinforcedSelectionFilter(),
                "Выберите один хост без арматуры");
            targetElem = inputData.Doc.GetElement(targetElemRef);
        }
        internal static void HostReinforcedThenHostNonReinforcedByUser(InputData inputData, out Element sourceElem, out Element targetElem)
        {
            Reference sourceElemRef = inputData.UISel.PickObject(ObjectType.Element, new HostReinforcedSelectionFilter(),
                "Выберите один хост с размещенной внутри хоста арматурой категорий 'Несущая арматура' и(или) 'Армирование по площади' ");
            sourceElem = inputData.Doc.GetElement(sourceElemRef);
            Reference targetElemRef = inputData.UISel.PickObject(ObjectType.Element, new HostNonReinforcedSelectionFilter(),
                "Выберите один хост без арматуры");
            targetElem = inputData.Doc.GetElement(targetElemRef);
        }
        internal static void RebarsByUser(InputData inputData, out List<Element> elems)
        {
            List<Reference> elemRefs = inputData.UISel.PickObjects(ObjectType.Element, new RebarSelectionFilter(),
                "Выберите отдельные арматурные стержни").ToList();
            elems = new List<Element>();
            foreach (Reference elemRef in elemRefs) elems.Add(inputData.Doc.GetElement(elemRef));
        }
        internal static void WallThenSlabByUser(InputData inputData, out Element wall, out Element floor)
        {
            Reference wallRef = inputData.UISel.PickObject(ObjectType.Element, new WallSelectionFilter(),
                "Выберите стену");
            wall = inputData.Doc.GetElement(wallRef);
            Reference floorRef = inputData.UISel.PickObject(ObjectType.Element, new FloorSelectionFilter(),
                "Выберите плиту");
            floor = inputData.Doc.GetElement(floorRef);
        }
    }

    [Transaction(TransactionMode.ReadOnly)]
    public class SelectMirroredWindows : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            List<ElementId> mirroredWindowIds = (from window in new FilteredElementCollector(inputData.Doc, inputData.View.Id).WherePasses(VoidFilters.Windows).Cast<FamilyInstance>()
                                                 where window.Mirrored == true
                                                 select window.Id).ToList();

            inputData.UISel.SetElementIds(mirroredWindowIds);
            
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.ReadOnly)]
    public class SelectMirroredDoors : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            List<ElementId> mirroredDoorIds = (from door in new FilteredElementCollector(inputData.Doc, inputData.View.Id).WherePasses(VoidFilters.Doors).Cast<FamilyInstance>()
                                                 where door.Mirrored == true
                                                 select door.Id).ToList();

            inputData.UISel.SetElementIds(mirroredDoorIds);

            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.ReadOnly)]
    public class SelectTagsForSelection : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            List<ElementId> tagIds = (from tag in new FilteredElementCollector(inputData.Doc, inputData.View.Id).OfClass(typeof(IndependentTag)).Cast<IndependentTag>()
                                    where inputData.SelectedElemIds.Intersect(tag.GetTaggedLocalElementIds()).Any()
                                    select tag.Id).ToList();
            inputData.SelectedElemIds.AddRange(tagIds);

            inputData.UISel.SetElementIds(inputData.SelectedElemIds);

            return Result.Succeeded;
        }
    }
}
