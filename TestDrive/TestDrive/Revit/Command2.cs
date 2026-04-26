using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;


#if COMPANY_FP
using static RevitOSA.CoreSettings.ResourcesFP.RevitParameters;
#else
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;
#endif

namespace RevitOSA.TestDrive
{
    [Transaction(TransactionMode.Manual)]
    public class Command2 : IExternalCommand
    {        
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            //RevitCommandId commandId = RevitCommandId.LookupPostableCommandId(PostableCommand.ExportOptionsExportSetupsDWGOrDXF);
            //commandData.Application.PostCommand(commandId);

            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;

            List<ElementId> secondary2BeamsIds = [.. new FilteredElementCollector(doc)
                .OfClass(typeof(FamilyInstance))
                .OfCategory(BuiltInCategory.OST_StructuralFraming)
                .Cast<Element>()
                .Where(elem => elem.get_Parameter(BuiltInParameter.INSTANCE_STRUCT_USAGE_PARAM).AsInteger() == 5)
                .Select(elem => elem.Id)];

            if (secondary2BeamsIds.Any()) uidoc.Selection.SetElementIds(secondary2BeamsIds);



            return Result.Succeeded;
        }
    }
}
