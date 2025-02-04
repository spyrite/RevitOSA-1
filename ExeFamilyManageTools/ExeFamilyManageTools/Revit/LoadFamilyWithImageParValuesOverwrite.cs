using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RestSharp;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Parameter = Autodesk.Revit.DB.Parameter;

# if R2019 || R2020 || R2021
using ParameterType = Autodesk.Revit.DB.ParameterType;
#endif

namespace RevitOSA.ExeFamilyManageTools
{
    [Transaction(TransactionMode.Manual)]
    public class LoadFamilyWithImageParValuesOverwrite : IExternalCommand
    {
        const string commandTitle = "Revit OSA: Обработка семейств";
        const string noSelectedSymsMessage = "Для выполнения команды выберете по одному типу из одного или нескольких семейств в диспетчере проекта";
        const string startMessage = "Для восстановления значений параметров с типом данных ИЗОБРАЖЕНИЕ - будет выполнена перезагрузка следующих семейств. Продолжить?";

        private struct FamilyData(Family fam)
        {
            public Family Fam = fam;
            public string Name = fam.Name;

#if R2023 || R2024 || R2025
            public List<string> ImageParNames = fam.Document.GetElement(fam.GetFamilySymbolIds().First()).Parameters.Cast<Parameter>().ToList()
                                                            .FindAll(par => (par.Definition as InternalDefinition).GetParameterTypeId() == ParameterTypeId.AllModelImage
                                                            && (par.Definition as InternalDefinition).BuiltInParameter == BuiltInParameter.INVALID).Select(par => par.Definition.Name).ToList();

#else
            public List<string> ImageParNames = fam.Document.GetElement(fam.GetFamilySymbolIds().First()).Parameters.Cast<Parameter>().ToList()
                                                            .FindAll(par => par.Definition.ParameterType == ParameterType.Image
                                                            && (par.Definition as InternalDefinition).BuiltInParameter == BuiltInParameter.INVALID).Select(par => par.Definition.Name).ToList();
#endif


            public List<string> TempSymNames = fam.GetFamilySymbolIds().Select(id => fam.Document.GetElement(id).get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString() + "_temp").ToList();
            public string TempFamilyPath = TempDirectory + fam.Name + ".rfa";
            public string TempFamilyTypeCatalogPath = TempDirectory + fam.Name + ".txt";
        }

        private List<FamilySymbol> selectedSyms;
        private List<FamilyData> famDatas;

        public static string AssemblyDirectory
        {
            get
            {
                string codeBase = Assembly.GetExecutingAssembly().CodeBase;
                UriBuilder uri = new UriBuilder(codeBase);
                string path = Uri.UnescapeDataString(uri.Path);
                return Path.GetDirectoryName(path) + "\\";
            }
        }

        public static string TempDirectory
        {
            get
            {
                string path = Path.GetTempPath() + "\\RevitOSA\\";
                if (!Directory.Exists(path)) Directory.CreateDirectory(path);
                return path;
            }
        }

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            if (!inputData.SelectedElemIds.Any())
            {
                TaskDialog.Show(commandTitle, noSelectedSymsMessage);
                return Result.Cancelled;
            }

            selectedSyms = new FilteredElementCollector(inputData.Doc, inputData.SelectedElemIds).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>().ToList();

            if (!selectedSyms.Any())
            {
                TaskDialog.Show(commandTitle, noSelectedSymsMessage);
                return Result.Cancelled;
            }

            famDatas = selectedSyms.Select(sym => sym.Family).Distinct().Select(fam => new FamilyData(fam)).ToList();

            if (famDatas.Any())
            {
                TaskDialog dialog = new(commandTitle);
                string dialogMessage = string.Empty;
                foreach (FamilyData famData in famDatas) dialogMessage += "\n" + famData.Name;
                dialog.MainInstruction = startMessage;
                dialog.MainContent = dialogMessage;
                dialog.CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No;
                TaskDialogResult result = dialog.Show();

                if (result == TaskDialogResult.No) return Result.Cancelled;

                else
                {
                    SaveAsOptions saveOpt = new SaveAsOptions();
                    saveOpt.OverwriteExistingFile = true;

                    foreach (FamilyData famData in famDatas)
                    {
                        if (famData.ImageParNames.Any())
                        {
                            Document tempFamDoc = inputData.Doc.EditFamily(famData.Fam);
                            tempFamDoc.SaveAs(famData.TempFamilyPath, saveOpt);
                            SaveFamilyTypeCatalogFile(tempFamDoc, famData);
                            tempFamDoc.Close();
                        }
                    }
                    LoadFamilyOpt loadOpt = new();

                    using (Transaction tx = new(inputData.Doc))
                    {
                        tx.Start("RevitOSA: Перезагрузка семейств");

                        foreach (FamilyData famData in famDatas)
                            foreach (string symName in famData.TempSymNames)
                                inputData.Doc.LoadFamilySymbol(famData.TempFamilyPath, symName);
                        
                        tx.Commit();
                    }

                    //foreach (string file in tempFamilyPaths) File.Delete(file);
                    //foreach (string file in tempFamilyTypeSelectionFilePaths) File.Delete(file);
                }
            }

         return Result.Succeeded;
        }

        private void SaveFamilyTypeCatalogFile(Document tempFamDoc, FamilyData famData)
        {
            string txt = string.Empty;
            FamilyManager fm = tempFamDoc.FamilyManager;
            if (famData.ImageParNames.Any())
            {
                foreach (string imageParName in famData.ImageParNames) txt += string.Format(",{0}##OTHER##", imageParName);
                foreach (string symName in famData.TempSymNames)
                {
                    txt += "\n" + symName;
                    FamilyType famType = (from type in fm.Types.Cast<FamilyType>()
                                         where type.Name == symName
                                         select type).FirstOrDefault();
                    foreach (string parName in famData.ImageParNames)
                    {
                        FamilyParameter famPar = fm.get_Parameter(parName);
                        string imageName = tempFamDoc.GetElement(famType.AsElementId(famPar)).Name;
                        txt += "," + imageName;
                    }
                }
            }
                
            using (StreamWriter sw = new StreamWriter(famData.TempFamilyTypeCatalogPath, false, Encoding.Unicode))
            {
                sw.Write(txt);
                sw.Flush();
                sw.Close();
            }
        }
    }

    public class LoadFamilyOpt : IFamilyLoadOptions
    {
        public bool OnFamilyFound(bool familyInUse, out bool overwriteParameterValues)
        {
            overwriteParameterValues = true;
            return true;
        }

        public bool OnSharedFamilyFound(Family sharedFamily, bool familyInUse, out FamilySource source, out bool overwriteParameterValues)
        {
            source = FamilySource.Project;
            overwriteParameterValues = false;
            return true;
        }
    }
}
