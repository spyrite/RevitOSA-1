using Autodesk.Revit.DB;
using Prism.Commands;
using Prism.Mvvm;
using Revit.Async;
using RevitOSA.ExeProjectTools.Revit;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace RevitOSA.ExeProjectTools.ViewModels
{
    public class ReplaceFamilyByFamilyVM : BindableBase
    {
        //Константы
        const string helpURL = "https://docs.google.com/document/u/0/";
        public string ProjectName { get => ReplaceFamilyByFamily.Doc.Title; }
        public string UserName { get => ReplaceFamilyByFamily.App.Username; }
        public Dictionary<string, BuiltInCategory> AvailableCategories
        { 
            get => new Dictionary<string, BuiltInCategory>()
            {
                { "Элементы узлов", BuiltInCategory.OST_DetailComponents },
                { "Обобщенные модели", BuiltInCategory.OST_GenericModel },
                { "Каркас несущий", BuiltInCategory.OST_StructuralFraming },
                { "Несущие колонны", BuiltInCategory.OST_StructuralColumns },
                { "Стены", BuiltInCategory.OST_Walls },
            };
        }
 

        //Свойства
        private BuiltInCategory _selectedCategory;
        public BuiltInCategory SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                if (SetProperty(ref _selectedCategory, value))
                {
                    AvailableFamilies = new FilteredElementCollector(ReplaceFamilyByFamily.Doc)
                        .OfClass(typeof(Family))
                        .Cast<Family>()
                        .Where(f => f.FamilyCategory.Id.IntegerValue == (int)value)
                        .OrderBy(f => f.Name).ToDictionary(fam => fam.Name, fam => fam.Id.IntegerValue);
                    Properties.ReplaceFamilyByFamily.Default.SelectedCategory = (int)value;
                    Properties.ReplaceFamilyByFamily.Default.Save();
                }
            }
        }

        private int _selectedFamily;
        public int SelectedFamily
        {
            get => _selectedFamily;
            set
            {
                if (SetProperty(ref _selectedFamily, value))
                {
                    AvailableSyms = new FilteredElementCollector(ReplaceFamilyByFamily.Doc)
                        .OfClass(typeof(FamilySymbol))
                        .WherePasses(new FamilySymbolFilter(new ElementId(value)))
                        .Cast<FamilySymbol>()
                        .OrderBy(s => s.Name).ToDictionary(sym => sym.Name, sym => sym.Id.IntegerValue);
                    SelectedSym = AvailableSyms.Values.FirstOrDefault();
                    Properties.ReplaceFamilyByFamily.Default.SelectedFamily = value;
                    Properties.ReplaceFamilyByFamily.Default.Save();
                }
            }
        }

        private int _selectedSym;
        public int SelectedSym
        {
            get => _selectedSym;
            set
            {
                if (SetProperty(ref _selectedSym, value))
                {
                    Properties.ReplaceFamilyByFamily.Default.SelectedSym = value;
                    Properties.ReplaceFamilyByFamily.Default.Save();
                }
            }
                
        }

        private Dictionary<string, int> _availableFamilies;
        public Dictionary<string, int> AvailableFamilies
        {
            get => _availableFamilies;
            set => SetProperty(ref _availableFamilies, value);
        }

        private Dictionary<string, int> _availableSyms;
        public Dictionary<string, int> AvailableSyms
        {
            get => _availableSyms;
            set => SetProperty(ref _availableSyms, value);
        }

        private int _selectedInstancesLimit;
        public int SelectedInstancesLimit
        {
            get => _selectedInstancesLimit;
            set
            {
                if (SetProperty(ref _selectedInstancesLimit, value))
                {
                    Properties.ReplaceFamilyByFamily.Default.SelectedInstancesLimit = value;
                    Properties.ReplaceFamilyByFamily.Default.Save();
                }
            }
        }


        //Конструктор
        public ReplaceFamilyByFamilyVM()
        {
            _selectedCategory = (BuiltInCategory)Properties.ReplaceFamilyByFamily.Default.SelectedCategory;
            _availableFamilies = new FilteredElementCollector(ReplaceFamilyByFamily.Doc)
                        .OfClass(typeof(Family))
                        .Cast<Family>()
                        .Where(f => f.FamilyCategory.Id.IntegerValue == (int)_selectedCategory)
                        .GroupBy(f => f.Name)
                        .Select(f => f.First())
                        .OrderBy(f => f.Name).ToDictionary(fam => fam.Name, fam => fam.Id.IntegerValue);
            _selectedFamily = Properties.ReplaceFamilyByFamily.Default.SelectedFamily;
            if (_selectedFamily != -1)
            {
                _availableSyms = new FilteredElementCollector(ReplaceFamilyByFamily.Doc)
                        .OfClass(typeof(FamilySymbol))
                        .WherePasses(new FamilySymbolFilter(new ElementId(_selectedFamily)))
                        .Cast<FamilySymbol>()
                        .OrderBy(s => s.Name).ToDictionary(sym => sym.Name, sym => sym.Id.IntegerValue);
            }
            _selectedSym = Properties.ReplaceFamilyByFamily.Default.SelectedSym;
            _selectedInstancesLimit = Properties.ReplaceFamilyByFamily.Default.SelectedInstancesLimit;
        }


        //Команды
        private ICommand _helpOpen;
        public ICommand HelpOpen
        {
            get => _helpOpen ?? (_helpOpen = new DelegateCommand(() => { Process.Start(helpURL); }));
        }

        public ICommand ReplaceFamilyByFamilyForSelectedIdsCommand => new DelegateCommand(ReplaceFamilyByFamilyForSelectedIds);
        private async void ReplaceFamilyByFamilyForSelectedIds()
        {
            await RevitTask.RunAsync((uiApp) =>
            {
                try { ReplaceFamilyByFamily.ForSelectedIds(); }
                catch (Exception ex) { MessageBox.Show(ex.Message + "\n\n" + ex.StackTrace.ToString(), "Ошибка /n/n"); }

            });
        }

        public ICommand SelectFamInstancesCommand => new DelegateCommand(SelectFamInstances);
        private async void SelectFamInstances()
        {
            await RevitTask.RunAsync((uiApp) =>
            {
                try { ReplaceFamilyByFamily.SelectFamInstances(); }
                catch { }

            });
        }
        public ICommand FindSuperComponentsCommand => new DelegateCommand(FindSuperComponents);
        private async void FindSuperComponents()
        {
            await RevitTask.RunAsync((uiApp) =>
            {
                try { ReplaceFamilyByFamily.FindSuperComponents(); }
                catch (Exception ex) { MessageBox.Show(ex.Message + "\n\n" + ex.StackTrace.ToString(), "Ошибка /n/n"); }

            });
        }

    }
}
