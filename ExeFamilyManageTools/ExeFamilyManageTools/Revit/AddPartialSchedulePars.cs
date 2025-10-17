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
        //Словарь параметров, добавляемых в родительское семейство.
        //Ключ - имя параметра/GUID в родительском семейства,
        //значение - GUID параметра экземпляра вложенного семейства, с которым будет связан параметр родительского семейства.
        //"Guid.Empty" - взаимосвязь параметров устанавливаться не будет.
        public static readonly Dictionary<string, Guid> ParameterPartNames = new()
        {
            { "Это ИЗДЕЛИЕ", Guid.Empty }, //0
            { "Это КОНСТРУКЦИЯ", Guid.Empty }, //1
            { "_НЕ в составе <...>", Guid.Empty }, //2
            { "_НЕ в составе <...>_Примитив", Guid.Empty }, //3
            { p_Identity_SheetReference, Guid.Empty}, //4 Обозначение
            { p_Identity_Name, Guid.Empty }, //5 Наименование
            { OLP_Identity_SheetReferenceItem, Guid.Empty }, //6 Обозначение изделия
            { OLP_Identity_NameItem, Guid.Empty }, //7 Наименование изделия
            { "_Обозначение изделия.Ручн", Guid.Empty }, //8
            { "_Обозначение изделия", Guid.Parse(OLP_Identity_SheetReferenceItem) }, //9
            { "_Наименование изделия.Ручн", Guid.Empty }, //10
			{ "_Наименование изделия", Guid.Parse(OLP_Identity_NameItem) }, //11
            { "Обозначение конструкции.Ручн", Guid.Empty }, //12
			{ "Наименование конструкции.Ручн", Guid.Empty }, //13
            { OLP_Identity_SheetReferenceConstr, Guid.Empty }, //14 Обозначение конструкции
            { OLP_Identity_NameConstr, Guid.Empty }, //15 Наименование конструкции
            { "_Обозначение конструкции.Ручн", Guid.Empty }, //16
            { "_Обозначение конструкции", Guid.Parse(OLP_Identity_SheetReferenceConstr) }, //17
            { "_Наименование конструкции.Ручн", Guid.Empty }, //18
            { "_Наименование конструкции", Guid.Parse(OLP_Identity_NameConstr) }, //19
            { "_Главная деталь изделия", Guid.Parse(ADSK_Identity_MainItemElement) }, //20
            { p_Identity_MainElement, Guid.Empty }, //21 Главная деталь конструкции
            { "_Главная деталь конструкции", Guid.Parse(p_Identity_MainElement) }, //22
            { p_Mark_Item, Guid.Empty }, //23 Марка изделия
            { "_Марка изделия.Ручн", Guid.Empty }, //24
            { "_Марка изделия", Guid.Parse(p_Mark_Item) }, //25
            { p_Mark_Construction, Guid.Empty }, //26 Марка конструкции
            { "_Марка конструкции.Ручн", Guid.Empty }, //27
            { "_Марка конструкции", Guid.Parse(p_Mark_Construction) }, //28
        };

        /*public static readonly List<string> ParameterNames =
        [
            "Это ИЗДЕЛИЕ", //0
            "Это КОНСТРУКЦИЯ", //1
            "a1b2ab58-d5e7-45bf-b811-2611101d7d4c", //2 Обозначение изделия
            "9e7310f9-6100-41d4-aba0-df76a5b7f32b", //3 Наименование изделия
            "5b4cdc84-360d-4dde-b0fb-60c8a26d9043", //4 Обозначение конструкции
            "8041b079-cbc7-478a-90bc-4bdcfbf29f7e", //5 Наименование конструкции
            //new Guid("7b011a82-6ead-45ee-a188-7a7721dfb452"), // Главная деталь изделия
            "8df083dd-dcf5-410c-b984-f3e38f4d4314", //6 Главная деталь конструкции
            "92ae0425-031b-40a9-8904-023f7389963b", //7 Марка изделия
            "5d369dfb-17a2-4ae2-a1a1-bdfc33ba7405", //8 Марка конструкции
        ];*/

        public static readonly List<string> ParameterListSepartorNames =
        [
            "=== О/Н изделия ===", //0
            "=== О/Н конструкции ===", //1
            "=== Главная деталь изделия ===", //2
            "=== Главная деталь конструкции ===", //3
            "=== Марка изделия ===", //4
            "=== Марка конструкции ===", //5
        ];

        private List<string> _existParNames;
        private List<string> _addableParNames;
        //private List<string> _failedParNames;

        private FamilyManager _fm;

        private List<FamilyParameter> _existParameters;
        private List<FamilyParameter> _addedParameters;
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
            _addableParNames = [.. ParameterPartNames.Keys
                .Select(part => (part.StartsWith("_") ? Default.ParametersPrefix : string.Empty) + part.Replace("<...>", Default.ParametersSuffix))];
            _addedParameters = [];
            _reorderedParameters = [];

            using (Transaction tx = new(inputData.Doc, "RevitOSA: Добавление параметров для отдельного специфицирования элемента"))
            {
                tx.Start();

#if R2023 || R2024 || R2025
                ForgeTypeId groupTypeId = GroupTypeId.General;
                ForgeTypeId specTypeId = SpecTypeId.String.Text;
#else 
                BuiltInParameterGroup parGroup = BuiltInParameterGroup.PG_GENERAL;
                ParameterType parType = ParameterType.Text;
#endif

                //Добавление основных параметров, если они ещё не добавлены
                for (int i = 0; i < _addableParNames.Count(); i++)
                {
                    switch (i)
                    {
                        case int when i < 4:

#if R2023 || R2024 || R2025
                            groupTypeId = GroupTypeId.CouplerArray;
                            specTypeId = SpecTypeId.Boolean.YesNo;
#else
                            parGroup = BuiltInParameterGroup.PG_COUPLER_ARRAY;
                            parType = ParameterType.YesNo;
#endif
                            break;
                        case int when i > 3 & i < 20:

#if R2023 || R2024 || R2025
                            groupTypeId = GroupTypeId.Text;
                            specTypeId = SpecTypeId.String.Text;
#else
                            parGroup = BuiltInParameterGroup.PG_TEXT;
                            parType = ParameterType.Text;
#endif
                            break;
                        case int when i > 19 & i < 23:
#if R2023 || R2024 || R2025
                            groupTypeId = GroupTypeId.Data;
                            specTypeId = SpecTypeId.Boolean.YesNo;
#else
                            parGroup = BuiltInParameterGroup.PG_DATA;
                            parType = ParameterType.YesNo;
#endif
                            break;
                        case int when i > 22:
#if R2023 || R2024 || R2025
                            groupTypeId = GroupTypeId.IdentityData;
                            specTypeId = SpecTypeId.String.Text;
#else
                            parGroup = BuiltInParameterGroup.PG_IDENTITY_DATA;
                            parType = ParameterType.Text;
#endif
                            break;
                    }

#if R2023 || R2024 || R2025
                    _addedParameters.Add(GetOrCreateFamilyParameter(_addableParNames[i], groupTypeId, specTypeId, true));
#else
                    _addedParameters.Add(GetOrCreateFamilyParameter(_addableParNames[i], parGroup, parType, true));
#endif
                }

                string formula;
                string description;
                string value;

                //Редактирование формул, подсказок, значений по умолчанию основных параметров - ВНИМАНИЕ! - перезаписывает все существующие значения
                for (int i = 0; i < _addedParameters.Count(); i++)
                {
                    formula = null;
                    description = null;
                    value = null;

                    switch (i)
                    {
                        case 0:
                            break;

                        case 1:
                            formula = $@"not({_addedParameters[0].Definition.Name})";
                            break;

                        case 2:
                            description = FamilyParameterDescriptions.OutOfItem //...НЕ в состве...
                                .Replace(".1.", Default.ParametersPrefix.Substring(0,1).ToLower() + Default.ParametersPrefix.Substring(1))
                                .Replace(".2.", Default.ParametersSuffix)
                                .Replace(".3.", $@"""{Default.ParametersPrefix}""");
                            break;

                        case 3:
                        case 4:
                            break;
                        case 5:
                            value = Default.IdentName;
                            break;

                        case 6:
                            formula = $@"if({_addedParameters[0].Definition.Name}, {_addedParameters[4].Definition.Name}, ""<Не используется>"")";
                            break;

                        case 7:
                            formula = $@"if(Это ИЗДЕЛИЕ, {_addedParameters[5].Definition.Name}, """")";
                            break;

                        case 8:
                            break;

                        case 9:
                            formula = $@"if(and({_addedParameters[0].Definition.Name}, {_addedParameters[2].Definition.Name}), 
                                         if({_addedParameters[3].Definition.Name}, """",{_addedParameters[8].Definition.Name}), {_addedParameters[6].Definition.Name})";
                            break;

                        case 10:
                            value = Default.IdentNamePart;
                            break;

                        case 11:
                            formula = $@"if(and({_addedParameters[0].Definition.Name}, {_addedParameters[2].Definition.Name}), 
                                         if({_addedParameters[3].Definition.Name}, ""_"",{_addedParameters[10].Definition.Name}), {_addedParameters[7].Definition.Name})";
                            break;

                        case 12:
                            break;
                        case 13:
                            value = Default.IdentNameConstruction;
                            break;

                        case 14:
                            formula = $@"if({_addedParameters[1].Definition.Name}, {_addedParameters[4].Definition.Name}, {_addedParameters[12].Definition.Name})";
                            break;

                        case 15:
                            formula = $@"if({_addedParameters[1].Definition.Name}, {_addedParameters[5].Definition.Name}, {_addedParameters[13].Definition.Name})";
                            break;

                        case 16:
                            break;

                        case 17:
                            formula = $@"if(and({_addedParameters[1].Definition.Name}, {_addedParameters[2].Definition.Name}), 
                                         if({_addedParameters[3].Definition.Name}, {_addedParameters[12].Definition.Name}, 
                                            {_addedParameters[16].Definition.Name}), {_addedParameters[14].Definition.Name})";
                            break;

                        case 18:
                            value = Default.IdentNamePart;
                            break;

                        case 19:
                            formula = $@"if(and({_addedParameters[1].Definition.Name}, {_addedParameters[2].Definition.Name}), 
                                         if({_addedParameters[3].Definition.Name}, {_addedParameters[13].Definition.Name}, 
                                            {_addedParameters[18].Definition.Name}), {_addedParameters[15].Definition.Name})";
                            break;

                        //Параметры, отвечающие за назначение главной детали изделия/конструкции - пропускаются,
                        //логика работы этих параметров определяется в каждом случае индивидуально.
                        case 20:
                        case 21:
                        case 22:
                            continue;

                        case 23:
                            value = Default.MarkItem;
                            break;

                        case 24:
                            value = Default.MarkPart;
                            break;

                        case 25:
                            formula = $@"if({_addedParameters[0].Definition.Name}, if({_addedParameters[2].Definition.Name}, 
                                         if({_addedParameters[3].Definition.Name}, """", {_addedParameters[24].Definition.Name}), 
                                            {_addedParameters[23].Definition.Name}), ""<Не используется>"")";
                            break;

                        case 26:
                            value = Default.MarkConstruction;
                            break;

                        case 27:
                            value = Default.MarkPart;
                            break;

                        case 28:
                            formula = $@"if(and({_addedParameters[1].Definition.Name}, {_addedParameters[2].Definition.Name}), 
                                            {_addedParameters[27].Definition.Name}, {_addedParameters[26].Definition.Name})";
                            break;
                    }

                    _fm.SetFormula(_addedParameters[i], formula);
                    if (!string.IsNullOrEmpty(description)) _fm.SetDescription(_addedParameters[i], description);
                    if (!string.IsNullOrEmpty(value) && _addedParameters[i].Definition.ParameterType == ParameterType.Text)
                        _fm.Set(_addedParameters[i], value);
                }

                //Взаимосвязь параметров с выбранным элементом (ассоциация)
                foreach (Element selectedElem in _selectedElems)
                    foreach (FamilyParameter fPar in _addedParameters)
                    {
                        try 
                        { 
                            Parameter elemPar = selectedElem.get_Parameter(ParameterPartNames[ParameterPartNames.Keys.ToList().Find(part => fPar.Definition.Name.Contains(part))]); 
                            _fm.AssociateElementParameterToFamilyParameter(elemPar, fPar);
                        }
                        catch { continue; }
                    }
                    
                //Добавление параметров - разделителей
                for (int i = 0; i < ParameterListSepartorNames.Count;  i++)
                {
                    string separatorName = ParameterListSepartorNames[i];
                    switch (i)
                    {
                        case int when i < 2:
                            parGroup = BuiltInParameterGroup.PG_TEXT;
                            break;
                        case int when i > 1 & i < 4:
                            parGroup = BuiltInParameterGroup.PG_DATA;
                            break;
                        case int when i > 3:
                            parGroup = BuiltInParameterGroup.PG_IDENTITY_DATA;
                            break;
                    }
                    FamilyParameter separator = GetOrCreateFamilyParameter(separatorName, parGroup, ParameterType.Text, true);
                    _fm.SetFormula(separator, "\"===\"");
                }

                //Установление значения "Тим элемента КМ" 6
                foreach (Element selectedElem in _selectedElems)
                {
                    Parameter typeKMPar = selectedElem.get_Parameter(new Guid("e44ced8e-6502-4492-90ed-a9277be479db"));
                    if (typeKMPar != null && !typeKMPar.IsReadOnly) typeKMPar.Set(
                        selectedElem.get_Parameter(new Guid("8d057bb3-6ccd-4655-9165-55526691fe3a")) != null ? 60 : 6
                        );
                }

                //СОРТИРОВКА???
                
                
                tx.Commit();
            }

            //if (_failedParNames.Any()) MessageBox.Show("Не удалось добавить следующие параметры:\n" + _failedParNames);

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


