namespace SpaceMercs.Dialogs {
    partial class SellSpecial : Form {
        private readonly Team _playerTeam;
        private readonly Colony _colony;
        private int count = 0;
        private double proceeds = 0d;

        public SellSpecial(Team playerTeam, Colony col) {
            _playerTeam = playerTeam;
            _colony = col;
            InitializeComponent();
            cbMaxQuality.Items.Clear();
            cbMaxQuality.Items.Add("Basic");
            cbMaxQuality.Items.Add("Good");
            cbMaxQuality.Items.Add("Fine");
            cbMaxQuality.Items.Add("Superb");
            cbMaxQuality.SelectedIndex = 0;
            cbWeapons.Checked = true;
            cbArmour.Checked = true;
            cbItems.Checked = false;
            cbMaterials.Checked = false;
            cbIncludeInventory.Checked = true;
            SetValues();
        }

        private Team.SpecialSaleOptions CurrentOptions() {
            return new Team.SpecialSaleOptions {
                Weapons = cbWeapons.Checked,
                Armour = cbArmour.Checked,
                Equipment = cbItems.Checked,
                Materials = cbMaterials.Checked,
                IncludeSoldierInventory = cbIncludeInventory.Checked,
                MaxLevel = cbMaxQuality.SelectedIndex
            };
        }
        private void SetValues() {
            (count, proceeds) = _playerTeam.QuoteSpecialSale(_colony, CurrentOptions());
            lbItemCount.Text = count.ToString();
            lbProceeds.Text = $"{proceeds:N2} cr";
        }

        private void btCancel_Click(object sender, EventArgs e) {
            this.Close();
        }

        private void btSell_Click(object sender, EventArgs e) {
            if (MessageBox.Show($"Really sell these {count} items for {proceeds.ToString("N2")} cr?", "Really Sell?", MessageBoxButtons.YesNo) == DialogResult.No) return;
            _playerTeam.CompleteSpecialSale(_colony, CurrentOptions(), proceeds);
            SoundEffects.PlaySound("CashRegister");
            count = 0;
            proceeds = 0d;
            this.Close();
        }

        private void cbMaxQuality_SelectedIndexChanged(object sender, EventArgs e) {
            SetValues();
        }

        private void cbIncludeInventory_CheckedChanged(object sender, EventArgs e) {
            SetValues();
        }

        private void cbWeapons_CheckedChanged(object sender, EventArgs e) {
            SetValues();
        }

        private void cbArmour_CheckedChanged(object sender, EventArgs e) {
            SetValues();
        }

        private void cbItems_CheckedChanged(object sender, EventArgs e) {
            SetValues();
        }

        private void cbMaterials_CheckedChanged(object sender, EventArgs e) {
            SetValues();
        }
    }
}
