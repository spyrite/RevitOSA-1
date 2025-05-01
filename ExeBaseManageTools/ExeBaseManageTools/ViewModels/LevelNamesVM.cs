using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Prism.Commands;
using Prism.Mvvm;
using Revit.Async;
using RevitOSA.ExeBaseManageTools.Revit;

namespace RevitOSA.ExeBaseManageTools.ViewModels
{
    public class LevelNamesVM : BindableBase
    {
        //Сведения
        public string ProjectName { get => LevelNames.Doc.Title; }
        public string UserName { get => LevelNames.App.Username; }


        private string _startN;
        public string StartWith
        {
            get => _startN;
            set
            {
                if (SetProperty(ref _startN, value))
                {
                    if (int.TryParse(_startN, out int numValue))
                    {
                        Properties.LevelNames.Default.StartN = numValue;
                        Properties.LevelNames.Default.AllowN = true;
                    }

                    else
                        Properties.LevelNames.Default.AllowN = false;

                    Properties.LevelNames.Default.Save();
                }
            }
        }

        private string _prefix;
        public string Prefix
        {
            get => _prefix;
            set
            {
                if (SetProperty(ref _prefix, value))
                {
                    Properties.LevelNames.Default.Prefix = _prefix.Trim();
                    Properties.LevelNames.Default.Save();
                }
            }
        }

        private string _suffix;
        public string Suffix
        {
            get => _suffix;
            set
            {
                if (SetProperty(ref _suffix, value))
                {
                    Properties.LevelNames.Default.Suffix = _suffix.Trim();
                    Properties.LevelNames.Default.Save();
                }
            }
        }

        private bool _withWhiteSpace;
        public bool WithWhiteSpace
        {
            get => _withWhiteSpace;
            set
            {
                if (SetProperty(ref _withWhiteSpace, value))
                {
                    Properties.LevelNames.Default.WhiteSpace = _withWhiteSpace;
                    Properties.LevelNames.Default.Save();
                }
            }
        }

        private char _decimalSeparator;
        public char DecimalSeparator 
        { 
            get => _decimalSeparator;
            set 
            { 
                if (SetProperty(ref _decimalSeparator, value))
                {
                    Properties.LevelNames.Default.DecimalSeparator = _decimalSeparator;
                    Properties.LevelNames.Default.Save();
                }
            }
        }

        public LevelNamesVM() 
        {
            _prefix = Properties.LevelNames.Default.Prefix;
            _suffix = Properties.LevelNames.Default.Suffix;
            _decimalSeparator = Properties.LevelNames.Default.DecimalSeparator;

            if (Properties.LevelNames.Default.AllowN)
            {
                _startN = Properties.LevelNames.Default.StartN.ToString();
                _withWhiteSpace = Properties.LevelNames.Default.WhiteSpace;
            }
            else
            {
                _startN = string.Empty;
                _withWhiteSpace = false;
            }
        }

        public ICommand UpdateElevationNameForLevelsCommand { get => new DelegateCommand(UpdateElevationNameForLevels); }
        private async void UpdateElevationNameForLevels()
        {
            try { await RevitTask.RunAsync((uiapp) => { LevelNames.UpdateElevationNameForLevels(); }); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        public ICommand RenameLevelsCommand { get => new DelegateCommand(RenameLevels); }
        private async void RenameLevels()
        {
            try { await RevitTask.RunAsync((uiapp) => { LevelNames.RenameLevels(); }); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }
    }
}
