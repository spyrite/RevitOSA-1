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

namespace RevitOSA.ExeFamilyManageTools.Revit
{
    [Transaction (TransactionMode.Manual)]
    public class AddPartialSchedulePars : IExternalCommand
    {
        public static readonly Dictionary<string, Guid> ParameterPartNames = new Dictionary<string, Guid>
        {
            { "_НЕ в составе ", Guid.Empty }, //0
            { "_Обозначение изделия", new Guid("a1b2ab58-d5e7-45bf-b811-2611101d7d4c") }, //1
            { "_Наименование изделия", new Guid("9e7310f9-6100-41d4-aba0-df76a5b7f32b") }, //2 
            { "_Обозначение конструкции", new Guid("5b4cdc84-360d-4dde-b0fb-60c8a26d9043") }, //3
            { "_Наименование конструкции", new Guid("8041b079-cbc7-478a-90bc-4bdcfbf29f7e") }, //4
            { "_Главная деталь изделия", new Guid("7b011a82-6ead-45ee-a188-7a7721dfb452") }, //5
            { "_Главная деталь конструкции", new Guid("8df083dd-dcf5-410c-b984-f3e38f4d4314") }, //6
            { "_Марка изделия", new Guid("92ae0425-031b-40a9-8904-023f7389963b") }, //7
            { "_Марка конструкции", new Guid("5d369dfb-17a2-4ae2-a1a1-bdfc33ba7405") }, //8
        };

        private List<string> _existParNames;
        private List<string> _addableParNames;
        //private List<string> _failedParNames;

        private List<FamilyParameter> _addedParameters;
        private Element _selectedElem;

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
                _selectedElem = inputData.SelectedElemId == null
                ? inputData.Doc.GetElement( inputData.UISel.PickObject(Autodesk.Revit.UI.Selection.ObjectType.Element,
                "Выберете элемент, который будет специфицироваться отдельно от основного состава"))
                : inputData.Doc.GetElement(inputData.SelectedElemId);
            }
            catch { return Result.Cancelled; }

            if (new InputPrefixView().ShowDialog() != true) return Result.Cancelled;
            if (string.IsNullOrEmpty(Default.ParametersPrefix) || string.IsNullOrEmpty(Default.ParametersSuffix))
            {
                message = "Не определен префикс или суффикс параметров. Команда отменена.";
                return Result.Cancelled;
            }

            FamilyManager fm = inputData.Doc.FamilyManager;
            _existParNames = [.. fm.GetParameters().Select(p => p.Definition.Name)];
            _addableParNames = [.. ParameterPartNames.Keys.Select(part => Default.ParametersPrefix + part + 
            (part == ParameterPartNames.Keys.First() ? Default.ParametersSuffix : string.Empty))];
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

                for (int i = 0; i < _addableParNames.Count(); i++)
                {
                    switch (i)
                    {
                        case int when i == 0:
                            
#if R2023 || R2024 || R2025
                            groupTypeId = GroupTypeId.CouplerArray;
                            specTypeId = SpecTypeId.Boolean.YesNo;
#else
                            parGroup = BuiltInParameterGroup.PG_COUPLER_ARRAY;
                            parType = ParameterType.YesNo;
#endif
                            break;
                        case int when i > 0 & i < 5:
     
#if R2023 || R2024 || R2025
                            groupTypeId = GroupTypeId.Text;
                            specTypeId = SpecTypeId.String.Text;
#else
                            parGroup = BuiltInParameterGroup.PG_TEXT;
                            parType = ParameterType.Text;
#endif
                            break;
                        case int when i > 4 & i < 7:
#if R2023 || R2024 || R2025
                            groupTypeId = GroupTypeId.Data;
                            specTypeId = SpecTypeId.Boolean.YesNo;
#else
                            parGroup = BuiltInParameterGroup.PG_DATA;
                            parType = ParameterType.YesNo;
#endif
                            break;
                        case int when i > 6:
#if R2023 || R2024 || R2025
                            groupTypeId = GroupTypeId.IdentityData;
                            specTypeId = SpecTypeId.String.Text;
#else
                            parGroup = BuiltInParameterGroup.PG_IDENTITY_DATA;
                            parType = ParameterType.Text;
#endif
                            break;
                    }


                    if (_existParNames.Contains(_addableParNames[i]))
                        _addedParameters.Add(fm.get_Parameter(_addableParNames[i]));
                    else
#if R2023 || R2024 || R2025
                        _addedParameters.Add(fm.AddParameter(_addableParNames[i], groupTypeId, specTypeId, true));
#else
                        _addedParameters.Add(fm.AddParameter(_addableParNames[i], parGroup, parType, true));
#endif
                }

                foreach (FamilyParameter fPar in _addedParameters)
                {
                    try 
                    { 
                        Parameter elemPar = _selectedElem.get_Parameter(ParameterPartNames[ParameterPartNames.Keys.ToList().Find(part => fPar.Definition.Name.Contains(part))]); 
                        fm.AssociateElementParameterToFamilyParameter(elemPar, fPar);
                    }
                    catch { continue; }
                }
                    

                tx.Commit();
            }

            //if (_failedParNames.Any()) MessageBox.Show("Не удалось добавить следующие параметры:\n" + _failedParNames);

            return Result.Succeeded;
        }
    }
}
