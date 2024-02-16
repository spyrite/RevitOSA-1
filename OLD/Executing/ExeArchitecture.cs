using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.Resources;
using RevitOSA.Caching.ElementCaching;
using RevitOSA.Executing.Common;
using RevitOSA.Executing.SelectionTools;
using RevitOSA.FunctionalBase.Modelling;
using RevitOSA.FunctionalBase.Tools;
using System;
using System.Collections.Generic;
using System.Linq;
using ElementParametersAssistant = RevitOSA.FunctionalBase.Tools.ElementParametersAssistant;

using ModelSettings = RevitOSA.Properties.Modelling;
using static RevitOSA.Resources.RevitParameters;
using System.Windows.Media.Animation;
using Autodesk.Revit.DB.Architecture;

namespace RevitOSA.Executing.Architecture
{
    #region Partitions
    [Transaction(TransactionMode.Manual)]
    public class LintelsInstalling : IExternalCommand
    {
        private List<Element> sourceElems;
        private VoidCache voidCache;
		private RebarHostCache wallCache;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count > 0)
            {
                SetElems.DoorsOrWindowsFromSelection(inputData, out sourceElems);
            }
            else try { SetElems.DoorsOrWindowsByUser(inputData, out sourceElems); }
                catch { return Result.Cancelled; }

            if (ModelSettings.Default.lintelFamily_IntId == -1 || ModelSettings.Default.lintelElementBarFamily_IntId == -1 || ModelSettings.Default.lintelElementCornerFamily_IntId == -1 || ModelSettings.Default.lintelElementRebarFamily_IntId == -1)
            {
                message = "Не выбраны семейства для расстановки перемычек в окне 'Настроек'. Команда отменена.";
                return Result.Failed;
            }

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                LintelUtils.families = null;
                LintelUtils.defaultlintelSyms = null;
                LintelCache.linkCollector = null;

                tx.Start("Расстановка перемычек");

				foreach (Element elem in sourceElems) 
				{ 
					FamilyInstance hostVoid = elem as FamilyInstance;
					if (hostVoid.Host is Wall && !RebarHostTools.IsHostIsConcrete(hostVoid.Host))
					{
						voidCache = new VoidCache(hostVoid);
						if (wallCache == null || wallCache.IntId != hostVoid.Host.Id.IntegerValue) wallCache = new WallCache(hostVoid.Host);
                        voidCache.HostCache = wallCache;

						double RH = Math.Round(voidCache.GetRemaningOfWallHeight()*304.8);
                        
						if (RH > 0 && voidCache.Geom.Dims.B >= 100 / 304.8)
						{
							LintelCache lintelCache = new LintelCache(voidCache);
							lintelCache.GetRequiredLintelData();
							voidCache.LintelCache = lintelCache;

                            voidCache.LintelCache.Type = LintelUtils.GetLintelType(inputData.Doc, voidCache);
                            if (voidCache.LintelCache.Type == null)
                                voidCache.LintelCache.Type = LintelUtils.CreateLintelType(inputData.Doc, voidCache);

                            SetVoidInstanceLintelParameters();

                            ElementParametersAssistant.InheritValuesForSubsFromHost(hostVoid.Host);

                            if ((voidCache.LintelCache.ElementsData.First().Section == CrossSectionType.Bar || voidCache.LintelCache.ElementsData.First().Section == CrossSectionType.Rebar)
                                && InstanceVoidCutUtils.CanBeCutWithVoid(voidCache.Host)
                                && !InstanceVoidCutUtils.InstanceVoidCutExists(voidCache.Host, voidCache.Elem)
                                && InstanceVoidCutUtils.IsVoidInstanceCuttingElement(voidCache.Elem))
                            {
                                InstanceVoidCutUtils.AddInstanceVoidCut(inputData.Doc, voidCache.Host, voidCache.Elem);
                            }

                        }

						else if (voidCache.Elem.GetParameters("Перемычка").Count > 0)
							voidCache.Elem.GetParameters("Перемычка").First().Set(0);
                    }
				}

                tx.Commit();
            }

            return Result.Succeeded;
        }

        private void SetVoidInstanceLintelParameters()
        {
            double lSupLeft = voidCache.LintelCache.ElementsData.First().LsupportLeft;
            double lSupRight = voidCache.LintelCache.ElementsData.First().LsupportRight;

            if (voidCache.Elem.GetParameters("Перемычка").Count > 0)
                voidCache.Elem.GetParameters("Перемычка").First().Set(1);

            if (voidCache.Elem.GetParameters("Тип перемычки").Count > 0)
                voidCache.Elem.GetParameters("Тип перемычки").First().Set(voidCache.LintelCache.Type.Id);

            if (voidCache.Elem.GetParameters("Смещение перемычки 1 по длине").Count > 0
                && voidCache.Elem.GetParameters("Одинаковое смещение").Count > 0)
            {
                voidCache.Elem.GetParameters("Одинаковое смещение").First().Set(1);
                
                double offset;
                if (voidCache.LintelCache.Boardering == LintelBoardering.Left) offset = -Math.Abs(lSupLeft - lSupRight) / 2;
                else offset = Math.Abs(lSupLeft - lSupRight) / 2;

                voidCache.Elem.GetParameters("Смещение перемычки 1 по длине").First().Set(offset);
            }

            if (voidCache.Elem.GetParameters("Уголок длина").Count > 0
                && voidCache.Elem.GetParameters("Уголок слева").Count > 0
                && voidCache.Elem.GetParameters("Уголок справа").Count > 0
                && voidCache.Elem.GetParameters("Уголок слева_Смещение по длине").Count > 0
                && voidCache.Elem.GetParameters("Уголок справа_Смещение по длине").Count > 0)
            {
                if (voidCache.LintelCache.Boardering == LintelBoardering.Left & voidCache.Geom.Dims.B > 250 / 304.8)
                {
                    voidCache.Elem.GetParameters("Уголок длина").First().Set(wallCache.Geom.Dims.T);
                    voidCache.Elem.GetParameters("Уголок слева").First().Set(1);
                    voidCache.Elem.GetParameters("Уголок справа").First().Set(0);
                    voidCache.Elem.GetParameters("Уголок слева_Смещение по длине").First().Set(lSupLeft + 10 / 304.8);
                }
                else if (voidCache.LintelCache.Boardering == LintelBoardering.Right & voidCache.Geom.Dims.B > 250 / 304.8)
                {
                    voidCache.Elem.GetParameters("Уголок длина").First().Set(wallCache.Geom.Dims.T);
                    voidCache.Elem.GetParameters("Уголок слева").First().Set(0);
                    voidCache.Elem.GetParameters("Уголок справа").First().Set(1);
                    voidCache.Elem.GetParameters("Уголок справа_Смещение по длине").First().Set(lSupRight + 10 / 304.8);
                }
                else if (voidCache.LintelCache.Boardering == LintelBoardering.Both)
                {
                    voidCache.Elem.GetParameters("Уголок длина").First().Set(wallCache.Geom.Dims.T);
                    voidCache.Elem.GetParameters("Уголок слева").First().Set(1);
                    voidCache.Elem.GetParameters("Уголок справа").First().Set(1);
                    voidCache.Elem.GetParameters("Уголок слева_Смещение по длине").First().Set(lSupLeft + 10 / 304.8);
                    voidCache.Elem.GetParameters("Уголок справа_Смещение по длине").First().Set(lSupRight + 10 / 304.8);
                }
                else
                {
                    voidCache.Elem.GetParameters("Уголок слева").First().Set(0);
                    voidCache.Elem.GetParameters("Уголок справа").First().Set(0);
                }
            }

            if (voidCache.Elem.GetParameters("Область видимости перемычки_Вниз").Count > 0)
                voidCache.Elem.GetParameters("Область видимости перемычки_Вниз").First().Set(voidCache.Geom.Dims.OffsetTop - voidCache.HostCache.Geom.Dims.OffsetBot);

            if (voidCache.Elem.GetParameters("Область видимости перемычки_Вверх").Count > 0)
                voidCache.Elem.GetParameters("Область видимости перемычки_Вверх").First().Set(voidCache.GetRemaningOfWallHeight());

            if (voidCache.Elem.GetParameters("Перемычка_Брусковая_Высота").Count > 0)
                voidCache.Elem.GetParameters("Перемычка_Брусковая_Высота").First().Set(voidCache.LintelCache.ElementsData.First().H);

            if (voidCache.Elem.GetParameters("Перемычка_Брусковая_Длина").Count > 0)
                voidCache.Elem.GetParameters("Перемычка_Брусковая_Длина").First().Set(voidCache.LintelCache.ElementsData.First().L-1/304.8);



            if (voidCache.Elem.get_Parameter(new Guid(p_Identity_Zone)) != null)
                voidCache.Elem.get_Parameter(new Guid(p_Identity_Zone)).Set(IdenityZones.lintels);
        }
    }
    #endregion

    #region Decor
    [Transaction(TransactionMode.Manual)]
    public class CalculateDecorForRoom : IExternalCommand
    {
        private List<Element> sourceElems;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count > 0)
            {
                SetElems.RoomsFromSelection(inputData, out sourceElems);
            }
            else
            {
                TaskDialog td = new TaskDialog("Расчет отделки помещения")
                {
                    MainInstruction = "Будет выполнен расчет для всех помещений, обнаруженных на активном виде. Продолжить?",
                    CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No
                };

                TaskDialogResult result = td.Show();
                if (result == TaskDialogResult.Yes)
                    sourceElems = new FilteredElementCollector(inputData.Doc, inputData.View.Id).OfCategory(BuiltInCategory.OST_Rooms).ToElements().ToList();
                else
                {
                    message = "Команда отменена пользователем.";
                    return Result.Cancelled;
                }    
            }

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start("Расчет отделки помещений");

                foreach (Element elem in sourceElems)
                {
                    RoomCache roomCache = new RoomCache(elem as Room);
                    RoomTools.SetDecorArea(roomCache);
                }

                tx.Commit();
            }
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class CreateDecorForRoom : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            

            return Result.Succeeded;
        }
    }

    #endregion
}