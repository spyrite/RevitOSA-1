using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreSettings.ResourcesOLP;
using RevitOSA.ExeFamilyManageTools.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace RevitOSA.ExeFamilyManageTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class AddOLPSharedParameters : IExternalCommand
    {
        private List<string> _failedParNames;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            if (!inputData.Doc.IsFamilyDocument)
            {
                message = "Активный документ не является семейством. Команда отменена.";
                return Result.Cancelled;
            }

            _failedParNames = [];
            FamilyStandardParameters.InitializeForShared(inputData.Doc);
            List<FamilyParameterData> familyParameterDatas = 
                [
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_RowHeight, false),

                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_Name, true),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.OLP_Identity_NameKM, true),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_SheetReference, true),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.OLP_Identity_SheetReferenceКМ, true),

                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Identity_NameStructureProfile, false),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Identity_Name_Prefix, false),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Identity_Name_Text1, false),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.OLP_Identity_SheetReferenceItem, true),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.OLP_Identity_NameItem, true),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.OLP_Identity_SheetReferenceConstr, true),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.OLP_Identity_NameConstr, true),

                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Material, false),

                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Dims_Length, false),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Dims_Width, false),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Dims_Thickness, false),

                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Identity_SheetSet, true),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_Level, true),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.OLP_Identity_BuildingSection, true),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_Building, true),

                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Dims_InRunningMeters, true),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Data_ElemTypeKM, true),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Data_StructureGrouping, true),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Identity_MainItemElement, true),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_MainElement, true),

                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Mark_ElemTakeoff, true),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mark_Construction, true),
                    FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mark_Item, true),
                ];

            FamilyManager fm = inputData.Doc.FamilyManager;

            using(Transaction tx = new(inputData.Doc, "RevitOSA: Добавление общих параметров OLP"))
            {
                tx.Start();

                foreach (FamilyParameterData fpd in familyParameterDatas)
                {
                    if (fpd.ExternalDefinition != null)
                        try { fm.AddParameter(fpd.ExternalDefinition, fpd.GroupTypeId, fpd.IsInstance); }
                        catch { _failedParNames.Add(fpd.ExternalDefinition.Name); }
                    else
                        _failedParNames.Add(fpd.ExternalDefinition.Name);
                }

                tx.Commit();
            }          

            if (_failedParNames.Any()) MessageBox.Show("Не удалось добавить следующие параметры:\n" + string.Join(", ", _failedParNames));

            return Result.Succeeded;
        }
    }
}
