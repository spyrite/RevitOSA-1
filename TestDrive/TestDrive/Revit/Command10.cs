using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace RevitOSA.TestDrive
{
    [Transaction(TransactionMode.Manual)]
    public class Command10 : IExternalCommand
    {

        private int _selectedIdsCount;
        private int _lostDataCount;

        private struct LostData
        {
            public ElementId Id;
            public Dictionary<string, object> ParValues;
        }

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            string sourceDocPath = inputData.App.Documents.Cast<Document>().Select(d => d.PathName).ToList().Find(p => p.Contains("!!!BACKUP"));
            if (sourceDocPath != null)
            {
                Document sourceDoc = inputData.App.OpenDocumentFile(sourceDocPath);

                List<LostData> lostDatas = [];
                _selectedIdsCount = inputData.SelectedElemIds.Count;

                foreach (ElementId id in inputData.SelectedElemIds)
                {
                    Element elem = sourceDoc.GetElement(id);
                    if (elem != null)
                    {

                        //Для семейства "Дополнительная П + Г_анкер"
                        /*Parameter par1 = elem.GetParameters("a").FirstOrDefault();
                        Parameter par2 = elem.GetParameters("b").FirstOrDefault();
                        Parameter par3 = elem.GetParameters("c").FirstOrDefault();
                        Parameter par4 = elem.GetParameters("Анкеровка").FirstOrDefault();
                        Parameter par5 = elem.GetParameters("Анкеровка_Расч.Вкл").FirstOrDefault();
                        Parameter par6 = elem.GetParameters("Показать анкеровку").FirstOrDefault();
                        Parameter par7 = elem.GetParameters("Класс бетона").FirstOrDefault();
                        Parameter par8 = elem.GetParameters("КорректировкаКоличСтержней").FirstOrDefault();
                        Parameter par9 = elem.GetParameters("Линии границ").FirstOrDefault();
                        Parameter par10 = elem.GetParameters("Масштаб аннотаций").FirstOrDefault();
                        Parameter par11 = elem.GetParameters("Обозначение с другой стороны").FirstOrDefault();
                        Parameter par12 = elem.GetParameters("Отступ стержня").FirstOrDefault();
                        Parameter par13 = elem.GetParameters("Отступ аннотации").FirstOrDefault();
                        Parameter par14 = elem.GetParameters("Бетон_Для_Удельного_расхода").FirstOrDefault();
                        Parameter par15 = elem.GetParameters("ДиаметрОгиба").FirstOrDefault();
                        Parameter par16 = elem.GetParameters("ЗадатьДиаметрОгиба").FirstOrDefault();

                        LostData lostData = new() { Id = id, ParValues = [] };
                        lostData.ParValues[par1.Definition.Name] = par1.AsDouble();
                        lostData.ParValues[par2.Definition.Name] = par2.AsDouble();
                        lostData.ParValues[par3.Definition.Name] = par3.AsDouble();
                        lostData.ParValues[par4.Definition.Name] = par4.AsInteger();
                        lostData.ParValues[par5.Definition.Name] = par5.AsInteger();
                        lostData.ParValues[par6.Definition.Name] = par6.AsDouble();
                        lostData.ParValues[par7.Definition.Name] = par7.AsInteger();
                        lostData.ParValues[par8.Definition.Name] = par8.AsInteger();
                        lostData.ParValues[par9.Definition.Name] = par9.AsInteger();
                        lostData.ParValues[par10.Definition.Name] = par10.AsDouble();
                        lostData.ParValues[par11.Definition.Name] = par11.AsInteger();
                        lostData.ParValues[par12.Definition.Name] = par12.AsDouble();
                        lostData.ParValues[par13.Definition.Name] = par13.AsDouble();
                        lostData.ParValues[par14.Definition.Name] = par14.AsDouble();
                        lostData.ParValues[par15.Definition.Name] = par15.AsDouble();
                        lostData.ParValues[par16.Definition.Name] = par16.AsDouble();
                        lostDatas.Add(lostData);*/

                        //Для семейства "Прямая + П + Г"
                        /*Parameter par2 = elem.GetParameters("b").FirstOrDefault();
                        Parameter par3 = elem.GetParameters("c").FirstOrDefault();
                        Parameter par4 = elem.GetParameters("Привязка по центру").FirstOrDefault();
                        Parameter par5 = elem.GetParameters("Засечка").FirstOrDefault();
                        Parameter par6 = elem.GetParameters("Объемный вид").FirstOrDefault();
                        Parameter par7 = elem.GetParameters("Заливка").FirstOrDefault();
                        Parameter par10 = elem.GetParameters("Масштаб аннотаций").FirstOrDefault();
                        Parameter par11 = elem.GetParameters("Обозначение с другой стороны").FirstOrDefault();
                        Parameter par12 = elem.GetParameters("Повернуть на 90").FirstOrDefault();
                        Parameter par13 = elem.GetParameters("Выпуск").FirstOrDefault();
                        Parameter par14 = elem.GetParameters("Бетон_Для_Удельного_расхода").FirstOrDefault();

                        LostData lostData = new() { Id = id, ParValues = [] };
                        lostData.ParValues[par2.Definition.Name] = par2.AsDouble();
                        lostData.ParValues[par3.Definition.Name] = par3.AsDouble();
                        lostData.ParValues[par4.Definition.Name] = par4.AsInteger();
                        lostData.ParValues[par5.Definition.Name] = par5.AsInteger();
                        lostData.ParValues[par6.Definition.Name] = par6.AsInteger();
                        lostData.ParValues[par7.Definition.Name] = par7.AsInteger();
                        lostData.ParValues[par10.Definition.Name] = par10.AsDouble();
                        lostData.ParValues[par11.Definition.Name] = par11.AsInteger();
                        lostData.ParValues[par12.Definition.Name] = par12.AsInteger();
                        lostData.ParValues[par13.Definition.Name] = par13.AsInteger();
                        lostData.ParValues[par14.Definition.Name] = par14.AsDouble();
                        lostDatas.Add(lostData);*/

                        //Для семейства E-SUM - 04 - Арматурные выпуски вразбежку (Г-ки)
                        Parameter par1 = elem.GetParameters("ТолщинаСтены").FirstOrDefault();
                        Parameter par2 = elem.GetParameters("ШагВертАрм").FirstOrDefault();
                        Parameter par3 = elem.GetParameters("А").FirstOrDefault();
                        Parameter par4 = elem.GetParameters("Б").FirstOrDefault();
                        Parameter par5 = elem.GetParameters("КлассБетонаСтены").FirstOrDefault();
                        Parameter par6 = elem.GetParameters("РасстДоАрмСетки").FirstOrDefault();
                        Parameter par7 = elem.GetParameters("ДлинаЛапки").FirstOrDefault();
                        Parameter par8 = elem.GetParameters("ДлинаЛапки2ряд").FirstOrDefault();
                        Parameter par9 = elem.GetParameters("ДлинаЛапкиТорца").FirstOrDefault();
                        Parameter par10 = elem.GetParameters("Разница длин").FirstOrDefault();
                        Parameter par11 = elem.GetParameters("КорректДлиныВыпуска").FirstOrDefault();
                        Parameter par12 = elem.GetParameters("КорректДлиныВыпуска2ряд").FirstOrDefault();
                        Parameter par13 = elem.GetParameters("КорректДлиныВыпускаТорца").FirstOrDefault();
                        Parameter par14 = elem.GetParameters("КорректКоличВертСтержней").FirstOrDefault();
                        Parameter par15 = elem.GetParameters("КорректКоличВертСтержней2ряд").FirstOrDefault();
                        Parameter par16 = elem.GetParameters("СчитатьУсилТорцаВертНачало").FirstOrDefault();
                        Parameter par17 = elem.GetParameters("СчитатьУсилТорцаВертКонец").FirstOrDefault();
                        Parameter par18 = elem.GetParameters("ВклДиаметрДеталь3").FirstOrDefault();
                        Parameter par19 = elem.GetParameters("Бетон_Для_Удельного_расхода").FirstOrDefault();

                        LostData lostData = new() { Id = id, ParValues = [] };
                        lostData.ParValues[par1.Definition.Name] = par1.AsDouble();
                        lostData.ParValues[par2.Definition.Name] = par2.AsDouble();
                        lostData.ParValues[par3.Definition.Name] = par3.AsDouble();
                        lostData.ParValues[par4.Definition.Name] = par4.AsDouble();
                        lostData.ParValues[par5.Definition.Name] = par5.AsDouble();
                        lostData.ParValues[par6.Definition.Name] = par6.AsDouble();
                        lostData.ParValues[par7.Definition.Name] = par7.AsDouble();
                        lostData.ParValues[par8.Definition.Name] = par8.AsDouble();
                        lostData.ParValues[par9.Definition.Name] = par9.AsDouble();
                        lostData.ParValues[par10.Definition.Name] = par10.AsDouble();
                        lostData.ParValues[par11.Definition.Name] = par11.AsDouble();
                        lostData.ParValues[par12.Definition.Name] = par12.AsDouble();
                        lostData.ParValues[par13.Definition.Name] = par13.AsDouble();
                        lostData.ParValues[par14.Definition.Name] = par14.AsInteger();
                        lostData.ParValues[par15.Definition.Name] = par15.AsInteger();
                        lostData.ParValues[par16.Definition.Name] = par16.AsInteger();
                        lostData.ParValues[par17.Definition.Name] = par17.AsInteger();
                        lostData.ParValues[par18.Definition.Name] = par18.AsInteger();
                        lostData.ParValues[par19.Definition.Name] = par19.AsDouble();
                        lostDatas.Add(lostData);
                    }
                }
                
                _lostDataCount = lostDatas.Count;

                using (Transaction tx = new(inputData.Doc, "RevitOSA: Восстановление значений параметров"))
                {
                    tx.Start();

                    foreach (LostData lostData in lostDatas)
                    {
                        Element elem = inputData.Doc.GetElement(lostData.Id);
                        if (elem != null)
                            foreach (string parName in lostData.ParValues.Keys)
                            {
                                string typeName = lostData.ParValues[parName].GetType().Name;
                                switch (typeName)
                                {
                                    case "Double":
                                        elem.GetParameters(parName)?.First().Set((double)lostData.ParValues[parName]);
                                        break;

                                    case "Int32":
                                        elem.GetParameters(parName)?.First().Set((int)lostData.ParValues[parName]);
                                        break;
                                }
                            }
                    }

                    tx.Commit();
                }

                MessageBox.Show("Обработано " + _lostDataCount + " из " + _selectedIdsCount + " выбранных элементов");
            }

            else MessageBox.Show("Не найдено файлов проекта с названием, содержащим OLDTEMP");

            return Result.Succeeded;
        }
    }

}
