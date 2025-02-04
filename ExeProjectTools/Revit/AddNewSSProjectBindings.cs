using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RestSharp;
using RevitOSA.CoreSettings.ResourcesOLP;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;


namespace RevitOSA.ExeProjectTools
{
    [Transaction(TransactionMode.Manual)]
    public class AddNewSSProjectBindings : IExternalCommand
    {
        private List<Guid> _parameterGuids = new List<Guid>
        {
            new Guid(OLP_Identity_NameConstr),
            new Guid(OLP_Identity_SheetReferenceConstr),
            new Guid(OLP_Name_Len1),
            new Guid(OLP_Name_Suffix),
        };

        private List<CategorySet> _parameterCategorySets = new List<CategorySet>();

        private Document doc;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            doc = commandData.Application.ActiveUIDocument.Document;

            if (doc.IsFamilyDocument)
            {
                TaskDialog.Show("RevitOSA: Добавление новых параметров КМ", "Данная команда не работает с файлами семейств. Команда отменена.");
                return Result.Succeeded;
            }

            //Информация об общих параметрах
            DefinitionFile sharedParsFile = doc.Application.OpenSharedParameterFile();
            List<Definition> definitions = [];

	        foreach (DefinitionGroup group in sharedParsFile.Groups) 
                definitions.AddRange(group.Definitions);

            //List<SharedParameterElement> spes = new FilteredElementCollector(doc).OfClass(typeof(SharedParameterElement)).Cast<SharedParameterElement>().ToList();

            
            TaskDialogResult tdResult = TaskDialog.Show("RevitOSA: Добавление новых параметров КМ", "Внимание! Будет выполнено добавление следующих параметров проекта: OLP_Обозначение конструкции, OLP_Наименование конструкции, OLP_Наименование_Длина1, OLP_Наименование_Суффикс. Желаете продолжить?",
                TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No, TaskDialogResult.No);

            if (tdResult == TaskDialogResult.No) return Result.Cancelled;

            //Сбор данных по параметрам проекта
            BindingMap map = doc.ParameterBindings;
            FillParameterCategorySets();

            using (Transaction tx = new Transaction(doc, "RevitOSA: Добавление новых параметров КМ"))
            {
                tx.Start();

                for (int i = 0; i < 4; i++)
                {
                    Definition def = definitions.Find(d => (d is ExternalDefinition) && (d as ExternalDefinition).GUID == _parameterGuids[i]);
                    if (def != null)
                    {
                        InstanceBinding binding = new InstanceBinding(_parameterCategorySets[i]);
                        map.Insert(def, binding, BuiltInParameterGroup.PG_TEXT);

                        InternalDefinition intDef = SharedParameterElement.Lookup(doc, _parameterGuids[i])?.GetDefinition();
#if R2019 || R2020 || R2021
                        if(intDef.ParameterType == ParameterType.Text) intDef.SetAllowVaryBetweenGroups(doc, true);
#else
                        if (intDef.GetDataType() == SpecTypeId.String.Text) intDef.SetAllowVaryBetweenGroups(doc, true);
#endif
                    }
                }

                tx.Commit();
            }
            return Result.Succeeded;
        }


        private void FillParameterCategorySets()
        {
            CategorySet categorySet = new CategorySet();
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_StructuralFraming));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_Roofs));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_Stairs));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_StructuralColumns));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_GenericModel));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_Ramps));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_Floors));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_EdgeSlab));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_StructuralStiffener));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_StructConnections));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_StructConnectionAnchors));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_StructConnectionBolts));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_StructConnectionPlates));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_StructConnectionProfiles));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_StructConnectionShearStuds));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_Walls));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_StructuralFoundation));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_Parts));
            _parameterCategorySets.Add(categorySet);
            _parameterCategorySets.Add(categorySet);

            categorySet = new CategorySet();
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_StructConnectionPlates));
            _parameterCategorySets.Add(categorySet);

            categorySet = new CategorySet();
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_StructConnections));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_StructConnectionPlates));
            categorySet.Insert(Category.GetCategory(doc, BuiltInCategory.OST_StructConnectionProfiles));
            _parameterCategorySets.Add(categorySet);
        }
    }
}
