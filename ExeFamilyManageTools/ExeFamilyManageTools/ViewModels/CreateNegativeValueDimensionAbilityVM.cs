using Autodesk.Revit.DB;
using Prism.Mvvm;
using RevitOSA.ExeFamilyManageTools.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using static RevitOSA.ExeFamilyManageTools.Properties.CreateNegativeValueDimensionAbility;

namespace RevitOSA.ExeFamilyManageTools.ViewModels
{
    public class CreateNegativeValueDimensionAbilityVM : BindableBase
    {
        //Свойства для ввода данных
        private string _parameterName;
        public string ParameterName 
        { 
            get => _parameterName; 
            set { SetProperty(ref _parameterName, value); Default.ParameterName = value; } 
        }

        private BuiltInParameterGroup _parameterGroup;
        public BuiltInParameterGroup ParameterGroup
        {
            get => _parameterGroup;
            set { SetProperty(ref _parameterGroup, value); Default.ParameterGroup = (int)value; }
        }

        public CreateNegativeValueDimensionAbilityVM() 
        {
            _parameterName = Default.ParameterName;
            try { _parameterGroup = (BuiltInParameterGroup)Default.ParameterGroup; }
            catch { _parameterGroup = BuiltInParameterGroup.INVALID; }
        }
    }
}
