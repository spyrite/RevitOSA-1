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
using System.Windows.Controls;

namespace RevitOSA.TestDrive
{
    [Transaction(TransactionMode.Manual)]
    public class Command7 : IExternalCommand
    {
        const string path = "D:\\p.smirnov_TEMP\\";

        private Dictionary<ElementId, List<string>> _lostData;
        //private Binding _lostBinding;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);


            Guid parGuid1 = new Guid("22c659e7-53b7-42b6-b73c-839c152b907b"); //Раздел с точкой
            Guid parGuid2 = new Guid("468bb38b-9b41-4292-b1a4-040d0661e3d9"); //Марка конструкции с точкой

            Guid parGuid3 = new Guid("0e3beabf-4efa-48f4-ba55-fe6ae5f1bbb4"); //OLP_Рабочий набор
            Guid parGuid4 = new Guid("0e3beabf-4efa-48f4-ba55-fe6ae5f1bbb4"); //OLP_ШифрМодели
            Guid parGuid5 = new Guid("0e3beabf-4efa-48f4-ba55-fe6ae5f1bbb4"); //OLP_Уровень Имя


            //Definition extDef = GetExtDef(inputData.Doc, parGuid3);


            _lostData = new Dictionary<ElementId, List<string>>();
            

            string sourceDocPath = inputData.App.Documents.Cast<Document>().Select(d => d.PathName).ToList().Find(p => p.Contains("отсоединено"));
            if (sourceDocPath != null)
            {
                Document sourceDoc = inputData.App.OpenDocumentFile(sourceDocPath);

                View sourceActiveView = new FilteredElementCollector(sourceDoc).OfClass(typeof(View)).Cast<View>().ToList().Find(v => v.Name == "{3D - p.smirnov}");

                List<Element> sourceElems = new FilteredElementCollector(sourceDoc, sourceActiveView.Id).ToList();
                
                foreach (Element elem in sourceElems)
                {
                    _lostData[elem.Id] = [null, null];
                    Parameter par1 = elem.get_Parameter(parGuid3);
                    Parameter par2 = elem.get_Parameter(parGuid4);
                    if (par1 != null) _lostData[elem.Id][0] = par1.AsString();
                    if (par2 != null) _lostData[elem.Id][1] = par2.AsString();
                }

                //_lostBinding = sourceDoc.ParameterBindings.get_Item(extDef);
                
            }

            using (Transaction tx = new(inputData.Doc, "RevitOSA: Восстановление значений параметров"))
            {
                tx.Start();



                foreach (ElementId id in _lostData.Keys)
                {

                    Element elem = inputData.Doc.GetElement(id);
                    if (elem != null && string.IsNullOrEmpty(elem.get_Parameter(BuiltInParameter.EDITED_BY).AsString()))
                    {
                        Parameter par1 = elem.get_Parameter(parGuid3);
                        if (par1 != null && !par1.IsReadOnly && _lostData[id][0] != null) par1.Set(_lostData[id][0]);
                        Parameter par2 = elem.get_Parameter(parGuid4);
                        if (par2 != null && !par2.IsReadOnly && _lostData[id][1] != null) par2.Set(_lostData[id][1]);
                    }
                }



                //inputData.Doc.ParameterBindings.Insert(extDef, _lostBinding, BuiltInParameterGroup.PG_OVERALL_LEGEND);

                tx.Commit();
            }

            return Result.Succeeded;
        }
        private Definition GetExtDef(Document doc, Guid guid)
        {
            DefinitionFile spf = doc.Application.OpenSharedParameterFile();
            List<ExternalDefinition> defs = [];
            foreach (DefinitionGroup gr in spf.Groups) defs.AddRange(gr.Definitions.Cast<ExternalDefinition>());
            ExternalDefinition extDef = defs.Find(d => d.GUID.ToString() == guid.ToString());
            return extDef;
        }
    }


}
