using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeProjectTools.ViewModels
{
    public class ProgressBarVM : BindableBase
    {
        private string _operationName;
        public string OperationName { get => _operationName; set => SetProperty(ref _operationName, value); }

        private int _doneCount;
        public int DoneCount { get => _doneCount; set => SetProperty(ref _doneCount, value); }

        private int _totalCount;
        public int TotalCount { get => _totalCount; set => SetProperty(ref _totalCount, value); }
    }
}
