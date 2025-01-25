using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.ExeDimsChecker.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace RevitOSA.ExeDimsChecker.Revit
{

    [Transaction(TransactionMode.Manual)]
    public class CloneDimsFromProjectToProject : IExternalCommand
    {
        public static Document SourceDoc { get; set; }
        public static List<Document> AllDocs { get; set; }

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new(commandData);

            AllDocs = commandData.Application.Application.Documents.Cast<Document>().ToList();

            new SelectDocumentView().Show();

            
            

            return Result.Succeeded;
        }
    }
}
