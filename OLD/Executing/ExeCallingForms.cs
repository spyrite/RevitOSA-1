using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.Executing.Common;
using RevitOSA.Forms;
using RevitOSA.Forms.PrivateSettings;
using RevitOSA.Forms.Transfer;
using static RevitOSA.Properties.ElementParametersAssistant;

namespace RevitOSA.Executing.CallingForms
{
    #region PrivateSettings

    [Transaction(TransactionMode.ReadOnly)]
    public class CallAnnotationsSettingsForm : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            using (AnnotationsSettingsForm form = new AnnotationsSettingsForm(inputData.Doc)) form.ShowDialog();
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.ReadOnly)]
    public class CallViewCreationSettingsForm : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            using(ViewCreationSettingsForm form = new ViewCreationSettingsForm(inputData.Doc)) form.ShowDialog();
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.ReadOnly)]
    public class CallMarkingModeForm : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            using (MarkingModeForm form = new MarkingModeForm()) form.ShowDialog();
            return Result.Succeeded;
        }
    }

    /*[Transaction(TransactionMode.ReadOnly)]
    public class CallContainerSettingsForm : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            using (ContainerSettingsForm form = new ContainerSettingsForm(Modes.RebarSet)) form.ShowDialog();
            return Result.Succeeded;
        }
    }*/

    [Transaction(TransactionMode.ReadOnly)]
    public class CallPrintSettingsForm : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            using (PrintSettingsForm form = new PrintSettingsForm()) form.ShowDialog();
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.ReadOnly)]
    public class CallElementParametersAssistantSettingsForm : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            using (ElementParametersAssistantSettingsForm form = new ElementParametersAssistantSettingsForm(inputData.Doc)) form.ShowDialog();
            return Result.Succeeded;
        }
    }
    [Transaction(TransactionMode.ReadOnly)]
    public class SwitchElementParametersAssistantToMode1 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Default.settingsForm_CallAfterEverySelection = true;
            Default.Save();
            return Result.Succeeded;
        }
    }
    [Transaction(TransactionMode.ReadOnly)]
    public class SwitchElementParametersAssistantToMode2 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Default.settingsForm_CallAfterEverySelection = false;
            Default.Save();
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class CallWorksetAssistantForm: IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            using (WorksetAssistantForm form = new WorksetAssistantForm(inputData.Doc))
            using (Transaction tx = new Transaction(inputData.Doc))
            {
                tx.Start("Создание типовых шаблонов");
                form.ShowDialog();
                if (form.DialogResult == System.Windows.Forms.DialogResult.OK)
                {
                    tx.Commit();
                    return Result.Succeeded;
                }
                else
                {
                    tx.RollBack();
                    return Result.Cancelled;
                }
            }
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class CallCISettingsForm : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            using (CISettingsForm form = new CISettingsForm(inputData.Doc))
            {
                form.ShowDialog();
                if (form.DialogResult == System.Windows.Forms.DialogResult.OK)
                {
                    return Result.Succeeded;
                }
                else
                {
                    return Result.Cancelled;
                }
            }
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class CallReinforcementSettingsForm : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            using (ReinforcementSettingsForm form = new ReinforcementSettingsForm(inputData.Doc))
            {
                form.ShowDialog();
                if (form.DialogResult == System.Windows.Forms.DialogResult.OK)
                {
                    return Result.Succeeded;
                }
                else
                {
                    return Result.Cancelled;
                }
            }
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class CallAdaptFamilySettingsForm : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            using (AdaptFamilySettingsForm form = new AdaptFamilySettingsForm())
            {
                form.ShowDialog();
                if (form.DialogResult == System.Windows.Forms.DialogResult.OK)
                {
                    return Result.Succeeded;
                }
                else
                {
                    return Result.Cancelled;
                }
            }
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class CallLintelsInstallingSettingsForm : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            using (LintelsInstallingSettingsForm form = new LintelsInstallingSettingsForm(inputData.Doc))
            {
                form.ShowDialog();
                if (form.DialogResult == System.Windows.Forms.DialogResult.OK)
                {
                    return Result.Succeeded;
                }
                else
                {
                    return Result.Cancelled;
                }
            }
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class CallDecorSettingsForm : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            using (DecorSettingsForm form = new DecorSettingsForm(inputData.Doc))
            {
                form.ShowDialog();
                if (form.DialogResult == System.Windows.Forms.DialogResult.OK)
                {
                    return Result.Succeeded;
                }
                else
                {
                    return Result.Cancelled;
                }
            }
        }
    }
    #endregion

    #region Transfer

    [Transaction(TransactionMode.Manual)]
    public class TransferProjectStandards : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            using (TransferProjectStandardsForm form = new TransferProjectStandardsForm(inputData))
            using (Transaction tx = new Transaction(inputData.Doc))
            {
                tx.Start("Копирование шаблонов видов и фильтров");
                form.ShowDialog();
                if (form.DialogResult == System.Windows.Forms.DialogResult.OK)
                {
                    tx.Commit();
                    return Result.Succeeded;
                }
                else
                {
                    tx.RollBack();
                    return Result.Cancelled;
                }
            }
        }
    }

    [Transaction(TransactionMode.ReadOnly)]
    public class CallReinforcementTransferSettingsForm : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            using (ReinforcementTransferSettingsForm form = new ReinforcementTransferSettingsForm()) form.ShowDialog();
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class CallElementTransferSettingsForm : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            using (ElementTransferSettingsForm form = new ElementTransferSettingsForm(inputData.Doc)) form.ShowDialog();
            return Result.Succeeded;
        }
    }

    #endregion
}
