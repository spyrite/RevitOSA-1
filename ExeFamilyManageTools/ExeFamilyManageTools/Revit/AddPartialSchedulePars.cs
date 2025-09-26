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
        public static readonly Dictionary<string, Guid> ParameterPartNames = new Dictionary<string, Guid>
        {
            { "_НЕ в составе <...>", Guid.Empty }, //0
            { "_НЕ в составе <...>_Примитив", Guid.Empty }, //1
            { "_Обозначение изделия.Ручн", Guid.Empty }, //2
            { "_Обозначение изделия", new Guid("a1b2ab58-d5e7-45bf-b811-2611101d7d4c") }, //3
            { "_Наименование изделия.Ручн", Guid.Empty }, //4
            { "_Наименование изделия", new Guid("9e7310f9-6100-41d4-aba0-df76a5b7f32b") }, //5
            { "_Обозначение конструкции.Ручн", Guid.Empty }, //6
            { "_Обозначение конструкции", new Guid("5b4cdc84-360d-4dde-b0fb-60c8a26d9043") }, //7
            { "_Наименование конструкции.Ручн", Guid.Empty }, //8
            { "_Наименование конструкции", new Guid("8041b079-cbc7-478a-90bc-4bdcfbf29f7e") }, //9
            { "_Главная деталь изделия", new Guid("7b011a82-6ead-45ee-a188-7a7721dfb452") }, //10
            { "_Главная деталь конструкции", new Guid("8df083dd-dcf5-410c-b984-f3e38f4d4314") }, //11
            { "_Марка изделия.Ручн", Guid.Empty }, //12
            { "_Марка изделия", new Guid("92ae0425-031b-40a9-8904-023f7389963b") }, //13
            { "_Марка конструкции.Ручн", Guid.Empty }, //14
            { "_Марка конструкции", new Guid("5d369dfb-17a2-4ae2-a1a1-bdfc33ba7405") }, //15
        };

        public static readonly List<object> ParameterNames = new List<object>
        {
            "Это ИЗДЕЛИЕ", //0
            "Это КОНСТРУКЦИЯ", //0
            new Guid("a1b2ab58-d5e7-45bf-b811-2611101d7d4c"), //2 Обозначение изделия
            new Guid("9e7310f9-6100-41d4-aba0-df76a5b7f32b"), //3 Наименование изделия
            new Guid("5b4cdc84-360d-4dde-b0fb-60c8a26d9043"), //4 Обозначение конструкции
            new Guid("8041b079-cbc7-478a-90bc-4bdcfbf29f7e"), //5 Наименование конструкции
            new Guid("7b011a82-6ead-45ee-a188-7a7721dfb452"), //6 Главная деталь изделия
            new Guid("8df083dd-dcf5-410c-b984-f3e38f4d4314"), //7 Главная деталь конструкции
            new Guid("92ae0425-031b-40a9-8904-023f7389963b"), //8 Марка изделия
            new Guid("5d369dfb-17a2-4ae2-a1a1-bdfc33ba7405"), //9 Марка конструкции
        };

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

        private List<FamilyParameter> _addedParameters;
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

            if (new InputPrefixView().ShowDialog() != true) return Result.Cancelled;
            if (string.IsNullOrEmpty(Default.ParametersPrefix) || string.IsNullOrEmpty(Default.ParametersSuffix))
            {
                message = "Не определен префикс или суффикс параметров. Команда отменена.";
                return Result.Cancelled;
            }

            _fm = inputData.Doc.FamilyManager;
            _existParNames = [.. _fm.GetParameters().Select(p => p.Definition.Name)];
            _addableParNames = [.. ParameterPartNames.Keys.Select(part => Default.ParametersPrefix + part.Replace("<...>", Default.ParametersSuffix))];
            _addedParameters = [];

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
                        case int when i < 2:

#if R2023 || R2024 || R2025
                            groupTypeId = GroupTypeId.CouplerArray;
                            specTypeId = SpecTypeId.Boolean.YesNo;
#else
                            parGroup = BuiltInParameterGroup.PG_COUPLER_ARRAY;
                            parType = ParameterType.YesNo;
#endif
                            break;
                        case int when i > 1 & i < 10:

#if R2023 || R2024 || R2025
                            groupTypeId = GroupTypeId.Text;
                            specTypeId = SpecTypeId.String.Text;
#else
                            parGroup = BuiltInParameterGroup.PG_TEXT;
                            parType = ParameterType.Text;
#endif
                            break;
                        case int when i > 9 & i < 12:
#if R2023 || R2024 || R2025
                            groupTypeId = GroupTypeId.Data;
                            specTypeId = SpecTypeId.Boolean.YesNo;
#else
                            parGroup = BuiltInParameterGroup.PG_DATA;
                            parType = ParameterType.YesNo;
#endif
                            break;
                        case int when i > 11:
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
                FamilyParameter sourcePar = null;

                //Редактирование формул, подсказок основных параметров - ВНИМАНИЕ! - перезаписывает все существующие значения
                for (int i = 0; i < _addedParameters.Count(); i++)
                {
                    formula = null;
                    description = null;

                    switch (i)
                    {
                        case 0:
                            description = FamilyParameterDescriptions.OutOfItem
                                .Replace(".1.", Default.ParametersPrefix.Substring(0,1).ToLower() + Default.ParametersPrefix.Substring(1))
                                .Replace(".2.", Default.ParametersSuffix)
                                .Replace(".3.", $@"""{Default.ParametersPrefix}""");
                            break;

                        case 3:
                            sourcePar = _fm.get_Parameter(Guid.Parse(OLP_Identity_SheetReferenceItem)); // ADSK_Обозначение изделия
                            if (sourcePar != null)
                                formula = $@"if({_addedParameters[0].Definition.Name}, if({_addedParameters[1].Definition.Name}, """", " +
                                        $"{_addedParameters[2].Definition.Name}), {sourcePar.Definition.Name})";
                            break;

                        case 5:
                            sourcePar = _fm.get_Parameter(Guid.Parse(OLP_Identity_NameItem)); // ADSK_Наименование изделия
                            if (sourcePar != null)
                                formula = $@"if({_addedParameters[0].Definition.Name}, if({_addedParameters[1].Definition.Name}, ""_"", " +
                                    $"{_addedParameters[4].Definition.Name}), {sourcePar.Definition.Name})";
                            break;

                        case 7:
                            sourcePar = _fm.get_Parameter(Guid.Parse(OLP_Identity_SheetReferenceConstr)); // ADSK_Обозначение конструкции
                            if (sourcePar != null)
                                formula = $@"if({_addedParameters[0].Definition.Name}, if({_addedParameters[1].Definition.Name}, """", " +
                                    $"{_addedParameters[6].Definition.Name}), {sourcePar.Definition.Name})";
                            break;

                        case 9:
                            sourcePar = _fm.get_Parameter(Guid.Parse(OLP_Identity_NameConstr)); // ADSK_Наименование конструкции
                            if (sourcePar != null)
                                formula = $@"if({_addedParameters[0].Definition.Name}, if({_addedParameters[1].Definition.Name}, """", " +
                                    $"{_addedParameters[8].Definition.Name}), {sourcePar.Definition.Name})";
                            break;

                        case 10:
                        case 11:
                            continue;

                        case 13:
                            sourcePar = _fm.get_Parameter(Guid.Parse(p_Mark_Item)); // ADSK_Марка изделия
                            if (sourcePar != null)
                                formula = $@"if({_addedParameters[0].Definition.Name}, if({_addedParameters[1].Definition.Name}, """", " +
                                    $"{_addedParameters[12].Definition.Name}), {sourcePar.Definition.Name})";
                            break;

                        case 15:
                            sourcePar = _fm.get_Parameter(Guid.Parse(p_Mark_Construction)); // ADSK_Марка конструкции
                            if (sourcePar != null)
                                formula = $@"if({_addedParameters[0].Definition.Name}, " +
                                    $"{_addedParameters[14].Definition.Name}, {sourcePar.Definition.Name})";
                            break;
                    }

                    _fm.SetFormula(_addedParameters[i], formula);
                    _fm.SetDescription(_addedParameters[i], description);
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
                    if (typeKMPar != null && !typeKMPar.IsReadOnly) typeKMPar.Set(6);
                }
                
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
        private FamilyParameter GetOrCreateFamilyParameter(string parName, BuiltInParameterGroup parGroup, ParameterType parType, bool isIntance)
        {
            if (_existParNames.Contains(parName)) return _fm.get_Parameter(parName);
            else return _fm.AddParameter(parName, parGroup, parType, true);
        }
#endif

    }
};


