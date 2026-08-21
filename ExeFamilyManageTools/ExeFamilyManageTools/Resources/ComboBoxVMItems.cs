using Autodesk.Revit.DB;
using System.Collections.Generic;

namespace RevitOSA.ExeFamilyManageTools.Resources
{
    public class ComboBoxVMItems
    {
        public static Dictionary<string, BuiltInParameterGroup> AvailableParGroups = new Dictionary<string, BuiltInParameterGroup>()
        {
            { "Размеры", BuiltInParameterGroup.PG_LENGTH },
            { "Сегементы и соединительные детали", BuiltInParameterGroup.PG_COUPLER_ARRAY },
            { "Прочее", BuiltInParameterGroup.INVALID },
        };

        public Dictionary<string, BuiltInParameterGroup> GetAvailableParGroups() { return AvailableParGroups; }
    }
}
