using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using DocSettings = RevitOSA.Properties.Docs;

namespace RevitOSA.Forms
{
    public partial class AdaptFamilySettingsForm : Form
    {
        public AdaptFamilySettingsForm()
        {
            InitializeComponent();
            foreach (Control control in tableLayoutPanel1.Controls)
            {
                if (control is RadioButton && control.TabIndex == DocSettings.Default.families_stuctClass_AddStandardParametersFor)
                {
                    (control as RadioButton).Checked = true;
                    break;
                }
            }
            checkBox1.Checked = DocSettings.Default.families_stuctClass_DeterminateAuto;
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            foreach (Control control in tableLayoutPanel1.Controls)
            {
                if (control is RadioButton && (control as RadioButton).Checked == true)
                {
                    DocSettings.Default.families_stuctClass_AddStandardParametersFor = control.TabIndex;
                    break;
                }
            }

            DocSettings.Default.families_stuctClass_DeterminateAuto = checkBox1.Checked;

            DocSettings.Default.Save();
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
