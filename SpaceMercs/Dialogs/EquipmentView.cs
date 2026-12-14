using System.Text;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace SpaceMercs.Dialogs {
    partial class EquipmentView : Form {
        private InventoryView? ivForm = null;
        private readonly ToolTip ttSoldier = new ToolTip();
        private readonly Soldier ThisSoldier;
        private readonly Stash ThisStash;
        private readonly bool Quiescent; // Is it quite atm. i.e. no alerted enemies, so Soldier can change equipment
        private const string DangerText = "Unsafe";
        private int selectedUtilitySlot = -1;
        private int hoverUtilitySlot = -1;
        private static Bitmap? itemTextureSheet;

        public EquipmentView(Soldier s, Stash st, bool bQuiescent) {
            ThisSoldier = s;
            ThisStash = st;
            Quiescent = bQuiescent;
            InitializeComponent();
            DataGridViewCellStyle columnHeaderStyle = new DataGridViewCellStyle();
            columnHeaderStyle.BackColor = Color.Beige;
            columnHeaderStyle.Font = new Font("Verdana", 10, FontStyle.Bold);
            UpdateAllDetails();
            btScavenge.Enabled = false;
            ttSoldier.SetToolTip(this.pbExperience, "Experience gained this level");
            btEquip.Text = Quiescent ? "Equip" : DangerText;
            btDrop.Text = "Drop";
            lbEquipped.DragOver += lbEquipped_DragEnter;
            lbInventory.DragOver += lbInventory_DragEnter;
            dgFloor.DragOver += dgFloor_DragEnter;
            pnlUtilitySlots.Paint += pnlUtilitySlots_Paint;
            pnlUtilitySlots.MouseClick += pnlUtilitySlots_MouseClick;
            pnlUtilitySlots.MouseDoubleClick += pnlUtilitySlots_MouseDoubleClick;
            pnlUtilitySlots.MouseDown += pnlUtilitySlots_MouseDown;
            pnlUtilitySlots.MouseMove += pnlUtilitySlots_MouseMove;
            pnlUtilitySlots.MouseUp += pnlUtilitySlots_MouseUp;
            pnlUtilitySlots.MouseLeave += pnlUtilitySlots_MouseLeave;
            pnlUtilitySlots.DragOver += pnlUtilitySlots_DragEnter;
            pnlUtilitySlots.DragEnter += pnlUtilitySlots_DragEnter;
            pnlUtilitySlots.DragDrop += pnlUtilitySlots_DragDrop;
        }

        public IItem? SelectedItem() {
            if (ThisSoldier == null) return null;
            if (lbInventory.SelectedIndex >= 0) return ThisSoldier.InventoryGrouped.Keys.ElementAt(lbInventory.SelectedIndex);
            if (lbEquipped.SelectedIndex >= 0) {
                int iIndex = lbEquipped.SelectedIndex;
                if (ThisSoldier.EquippedWeapon != null && iIndex == lbEquipped.Items.Count - 1) return ThisSoldier.EquippedWeapon;
                return ThisSoldier.EquippedArmour[iIndex];
            }
            if (selectedUtilitySlot >= 0 && selectedUtilitySlot < ThisSoldier.UtilitySlots.Count) {
                return ThisSoldier.UtilitySlots[selectedUtilitySlot];
            }
            return null;
        }

        public void UpdateAllDetails() {
            if (ThisSoldier == null) return;

            // Stats
            lbStrength.Text = ThisSoldier.Strength.ToString();
            ttSoldier.SetToolTip(this.lbStrength, ThisSoldier.StrengthExplanation);
            lbAgility.Text = ThisSoldier.Agility.ToString();
            ttSoldier.SetToolTip(this.lbAgility, ThisSoldier.AgilityExplanation);
            lbInsight.Text = ThisSoldier.Insight.ToString();
            ttSoldier.SetToolTip(this.lbInsight, ThisSoldier.InsightExplanation);
            lbToughness.Text = ThisSoldier.Toughness.ToString();
            ttSoldier.SetToolTip(this.lbToughness, ThisSoldier.ToughnessExplanation);
            lbEndurance.Text = ThisSoldier.Endurance.ToString();
            ttSoldier.SetToolTip(this.lbEndurance, ThisSoldier.EnduranceExplanation);

            // Display armour presence by colours
            lbHead.BackColor = ArmourToColour(ThisSoldier.GetArmourAtLocation(BodyPart.Head));
            lbChest.BackColor = ArmourToColour(ThisSoldier.GetArmourAtLocation(BodyPart.Chest));
            lbRArm.BackColor = ArmourToColour(ThisSoldier.GetArmourAtLocation(BodyPart.Arms));
            lbLArm.BackColor = lbRArm.BackColor;
            lbRHand.BackColor = ArmourToColour(ThisSoldier.GetArmourAtLocation(BodyPart.Hands));
            lbLHand.BackColor = lbRHand.BackColor;
            lbRLeg.BackColor = ArmourToColour(ThisSoldier.GetArmourAtLocation(BodyPart.Legs));
            lbLLeg.BackColor = lbRLeg.BackColor;
            lbRFoot.BackColor = ArmourToColour(ThisSoldier.GetArmourAtLocation(BodyPart.Feet));
            lbLFoot.BackColor = lbRFoot.BackColor;

            // Prime skills
            lbLevel.Text = ThisSoldier.Level.ToString();
            lbHealthTotal.Text = Math.Round(ThisSoldier.MaxHealth, 0).ToString();
            ttSoldier.SetToolTip(this.lbHealthTotal, ThisSoldier.HealthExplanation);
            lbAttackTotal.Text = Math.Round(ThisSoldier.Attack, 0).ToString();
            ttSoldier.SetToolTip(this.lbAttackTotal, ThisSoldier.AttackExplanation);
            lbDefenceTotal.Text = Math.Round(ThisSoldier.Defence, 0).ToString();
            ttSoldier.SetToolTip(this.lbDefenceTotal, ThisSoldier.DefenceExplanation);
            lbArmour.Text = ThisSoldier.BaseArmour.ToString("N1");
            ttSoldier.SetToolTip(this.lbArmour, ThisSoldier.ArmourExplanation);
            lbStamina.Text = $"{ThisSoldier.MaxStamina:N0}";
            ttSoldier.SetToolTip(this.lbStamina, ThisSoldier.StaminaExplanation);
            pbExperience.Refresh(); // Display the experience progress bar

            // Weapon skills
            lbWeaponSkills.Items.Clear();
            foreach (WeaponType.WeaponClass wp in ThisSoldier.SkilledWeaponClasses) {
                int lvl = ThisSoldier.GetSoldierSkillWithWeaponClass(wp);
                lbWeaponSkills.Items.Add($"{wp} [{lvl}]");
            }

            // Utility Skills
            lbUtilitySkills.Items.Clear();
            foreach (Soldier.UtilitySkill sk in Enum.GetValues(typeof(Soldier.UtilitySkill))) {
                int lvl = ThisSoldier.GetUtilityLevel(sk);
                if (lvl > 0 && sk != Soldier.UtilitySkill.Unspent) {
                    int bonus = lvl - ThisSoldier.GetRawUtilityLevel(sk);
                    lbUtilitySkills.Items.Add(sk + " [" + (lvl - bonus) + "]" + (bonus > 0 ? "+" + bonus : ""));
                }
            }
            lbUnspent.Text = ThisSoldier.GetUtilityLevel(Soldier.UtilitySkill.Unspent).ToString();
            tbSkills_SelectedIndexChanged(new object(), EventArgs.Empty); // We might as well use the existing function. Params are ignored anyway...

            // Inventory
            lbInventory.Items.Clear();
            foreach (IItem eq in ThisSoldier.InventoryGrouped.Keys) {
                string strRec = "";
                if (eq is Equipment eqp && eqp.Recharge > 0) strRec = $" (Charging {eqp.Recharge})";
                lbInventory.Items.Add(eq.Name + (ThisSoldier.InventoryGrouped[eq] > 1 ? " [" + ThisSoldier.InventoryGrouped[eq] + "]" : "") + strRec);
            }
            lbEquipped.Items.Clear();
            foreach (Armour ar in ThisSoldier.EquippedArmour) {
                lbEquipped.Items.Add(ar.Name);
            }
            if (ThisSoldier.EquippedWeapon != null) lbEquipped.Items.Add(ThisSoldier.EquippedWeapon.Name);
            selectedUtilitySlot = -1;
            pnlUtilitySlots.Invalidate();
            lbWeight.Text = ThisSoldier.CalculateInventoryMass().ToString("N2") + " kg";
            lbCapacity.Text = Math.Round(ThisSoldier.MaximumCarry, 2).ToString("N2") + " kg";
            lbEncumber.Text = Math.Round(ThisSoldier.Encumbrance * 100.0, 0).ToString("N2") + "%";
            if (ThisSoldier.Encumbrance >= 1.0) lbEncumber.BackColor = Color.Red;
            else if (ThisSoldier.Encumbrance > 0.5) lbEncumber.BackColor = Color.FromArgb(255, 255, (int)((1.0 - ThisSoldier.Encumbrance) * 511.0), 0);
            else if (ThisSoldier.Encumbrance > 0.0) lbEncumber.BackColor = Color.FromArgb(255, (int)(ThisSoldier.Encumbrance * 511.0), 255, 0);
            else lbEncumber.BackColor = Color.FromArgb(255, 0, 255, 0);
            btDrop.Enabled = false;
            btDrop.Text = "Drop";
            btEquip.Enabled = false;
            btEquip.Text = Quiescent ? "Equip" : DangerText;

            // Update inventory if it's open, so that it's up-to-date (just to make sure!)
            if (ivForm != null) ivForm.UpdateAll();

            // Stash on the floor
            dgFloor.Rows.Clear();
            string[] arrRow = new string[2];
            foreach (IItem eq in ThisStash.Items()) {
                arrRow[0] = eq.Name;
                arrRow[1] = ThisStash.GetCount(eq).ToString();
                dgFloor.Rows.Add(arrRow);
                dgFloor.Rows[dgFloor.Rows.Count - 1].Tag = eq;
            }
        }

        private static Color ArmourToColour(Armour? ar) {
            if (ar is null) return Color.Black;
            if (ar.BaseArmour == 0.0) return Color.Gray;
            return Color.Green;
        }

        private void btEquip_Click(object sender, EventArgs e) {
            if (SelectedItem() is not IEquippable eq) return;
            if (!Quiescent) return;

            int iPrevIndex = -1;
            if (lbInventory.SelectedIndex >= 0) {
                iPrevIndex = lbInventory.SelectedIndex;
                ThisSoldier.Equip(eq);
            }
            else ThisSoldier.Unequip(eq);
            UpdateAllDetails();
            if (iPrevIndex >= 0 && lbInventory.Items.Count > 0) {
                if (ThisSoldier.InventoryGrouped.ContainsKey(eq)) lbInventory.SelectedIndex = iPrevIndex;
                else lbInventory.SelectedIndex = Math.Max(0, iPrevIndex - 1);
            }
            if (ivForm != null) ivForm.UpdateInventory();
        }
        private void btDrop_Click(object sender, EventArgs e) {
            IItem? it = SelectedItem();
            if (it is null) return;
            int iPrevIndex = -1;
            if (selectedUtilitySlot >= 0 && !Quiescent) return;
            if ((lbEquipped.SelectedIndex >= 0 || selectedUtilitySlot >= 0) && it is IEquippable eq) ThisSoldier.Unequip(eq);
            else iPrevIndex = lbInventory.SelectedIndex;
            ThisStash.Add(it);
            ThisSoldier.DestroyItem(it, 1);
            UpdateAllDetails();
            if (iPrevIndex >= 0 && lbInventory.Items.Count > 0) {
                if (ThisSoldier.InventoryGrouped.ContainsKey(it)) lbInventory.SelectedIndex = iPrevIndex;
                else lbInventory.SelectedIndex = Math.Max(0, iPrevIndex - 1);
            }
            if (ivForm != null) ivForm.UpdateInventory();
        }
        private void lbInventory_SelectedIndexChanged(object sender, EventArgs e) {
            // Update buttons based on selection
            int i = lbInventory.SelectedIndex;
            if (i < 0) return;
            IItem? it = SelectedItem();
            bool canEquipUtility = it is Equipment util && ThisSoldier.CanEquipInUtilitySlot(util);
            if (it is Weapon || it is Armour || canEquipUtility) btEquip.Enabled = Quiescent;
            else btEquip.Enabled = false;
            if (Quiescent) btEquip.Text = "Equip";
            btDrop.Text = "Drop";
            btDrop.Enabled = true;
            lbEquipped.SelectedIndex = -1;
            ClearUtilitySelection();
        }
        private void lbEquipped_SelectedIndexChanged(object sender, EventArgs e) {
            // Update buttons based on selection
            int i = lbEquipped.SelectedIndex;
            if (i < 0) return;
            btEquip.Enabled = Quiescent;
            btEquip.Text = Quiescent ? "Unequip" : DangerText;
            btDrop.Text = Quiescent ? "Drop" : DangerText;
            btDrop.Enabled = Quiescent;
            lbInventory.SelectedIndex = -1;
            ClearUtilitySelection();
        }

        // ----- Miscellaneous form handlers -----
        private void EquipmentView_FormClosing(object sender, FormClosingEventArgs e) {
            // Close InventoryView if it exists
            if (ivForm != null && !ivForm.IsDisposed) {
                ivForm.Dispose();
                ivForm.Close();
                ivForm = null;
            }
        }

        // Indicate that the InventoryView window has closed
        public void CloseInventory() {
            ivForm = null;
        }

        private void EquipmentView_Load(object sender, EventArgs e) {
            // Set up the delays for the ToolTip.
            ttSoldier.AutoPopDelay = 5000;
            ttSoldier.InitialDelay = 400;
            ttSoldier.ReshowDelay = 400;
            ttSoldier.ShowAlways = false;
        }

        private void pbExperience_Paint(object sender, PaintEventArgs e) {
            // Clear the background.
            e.Graphics.Clear(Color.White);

            float fraction = (float)ThisSoldier.Experience / (float)ThisSoldier.ExperienceRequiredToReachNextLevel();
            int wid = (int)(fraction * pbExperience.ClientSize.Width);
            e.Graphics.FillRectangle(Brushes.Red, 0, 0, wid, pbExperience.ClientSize.Height);

            // Draw the text.
            e.Graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (StringFormat sf = new StringFormat()) {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                Font f = new Font("Microsoft Sans Serif", 9.75F, FontStyle.Regular, GraphicsUnit.Point, ((byte)(0)));
                e.Graphics.DrawString(ThisSoldier.Experience.ToString() + " / " + ThisSoldier.ExperienceRequiredToReachNextLevel().ToString(), f, Brushes.Black, pbExperience.ClientRectangle, sf);
            }
        }

        private void btAddNewSkill_Click(object sender, EventArgs e) {
            int nut = ThisSoldier.GetUtilityLevel(Soldier.UtilitySkill.Unspent);
            if (nut == 0) return;
            if (ThisSoldier.HasAllUtilitySkills()) return; // Shouldn't ever get here
            ChooseNewUtilitySkill cnus = new ChooseNewUtilitySkill(ThisSoldier);
            cnus.ShowDialog(this);
            if (cnus.ChosenSkill == Soldier.UtilitySkill.Unspent) return;
            ThisSoldier.AddUtilitySkill(cnus.ChosenSkill);
            ThisSoldier.AddUtilitySkill(Soldier.UtilitySkill.Unspent, -1);
            UpdateAllDetails();
        }

        private void btIncreaseSkill_Click(object sender, EventArgs e) {
            if (lbUtilitySkills.SelectedIndex < 0) return;
            int nut = ThisSoldier.GetUtilityLevel(Soldier.UtilitySkill.Unspent);
            if (nut == 0) return;
            string stsk = lbUtilitySkills?.SelectedItem?.ToString() ?? string.Empty;
            if (stsk.Contains('[')) stsk = stsk.Substring(0, stsk.IndexOf('[') - 1);
            Soldier.UtilitySkill sk = (Soldier.UtilitySkill)Enum.Parse(typeof(Soldier.UtilitySkill), stsk);
            if (ThisSoldier.GetRawUtilityLevel(sk) >= ThisSoldier.Level) return; // Should never get here
            if (MessageBox.Show("Really increase this skill?", "Increase skill?", MessageBoxButtons.YesNo) == DialogResult.No) return;
            ThisSoldier.AddUtilitySkill(sk);
            ThisSoldier.AddUtilitySkill(Soldier.UtilitySkill.Unspent, -1);
            UpdateAllDetails();
        }

        private void tbSkills_SelectedIndexChanged(object sender, EventArgs e) {
            // Hide buttons if on weapon skills
            if (tbSkills.SelectedIndex == 0) {
                lbUnspent.Visible = false;
                label17.Visible = false;
                btAddNewSkill.Visible = false;
                btIncreaseSkill.Visible = false;
                return;
            }
            else {
                lbUnspent.Visible = true;
                label17.Visible = true;
                btAddNewSkill.Visible = true;
                btIncreaseSkill.Visible = true;
                int nut = ThisSoldier.GetUtilityLevel(Soldier.UtilitySkill.Unspent);
                lbUnspent.Text = nut.ToString();
                btAddNewSkill.Enabled = (nut > 0 && !ThisSoldier.HasAllUtilitySkills());
                btIncreaseSkill.Enabled = false;
                if ((nut > 0) && (lbUtilitySkills.SelectedIndex >= 0)) {
                    // Disable if existing skill is already max level (== Player's level)
                    // Otherwise Enable
                    Soldier.UtilitySkill sk = (Soldier.UtilitySkill)Enum.Parse(typeof(Soldier.UtilitySkill), lbUtilitySkills?.SelectedItem?.ToString() ?? string.Empty);
                    if (ThisSoldier.GetRawUtilityLevel(sk) >= ThisSoldier.Level) btIncreaseSkill.Enabled = false;
                    else btIncreaseSkill.Enabled = true;
                }
            }
        }

        private void lbUtilitySkills_SelectedIndexChanged(object sender, EventArgs e) {
            int nut = ThisSoldier.GetUtilityLevel(Soldier.UtilitySkill.Unspent);
            btIncreaseSkill.Enabled = false;
            if ((nut > 0) && (lbUtilitySkills.SelectedIndex >= 0)) {
                // Disable if existing skill is already max level (== Player's level)
                // Otherwise Enable
                string stsk = lbUtilitySkills?.SelectedItem?.ToString() ?? string.Empty;
                if (stsk.Contains('[')) stsk = stsk.Substring(0, stsk.IndexOf('[') - 1);
                Soldier.UtilitySkill sk = (Soldier.UtilitySkill)Enum.Parse(typeof(Soldier.UtilitySkill), stsk);
                if (ThisSoldier.GetRawUtilityLevel(sk) >= ThisSoldier.Level) btIncreaseSkill.Enabled = false;
                else btIncreaseSkill.Enabled = true;
            }

        }

        private void btScavenge_Click(object sender, EventArgs e) {
            if (dgFloor.SelectedRows.Count == 0) return;
            Dictionary<IItem, int> Scavenged = new Dictionary<IItem, int>();
            for (int i = 0; i < dgFloor.SelectedRows.Count; i++) {
                IItem? it = dgFloor.SelectedRows[i].Tag as IItem;
                if (it is not Corpse cp) {
                    MessageBox.Show("You can only scavenge corpses!", "Skin error");
                    return;
                }
                if (cp.IsSoldier) {
                    MessageBox.Show("You can't scavenge soldier corpses!", "Skin error");
                    return;
                }

                // Generate stuff
                Random rand = new Random();
                for (int n = 0; n < ThisStash.GetCount(it); n++) {
                    List<IItem> stuff = ((Corpse)it).Scavenge(ThisSoldier.GetUtilityLevel(Soldier.UtilitySkill.Scavenging), rand);
                    foreach (IItem sc in stuff) {
                        ThisSoldier.AddItem(sc);
                        if (!Scavenged.TryAdd(sc, 1)) Scavenged[sc]++;
                    }
                }

                ThisStash.Remove(it);
            }
            UpdateAllDetails();
            StringBuilder sb = new StringBuilder();
            if (!Scavenged.Any()) {
                sb.AppendLine("You found nothing useful");
            }
            else {
                sb.AppendLine("Scavenging Results:");
                foreach (IItem it in Scavenged.Keys) {
                    sb.AppendFormat("{0} [{1}]", it.Name, Scavenged[it]);
                    sb.AppendLine();
                }
            }
            MessageBox.Show(sb.ToString(), "Scavenge Results");
        }

        private void btPickUpSelected_Click(object sender, EventArgs e) {
            if (dgFloor.SelectedRows.Count == 0) return;
            HashSet<IItem> hsIt = new HashSet<IItem>();
            for (int i = 0; i < dgFloor.SelectedRows.Count; i++) {
                if (dgFloor.SelectedRows[i].Tag is IItem it) hsIt.Add(it);
            }
            foreach (IItem it in hsIt) {
                if (it is not Corpse) {
                    ThisStash.Remove(it);
                    ThisSoldier.AddItem(it, 1);
                }
            }
            UpdateAllDetails();
            // Re-select the same items
            foreach (DataGridViewRow row in dgFloor.Rows) {
                if (row.Tag is IItem it && hsIt.Contains(it)) row.Selected = true;
                else row.Selected = false;
            }
        }

        private void btPickUpAll_Click(object sender, EventArgs e) {
            foreach (IItem it in ThisStash.Items()) {
                if (it is not Corpse) {
                    ThisSoldier.AddItem(it, ThisStash.GetCount(it));
                    ThisStash.Remove(it);
                }
            }
            UpdateAllDetails();
        }

        private void SetScavengeButton() {
            if (dgFloor.SelectedRows.Count == 0 || ThisSoldier.GetUtilityLevel(Soldier.UtilitySkill.Scavenging) == 0) {
                btScavenge.Enabled = false;
                return;
            }
            for (int i = 0; i < dgFloor.SelectedRows.Count; i++) {
                if (dgFloor.SelectedRows[i].Tag is IItem it && it is not Corpse) {
                    btScavenge.Enabled = false;
                    return;
                }
            }
            btScavenge.Enabled = true;
        }

        private void dgFloor_SelectionChanged(object sender, EventArgs e) {
            SetScavengeButton();
        }
        private void dgFloor_CellContentClick(object sender, DataGridViewCellEventArgs e) {
            SetScavengeButton();
        }

        private void lbInventory_DoubleClick(object sender, EventArgs e) {
            IItem? item = SelectedItem();
            if (item == null) return;
            MessageBox.Show(item.Description, item.Name);
        }

        private void lbEquipped_DoubleClick(object sender, EventArgs e) {
            IItem? it = SelectedItem();
            if (it is not null) MessageBox.Show(it.Description, it.Name);
        }

        private void dgFloor_DoubleClick(object sender, EventArgs e) {
            if (dgFloor.SelectedRows.Count != 1) return;
            if (dgFloor.SelectedRows[0].Tag is not IItem it) return;
            MessageBox.Show(it.Description, it.Name);
        }

        private void ClearUtilitySelection() {
            if (selectedUtilitySlot < 0) return;
            selectedUtilitySlot = -1;
            pnlUtilitySlots.Invalidate();
        }
        private Rectangle UtilitySlotRect(int index) {
            const int gap = 6;
            const int pad = 4;
            int size = pnlUtilitySlots.ClientSize.Height - (pad * 2);
            int total = (Soldier.UtilitySlotCount * size) + ((Soldier.UtilitySlotCount - 1) * gap);
            int start = Math.Max(pad, (pnlUtilitySlots.ClientSize.Width - total) / 2);
            return new Rectangle(start + (index * (size + gap)), pad, size, size);
        }
        private int UtilitySlotAt(Point p) {
            for (int i = 0; i < Soldier.UtilitySlotCount; i++) {
                if (UtilitySlotRect(i).Contains(p)) return i;
            }
            return -1;
        }
        private string UtilitySlotTip(int index) {
            if (index < 0) return string.Empty;
            if (index >= ThisSoldier.MaxUtilitySlots) return "Locked";
            return ThisSoldier.UtilitySlots[index]?.Name ?? "Empty";
        }
        private static Bitmap? ItemSheet() {
            if (itemTextureSheet is not null) return itemTextureSheet;
            string path = Path.Combine(StaticData.GraphicsLocation, "Bitmaps", "ItemTextures.bmp");
            if (!File.Exists(path)) return null;
            using MemoryStream ms = new MemoryStream(File.ReadAllBytes(path));
            using Bitmap loaded = new Bitmap(ms);
            itemTextureSheet = new Bitmap(loaded);
            return itemTextureSheet;
        }
        private void pnlUtilitySlots_Paint(object? sender, PaintEventArgs e) {
            System.Drawing.Graphics g = e.Graphics;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            Bitmap? sheet = ItemSheet();
            for (int i = 0; i < Soldier.UtilitySlotCount; i++) {
                Rectangle rect = UtilitySlotRect(i);
                bool locked = i >= ThisSoldier.MaxUtilitySlots;
                Equipment? eq = locked ? null : ThisSoldier.UtilitySlots[i];
                using (SolidBrush brush = new SolidBrush(locked ? Color.FromArgb(220, 220, 220) : Color.Black)) {
                    g.FillRectangle(brush, rect);
                }
                if (eq is not null && sheet is not null && eq.BaseType.TextureX >= 0 && eq.BaseType.TextureY >= 0) {
                    Rectangle src = new Rectangle(eq.BaseType.TextureX * 64, eq.BaseType.TextureY * 64, 64, 64);
                    g.DrawImage(sheet, rect, src, GraphicsUnit.Pixel);
                }
                Color frame = Color.FromArgb(90, 90, 90);
                int width = 1;
                if (i == selectedUtilitySlot && eq is not null) {
                    frame = Color.FromArgb(40, 220, 80);
                    width = 3;
                }
                else if (i == hoverUtilitySlot && !locked) {
                    frame = Color.FromArgb(210, 210, 210);
                    width = 2;
                }
                using Pen pen = new Pen(frame, width);
                g.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
            }
        }
        private void pnlUtilitySlots_MouseClick(object? sender, MouseEventArgs e) {
            if (e.Button != MouseButtons.Left) return;
            int index = UtilitySlotAt(e.Location);
            if (index < 0 || index >= ThisSoldier.MaxUtilitySlots || ThisSoldier.UtilitySlots[index] is null) {
                bool hadSelection = selectedUtilitySlot >= 0;
                ClearUtilitySelection();
                if (hadSelection && lbInventory.SelectedIndex < 0 && lbEquipped.SelectedIndex < 0) {
                    btEquip.Enabled = false;
                    btEquip.Text = Quiescent ? "Equip" : DangerText;
                    btDrop.Enabled = false;
                    btDrop.Text = "Drop";
                }
                return;
            }
            selectedUtilitySlot = index;
            lbInventory.SelectedIndex = -1;
            lbEquipped.SelectedIndex = -1;
            btEquip.Enabled = Quiescent;
            btEquip.Text = Quiescent ? "Unequip" : DangerText;
            btDrop.Enabled = Quiescent;
            btDrop.Text = Quiescent ? "Drop" : DangerText;
            pnlUtilitySlots.Invalidate();
        }
        private void pnlUtilitySlots_MouseDoubleClick(object? sender, MouseEventArgs e) {
            int index = UtilitySlotAt(e.Location);
            if (index < 0 || index >= ThisSoldier.UtilitySlots.Count) return;
            Equipment? eq = ThisSoldier.UtilitySlots[index];
            if (eq is null) return;
            MessageBox.Show(eq.Description, eq.Name);
        }
        private void pnlUtilitySlots_MouseDown(object? sender, MouseEventArgs e) {
            if (!Quiescent) {
                dragBoxFromMouseDown = Rectangle.Empty;
                return;
            }
            indexOfItemUnderMouseToDrag = UtilitySlotAt(e.Location);
            bool filled = indexOfItemUnderMouseToDrag >= 0
                && indexOfItemUnderMouseToDrag < ThisSoldier.MaxUtilitySlots
                && ThisSoldier.UtilitySlots[indexOfItemUnderMouseToDrag] is not null;
            if (!filled) {
                dragBoxFromMouseDown = Rectangle.Empty;
                return;
            }
            dragBoxFromMouseDown = new Rectangle(
                new Point(e.X - (dragSize.Width / 2), e.Y - (dragSize.Height / 2)),
                dragSize);
        }
        private void pnlUtilitySlots_MouseMove(object? sender, MouseEventArgs e) {
            if (Quiescent
                && (e.Button & MouseButtons.Left) == MouseButtons.Left
                && dragBoxFromMouseDown != Rectangle.Empty
                && !dragBoxFromMouseDown.Contains(e.X, e.Y)
                && indexOfItemUnderMouseToDrag >= 0
                && ThisSoldier.UtilitySlots[indexOfItemUnderMouseToDrag] is Equipment eq) {
                DataAndSource das = new DataAndSource() { dob = eq, source = WindowSource.Equipment };
                dragBoxFromMouseDown = Rectangle.Empty;
                pnlUtilitySlots.DoDragDrop(das, DragDropEffects.Copy | DragDropEffects.Move);
            }
            int slot = UtilitySlotAt(e.Location);
            if (slot == hoverUtilitySlot) return;
            hoverUtilitySlot = slot;
            pnlUtilitySlots.Invalidate();
            string tip = UtilitySlotTip(slot);
            if (tip.Length == 0) ttSoldier.Hide(pnlUtilitySlots);
            else ttSoldier.Show(tip, pnlUtilitySlots, e.Location + new Size(12, 18), 2500);
        }
        private void pnlUtilitySlots_MouseUp(object? sender, MouseEventArgs e) {
            dragBoxFromMouseDown = Rectangle.Empty;
        }
        private void pnlUtilitySlots_MouseLeave(object? sender, EventArgs e) {
            hoverUtilitySlot = -1;
            ttSoldier.Hide(pnlUtilitySlots);
            pnlUtilitySlots.Invalidate();
        }
        private void pnlUtilitySlots_DragEnter(object? sender, DragEventArgs e) {
            DataAndSource? das = e.Data?.GetData(typeof(DataAndSource)) as DataAndSource;
            bool allowed = Quiescent
                && das is not null
                && das.source != WindowSource.Equipment
                && das.dob is Equipment eq
                && ThisSoldier.CanEquipInUtilitySlot(eq);
            SetDropEffect(e, allowed);
        }
        private void pnlUtilitySlots_DragDrop(object? sender, DragEventArgs e) {
            if (!Quiescent) return;
            if (e.Data?.GetData(typeof(DataAndSource)) is not DataAndSource das) return;
            if (das.source == WindowSource.Equipment || das.dob is not Equipment eq) return;
            if (!ThisSoldier.CanEquipInUtilitySlot(eq)) return;
            if (ThisSoldier.Equip(eq) && das.source == WindowSource.Floor) ThisStash.Remove(eq);
            UpdateAllDetails();
            ivForm?.UpdateInventory();
        }

        // Drag-Drop functionality

        private enum WindowSource { Equipment, Inventory, Floor };
        private class DataAndSource {
            public IItem dob { get; init; }
            public WindowSource source { get; init; }
            public bool EntireStack { get; init; }
        }
        private Rectangle dragBoxFromMouseDown;
        private int indexOfItemUnderMouseToDrag;
        private Size dragSize = SystemInformation.DragSize;
        private static bool WantEntireStack(DataAndSource das, DragEventArgs e) => das.EntireStack || (e.KeyState & 8) != 0;
        private static void SetDropEffect(DragEventArgs e, bool allowed) {
            e.Effect = allowed ? DragDropEffects.Copy | DragDropEffects.Move : DragDropEffects.None;
        }
        private bool PrepareGridDrag(DataGridView grid, MouseEventArgs e, out IItem? item) {
            item = null;
            int row = grid.HitTest(e.X, e.Y).RowIndex;
            if (row < 0) {
                dragBoxFromMouseDown = Rectangle.Empty;
                return false;
            }
            grid.ClearSelection();
            grid.Rows[row].Selected = true;
            if (grid.Rows[row].Tag is not IItem it) {
                dragBoxFromMouseDown = Rectangle.Empty;
                return false;
            }
            item = it;
            dragBoxFromMouseDown = new Rectangle(
                new Point(e.X - (dragSize.Width / 2), e.Y - (dragSize.Height / 2)),
                dragSize);
            return true;
        }

        private void lbEquipped_MouseDown(object sender, MouseEventArgs e) {
            indexOfItemUnderMouseToDrag = lbEquipped.IndexFromPoint(e.X, e.Y);
            if (indexOfItemUnderMouseToDrag != ListBox.NoMatches) {
                dragBoxFromMouseDown = new Rectangle(
                    new Point(e.X - (dragSize.Width / 2),
                              e.Y - (dragSize.Height / 2)),
                    dragSize);
            }
            else {
                dragBoxFromMouseDown = Rectangle.Empty;
            }
        }

        private void lbEquipped_MouseMove(object sender, MouseEventArgs e) {
            if ((e.Button & MouseButtons.Left) == MouseButtons.Left) {
                if (dragBoxFromMouseDown != Rectangle.Empty && !dragBoxFromMouseDown.Contains(e.X, e.Y)) {
                    IItem? it = null;
                    if (ThisSoldier.EquippedWeapon != null && indexOfItemUnderMouseToDrag == lbEquipped.Items.Count - 1) it = ThisSoldier.EquippedWeapon;
                    else it = ThisSoldier.EquippedArmour[indexOfItemUnderMouseToDrag];
                    if (it is not null) {
                        DataAndSource das = new DataAndSource() { dob = it, source = WindowSource.Equipment };
                        lbEquipped.DoDragDrop(das, DragDropEffects.Copy | DragDropEffects.Move);
                    }
                }
            }
        }

        private void lbEquipped_MouseUp(object sender, MouseEventArgs e) {
            dragBoxFromMouseDown = Rectangle.Empty;
        }

        private void lbEquipped_DragEnter(object? sender, DragEventArgs e) {
            DataAndSource? das = e.Data?.GetData(typeof(DataAndSource)) as DataAndSource;
            SetDropEffect(e, das?.dob is Weapon or Armour);
        }

        private void lbEquipped_DragDrop(object sender, DragEventArgs e) {
            if (e.Data?.GetData(typeof(DataAndSource)) is not DataAndSource das) return;
            if (das.dob is not IItem it) return;
            if (das.source == WindowSource.Equipment) return;
            if (it is Weapon or Armour && it is IEquippable eq) {
                if (ThisSoldier.Equip(eq)) {
                    if (das.source == WindowSource.Floor) ThisStash.Remove(it);
                }
            }
            UpdateAllDetails();
            if (ivForm != null) ivForm.UpdateInventory();
        }

        private void lbInventory_MouseDown(object sender, MouseEventArgs e) {
            indexOfItemUnderMouseToDrag = lbInventory.IndexFromPoint(e.X, e.Y);
            if (indexOfItemUnderMouseToDrag != ListBox.NoMatches) {
                dragBoxFromMouseDown = new Rectangle(
                    new Point(e.X - (dragSize.Width / 2),
                              e.Y - (dragSize.Height / 2)),
                    dragSize);
            }
            else {
                dragBoxFromMouseDown = Rectangle.Empty;
            }
        }

        private void lbInventory_MouseMove(object sender, MouseEventArgs e) {
            if ((e.Button & MouseButtons.Left) == MouseButtons.Left) {
                if (dragBoxFromMouseDown != Rectangle.Empty && !dragBoxFromMouseDown.Contains(e.X, e.Y)) {
                    IItem? it = ThisSoldier.InventoryGrouped.Keys.ElementAt(indexOfItemUnderMouseToDrag);
                    if (it is not null) {
                        DataAndSource das = new DataAndSource() { dob = it, source = WindowSource.Inventory, EntireStack = (ModifierKeys & Keys.Control) != 0 };
                        lbInventory.DoDragDrop(das, DragDropEffects.Copy | DragDropEffects.Move);
                    }
                }
            }
        }

        private void lbInventory_MouseUp(object sender, MouseEventArgs e) {
            dragBoxFromMouseDown = Rectangle.Empty;
        }

        private void lbInventory_DragEnter(object? sender, DragEventArgs e) {
            DataAndSource? das = e.Data?.GetData(typeof(DataAndSource)) as DataAndSource;
            SetDropEffect(e, das is not null && das.dob is not Corpse);
        }

        private void lbInventory_DragDrop(object sender, DragEventArgs e) {
            if (e.Data?.GetData(typeof(DataAndSource)) is not DataAndSource das) return;
            if (das.dob is not IItem it) return;
            if (das.source == WindowSource.Inventory) return;
            if (it is Corpse) return;
            if (it is IEquippable eq && das.source == WindowSource.Equipment) ThisSoldier.Unequip(eq);
            if (das.source == WindowSource.Floor) {
                int count = WantEntireStack(das, e) ? ThisStash.GetCount(it) : 1;
                if (count < 1) return;
                ThisStash.Remove(it, count);
                ThisSoldier.AddItem(it, count);
            }
            UpdateAllDetails();
            if (ivForm != null) ivForm.UpdateInventory();
        }

        private void dgFloor_MouseDown(object sender, MouseEventArgs e) {
            PrepareGridDrag(dgFloor, e, out _);
        }

        private void dgFloor_MouseMove(object sender, MouseEventArgs e) {
            if ((e.Button & MouseButtons.Left) == MouseButtons.Left) {
                if (dragBoxFromMouseDown != Rectangle.Empty && !dragBoxFromMouseDown.Contains(e.X, e.Y)) {
                    if (dgFloor.SelectedRows.Count != 1) return;
                    if (dgFloor.SelectedRows[0].Tag is not IItem it) return;
                    DataAndSource das = new DataAndSource() { dob = it, source = WindowSource.Floor, EntireStack = (ModifierKeys & Keys.Control) != 0 };
                    dgFloor.DoDragDrop(das, DragDropEffects.Copy | DragDropEffects.Move);
                }
            }
        }

        private void dgFloor_MouseUp(object sender, MouseEventArgs e) {
            dragBoxFromMouseDown = Rectangle.Empty;
        }

        private void dgFloor_DragEnter(object? sender, DragEventArgs e) {
            SetDropEffect(e, e.Data?.GetData(typeof(DataAndSource)) is DataAndSource);
        }

        private void dgFloor_DragDrop(object sender, DragEventArgs e) {
            if (e.Data?.GetData(typeof(DataAndSource)) is not DataAndSource das) return;
            if (das.dob is not IItem it) return;
            if (das.source == WindowSource.Floor) return;
            if (it is IEquippable eq && das.source == WindowSource.Equipment) ThisSoldier.Unequip(eq);
            int count = WantEntireStack(das, e) && das.source == WindowSource.Inventory ? ThisSoldier.CountItem(it) : 1;
            if (count < 1) return;
            ThisStash.Add(it, count);
            ThisSoldier.DestroyItem(it, count);
            UpdateAllDetails();
            if (ivForm != null) ivForm.UpdateInventory();
        }
    }
}