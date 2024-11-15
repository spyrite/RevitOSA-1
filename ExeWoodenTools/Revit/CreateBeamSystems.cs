using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RevitOSA.ExeWoodenTools
{
    [Transaction(TransactionMode.Manual)]
    public class CreateBeamSystems : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new(commandData);

            IList<Reference> selectedFaceRefs = inputData.UISel.PickObjects(ObjectType.Face);

            if (!selectedFaceRefs.Any()) return Result.Cancelled;


            Element host = inputData.Doc.GetElement(selectedFaceRefs.First().ElementId);


            return Result.Succeeded;
        }
    }
}
