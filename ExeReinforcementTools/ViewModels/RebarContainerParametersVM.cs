using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RevitOSA.ExeReinforcementTools.Properties;

using ReinfSettings = RevitOSA.CoreSettings.Properties.Reinforcement;

namespace RevitOSA.ExeReinforcementTools.ViewModels
{
    public class RebarContainerParametersVM : BindableBase
    {
        private string _mark;
        public string Mark { get => _mark; set { if (SetProperty(ref _mark, value)) { ReinfSettings.Default.container_Mark = value;  } } }

        private string _name;
        public string Name { get => _name; set { if (SetProperty(ref _name, value)) { ReinfSettings.Default.container_Name = value; } } }

        private string _partition;
        public string Partition { get => _partition; set { if (SetProperty(ref _partition, value)) { ReinfSettings.Default.container_PartitionName = value; } } }

        private string _typeName;
        public string TypeName { get => _typeName; set { if (SetProperty(ref _typeName, value)) { ReinfSettings.Default.container_TypeName = value; } } }

        private bool _keepSourceRebars;
        public bool KeepSourceRebars { get => _keepSourceRebars; set { if (SetProperty(ref _keepSourceRebars, value)) { ReinfSettings.Default.container_KeepSourceRebars = value; } } }

        public RebarContainerParametersVM ()
        {
            _mark = ReinfSettings.Default.container_Mark;
            _name = ReinfSettings.Default.container_Name;
            _partition = ReinfSettings.Default.container_PartitionName;
            _typeName = ReinfSettings.Default.container_TypeName;
            _keepSourceRebars = ReinfSettings.Default.container_KeepSourceRebars;
        }
    }
}
