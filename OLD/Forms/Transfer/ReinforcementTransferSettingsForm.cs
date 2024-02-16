using System;
using System.Windows.Forms;
using Form = System.Windows.Forms.Form;

using ReinfSettings = RevitOSA.Properties.Reinforcement;

namespace RevitOSA.Forms.Transfer
{
    public partial class ReinforcementTransferSettingsForm : Form
    {
        public ReinforcementTransferSettingsForm()
        {
            InitializeComponent();

            //Установка значений по умолчанию
            checkBox1.Checked = ReinfSettings.Default.reinf_Tranfer_Rebars;
            checkBox2.Checked = ReinfSettings.Default.reinf_Tranfer_RebarContainers;
            checkBox3.Checked = ReinfSettings.Default.reinf_Tranfer_AIs;
            checkBox4.Checked = ReinfSettings.Default.reinf_Tranfer_ARs;
            checkBox5.Checked = ReinfSettings.Default.reinf_Tranfer_CIs;
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            ReinfSettings.Default.reinf_Tranfer_Rebars = checkBox1.Checked;
            ReinfSettings.Default.reinf_Tranfer_RebarContainers = checkBox2.Checked;
            ReinfSettings.Default.reinf_Tranfer_AIs = checkBox3.Checked;
            ReinfSettings.Default.reinf_Tranfer_ARs = checkBox4.Checked;
            ReinfSettings.Default.reinf_Tranfer_CIs = checkBox5.Checked;
            ReinfSettings.Default.Save();

            DialogResult = DialogResult.OK;
            Close();
        }

        private void CancelForm(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
