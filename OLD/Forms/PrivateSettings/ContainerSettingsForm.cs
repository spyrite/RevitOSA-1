using System;
using System.Windows.Forms;

using ReinfSettings = RevitOSA.Properties.Reinforcement;

namespace RevitOSA.Forms.PrivateSettings
{
    public enum Modes
    {
        RebarSet,
        AI
    }

    public partial class ContainerSettingsForm : Form
    {
        public ContainerSettingsForm(Modes mode)
        {
            InitializeComponent();

            //Установка значений по умолчанию
            textBox1.Text = ReinfSettings.Default.container_Mark.ToString();
            textBox2.Text = ReinfSettings.Default.container_Name.ToString();
            textBox3.Text = ReinfSettings.Default.container_PartitionName.ToString();
            textBox4.Text = ReinfSettings.Default.container_TypeName.ToString();
            checkBox1.Checked = ReinfSettings.Default.container_KeepSourceRebars;

            switch(mode)
            {
                case Modes.RebarSet:
                    textBox1.Enabled = true;
                    textBox2.Enabled = true;
                    textBox4.Enabled = true;
                    break;
                case Modes.AI:
                    textBox1.Enabled = false;
                    textBox2.Enabled = false;
                    textBox4.Enabled = false;
                    break;
            }
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            ReinfSettings.Default.container_Mark = textBox1.Text;
            ReinfSettings.Default.container_Name = textBox2.Text;
            ReinfSettings.Default.container_PartitionName = textBox3.Text;
            ReinfSettings.Default.container_TypeName = textBox4.Text;
            ReinfSettings.Default.container_KeepSourceRebars = checkBox1.Checked;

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
