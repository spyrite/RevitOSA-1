using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI.Selection;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.CoreMain.Selection
{
    public class FamilyInstanceSelectionFilter : ISelectionFilter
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
    public class DoorsOrWindowsSelectionFilter : ISelectionFilter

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
    public class ColumnOrWallSelectionFilter : ISelectionFilter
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
    public class FloorSelectionFilter : ISelectionFilter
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
    public class WallSelectionFilter : ISelectionFilter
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
    public class RebarSelectionFilter : ISelectionFilter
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
    public class RebarOrContainerSelectionFilter : ISelectionFilter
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
    public class RebarContainerSelectionFilter : ISelectionFilter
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
    public class HostSelectionFilter : ISelectionFilter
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
    public class HostReinforcedSelectionFilter : ISelectionFilter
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
    public class HostNonReinforcedSelectionFilter : ISelectionFilter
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
    public class HRCCombinedSelectionFilter : ISelectionFilter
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
    public class HAIRCombinedSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            bool condition1 = RebarHostTools.IsHostIsReinforced(elem);
            bool condition2 = elem is AssemblyInstance && AssemblyTools.IsAIConsistOfRebarOnly(elem as AssemblyInstance);
            bool condition3 = elem is Rebar;
            return condition1 || condition2 || condition3;
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
    public class StructureElementSelectionFilter : ISelectionFilter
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
    public class LineElementSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            bool condition = elem.Location is LocationCurve;
            return condition;
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
}
