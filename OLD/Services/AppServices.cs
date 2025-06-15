using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Reflection;
using RevitOSA.Executing.CallingForms;
using RevitOSA.Executing.Common;
using RevitOSA.Executing.Drawings;
using RevitOSA.Executing.Structure;
using RevitOSA.Executing.Modelling;
using RevitOSA.Properties;
using RevitOSA.CoreResponding;
using RevitOSA.ProgrammingServices;
using System.Windows.Media.Imaging;
using System.Linq;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows;

using System.IO;
using Autodesk.Revit.DB.Structure;

using RTabAR = RevitOSA.Resources.RibbonTabArchitecture;
using PushButton = Autodesk.Revit.UI.PushButton;
using RTabStructure = RevitOSA.Resources.RibbonTabStructure;
using RTabModel = RevitOSA.Resources.RibbonTabModelling;
using RTabDraw = RevitOSA.Resources.RibbonTabDrawings;
using DocSettings = RevitOSA.Properties.Docs;
using RevitOSA.Executing.Architecture;
using RevitOSA.Executing.SelectionTools;
using System.Windows.Forms;
using TextBox = Autodesk.Revit.UI.TextBox;
using ComboBox = Autodesk.Revit.UI.ComboBox;

namespace RevitOSA.AppServices
{
    internal enum RibbonTabTextBoxNames
    {
        TransferFilePath,
    }

    internal enum RibbonTabComboBoxNames
    {
        StructureSwitch,
    }

    public class Application : IExternalApplication
    {
        internal static Dictionary<NotificationName, FailureDefinitionId> UserNotificationIds { get; private set; }
        public static readonly string ThisAssemblyPath = Assembly.GetExecutingAssembly().Location;
        internal static Dictionary<RibbonTabTextBoxNames, TextBox> ModellingRibbonTabTextBoxes { get; private set; }
        internal static Dictionary<RibbonTabComboBoxNames, ComboBox> ModellingRibbonTabComboBoxes { get; private set; }

        internal static Dictionary<string, RibbonPanel> ArchitectureRibbonTabPanels { get; private set; }
        internal static Dictionary<string, RibbonPanel> StructureRibbonTabPanels { get; private set; }
        internal static Dictionary<string, RibbonPanel> ModellingRibbonTabPanels { get; private set; }
        internal static Dictionary<string, RibbonPanel> DrawingRibbonTabPanels { get; private set; }


        private Autodesk.Revit.ApplicationServices.ControlledApplication application;

        public Result OnStartup(UIControlledApplication app)
        {
            application = app.ControlledApplication;
            string[] tabNames = { "ОСА.Модель", "ОСА.АР", "ОСА.КР", "ОСА.Чертежи"};
            foreach (string tabName in tabNames) app.CreateRibbonTab(tabName);
            ModellingRibbonTabTextBoxes = new Dictionary<RibbonTabTextBoxNames, TextBox>();
            ModellingRibbonTabComboBoxes = new Dictionary<RibbonTabComboBoxNames, ComboBox>();

            ArchitectureRibbonTabPanels = new Dictionary<string, RibbonPanel>();
            StructureRibbonTabPanels = new Dictionary<string, RibbonPanel>();
            ModellingRibbonTabPanels = new Dictionary<string, RibbonPanel>();
            DrawingRibbonTabPanels = new Dictionary<string, RibbonPanel>();

            //RibbonTabConfiguration.InitializeSwitchPanel(app, tabNames[0]);
            RibbonTabConfiguration.InitializeRebarPanel(app, tabNames[2]);
            RibbonTabConfiguration.InitializeContainerPanel(app, tabNames[2]);
            RibbonTabConfiguration.InitializeDrawSelectionPanel(app, tabNames[3]);
            RibbonTabConfiguration.InitializeDrawingPanel(app, tabNames[3]);
            RibbonTabConfiguration.InitializeSheetsPanel(app, tabNames[3]);
            RibbonTabConfiguration.InitializeSchedulesPanel(app, tabNames[3]);
            RibbonTabConfiguration.InitializeParametersAssistantPanel(app, tabNames[0]);
            RibbonTabConfiguration.InitializeDocTranferPanel(app, tabNames[0]);
            RibbonTabConfiguration.InitializeCleaningPanel(app, tabNames[0]);
            RibbonTabConfiguration.InitializePrintPanel(app, tabNames[3]);
            RibbonTabConfiguration.InitializeProgrammingServicePanel(app, tabNames[0]);
            RibbonTabConfiguration.InitializeModellingPanel(app, tabNames[0]);
            RibbonTabConfiguration.InitializeCIPanel(app, tabNames[2]);
            RibbonTabConfiguration.InitializeWorksetsPanel(app, tabNames[0]);
            RibbonTabConfiguration.InitializePartitionsPanel(app, tabNames[1]);
            RibbonTabConfiguration.InitializeARSelectionPanel(app, tabNames[1]);
            RibbonTabConfiguration.InitializeARDecorPanel(app, tabNames[1]);

            RegisterUserNotifications();
            SubscribingToEvents();

            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication app)
        {
            application = app.ControlledApplication;
            UnsubscribingToEvents();

            if (RibbonTabConfiguration.AICreationModeSwitch.Current == RibbonTabConfiguration.AICreationModeSwitch.GetItems()[0])
                Modelling.Default.aiCreation_IncludeAttachedComponents = false;
            else Modelling.Default.aiCreation_IncludeAttachedComponents = true;
            Modelling.Default.Save();

            return Result.Succeeded;
        }

        private static void RegisterUserNotifications()
        {
            UserNotificationIds = new Dictionary<NotificationName, FailureDefinitionId>();
            List<Notification> userNotifications = new List<Notification>()
            {
                new NewPapersizeAddedNotification(),
                new RCChangingHostNotification(),
                new DuplicateATDetectedNotification(),
                new UnableToSendToSTDFileDueMarkNotification(),
                new UnableToSendToSTDFileDueZoneNotification(),
                new SendedToSTDFileOverlappingExistAndDeletedNotification(),
                new UnableToDrawAreaReinforcementBordersNotification(),
                new UnableToDesignRebarNotification(),
            };
            foreach(Notification n in userNotifications) UserNotificationIds.Add(n.Name, n.DefinitionId);
        }

        private void SubscribingToEvents()
        {
            application.FamilyLoadingIntoDocument += new EventHandler<FamilyLoadingIntoDocumentEventArgs>(Handlers.RebarShapesAndContainers);
            //application.ApplicationInitialized += new EventHandler<ApplicationInitializedEventArgs>(Handlers.RibbonStructureTab_DefaultPanelsVisibility);
            //StructureRibbonTabComboBoxes[RibbonTabComboBoxNames.StructureSwitch].CurrentChanged += new EventHandler<ComboBoxCurrentChangedEventArgs>(Handlers.RibbonStructureTab_SwitchPanelsVisibility);
        }

        private void UnsubscribingToEvents()
        {
            application.FamilyLoadingIntoDocument -= new EventHandler<FamilyLoadingIntoDocumentEventArgs>(Handlers.RebarShapesAndContainers);
            //application.ApplicationInitialized -= new EventHandler<ApplicationInitializedEventArgs>(Handlers.RibbonStructureTab_DefaultPanelsVisibility);
            //StructureRibbonTabComboBoxes[RibbonTabComboBoxNames.StructureSwitch].CurrentChanged -= new EventHandler<ComboBoxCurrentChangedEventArgs>(Handlers.RibbonStructureTab_SwitchPanelsVisibility);
        }
    }

    internal class RibbonTabConfiguration
    {
        private static readonly string thisAssemblyPath = Assembly.GetExecutingAssembly().Location;
        private static RibbonPanel ribbonPanel;
        private static RadioButtonGroupData radioButtonGroupData;
        private static List<PushButtonData> pushButtonsData;
        private static List<PulldownButtonData> pulldownButtonsData;
        private static List<SplitButtonData> splitButtonsData;
        private static List<TextBoxData> textBoxesData;
        private static List<ComboBoxData> comboBoxesData;
        private static List<List<ComboBoxMemberData>> comboBoxesMembersData;
        private static List<ToggleButtonData> toggleButtonsData;

        internal static RadioButtonGroup AICreationModeSwitch;

        internal static void InitializeSwitchPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabModel.RibbonPanel_Tab1_Name);
            comboBoxesData = new List<ComboBoxData>
            {
                new ComboBoxData("PanelsSwitch")
            };
            comboBoxesMembersData = new List<List<ComboBoxMemberData>>
            {
                new List<ComboBoxMemberData>
                {
                    new ComboBoxMemberData("ComboBox_Switch_Reinforcement", RTabModel.ComboBox_Switch_Item1_Name),
                    new ComboBoxMemberData("ComboBox_Switch_Drawings", RTabModel.ComboBox_Switch_Item2_Name),
                    new ComboBoxMemberData("ComboBox_Switch_Transfer", RTabModel.ComboBox_Switch_Item3_Name),
                    new ComboBoxMemberData("ComboBox_Switch_Modelling", RTabModel.ComboBox_Switch_Item4_Name),
                    new ComboBoxMemberData("ComboBox_Switch_All", RTabModel.ComboBox_Switch_Item5_Name),
                }
            };
            ComboBox comboBox1 = ribbonPanel.AddItem(comboBoxesData[0]) as ComboBox;
            comboBox1.AddItems(comboBoxesMembersData[0]);
            Application.ModellingRibbonTabComboBoxes.Add(RibbonTabComboBoxNames.StructureSwitch, comboBox1);
        }
        internal static void InitializeContainerPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabStructure.RibbonPanel_Tab1_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_AssembleContainer", RTabStructure.Button_AssembleContainer_Name, thisAssemblyPath, typeof(AssembleRebarContainer).FullName)
                {
                    ToolTip = RTabStructure.Button_AssembleContainer_Short,
                    LongDescription = RTabStructure.Button_AssembleContainer_Long,
                    Image = ImageSourceFromBitmap(RTabStructure.AssembleRebarContainer_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabStructure.AssembleRebarContainer_32x32)
                },
                new PushButtonData("Button_DisassebmleContainer", RTabStructure.Button_DisassembleContainer_Name, thisAssemblyPath, typeof(DisassembleRebarContainer).FullName)
                {
                    ToolTip = RTabStructure.Button_DisassembleContainer_Short,
                    LongDescription = RTabStructure.Button_DisassembleContainer_Long,
                    Image = ImageSourceFromBitmap(RTabStructure.DisassembleRebarContainer_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabStructure.DisassembleRebarContainer_32x32)
                },
                new PushButtonData("Button_UpdateContainer", RTabStructure.Button_UpdateContainerHost_Name, thisAssemblyPath, typeof(UpdateRebarContainerHost).FullName)
                {
                    ToolTip = RTabStructure.Button_UpdateContainerHost_Short,
                    LongDescription = RTabStructure.Button_UpdateContainerHost_Long,
                    Image = ImageSourceFromBitmap(RTabStructure.UpdateRCHost_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabStructure.UpdateRCHost_32x32)
                },
                new PushButtonData("Button_SelectContainer", RTabStructure.Button_UpdateContainerHost_Name, thisAssemblyPath, typeof(UpdateRebarContainerHost).FullName)
                {
                    ToolTip = RTabStructure.Button_UpdateContainerHost_Short,
                    LongDescription = RTabStructure.Button_UpdateContainerHost_Long,
                    Image = ImageSourceFromBitmap(RTabStructure.UpdateRCHost_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabStructure.UpdateRCHost_32x32)
                },
                new PushButtonData("Button_ContainerToAssembly", RTabStructure.Button_ContainerToAssembly_Name, thisAssemblyPath, typeof(RebarContainerToAssembly).FullName)
                {
                    ToolTip = RTabStructure.Button_ContainerToAssembly_Short,
                    LongDescription = RTabStructure.Button_ContainerToAssembly_Long,
                    //Image = ImageSourceFromBitmap(RTabStructure.ContainerToAssembly_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabStructure.ContainerToAssembly_32x32)
                },
                /*new PushButtonData("Button_ContainerSettings", Button_ContainerSettings_Name, thisAssemblyPath, typeof(CallContainerSettingsForm).FullName)
                {
                    ToolTip = Button_ContainerSettings_Short,
                    LongDescription = Button_ContainerSettings_Long,
                    Image = ImageSourceFromBitmap(ViewCreationSettings_16x16),
                    LargeImage = ImageSourceFromBitmap(ViewCreationSettings_32x32)
                }*/
            };
            ribbonPanel.AddStackedItems(pushButtonsData[0], pushButtonsData[1], pushButtonsData[2]);
            ribbonPanel.AddItem(pushButtonsData[4]);
            /*ribbonPanel.AddSlideOut();
            ribbonPanel.AddItem(pushButtonsData[3]);*/
            Application.StructureRibbonTabPanels.Add(RTabStructure.RibbonPanel_Tab1_Name, ribbonPanel);
        }
        internal static void InitializeRebarPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabStructure.RibbonPanel_Tab3_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_PerformReinforcement", RTabStructure.Button_PerformReinforcement_Name, thisAssemblyPath, typeof(PerformReinforcement).FullName)
                {
                    ToolTip = RTabStructure.Button_PerformReinforcement_Short,
                    LongDescription = RTabStructure.Button_PerformReinforcement_Long,
                    Image = ImageSourceFromBitmap(RTabStructure.PerformReinforcement_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabStructure.PerformReinforcement_32x32)
                },
                new PushButtonData("Button_SelectRebars", RTabStructure.Button_SelectRebars_Name, thisAssemblyPath, typeof(SelectRebars).FullName)
                {
                    ToolTip = RTabStructure.Button_SelectRebars_Short,
                    LongDescription = RTabStructure.Button_SelectRebars_Long,
                    Image = ImageSourceFromBitmap(RTabStructure.SelectRebars_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabStructure.SelectRebars_32x32)
                },
                new PushButtonData("Button_CopyReinforcement", RTabStructure.Button_CopyReinforcement_Name, thisAssemblyPath, typeof(CopyReinforcement).FullName)
                {
                    ToolTip = RTabStructure.Button_CopyReinforcement_Short,
                    LongDescription = RTabStructure.Button_CopyReinforcement_Long,
                    Image = ImageSourceFromBitmap(RTabStructure.CopyReinforcement_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabStructure.CopyReinforcement_32x32)
                },
                new PushButtonData("Button_DeleteReinforcement", RTabStructure.Button_DeleteReinforcement_Name, thisAssemblyPath, typeof(DeleteReinforcement).FullName)
                {
                    ToolTip = RTabStructure.Button_DeleteReinforcement_Short,
                    LongDescription = RTabStructure.Button_DeleteReinforcement_Long,
                    Image = ImageSourceFromBitmap(RTabStructure.DeleteReinforcement_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabStructure.DeleteReinforcement_32x32)
                },
                new PushButtonData("Button_MoveReinforcement", RTabStructure.Button_MoveReinforcement_Name, thisAssemblyPath, typeof(MoveReinforcement).FullName)
                {
                    ToolTip = RTabStructure.Button_MoveReinforcement_Short,
                    LongDescription = RTabStructure.Button_MoveReinforcement_Long,
                    Image = ImageSourceFromBitmap(RTabStructure.CopyReinforcement_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabStructure.CopyReinforcement_32x32)
                },
                new PushButtonData("Button_SelectHosts", RTabStructure.Button_SelectHosts_Name, thisAssemblyPath, typeof(SelectRebarHosts).FullName)
                {
                    ToolTip = RTabStructure.Button_SelectHosts_Short,
                    LongDescription = RTabStructure.Button_SelectHosts_Long,
                    Image = ImageSourceFromBitmap(RTabStructure.SelectReinforcement_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabStructure.SelectReinforcement_32x32)
                },
                new PushButtonData("Button_ReinforcementTransferSettings", RTabStructure.Button_ReinforcementTransferSettings_Name, thisAssemblyPath, typeof(CallReinforcementTransferSettingsForm).FullName)
                {
                    ToolTip = RTabStructure.Button_ReinforcementTransferSettings_Short,
                    LongDescription = RTabStructure.Button_ReinforcementTransferSettings_Long,
                    Image = ImageSourceFromBitmap(RTabStructure.ReinforcementTransferSettings_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabStructure.ReinforcementTransferSettings_32x32)
                },
                new PushButtonData("Button_OverrideHostGraphics", RTabStructure.Button_OverrideHostGraphics_Name, thisAssemblyPath, typeof(OverrideHostGraphics).FullName)
                {
                    ToolTip = RTabStructure.Button_OverrideHostGraphics_Short,
                    LongDescription = RTabStructure.Button_OverrideHostGraphics_Long,
                    //Image = ImageSourceFromBitmap(RTabStructure.OverrideHostGraphics_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabStructure.OverrideHostGraphics_32x32)
                },
                new PushButtonData("Button_ReinforcementSettings", RTabStructure.Button_ReinforcementSettings_Name, thisAssemblyPath, typeof(CallReinforcementSettingsForm).FullName)
                {
                    ToolTip = RTabStructure.Button_ReinforcementSettings_Short,
                    LongDescription = RTabStructure.Button_ReinforcementSettings_Long,
                    //Image = ImageSourceFromBitmap(RTabStructure.ReinforcementSettings_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabStructure.ReinforcementSettings_32x32)
                },
                new PushButtonData("Button_ComposeRebarFromRebarSegments", RTabStructure.Button_ComposeRebarFromRebarSegments_Name, thisAssemblyPath, typeof(ComposeRebarFromRebarSegments).FullName)
                {
                    ToolTip = RTabStructure.Button_ComposeRebarFromRebarSegments_Short,
                    LongDescription = RTabStructure.Button_ComposeRebarFromRebarSegments_Long,
                    //Image = ImageSourceFromBitmap(RTabStructure.ComposeRebarFromRebarSegments_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabStructure.ComposeRebarFromRebarSegments_32x32)
                },
                new PushButtonData("Button_DecomposeRebarToRebarSegments", RTabStructure.Button_DecomposeRebarToRebarSegments_Name, thisAssemblyPath, typeof(DecomposeRebarToRebarSegments).FullName)
                {
                    ToolTip = RTabStructure.Button_DecomposeRebarToRebarSegments_Short,
                    LongDescription = RTabStructure.Button_DecomposeRebarToRebarSegments_Long,
                    //Image = ImageSourceFromBitmap(RTabStructure.DecomposeRebarToRebarSegments_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabStructure.DecomposeRebarToRebarSegments_32x32)
                },
                new PushButtonData("Button_RebarCoversToZero", RTabStructure.Button_RebarCoversToZero_Name, thisAssemblyPath, typeof(RebarCoversToZero).FullName)
                {
                    ToolTip = RTabStructure.Button_RebarCoversToZero_Short,
                    LongDescription = RTabStructure.Button_RebarCoversToZero_Long,
                    //Image = ImageSourceFromBitmap(RTabStructure.RebarCoversToZero_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabStructure.RebarCoversToZero_32x32)
                },
            };
            pulldownButtonsData = new List<PulldownButtonData>
            {
                new PulldownButtonData("PDButton_ReinforcementTranslation", RTabStructure.PDButton_ReinforcementTransfer_Name)
                {
                    ToolTip = RTabStructure.PDButton_ReinforcementTransfer_Short,
                    LongDescription = RTabStructure.PDButton_ReinforcementTransfer_Long,
                    Image = ImageSourceFromBitmap(RTabStructure.ReinforcementTranslation_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabStructure.ReinforcementTranslation_32x32)
                },
                new PulldownButtonData("PDButton_SelectReinforcement", RTabStructure.PDButton_SelectReinforcement_Name)
                {
                    ToolTip = RTabStructure.PDButton_SelectReinforcement_Short,
                    LongDescription = RTabStructure.PDButton_SelectReinforcement_Long,
                    Image = ImageSourceFromBitmap(RTabStructure.SelectReinforcement_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabStructure.SelectReinforcement_32x32)
                },
                new PulldownButtonData("PDButton_RebarOperations", RTabStructure.PDButton_RebarOperations_Name)
                {
                    ToolTip = RTabStructure.PDButton_RebarOperations_Short,
                    LongDescription = RTabStructure.PDButton_RebarOperations_Long,
                    //Image = ImageSourceFromBitmap(RTabStructure.RebarOperations_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabStructure.RebarOperations_32x32)
                }
            };

            PushButton pushButton = ribbonPanel.AddItem(pushButtonsData[0]) as PushButton;
            List<RibbonItem> ribbonItems = ribbonPanel.AddStackedItems(pulldownButtonsData[1], pulldownButtonsData[0], pushButtonsData[3]).ToList();
            PulldownButton pullDownButton = ribbonItems[0] as PulldownButton;
            pullDownButton.AddPushButton(pushButtonsData[1]);
            pullDownButton.AddPushButton(pushButtonsData[5]);
            pullDownButton = ribbonItems[1] as PulldownButton;
            pullDownButton.AddPushButton(pushButtonsData[2]);
            pullDownButton.AddPushButton(pushButtonsData[4]);
            pullDownButton.AddPushButton(pushButtonsData[6]);

            ribbonItems = ribbonPanel.AddStackedItems(pushButtonsData[7], pulldownButtonsData[2], pushButtonsData[11]).ToList();
            pullDownButton = ribbonItems[1] as PulldownButton;
            PushButton pushButton1 = pullDownButton.AddPushButton(pushButtonsData[9]);
            pushButton1.Enabled = false;
            pullDownButton.AddPushButton(pushButtonsData[10]);

            ribbonPanel.AddSlideOut();
            ribbonPanel.AddItem(pushButtonsData[8]);
            Application.StructureRibbonTabPanels.Add(RTabStructure.RibbonPanel_Tab3_Name, ribbonPanel);
        }
        internal static void InitializeCIPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabStructure.RibbonPanel_Tab2_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_PerformCICreation", RTabStructure.Button_PerformCICreation_Name, thisAssemblyPath, typeof(PerformCICreation).FullName)
                {
                    ToolTip = RTabStructure.Button_PerformCICreation_Short,
                    LongDescription = RTabStructure.Button_PerformCICreation_Long,
                    //Image = ImageSourceFromBitmap(RTabStructure.PerformCICreation_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabStructure.PerformCICreation_32x32)
                },
                new PushButtonData("Button_CallCISettingsForm", RTabStructure.Button_CICreationSettings_Name, thisAssemblyPath, typeof(CallCISettingsForm).FullName)
                {
                    ToolTip = RTabStructure.Button_CICreationSettings_Short,
                    LongDescription = RTabStructure.Button_CICreationSettings_Long,
                    //Image = ImageSourceFromBitmap(RTabStructure.PerformCICreation_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabStructure.PerformCICreation_32x32)
                }
            };
            ribbonPanel.AddItem(pushButtonsData[0]);
            ribbonPanel.AddSlideOut();
            ribbonPanel.AddItem(pushButtonsData[1]);
            Application.StructureRibbonTabPanels.Add(RTabStructure.RibbonPanel_Tab2_Name, ribbonPanel);

        }
        internal static void InitializeDrawSelectionPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabDraw.RibbonPanel_Tab5_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_SelectTagsForSelection", RTabDraw.Button_SelectTagsForSelection_Name, thisAssemblyPath, typeof(SelectTagsForSelection).FullName)
                {
                    ToolTip = RTabDraw.Button_SelectTagsForSelection_Short,
                    LongDescription = RTabDraw.Button_SelectTagsForSelection_Long,
                    //Image = ImageSourceFromBitmap(RTabDraw.Button_SelectTagsForSelection_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabDraw.Button_SelectTagsForSelection_32x32)
                },

            };
            ribbonPanel.AddItem(pushButtonsData[0]);
            Application.DrawingRibbonTabPanels.Add(RTabDraw.RibbonPanel_Tab5_Name, ribbonPanel);
        }
        internal static void InitializeDrawingPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabDraw.RibbonPanel_Tab1_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_PerformViewsCreation", RTabDraw.Button_PerformViewsCreation_Name, thisAssemblyPath, typeof(PerformViewsCreation).FullName)
                {
                    ToolTip = RTabDraw.Button_PerformViewsCreation_Short,
                    LongDescription = RTabDraw.Button_PerformViewsCreation_Long,
                    Image = ImageSourceFromBitmap(RTabDraw.PerformViewsCreation_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabDraw.PerformViewsCreation_32x32)
                },
                new PushButtonData("Button_DrawCropLines", RTabDraw.Button_DrawViewBorders_Name, thisAssemblyPath, typeof(DrawViewBorders).FullName)
                {
                    ToolTip = RTabDraw.Button_DrawViewBorders_Short,
                    LongDescription = RTabDraw.Button_DrawViewBorders_Long,
                    Image = ImageSourceFromBitmap(RTabDraw.DrawViewBorders_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabDraw.DrawViewBorders_32x32)
                },
                new PushButtonData("Button_DesignRebarPresentation", RTabDraw.Button_DesignRebarPresentation_Name, thisAssemblyPath, typeof(DesignRebarPresentation).FullName)
                {
                    ToolTip = RTabDraw.Button_DesignRebarPresentation_Short,
                    LongDescription = RTabDraw.Button_DesignRebarPresentation_Long,
                    Image = ImageSourceFromBitmap(RTabDraw.DesignRebarPresentation_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabDraw.DesignRebarPresentation_32x32)
                },
                new PushButtonData("Button_DrawingSettings", RTabDraw.Button_DrawingSettings_Name, thisAssemblyPath, typeof(CallAnnotationsSettingsForm).FullName)
                {
                    ToolTip = RTabDraw.Button_DrawingSettings_Short,
                    LongDescription = RTabDraw.Button_DrawingSettings_Long,
                    Image = ImageSourceFromBitmap(RTabDraw.DrawingSettings_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabDraw.DrawingSettings_32x32)
                },
                new PushButtonData("Button_ViewCreationSettings", RTabDraw.Button_ViewCreationSettings_Name, thisAssemblyPath, typeof(CallViewCreationSettingsForm).FullName)
                {
                    ToolTip = RTabDraw.Button_ViewCreationSettings_Short,
                    LongDescription = RTabDraw.Button_ViewCreationSettings_Long,
                    Image = ImageSourceFromBitmap(RTabDraw.ViewCreationSettings_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabDraw.ViewCreationSettings_32x32)
                },
                new PushButtonData("Button_ScheduleMarking", RTabDraw.Button_ScheduleMarking_Name, thisAssemblyPath, typeof(ScheduleMarking).FullName)
                {
                    ToolTip = RTabDraw.Button_ScheduleMarking_Short,
                    LongDescription = RTabDraw.Button_ScheduleMarking_Long,
                    Image = ImageSourceFromBitmap(RTabDraw.ScheduleMarking_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabDraw.ScheduleMarking_32x32)
                },
                new PushButtonData("Button_MarkingMode", RTabDraw.Button_MarkingMode_Name, thisAssemblyPath, typeof(CallMarkingModeForm).FullName)
                {
                    ToolTip = RTabDraw.Button_MarkingMode_Short,
                    LongDescription = RTabDraw.Button_MarkingMode_Long,
                    Image = ImageSourceFromBitmap(RTabDraw.MarkingMode_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabDraw.MarkingMode_32x32)
                }
            };

            ribbonPanel.AddStackedItems(pushButtonsData[0], pushButtonsData[1], pushButtonsData[2]);
            ribbonPanel.AddItem(pushButtonsData[5]);
            ribbonPanel.AddSlideOut();
            ribbonPanel.AddStackedItems(pushButtonsData[3], pushButtonsData[4], pushButtonsData[6]);
            Application.DrawingRibbonTabPanels.Add(RTabDraw.RibbonPanel_Tab1_Name, ribbonPanel);
        }
        internal static void InitializeSheetsPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabDraw.RibbonPanel_Tab3_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_CreateViewSheets", RTabDraw.Button_CreateViewSheets_Name, thisAssemblyPath, typeof(PerformSheetsCreation).FullName)
                {
                    ToolTip = RTabDraw.Button_CreateViewSheets_Short,
                    LongDescription = RTabDraw.Button_CreateViewSheets_Long,
                    Image = ImageSourceFromBitmap(RTabDraw.CreateViewSheets_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabDraw.CreateViewSheets_32x32)
                },
                new PushButtonData("Button_PerformSheetAssembly", RTabDraw.Button_PerformSheetAssembly_Name, thisAssemblyPath, typeof(PerformSheetAssembly).FullName)
                {
                    ToolTip = RTabDraw.Button_PerformSheetAssembly_Short,
                    LongDescription = RTabDraw.Button_PerformSheetAssembly_Long,
                    Image = ImageSourceFromBitmap(RTabDraw.PerformSheetAssembly_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabDraw.PerformSheetAssembly_32x32)
                },
                new PushButtonData("Button_SheetsEnumerate",RTabDraw.Button_EnumerateSheets_Name, thisAssemblyPath, typeof(EnumerateSheets).FullName)
                {
                    ToolTip = RTabDraw.Button_EnumerateSheets_Short,
                    LongDescription = RTabDraw.Button_EnumerateSheets_Long,
                    Image = ImageSourceFromBitmap(RTabDraw.EnumerateSheets_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabDraw.EnumerateSheets_32x32)
                },
            };

            ribbonPanel.AddStackedItems(pushButtonsData[0], pushButtonsData[1], pushButtonsData[2]);
            Application.DrawingRibbonTabPanels.Add(RTabDraw.RibbonPanel_Tab3_Name, ribbonPanel);
        }
        internal static void InitializeSchedulesPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabDraw.RibbonPanel_Tab4_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_FillSchedulesList", RTabDraw.Button_FillSchedulesList_Name, thisAssemblyPath, typeof(FillSchedulesList).FullName)
                {
                    ToolTip = RTabDraw.Button_FillSchedulesList_Short,
                    LongDescription = RTabDraw.Button_FillSchedulesList_Long,
                    //Image = ImageSourceFromBitmap(RTabDraw.FillSchedulesList_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabDraw.FillSchedulesList_32x32)
                },
                new PushButtonData("Button_PlacingSheetRefsOnSheets", RTabDraw.Button_PlacingSheetRefsOnSheets_Name, thisAssemblyPath, typeof(PlacingSheetRefsOnSheets).FullName)
                {
                    ToolTip = RTabDraw.Button_PlacingSheetRefsOnSheets_Short,
                    LongDescription = RTabDraw.Button_PlacingSheetRefsOnSheets_Long,
                    //Image = ImageSourceFromBitmap(RTabDraw.PlacingSheetRefsOnSheets_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabDraw.PlacingSheetRefsOnSheets_32x32)
                },
                new PushButtonData("Button_ScheduleMassCalculation", RTabDraw.Button_ScheduleMassCalculation_Name, thisAssemblyPath, typeof(ScheduleMassCalculation).FullName)
                {
                    ToolTip = RTabDraw.Button_ScheduleMassCalculation_Short,
                    LongDescription = RTabDraw.Button_ScheduleMassCalculation_Long,
                    //Image = ImageSourceFromBitmap(RTabDraw.ScheduleMassCalculation_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabDraw.ScheduleMassCalculation_32x32)
                }
            };

            List<RibbonItem> ribbonItems = ribbonPanel.AddStackedItems(pushButtonsData[0], pushButtonsData[1], pushButtonsData[2]).ToList();
            //PushButton pushButton = ribbonItems[1] as PushButton;
            //pushButton.Enabled = false;
            Application.DrawingRibbonTabPanels.Add(RTabDraw.RibbonPanel_Tab4_Name, ribbonPanel);
        }
        internal static void InitializeParametersAssistantPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabModel.RibbonPanel_Tab6_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_ElementParameterLegacy", RTabModel.Button_ElementParametersLegacy_Name, thisAssemblyPath, typeof(ElementParametersLegacy).FullName)
                {
                    ToolTip = RTabModel.Button_ElementParametersLegacy_Short,
                    LongDescription = RTabModel.Button_ElementParametersLegacy_Long,
                    Image = ImageSourceFromBitmap(RTabModel.ElementParameterLegacy_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabModel.ElementParameterLegacy_32x32)
                },
                new PushButtonData("Button_ElementParameterAssign", RTabModel.Button_ElementParametersAssign_Name, thisAssemblyPath, typeof(ElementParametersAssign).FullName)
                {
                    ToolTip = RTabModel.Button_ElementParametersAssign_Short,
                    LongDescription = RTabModel.Button_ElementParametersAssign_Long,
                    //Image = ImageSourceFromBitmap(RTabModel.ElementParameterAssign_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabModel.ElementParameterAssign_32x32)
                },
                new PushButtonData("Button_ElementParametersAssistantSettings", RTabModel.Button_ElementParametersAssistantSettings_Name, thisAssemblyPath, typeof(CallElementParametersAssistantSettingsForm).FullName)
                {
                    ToolTip = RTabModel.Button_ElementParametersAssistantSettings_Short,
                    LongDescription = RTabModel.Button_ElementParametersAssistantSettings_Long,
                    Image = ImageSourceFromBitmap(RTabModel.ElementParameterAssistantSettings_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabModel.ElementParameterAssistantSettings_32x32)
                }
            };
            radioButtonGroupData = new RadioButtonGroupData("ElementParametersAssistant_ModeSwitch");
            toggleButtonsData = new List<ToggleButtonData>
            {
                new ToggleButtonData("ToggleButton_ElementParametersAssistant_Mode1", RTabModel.ToggleButton_ElementParametersAssistant_Mode1_Name, thisAssemblyPath, typeof(SwitchElementParametersAssistantToMode1).FullName)
                {
                    ToolTip = RTabModel.ToggleButton_ElementParametersAssistant_Mode1_Short,
                    LongDescription = RTabModel.ToggleButton_ElementParametersAssistant_Mode1_Long,
                    Image = ImageSourceFromBitmap(RTabModel.ElementParameterAssistant_Mode1_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabModel.ElementParameterAssistant_Mode1_32x32)
                },
                new ToggleButtonData("ToggleButton_ElementParametersAssistant_Mode2", RTabModel.ToggleButton_ElementParametersAssistant_Mode2_Name, thisAssemblyPath, typeof(SwitchElementParametersAssistantToMode2).FullName)
                {
                    ToolTip = RTabModel.ToggleButton_ElementParametersAssistant_Mode2_Short,
                    LongDescription = RTabModel.ToggleButton_ElementParametersAssistant_Mode2_Long,
                    Image = ImageSourceFromBitmap(RTabModel.ElementParameterAssistant_Mode2_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabModel.ElementParameterAssistant_Mode2_32x32)
                },
            };
            
            ribbonPanel.AddStackedItems(pushButtonsData[0], pushButtonsData[1], pushButtonsData[2]);

            ribbonPanel.AddItem(radioButtonGroupData);
            RadioButtonGroup radioButtonGroup = ribbonPanel.GetItems().Last() as RadioButtonGroup;
            radioButtonGroup.AddItems(toggleButtonsData);
            if (ElementParametersAssistant.Default.settingsForm_CallAfterEverySelection) radioButtonGroup.Current = radioButtonGroup.GetItems()[0];
            else radioButtonGroup.Current = radioButtonGroup.GetItems()[1];

            Application.ModellingRibbonTabPanels.Add(RTabModel.RibbonPanel_Tab6_Name, ribbonPanel);
        }
        internal static void InitializeDocTranferPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabModel.RibbonPanel_Tab3_Name);
            textBoxesData = new List<TextBoxData>
            {
                new TextBoxData("TextBox_TransferFilePath")
            };
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_GetTransferFilePath",RTabModel.Button_GetTransferFilePath_Name, thisAssemblyPath, typeof(GetTransferFilePath).FullName)
                {
                    ToolTip = RTabModel.Button_GetTransferFilePath_Short,
                    LongDescription = RTabModel.Button_GetTransferFilePath_Long,
                    Image = ImageSourceFromBitmap(RTabModel.GetTransferFilePath_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabModel.GetTransferFilePath_32x32)
                },
                new PushButtonData("Button_SendToStructureDetailsRVTFile",RTabModel.Button_SendToStructureDetailsRVTFile_Name, thisAssemblyPath, typeof(SendToStructureDetailsRVTFile).FullName)
                {
                    ToolTip = RTabModel.Button_SendToStructureDetailsRVTFile_Short,
                    LongDescription = RTabModel.Button_SendToStructureDetailsRVTFile_Long,
                    Image = ImageSourceFromBitmap(RTabModel.SendToStructureDetailsRVTFile_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabModel.SendToStructureDetailsRVTFile_32x32)
                },
                new PushButtonData("Button_TransferProjectStandards",RTabModel.Button_TransferProjectStandards_Name, thisAssemblyPath, typeof(TransferProjectStandards).FullName)
                {
                    ToolTip = RTabModel.Button_TransferProjectStandards_Short,
                    LongDescription = RTabModel.Button_TransferProjectStandards_Long,
                    Image = ImageSourceFromBitmap(RTabModel.TransferProjectStandards_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabModel.TransferProjectStandards_32x32)
                },
                new PushButtonData("Button_ExtractVoidsFromLink",RTabModel.Button_ExtractVoidsFromLink_Name, thisAssemblyPath, typeof(ExtractVoidsFromLink).FullName)
                {
                    ToolTip = RTabModel.Button_ExtractVoidsFromLink_Short,
                    LongDescription = RTabModel.Button_ExtractVoidsFromLink_Long,
                    //Image = ImageSourceFromBitmap(RTabModel.ExtractVoidsFromLink_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabModel.ExtractVoidsFromLink_32x32)
                },
                new PushButtonData("Button_ElementTransferSettings",RTabModel.Button_ElementTransferSettings_Name, thisAssemblyPath, typeof(CallElementTransferSettingsForm).FullName)
                {
                    ToolTip = RTabModel.Button_ElementTransferSettings_Short,
                    LongDescription = RTabModel.Button_ElementTransferSettings_Long,
                    //Image = ImageSourceFromBitmap(RTabModel.ElementTransferSettings_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabModel.ElementTransferSettings_32x32)
                },
            };
            List<RibbonItem> ribbonItems = ribbonPanel.AddStackedItems(textBoxesData[0], pushButtonsData[0], pushButtonsData[1]).ToList();
            Application.ModellingRibbonTabTextBoxes.Add(RibbonTabTextBoxNames.TransferFilePath, ribbonItems[0] as TextBox);
            UpdateTextBox_TransferFilePath();
            ribbonPanel.AddStackedItems(pushButtonsData[2], pushButtonsData[3]);
            ribbonPanel.AddSlideOut();
            ribbonPanel.AddItem(pushButtonsData[4]);
            Application.ModellingRibbonTabPanels.Add(RTabModel.RibbonPanel_Tab3_Name, ribbonPanel);
        }
        internal static void InitializeCleaningPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabModel.RibbonPanel_Tab4_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_DeleteDuplicates", RTabModel.Button_DeleteDuplicates_Name, thisAssemblyPath, typeof(DeleteDuplicates).FullName)
                {
                    ToolTip = RTabModel.Button_DeleteDuplicates_Short,
                    LongDescription = RTabModel.Button_DeleteDuplicates_Long,
                    Image = ImageSourceFromBitmap(RTabModel.DeleteDuplicates_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabModel.DeleteDuplicates_32x32)
                },
                new PushButtonData("Button_AdaptFamily", RTabModel.Button_AdaptFamily_Name, thisAssemblyPath, typeof(AdaptFamily).FullName)
                {
                    ToolTip = RTabModel.Button_AdaptFamily_Short,
                    LongDescription = RTabModel.Button_AdaptFamily_Long,
                    //Image = ImageSourceFromBitmap(DeleteDuplicates_16x16),
                    //LargeImage = ImageSourceFromBitmap(DeleteDuplicates_32x32)
                },
                new PushButtonData("Button_AdaptProject", RTabModel.Button_AdaptProject_Name, thisAssemblyPath, typeof(AdaptProject).FullName)
                {
                    ToolTip = RTabModel.Button_AdaptProject_Short,
                    LongDescription = RTabModel.Button_AdaptProject_Long,
                    //Image = ImageSourceFromBitmap(DeleteDuplicates_16x16),
                    //LargeImage = ImageSourceFromBitmap(DeleteDuplicates_32x32)
                },
                new PushButtonData("Button_AdaptFamilySettings", RTabModel.Button_AdaptFamilySettings_Name, thisAssemblyPath, typeof(CallAdaptFamilySettingsForm).FullName)
                {
                    ToolTip = RTabModel.Button_AdaptFamilySettings_Short,
                    LongDescription = RTabModel.Button_AdaptFamilySettings_Long,
                    //Image = ImageSourceFromBitmap(RTabModel.AdaptFamilySettings_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabModel.AdaptFamilySettings_32x32)
                },
            };
            splitButtonsData = new List<SplitButtonData>
            {
                new SplitButtonData("SButton_AdaptFamilyTools", RTabModel.SButton_AdaptFamilyTools_Name)
                {
                    ToolTip = RTabModel.SButton_AdaptFamilyTools_Short,
                    LongDescription = RTabModel.SButton_AdaptFamilyTools_Long,
                    //Image = ImageSourceFromBitmap(RTabModel.AdaptFamilyTools_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabModel.AdaptFamilyTools_32x32)
                }
            };

            List<RibbonItem> ribbonItems = ribbonPanel.AddStackedItems(pushButtonsData[0], splitButtonsData[0], pushButtonsData[2]).ToList();
            SplitButton splitButton = ribbonItems[1] as SplitButton;
            PushButton pushButton = splitButton.AddPushButton(pushButtonsData[1]);
            splitButton.AddPushButton(pushButtonsData[3]);
            splitButton.CurrentButton = pushButton;

            Application.ModellingRibbonTabPanels.Add(RTabModel.RibbonPanel_Tab4_Name, ribbonPanel);
        }
        internal static void InitializePrintPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabDraw.RibbonPanel_Tab2_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_PrintPDF", RTabDraw.Button_PrintPDF_Name, thisAssemblyPath, typeof(PrintSelectedSheets).FullName)
                {
                    ToolTip =  RTabDraw.Button_PrintPDF_Short,
                    LongDescription =  RTabDraw.Button_PrintPDF_Long,
                    Image = ImageSourceFromBitmap(RTabDraw.PrintPDF_16x16),
                    LargeImage = ImageSourceFromBitmap( RTabDraw.PrintPDF_32x32)
                },
                new PushButtonData("Button_PrintSettings", RTabDraw.Button_PrintSettings_Name, thisAssemblyPath, typeof(CallPrintSettingsForm).FullName)
                {
                    ToolTip = RTabDraw.Button_PrintSettings_Short,
                    LongDescription = RTabDraw.Button_PrintSettings_Long,
                    //Image = ImageSourceFromBitmap(RTabDraw.ViewCreationSettings_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabDraw.ViewCreationSettings_32x32)
                }

            };
            ribbonPanel.AddItem(pushButtonsData[0]);
            ribbonPanel.AddSlideOut();
            ribbonPanel.AddItem(pushButtonsData[1]);
            Application.DrawingRibbonTabPanels.Add(RTabDraw.RibbonPanel_Tab2_Name, ribbonPanel);
        }
        internal static void InitializeProgrammingServicePanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabModel.RibbonPanel_Tab5_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_TestDrive", RTabModel.Button_TestDrive_Name, thisAssemblyPath, typeof(TestBlock).FullName)
                {
                    ToolTip = RTabModel.Button_TestDrive_Short,
                    LongDescription = RTabModel.Button_TestDrive_Long,
                    Image = ImageSourceFromBitmap(RTabModel.TestDrive_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabModel.TestDrive_32x32)
                }
            };
            ribbonPanel.AddItem(pushButtonsData[0]);
            Application.ModellingRibbonTabPanels.Add(RTabModel.RibbonPanel_Tab5_Name, ribbonPanel);
        }
        internal static void InitializeModellingPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabModel.RibbonPanel_Tab2_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_ReplacingSystemOpeningsByFamilies", RTabModel.Button_ReplacingSystemOpeningsByFamilies_Name, thisAssemblyPath, typeof(ReplacingSystemOpeningsByFamilies).FullName)
                {
                    ToolTip = RTabModel.Button_ReplacingSystemOpeningsByFamilies_Short,
                    LongDescription = RTabModel.Button_ReplacingSystemOpeningsByFamilies_Long,
                    //Image = ImageSourceFromBitmap(TestDrive_16x16),
                    //LargeImage = ImageSourceFromBitmap(TestDrive_32x32)
                },
                new PushButtonData("Button_MassUnjoinGeometry", RTabModel.Button_MassUnjoinGeometry_Name, thisAssemblyPath, typeof(MassUnjoinGeometry).FullName)
                {
                    ToolTip = RTabModel.Button_MassUnjoinGeometry_Short,
                    LongDescription = RTabModel.Button_MassUnjoinGeometry_Long,
                    //Image = ImageSourceFromBitmap(TestDrive_16x16),
                    //LargeImage = ImageSourceFromBitmap(TestDrive_32x32)
                },
                new PushButtonData("Button_FamilyToAssembly", RTabModel.Button_FamilyToAssembly_Name, thisAssemblyPath, typeof(FamilyToAssembly).FullName)
                {
                    ToolTip = RTabModel.Button_FamilyToAssembly_Short,
                    LongDescription = RTabModel.Button_FamilyToAssembly_Long,
                    //Image = ImageSourceFromBitmap(TestDrive_16x16),
                    //LargeImage = ImageSourceFromBitmap(TestDrive_32x32)
                },
                new PushButtonData("Button_SetElemPhase", RTabModel.Button_SetElemPhase_Name, thisAssemblyPath, typeof(SetElemPhase).FullName)
                {
                    ToolTip = RTabModel.Button_SetElemPhase_Short,
                    LongDescription = RTabModel.Button_SetElemPhase_Long,
                    Image = ImageSourceFromBitmap(RTabModel.SetElemPhase_16х16),
                    LargeImage = ImageSourceFromBitmap(RTabModel.SetElemPhase_32х32)
                },
                new PushButtonData("Button_CutElementByVoids", RTabModel.Button_CutElementByVoids_Name, thisAssemblyPath, typeof(CutElementByVoids).FullName)
                {
                    ToolTip = RTabModel.Button_CutElementByVoids_Short,
                    LongDescription = RTabModel.Button_CutElementByVoids_Long,
                    //Image = ImageSourceFromBitmap(RTabModel.CutElementByVoids_16х16),
                    //LargeImage = ImageSourceFromBitmap(RTabModel.CutElementByVoids_32х32)
                },
                new PushButtonData("Button_UncutElementByVoids", RTabModel.Button_UncutElementByVoids_Name, thisAssemblyPath, typeof(UncutElementByVoids).FullName)
                {
                    ToolTip = RTabModel.Button_UncutElementByVoids_Short,
                    LongDescription = RTabModel.Button_UncutElementByVoids_Long,
                    //Image = ImageSourceFromBitmap(RTabModel.CutElementByVoids_16х16),
                    //LargeImage = ImageSourceFromBitmap(RTabModel.CutElementByVoids_32х32)
                },
            };
            splitButtonsData = new List<SplitButtonData>
            {
                new SplitButtonData("SButton_CuttingOperations", RTabModel.SButton_CuttingOperations_Name)
                {
                    ToolTip = RTabModel.SButton_CuttingOperations_Short,
                    LongDescription = RTabModel.SButton_CuttingOperations_Long,
                    //Image = ImageSourceFromBitmap(RTabModel.CuttingOperations_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabModel.CuttingOperations_32x32)
                },
            };

            radioButtonGroupData = new RadioButtonGroupData("FamilyToAssembly_ModeSwitch");
            toggleButtonsData = new List<ToggleButtonData>
            {
                new ToggleButtonData("ToggleButton_FamilyToAssembly_Mode1", RTabModel.ToggleButton_FamilyToAssembly_Mode1_Name)
                {
                    ToolTip = RTabModel.ToggleButton_FamilyToAssembly_Mode1_Short,
                    LongDescription = RTabModel.ToggleButton_FamilyToAssembly_Mode1_Long,
                    //Image = ImageSourceFromBitmap(RTabModel.FamilyToAssembly_Mode1_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabModel.FamilyToAssembly_Mode1_32x32)
                },
                new ToggleButtonData("ToggleButton_FamilyToAssembly_Mode2", RTabModel.ToggleButton_FamilyToAssembly_Mode2_Name)
                {
                    ToolTip = RTabModel.ToggleButton_FamilyToAssembly_Mode2_Short,
                    LongDescription = RTabModel.ToggleButton_FamilyToAssembly_Mode2_Long,
                    //Image = ImageSourceFromBitmap(RTabModel.FamilyToAssembly_Mode2_16x16),
                    LargeImage = ImageSourceFromBitmap(RTabModel.FamilyToAssembly_Mode2_32x32)
                },
            };

            ribbonPanel.AddStackedItems(pushButtonsData[0], pushButtonsData[1], pushButtonsData[2]);
            List<RibbonItem> ribbonItems = ribbonPanel.AddStackedItems(pushButtonsData[3], splitButtonsData[0]).ToList();
            SplitButton splitButton = ribbonItems[1] as SplitButton;
            PushButton pushButton = splitButton.AddPushButton(pushButtonsData[4]);
            splitButton.AddPushButton(pushButtonsData[5]);
            splitButton.CurrentButton = pushButton;
            
            ribbonPanel.AddSlideOut();
            ribbonPanel.AddItem(radioButtonGroupData);
            AICreationModeSwitch = ribbonPanel.GetItems().Last() as RadioButtonGroup;
            AICreationModeSwitch.AddItems(toggleButtonsData);
            if (Modelling.Default.aiCreation_IncludeAttachedComponents) AICreationModeSwitch.Current = AICreationModeSwitch.GetItems()[1];
            else AICreationModeSwitch.Current = AICreationModeSwitch.GetItems()[0];

            Application.ModellingRibbonTabPanels.Add(RTabModel.RibbonPanel_Tab2_Name, ribbonPanel);
        }
        internal static void InitializeWorksetsPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabModel.RibbonPanel_Tab7_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_WorksetAssistant", RTabModel.Button_WorksetAssistant_Name, thisAssemblyPath, typeof(CallWorksetAssistantForm).FullName)
                {
                    ToolTip = RTabModel.Button_WorksetAssistant_Short,
                    LongDescription = RTabModel.Button_WorksetAssistant_Long,
                    //Image = ImageSourceFromBitmap(RTabStructure.PerformCICreation_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabStructure.PerformCICreation_32x32)
                }
            };
            ribbonPanel.AddItem(pushButtonsData[0]);
            Application.ModellingRibbonTabPanels.Add(RTabModel.RibbonPanel_Tab7_Name, ribbonPanel);
        }
        internal static void InitializePartitionsPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabAR.RibbonPanel_Tab1_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_LintelsInstalling", RTabAR.Button_LintelsInstalling_Name, thisAssemblyPath, typeof(LintelsInstalling).FullName)
                {
                    ToolTip = RTabAR.Button_LintelsInstalling_Short,
                    LongDescription = RTabAR.Button_LintelsInstalling_Long,
                    //Image = ImageSourceFromBitmap(RTabAR.Button_LintelsInstalling_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabAR.Button_LintelsInstalling_32x32)
                },
                new PushButtonData("Button_LintelsInstallingSettings", RTabAR.Button_LintelsInstallingSettings_Name, thisAssemblyPath, typeof(CallLintelsInstallingSettingsForm).FullName)
                {
                    ToolTip = RTabAR.Button_LintelsInstallingSettings_Short,
                    LongDescription = RTabAR.Button_LintelsInstallingSettings_Long,
                    //Image = ImageSourceFromBitmap(RTabAR.Button_LintelsInstallingSettings_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabAR.Button_LintelsInstallingSettings_32x32)
                }
            };
            ribbonPanel.AddItem(pushButtonsData[0]);
            ribbonPanel.AddSlideOut();
            ribbonPanel.AddItem(pushButtonsData[1]);
            Application.ArchitectureRibbonTabPanels.Add(RTabAR.RibbonPanel_Tab1_Name, ribbonPanel);
        }
        internal static void InitializeARSelectionPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabAR.RibbonPanel_Tab2_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_SelectMirroredDoors", RTabAR.Button_SelectMirroredDoors_Name, thisAssemblyPath, typeof(SelectMirroredDoors).FullName)
                {
                    ToolTip = RTabAR.Button_SelectMirroredDoors_Short,
                    LongDescription = RTabAR.Button_SelectMirroredDoors_Long,
                    //Image = ImageSourceFromBitmap(RTabAR.Button_SelectMirroredDoors_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabAR.Button_SelectMirroredDoors_32x32)
                },
                new PushButtonData("Button_SelectMirroredWindows", RTabAR.Button_SelectMirroredWindows_Name, thisAssemblyPath, typeof(SelectMirroredWindows).FullName)
                {
                    ToolTip = RTabAR.Button_SelectMirroredWindows_Short,
                    LongDescription = RTabAR.Button_SelectMirroredWindows_Long,
                    //Image = ImageSourceFromBitmap(RTabAR.Button_SelectMirroredWindows_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabAR.Button_SelectMirroredWindows_32x32)
                }
            };
            ribbonPanel.AddStackedItems(pushButtonsData[0], pushButtonsData[1]);
            Application.ArchitectureRibbonTabPanels.Add(RTabAR.RibbonPanel_Tab2_Name, ribbonPanel);
        }
        internal static void InitializeARDecorPanel(UIControlledApplication app, string tabName)
        {
            ribbonPanel = app.CreateRibbonPanel(tabName, RTabAR.RibbonPanel_Tab3_Name);
            pushButtonsData = new List<PushButtonData>
            {
                new PushButtonData("Button_CreateDecorForRoom", RTabAR.Button_CreateDecorForRoom_Name, thisAssemblyPath, typeof(CreateDecorForRoom).FullName)
                {
                    ToolTip = RTabAR.Button_CreateDecorForRoom_Short,
                    LongDescription = RTabAR.Button_CreateDecorForRoom_Long,
                    //Image = ImageSourceFromBitmap(RTabAR.Button_CreateDecorForRoom_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabAR.Button_CreateDecorForRoom_32x32)
                },
                new PushButtonData("Button_CalculateDecorForRoom", RTabAR.Button_CalculateDecorForRoom_Name, thisAssemblyPath, typeof(CalculateDecorForRoom).FullName)
                {
                    ToolTip = RTabAR.Button_CalculateDecorForRoom_Short,
                    LongDescription = RTabAR.Button_CalculateDecorForRoom_Long,
                    //Image = ImageSourceFromBitmap(RTabAR.Button_CalculateDecorForRoom_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabAR.Button_CalculateDecorForRoom_32x32)
                },
                new PushButtonData("Button_DecorSettings", RTabAR.Button_DecorSettings_Name, thisAssemblyPath, typeof(CallDecorSettingsForm).FullName)
                {
                    ToolTip = RTabAR.Button_DecorSettings_Short,
                    LongDescription = RTabAR.Button_DecorSettings_Long,
                    //Image = ImageSourceFromBitmap(RTabAR.Button_DecorSettings_16x16),
                    //LargeImage = ImageSourceFromBitmap(RTabAR.Button_DecorSettings_32x32)
                }
            };
            ribbonPanel.AddStackedItems(pushButtonsData[0], pushButtonsData[1], pushButtonsData[2]);
            Application.ArchitectureRibbonTabPanels.Add(RTabAR.RibbonPanel_Tab3_Name, ribbonPanel);
        }

        internal static void UpdateTextBox_TransferFilePath()
        {
            TextBox textBox = Application.ModellingRibbonTabTextBoxes[RibbonTabTextBoxNames.TransferFilePath];
            if (DocSettings.Default.TransferFile_Path != null || DocSettings.Default.TransferFile_Path != "")
            {
                string fileName = DocSettings.Default.TransferFile_Path.Split(Path.DirectorySeparatorChar).Last();
                if (fileName.Count() > 0)
                {
                    textBox.Width = fileName.Count() * 8;
                    textBox.PromptText = fileName;
                }
                else { textBox.Width = 200; textBox.PromptText = null; }
                
            }
            else { textBox.Width = 200; textBox.PromptText = null; }
            textBox.ToolTip = DocSettings.Default.TransferFile_Path;
        }

        #region ServiceCommands
        [DllImport("gdi32.dll", EntryPoint = "DeleteObject")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DeleteObject([In] IntPtr hObject);
        internal static ImageSource ImageSourceFromBitmap(Bitmap bmp)
        {
            var handle = bmp.GetHbitmap();
            try
            {
                return Imaging.CreateBitmapSourceFromHBitmap(handle, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            }
            finally { DeleteObject(handle); }
        }
        #endregion ServiceCommands
    }

    internal static class Handlers
    {
        internal static void RebarShapesAndContainers(object sender, FamilyLoadingIntoDocumentEventArgs e)
        {
            Document currentDoc = e.Document;
            Family existFam = (from elem in new FilteredElementCollector(currentDoc).OfClass(typeof(Family))
                              where elem.Name == e.FamilyName 
                              && (elem as Family).FamilyCategory.BuiltInCategory == BuiltInCategory.OST_RebarShape
                              select elem as Family).FirstOrDefault();
                
            if (existFam != null)
            {
                FilteredElementCollector collector = new FilteredElementCollector(currentDoc).OfClass(typeof(RebarContainer));
                List<RebarContainer> rcs = new List<RebarContainer>();
                foreach(Element elem in collector) 
                {
                    RebarContainer rc = elem as RebarContainer;
                    for (int i =0; i < rc.ItemsCount; i++)
                    {
                        RebarShape shape = currentDoc.GetElement((rc.GetItem(i).RebarShapeId)) as RebarShape;
                        if (shape.Name == e.FamilyName) { rcs.Add(rc); break; }
                    }
                }
                if (rcs.Count > 0)
                {
                    TaskDialogResult result = TaskDialog.Show("ВНИМАНИЕ", 
                        "Обновление семейства формы арматурного стержня '" + e.FamilyName + "' приведёт к удалению контейнеров в количестве: " + rcs.Count.ToString() + " шт. Продолжить?", 
                        TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No, TaskDialogResult.No);
                    if (result == TaskDialogResult.No) e.Cancel();
                }
            }    
        }

        internal static void MoveViewPortLableToTopCenter(object sender, DocumentChangedEventArgs e)
        {
            Document doc = e.GetDocument();
            FilteredElementCollector collector = new FilteredElementCollector(doc, e.GetAddedElementIds()).OfClass(typeof(Viewport));
            if (collector.Count() > 0)
            {
                using (Transaction tx = new Transaction(doc))
                {
                    tx.Start("Корректировка положения заголовка вида на листе");
                    foreach (Element elem in collector)
                    {
                        Viewport vp = elem as Viewport;
                        Outline box = vp.GetBoxOutline();
                        double L = box.MaximumPoint.X - box.MinimumPoint.X;
                        double H = box.MaximumPoint.Y - box.MinimumPoint.Y;
                        vp.LabelOffset = new XYZ(L / 2, H / 2, 0);
                    }
                    tx.Commit();
                }
            }
        }

        /*internal static void RibbonStructureTab_DefaultPanelsVisibility(object sender, ApplicationInitializedEventArgs e)
        {
            ComboBox comboBox = Application.StructureRibbonTabComboBoxes[RibbonTabComboBoxNames.StructureSwitch];
            if (!string.IsNullOrEmpty(Default.structureTab_Switch_Position))
                comboBox.Current = (from item in comboBox.GetItems()
                                    where item.Name == Default.structureTab_Switch_Position
                                    select item).FirstOrDefault();
            else comboBox.Current = comboBox.GetItems().FirstOrDefault();
            RibbonStructureTab_SwitchPanelsVisibility(comboBox, null);
        }*/

        /*internal static void RibbonStructureTab_SwitchPanelsVisibility(object sender, ComboBoxCurrentChangedEventArgs e)
        {
            string itemName;
            if (e != null) itemName = e.NewValue.Name;
            else itemName = (sender as ComboBox).Current.Name;

            switch (itemName)
            {
                case "ComboBox_Switch_Reinforcement":
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab1_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab2_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab3_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab4_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab5_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab6_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab8_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab9_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab10_Name].Visible = false;
                    break;
                case "ComboBox_Switch_Drawings":
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab1_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab2_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab3_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab4_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab5_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab6_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab8_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab9_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab10_Name].Visible = false;
                    break;
                case "ComboBox_Switch_Transfer":
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab1_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab2_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab3_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab4_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab5_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab6_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab8_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab9_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab10_Name].Visible = false;
                    break;
                case "ComboBox_Switch_Modelling":
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab1_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab2_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab3_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab4_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab5_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab6_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab8_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab9_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab10_Name].Visible = true;
                    break;
                case "ComboBox_Switch_All":
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab1_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab2_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab3_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab4_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab5_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab6_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab8_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab9_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab10_Name].Visible = true;
                    break;
            }
            Default.structureTab_Switch_Position = itemName;
            Default.Save();
        }*/
    }
}



