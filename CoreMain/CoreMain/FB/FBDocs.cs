using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExtensibleStorage;
using System;
using System.Collections.Generic;
using System.Linq;
using Document = Autodesk.Revit.DB.Document;

using RevitOSA.CoreMain.Caching;

#if COMPANY_FP
    using RevitOSA.CoreSettings.ResourcesFP;
#else
    using RevitOSA.CoreSettings.ResourcesOLP;
#endif

namespace RevitOSA.CoreMain.FB
{
    public enum FamilyStructureClassification
    {
        RebarShape,
        SteelDetail,
        SteelUnit,
        Fabric,
        ConcreteInsert,
        Void,
        Unknow,

        ConcreteDetail,
        RebarIFC,
        SteelBeam,
        SteelColumn,
        SteelConnection,
        SteelConnector,
        SteelDetail_Child,
    }

    public enum WorksetStructureSuffix
    {
        concrete,
        reinf,
        cis,
        ais,
        anchors,
        steel,
        piles
    }

    public class FamilyParametersData
    {
        public List<string> Names { get; set; }
        public List<string> GuidsAsStrings { get; set; }
        public List<Document> Docs { get; set; }

        public FamilyParametersData(Document doc)
        {
            if (doc.IsFamilyDocument)
            {
                Names = new List<string>();
                GuidsAsStrings = new List<string>();
                Docs = new List<Document> { doc };

                Document fDoc;
                FamilyManager fM;
                int i = 0;
                while (i < Docs.Count)
                {
                    fDoc = Docs[i];
                    fM = fDoc.FamilyManager;
                    Names.AddRange((from par in fM.Parameters.Cast<FamilyParameter>()
                                    select par.Definition.Name).ToList());
                    GuidsAsStrings.AddRange((from par in fM.Parameters.Cast<FamilyParameter>()
                                             where par.IsShared
                                             select par.GUID.ToString()).ToList());
                    Docs.AddRange((from fam in new FilteredElementCollector(fDoc).OfClass(typeof(Family)).Cast<Family>()
                                   where int.TryParse(fam.Name.Split('_').First(), out _)
                                   select Docs[i].EditFamily(fam)).ToList());
                    i++;
                }
            }
        }
    }

    public static class CleaningUtils
    {
        //ВНИМАНИЕ! Данный метод использует собственные транзации!
        public static void CleanFamilySharedParameterElements(FamilyParametersData familyParametersData, out Dictionary<string, string> removedSPEs)
        {
            removedSPEs = new Dictionary<string, string>();

            foreach (Document doc in familyParametersData.Docs)
            {
                List<ElementId> speIdsToDelete = new List<ElementId>();
                foreach (SharedParameterElement spe in new FilteredElementCollector(doc).OfClass(typeof(SharedParameterElement)))
                    if (!familyParametersData.Names.Contains(spe.Name) && !familyParametersData.GuidsAsStrings.Contains(spe.GuidValue.ToString()))
                    {
                        speIdsToDelete.Add(spe.Id);
                        if (!removedSPEs.ContainsKey(spe.Name))
                            removedSPEs.Add(spe.Name, spe.GuidValue.ToString());
                    }

                using (Transaction tx = new Transaction(doc))
                {
                    FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                    failureHandlingOptions.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureHandlingOptions);

                    tx.Start("Очистка общих параметров в документе: " + doc.Title);
                    doc.Delete(speIdsToDelete);
                    tx.Commit();
                }
            }
        }

        public static void DeleteAllUnused(Document doc)
        {
#if R2024
            ISet<ElementId> unusedElementIds = doc.GetUnusedElements(new HashSet<ElementId>());
            while (unusedElementIds.Any())
            {
                try 
                {
                    doc.Delete(unusedElementIds);
                    unusedElementIds = doc.GetUnusedElements(new HashSet<ElementId>());
                }
                catch { break; }
            }
#endif
        }

        public static void DeleteFamilyContentAllItems(Document doc, Type contentType, List<ElementId> excludionIds, out List<string> removedItems)
        {
            if (excludionIds == null) excludionIds = new List<ElementId>();
            removedItems = new List<string>();
            List<ElementId> itemIdToDelete = new List<ElementId>();
            if (doc.IsFamilyDocument)
            {
                foreach (Element elem in new FilteredElementCollector(doc).OfClass(contentType))
                {
                    if (!elem.Name.Contains("<") && !excludionIds.Contains(elem.Id))
                    {
                        removedItems.Add(elem.Name);
                        itemIdToDelete.Add(elem.Id);
                    }
                }
                doc.Delete(itemIdToDelete);
            }
        }

        public static void DeleteFiltersAll()
        {

        }
        public static void DeleteFiltersNonUsed()
        {

        }
        public static void DeleteViewTemplatesAll()
        {

        }
        public static void DeleteViewTemplatesNonUsed()
        {

        }
        public static void ReloadProjectParameters()
        {

        }
    }

    public static class CopyUtils
    {
        public static void CopyLegends()
        {

        }
        public static void CopyTextNots()
        {

        }
        public static void CopyViewTemplates()
        {

        }
    }

    public static class PrintUtils
    {
        /*#region dll wrappers
        [DllImport("kernel32.dll", EntryPoint = "GetLastError", SetLastError = false, ExactSpelling = true, CallingConvention = CallingConvention.StdCall), SuppressUnmanagedCodeSecurity()]
        private static extern Int32 GetLastError();

        [DllImport("winspool.Drv", EntryPoint = "OpenPrinter", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = false, CallingConvention = CallingConvention.StdCall), SuppressUnmanagedCodeSecurity()]
        private static extern bool OpenPrinter([MarshalAs(UnmanagedType.LPStr)] string printerName, out IntPtr phPrinter, ref StructPrinterDefaults pd);
        
        [DllImport("winspool.Drv", EntryPoint = "ClosePrinter", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = false, CallingConvention = CallingConvention.StdCall), SuppressUnmanagedCodeSecurity()]
        private static extern bool ClosePrinter(IntPtr phPrinter);
        
        [DllImport("winspool.Drv", EntryPoint = "AddFormW", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true, CallingConvention = CallingConvention.StdCall), SuppressUnmanagedCodeSecurity()]
        private static extern bool AddForm(IntPtr hPrinter, [MarshalAs(UnmanagedType.I4)] int Level, ref FormInfo1 pForm);

        [DllImport("winspool.Drv", EntryPoint = "DeleteForm", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = false, CallingConvention = CallingConvention.StdCall), SuppressUnmanagedCodeSecurity()]
        private static extern bool DeleteForm(IntPtr hPrinter, [MarshalAs(UnmanagedType.LPTStr)] string pName);


        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct StructPrinterDefaults
        {
            [MarshalAs(UnmanagedType.LPTStr)] public string pDataType;
            public IntPtr pDevMode;
            [MarshalAs(UnmanagedType.I4)] public int DesiredAccess;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct FormInfo1
        {
            public uint Flags;
            public string pName;
            public StructSize Size;
            public StructRect ImageableArea;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct StructSize
        {
            public Int32 Width;
            public Int32 Height;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct StructRect
        {
            public Int32 Left;
            public Int32 Top;
            public Int32 Right;
            public Int32 Bottom;
        }
#endregion*/

        /*public static void AddNewPaperSize(string printerName, string paperName, string paperSize)
        {
            if (PlatformID.Win32NT == Environment.OSVersion.Platform)
            {
                const int PRINTER_ACCESS_USE = 0x00000008;
                const int PRINTER_ACCESS_ADMINISTER = 0x00000004;

                StructPrinterDefaults defaults = new StructPrinterDefaults
                {
                    pDataType = null,
                    pDevMode = IntPtr.Zero,
                    DesiredAccess = PRINTER_ACCESS_ADMINISTER | PRINTER_ACCESS_USE
                };

                if (OpenPrinter(printerName, out IntPtr hPrinter, ref defaults))
                {
                    try
                    {
                        DeleteForm(hPrinter, paperName);
                        StructSize size = new StructSize
                        {
                            Height = int.Parse(paperSize.Split('x').First()) * 1000,
                            Width = int.Parse(paperSize.Split('x').Last()) * 1000,
                        };
                        StructRect area = new StructRect
                        {
                            Left = 0,
                            Right = size.Width,
                            Top = 0,
                            Bottom = size.Height
                        };
                        FormInfo1 formInfo = new FormInfo1()
                        {
                            Flags = 0,
                            pName = paperName,
                            Size = size,
                            ImageableArea = area
                        };
                        if (!AddForm(hPrinter, 1, ref formInfo))
                        {
                            StringBuilder strBuilder = new StringBuilder();
                            strBuilder.AppendFormat("Не удалось добавить пользовательский размер бумаги {0} в конфигурацию принтера {1}, Код системной ошибки: {2}",
                              paperName, printerName, GetLastError());
                            throw new ApplicationException(strBuilder.ToString());
                        }
                    }
                    finally { ClosePrinter(hPrinter); }
                }
                else
                {
                    StringBuilder strBuilder = new StringBuilder();
                    strBuilder.AppendFormat("Не удалось открыть принтер {0}, Код системной ошибки: {1}",
                        printerName, GetLastError());
                    throw new ApplicationException(strBuilder.ToString());
                }
            }
        }*/

    }

    public static class ImportUtils
    {
        /*public static DataTable ReadDataExcel(string filepath)
        {
            using (FileStream stream = File.Open(filepath, FileMode.Open, FileAccess.Read))
            {
                IExcelDataReader excelReader = ExcelReaderFactory.CreateOpenXmlReader(stream);
                DataSet result = excelReader.AsDataSet();
                DataTable dt = result.Tables[0];
                return dt;
            }
        }*/

    }

    public static class AdaptUtils
    {
        public enum Response
        {
            OK,
            FailedAdaptFamilySharedParameters,
            FailedReshareFamilyParameters
        }

        public struct LinePatternData
        {
            public LinePattern LP;
            public double Segment1Length;
            public double Segment2Length;
        }



        public static void ReplaceRefPlaneLinePatternElementByDash4(Document doc, out ElementId rpCatLPEId)
        {
            rpCatLPEId = Category.GetCategory(doc, BuiltInCategory.OST_CLines).GetLinePatternId(GraphicsStyleType.Projection);
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(LinePatternElement));
            foreach (LinePatternElement lpe in collector) lpe.Name += "_temp";
            foreach (LinePatternElement lpe in collector)
            {
                if (lpe.Id == rpCatLPEId)
                {
                    LinePattern lp = lpe.GetLinePattern();
                    List<LinePatternSegment> lpSegments = lp.GetSegments().ToList();
#if COMPANY_FP
                    lpSegments.First().Length = 3.5 / 304.8;
#else
                    lpSegments.First().Length = 3 / 304.8;
#endif
                    lpSegments.Last().Length = 2 / 304.8;
                    lp.SetSegments(lpSegments);
                    lpe.SetLinePattern(lp);
#if COMPANY_FP
                    lpe.Name = LinePatterns.dash4_Name;
#else
                    lpe.Name = LinePatterns.dash3_Name;
#endif
                }
            }
        }

        /*public static void AdaptRebarShapeFamily(Document doc)
        {
            DefinitionFile spf = doc.Application.OpenSharedParameterFile();
            if (doc.IsFamilyDocument && spf.Filename == "P:\\Общие параметры\\1П_Общие параметры.txt")
            {
                List<Definition> defs = new List<Definition>();
                foreach (DefinitionGroup gr in spf.Groups) defs.AddRange(gr.Definitions);
                List<string> existDimParameterNames = (from dim in new FilteredElementCollector(doc).OfClass(typeof(Dimension))
                                              where (doc.GetElement(dim.get_Parameter(BuiltInParameter.DIM_LABEL).AsElementId()) as SharedParameterElement).Name.Contains("def")
                                              select (doc.GetElement(dim.get_Parameter(BuiltInParameter.DIM_LABEL).AsElementId()) as SharedParameterElement).Name).ToList();
                List<string> reqDimSPE =  
            }
        }*/

        //ВНИМАНИЕ! Данный метод использует собственные транзации!
        public static void UnshareFamilySharedParameters(FamilyDocumentCache fDocCache)
        {
            Document doc = fDocCache.Doc;
            using (Transaction tx = new Transaction(doc))
            {
                FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                failureHandlingOptions.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureHandlingOptions);

                tx.Start("Замена общих параметров параметрами семейства в документе: " + doc.Title);
                for (int i = 0; i < fDocCache.SharedFamilyParameterDatas.Count; i++)
                {
                    FamilyParameterData data = fDocCache.SharedFamilyParameterDatas[i];

                    data.Parameter = doc.FamilyManager.ReplaceParameter(data.Parameter, data.SourceName + "_temp", data.GroupTypeId, data.IsInstance);
                    doc.FamilyManager.RenameParameter(data.Parameter, data.SourceName);

                }

                List<ElementId> allSPEIds = new FilteredElementCollector(doc).OfClass(typeof(SharedParameterElement)).ToElementIds().ToList();

                doc.Delete(allSPEIds);
                tx.Commit();
            }
        }

        public static Response ReshareFamilyParameters(FamilyDocumentCache fDocCache)
        {
            DefinitionFile spf = fDocCache.Doc.Application.OpenSharedParameterFile();
            if (spf.Filename == "P:\\Общие параметры\\1П_Общие параметры.txt")
            {
                Dictionary<string, Definition> definitionsByGuids = GetDefinitionsByGuids(spf);
                Document doc = fDocCache.Doc;
                fDocCache.ResharedFamilyParameterNames = new Dictionary<string, string>();
                for (int i = 0; i < fDocCache.SharedFamilyParameterDatas.Count; i++)
                {
                    FamilyParameterData data = fDocCache.SharedFamilyParameterDatas[i];
                    if (definitionsByGuids.Keys.Contains(data.GuidAsString))
                    {
                        ExternalDefinition extDef = definitionsByGuids[data.GuidAsString] as ExternalDefinition;
                        data.NewName = extDef.Name;
#if R2024 || R2025
                        data.Parameter = doc.FamilyManager.ReplaceParameter(data.Parameter, extDef, data.GroupTypeId, data.IsInstance);
                        fDocCache.ResharedFamilyParameterNames.Add(data.SourceName, data.NewName);
#endif
                    }
                }
                return Response.OK;
            }
            return Response.FailedReshareFamilyParameters;
        }

        public static Response AdaptFamilySharedParameters(Document doc, out Dictionary<string, string> renamedPars, out List<string> unsharedPars)
        {
            renamedPars = new Dictionary<string, string>();
            unsharedPars = new List<string>();
            DefinitionFile spf = doc.Application.OpenSharedParameterFile();
            if (doc.IsFamilyDocument && spf != null && spf.Filename == "P:\\Общие параметры\\1П_Общие параметры.txt")
            {
                List<Definition> defs = new List<Definition>();
                foreach (DefinitionGroup gr in spf.Groups) defs.AddRange(gr.Definitions);
                Dictionary<string, Definition> definitionsByGuids = new Dictionary<string, Definition>();
                foreach (Definition def in defs) definitionsByGuids.Add((def as ExternalDefinition).GUID.ToString(), def);

                FamilyManager fm = doc.FamilyManager;
                foreach (FamilyParameter par in fm.Parameters)
                {
                    if (par.IsShared && !(par.Definition.Name.Split('_').First() == "1П"))
                    {
                        string oldName = par.Definition.Name;
                        string guid = par.GUID.ToString();

#if R2024 || R2025
                        ForgeTypeId groupTypeId = par.Definition.GetGroupTypeId();
#else
                        BuiltInParameterGroup groupTypeId = par.Definition.ParameterGroup;
#endif
                        bool isInst = par.IsInstance;

                        FamilyParameter renamingPar = fm.ReplaceParameter(par, oldName + "_temp", groupTypeId, isInst);
                        ElementId speId = (from elem in new FilteredElementCollector(doc).OfClass(typeof(SharedParameterElement))
                                           where (elem as SharedParameterElement).GuidValue.ToString() == guid
                                           select elem.Id).FirstOrDefault();
                        doc.Delete(speId);
                        if (definitionsByGuids.Keys.Contains(guid))
                        {
                            ExternalDefinition extDef = definitionsByGuids[guid] as ExternalDefinition;
                            string newName = extDef.Name;
                            fm.ReplaceParameter(renamingPar, extDef, groupTypeId, isInst);
                            renamedPars.Add(oldName, newName);
                        }
                        else
                        {
                            fm.RenameParameter(renamingPar, oldName);
                            unsharedPars.Add(oldName);
                        }
                    }
                }
                return Response.OK;
            }
            else return Response.FailedAdaptFamilySharedParameters;
        }

        public static void AddFamilyStandardParameters(FamilyDocumentCache fDocCache)
        {
            Document doc = fDocCache.Doc;
            FamilyStandardParameters.InitializeForShared(doc);
            List<FamilyParameterData> familyParameterDatas = new List<FamilyParameterData>();
            FamilyManager fm = doc.FamilyManager;

            switch (fDocCache.StructureClassification)
            {
                case FamilyStructureClassification.RebarShape: break;
                case FamilyStructureClassification.SteelDetail_Child:
#if COMPANY_FP
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mark_Complicate_Length1, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mark_Complicate_Length2, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mark_Complicate_Length3, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mark_Complicate_Text1, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mark_Complicate_Text2, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_Zone, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_Section, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Amount, false));
#else
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_RowHeight, false));

                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_SheetReference, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.OLP_Identity_SheetReferenceКМ, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_Name, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.OLP_Identity_NameKM, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Identity_NameStructureProfile, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Identity_Name_Text1, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Identity_Name_Prefix, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.OLP_Identity_SheetReferenceItem, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.OLP_Identity_NameItem, true));

                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Material_Ref, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Material, true));

                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Dims_Length, true));

                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Identity_SheetSet, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_Level, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.OLP_Identity_BuildingSection, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_Building, true));

                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Dims_InRunningMeters, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Data_ElemTypeKM, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Data_StructureGrouping, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Data_MassCountType, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_MassPerLength, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.OLP_MassPerSquare, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mass, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Identity_MainItemElement, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_MainElement, true));

                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Mark_ElemTakeoff, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mark_Construction, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mark_Item, true));
#endif

                    List<FamilyParameterData> standardFPDs = new List<FamilyParameterData>
                    {
                        FamilyStandardParameters.MassDensity,
                    };
                    for (int i = 0; i < standardFPDs.Count; i++)
                    {
                        FamilyParameterData fpd = standardFPDs[i];
                        fpd.IsInstance = false;
                        familyParameterDatas.Add(fpd);
                    }
                    break;
                case FamilyStructureClassification.SteelUnit:

#if COMPANY_FP
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_Zone, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_Section, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Amount, false));
#else
                    //Общие параметры
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Dims_InRunningMeters, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mass, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mark_Construction, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mark_Item, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_Name, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_SheetReference, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Data_Grouping, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Data_StructureGrouping, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.ADSK_Identity_SheetSet, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_MainElement, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_Level, true));

#endif
                    //Параметры семейства
                    standardFPDs = new List<FamilyParameterData>
                    {
                        FamilyStandardParameters.MassDensity,
                        FamilyStandardParameters.SubComponentVisibility,
                        FamilyStandardParameters.SubComponentMaterial
                    };

                    //Определение параметра как параметр экземлпяра или как параметр типа
                    for (int i = 0; i < standardFPDs.Count; i++)
                    {
                        FamilyParameterData fpd = standardFPDs[i];
                        if (i == 0) fpd.IsInstance = false;
                        else fpd.IsInstance = true;
                        familyParameterDatas.Add(fpd);
                    }
                    break;

                case FamilyStructureClassification.Fabric:
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_Zone, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_Section, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Amount, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mass, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mark_Construction, true));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Mark_Item, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_Name, false));
                    familyParameterDatas.Add(FamilyStandardParameters.GetFPDOfGuid(RevitParameters.p_Identity_SheetReference, false));
                    standardFPDs = new List<FamilyParameterData>
                    {
                        FamilyStandardParameters.Length_Nominal,
                        FamilyStandardParameters.Length_Model,
                        FamilyStandardParameters.Width_Nominal,
                        FamilyStandardParameters.Width_Model,
                        FamilyStandardParameters.Height,
                        FamilyStandardParameters.Material
                    };
                    for (int i = 0; i < standardFPDs.Count; i++)
                    {
                        FamilyParameterData fpd = standardFPDs[i];
                        fpd.IsInstance = false;
                        familyParameterDatas.Add(fpd);
                    }
                    break;
                case FamilyStructureClassification.ConcreteInsert: break;
                case FamilyStructureClassification.Void: break;
                case FamilyStructureClassification.Unknow: break;
            }
            foreach (FamilyParameterData fpd in familyParameterDatas)
            {
                if (fpd.ExternalDefinition != null)
                    try { fm.AddParameter(fpd.ExternalDefinition, fpd.GroupTypeId, fpd.IsInstance); }
                    catch { }
                else
                    try { fm.AddParameter(fpd.SourceName, fpd.GroupTypeId, fpd.SpecTypeId, fpd.IsInstance); }
                    catch { }
            }
        }

        public static void AdaptProjectSharedParameters(Document doc)
        {
            DefinitionFile spf = doc.Application.OpenSharedParameterFile();
            if (!doc.IsFamilyDocument && spf.Filename == "P:\\Общие параметры\\1П_Общие параметры.txt")
            {

                List<Guid> existGUIDs = (from spe in new FilteredElementCollector(doc).OfClass(typeof(SharedParameterElement))
                                         select (spe as SharedParameterElement).GuidValue).ToList();


                List<Definition> defs = new List<Definition>();
                foreach (DefinitionGroup gr in spf.Groups) defs.AddRange(gr.Definitions);
                foreach (Definition def in defs)
                {
                    if (!existGUIDs.Contains((def as ExternalDefinition).GUID))
                        SharedParameterElement.Create(doc, def as ExternalDefinition);
                }



            }
        }


        public static Dictionary<string, Definition> GetDefinitionsByGuids(DefinitionFile spf)
        {
            List<Definition> defs = new List<Definition>();
            foreach (DefinitionGroup gr in spf.Groups) defs.AddRange(gr.Definitions);
            Dictionary<string, Definition> definitionsByGuids = new Dictionary<string, Definition>();
            foreach (Definition def in defs)
            {
                string guid = (def as ExternalDefinition).GUID.ToString();
                if (!definitionsByGuids.Keys.Contains(guid)) definitionsByGuids.Add(guid, def);
            }
                
            return definitionsByGuids;
        }
    }

    public static class SchemaCreator
    {
        public static Schema CreateRebarSchema()
        {
            SchemaBuilder schemaBuilder = new SchemaBuilder(new Guid(RevitSchemas.RebarData_Guid));
            schemaBuilder.SetReadAccessLevel(AccessLevel.Public);
            schemaBuilder.SetWriteAccessLevel(AccessLevel.Vendor);
            schemaBuilder.SetVendorId("1P.SPY");
            schemaBuilder.SetSchemaName("RebarData");
            schemaBuilder.SetDocumentation("Структура дополнительных данных для арматурных контейнеров");
            FieldBuilder fieldBuilder = schemaBuilder.AddArrayField("Partitions", typeof(string));
            fieldBuilder.SetDocumentation("Значения параметра 'Раздел' арматурных стержней в контейнере");
            fieldBuilder = schemaBuilder.AddArrayField("Marks", typeof(string));
            fieldBuilder.SetDocumentation("Значения параметра 'Марка' арматурных стержней в контейнере");
            Schema schema = schemaBuilder.Finish();
            return schema;
        }

        public static Entity GetEntityBySchemaGuid(Element elem, Guid guid)
        {
            Schema schema = Schema.Lookup(guid);
            if (schema != null)
            {
                Entity entity = elem.GetEntity(schema);
                return entity;
            }
            return null;
        }
    }

}
