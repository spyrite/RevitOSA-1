using Autodesk.Revit.DB;
using RevitOSA.Executing.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Form = System.Windows.Forms.Form;

using ModelSettings = RevitOSA.Properties.Modelling;

namespace RevitOSA.Forms
{
    public partial class DecorSettingsForm : Form
    {
        public DecorSettingsForm(Document doc)
        {
            InitializeComponent();

            //Установка значений по умолчанию
            textBox1.Text = ModelSettings.Default.wallDecorType_BeginsWith;
            textBox2.Text = ModelSettings.Default.floorDecorType_BeginsWith;
            textBox3.Text = ModelSettings.Default.ceilingDecorType_BeginsWith;
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            ModelSettings.Default.wallDecorType_BeginsWith = textBox1.Text;
            ModelSettings.Default.floorDecorType_BeginsWith = textBox2.Text;
            ModelSettings.Default.ceilingDecorType_BeginsWith = textBox3.Text;

            ModelSettings.Default.Save();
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
