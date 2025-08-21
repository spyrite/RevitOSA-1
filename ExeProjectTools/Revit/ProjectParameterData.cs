using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using static RevitOSA.ExeProjectTools.Revit.ReloadProjectBindings;

namespace RevitOSA.ExeProjectTools.Revit
{
    public class ProjectParameterData
    {
        private readonly DefinitionBindingMapIterator _iterator;

        public Definition Definition;
        public ElementBinding Binding;
        public string Name;
        public bool IsShared;
        public Guid? GUID;

        public List<BuiltInCategory> Cats;
        public Dictionary<ElementId, object> SavedValues;

        public ProjectParameterData(DefinitionBindingMapIterator iterator)
        {
            _iterator = iterator;

            Definition = iterator.Key;
            Binding = iterator.Current as ElementBinding;
            Name = iterator.Key.Name;
            IsShared = SPEs.Select(spe => spe.Name).Contains(iterator.Key.Name);
            GUID = SPEs.Find(spe => spe.Name == iterator.Key.Name)?.GuidValue;

            Cats = [.. (iterator.Current as ElementBinding).Categories.Cast<Category>()
                .Select(cat => (BuiltInCategory)cat.Id.IntegerValue)];
        }

        public void SaveValues()
        {
            SavedValues =
            new FilteredElementCollector(Doc)
            .WherePasses(new ElementMulticategoryFilter(Cats))
            .WhereElementIsElementType()
            .Where(elem => elem.get_Parameter(Definition) != null)
            .ToDictionary(elem => elem.Id, elem => GetParameterValue(elem.get_Parameter(Definition)));
        }

        private static object GetParameterValue(Parameter par)
        {
            return par.StorageType switch
            {
                StorageType.Integer => par.AsInteger(),
                StorageType.Double => par.AsDouble(),
                StorageType.String => par.AsString(),
                StorageType.ElementId => par.AsElementId(),
                _ => null
            };
        }
    }
}
