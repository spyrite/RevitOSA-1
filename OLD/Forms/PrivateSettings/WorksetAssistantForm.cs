using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using RevitOSA.Resources;

using Form = System.Windows.Forms.Form;
using Autodesk.Revit.UI;

namespace RevitOSA.Forms
{
    public partial class WorksetAssistantForm : Form
    {
        private List<ListBox> listBoxes;
        private Document doc;


        public WorksetAssistantForm(Document doc)
        {
            this.doc = doc;

            #region Workset Lists
            List<string> worksetNamesAC = new List<string>
            {
                RevitWorksets.AC_Lintels,
                RevitWorksets.AC_Reinf,
                RevitWorksets.AC_Steel_Connetions,
                RevitWorksets.AC_Steel_Framing,
                RevitWorksets.AC_WallsAndPatitions
            };
            List<string> worksetNamesRC_SlabsAndBeams = new List<string>
            {
                RevitWorksets.RC_SlabsAndBeams_AIs,
                RevitWorksets.RC_SlabsAndBeams_Anchors,
                RevitWorksets.RC_SlabsAndBeams_CIs,
                RevitWorksets.RC_SlabsAndBeams_Concrete,
                RevitWorksets.RC_SlabsAndBeams_CustomLines,
                RevitWorksets.RC_SlabsAndBeams_Reinf
            };
            List<string> worksetNamesRC_WallsAndColumns = new List<string>
            {
                RevitWorksets.RC_WallsAndColumns_AIs,
                RevitWorksets.RC_WallsAndColumns_CIs,
                RevitWorksets.RC_WallsAndColumns_Concrete,
                RevitWorksets.RC_WallsAndColumns_Reinf
            };
            List<string> worksetNamesRC_Foundation = new List<string>
            {
                RevitWorksets.RC_Foundation_AIs,
                RevitWorksets.RC_Foundation_CIs,
                RevitWorksets.RC_Foundation_Anchors,
                RevitWorksets.RC_Foundation_Concrete,
                RevitWorksets.RC_Foundation_CustomLines,
                RevitWorksets.RC_Foundation_Reinf,
                RevitWorksets.RC_Foundation_Piles
            };
            List<string> worksetNamesRC_Stairs = new List<string>
            {
                RevitWorksets.RC_Stairs_AIs,
                RevitWorksets.RC_Stairs_CIs,
                RevitWorksets.RC_Stairs_Concrete,
                RevitWorksets.RC_Stairs_Reinf,
                RevitWorksets.RC_Stairs_Steel
            };
            List<string> worksetNamesRC_Elevators = new List<string>
            {
                RevitWorksets.RC_Elevators_AIs,
                RevitWorksets.RC_Elevators_CIs,
                RevitWorksets.RC_Elevators_Concrete,
                RevitWorksets.RC_Elevators_Reinf,
                RevitWorksets.RC_Elevators_Steel,
                RevitWorksets.RC_Elevators_Axises,
            };
            List<string> worksetNamesRC_Pavement = new List<string>
            {
                RevitWorksets.RC_Pavement_Concrete,
                RevitWorksets.RC_Pavement_Reinf
            };
            List<string> worksetNamesRC_Pits = new List<string>
            {
                RevitWorksets.RC_Pits_Concrete,
                RevitWorksets.RC_Pits_Reinf,
                RevitWorksets.RC_Pits_Steel
            };
            List<string> worksetNamesCommon = new List<string>
            {
                RevitWorksets.Common_GridsAndLevels,
                RevitWorksets.Common_Layouts,
                RevitWorksets.Common_Links_AC,
                RevitWorksets.Common_Links_AR,
                RevitWorksets.Common_Links_RC,
                RevitWorksets.Common_Links_HVAC,
                RevitWorksets.Common_Links_WS
            };
            List<string> worksetNamesAR = new List<string>
            {
                RevitWorksets.AR_WallsAndColumns,
                RevitWorksets.AR_WallsAndColumns_Curtains,
                RevitWorksets.AR_WallsAndColumns_Facades,
                RevitWorksets.AR_WallsAndColumns_Channels,
                RevitWorksets.AR_WallsAndColumns_Decor,
                RevitWorksets.AR_FloorsAndRoof_Elems,
                RevitWorksets.AR_FloorsAndRoof_Decor,
                RevitWorksets.AR_Furniture,
                RevitWorksets.AR_Railing,
                RevitWorksets.AR_IOS_Tubes,
                RevitWorksets.AR_IOS_Equipment,
                RevitWorksets.AR_STR_Framing,
                RevitWorksets.AR_STR_Stairs,
                RevitWorksets.AR_STR_Elevators,
                RevitWorksets.AR_STR_Foundation
            };
            List<string> worksetNamesWS = new List<string>
            {
                RevitWorksets.WS_WaterSystem,
                RevitWorksets.WS_Sanitation,
                RevitWorksets.WS_FireDefence,
                RevitWorksets.WS_Openings
            };

            #endregion

            List<string> existWorksets = (from workset in new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset)
                                          select workset.Name).ToList();

            InitializeComponent();

            foreach (string name in worksetNamesAC) if (!existWorksets.Contains(name)) listBox6.Items.Add(name);
            foreach (string name in worksetNamesCommon) if (!existWorksets.Contains(name)) listBox7.Items.Add(name);
            foreach (string name in worksetNamesRC_Elevators) if (!existWorksets.Contains(name)) listBox5.Items.Add(name);
            foreach (string name in worksetNamesRC_Foundation) if (!existWorksets.Contains(name)) listBox1.Items.Add(name);
            foreach (string name in worksetNamesRC_Pavement) if (!existWorksets.Contains(name)) listBox10.Items.Add(name);
            foreach (string name in worksetNamesRC_Pits) if (!existWorksets.Contains(name)) listBox11.Items.Add(name);
            foreach (string name in worksetNamesRC_SlabsAndBeams) if (!existWorksets.Contains(name)) listBox3.Items.Add(name);
            foreach (string name in worksetNamesRC_Stairs) if (!existWorksets.Contains(name)) listBox4.Items.Add(name);
            foreach (string name in worksetNamesRC_WallsAndColumns) if (!existWorksets.Contains(name)) listBox2.Items.Add(name);
            foreach (string name in worksetNamesAR) if (!existWorksets.Contains(name)) listBox8.Items.Add(name);
            foreach (string name in worksetNamesWS) if (!existWorksets.Contains(name)) listBox12.Items.Add(name);

            listBoxes = new List<ListBox>
            { listBox1, listBox2, listBox3, listBox4, listBox5, listBox6, listBox7, listBox8, listBox9, listBox10, listBox11, listBox12 };
        }

        private void UnselectInVisibleListBox(object sender, EventArgs e) 
        {
            foreach(ListBox listBox in listBoxes) listBox.ClearSelected();
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            if (doc.IsWorkshared)
            {
                foreach (ListBox listBox in listBoxes) foreach (string name in listBox.SelectedItems) Workset.Create(doc, name);
                DialogResult = DialogResult.OK;
            }
            else
            {
                string message = "Актиный документ не поддерживает совместную работу (не является моделью из хранилища или локальной копией такой модели)";
                TaskDialog.Show("Ошибка", message, TaskDialogCommonButtons.Cancel);
                DialogResult = DialogResult.None;
            }
            Close();
        }

        private void CancelForm(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
