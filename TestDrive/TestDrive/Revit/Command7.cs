using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.TestDrive
{
    [Transaction(TransactionMode.Manual)]
    public class Command7 : IExternalCommand
    {
        const string path = "D:\\p.smirnov_TEMP\\";

        private Dictionary<ElementId, string> _lostData;
        

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);
            Guid parGuid = new Guid("22c659e7-53b7-42b6-b73c-839c152b907b");
            _lostData = new Dictionary<ElementId, string>();

            string sourceDocPath = inputData.App.Documents.Cast<Document>().Select(d => d.PathName).ToList().Find(p => p.Contains("отсоединено"));
            if (sourceDocPath != null)
            {
                Document sourceDoc = inputData.App.OpenDocumentFile(sourceDocPath);

                List<View> sourceViews = new FilteredElementCollector(sourceDoc).OfClass(typeof(View)).Cast<View>()
                                                                                                .Where(v => v.IsTemplate)
                                                                                                .ToList();
                foreach (View view in sourceViews)
                {
                    Parameter par = view.get_Parameter(parGuid);
                    if (par != null)
                    {
                        _lostData[view.Id] = par.AsString();
                    }
                }
            }

            using (Transaction tx = new(inputData.Doc, "RevitOSA: Восстановление Раздела"))
            {
                tx.Start();

                foreach (ElementId id in _lostData.Keys)
                {
                    Element elem = inputData.Doc.GetElement(id);
                    if (elem != null)
                    {
                        View view = elem as View;
                        Parameter par = view.get_Parameter(parGuid);
                        if (par != null && !par.IsReadOnly) par.Set(_lostData[id]);

                    }
                }

                tx.Commit();
            }



            return Result.Succeeded;
        }
    }
}
