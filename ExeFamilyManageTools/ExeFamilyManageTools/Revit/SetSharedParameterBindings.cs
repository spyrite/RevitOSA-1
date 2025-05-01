using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UIFramework;
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;

namespace RevitOSA.ExeFamilyManageTools
{
    [Transaction(TransactionMode.Manual)]
    public class SetSharedParameterBindings : IExternalCommand
    {
        private List<Guid> _parameterGuids = new List<Guid>
        {
            new Guid(ADSK_Data_StructureGrouping),
            new Guid(ADSK_Identity_SheetSet),
            new Guid(p_Mark_Construction),
            new Guid(p_Mark_Item),
            new Guid(p_Identity_Level),
            new Guid(p_Identity_Building),
            new Guid(OLP_Identity_BuildingSection),
            new Guid(OLP_Identity_NameItem),
            new Guid(OLP_Identity_SheetReferenceItem),
            new Guid(OLP_Identity_NameConstr),
            new Guid(OLP_Identity_SheetReferenceConstr),
        };

        private List<string> _paramterStrKeys = new List<string>
        {
            "Группа конструкций",
            "НаименованиеИзделия",
            "ОбозначениеИзделия"
        };

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.Doc.IsFamilyDocument)
            {
                if (inputData.SelectedElemIds.Any())
                {
                    FamilyManager fm = inputData.Doc.FamilyManager;
                    List<FamilyParameter> famPars = new List<FamilyParameter>();
                    foreach (string strKey in _paramterStrKeys)
                    {
                        FamilyParameter fPar = (from par in fm.Parameters.OfType<FamilyParameter>()
                                                where par.Definition.Name.Contains(strKey)
                                                select par).FirstOrDefault();
                        famPars.Add(fPar);
                    }

                    using (Transaction tx = new Transaction(inputData.Doc, "RevitOSA: Связь параметров в семействе"))
                    {
                        tx.Start();

                        foreach (ElementId id in inputData.SelectedElemIds)
                        {
                            Element elem = inputData.Doc.GetElement(id);
                            foreach (Guid guid in _parameterGuids)
                            {
                                Parameter elemSharedPar = elem.get_Parameter(guid);
                                if (elemSharedPar != null)
                                {
                                    FamilyParameter famSharedPar = fm.get_Parameter(guid);
                                    int i = _parameterGuids.IndexOf(guid);
                                    if (i < 2 && famPars[i] != null) fm.AssociateElementParameterToFamilyParameter(elemSharedPar, famPars[i]);
                                    else if (elemSharedPar != null && famSharedPar != null) fm.AssociateElementParameterToFamilyParameter(elemSharedPar, famSharedPar);
                                }    
                            }
                        }

                        tx.Commit();
                    }
                }
                return Result.Succeeded;
            }
            else
            {
                message = "Активный документ не является семейством";
                return Result.Failed;
            }
        }
    }
}
