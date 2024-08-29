using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeFamilyManageTools.Models
{
    public class FamilyFileModel : BindableBase
    {
        //Свойства
        private string _fileName;
        public string FileName 
        { 
            get => _fileName;
            set
            {
                SetProperty(ref _fileName, value);
            }
        }

        private string _path;
        public string Path
        {
            get => _path;
            set
            {
                SetProperty(ref _path, value);
            }
        }

        private string _status;
        public string Status
        {
            get => _status;
            set
            {
                SetProperty(ref _status, value);
            }
        }

        //Конструкторы
        public FamilyFileModel()
        {

        }
    }
}
