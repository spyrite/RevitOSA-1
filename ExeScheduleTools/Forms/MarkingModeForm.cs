using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

using ScheduleSettings = RevitOSA.CoreSettings.Properties.Schedules;

namespace RevitOSA.Forms
{
    public partial class MarkingModeForm : Form
    {
        private List<Control> controls2;

        public MarkingModeForm()
        {
            InitializeComponent();

            foreach (Control control in groupBox1.Controls)
            {
                if (control is RadioButton && control.TabIndex == ScheduleSettings.Default.scheduleMarking_Mode)
                { 
                    (control as RadioButton).Checked = true;
                    break;
                }
            }

            controls2 = tableLayoutPanel1.Controls.Cast<Control>().ToList().OrderBy(x => x.TabIndex).ToList();
            foreach (Control control in controls2)
            {
                if (control is RadioButton)
                {
                    if (control.TabIndex == ScheduleSettings.Default.scheduleMarking_Parameter)
                    {
                        (control as RadioButton).Checked = true;
                        (controls2[control.TabIndex + 3] as CheckBox).Enabled = true;
                        (controls2[control.TabIndex + 3] as CheckBox).Checked = ScheduleSettings.Default.scheduleMarking_Prefix_AllowToSetValue;
                        (controls2[control.TabIndex + 6] as TextBox).Enabled = ScheduleSettings.Default.scheduleMarking_Prefix_AllowToSetValue;
                        (controls2[control.TabIndex + 6] as TextBox).Text = ScheduleSettings.Default.scheduleMarking_Prefix_DefaultValue;
                        
                    }
                    else
                    {
                        (controls2[control.TabIndex + 3] as CheckBox).Enabled = false;
                        (controls2[control.TabIndex + 3] as CheckBox).Checked = false;
                        (controls2[control.TabIndex + 6] as TextBox).Enabled = false;
                        (controls2[control.TabIndex + 6] as TextBox).Text = "";
                    }
                }
            }

            checkBox5.Checked = ScheduleSettings.Default.scheduleMarking_Prefix_AllowDash;
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            foreach (Control control in groupBox1.Controls)
            {
                if (control is RadioButton && (control as RadioButton).Checked == true)
                {
                    ScheduleSettings.Default.scheduleMarking_Mode = control.TabIndex;
                    break;
                }
            }
            foreach (Control control in controls2)
            {
                if (control is RadioButton)
                {
                    if ((control as RadioButton).Checked == true)
                    {
                        ScheduleSettings.Default.scheduleMarking_Parameter = control.TabIndex;
                        ScheduleSettings.Default.scheduleMarking_Prefix_AllowToSetValue = (controls2[control.TabIndex + 3] as CheckBox).Checked;
                        ScheduleSettings.Default.scheduleMarking_Prefix_DefaultValue = (controls2[control.TabIndex + 6] as TextBox).Text;
                        break;
                    }
                }
            }
            ScheduleSettings.Default.scheduleMarking_Prefix_AllowDash = checkBox5.Checked;

            ScheduleSettings.Default.Save();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void CancelForm(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
            textBox1.Enabled = (sender as CheckBox).Checked;
        }

        private void checkBox2_CheckedChanged(object sender, EventArgs e)
        {
            textBox2.Enabled = (sender as CheckBox).Checked;
        }

        private void checkBox3_CheckedChanged(object sender, EventArgs e)
        {
            textBox3.Enabled = (sender as CheckBox).Checked;
        }

        private void radioButton5_CheckedChanged(object sender, EventArgs e)
        {
            textBox1.Enabled = (sender as RadioButton).Checked;
            checkBox1.Enabled = (sender as RadioButton).Checked;

            if ((sender as RadioButton).Checked)
            {
                checkBox1.Checked = ScheduleSettings.Default.scheduleMarking_Prefix_AllowToSetValue;
                textBox1.Enabled = checkBox1.Checked;
                textBox1.Text = ScheduleSettings.Default.scheduleMarking_Prefix_DefaultValue;
            }
            else
            {
                textBox1.Text = "";
                checkBox1.Checked = false;
            }
        }

        private void radioButton6_CheckedChanged(object sender, EventArgs e)
        {
            textBox2.Enabled = (sender as RadioButton).Checked;
            checkBox2.Enabled = (sender as RadioButton).Checked;

            if ((sender as RadioButton).Checked)
            {
                checkBox2.Checked = ScheduleSettings.Default.scheduleMarking_Prefix_AllowToSetValue;
                textBox2.Enabled = checkBox2.Checked;
                textBox2.Text = ScheduleSettings.Default.scheduleMarking_Prefix_DefaultValue;
            }
            else
            {
                textBox2.Text = "";
                checkBox2.Checked = false;
            }
        }

        private void radioButton7_CheckedChanged(object sender, EventArgs e)
        {
            textBox3.Enabled = (sender as RadioButton).Checked;
            checkBox3.Enabled = (sender as RadioButton).Checked;

            if ((sender as RadioButton).Checked)
            {
                checkBox3.Checked = ScheduleSettings.Default.scheduleMarking_Prefix_AllowToSetValue;
                textBox3.Enabled = checkBox3.Checked;
                textBox3.Text = ScheduleSettings.Default.scheduleMarking_Prefix_DefaultValue;
            }
            else
            {
                textBox3.Text = "";
                checkBox3.Checked = false;
            }
        }
    }
}
