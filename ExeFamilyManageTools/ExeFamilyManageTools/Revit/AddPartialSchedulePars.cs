using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.ExeFamilyManageTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

using static RevitOSA.ExeFamilyManageTools.Properties.AddPartialSchedulePars;
using RevitOSA.ExeFamilyManageTools.Resources;
using RevitOSA.ExeFamilyManageTools.Customs;
using System.Diagnostics;
using static RevitOSA.ExeFamilyManageTools.Resources.Datas;





#if COMPANY_FP
using static RevitOSA.CoreSettings.ResourcesFP.RevitParameters;
#else
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;
#endif

namespace RevitOSA.ExeFamilyManageTools.Revit
{
    [Transaction (TransactionMode.Manual)]
    public class AddPartialSchedulePars : IExternalCommand
    {
        //Список данных параметров (структур), добавляемых в родительское семейство.
        //Ключ - имя параметра/GUID в родительском семейства,
        //значение - GUID параметра экземпляра вложенного семейства, с которым будет связан параметр родительского семейства.
        //"Guid.Empty" - взаимосвязь параметров устанавливаться не будет.

        public static List<AddableParameterData> AddableParameterDatas = 
            [
                new AddableParameterData { PartName = "Это ИЗДЕЛИЕ", AssociateGuid = Guid.Empty }, //0
                new AddableParameterData { PartName = "Это КОНСТРУКЦИЯ", AssociateGuid = Guid.Empty }, //1
                new AddableParameterData { PartName = "_НЕ в составе <...>", AssociateGuid = Guid.Empty }, //2
                new AddableParameterData { PartName = "_НЕ в составе <...>_Примитив", AssociateGuid = Guid.Empty }, //3
                new AddableParameterData { PartName = p_Identity_SheetReference, AssociateGuid = Guid.Empty}, //4 Обозначение
                new AddableParameterData { PartName = p_Identity_Name, AssociateGuid = Guid.Empty }, //5 Наименование
                new AddableParameterData { PartName = "=== О/Н изделия ===", AssociateGuid = Guid.Empty }, //6 "Разделитель"
                new AddableParameterData { PartName = OLP_Identity_SheetReferenceItem, AssociateGuid = Guid.Empty }, //7 Обозначение изделия
                new AddableParameterData { PartName = OLP_Identity_NameItem, AssociateGuid = Guid.Empty }, //8 Наименование изделия
                new AddableParameterData { PartName = "_Обозначение изделия.Ручн", AssociateGuid = Guid.Empty }, //9
                new AddableParameterData { PartName = "_Наименование изделия.Ручн", AssociateGuid = Guid.Empty }, //10
                new AddableParameterData { PartName = "_Обозначение изделия", AssociateGuid = Guid.Parse(OLP_Identity_SheetReferenceItem) }, //11
			    new AddableParameterData { PartName = "_Наименование изделия", AssociateGuid = Guid.Parse(OLP_Identity_NameItem) }, //12
                new AddableParameterData { PartName = "=== О/Н конструкции ===", AssociateGuid = Guid.Empty }, //13 "Разделитель"
                new AddableParameterData { PartName = "Обозначение конструкции.Ручн", AssociateGuid = Guid.Empty }, //14
			    new AddableParameterData { PartName = "Наименование конструкции.Ручн", AssociateGuid = Guid.Empty }, //15
                new AddableParameterData { PartName = OLP_Identity_SheetReferenceConstr, AssociateGuid = Guid.Empty }, //16 Обозначение конструкции
                new AddableParameterData { PartName = OLP_Identity_NameConstr, AssociateGuid = Guid.Empty }, //17 Наименование конструкции
                new AddableParameterData { PartName = "_Обозначение конструкции.Ручн", AssociateGuid = Guid.Empty }, //18
                new AddableParameterData { PartName = "_Наименование конструкции.Ручн", AssociateGuid = Guid.Empty }, //19
                new AddableParameterData { PartName = "_Обозначение конструкции", AssociateGuid = Guid.Parse(OLP_Identity_SheetReferenceConstr) }, //20
                new AddableParameterData { PartName = "_Наименование конструкции", AssociateGuid = Guid.Parse(OLP_Identity_NameConstr) }, //21
                new AddableParameterData { PartName = "=== Главная деталь изделия ===", AssociateGuid = Guid.Empty }, //22
                new AddableParameterData { PartName = "_Главная деталь изделия", AssociateGuid = Guid.Parse(ADSK_Identity_MainItemElement) }, //23
                new AddableParameterData { PartName = "=== Главная деталь конструкции ===", AssociateGuid = Guid.Empty }, //24 "Разделитель"
                new AddableParameterData { PartName = p_Identity_MainElement, AssociateGuid = Guid.Empty }, //25 Главная деталь конструкции
                new AddableParameterData { PartName = "_Главная деталь конструкции", AssociateGuid = Guid.Parse(p_Identity_MainElement) }, //26
                new AddableParameterData { PartName = "=== Марка изделия ===", AssociateGuid = Guid.Empty }, //27 "Разделитель"
                new AddableParameterData { PartName = p_Mark_Item, AssociateGuid = Guid.Empty }, //28 Марка изделия
                new AddableParameterData { PartName = "_Марка изделия.Ручн", AssociateGuid = Guid.Empty }, //29
                new AddableParameterData { PartName = "_Марка изделия", AssociateGuid = Guid.Parse(p_Mark_Item) }, //30
                new AddableParameterData { PartName = "=== Марка конструкции ===", AssociateGuid = Guid.Empty }, //31 "Разделитель"
                new AddableParameterData { PartName = p_Mark_Construction, AssociateGuid = Guid.Empty }, //32 Марка конструкции
                new AddableParameterData { PartName = "_Марка конструкции.Ручн", AssociateGuid = Guid.Empty }, //33
                new AddableParameterData { PartName = "_Марка конструкции", AssociateGuid = Guid.Parse(p_Mark_Construction) }, //34
            ];

        private FamilyManager _fm;
        private List<FamilyParameter> _existParameters;
        private List<string> _existParNames;
        private List<FamilyParameter> _reorderedParameters;
        private List<Element> _selectedElems;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            if (!inputData.Doc.IsFamilyDocument)
            {
                message = "Активный документ не является семейством. Команда отменена.";
                return Result.Cancelled;
            }

            try
            {
                _selectedElems = inputData.SelectedElemIds.Count == 0
                ? [.. inputData.UISel.PickObjects(Autodesk.Revit.UI.Selection.ObjectType.Element,
                "Выберете элементы, которые будут специфицироваться отдельно от основного состава").Select(r => inputData.Doc.GetElement(r))]
                : [.. inputData.SelectedElemIds.Select(id => inputData.Doc.GetElement(id))];
            }
            catch { return Result.Cancelled; }

            if (new AddPartialScheduleParsView().ShowDialog() != true) return Result.Cancelled;
            if (string.IsNullOrEmpty(Default.ParametersPrefix) || string.IsNullOrEmpty(Default.ParametersSuffix))
            {
                message = "Не определен префикс или суффикс параметров. Команда отменена.";
                return Result.Cancelled;
            }

            //Инициализация
            FamilyStandardParameters.InitializeForShared(inputData.Doc);
            _fm = inputData.Doc.FamilyManager;
            _existParameters = [.. _fm.GetParameters() ];
            _existParNames = [.. _existParameters.Select(p => p.Definition.Name)];
            _reorderedParameters = [.. _fm.GetParameters()];

            using (Transaction tx = new(inputData.Doc, "RevitOSA: Добавление параметров для отдельного специфицирования элемента"))
            {
                tx.Start();

#if R2023 || R2024 || R2025
                ForgeTypeId groupTypeId = GroupTypeId.General;
                ForgeTypeId specTypeId = SpecTypeId.String.Text;
#else 
                BuiltInParameterGroup parGroup = BuiltInParameterGroup.PG_GENERAL;
                ParameterType parType = ParameterType.Text;
                int index = _existParameters.Count - 1;
                List<int> j = [0, 0, 0, 0];
#endif

                //Добавление параметров, если они ещё не добавлены + сортировка по индексам
                for (int i = 0; i < AddableParameterDatas.Count(); i++)
                {
                    switch (i)
                    {
                        case int when i < 4:

#if R2023 || R2024 || R2025
                            groupTypeId = GroupTypeId.CouplerArray;
                            specTypeId = SpecTypeId.Boolean.YesNo;
#else
                            parGroup = BuiltInParameterGroup.PG_COUPLER_ARRAY;
                            parType = AddableParameterDatas[i].FullName.StartsWith("===") ? ParameterType.Text : ParameterType.YesNo;
#endif
                            index = _existParameters.FindIndex(par => par.Definition.ParameterGroup == parGroup) + j[0];
                            j[0]++;
                            break;
                        case int when i > 3 & i < 22:

#if R2023 || R2024 || R2025
                            groupTypeId = GroupTypeId.Text;
                            specTypeId = SpecTypeId.String.Text;
#else
                            parGroup = BuiltInParameterGroup.PG_TEXT;
                            parType = ParameterType.Text;
#endif
                            index = _existParameters.FindIndex(par => par.Definition.ParameterGroup == parGroup) + j[1];
                            j[1]++;
                            break;
                        case int when i > 21 & i < 27:
#if R2023 || R2024 || R2025
                            groupTypeId = GroupTypeId.Data;
                            specTypeId = SpecTypeId.Boolean.YesNo;
#else
                            parGroup = BuiltInParameterGroup.PG_DATA;
                            parType = AddableParameterDatas[i].FullName.StartsWith("===") ? ParameterType.Text : ParameterType.YesNo;
#endif
                            index = _existParameters.FindIndex(par => par.IsShared && par.GUID.ToString() == p_Mass) + 1;
                            if (index == -1) index = _existParameters.FindIndex(par => par.Definition.ParameterGroup == parGroup) + 4;
                            index += j[2];
                            j[2]++;
                            break;
                        case int when i > 26:
#if R2023 || R2024 || R2025
                            groupTypeId = GroupTypeId.IdentityData;
                            specTypeId = SpecTypeId.String.Text;
#else
                            parGroup = BuiltInParameterGroup.PG_IDENTITY_DATA;
                            parType = ParameterType.Text;
#endif
                            index = _existParameters.FindIndex(par => par.Definition.ParameterGroup == parGroup) + j[3];
                            j[3]++;
                            break;
                    }

#if R2023 || R2024 || R2025
                    AddableParameterDatas.Add(GetOrCreateFamilyParameter(_addableParNames[i], groupTypeId, specTypeId, true));
#else

                    AddableParameterDatas[i].FamParameter = GetOrCreateFamilyParameter(AddableParameterDatas[i].FullName, parGroup, parType, true);
                    if (_existParNames.Contains(AddableParameterDatas[i].DefName))
                        _reorderedParameters.RemoveAt(_reorderedParameters.FindIndex(p => p.Definition.Name == AddableParameterDatas[i].DefName));
                    _reorderedParameters.Insert(index, AddableParameterDatas[i].FamParameter);
#endif
                }

                //Сортировка
                _fm.ReorderParameters(_reorderedParameters);

                string formula;
                string description;
                object value;

                //Редактирование формул, подсказок, значений по умолчанию основных параметров - ВНИМАНИЕ! - перезаписывает все существующие значения
                for (int i = 0; i < AddableParameterDatas.Count(); i++)
                {
                    formula = null;
                    description = null;
                    value = null;

                    switch (i)
                    {
                        case 0:
                            value = 1;
                            break;

                        case 1:
                            formula = $@"not({AddableParameterDatas[0].DefName})";
                            break;

                        case 2:
                            value = 1;
                            description = FamilyParameterDescriptions.OutOfItem //...НЕ в состве...
                                .Replace(".1.", Default.ParametersPrefix.Substring(0,1).ToLower() + Default.ParametersPrefix.Substring(1))
                                .Replace(".2.", Default.ParametersSuffix)
                                .Replace(".3.", $@"""{Default.ParametersPrefix}""");
                            break;

                        case 3:
                            value = 0;
                            break;
                        case 4:
                            break;
                        case 5:
                            value = Default.IdentName;
                            break;

                        case 6:
                            formula = "\"===\"";
                            break;

                        case 7:
                            formula = $@"if({AddableParameterDatas[0].DefName}, {AddableParameterDatas[4].DefName}, ""<Не используется>"")";
                            break;

                        case 8:
                            formula = $@"if(Это ИЗДЕЛИЕ, {AddableParameterDatas[5].DefName}, """")";
                            break;

                        case 9:
                            break;

                        case 10:
                            value = Default.IdentNamePart;
                            break;

                        case 11:
                            formula = $@"if(and({AddableParameterDatas[0].DefName}, {AddableParameterDatas[2].DefName}), 
                                         if({AddableParameterDatas[3].DefName}, """",{AddableParameterDatas[9].DefName}), {AddableParameterDatas[7].DefName})";
                            break;

                        case 12:
                            formula = $@"if(and({AddableParameterDatas[0].DefName}, {AddableParameterDatas[2].DefName}), 
                                         if({AddableParameterDatas[3].DefName}, ""_"",{AddableParameterDatas[10].DefName}), {AddableParameterDatas[8].DefName})";
                            break;

                        case 13:
                            formula = "\"===\"";
                            break;

                        case 14:
                            break;

                        case 15:
                            value = Default.IdentNameConstruction;
                            break;

                        case 16:
                            formula = $@"if({AddableParameterDatas[1].DefName}, {AddableParameterDatas[4].DefName}, {AddableParameterDatas[14].DefName})";
                            break;

                        case 17:
                            formula = $@"if({AddableParameterDatas[1].DefName}, {AddableParameterDatas[5].DefName}, {AddableParameterDatas[15].DefName})";
                            break;

                        case 18:
                            break;

                        case 19:
                            value = Default.IdentNamePart;
                            break;

                        case 20:
                            formula = $@"if(and({AddableParameterDatas[1].DefName}, {AddableParameterDatas[2].DefName}), 
                                         if({AddableParameterDatas[3].DefName}, """", 
                                            {AddableParameterDatas[18].DefName}), {AddableParameterDatas[16].DefName})";
                            break;

                        case 21:
                            formula = $@"if(and({AddableParameterDatas[1].DefName}, {AddableParameterDatas[2].DefName}), 
                                         if({AddableParameterDatas[3].DefName}, """", 
                                            {AddableParameterDatas[19].DefName}), {AddableParameterDatas[17].DefName})";
                            break;

                        case 22:
                            formula = "\"===\"";
                            break;

                        //Параметры, отвечающие за назначение главной детали изделия/конструкции - пропускаются,
                        //логика работы этих параметров определяется в каждом случае индивидуально.
                        case 23:
                            continue;
                        case 24:
                            formula = "\"===\"";
                            break;
                        case 25:
                        case 26:
                            continue;

                        case 27:
                            formula = "\"===\"";
                            break;

                        case 28:
                            value = Default.MarkItem;
                            break;

                        case 29:
                            value = Default.MarkPart;
                            break;

                        case 30:
                            formula = $@"if({AddableParameterDatas[0].DefName}, if({AddableParameterDatas[2].DefName}, 
                                         if({AddableParameterDatas[3].DefName}, """", {AddableParameterDatas[29].DefName}), 
                                            {AddableParameterDatas[28].DefName}), ""<Не используется>"")";
                            break;

                        case 31:
                            formula = "\"===\"";
                            break;

                        case 32:
                            value = Default.MarkConstruction;
                            break;

                        case 33:
                            value = Default.MarkPart;
                            break;

                        case 34:
                            formula = $@"if(and({AddableParameterDatas[1].DefName}, {AddableParameterDatas[2].DefName}), 
                                            {AddableParameterDatas[33].DefName}, {AddableParameterDatas[32].DefName})";
                            break;
                    }

                    _fm.SetFormula(AddableParameterDatas[i].FamParameter, formula);
                    if (!string.IsNullOrEmpty(description)) _fm.SetDescription(AddableParameterDatas[i].FamParameter, description);
                    if (value != null)
                    {
                        switch (AddableParameterDatas[i].ParType)
                        {
                            case ParameterType.Text: _fm.Set(AddableParameterDatas[i].FamParameter, (string)value); break;
                            case ParameterType.YesNo: _fm.Set(AddableParameterDatas[i].FamParameter, (int)value); break;
                        }
                    }
                }

                //Взаимосвязь параметров с выбранным элементом (ассоциация)
                foreach (Element selectedElem in _selectedElems)
                    foreach (AddableParameterData data in AddableParameterDatas)
                    {
                        try 
                        { 
                            Parameter elemPar = selectedElem.get_Parameter(data.AssociateGuid); 
                            _fm.AssociateElementParameterToFamilyParameter(elemPar, data.FamParameter);
                        }
                        catch { continue; }
                    }

                //Установление значения "Тим элемента КМ" 6
                foreach (Element selectedElem in _selectedElems)
                {
                    Parameter typeKMPar = selectedElem.get_Parameter(Guid.Parse(ADSK_Data_ElemTypeKM));
                    if (typeKMPar != null && !typeKMPar.IsReadOnly) typeKMPar.Set(
                        selectedElem.get_Parameter(Guid.Parse(p_Amount)) != null ? 60 : 6
                        );
                }
                
                tx.Commit();
            }

            return Result.Succeeded;
        }

#if R2023 || R2024 || R2025
        private FamilyParameter GetOrCreateFamilyParameter(string parName, ForgeTypeId groupTypeId, ForgeTypeId specTypeId, bool isIntance)
        {
            if (_existParNames.Contains(parName)) return _fm.get_Parameter(parName);
            else return _fm.AddParameter(parName, groupTypeId, specTypeId, true);
        }
#else
        private FamilyParameter GetOrCreateFamilyParameter(string inputStr, BuiltInParameterGroup parGroup, ParameterType parType, bool isIntance)
        {
            if (Guid.TryParse(inputStr, out _))
            {
                FamilyParameterData fpd = FamilyStandardParameters.GetFPDOfGuid(inputStr, isIntance);
                if (_existParNames.Contains(fpd.ExternalDefinition.Name)) return _fm.get_Parameter(fpd.ExternalDefinition);
                else return _fm.AddParameter(fpd.ExternalDefinition, parGroup, isIntance);
            }
            else
            {
                if (_existParNames.Contains(inputStr)) return _fm.get_Parameter(inputStr);
                else return _fm.AddParameter(inputStr, parGroup, parType, isIntance);
            }
            
        }
#endif

    }
};


