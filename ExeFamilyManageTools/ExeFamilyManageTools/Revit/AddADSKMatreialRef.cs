using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreSettings.ResourcesOLP;
using RevitOSA.ExeFamilyManageTools;
using RevitOSA.ExeFamilyManageTools.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using UIFramework;
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;

namespace RevitOSA.ExeFamilyManageTools
{

    [Transaction(TransactionMode.Manual)]
    public class AddADSKMatreialRef : IExternalCommand
    {

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new(commandData);

            if (inputData.Doc.IsFamilyDocument)
            {
                DefinitionFile spf = inputData.Doc.Application.OpenSharedParameterFile();
                List<ExternalDefinition> defs = [];
                foreach (DefinitionGroup gr in spf.Groups) defs.AddRange(gr.Definitions.Cast<ExternalDefinition>());

                List<string> parNames = [nameof(ADSK_Material_Ref)];

                List<string> guidStrs = [ADSK_Material_Ref];
                List<ExternalDefinition> parDefs = (from guidStr in guidStrs
                                                     select defs.Find(def => def.GUID.ToString() == guidStr)).ToList();

                FamilyManager fm = inputData.Doc.FamilyManager;
                string formula = "\"ГОСТ 27772-2021\"";

                using (Transaction tx = new(inputData.Doc))
                {
                    tx.Start("Добавление ADSK_Материал обозначение");

                    FamilyParameter par;

                    List <FamilyParameter> pars = new List<FamilyParameter>();

                    for (int i = 0; i < parDefs.Count; i++)
                    {
                        ExternalDefinition def = parDefs[i];
                        if (def == null)
                        {
                            if (message == null) message = $"Следующие параметры не найдены в текущем файле общих параметров:\n\n{parNames[i]}\n";
                            else message += $"{parNames[i]}\n";
                            par = null;
                        }
                        else 
                        {
                            par = fm.get_Parameter(def);
                            par ??= fm.AddParameter(def, BuiltInParameterGroup.PG_MATERIALS, false);
                        }

                        if (par != null)
                        {
                            fm.SetFormula(par, formula);
                        }

                    }

                    tx.Commit();


                    if (string.IsNullOrEmpty(message)) return Result.Succeeded;
                    else return Result.Failed;
                }
            }

            else
            {
                message = "Активный документ не является семейством";
                return Result.Failed;
            }
        }
    }
}
