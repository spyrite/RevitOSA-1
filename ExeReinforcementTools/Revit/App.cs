using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

using PanelResource = RevitOSA.ExeReinforcementTools.Resources.RibbonTabStructure;

namespace RevitOSA.ExeReinforcementTools.Revit
{
    public class App : IExternalApplication
    {
        private const string TabName = "R.OSA";
        private const string PanelName = "Армирование";

        private static readonly string thisAssemblyPath = Assembly.GetExecutingAssembly().Location;
        private static RibbonPanel ribbonPanel;
        private static List<PushButtonData> pushButtonsData;

        public Result OnStartup(UIControlledApplication application)
        {
            application.CreateRibbonTab(TabName);
            application.CreateRibbonPanel(TabName, PanelName);

            //ribbonPanel = application.GetRibbonPanels(TabName).FirstOrDefault(p => p.Name == PanelName);
            //if (ribbonPanel == null) application.CreateRibbonPanel(TabName, PanelName);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_AssembleContainer", PanelResource.Button_AssembleContainer_Name, thisAssemblyPath, typeof(AssembleRebarContainer).FullName)
                {
                    ToolTip = PanelResource.Button_AssembleContainer_Short,
                    LongDescription = PanelResource.Button_AssembleContainer_Long,
                    //Image = new BitmapImage(new Uri(@"pack://application:,,,/ExeReinforcementTools;component/Resources/Images/AssembleRebarContainer_16x16.png")),
                    //LargeImage = new BitmapImage(new Uri(@"pack://application:,,,/ExeReinforcementTools;component/Resources/Images/AssembleRebarContainer_32x32.png"))
                },
                new PushButtonData("Button_DisassebmleContainer", PanelResource.Button_DisassembleContainer_Name, thisAssemblyPath, typeof(DisassembleRebarContainer).FullName)
                {
                    ToolTip = PanelResource.Button_DisassembleContainer_Short,
                    LongDescription = PanelResource.Button_DisassembleContainer_Long,
                    //Image = new BitmapImage(new Uri(@"pack://application:,,,/ExeReinforcementTools;component/Resources/Images/DisassembleRebarContainer_16x16.png")),
                    //LargeImage = new BitmapImage(new Uri(@"pack://application:,,,/ExeReinforcementTools;component/Resources/Images/DisassembleRebarContainer_32x32.png"))
                },
                new PushButtonData("Button_ContainerToAssembly", PanelResource.Button_ContainerToAssembly_Name, thisAssemblyPath, typeof(RebarContainerToAssembly).FullName)
                {
                    ToolTip = PanelResource.Button_ContainerToAssembly_Short,
                    LongDescription = PanelResource.Button_ContainerToAssembly_Long,
                    //Image = new BitmapImage(new Uri(@"pack://application:,,,/ExeReinforcementTools;component/Resources/Images/ContainerToAssembly_16x16.png")),
                    //LargeImage = new BitmapImage(new Uri(@"pack://application:,,,/ExeReinforcementTools;component/Resources/Images/ContainerToAssembly_32x32.png"))
                },
                new PushButtonData("Button_CopyReinforcement", PanelResource.Button_CopyReinforcement_Name, thisAssemblyPath, typeof(CopyReinforcement).FullName)
                {
                    ToolTip = PanelResource.Button_CopyReinforcement_Short,
                    LongDescription = PanelResource.Button_CopyReinforcement_Long,
                    //Image = new BitmapImage(new Uri(@"pack://application:,,,/ExeReinforcementTools;component/Resources/Images/CopyReinforcement_16x16.png")),
                    //LargeImage = new BitmapImage(new Uri(@"pack://application:,,,/ExeReinforcementTools;component/Resources/Images/CopyReinforcement_32x32.png"))
                },
                new PushButtonData("Button_DeleteReinforcement", PanelResource.Button_DeleteReinforcement_Name, thisAssemblyPath, typeof(DeleteReinforcement).FullName)
                {
                    ToolTip = PanelResource.Button_DeleteReinforcement_Short,
                    LongDescription = PanelResource.Button_DeleteReinforcement_Long,
                    //Image = new BitmapImage(new Uri(@"pack://application:,,,/ExeReinforcementTools;component/Resources/Images/DeleteReinforcement_16x16.png")),
                    //LargeImage = new BitmapImage(new Uri(@"pack://application:,,,/ExeReinforcementTools;component/Resources/Images/DeleteReinforcement_32x32.png"))
                },
                new PushButtonData("Button_MoveReinforcement", PanelResource.Button_MoveReinforcement_Name, thisAssemblyPath, typeof(MoveReinforcement).FullName)
                {
                    ToolTip = PanelResource.Button_MoveReinforcement_Short,
                    LongDescription = PanelResource.Button_MoveReinforcement_Long,
                    //Image = new BitmapImage(new Uri(@"pack://application:,,,/ExeReinforcementTools;component/Resources/Images/MoveReinforcement_16x16.png")),
                    //LargeImage = new BitmapImage(new Uri(@"pack://application:,,,/ExeReinforcementTools;component/Resources/Images/MoveReinforcement_32x32.png"))
                },
                new PushButtonData("Button_UpdateContainerHost", PanelResource.Button_UpdateContainerHost_Name, thisAssemblyPath, typeof(UpdateRebarContainerHost).FullName)
                {
                    ToolTip = PanelResource.Button_UpdateContainerHost_Short,
                    LongDescription = PanelResource.Button_UpdateContainerHost_Long,
                    //Image = new BitmapImage(new Uri(@"pack://application:,,,/ExeReinforcementTools;component/Resources/Images/UpdateRCHost_16x16.png")),
                    //LargeImage = new BitmapImage(new Uri(@"pack://application:,,,/ExeReinforcementTools;component/Resources/Images/UpdateRCHost_32x32.png"))
                },

            };

            ribbonPanel.AddStackedItems(pushButtonsData[0], pushButtonsData[1], pushButtonsData[2]);
            ribbonPanel.AddStackedItems(pushButtonsData[3], pushButtonsData[4], pushButtonsData[5]);
            ribbonPanel.AddItem(pushButtonsData[6]);

            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }
    }
}
