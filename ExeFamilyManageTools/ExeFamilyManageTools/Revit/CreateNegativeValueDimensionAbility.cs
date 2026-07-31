using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using Microsoft.VisualBasic;
using RevitOSA.CoreMain.Caching;
using RevitOSA.ExeFamilyManageTools.Customs;
using RevitOSA.ExeFamilyManageTools.Resources;
using RevitOSA.ExeFamilyManageTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using static RevitOSA.ExeFamilyManageTools.Properties.CreateNegativeValueDimensionAbility;
using static RevitOSA.ExeFamilyManageTools.Resources.Datas;

namespace RevitOSA.ExeFamilyManageTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class CreateNegativeValueDimensionAbility : IExternalCommand
    {
        private static List<AddableParameterData> _addableParameterDatas =
            [
                new AddableParameterData(AddableParameterDataMode.ForNegativeValueDim) { PartName = "<...>", AssociateGuid = Guid.Empty }, //0
                new AddableParameterData(AddableParameterDataMode.ForNegativeValueDim) { PartName = "<...>.Расч", AssociateGuid = Guid.Empty }, //1
                new AddableParameterData(AddableParameterDataMode.ForNegativeValueDim) { PartName = "<...>.Расч'", AssociateGuid = Guid.Empty }, //2
            ];

        private FamilyManager _fm;

        private List<FamilyParameter> _existParameters;
        private List<string> _existParNames;
        private List<FamilyParameter> _reorderedParameters;
        
        private static Dimension _selectedDim;
        private static Dimension _straightDim;
        private static Dimension _counterDim;

        private static List<ReferencePlane> _refPlanes;
        private ReferencePlane _startReferencePlane;
        private ReferencePlane _endReferencePlane;
        private ReferencePlane _counterEndReferencePlane;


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
                _selectedDim = inputData.SelectedElemIds.Count == 0
                ? (inputData.UISel.PickObject(Autodesk.Revit.UI.Selection.ObjectType.Element, new LinearDimensionSelectionFilter(),
                "Выберете размер для связи с параметром, который способен принимать отрицательные значения")?.GetElement(inputData.Doc) as Dimension)
                : inputData.SelectedElemIds.Select(id => inputData.Doc.GetElement(id))
                .First(elem => elem is Dimension && (elem as Dimension).DimensionShape == DimensionShape.Linear) as Dimension;
            }
            catch { return Result.Cancelled; }


            if (_selectedDim.References.Size != 2)
            {
                message = "Выбранный размер не может быть обработан - размер должен содержать только лишь один сегмент. Команда отменена.";
                return Result.Cancelled;
            }

            _refPlanes = [.. _selectedDim.References.Cast<Reference>().Select(r => inputData.Doc.GetElement(r.ElementId))
                .Where(elem => elem is ReferencePlane).Cast<ReferencePlane>() ];
            if (_refPlanes.Count != 2)
            {
                message = "Выбранный размер не может быть обработан - размер должен быть привязан к двум опорным плоскостям. Команда отменена.";
                return Result.Cancelled;
            }

            try
            {
                _startReferencePlane = inputData.UISel.PickObject(ObjectType.Element, new ReferencePlaneSelectionFilter(),
                "Выберете опорную плоскость относительно которой размер будет менять знак")?.GetElement(inputData.Doc) as ReferencePlane;
                _endReferencePlane = _refPlanes.Find(r => r.Id != _startReferencePlane.Id);
            }
            catch { return Result.Cancelled; }


            if (new CreateNegativeValueDimensionAbilityView().ShowDialog() != true) return Result.Cancelled;
            if (string.IsNullOrEmpty(Default.ParameterName) || string.IsNullOrEmpty(Default.ParameterName))
            {
                message = "Не определено имя параметра для связи с выбранным размером. Команда отменена.";
                return Result.Cancelled;
            }

            //Инициализация
            _fm = inputData.Doc.FamilyManager;
            _existParameters = [.. _fm.GetParameters()];
            _existParNames = [.. _existParameters.Select(p => p.Definition.Name)];
            _reorderedParameters = [.. _fm.GetParameters()];

            using (Transaction tx = new(inputData.Doc, "RevitOSA: Создание возможности ввода отрицательных значений для размера"))
            {
                tx.Start();

                //Добавление параметров, если они ещё не добавлены + сортировка по индексам
                BuiltInParameterGroup parGroup = BuiltInParameterGroup.INVALID;
                ParameterType parType = ParameterType.Length;
                int index = _existParameters.Count - 1;
                
                for (int i = 0; i < _addableParameterDatas.Count(); i++)
                {
                    switch (i)
                    {
                        case 0:
                            parGroup = (BuiltInParameterGroup)Default.ParameterGroup;
                            index = _existParameters.FindLastIndex(par => par.Definition.ParameterGroup == parGroup);
                            break;
                        case 1:
                        case 2:
                            index = _existParameters.FindLastIndex(par => par.Definition.ParameterGroup == parGroup);
                            break;

                    }

                    _addableParameterDatas[i].FamParameter = GetOrCreateFamilyParameter(_addableParameterDatas[i].FullName, parGroup, parType, true);
                    if (_existParNames.Contains(_addableParameterDatas[i].DefName))
                        _reorderedParameters.RemoveAt(_reorderedParameters.FindIndex(p => p.Definition.Name == _addableParameterDatas[i].DefName));
                    _reorderedParameters.Insert(index, _addableParameterDatas[i].FamParameter);
                }

                //Сортировка
                _fm.ReorderParameters(_reorderedParameters);

                //Редактирование формул, подсказок, значений по умолчанию основных параметров - ВНИМАНИЕ! - перезаписывает все существующие значения

                string formula;
                string description;
                double value;

                for (int i = 0; i < _addableParameterDatas.Count(); i++)
                {
                    formula = null;
                    description = null;
                    value = 0;

                    switch (i)
                    {
                        case 0:
                            description = FamilyParameterDescriptions.NegativeValue;
                            value = _selectedDim.Value == null ? 0 : (double)_selectedDim.Value;
                            break;
                        case 1:
                            formula = $@"if(0 = 1, 0, abs({_addableParameterDatas[0].DefName}))";
                            break;
                        case 2:
                            formula = $@"if({_addableParameterDatas[0].DefName} < 0, 2, 0) * {_addableParameterDatas[1].DefName}";
                            break;
                    }

                    
                    _fm.SetFormula(_addableParameterDatas[i].FamParameter, formula);
                    if (!string.IsNullOrEmpty(description)) _fm.SetDescription(_addableParameterDatas[i].FamParameter, description);
                    if (value != 0) _fm.Set(_addableParameterDatas[i].FamParameter, value);
                }

                //Создание контр-плоскости
                XYZ counterDir = _endReferencePlane.BubbleEnd.ProjectOnPlane(_startReferencePlane.GetPlane()) - _endReferencePlane.BubbleEnd;
                Transform movement = Transform.CreateTranslation(counterDir);
                _counterEndReferencePlane = inputData.Doc.FamilyCreate.NewReferencePlane(
                    movement.OfPoint(_endReferencePlane.BubbleEnd),
                    movement.OfPoint(_endReferencePlane.FreeEnd),
                    inputData.Doc.ActiveView.ViewDirection,
                    inputData.Doc.ActiveView);
                inputData.Doc.Regenerate();

                //Переопределение размеров
                movement = Transform.CreateTranslation(_selectedDim.Origin.Normalize() * 60/304.8 * inputData.Doc.ActiveView.Scale / 5 );
                _straightDim = inputData.Doc.FamilyCreate.NewDimension(inputData.Doc.ActiveView, _selectedDim.Curve as Line,
                    new List<Reference>() { _startReferencePlane.GetReference(), _counterEndReferencePlane.GetReference() }.ToReferenceArray());
                _counterDim = inputData.Doc.FamilyCreate.NewDimension(inputData.Doc.ActiveView, _selectedDim.Curve.CreateTransformed(movement) as Line,
                    new List<Reference>() { _endReferencePlane.GetReference(), _counterEndReferencePlane.GetReference() }.ToReferenceArray());
                inputData.Doc.Delete(_selectedDim.Id);

                //Взаимосвязь параметров с переопределенными размерами (ассоциация)
                _straightDim.FamilyLabel = _addableParameterDatas[1].FamParameter;
                _counterDim.FamilyLabel = _addableParameterDatas[2].FamParameter;


                tx.Commit();
            }

            return Result.Succeeded;
        }


        private class LinearDimensionSelectionFilter : ISelectionFilter
        {
            public bool AllowElement(Element elem) => elem is Dimension && (elem as Dimension).DimensionShape == DimensionShape.Linear;
            public bool AllowReference(Reference reference, XYZ position) => false;
        }

        private class ReferencePlaneSelectionFilter : ISelectionFilter
        {
            public bool AllowElement(Element elem) => _refPlanes.Select(r => r.Id).Contains(elem.Id);
            public bool AllowReference(Reference reference, XYZ position) => false;
        }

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
    }
}
