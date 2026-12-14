namespace SpaceMercs.Dialogs {
    partial class TeamView {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing) {
            if (disposing && (components != null)) {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent() {
            DataGridViewCellStyle dataGridViewCellStyle1 = new DataGridViewCellStyle();
            dgSoldiers = new DataGridView();
            SoldierName = new DataGridViewTextBoxColumn();
            SoldierRace = new DataGridViewTextBoxColumn();
            SoldierLevel = new DataGridViewTextBoxColumn();
            SoldierStatus = new DataGridViewTextBoxColumn();
            btInventory = new Button();
            gbSoldier = new GroupBox();
            btUpgradeStat = new Button();
            btColour = new Button();
            btIncreaseSkill = new Button();
            btAddNewSkill = new Button();
            lbUnspent = new Label();
            label17 = new Label();
            pbExperience = new PictureBox();
            groupBox2 = new GroupBox();
            lbStamina = new Label();
            label22 = new Label();
            lbLevel = new Label();
            label15 = new Label();
            label20 = new Label();
            lbAttackTotal = new Label();
            label38 = new Label();
            lbDefenceTotal = new Label();
            lbHealthTotal = new Label();
            lbArmour = new Label();
            label11 = new Label();
            label18 = new Label();
            lbDeactivated = new Label();
            lbRFoot = new Label();
            lbRLeg = new Label();
            lbLFoot = new Label();
            lbLLeg = new Label();
            lbLHand = new Label();
            lbRHand = new Label();
            lbLArm = new Label();
            lbRArm = new Label();
            tbSkills = new TabControl();
            tpMilitary = new TabPage();
            lbWeaponSkills = new ListBox();
            tpUtility = new TabPage();
            lbUtilitySkills = new ListBox();
            lbChest = new Label();
            lbHead = new Label();
            lbEndurance = new Label();
            label16 = new Label();
            lbToughness = new Label();
            label14 = new Label();
            lbInsight = new Label();
            label12 = new Label();
            lbAgility = new Label();
            label10 = new Label();
            lbStrength = new Label();
            label6 = new Label();
            groupBox1 = new GroupBox();
            btLoadout = new Button();
            label1 = new Label();
            dgInventory = new DataGridView();
            Item = new DataGridViewTextBoxColumn();
            Count = new DataGridViewTextBoxColumn();
            LO = new DataGridViewTextBoxColumn();
            lbEquipped = new ListBox();
            pnlUtilitySlots = new Panel();
            lbEncumber = new Label();
            btDrop = new Button();
            btEquip = new Button();
            lbCapacity = new Label();
            btDropAll = new Button();
            label13 = new Label();
            label8 = new Label();
            lbWeight = new Label();
            btDismiss = new Button();
            btDeactivate = new Button();
            lbCash = new Label();
            label3 = new Label();
            lbLocation = new Label();
            label4 = new Label();
            lbRoster = new Label();
            label5 = new Label();
            lbActive = new Label();
            label7 = new Label();
            label2 = new Label();
            lbShip = new Label();
            lbBerths = new Label();
            label9 = new Label();
            lbInsufficientBerths = new Label();
            cdPickColour = new ColorDialog();
            ((System.ComponentModel.ISupportInitialize)dgSoldiers).BeginInit();
            gbSoldier.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pbExperience).BeginInit();
            groupBox2.SuspendLayout();
            tbSkills.SuspendLayout();
            tpMilitary.SuspendLayout();
            tpUtility.SuspendLayout();
            groupBox1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgInventory).BeginInit();
            SuspendLayout();
            // 
            // dgSoldiers
            // 
            dgSoldiers.AllowUserToAddRows = false;
            dgSoldiers.AllowUserToDeleteRows = false;
            dgSoldiers.AllowUserToResizeColumns = false;
            dgSoldiers.AllowUserToResizeRows = false;
            dgSoldiers.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgSoldiers.Columns.AddRange(new DataGridViewColumn[] { SoldierName, SoldierRace, SoldierLevel, SoldierStatus });
            dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle1.BackColor = SystemColors.Window;
            dataGridViewCellStyle1.Font = new Font("Microsoft Sans Serif", 9.75F);
            dataGridViewCellStyle1.ForeColor = SystemColors.ControlText;
            dataGridViewCellStyle1.SelectionBackColor = SystemColors.Highlight;
            dataGridViewCellStyle1.SelectionForeColor = SystemColors.HighlightText;
            dataGridViewCellStyle1.WrapMode = DataGridViewTriState.False;
            dgSoldiers.DefaultCellStyle = dataGridViewCellStyle1;
            dgSoldiers.Location = new Point(20, 193);
            dgSoldiers.Margin = new Padding(6, 5, 6, 5);
            dgSoldiers.MultiSelect = false;
            dgSoldiers.Name = "dgSoldiers";
            dgSoldiers.ReadOnly = true;
            dgSoldiers.RowHeadersWidth = 62;
            dgSoldiers.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
            dgSoldiers.ScrollBars = ScrollBars.Vertical;
            dgSoldiers.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgSoldiers.Size = new Size(760, 983);
            dgSoldiers.TabIndex = 0;
            dgSoldiers.SelectionChanged += dgSoldiers_SelectionChanged;
            // 
            // SoldierName
            // 
            SoldierName.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            SoldierName.HeaderText = "Soldier Name";
            SoldierName.MinimumWidth = 8;
            SoldierName.Name = "SoldierName";
            SoldierName.ReadOnly = true;
            // 
            // SoldierRace
            // 
            SoldierRace.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            SoldierRace.HeaderText = "Race";
            SoldierRace.MinimumWidth = 8;
            SoldierRace.Name = "SoldierRace";
            SoldierRace.ReadOnly = true;
            SoldierRace.Width = 85;
            // 
            // SoldierLevel
            // 
            SoldierLevel.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            SoldierLevel.HeaderText = "Level";
            SoldierLevel.MinimumWidth = 8;
            SoldierLevel.Name = "SoldierLevel";
            SoldierLevel.ReadOnly = true;
            SoldierLevel.Width = 87;
            // 
            // SoldierStatus
            // 
            SoldierStatus.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            SoldierStatus.HeaderText = "Status";
            SoldierStatus.MinimumWidth = 8;
            SoldierStatus.Name = "SoldierStatus";
            SoldierStatus.ReadOnly = true;
            SoldierStatus.Width = 96;
            // 
            // btInventory
            // 
            btInventory.AllowDrop = true;
            btInventory.Font = new Font("Microsoft Sans Serif", 15.75F);
            btInventory.Location = new Point(403, 1205);
            btInventory.Margin = new Padding(6, 5, 6, 5);
            btInventory.Name = "btInventory";
            btInventory.Size = new Size(377, 155);
            btInventory.TabIndex = 7;
            btInventory.Text = "View Ship Storage";
            btInventory.UseVisualStyleBackColor = true;
            btInventory.Click += btInventory_Click;
            btInventory.DragDrop += btInventory_DragDrop;
            btInventory.DragEnter += btInventory_DragEnter;
            // 
            // gbSoldier
            // 
            gbSoldier.Controls.Add(btUpgradeStat);
            gbSoldier.Controls.Add(btColour);
            gbSoldier.Controls.Add(btIncreaseSkill);
            gbSoldier.Controls.Add(btAddNewSkill);
            gbSoldier.Controls.Add(lbUnspent);
            gbSoldier.Controls.Add(label17);
            gbSoldier.Controls.Add(pbExperience);
            gbSoldier.Controls.Add(groupBox2);
            gbSoldier.Controls.Add(lbDeactivated);
            gbSoldier.Controls.Add(lbRFoot);
            gbSoldier.Controls.Add(lbRLeg);
            gbSoldier.Controls.Add(lbLFoot);
            gbSoldier.Controls.Add(lbLLeg);
            gbSoldier.Controls.Add(lbLHand);
            gbSoldier.Controls.Add(lbRHand);
            gbSoldier.Controls.Add(lbLArm);
            gbSoldier.Controls.Add(lbRArm);
            gbSoldier.Controls.Add(tbSkills);
            gbSoldier.Controls.Add(lbChest);
            gbSoldier.Controls.Add(lbHead);
            gbSoldier.Controls.Add(lbEndurance);
            gbSoldier.Controls.Add(label16);
            gbSoldier.Controls.Add(lbToughness);
            gbSoldier.Controls.Add(label14);
            gbSoldier.Controls.Add(lbInsight);
            gbSoldier.Controls.Add(label12);
            gbSoldier.Controls.Add(lbAgility);
            gbSoldier.Controls.Add(label10);
            gbSoldier.Controls.Add(lbStrength);
            gbSoldier.Controls.Add(label6);
            gbSoldier.Controls.Add(groupBox1);
            gbSoldier.Location = new Point(791, 22);
            gbSoldier.Margin = new Padding(6, 5, 6, 5);
            gbSoldier.Name = "gbSoldier";
            gbSoldier.Padding = new Padding(6, 5, 6, 5);
            gbSoldier.Size = new Size(703, 1338);
            gbSoldier.TabIndex = 8;
            gbSoldier.TabStop = false;
            gbSoldier.Text = "Soldier Details";
            // 
            // btUpgradeStat
            // 
            btUpgradeStat.Font = new Font("Segoe UI", 9.75F);
            btUpgradeStat.Location = new Point(173, 20);
            btUpgradeStat.Margin = new Padding(0);
            btUpgradeStat.Name = "btUpgradeStat";
            btUpgradeStat.Size = new Size(49, 40);
            btUpgradeStat.TabIndex = 93;
            btUpgradeStat.Text = "+8";
            btUpgradeStat.UseVisualStyleBackColor = true;
            btUpgradeStat.Click += btUpgradeStat_Click;
            // 
            // btColour
            // 
            btColour.Location = new Point(611, 312);
            btColour.Margin = new Padding(6, 5, 6, 5);
            btColour.Name = "btColour";
            btColour.Size = new Size(69, 45);
            btColour.TabIndex = 92;
            btColour.UseVisualStyleBackColor = true;
            btColour.Click += btColour_Click;
            // 
            // btIncreaseSkill
            // 
            btIncreaseSkill.Location = new Point(189, 1252);
            btIncreaseSkill.Margin = new Padding(0);
            btIncreaseSkill.Name = "btIncreaseSkill";
            btIncreaseSkill.Size = new Size(74, 72);
            btIncreaseSkill.TabIndex = 91;
            btIncreaseSkill.Text = "Boost Skill";
            btIncreaseSkill.UseVisualStyleBackColor = true;
            btIncreaseSkill.Click += btIncreaseSkill_Click;
            // 
            // btAddNewSkill
            // 
            btAddNewSkill.Location = new Point(99, 1252);
            btAddNewSkill.Margin = new Padding(6, 5, 6, 5);
            btAddNewSkill.Name = "btAddNewSkill";
            btAddNewSkill.Size = new Size(84, 73);
            btAddNewSkill.TabIndex = 90;
            btAddNewSkill.Text = "Add New";
            btAddNewSkill.UseVisualStyleBackColor = true;
            btAddNewSkill.Click += btAddNewSkill_Click;
            // 
            // lbUnspent
            // 
            lbUnspent.BorderStyle = BorderStyle.FixedSingle;
            lbUnspent.Font = new Font("Microsoft Sans Serif", 9.75F);
            lbUnspent.Location = new Point(26, 1283);
            lbUnspent.Margin = new Padding(9, 3, 9, 3);
            lbUnspent.Name = "lbUnspent";
            lbUnspent.Size = new Size(59, 40);
            lbUnspent.TabIndex = 89;
            lbUnspent.Text = "88";
            lbUnspent.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label17
            // 
            label17.AutoSize = true;
            label17.Location = new Point(17, 1250);
            label17.Margin = new Padding(6, 0, 6, 0);
            label17.Name = "label17";
            label17.Size = new Size(78, 25);
            label17.TabIndex = 88;
            label17.Text = "Unspent";
            // 
            // pbExperience
            // 
            pbExperience.BorderStyle = BorderStyle.FixedSingle;
            pbExperience.Location = new Point(306, 370);
            pbExperience.Margin = new Padding(6, 5, 6, 5);
            pbExperience.Name = "pbExperience";
            pbExperience.Size = new Size(375, 39);
            pbExperience.TabIndex = 87;
            pbExperience.TabStop = false;
            pbExperience.Paint += pbExperience_Paint;
            // 
            // groupBox2
            // 
            groupBox2.Controls.Add(lbStamina);
            groupBox2.Controls.Add(label22);
            groupBox2.Controls.Add(lbLevel);
            groupBox2.Controls.Add(label15);
            groupBox2.Controls.Add(label20);
            groupBox2.Controls.Add(lbAttackTotal);
            groupBox2.Controls.Add(label38);
            groupBox2.Controls.Add(lbDefenceTotal);
            groupBox2.Controls.Add(lbHealthTotal);
            groupBox2.Controls.Add(lbArmour);
            groupBox2.Controls.Add(label11);
            groupBox2.Controls.Add(label18);
            groupBox2.Location = new Point(13, 315);
            groupBox2.Margin = new Padding(6, 5, 6, 5);
            groupBox2.Name = "groupBox2";
            groupBox2.Padding = new Padding(6, 5, 6, 5);
            groupBox2.Size = new Size(247, 397);
            groupBox2.TabIndex = 86;
            groupBox2.TabStop = false;
            groupBox2.Text = "Primary Stats";
            // 
            // lbStamina
            // 
            lbStamina.BackColor = Color.Gold;
            lbStamina.BorderStyle = BorderStyle.FixedSingle;
            lbStamina.Font = new Font("Microsoft Sans Serif", 12F);
            lbStamina.Location = new Point(126, 332);
            lbStamina.Margin = new Padding(9, 3, 9, 3);
            lbStamina.Name = "lbStamina";
            lbStamina.Size = new Size(93, 44);
            lbStamina.TabIndex = 92;
            lbStamina.Text = "888/88";
            lbStamina.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label22
            // 
            label22.AutoSize = true;
            label22.Font = new Font("Microsoft Sans Serif", 9.75F);
            label22.Location = new Point(24, 342);
            label22.Margin = new Padding(6, 0, 6, 0);
            label22.Name = "label22";
            label22.Size = new Size(84, 25);
            label22.TabIndex = 91;
            label22.Text = "Stamina";
            label22.TextAlign = ContentAlignment.MiddleRight;
            // 
            // lbLevel
            // 
            lbLevel.BackColor = SystemColors.Window;
            lbLevel.BorderStyle = BorderStyle.FixedSingle;
            lbLevel.Font = new Font("Microsoft Sans Serif", 12F);
            lbLevel.Location = new Point(126, 40);
            lbLevel.Margin = new Padding(9, 3, 9, 3);
            lbLevel.Name = "lbLevel";
            lbLevel.Size = new Size(93, 44);
            lbLevel.TabIndex = 90;
            lbLevel.Text = "888";
            lbLevel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label15
            // 
            label15.AutoSize = true;
            label15.Font = new Font("Microsoft Sans Serif", 9.75F);
            label15.Location = new Point(47, 50);
            label15.Margin = new Padding(6, 0, 6, 0);
            label15.Name = "label15";
            label15.Size = new Size(59, 25);
            label15.TabIndex = 49;
            label15.Text = "Level";
            label15.TextAlign = ContentAlignment.MiddleRight;
            // 
            // label20
            // 
            label20.AutoSize = true;
            label20.Font = new Font("Microsoft Sans Serif", 9.75F);
            label20.Location = new Point(21, 225);
            label20.Margin = new Padding(6, 0, 6, 0);
            label20.Name = "label20";
            label20.Size = new Size(85, 25);
            label20.TabIndex = 89;
            label20.Text = "Defence";
            label20.TextAlign = ContentAlignment.MiddleRight;
            // 
            // lbAttackTotal
            // 
            lbAttackTotal.BackColor = Color.Tomato;
            lbAttackTotal.BorderStyle = BorderStyle.FixedSingle;
            lbAttackTotal.Font = new Font("Microsoft Sans Serif", 12F);
            lbAttackTotal.Location = new Point(126, 158);
            lbAttackTotal.Margin = new Padding(9, 3, 9, 3);
            lbAttackTotal.Name = "lbAttackTotal";
            lbAttackTotal.Size = new Size(93, 44);
            lbAttackTotal.TabIndex = 80;
            lbAttackTotal.Text = "888";
            lbAttackTotal.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label38
            // 
            label38.AutoSize = true;
            label38.Font = new Font("Microsoft Sans Serif", 9.75F);
            label38.Location = new Point(41, 168);
            label38.Margin = new Padding(6, 0, 6, 0);
            label38.Name = "label38";
            label38.Size = new Size(67, 25);
            label38.TabIndex = 76;
            label38.Text = "Attack";
            label38.TextAlign = ContentAlignment.MiddleRight;
            // 
            // lbDefenceTotal
            // 
            lbDefenceTotal.BackColor = SystemColors.Highlight;
            lbDefenceTotal.BorderStyle = BorderStyle.FixedSingle;
            lbDefenceTotal.Font = new Font("Microsoft Sans Serif", 12F);
            lbDefenceTotal.Location = new Point(126, 217);
            lbDefenceTotal.Margin = new Padding(9, 3, 9, 3);
            lbDefenceTotal.Name = "lbDefenceTotal";
            lbDefenceTotal.Size = new Size(93, 44);
            lbDefenceTotal.TabIndex = 61;
            lbDefenceTotal.Text = "888";
            lbDefenceTotal.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lbHealthTotal
            // 
            lbHealthTotal.BackColor = Color.LimeGreen;
            lbHealthTotal.BorderStyle = BorderStyle.FixedSingle;
            lbHealthTotal.Font = new Font("Microsoft Sans Serif", 12F);
            lbHealthTotal.Location = new Point(126, 100);
            lbHealthTotal.Margin = new Padding(9, 3, 9, 3);
            lbHealthTotal.Name = "lbHealthTotal";
            lbHealthTotal.Size = new Size(93, 44);
            lbHealthTotal.TabIndex = 60;
            lbHealthTotal.Text = "888";
            lbHealthTotal.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lbArmour
            // 
            lbArmour.BackColor = SystemColors.ControlLight;
            lbArmour.BorderStyle = BorderStyle.FixedSingle;
            lbArmour.Font = new Font("Microsoft Sans Serif", 12F);
            lbArmour.Location = new Point(126, 273);
            lbArmour.Margin = new Padding(9, 3, 9, 3);
            lbArmour.Name = "lbArmour";
            lbArmour.Size = new Size(93, 44);
            lbArmour.TabIndex = 88;
            lbArmour.Text = "888";
            lbArmour.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label11
            // 
            label11.AutoSize = true;
            label11.Font = new Font("Microsoft Sans Serif", 9.75F);
            label11.Location = new Point(39, 108);
            label11.Margin = new Padding(6, 0, 6, 0);
            label11.Name = "label11";
            label11.Size = new Size(68, 25);
            label11.TabIndex = 48;
            label11.Text = "Health";
            label11.TextAlign = ContentAlignment.MiddleRight;
            // 
            // label18
            // 
            label18.AutoSize = true;
            label18.Font = new Font("Microsoft Sans Serif", 9.75F);
            label18.Location = new Point(33, 283);
            label18.Margin = new Padding(6, 0, 6, 0);
            label18.Name = "label18";
            label18.Size = new Size(76, 25);
            label18.TabIndex = 87;
            label18.Text = "Armour";
            label18.TextAlign = ContentAlignment.MiddleRight;
            // 
            // lbDeactivated
            // 
            lbDeactivated.AutoSize = true;
            lbDeactivated.ForeColor = Color.Red;
            lbDeactivated.Location = new Point(250, 32);
            lbDeactivated.Margin = new Padding(6, 0, 6, 0);
            lbDeactivated.Name = "lbDeactivated";
            lbDeactivated.Size = new Size(185, 25);
            lbDeactivated.TabIndex = 85;
            lbDeactivated.Text = "Soldier is deactivated!";
            lbDeactivated.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lbRFoot
            // 
            lbRFoot.BorderStyle = BorderStyle.FixedSingle;
            lbRFoot.Font = new Font("Microsoft Sans Serif", 12F);
            lbRFoot.Location = new Point(494, 313);
            lbRFoot.Margin = new Padding(0);
            lbRFoot.Name = "lbRFoot";
            lbRFoot.Size = new Size(42, 37);
            lbRFoot.TabIndex = 47;
            lbRFoot.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lbRLeg
            // 
            lbRLeg.BorderStyle = BorderStyle.FixedSingle;
            lbRLeg.Font = new Font("Microsoft Sans Serif", 12F);
            lbRLeg.Location = new Point(494, 208);
            lbRLeg.Margin = new Padding(0);
            lbRLeg.Name = "lbRLeg";
            lbRLeg.Size = new Size(42, 102);
            lbRLeg.TabIndex = 46;
            lbRLeg.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lbLFoot
            // 
            lbLFoot.BorderStyle = BorderStyle.FixedSingle;
            lbLFoot.Font = new Font("Microsoft Sans Serif", 12F);
            lbLFoot.Location = new Point(444, 313);
            lbLFoot.Margin = new Padding(0);
            lbLFoot.Name = "lbLFoot";
            lbLFoot.Size = new Size(42, 37);
            lbLFoot.TabIndex = 45;
            lbLFoot.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lbLLeg
            // 
            lbLLeg.BorderStyle = BorderStyle.FixedSingle;
            lbLLeg.Font = new Font("Microsoft Sans Serif", 12F);
            lbLLeg.Location = new Point(444, 208);
            lbLLeg.Margin = new Padding(0);
            lbLLeg.Name = "lbLLeg";
            lbLLeg.Size = new Size(42, 102);
            lbLLeg.TabIndex = 44;
            lbLLeg.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lbLHand
            // 
            lbLHand.BorderStyle = BorderStyle.FixedSingle;
            lbLHand.Font = new Font("Microsoft Sans Serif", 12F);
            lbLHand.Location = new Point(399, 203);
            lbLHand.Margin = new Padding(0);
            lbLHand.Name = "lbLHand";
            lbLHand.Size = new Size(42, 44);
            lbLHand.TabIndex = 43;
            lbLHand.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lbRHand
            // 
            lbRHand.BorderStyle = BorderStyle.FixedSingle;
            lbRHand.Font = new Font("Microsoft Sans Serif", 12F);
            lbRHand.Location = new Point(540, 203);
            lbRHand.Margin = new Padding(0);
            lbRHand.Name = "lbRHand";
            lbRHand.Size = new Size(42, 44);
            lbRHand.TabIndex = 42;
            lbRHand.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lbLArm
            // 
            lbLArm.BorderStyle = BorderStyle.FixedSingle;
            lbLArm.Font = new Font("Microsoft Sans Serif", 12F);
            lbLArm.Location = new Point(399, 83);
            lbLArm.Margin = new Padding(0);
            lbLArm.Name = "lbLArm";
            lbLArm.Size = new Size(42, 117);
            lbLArm.TabIndex = 41;
            lbLArm.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lbRArm
            // 
            lbRArm.BorderStyle = BorderStyle.FixedSingle;
            lbRArm.Font = new Font("Microsoft Sans Serif", 12F);
            lbRArm.Location = new Point(540, 83);
            lbRArm.Margin = new Padding(0);
            lbRArm.Name = "lbRArm";
            lbRArm.Size = new Size(42, 117);
            lbRArm.TabIndex = 40;
            lbRArm.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // tbSkills
            // 
            tbSkills.Controls.Add(tpMilitary);
            tbSkills.Controls.Add(tpUtility);
            tbSkills.Location = new Point(14, 723);
            tbSkills.Margin = new Padding(6, 5, 6, 5);
            tbSkills.Name = "tbSkills";
            tbSkills.SelectedIndex = 0;
            tbSkills.Size = new Size(260, 523);
            tbSkills.TabIndex = 39;
            tbSkills.SelectedIndexChanged += tbSkills_SelectedIndexChanged;
            // 
            // tpMilitary
            // 
            tpMilitary.Controls.Add(lbWeaponSkills);
            tpMilitary.Font = new Font("Microsoft Sans Serif", 9.75F);
            tpMilitary.Location = new Point(4, 34);
            tpMilitary.Margin = new Padding(6, 5, 6, 5);
            tpMilitary.Name = "tpMilitary";
            tpMilitary.Padding = new Padding(6, 5, 6, 5);
            tpMilitary.Size = new Size(252, 485);
            tpMilitary.TabIndex = 0;
            tpMilitary.Text = "Weapon Skills";
            tpMilitary.UseVisualStyleBackColor = true;
            // 
            // lbWeaponSkills
            // 
            lbWeaponSkills.FormattingEnabled = true;
            lbWeaponSkills.Location = new Point(0, 3);
            lbWeaponSkills.Margin = new Padding(6, 5, 6, 5);
            lbWeaponSkills.Name = "lbWeaponSkills";
            lbWeaponSkills.Size = new Size(238, 454);
            lbWeaponSkills.TabIndex = 0;
            // 
            // tpUtility
            // 
            tpUtility.Controls.Add(lbUtilitySkills);
            tpUtility.Location = new Point(4, 34);
            tpUtility.Margin = new Padding(6, 5, 6, 5);
            tpUtility.Name = "tpUtility";
            tpUtility.Padding = new Padding(6, 5, 6, 5);
            tpUtility.Size = new Size(252, 485);
            tpUtility.TabIndex = 1;
            tpUtility.Text = "Utility Skills";
            tpUtility.UseVisualStyleBackColor = true;
            // 
            // lbUtilitySkills
            // 
            lbUtilitySkills.Font = new Font("Microsoft Sans Serif", 9.75F);
            lbUtilitySkills.FormattingEnabled = true;
            lbUtilitySkills.Location = new Point(0, 3);
            lbUtilitySkills.Margin = new Padding(6, 5, 6, 5);
            lbUtilitySkills.Name = "lbUtilitySkills";
            lbUtilitySkills.Size = new Size(238, 454);
            lbUtilitySkills.TabIndex = 1;
            lbUtilitySkills.SelectedIndexChanged += lbUtilitySkills_SelectedIndexChanged;
            lbUtilitySkills.DoubleClick += lbUtilitySkills_DoubleClick;
            // 
            // lbChest
            // 
            lbChest.BorderStyle = BorderStyle.FixedSingle;
            lbChest.Font = new Font("Microsoft Sans Serif", 14.25F);
            lbChest.Location = new Point(443, 83);
            lbChest.Margin = new Padding(0);
            lbChest.Name = "lbChest";
            lbChest.Size = new Size(95, 122);
            lbChest.TabIndex = 35;
            lbChest.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lbHead
            // 
            lbHead.BorderStyle = BorderStyle.FixedSingle;
            lbHead.Font = new Font("Microsoft Sans Serif", 12F);
            lbHead.Location = new Point(461, 35);
            lbHead.Margin = new Padding(0);
            lbHead.Name = "lbHead";
            lbHead.Size = new Size(59, 44);
            lbHead.TabIndex = 34;
            lbHead.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lbEndurance
            // 
            lbEndurance.BorderStyle = BorderStyle.FixedSingle;
            lbEndurance.Font = new Font("Microsoft Sans Serif", 12F);
            lbEndurance.Location = new Point(159, 265);
            lbEndurance.Margin = new Padding(9, 3, 9, 3);
            lbEndurance.Name = "lbEndurance";
            lbEndurance.Size = new Size(76, 40);
            lbEndurance.TabIndex = 29;
            lbEndurance.Text = "888";
            lbEndurance.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label16
            // 
            label16.AutoSize = true;
            label16.Font = new Font("Microsoft Sans Serif", 9.75F);
            label16.Location = new Point(27, 272);
            label16.Margin = new Padding(6, 0, 6, 0);
            label16.Name = "label16";
            label16.Size = new Size(107, 25);
            label16.TabIndex = 28;
            label16.Text = "Endurance";
            label16.TextAlign = ContentAlignment.MiddleRight;
            // 
            // lbToughness
            // 
            lbToughness.BorderStyle = BorderStyle.FixedSingle;
            lbToughness.Font = new Font("Microsoft Sans Serif", 12F);
            lbToughness.Location = new Point(159, 215);
            lbToughness.Margin = new Padding(9, 3, 9, 3);
            lbToughness.Name = "lbToughness";
            lbToughness.Size = new Size(76, 40);
            lbToughness.TabIndex = 27;
            lbToughness.Text = "888";
            lbToughness.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label14
            // 
            label14.AutoSize = true;
            label14.Font = new Font("Microsoft Sans Serif", 9.75F);
            label14.Location = new Point(21, 222);
            label14.Margin = new Padding(6, 0, 6, 0);
            label14.Name = "label14";
            label14.Size = new Size(111, 25);
            label14.TabIndex = 26;
            label14.Text = "Toughness";
            label14.TextAlign = ContentAlignment.MiddleRight;
            // 
            // lbInsight
            // 
            lbInsight.BorderStyle = BorderStyle.FixedSingle;
            lbInsight.Font = new Font("Microsoft Sans Serif", 12F);
            lbInsight.Location = new Point(159, 165);
            lbInsight.Margin = new Padding(9, 3, 9, 3);
            lbInsight.Name = "lbInsight";
            lbInsight.Size = new Size(76, 40);
            lbInsight.TabIndex = 25;
            lbInsight.Text = "888";
            lbInsight.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label12
            // 
            label12.AutoSize = true;
            label12.Font = new Font("Microsoft Sans Serif", 9.75F);
            label12.Location = new Point(60, 172);
            label12.Margin = new Padding(6, 0, 6, 0);
            label12.Name = "label12";
            label12.Size = new Size(69, 25);
            label12.TabIndex = 24;
            label12.Text = "Insight";
            label12.TextAlign = ContentAlignment.MiddleRight;
            // 
            // lbAgility
            // 
            lbAgility.BorderStyle = BorderStyle.FixedSingle;
            lbAgility.Font = new Font("Microsoft Sans Serif", 12F);
            lbAgility.Location = new Point(159, 115);
            lbAgility.Margin = new Padding(9, 3, 9, 3);
            lbAgility.Name = "lbAgility";
            lbAgility.Size = new Size(76, 40);
            lbAgility.TabIndex = 23;
            lbAgility.Text = "888";
            lbAgility.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label10
            // 
            label10.AutoSize = true;
            label10.Font = new Font("Microsoft Sans Serif", 9.75F);
            label10.Location = new Point(74, 122);
            label10.Margin = new Padding(6, 0, 6, 0);
            label10.Name = "label10";
            label10.Size = new Size(64, 25);
            label10.TabIndex = 22;
            label10.Text = "Agility";
            label10.TextAlign = ContentAlignment.MiddleRight;
            // 
            // lbStrength
            // 
            lbStrength.BorderStyle = BorderStyle.FixedSingle;
            lbStrength.Font = new Font("Microsoft Sans Serif", 12F);
            lbStrength.Location = new Point(159, 65);
            lbStrength.Margin = new Padding(9, 3, 9, 3);
            lbStrength.Name = "lbStrength";
            lbStrength.Size = new Size(76, 40);
            lbStrength.TabIndex = 21;
            lbStrength.Text = "888";
            lbStrength.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label6
            // 
            label6.AutoSize = true;
            label6.Font = new Font("Microsoft Sans Serif", 9.75F);
            label6.Location = new Point(53, 72);
            label6.Margin = new Padding(6, 0, 6, 0);
            label6.Name = "label6";
            label6.Size = new Size(86, 25);
            label6.TabIndex = 20;
            label6.Text = "Strength";
            label6.TextAlign = ContentAlignment.MiddleRight;
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(btLoadout);
            groupBox1.Controls.Add(label1);
            groupBox1.Controls.Add(dgInventory);
            groupBox1.Controls.Add(pnlUtilitySlots);
            groupBox1.Controls.Add(lbEquipped);
            groupBox1.Controls.Add(lbEncumber);
            groupBox1.Controls.Add(btDrop);
            groupBox1.Controls.Add(btEquip);
            groupBox1.Controls.Add(lbCapacity);
            groupBox1.Controls.Add(btDropAll);
            groupBox1.Controls.Add(label13);
            groupBox1.Controls.Add(label8);
            groupBox1.Controls.Add(lbWeight);
            groupBox1.Location = new Point(293, 420);
            groupBox1.Margin = new Padding(6, 5, 6, 5);
            groupBox1.Name = "groupBox1";
            groupBox1.Padding = new Padding(6, 5, 6, 5);
            groupBox1.Size = new Size(399, 892);
            groupBox1.TabIndex = 33;
            groupBox1.TabStop = false;
            groupBox1.Text = "Inventory";
            // 
            // btLoadout
            // 
            btLoadout.Location = new Point(243, 840);
            btLoadout.Margin = new Padding(6, 5, 6, 5);
            btLoadout.Name = "btLoadout";
            btLoadout.Size = new Size(144, 42);
            btLoadout.TabIndex = 48;
            btLoadout.Text = "Set Loadout";
            btLoadout.UseVisualStyleBackColor = true;
            btLoadout.Click += btLoadout_Click;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Font = new Font("Microsoft Sans Serif", 9F);
            label1.Location = new Point(243, 795);
            label1.Margin = new Padding(6, 0, 6, 0);
            label1.Name = "label1";
            label1.Size = new Size(57, 22);
            label1.TabIndex = 47;
            label1.Text = "Enc%";
            label1.TextAlign = ContentAlignment.MiddleRight;
            // 
            // dgInventory
            // 
            dgInventory.AllowDrop = true;
            dgInventory.AllowUserToAddRows = false;
            dgInventory.AllowUserToDeleteRows = false;
            dgInventory.AllowUserToResizeColumns = false;
            dgInventory.AllowUserToResizeRows = false;
            dgInventory.Anchor = AnchorStyles.None;
            dgInventory.BackgroundColor = SystemColors.ControlLightLight;
            dgInventory.ColumnHeadersHeight = 34;
            dgInventory.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgInventory.ColumnHeadersVisible = false;
            dgInventory.Columns.AddRange(new DataGridViewColumn[] { Item, Count, LO });
            dgInventory.Location = new Point(13, 37);
            dgInventory.Margin = new Padding(6, 5, 6, 5);
            dgInventory.Name = "dgInventory";
            dgInventory.ReadOnly = true;
            dgInventory.RowHeadersVisible = false;
            dgInventory.RowHeadersWidth = 62;
            dgInventory.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
            dgInventory.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgInventory.Size = new Size(374, 448);
            dgInventory.TabIndex = 46;
            dgInventory.SelectionChanged += dgInventory_SelectedIndexChanged;
            dgInventory.DragDrop += dgInventory_DragDrop;
            dgInventory.DragEnter += dgInventory_DragEnter;
            dgInventory.DoubleClick += dgInventory_DoubleClick;
            dgInventory.KeyUp += dgInventory_KeyUp;
            dgInventory.MouseDown += dgInventory_MouseDown;
            dgInventory.MouseMove += dgInventory_MouseMove;
            dgInventory.MouseUp += dgInventory_MouseUp;
            // 
            // Item
            // 
            Item.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            Item.HeaderText = "Item";
            Item.MinimumWidth = 8;
            Item.Name = "Item";
            Item.ReadOnly = true;
            // 
            // Count
            // 
            Count.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            Count.HeaderText = "Count";
            Count.MinimumWidth = 8;
            Count.Name = "Count";
            Count.ReadOnly = true;
            Count.Width = 8;
            // 
            // LO
            // 
            LO.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            LO.HeaderText = "LO";
            LO.MinimumWidth = 8;
            LO.Name = "LO";
            LO.ReadOnly = true;
            LO.Width = 8;
            // 
            // lbEquipped
            // 
            lbEquipped.AllowDrop = true;
            lbEquipped.FormattingEnabled = true;
            lbEquipped.HorizontalScrollbar = true;
            lbEquipped.Location = new Point(13, 614);
            lbEquipped.Margin = new Padding(6, 5, 6, 5);
            lbEquipped.Name = "lbEquipped";
            lbEquipped.Size = new Size(373, 165);
            lbEquipped.TabIndex = 45;
            lbEquipped.SelectedIndexChanged += lbEquipped_SelectedIndexChanged;
            lbEquipped.DragDrop += lbEquipped_DragDrop;
            lbEquipped.DragEnter += lbEquipped_DragEnter;
            lbEquipped.DoubleClick += lbEquipped_DoubleClick;
            lbEquipped.MouseDown += lbEquipped_MouseDown;
            lbEquipped.MouseMove += lbEquipped_MouseMove;
            lbEquipped.MouseUp += lbEquipped_MouseUp;
            // 
            // pnlUtilitySlots
            // 
            pnlUtilitySlots.AllowDrop = true;
            pnlUtilitySlots.Location = new Point(13, 550);
            pnlUtilitySlots.Margin = new Padding(6, 5, 6, 5);
            pnlUtilitySlots.Name = "pnlUtilitySlots";
            pnlUtilitySlots.Size = new Size(373, 56);
            pnlUtilitySlots.TabIndex = 49;
            // 
            // lbEncumber
            // 
            lbEncumber.BorderStyle = BorderStyle.FixedSingle;
            lbEncumber.Font = new Font("Microsoft Sans Serif", 9.75F);
            lbEncumber.Location = new Point(304, 790);
            lbEncumber.Margin = new Padding(9, 3, 9, 3);
            lbEncumber.Name = "lbEncumber";
            lbEncumber.Size = new Size(82, 40);
            lbEncumber.TabIndex = 44;
            lbEncumber.Text = "100%";
            lbEncumber.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // btDrop
            // 
            btDrop.Location = new Point(176, 495);
            btDrop.Margin = new Padding(6, 5, 6, 5);
            btDrop.Name = "btDrop";
            btDrop.Size = new Size(103, 45);
            btDrop.TabIndex = 2;
            btDrop.Text = "Store";
            btDrop.UseVisualStyleBackColor = true;
            btDrop.Click += btDrop_Click;
            // 
            // btEquip
            // 
            btEquip.Location = new Point(13, 495);
            btEquip.Margin = new Padding(6, 5, 6, 5);
            btEquip.Name = "btEquip";
            btEquip.Size = new Size(114, 45);
            btEquip.TabIndex = 1;
            btEquip.Text = "Equip";
            btEquip.UseVisualStyleBackColor = true;
            btEquip.Click += btEquip_Click;
            // 
            // lbCapacity
            // 
            lbCapacity.BorderStyle = BorderStyle.FixedSingle;
            lbCapacity.Font = new Font("Microsoft Sans Serif", 9.75F);
            lbCapacity.Location = new Point(101, 842);
            lbCapacity.Margin = new Padding(9, 3, 9, 3);
            lbCapacity.Name = "lbCapacity";
            lbCapacity.Size = new Size(112, 40);
            lbCapacity.TabIndex = 42;
            lbCapacity.Text = "888.88 kg";
            lbCapacity.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // btDropAll
            // 
            btDropAll.Font = new Font("Microsoft Sans Serif", 8.25F);
            btDropAll.Location = new Point(286, 495);
            btDropAll.Margin = new Padding(6, 5, 6, 5);
            btDropAll.Name = "btDropAll";
            btDropAll.Size = new Size(103, 45);
            btDropAll.TabIndex = 31;
            btDropAll.Text = "Store All";
            btDropAll.UseVisualStyleBackColor = true;
            btDropAll.Click += btDropAllClick;
            // 
            // label13
            // 
            label13.AutoSize = true;
            label13.Font = new Font("Microsoft Sans Serif", 9F);
            label13.Location = new Point(13, 848);
            label13.Margin = new Padding(6, 0, 6, 0);
            label13.Name = "label13";
            label13.Size = new Size(80, 22);
            label13.TabIndex = 41;
            label13.Text = "Capacity";
            label13.TextAlign = ContentAlignment.MiddleRight;
            // 
            // label8
            // 
            label8.AutoSize = true;
            label8.Font = new Font("Microsoft Sans Serif", 9F);
            label8.Location = new Point(27, 797);
            label8.Margin = new Padding(6, 0, 6, 0);
            label8.Name = "label8";
            label8.Size = new Size(66, 22);
            label8.TabIndex = 39;
            label8.Text = "Weight";
            label8.TextAlign = ContentAlignment.MiddleRight;
            // 
            // lbWeight
            // 
            lbWeight.BorderStyle = BorderStyle.FixedSingle;
            lbWeight.Font = new Font("Microsoft Sans Serif", 9.75F);
            lbWeight.Location = new Point(101, 790);
            lbWeight.Margin = new Padding(9, 3, 9, 3);
            lbWeight.Name = "lbWeight";
            lbWeight.Size = new Size(112, 40);
            lbWeight.TabIndex = 40;
            lbWeight.Text = "888.88 kg";
            lbWeight.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // btDismiss
            // 
            btDismiss.Font = new Font("Microsoft Sans Serif", 9.75F);
            btDismiss.Location = new Point(630, 97);
            btDismiss.Margin = new Padding(6, 5, 6, 5);
            btDismiss.Name = "btDismiss";
            btDismiss.Size = new Size(150, 53);
            btDismiss.TabIndex = 32;
            btDismiss.Text = "Dismiss";
            btDismiss.UseVisualStyleBackColor = true;
            btDismiss.Click += btDismiss_Click;
            // 
            // btDeactivate
            // 
            btDeactivate.Font = new Font("Microsoft Sans Serif", 9.75F);
            btDeactivate.Location = new Point(630, 38);
            btDeactivate.Margin = new Padding(6, 5, 6, 5);
            btDeactivate.Name = "btDeactivate";
            btDeactivate.Size = new Size(150, 53);
            btDeactivate.TabIndex = 30;
            btDeactivate.Text = "Deactivate";
            btDeactivate.UseVisualStyleBackColor = true;
            btDeactivate.Click += btDeactivate_Click;
            // 
            // lbCash
            // 
            lbCash.BorderStyle = BorderStyle.FixedSingle;
            lbCash.Font = new Font("Microsoft Sans Serif", 9.75F);
            lbCash.Location = new Point(130, 38);
            lbCash.Margin = new Padding(9, 3, 9, 3);
            lbCash.Name = "lbCash";
            lbCash.Size = new Size(159, 40);
            lbCash.TabIndex = 10;
            lbCash.Text = "8888888.88";
            lbCash.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Font = new Font("Microsoft Sans Serif", 9.75F);
            label3.Location = new Point(59, 45);
            label3.Margin = new Padding(6, 0, 6, 0);
            label3.Name = "label3";
            label3.Size = new Size(59, 25);
            label3.TabIndex = 9;
            label3.Text = "Cash";
            // 
            // lbLocation
            // 
            lbLocation.BorderStyle = BorderStyle.FixedSingle;
            lbLocation.Font = new Font("Microsoft Sans Serif", 9.75F);
            lbLocation.Location = new Point(130, 108);
            lbLocation.Margin = new Padding(9, 3, 9, 3);
            lbLocation.Name = "lbLocation";
            lbLocation.Size = new Size(176, 40);
            lbLocation.TabIndex = 12;
            lbLocation.Text = "(888.88,888.88)";
            lbLocation.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Font = new Font("Microsoft Sans Serif", 9.75F);
            label4.Location = new Point(26, 113);
            label4.Margin = new Padding(6, 0, 6, 0);
            label4.Name = "label4";
            label4.Size = new Size(86, 25);
            label4.TabIndex = 11;
            label4.Text = "Location";
            // 
            // lbRoster
            // 
            lbRoster.BorderStyle = BorderStyle.FixedSingle;
            lbRoster.Font = new Font("Microsoft Sans Serif", 9.75F);
            lbRoster.Location = new Point(433, 38);
            lbRoster.Margin = new Padding(9, 3, 9, 3);
            lbRoster.Name = "lbRoster";
            lbRoster.Size = new Size(128, 40);
            lbRoster.TabIndex = 14;
            lbRoster.Text = "888 soldiers";
            lbRoster.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Font = new Font("Microsoft Sans Serif", 9.75F);
            label5.Location = new Point(340, 45);
            label5.Margin = new Padding(6, 0, 6, 0);
            label5.Name = "label5";
            label5.Size = new Size(68, 25);
            label5.TabIndex = 13;
            label5.Text = "Roster";
            // 
            // lbActive
            // 
            lbActive.BorderStyle = BorderStyle.FixedSingle;
            lbActive.Font = new Font("Microsoft Sans Serif", 9.75F);
            lbActive.Location = new Point(433, 108);
            lbActive.Margin = new Padding(9, 3, 9, 3);
            lbActive.Name = "lbActive";
            lbActive.Size = new Size(128, 40);
            lbActive.TabIndex = 16;
            lbActive.Text = "888 soldiers";
            lbActive.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label7
            // 
            label7.AutoSize = true;
            label7.Font = new Font("Microsoft Sans Serif", 9.75F);
            label7.Location = new Point(340, 113);
            label7.Margin = new Padding(6, 0, 6, 0);
            label7.Name = "label7";
            label7.Size = new Size(66, 25);
            label7.TabIndex = 15;
            label7.Text = "Active";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Font = new Font("Microsoft Sans Serif", 9.75F);
            label2.Location = new Point(43, 1217);
            label2.Margin = new Padding(6, 0, 6, 0);
            label2.Name = "label2";
            label2.Size = new Size(52, 25);
            label2.TabIndex = 1;
            label2.Text = "Ship";
            // 
            // lbShip
            // 
            lbShip.BorderStyle = BorderStyle.FixedSingle;
            lbShip.Font = new Font("Microsoft Sans Serif", 9.75F);
            lbShip.Location = new Point(111, 1212);
            lbShip.Margin = new Padding(9, 3, 9, 3);
            lbShip.Name = "lbShip";
            lbShip.Size = new Size(261, 40);
            lbShip.TabIndex = 5;
            lbShip.Text = "Ship Design Type";
            lbShip.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // lbBerths
            // 
            lbBerths.BorderStyle = BorderStyle.FixedSingle;
            lbBerths.Font = new Font("Microsoft Sans Serif", 9.75F);
            lbBerths.Location = new Point(111, 1268);
            lbBerths.Margin = new Padding(9, 3, 9, 3);
            lbBerths.Name = "lbBerths";
            lbBerths.Size = new Size(68, 40);
            lbBerths.TabIndex = 18;
            lbBerths.Text = "888";
            lbBerths.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label9
            // 
            label9.AutoSize = true;
            label9.Font = new Font("Microsoft Sans Serif", 9.75F);
            label9.Location = new Point(26, 1275);
            label9.Margin = new Padding(6, 0, 6, 0);
            label9.Name = "label9";
            label9.Size = new Size(68, 25);
            label9.TabIndex = 17;
            label9.Text = "Berths";
            // 
            // lbInsufficientBerths
            // 
            lbInsufficientBerths.AutoSize = true;
            lbInsufficientBerths.Font = new Font("Microsoft Sans Serif", 9.75F);
            lbInsufficientBerths.ForeColor = Color.Red;
            lbInsufficientBerths.Location = new Point(213, 1275);
            lbInsufficientBerths.Margin = new Padding(6, 0, 6, 0);
            lbInsufficientBerths.Name = "lbInsufficientBerths";
            lbInsufficientBerths.Size = new Size(171, 25);
            lbInsufficientBerths.TabIndex = 19;
            lbInsufficientBerths.Text = "Insufficient Berths!";
            // 
            // cdPickColour
            // 
            cdPickColour.AnyColor = true;
            cdPickColour.Color = Color.Blue;
            cdPickColour.SolidColorOnly = true;
            // 
            // TeamView
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1513, 1383);
            Controls.Add(gbSoldier);
            Controls.Add(lbInsufficientBerths);
            Controls.Add(lbBerths);
            Controls.Add(label9);
            Controls.Add(lbActive);
            Controls.Add(label7);
            Controls.Add(lbRoster);
            Controls.Add(label5);
            Controls.Add(lbLocation);
            Controls.Add(label4);
            Controls.Add(lbCash);
            Controls.Add(label3);
            Controls.Add(btInventory);
            Controls.Add(lbShip);
            Controls.Add(label2);
            Controls.Add(dgSoldiers);
            Controls.Add(btDeactivate);
            Controls.Add(btDismiss);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            Margin = new Padding(6, 5, 6, 5);
            MaximizeBox = false;
            Name = "TeamView";
            Text = "TeamView";
            FormClosing += TeamView_FormClosing;
            Load += TeamView_Load;
            ((System.ComponentModel.ISupportInitialize)dgSoldiers).EndInit();
            gbSoldier.ResumeLayout(false);
            gbSoldier.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)pbExperience).EndInit();
            groupBox2.ResumeLayout(false);
            groupBox2.PerformLayout();
            tbSkills.ResumeLayout(false);
            tpMilitary.ResumeLayout(false);
            tpUtility.ResumeLayout(false);
            groupBox1.ResumeLayout(false);
            groupBox1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)dgInventory).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private DataGridView dgSoldiers;
        private Button btInventory;
        private GroupBox gbSoldier;
        private Label lbCash;
        private Label label3;
        private Label lbLocation;
        private Label label4;
        private Label lbRoster;
        private Label label5;
        private Label lbActive;
        private Label label7;
        private Label label2;
        private Label lbShip;
        private Label lbBerths;
        private Label label9;
        private Label lbInsufficientBerths;
        private DataGridViewTextBoxColumn SoldierName;
        private DataGridViewTextBoxColumn SoldierRace;
        private DataGridViewTextBoxColumn SoldierLevel;
        private DataGridViewTextBoxColumn SoldierStatus;
        private Button btDismiss;
        private Button btDropAll;
        private Button btDeactivate;
        private Label lbEndurance;
        private Label label16;
        private Label lbToughness;
        private Label label14;
        private Label lbInsight;
        private Label label12;
        private Label lbAgility;
        private Label label10;
        private Label lbStrength;
        private Label label6;
        private Label lbChest;
        private Label lbHead;
        private GroupBox groupBox1;
        private Button btDrop;
        private Button btEquip;
        private Label lbEncumber;
        private Label lbCapacity;
        private Label label13;
        private Label lbWeight;
        private Label label8;
        private TabControl tbSkills;
        private TabPage tpMilitary;
        private TabPage tpUtility;
        private Label lbRFoot;
        private Label lbRLeg;
        private Label lbLFoot;
        private Label lbLLeg;
        private Label lbLHand;
        private Label lbRHand;
        private Label lbLArm;
        private Label lbRArm;
        private ListBox lbWeaponSkills;
        private ListBox lbUtilitySkills;
        private ListBox lbEquipped;
        private Panel pnlUtilitySlots;
        private Label lbDeactivated;
        private Label lbAttackTotal;
        private Label label38;
        private Label lbDefenceTotal;
        private Label lbHealthTotal;
        private Label label15;
        private Label label11;
        private GroupBox groupBox2;
        private Label lbLevel;
        private Label label20;
        private Label lbArmour;
        private Label label18;
        private PictureBox pbExperience;
        private Button btIncreaseSkill;
        private Button btAddNewSkill;
        private Label lbUnspent;
        private Label label17;
        private ColorDialog cdPickColour;
        private Button btColour;
        private Button btUpgradeStat;
        private Label lbStamina;
        private Label label22;
        private DataGridView dgInventory;
        private DataGridViewTextBoxColumn Item;
        private DataGridViewTextBoxColumn Count;
        private DataGridViewTextBoxColumn LO;
        private Label label1;
        private Button btLoadout;
    }
}