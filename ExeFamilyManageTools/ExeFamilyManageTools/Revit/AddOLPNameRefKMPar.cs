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
    public class AddOLPNameRefKMPar : IExternalCommand
    {

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new(commandData);

            if (inputData.Doc.IsFamilyDocument)
            {
                DefinitionFile spf = inputData.Doc.Application.OpenSharedParameterFile();
                List<ExternalDefinition> defs = [];
                foreach (DefinitionGroup gr in spf.Groups) defs.AddRange(gr.Definitions.Cast<ExternalDefinition>());

                List<string> parNames = [nameof(OLP_Identity_SheetReferenceКМ), nameof(OLP_Identity_NameKM), nameof(p_Identity_SheetReference), nameof(p_Identity_Name)];

                List<string> guidStrs = [OLP_Identity_SheetReferenceКМ, OLP_Identity_NameKM, p_Identity_SheetReference, p_Identity_Name];
                List<ExternalDefinition> parDefs = (from guidStr in guidStrs
                                                     select defs.Find(def => def.GUID.ToString() == guidStr)).ToList();

                FamilyManager fm = inputData.Doc.FamilyManager;

                using (Transaction tx = new(inputData.Doc))
                {
                    tx.Start("Добавление OLP_Наименование КМ, OLP_Обозначение КМ");

                    FamilyParameter par;
                    FamilyParameter equalPar;

                    List <FamilyParameter> pars = new List<FamilyParameter>();

                    for (int i = 0; i < 2; i++)
                    {
                        ExternalDefinition def1 = parDefs[i];
                        if (def1 == null)
                        {
                            if (message == null) message = $"Следующие параметры не найдены в текущем файле общих параметров:\n\n{parNames[i]}\n";
                            else message += $"{parNames[i]}\n";
                            par = null;
                        }
                        else
                        {
                            par = fm.get_Parameter(def1);
                            par ??= fm.AddParameter(def1, BuiltInParameterGroup.PG_TEXT, true);
                        }

                        ExternalDefinition def2 = parDefs[i + 2];
                        if (def2 == null)
                        {
                            if (message == null) message = $"Следующие параметры не найдены в текущем файле общих параметров:\n\n{parNames[i+2]}\n";
                            else message += $"{parNames[i+2]}\n";
                            equalPar = null;
                        }
                        else
                        {
                            equalPar = fm.get_Parameter(def2);
                            equalPar ??= fm.AddParameter(def2, BuiltInParameterGroup.PG_TEXT, true);
                        }

                        string formula = $"if(0 = 1, \"\", {equalPar.Definition.Name})";
                        if (par != null)
                        {
                            pars.Add(par);
                            if (equalPar != null) fm.SetFormula(par, formula);
                }
                    }

                    tx.Commit();

                    tx.Start("Пересортировка параметров");

                    foreach (FamilyParameter p in pars)
                    {
                        List<FamilyParameter> newOrderedParameters = fm.GetParameters().ToList();
                        int oldIndex = newOrderedParameters.FindIndex(par => par.Definition.Name == p.Definition.Name);
                        newOrderedParameters.RemoveAt(oldIndex);
                        int index = newOrderedParameters.FindLastIndex(par => par.Definition.ParameterGroup == BuiltInParameterGroup.PG_TEXT);
                        newOrderedParameters.Insert(index+1, p);
                        fm.ReorderParameters(newOrderedParameters);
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
