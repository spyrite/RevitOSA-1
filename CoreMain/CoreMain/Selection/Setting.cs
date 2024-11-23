using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI.Selection;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.CoreMain.Selection
{
    public static class SetElemIds
    {
        public static void ColumnsOrWallsFromSelection(InputData inputData)
        {
            List<Element> concrete = new ExtractingTools.ConcreteExtractor(inputData.Doc, inputData.SelectedElemIds).ToElements();
            ElementFilter columnWallFilter = new LogicalOrFilter(StructureElementFilters.Columns, StructureElementFilters.Walls);
            inputData.SelectedElemIds = (from elem in concrete where columnWallFilter.PassesFilter(elem) select elem.Id).ToList();
        }
        public static void RebarsOrContainersFromSelection(InputData inputData)
        {
            inputData.SelectedElemIds = (from id in inputData.SelectedElemIds
                                         where inputData.Doc.GetElement(id) is RebarContainer
                                         || inputData.Doc.GetElement(id) is Rebar
                                         || inputData.Doc.GetElement(id) is RebarInSystem
                                         select id).ToList();
        }
        public static void HostsFromSelection(InputData inputData)
        {
            List<Element> concrete = new ExtractingTools.ConcreteExtractor(inputData.Doc, inputData.SelectedElemIds).ToElements();
            inputData.SelectedElemIds = (from id in inputData.SelectedElemIds
                                         where StructureElementFilters.Union.PassesFilter(inputData.Doc.GetElement(id))
                                         select id).ToList();
        }
        public static void HostsReinforcedFromSelection(InputData inputData)
        {
            inputData.SelectedElemIds = (from id in inputData.SelectedElemIds
                                         where RebarHostTools.IsHostIsReinforced(inputData.Doc.GetElement(id))
                                         select id).ToList();
        }
        public static void HRCFromSelection(InputData inputData)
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
        public static void StructureElementsFromSelection(InputData inputData)
        {
            inputData.SelectedElemIds = (from id in inputData.SelectedElemIds
                                         where StructureElementFilters.Union.PassesFilter(inputData.Doc.GetElement(id))
                                         select id).ToList();
        }

        public static void AllByUser(InputData inputData)
        {
            List<Reference> elemRefs = inputData.UISel.PickObjects(ObjectType.Element,
                "Выберите элементы").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference elemRef in elemRefs) inputData.SelectedElemIds.Add(elemRef.ElementId);
        }
        public static void ColumnsOrWallsByUser(InputData inputData)
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new ColumnOrWallSelectionFilter(),
                "Выберите один или несколько колонн или стен").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
        public static void HostByUser(InputData inputData)
        {
            Reference hostRef = inputData.UISel.PickObject(ObjectType.Element, new HostSelectionFilter(), "Выберите один хост для размещения в нём арматуры");
            inputData.SelectedElemId = hostRef.ElementId;
        }
        public static void HostsByUser(InputData inputData)
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new HostSelectionFilter(),
                "Выберите один или несколько хостов").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
        public static void HostsReinforcedByUser(InputData inputData)
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new HostReinforcedSelectionFilter(),
                "Выберите один или несколько хостов с размещенной внутри хоста арматурой категорий 'Несущая арматура' и(или) 'Армирование по площади'").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
        public static void HRCByUser(InputData inputData)
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new HRCCombinedSelectionFilter(),
                "Выберите один или несколько: хостов, арматурных контейнеров").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
        public static void HAIRByUser(InputData inputData)
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new HAIRCombinedSelectionFilter(),
                "Выберите один или несколько: хостов, отдельных стержней или сборок из арматурных стержней").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
        public static void RebarsOrContainersByUser(InputData inputData)
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new RebarOrContainerSelectionFilter(), "Выберите один или несколько арматурных стержней или контейнеров").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
        public static void RebarContainerByUser(InputData inputData)
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new RebarContainerSelectionFilter(), "Выберите один или несколько арматурных контейнеров").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
        public static void RebarsOrContainersThenHostByUser(InputData inputData)
        {
            List<Reference> containerRefs = inputData.UISel.PickObjects(ObjectType.Element, new RebarOrContainerSelectionFilter(), "Выберите один или несколько арматурных контейнеров или арматурных стержней").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference containerRef in containerRefs) inputData.SelectedElemIds.Add(containerRef.ElementId);
            Reference hostRef = inputData.UISel.PickObject(ObjectType.Element, new HostSelectionFilter(), "Выберите один хост для арматурного контейнера");
            inputData.SelectedElemId = hostRef.ElementId;
        }
        public static void RebarContainerThenHostsByUser(InputData inputData)
        {
            List<Reference> containerRefs = inputData.UISel.PickObjects(ObjectType.Element, new RebarContainerSelectionFilter(), "Выберите один или несколько арматурных контейнеров").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference containerRef in containerRefs) inputData.SelectedElemIds.Add(containerRef.ElementId);
            Reference hostRef = inputData.UISel.PickObject(ObjectType.Element, new HostSelectionFilter(), "Выберите один хост для арматурного контейнера");
            inputData.SelectedElemId = hostRef.ElementId;
        }
        public static void StructureElementsByUsers(InputData inputData)
        {
            List<Reference> inputRefs = inputData.UISel.PickObjects(ObjectType.Element, new StructureElementSelectionFilter(), "Выберите один или несколько элементов-конструкций").ToList();
            inputData.SelectedElemIds = new List<ElementId>();
            foreach (Reference inputRef in inputRefs) inputData.SelectedElemIds.Add(inputRef.ElementId);
        }
    }
    public static class SetElems
    {
        public static void FamilyInstancesFromSelection(InputData inputData, out List<Element> sourceElems)
        {
            List<Element> elems = (from id in inputData.SelectedElemIds select inputData.Doc.GetElement(id)).ToList();
            sourceElems = elems.FindAll(elem => FamilyInstanceFilters.All.PassesFilter(elem));
        }
        public static void FamilyInstancesFromFamilySymbolSelection(InputData inputData, out List<Element> sourceElems)
        {
            List<Element> elems = (from id in inputData.SelectedElemIds select inputData.Doc.GetElement(id)).ToList();
            List<FamilySymbol> syms = elems.FindAll(elem => elem is FamilySymbol).Cast<FamilySymbol>().ToList();
            sourceElems = new List<Element>();
            foreach (FamilySymbol sym in syms)
            {
                ElementFilter filter = new FamilyInstanceFilter(inputData.Doc, sym.Id);
                sourceElems.Add(new FilteredElementCollector(inputData.Doc).WherePasses(filter).FirstElement());
            }
        }

        public static void DoorsOrWindowsFromSelection(InputData inputData, out List<Element> sourceElems)
        {
            List<Element> elems = (from id in inputData.SelectedElemIds select inputData.Doc.GetElement(id)).ToList();
            sourceElems = elems.FindAll(elem => VoidFilters.Union.PassesFilter(elem));
        }
        public static void ColumnsOrWallsFromSelection(InputData inputData, out List<Element> sourceElems)
        {
            List<Element> elems = (from id in inputData.SelectedElemIds select inputData.Doc.GetElement(id)).ToList();
            sourceElems = elems.FindAll(elem => new LogicalOrFilter(StructureElementFilters.Columns, StructureElementFilters.Walls).PassesFilter(elem));
        }
        public static void HostReinforcedThenHostsNonReinforcedFromSelection(InputData inputData, out Element sourceElem, out List<Element> targetElems)
        {
            List<Element> concrete = new ExtractingTools.ConcreteExtractor(inputData.Doc, inputData.SelectedElemIds).ToElements();
            sourceElem = concrete.Find(elem => RebarHostTools.IsHostIsReinforced(elem));
            targetElems = concrete.FindAll(elem => !RebarHostTools.IsHostIsReinforced(elem));
        }
        public static void HostsReinforcedThenHostNonReinforcedFromSelection(InputData inputData, out List<Element> sourceElems, out Element targetElem)
        {
            List<Element> concrete = new ExtractingTools.ConcreteExtractor(inputData.Doc, inputData.SelectedElemIds).ToElements();
            sourceElems = concrete.FindAll(elem => RebarHostTools.IsHostIsReinforced(elem));
            targetElem = concrete.Find(elem => !RebarHostTools.IsHostIsReinforced(elem));
        }
        public static void HostReinforcedThenHostNonReinforcedFromSelection(InputData inputData, out Element sourceElem, out Element targetElem)
        {
            List<Element> concrete = new ExtractingTools.ConcreteExtractor(inputData.Doc, inputData.SelectedElemIds).ToElements();
            sourceElem = concrete.Find(elem => RebarHostTools.IsHostIsReinforced(elem));
            targetElem = concrete.Find(elem => !RebarHostTools.IsHostIsReinforced(elem));
        }
        public static void RebarsFromSelection(InputData inputData, out List<Element> sourceElems)
        {
            List<Element> elems = (from id in inputData.SelectedElemIds select inputData.Doc.GetElement(id)).ToList();
            sourceElems = elems.FindAll(elem => RebarFilters.Rebars.PassesFilter(elem));
        }
        public static void RoomsFromSelection(InputData inputData, out List<Element> sourceElems)
        {
            List<Element> elems = (from id in inputData.SelectedElemIds select inputData.Doc.GetElement(id)).ToList();
            sourceElems = elems.FindAll(elem => elem is Room);
        }

        public static void AllByUser(InputData inputData, out List<Element> elems)
        {
            List<Reference> elemRefs = inputData.UISel.PickObjects(ObjectType.Element,
                "Выберите элементы").ToList();
            elems = new List<Element>();
            foreach (Reference elemRef in elemRefs) elems.Add(inputData.Doc.GetElement(elemRef));
        }
        public static void ColumnsOrWallsByUser(InputData inputData, out List<Element> elems)
        {
            List<Reference> elemRefs = inputData.UISel.PickObjects(ObjectType.Element, new ColumnOrWallSelectionFilter(),
               "Выберите одну или несколько колонн или стен").ToList();
            elems = new List<Element>();
            foreach (Reference elemRef in elemRefs) elems.Add(inputData.Doc.GetElement(elemRef));
        }
        public static void DoorsOrWindowsByUser(InputData inputData, out List<Element> sourceElems)
        {
            List<Reference> sourceElemRefs = inputData.UISel.PickObjects(ObjectType.Element, new DoorsOrWindowsSelectionFilter(),
                "Выберите один или несколько окон или дверей").ToList();
            sourceElems = new List<Element>();
            foreach (Reference targetElemRef in sourceElemRefs) sourceElems.Add(inputData.Doc.GetElement(targetElemRef));
        }
        public static void FamilyInstancesByUser(InputData inputData, out List<Element> elems)
        {
            List<Reference> elemRefs = inputData.UISel.PickObjects(ObjectType.Element, new FamilyInstanceSelectionFilter(),
                "Выберите один или несколько экземпляров загружаемых семейств").ToList();
            elems = new List<Element>();
            foreach (Reference elemRef in elemRefs) elems.Add(inputData.Doc.GetElement(elemRef));
        }
        public static void HostReinforcedThenHostsNonReinforcedByUser(InputData inputData, out Element sourceElem, out List<Element> targetElems)
        {
            Reference sourceElemRef = inputData.UISel.PickObject(ObjectType.Element, new HostReinforcedSelectionFilter(),
                "Выберите один хост с размещенной внутри хоста арматурой категорий 'Несущая арматура' и(или) 'Армирование по площади' ");
            sourceElem = inputData.Doc.GetElement(sourceElemRef);
            targetElems = new List<Element>();
            List<Reference> targetElemRefs = inputData.UISel.PickObjects(ObjectType.Element, new HostNonReinforcedSelectionFilter(),
                "Выберите один или несколько 'пустых' хостов без арматуры").ToList();
            foreach (Reference targetElemRef in targetElemRefs) targetElems.Add(inputData.Doc.GetElement(targetElemRef));
        }
        public static void HostsReinforcedThenHostNonReinforcedByUser(InputData inputData, out List<Element> sourceElems, out Element targetElem)
        {
            List<Reference> sourceElemRefs = inputData.UISel.PickObjects(ObjectType.Element, new HostReinforcedSelectionFilter(),
                "Выберите один или несколько 'пустых' хостов с размещенной внутри хоста арматурой категорий 'Несущая арматура' и(или) 'Армирование по площади' ").ToList();
            sourceElems = new List<Element>();
            foreach (Reference sourceElemRef in sourceElemRefs) sourceElems.Add(inputData.Doc.GetElement(sourceElemRef));
            Reference targetElemRef = inputData.UISel.PickObject(ObjectType.Element, new HostNonReinforcedSelectionFilter(),
                "Выберите один хост без арматуры");
            targetElem = inputData.Doc.GetElement(targetElemRef);
        }
        public static void HostReinforcedThenHostNonReinforcedByUser(InputData inputData, out Element sourceElem, out Element targetElem)
        {
            Reference sourceElemRef = inputData.UISel.PickObject(ObjectType.Element, new HostReinforcedSelectionFilter(),
                "Выберите один хост с размещенной внутри хоста арматурой категорий 'Несущая арматура' и(или) 'Армирование по площади' ");
            sourceElem = inputData.Doc.GetElement(sourceElemRef);
            Reference targetElemRef = inputData.UISel.PickObject(ObjectType.Element, new HostNonReinforcedSelectionFilter(),
                "Выберите один хост без арматуры");
            targetElem = inputData.Doc.GetElement(targetElemRef);
        }
        public static void RebarsByUser(InputData inputData, out List<Element> elems)
        {
            List<Reference> elemRefs = inputData.UISel.PickObjects(ObjectType.Element, new RebarSelectionFilter(),
                "Выберите отдельные арматурные стержни").ToList();
            elems = new List<Element>();
            foreach (Reference elemRef in elemRefs) elems.Add(inputData.Doc.GetElement(elemRef));
        }
        public static void WallThenSlabByUser(InputData inputData, out Element wall, out Element floor)
        {
            Reference wallRef = inputData.UISel.PickObject(ObjectType.Element, new WallSelectionFilter(),
                "Выберите стену");
            wall = inputData.Doc.GetElement(wallRef);
            Reference floorRef = inputData.UISel.PickObject(ObjectType.Element, new FloorSelectionFilter(),
                "Выберите плиту");
            floor = inputData.Doc.GetElement(floorRef);
        }
    }
}
