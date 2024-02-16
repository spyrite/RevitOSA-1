using System;
using System.Windows.Forms;

using DocSettings = RevitOSA.Properties.Docs;

namespace RevitOSA.Forms
{
    public partial class PrintSettingsForm : Form
    {
        public PrintSettingsForm()
        {
            InitializeComponent();

            //Установка значений по умолчанию
            switch (DocSettings.Default.printSettings_ColorDepth)
            {
                case 0: radioButton1.Checked = true; break;
                case 1: radioButton2.Checked = true; break;
                case 2: radioButton3.Checked = true; break;
            }
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            if (radioButton1.Checked == true) DocSettings.Default.printSettings_ColorDepth = 0;
            else if (radioButton2.Checked == true) DocSettings.Default.printSettings_ColorDepth = 1;
            else if (radioButton3.Checked == true) DocSettings.Default.printSettings_ColorDepth = 2;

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
