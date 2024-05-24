using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.CoreMain.FB
{
    public static class StructureElementFilters
    {
        public static readonly ElementFilter Floors = new LogicalAndFilter(new LogicalOrFilter(new ElementClassFilter(typeof(Floor)), new ElementClassFilter(typeof(FamilyInstance))), new ElementCategoryFilter(BuiltInCategory.OST_Floors));
        public static readonly ElementFilter Columns = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_StructuralColumns));
        public static readonly ElementFilter Walls = new ElementClassFilter(typeof(Wall));
        public static readonly ElementFilter ColumnsOrWalls = new LogicalOrFilter(Columns, Walls);
        public static readonly ElementFilter Beams = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_StructuralFraming));
        public static readonly ElementFilter Stairs = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_Stairs));
        public static readonly ElementFilter Foundations = new LogicalAndFilter(new ElementCategoryFilter(BuiltInCategory.OST_StructuralFoundation), new LogicalOrFilter(new ElementClassFilter(typeof(Floor)), new ElementClassFilter(typeof(FamilyInstance))));
        public static readonly ElementFilter GMs = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_GenericModel));
        public static readonly ElementFilter Railings = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_StairsRailing));
        public static readonly ElementFilter Union = new LogicalOrFilter(new List<ElementFilter> { Floors, Columns, Walls, Beams, Stairs, Foundations, Railings, GMs });
    }
    public static class RebarFilters
    {
        public static readonly ElementFilter All = new ElementMulticlassFilter(new List<Type> { typeof(Rebar), typeof(RebarContainer), typeof(AreaReinforcement) });
        public static readonly ElementFilter ARs = new ElementClassFilter(typeof(AreaReinforcement));
        public static readonly ElementFilter Containers = new ElementClassFilter(typeof(RebarContainer));
        public static readonly ElementFilter Rebars = new ElementClassFilter(typeof(Rebar));
        public static readonly ElementFilter RebarsInSystem = new ElementClassFilter(typeof(RebarInSystem));
        public static readonly ElementFilter RebarsExtended = new ElementMulticlassFilter(new List<Type> { typeof(Rebar), typeof(RebarInSystem) });
    }
    public static class VoidFilters
    {
        public static readonly ElementFilter Windows = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_Windows));
        public static readonly ElementFilter Doors = new LogicalAndFilter(new ElementClassFilter(typeof(FamilyInstance)), new ElementCategoryFilter(BuiltInCategory.OST_Doors));
        public static readonly ElementFilter Union = new LogicalOrFilter(new List<ElementFilter> { Windows, Doors });
    }
    public static class FamilyInstanceFilters
    {
        public static readonly ElementFilter All = new ElementClassFilter(typeof(FamilyInstance));
    }

    public static class AnnotationFilters
    {
        public static readonly ElementFilter AllForView = new ElementMulticlassFilter(new List<Type> { typeof(FamilyInstance), typeof(Dimension), typeof(TextNote), typeof(IndependentTag) });
    }
}
