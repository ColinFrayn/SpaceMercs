using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Dialogs;
using SpaceMercs.Graphics;
using SpaceMercs.Graphics.Shapes;
using SpaceMercs.Items;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using static SpaceMercs.Delegates;

namespace SpaceMercs {
    public class Soldier : IEntity {
        public enum UtilitySkill { Unspent, Medic, Engineer, Gunsmith, Armoursmith, Bladesmith, Miner, Stealth, Scavenging, Perception }
        public enum SoldierType { Skirmisher, Assault, Pistoleer, Enforcer, Assassin, Brute, Grenadier, Sniper, Heavy, Chemicals, None };

        // Generic stuff
        public Team? PlayerTeam { get; internal set; } // Could be null (if an unhired mercenary)
        public AstronomicalObject? aoLocation { get; internal set; } // Usually ignored, unless soldier is deactivated
        private int iTextureID = -1;
        public bool IsActive { get; private set; }
        public string SoldierID {
            get {
                return Name + "/" + Level + "/" + Race.Name + "/" + Gender + "/" + (BaseStrength ^ BaseAgility ^ BaseInsight ^ BaseToughness ^ BaseEndurance);
            }
        }
        public Point GoTo { get; set; }
        public bool OnMission { get; set; }
        private readonly Random rnd;
        public int PointsToSpend { get; private set; }

        // IEntity Stuff
        public int X { get; private set; }
        public int Y { get; private set; }
        public int Level { get; private set; }
        public double Health { get; private set; }
        public double MaxHealth { get; private set; }
        public double Stamina { get; private set; }
        public double MaxStamina { get; private set; }
        public double Shields { get; private set; }
        public double MaxShields { get; private set; }
        public double ShieldRegen { get; private set; }
        public double Attack { get; private set; }
        public double Defence { get; private set; }
        public string Name { get; private set; }
        public double Shred { get; private set; }
        public Weapon? EquippedWeapon { get; private set; }
        public int Size { get { return 1; } }
        public int TravelRange { get { /* if (Encumbrance >= 1.0) return 0; */ return (int)Math.Floor(Stamina / MovementCost); } }
        public double AttackRange { get { if (EquippedWeapon == null) return 1.0; return EquippedWeapon.Range; } }
        public double Facing { get; private set; }
        public Point Location { get { return new Point(X, Y); } }
        private readonly List<Effect> _Effects = new List<Effect>();
        public IEnumerable<Effect> Effects { get { return _Effects.AsReadOnly(); } }
        private bool[,] SightMap;
        public Color PrimaryColor { get; private set; }
        public bool IsInjured { get { return Health < MaxHealth; } }
        public bool HasMoved { get; private set; } = false;
        public bool CanAttack {
            get {
                if (Stamina < AttackCost) return false;
                if (GoTo != Point.Empty) return false;
                if (HasMoved && EquippedWeapon?.Type?.Stable == true) return false;
                if (EquippedWeapon != null && EquippedWeapon.Recharge > 0) return false;
                return true;
            }
        }
        public SoldierType SoldierClass { get; private set; } = SoldierType.None;

        // Statistics
        private int KillCount;
        private Creature? ToughestKill;
        private double DamageThisTurn;
        private double MaxDamageOneTurn;

        // Utilities
        public bool CanSee(int x, int y) { if (x < 0 || y < 0 || x >= SightMap.GetLength(0) || y >= SightMap.GetLength(1)) return false; return SightMap[x, y]; }
        public bool CanSee(IEntity? en) {
            if (en == null) return false;
            for (int yy = en.Y; yy < en.Y + en.Size; yy++) {
                for (int xx = en.X; xx < en.X + en.Size; xx++) {
                    if (SightMap[xx, yy]) return true;
                }
            }
            return false;
        }
        public bool CouldSeeEntityAtLocation(IEntity en, Point p) {
            for (int yy = p.Y; yy < p.Y + en.Size; yy++) {
                for (int xx = p.X; xx < p.X + en.Size; xx++) {
                    if (SightMap[xx, yy]) return true;
                }
            }
            return false;
        }
        public void UpdateVisibility(MissionLevel m) {
            SightMap = m.CalculateVisibilityFromEntity(this);
        }
        public void SetLocation(Point p) {
            //double ang = Math.Atan2(p.Y - Y, p.X - X) * 180.0 / Math.PI;
            //Facing = Utils.AngleToDirection(ang);
            X = p.X;
            Y = p.Y;
        }
        public void SetFacing(Utils.Direction d) { Facing = Utils.DirectionToAngle(d); }
        public void SetFacing(double d) { Facing = d; }
        public void Display(ShaderProgram prog, bool bLabel, bool bStatBars, bool bShowEffects, float fViewHeight, float aspect, Matrix4 viewM) {
            if (iTextureID > -1 && (bShieldsInTexture != (Shields > 0.0))) { GL.DeleteTexture(iTextureID); iTextureID = -1; }
            if (iTextureID == -1) {
                iTextureID = Textures.GenerateSoldierTexture(this);
                bShieldsInTexture = (Shields > 0.0);
            }
            GL.BindTexture(TextureTarget.Texture2D, iTextureID);
            GL.Enable(EnableCap.Blend);
            GL.Disable(EnableCap.DepthTest);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

            prog.SetUniform("textureEnabled", true);
            prog.SetUniform("texPos", 0f, 0f);
            prog.SetUniform("texScale", 1f, 1f);
            Matrix4 pTranslateM = Matrix4.CreateTranslation(X + 0.5f, Y + 0.5f, Const.EntityLayer);
            Matrix4 pScaleM = Matrix4.CreateScale((float)Race.Scale);
            Matrix4 pRotateM = Matrix4.CreateRotationZ((float)((Facing + 180) * Math.PI / 180));
            prog.SetUniform("model", pRotateM * pScaleM * pTranslateM);
            prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 1f));
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.TexturedCentred.BindAndDraw();
            prog.SetUniform("textureEnabled", false);

            if (bLabel) {
                TextRenderOptions tro = new TextRenderOptions() {
                    Alignment = Alignment.BottomMiddle,
                    Aspect = 1f,
                    TextColour = Color.White,
                    XPos = X + 0.5f,
                    YPos = Y - 0f,
                    ZPos = 0.02f,
                    Scale = 0.35f,
                    FlipY = true,
                    Projection = Matrix4.CreatePerspectiveFieldOfView(Const.MapViewportAngle, aspect, 0.05f, 5000.0f),
                    View = viewM
                };
                TextRenderer.DrawWithOptions(Name, tro);
            }
            if (bStatBars) {
                GraphicsFunctions.DisplayBicolourFractBar(prog, X, Y - 0.1f, 1.0f, 0.09f, (float)(Health / MaxHealth), new Vector4(0.3f, 1f, 0.3f, 1f), new Vector4(1f, 0f, 0f, 1f));
                GraphicsFunctions.DisplayBicolourFractBar(prog, X, Y - 0.25f, 1.0f, 0.09f, (float)(Stamina / MaxStamina), new Vector4(1f, 1f, 1f, 1f), new Vector4(0.6f, 0.6f, 0.6f, 1f));
                if (MaxShields > 0) GraphicsFunctions.DisplayBicolourFractBar(prog, X, Y - 0.4f, 1.0f, 0.09f, (float)(Shields / MaxShields), new Vector4(0.2f, 0.5f, 1f, 1f), new Vector4(0.2f, 0.2f, 0.2f, 1f));
            }

            if (bShowEffects && _Effects.Any()) {
                int nEffects = _Effects.Count;
                if (nEffects > 4) nEffects = 4;
                pScaleM = Matrix4.CreateScale(0.08f);
                Matrix4 pbScaleM = Matrix4.CreateScale(0.1f);
                pRotateM = Matrix4.CreateRotationZ((float)Math.PI / 4f);
                for (int i = 0; i < nEffects; i++) {
                    pTranslateM = Matrix4.CreateTranslation(X + 0.94f, Y + (i * 0.2f) - 0.01f, Const.EntityLayer);
                    prog.SetUniform("model", pRotateM * pbScaleM * pTranslateM);
                    prog.SetUniform("flatColour", new Vector4(0.5f, 0.2f, 0.2f, 0.5f));
                    GL.UseProgram(prog.ShaderProgramHandle);
                    Square.Flat.BindAndDraw();
                    pTranslateM = Matrix4.CreateTranslation(X + 0.95f, Y + (i * 0.2f), Const.EntityLayer);
                    prog.SetUniform("model", pRotateM * pScaleM * pTranslateM);
                    prog.SetUniform("flatColour", new Vector4(1f, 0f, 0f, 1f));
                    GL.UseProgram(prog.ShaderProgramHandle);
                    Square.Flat.BindAndDraw();
                }
                if (_Effects.Count > 4) {
                    pTranslateM = Matrix4.CreateTranslation(X + 0.91f, Y + 0.8f, Const.EntityLayer);
                    prog.SetUniform("model", pScaleM * pTranslateM);
                    prog.SetUniform("flatColour", new Vector4(1f, 0f, 0f, 1f));
                    GL.UseProgram(prog.ShaderProgramHandle);
                    Cross.Flat.BindAndDraw();
                }
            }
        }
        public void ResetForBattle() {
            Health = MaxHealth;
            Stamina = MaxStamina;
            Shields = MaxShields;
            _Effects.Clear();
            if (iTextureID != -1) {
                GL.DeleteTexture(iTextureID);
                iTextureID = -1;
            }
            Facing = 0.0;
            HasMoved = false;
            EquippedWeapon?.Reset();
            Shred = 0d;
            DamageThisTurn = 0d;
        }
        public bool CanOpenDoors { get { return true; } }
        public double RangeTo(IEntity en) {
            int dx = (en.X > X) ? en.X - X : X - (en.X + en.Size - 1);
            if (dx < 0) dx = 0;
            int dy = (en.Y > Y) ? en.Y - Y : Y - (en.Y + en.Size - 1);
            if (dy < 0) dy = 0;
            return Math.Sqrt((dx * dx) + (dy * dy));
        }
        public double RangeTo(int tx, int ty) {
            int dx = (tx > X) ? tx - X : X - tx;
            if (dx < 0) dx = 0;
            int dy = (ty > Y) ? ty - Y : Y - ty;
            if (dy < 0) dy = 0;
            return Math.Sqrt((dx * dx) + (dy * dy));
        }
        public double RangeTo(Point pt) {
            return RangeTo(pt.X, pt.Y);
        }
        public double GetDamageReductionByDamageType(WeaponType.DamageType type) {
            double red = 100.0; // TODO CHECK
            foreach (Armour ar in EquippedArmour) {
                red -= ar.GetDamageReductionByDamageType(type);
            }
            if (red < 0.0) red = 0.0; // Clamp this for Soldiers (i.e. no reducing the damage so much it flips to healing)
            return Utils.ArmourReduction(BaseArmour) * red / 100.0;
        }
        public double InflictDamage(Dictionary<WeaponType.DamageType, double> AllDam, ItemEffect.ApplyItemEffect applyEffect, VisualEffect.EffectFactory? fact, IEntity? source) {
            return InflictDamage_Internal(AllDam, applyEffect, true);
        }
        public double CalculateDamage(Dictionary<WeaponType.DamageType, double> AllDam) {
            return InflictDamage_Internal(AllDam, null, false);
        }
        private double InflictDamage_Internal(Dictionary<WeaponType.DamageType, double> AllDam, ItemEffect.ApplyItemEffect? applyEffect, bool applyDamage) {
            if (!AllDam.Any() || Health <= 0.0) return 0.0;

            // Take a copy as we're modifying it
            Dictionary<WeaponType.DamageType, double> damInternal = new Dictionary<WeaponType.DamageType, double>(AllDam);

            // Shields?
            if (Shields > 0.0) {
                double PhysDam = 0.0;
                if (damInternal.ContainsKey(WeaponType.DamageType.Physical)) PhysDam = damInternal[WeaponType.DamageType.Physical];
                if (PhysDam > 0.0) {
                    if (Shields > PhysDam) {
                        if (applyDamage) Shields -= PhysDam;
                        damInternal.Remove(WeaponType.DamageType.Physical);
                    }
                    else {
                        damInternal[WeaponType.DamageType.Physical] -= Shields;
                        if (applyDamage) Shields = 0.0;
                    }
                }
            }

            // Loop through all damage types and calculate all their combined effects
            double TotalDam = 0.0;
            foreach (WeaponType.DamageType type in damInternal.Keys) {
                double dam = damInternal[type];

                // Armour reduces damage but doesn't reduce healing
                if (dam > 0.0) TotalDam += dam * GetDamageReductionByDamageType(type); // Actual damage
                else TotalDam += dam; // Negative damage = healing
            }

            // Sometimes resistance can turn damage into healing. Make sure we handle that properly.
            if (Health - TotalDam > MaxHealth) TotalDam = -(MaxHealth - Health);

            if (!applyDamage) return TotalDam;

            // Do the damage / healing
            Health -= TotalDam;

            // Is the soldier dead?
            if (Health <= 0.0) KillEntity(applyEffect!, null);
            return TotalDam;
        }
        public Stash GenerateStash() {
            Stash st = new Stash(Location);

            // Add corpse
            Corpse cp = new Corpse(this);
            st.Add(cp);

            // Generate dropped items
            Dictionary<IItem, int> inv = new Dictionary<IItem, int>(InventoryGrouped);
            foreach ((IItem it, int count) in inv) {
                st.Add(it, count);
            }
            if (EquippedWeapon is not null) {
                st.Add(EquippedWeapon);
                EquippedWeapon = null;
            }
            foreach (Armour ar in EquippedArmour) {
                st.Add(ar);
            }
            _equippedArmour.Clear();
            for (int i = 0; i < UtilitySlotCount; i++) {
                if (_utilitySlots[i] is Equipment util) st.Add(util);
                _utilitySlots[i] = null;
                _utilityLoadout[i] = null;
            }
            Inventory.Clear();
            return st;
        }
        public void KillEntity(ItemEffect.ApplyItemEffect applyEffect, VisualEffect.EffectFactory? fact) {
            Health = 0.0;
            IsActive = false;
            CurrentLevel.KillSoldier(this);
        }
        public Dictionary<WeaponType.DamageType, double> GenerateDamage() {
            Dictionary<WeaponType.DamageType, double> AllDam = new Dictionary<WeaponType.DamageType, double>();
            double hmod = Attack * Const.SoldierAttackDamageScale; // Increasing damage bonus per attack point (includes weapon skill etc.)
            if (EquippedWeapon == null) {
                double dam = (rnd.NextDouble() + 0.5) * hmod;  // Unarmed melee does rubbish damage, in general
                AllDam.Add(WeaponType.DamageType.Physical, dam);
            }
            else {
                foreach ((WeaponType.DamageType type, double bdam) in EquippedWeapon.GenerateDamage(rnd)) {
                    if (AllDam.ContainsKey(type)) AllDam[type] += bdam * hmod;
                    else AllDam.Add(type, bdam * hmod);
                }
            }

            return AllDam;
        }
        public void ApplyEffectToEntity(IEntity? src, ItemEffect ie, VisualEffect.EffectFactory fact, ItemEffect.ApplyItemEffect applyEffect) {
            if (Health <= 0.0) return;
            Dictionary<WeaponType.DamageType, double> AllDam = new Dictionary<WeaponType.DamageType, double>();
            foreach (Effect eff in ie.Effects) {
                if (eff.Duration == 0) {
                    // Do the action now, whatever it is
                    double dmod = 1.0;
                    if (ie.AssociatedSkill != UtilitySkill.Unspent && src is Soldier soldier) {
                        int sk = soldier.GetUtilityLevel(ie.AssociatedSkill);
                        if (sk == 0 && ie.SkillRequired) throw new Exception("Attempting to perform unskilled application of effect");
                        else dmod += sk * 0.2; // 20% per level boost
                    }
                    if (AllDam.ContainsKey(eff.DamageType)) AllDam[eff.DamageType] += eff.Damage * dmod;
                    else AllDam.Add(eff.DamageType, eff.Damage * dmod);
                }
                else {
                    // Make a copy of the effect and apply it
                    _Effects.Add(new Effect(eff, src is Soldier s ? s : null));
                }
            }
            float TotalDam = (float)InflictDamage(AllDam, applyEffect, null, src);
            if (TotalDam > 0.0) fact(VisualEffect.EffectType.Damage, X + (Size / 2f), Y + (Size / 2f), new Dictionary<string, object>() { { "Value", TotalDam } });
            else if (TotalDam < 0.0) fact(VisualEffect.EffectType.Healing, X + (Size / 2f), Y + (Size / 2f), new Dictionary<string, object>() { { "Value", -TotalDam } });
            if (TotalDam > 0d && src is Soldier sDam) sDam.RegisterDamage(TotalDam); // Yep, we count self-damage
            if (ie.CurePoison) {
                _Effects.RemoveAll(e => e.DamageType == WeaponType.DamageType.Poison);
            }
            if (ie.Shred > 0d) ShredArmour(ie.Shred);
            CalculateMaxStats();
        }
        public void ShredArmour(double shred) {
            Shred += shred;
        }

        // Inventory
        private readonly List<IItem> Inventory = new List<IItem>();
        public ReadOnlyDictionary<IItem, int> InventoryGrouped {
            get {
                return new ReadOnlyDictionary<IItem, int>(Inventory.GroupBy(x => x).ToDictionary(x => x.Key, x => x.Count()));
            }
        }
        private readonly Dictionary<IItem, int> _loadout = new();
        public ReadOnlyDictionary<IItem, int> Loadout {
            get {
                return _loadout.AsReadOnly();
            }
        }
        private readonly List<Armour> _equippedArmour = [];
        public IReadOnlyList<Armour> EquippedArmour => _equippedArmour;
        public const int UtilitySlotCount = 4;
        private readonly Equipment?[] _utilitySlots = new Equipment?[UtilitySlotCount];
        private readonly IItem?[] _utilityLoadout = new IItem?[UtilitySlotCount];
        public IReadOnlyList<Equipment?> UtilitySlots => _utilitySlots;
        public IReadOnlyList<IItem?> UtilityLoadout => _utilityLoadout;
        public int MaxUtilitySlots => Math.Min(UtilitySlotCount, 1 + (Level - 1) / 4);

        // Base stats
        public GenderType Gender { get; private set; }
        public Race Race { get; private set; }
        public int BaseStrength { get; private set; }
        public int BaseAgility { get; private set; }
        public int BaseInsight { get; private set; }
        public int BaseToughness { get; private set; }
        public int BaseEndurance { get; private set; }
        public int Experience { get; private set; }

        // Calculated stats
        public int Strength { get { return Math.Max(0, BaseStrength + StatBonuses(StatType.Strength)); } }
        public int Agility { get { return Math.Max(0, BaseAgility + StatBonuses(StatType.Agility) - EncumbranceAgilityPenalty); } }
        public int Insight { get { return Math.Max(0, BaseInsight + StatBonuses(StatType.Insight)); } }
        public int Toughness { get { return Math.Max(0, BaseToughness + StatBonuses(StatType.Toughness)); } }
        public int Endurance { get { return Math.Max(0, BaseEndurance + StatBonuses(StatType.Endurance)); } }
        public int BaseAttack { get { return (MeleeAttacker ? Strength : Insight) + Level + 2; } }
        public int BaseDefence { get { return Agility + Level + 2; } }
        public int BaseHealth { get { return (Toughness * 3) + (Level * 2) - 8; } }
        public int BaseStamina { get { return Endurance + Level + 10; } }
        public double StaminaRegen { get { return MaxStamina - Level; } }
        public double MaximumCarry { get { return (Math.Pow(Strength, Const.MaxCarryExponent) * Const.MaxCarryScale) + Const.MaxCarryBase; } }
        public double Encumbrance {
            get {
                double m = CalculateInventoryMass();
                if (m * 2.0 <= MaximumCarry) return 0.0;
                return Math.Min(1.0, (m - (MaximumCarry / 2.0)) * 2.0 / MaximumCarry);
            }
        }
        public int EncumbranceAgilityPenalty {
            get {
                double m = CalculateInventoryMass();
                return (int)Math.Floor((6d * m / MaximumCarry));
            }
        }
        public int MassTeleportRangePenalty {
            get {
                double m = CalculateInventoryMass();
                return (int)Math.Floor(m / 10d);
            }
        }
        public double SneakAttackMultiplier => 1.1d + ((double)GetSoldierSkillWithWeaponClass(WeaponType.WeaponClass.Melee) / 10d);
        public bool MeleeAttacker { get { return (EquippedWeapon is null || EquippedWeapon.Type.IsMeleeWeapon); } }
        public double MovementCost { get { return Const.MovementCost * (1.0 + Encumbrance) / SpeedModifier(); } }
        public double SearchCost { get { return Const.SearchCost; } }
        public double AttackCost { get { if (EquippedWeapon == null) return Const.MeleeCost; return EquippedWeapon.StaminaCost; } }
        private MissionLevel CurrentLevel { get { return PlayerTeam?.CurrentMission?.GetOrCreateCurrentLevel() ?? throw new Exception("CurrentLevel doesn't exist"); } }
        public double SearchRadius { get { return Const.BaseSearchRadius + GetUtilityLevel(UtilitySkill.Perception) * Const.PerceptionSearchRadiusBoost; } }
        public double PassiveSearchRadius { get { return Const.PassiveSearchRadius + GetUtilityLevel(UtilitySkill.Perception) * Const.PerceptionSearchRadiusBoost; } }
        public double BaseSearchChance { get { return Const.BaseSearchChance + GetUtilityLevel(UtilitySkill.Perception) * Const.ActiveSearchBoostPerSkill + Insight; } }
        public double PassiveSearchChance { get { return Const.PassiveSearchChance + GetUtilityLevel(UtilitySkill.Perception) * Const.PassiveSearchBoostPerSkill + Insight; } }
        private void CalculateMaxStats() {
            MaxHealth = BaseHealth + StatBonuses(StatType.Health);
            if (Health > MaxHealth) Health = MaxHealth;
            MaxStamina = BaseStamina + StatBonuses(StatType.Stamina);
            if (Stamina > MaxStamina) Stamina = MaxStamina;
            MaxShields = ShieldsFromItems();
            if (Shields > MaxShields) Shields = MaxShields;
            ShieldRegen = RegenFromItems();
            Attack = BaseAttack + StatBonuses(StatType.Attack) + GetSoldierSkillWithWeapon(EquippedWeapon?.Type);
            Defence = BaseDefence + StatBonuses(StatType.Defence);
        }
        public int TrainingCost { get; private set; }

        // Skills & experience
        private readonly Dictionary<WeaponType.WeaponClass, int> WeaponExperience = new Dictionary<WeaponType.WeaponClass, int>();
        private readonly Dictionary<UtilitySkill, int> UtilitySkills = new Dictionary<UtilitySkill, int>();
        public IReadOnlyList<WeaponType.WeaponClass> SkilledWeaponClasses {
            get {
                return WeaponExperience.Keys.Where(x => Utils.ExperienceToSkillLevel(WeaponExperience[x]) > 0).ToList();
            }
        }
        public void AddUtilitySkill(UtilitySkill sk, int lvls = 1) {
            if (lvls > 0) {
                if (UtilitySkills.ContainsKey(sk)) UtilitySkills[sk] += lvls;
                else UtilitySkills.Add(sk, lvls);
            }
            else {
                if (!UtilitySkills.ContainsKey(sk)) return; // Error
                if (UtilitySkills[sk] + lvls < 0) return; // Error
                UtilitySkills[sk] += lvls;
                if (UtilitySkills[sk] == 0) UtilitySkills.Remove(sk);
            }
            CalculateMaxStats();
        }
        public int GetSoldierSkillWithWeaponClass(WeaponType.WeaponClass wp) {
            if (!WeaponExperience.ContainsKey(wp)) return 0;
            int lvl = Utils.ExperienceToSkillLevel(WeaponExperience[wp]);
            if (lvl > Level) return Level;
            else return lvl;
        }
        public int GetSoldierSkillWithWeapon(WeaponType? wp) {
            if (wp is null) return 0;
            if (!WeaponExperience.ContainsKey(wp.WClass)) return 0;
            int lvl = Utils.ExperienceToSkillLevel(WeaponExperience[wp.WClass]);
            if (lvl > Level) return Level;
            else return lvl;
        }
        public void AddWeaponExperience(Weapon wp, int exp, ShowMessageDelegate showMessage) {
            int maxExp = Utils.SkillLevelToExperience(Level);
            int oldlvl = 0;
            if (WeaponExperience.TryGetValue(wp.Type.WClass, out int wpexp)) {
                oldlvl = Utils.ExperienceToSkillLevel(wpexp);
                WeaponExperience[wp.Type.WClass] += exp;
            }
            else WeaponExperience.Add(wp.Type.WClass, exp);
            if (WeaponExperience[wp.Type.WClass] > maxExp) WeaponExperience[wp.Type.WClass] = maxExp; // Clamp at maximum for this level
            int newlvl = Utils.ExperienceToSkillLevel(WeaponExperience[wp.Type.WClass]);
            if (newlvl > oldlvl) {
                showMessage($"Soldier {Name} has gained level {newlvl} proficiency in {wp.Type.WClass}", null);
            }
        }
        public int GetUtilityLevel(UtilitySkill sk) {
            int val = GetRawUtilityLevel(sk);
            if (EquippedWeapon != null) val += EquippedWeapon.GetUtilitySkill(sk);
            foreach (Armour ar in EquippedArmour) {
                val += ar.GetUtilitySkill(sk);
            }
            return val;
        }
        public int GetRawUtilityLevel(UtilitySkill sk) {
            if (!UtilitySkills.ContainsKey(sk)) return 0;
            return UtilitySkills[sk];
        }
        public bool HasAllUtilitySkills() {
            int nsk = UtilitySkills.Keys.Count;
            if (nsk == Enum.GetValues(typeof(UtilitySkill)).Length) return true;
            if (nsk == Enum.GetValues(typeof(UtilitySkill)).Length - 1 && !UtilitySkills.ContainsKey(UtilitySkill.Unspent)) return true;
            return false;
        }
        public List<UtilitySkill> UnknownUtilitySkills() {
            List<UtilitySkill> lSkills = new List<UtilitySkill>();
            Array values = Enum.GetValues(typeof(UtilitySkill));
            foreach (UtilitySkill sk in values) {
                if (!UtilitySkills.ContainsKey(sk) && sk != UtilitySkill.Unspent) lSkills.Add(sk);
            }
            return lSkills;
        }
        public void AddExperience(int exp) {
            Experience += exp * Const.DEBUG_EXPERIENCE_MOD;
        }
        public void CheckForLevelUp(ShowMessageDelegate showMessage) {
            if (Experience >= ExperienceRequiredToReachNextLevel()) {
                // Get all currently unresearchable techs
                HashSet<IResearchable> oldUnresearchable = PlayerTeam!.UnresearchableItems.ToHashSet();

                int previousUtilitySlots = MaxUtilitySlots;
                Level++;
                PointsToSpend++;
                AddUtilitySkill(UtilitySkill.Unspent);
                string msg = $"Congratulations! Soldier {Name} has reached level {Level}";
                if (MaxUtilitySlots > previousUtilitySlots) {
                    msg += $"\n{Name} has unlocked a new utility slot and can now equip {MaxUtilitySlots} items.";
                }
                showMessage(msg, null);

                // See if we can now research any of the previously unresearchable techs. If so then announce it.
                IEnumerable<IResearchable> newResearchable = oldUnresearchable.Except(PlayerTeam!.UnresearchableItems);

                if (newResearchable.Any()) {
                    string researchMsg = $"Human scientists have made technological advances.\n";
                    if (newResearchable.OfType<BaseItemType>().Any()) {
                        researchMsg += $"The following new research is now available:\n{String.Join("\n", newResearchable.OfType<BaseItemType>().Select(it => it.Name))}\n";
                    }
                    if (newResearchable.OfType<MaterialType>().Any()) {
                        researchMsg += $"The following new materials have been discovered:\n{String.Join("\n", newResearchable.OfType<MaterialType>().Select(it => it.Name))}";
                    }
                    showMessage(researchMsg, null);
                }
            }
        }
        public void UpgradeStat() {
            ChooseStat cs = new ChooseStat(this);
            cs.ShowDialog(new Form { TopMost = true });
            CalculateMaxStats();
        }
        public static int ExperienceRequiredToReachLevel(int lev) {
            if (lev < 2) return 0;
            int crude = (int)(Const.SoldierLevelExperience * ((Math.Pow(Const.SoldierLevelExponent, lev - 2) * Const.SoldierLevelScale) - (Const.SoldierLevelScale - 1.0)));
            int len = (int)Math.Ceiling(Math.Log10(crude));
            int squashValue = (int)Math.Pow(10, len - 3);
            if (squashValue < 1) squashValue = 1;
            int squashed = crude / squashValue;
            int rounded = squashed * squashValue;
            return rounded;
        }
        public int ExperienceRequiredToReachNextLevel() {
            return ExperienceRequiredToReachLevel(Level + 1);
        }
        public void GenerateRandomUtilitySkills() {
            UtilitySkills.Clear();
            int nsk = Level + 1;
            if (EquippedWeapon != null) {
                if (EquippedWeapon.Type.IsMeleeWeapon) {
                    AddUtilitySkill(UtilitySkill.Bladesmith);
                    nsk -= 1;
                }
                else {
                    AddUtilitySkill(UtilitySkill.Gunsmith);
                    nsk--;

                }
            }
            Array values = Enum.GetValues(typeof(UtilitySkill));
            while (nsk > 0) {
                object randomSkill = values.GetValue(rnd.Next(values.Length)) ?? throw new Exception("Could not identify random utility skill");
                UtilitySkill sk = (UtilitySkill)randomSkill;
                if (sk == UtilitySkill.Unspent) continue;
                else if (UtilitySkills.ContainsKey(sk) && UtilitySkills[sk] >= Level) continue;
                else {
                    nsk--;
                    AddUtilitySkill(sk);
                    if (nsk > 0 && rnd.Next(3) > 0) {
                        nsk--;
                        AddUtilitySkill(sk);
                    }
                }
            }
        }
        private void GenerateSuitableWeaponSkills() {
            WeaponExperience.Clear();
            int val = Utils.SkillLevelToExperience(Level);
            val = rnd.Next(val / 2) + (val * 2 / 3);
            if (EquippedWeapon != null) WeaponExperience.Add(EquippedWeapon.Type.WClass, val);
        }
        public void IncreaseStat(StatType tp, int val = 1) {
            if (PointsToSpend == 0) return;
            switch (tp) {
                case StatType.Strength: BaseStrength += val; break;
                case StatType.Agility: BaseAgility += val; break;
                case StatType.Insight: BaseInsight += val; break;
                case StatType.Toughness: BaseToughness += val; break;
                case StatType.Endurance: BaseEndurance += val; break;
                default: throw new NotImplementedException("Attempting to increase non-primary stat : " + tp.ToString());
            }
            PointsToSpend -= val;
            CalculateMaxStats();
        }
        public void RegisterKill(Creature cr, ShowMessageDelegate showMessage) {
            KillCount++;
            if (ToughestKill is null || cr.Experience > ToughestKill.Experience) {
                ToughestKill = cr;
                showMessage($"{Name} has registered a new toughest kill : {cr.Name} [{cr.Level}]", null);
            }
        }
        public void RegisterDamage(double dmg) {
            DamageThisTurn += dmg;
        }

        // Display stuff
        private bool bShieldsInTexture = false;

        // CTORs
        public Soldier(string strName, Race rc, int Str, int Agi, int Int, int Tou, int End, GenderType G, int ilvl, int randseed, SoldierType soldierClass = SoldierType.None) {
            Name = strName;
            Race = rc;
            BaseStrength = Str;
            BaseAgility = Agi;
            BaseInsight = Int;
            BaseToughness = Tou;
            BaseEndurance = End;
            Gender = G;
            Level = ilvl;
            IsActive = true;
            Experience = 0;
            PointsToSpend = 0;
            GoTo = Point.Empty;
            OnMission = false;
            UtilitySkills.Add(UtilitySkill.Unspent, ilvl + 1);
            CalculateMaxStats();
            rnd = new Random(randseed);
            PrimaryColor = Color.Blue;
            Shred = 0d;
            TrainingCost = 100;
            SoldierClass = soldierClass;
        }
        public Soldier(XmlNode xml, Team? pt) {
            PlayerTeam = pt;
            iTextureID = -1;
            Name = xml.GetAttributeText("Name");
            rnd = new Random(Name.GetHashCode());
            XmlNode? xac = xml.SelectSingleNode("Inactive");
            if (xac is null) {
                IsActive = true;
                if (pt is not null) aoLocation = pt.CurrentPosition;
            }
            else {
                IsActive = false;
                string location = xac.Attributes!["Loc"]?.Value ?? throw new Exception($"Could not ID location of soldier {Name} = (null)");
                if (pt is not null) aoLocation = pt.CurrentPosition.GetSystem().Sector.ParentMap.GetAOFromLocationString(location);
                if (aoLocation is null) throw new Exception($"Could not ID location of soldier {Name} = {location}");
            }
            OnMission = (xml.SelectSingleNode("OnMission") != null);

            XmlNode? xmll = xml.SelectSingleNode("Location");
            if (xmll is not null) {
                X = xmll.GetAttributeInt("X");
                Y = xmll.GetAttributeInt("Y");
            }
            else X = Y = 0;
            Level = xml.SelectNodeInt("Level");
            PointsToSpend = xml.SelectNodeInt("PointsToSpend", 0);
            TrainingCost = xml.SelectNodeInt("TrainingCost", 100);
            Gender = xml.SelectNodeEnum<GenderType>("Gender");
            string raceName = xml.SelectSingleNode("Race")?.InnerText ?? "";
            Race = StaticData.GetRaceByName(raceName) ?? throw new Exception($"Unrecognised Race in Soldier data : {raceName}");
            if (Race == null) throw new Exception("Could not ID Soldier " + Name + " Race : " + xml.SelectNodeText("Race"));
            string[] stats = xml.SelectNodeText("Stats").Split(',');
            if (stats.Length != 5) throw new Exception($"Could not understand stats string for Soldier {Name}");
            BaseStrength = int.Parse(stats[0]);
            BaseAgility = int.Parse(stats[1]);
            BaseInsight = int.Parse(stats[2]);
            BaseToughness = int.Parse(stats[3]);
            BaseEndurance = int.Parse(stats[4]);
            Experience = xml.SelectNodeInt("XP");
            Health = xml.SelectNodeDouble("Health", MaxHealth);
            Stamina = xml.SelectNodeDouble("Stamina", MaxStamina);
            Shields = xml.SelectNodeDouble("Shields", MaxShields);
            Shred = xml.SelectNodeDouble("Shred", 0d);
            SoldierClass = xml.SelectNodeEnum<SoldierType>("Class", SoldierType.None);

            // Facing - backwards compatibility in case it's an angle or an enum
            if (xml.SelectSingleNode("Facing") != null) {
                if (double.TryParse(xml.SelectNodeText("Facing"), out double fac)) {
                    Facing = fac;
                }
                else {
                    SetFacing(Enum.Parse<Utils.Direction>(xml.SelectNodeText("Facing")));
                }
            }
            else Facing = 90.0;

            if (xml.SelectSingleNode("Colour") != null) {
                PrimaryColor = ColorTranslator.FromHtml(xml.SelectNodeText("Colour"));
            }
            else PrimaryColor = Color.Blue;

            HasMoved = (xml.SelectSingleNode("Moved") != null);

            XmlNode? xg = xml.SelectSingleNode("GoTo");
            if (xg is not null) {
                int gx = xg.GetAttributeInt("X");
                int gy = xg.GetAttributeInt("Y");
                GoTo = new Point(gx, gy);
            }
            else GoTo = Point.Empty;

            XmlNode? xmli = xml.SelectSingleNode("Inventory");
            Inventory.Clear();
            if (xmli is not null) {
                foreach (XmlNode xi in xmli.ChildNodes) {
                    int count = xi.GetAttributeInt("Count");
                    IItem? eq = Utils.LoadItem(xi.FirstChild);
                    if (eq is not null) {
                        for (int i = 0; i < count; i++) {
                            Inventory.Add(eq.Clone());
                        }
                    }
                }
            }

            XmlNode? xmlld = xml.SelectSingleNode("Loadout");
            _loadout.Clear();
            if (xmlld is not null) {
                foreach (XmlNode xi in xmlld.ChildNodes) {
                    int count = xi.GetAttributeInt("Count");
                    IItem? eq = Utils.LoadItem(xi.FirstChild);
                    if (eq is not null) {
                        _loadout.Add(eq, count);
                    }
                }
            }

            XmlNode? xmlar = xml.SelectSingleNode("EquippedArmour");
            _equippedArmour.Clear();
            if (xmlar is not null) {
                foreach (XmlNode xar in xmlar.ChildNodes) {
                    Armour ar = new Armour(xar);
                    _equippedArmour.Add(ar);
                }
            }

            XmlNode? xmlwp = xml.SelectSingleNode("EquippedWeapon");
            EquippedWeapon = null;
            if (xmlwp?.FirstChild is not null) {
                EquippedWeapon = new Weapon(xmlwp.FirstChild);
            }

            XmlNode? wex = xml.SelectSingleNode("WeaponExperience");
            WeaponExperience.Clear();
            if (wex is not null) {
                foreach (XmlNode xw in wex.SelectNodesToList("Exp")) {
                    int exp = int.Parse(xw.InnerText);
                    // Previously we stored this per weapon. Now we do it per WeaponClass, so for reverse compatibility, we attempt to fallback to weapontype.
                    if (Enum.TryParse<WeaponType.WeaponClass>(xw.GetAttributeText("Type"), out var wc)) {
                        if (WeaponExperience.ContainsKey(wc)) WeaponExperience[wc] += exp;
                        else WeaponExperience.Add(wc, exp);
                    }
                    else {
                        WeaponType? tp = StaticData.GetWeaponTypeByName(xw.GetAttributeText("Type")) ?? throw new Exception("Could not ID WeaponType : " + xw.GetAttributeText("Type"));
                        if (WeaponExperience.ContainsKey(tp.WClass)) WeaponExperience[tp.WClass] += exp;
                        else WeaponExperience.Add(tp.WClass, exp);
                    }
                }
            }

            XmlNode? wut = xml.SelectSingleNode("UtilityExperience");
            UtilitySkills.Clear();
            int totsk = 0;
            if (wut is not null) {
                foreach (XmlNode xu in wut.SelectNodesToList("Exp")) {
                    string skillName = xu.GetAttributeText("Skill");
                    if (string.Equals(skillName, "Avoidance")) continue; // Backwards compatibility - this skill was removed
                    if (Enum.TryParse(typeof(UtilitySkill), skillName, out object? osk) && osk is UtilitySkill sk) {
                        int lvl = int.Parse(xu.InnerText);
                        totsk += lvl;
                        UtilitySkills.Add(sk, lvl);
                    }
                    else {
                        throw new Exception($"Could not ID UtilitySkill : {skillName}");
                    }
                }
            }
            if (totsk < Level + 1) {
                AddUtilitySkill(UtilitySkill.Unspent, Level + 1 - totsk); // Make sure we're tracking unspent points
            }

            LoadUtilitySlotsFromXml(xml);

            XmlNode? xmlef = xml.SelectSingleNode("Effects");
            _Effects.Clear();
            if (xmlef is not null) {
                foreach (XmlNode xef in xmlef.ChildNodes) {
                    Effect e = new Effect(xef);
                    _Effects.Add(e);
                }
            }

            // Statistics
            KillCount = xml.SelectNodeInt("KillCount", 0);
            XmlNode? xc = xml.SelectSingleNode("ToughestKill");
            ToughestKill = (xc?.FirstChild is null) ? null : new Creature(xc.FirstChild, null);
            DamageThisTurn = xml.SelectNodeDouble("DamageThisTurn", 0d);
            MaxDamageOneTurn = xml.SelectNodeDouble("MaxDamageOneTurn", 0d);

            CalculateMaxStats();
        }
        public static Soldier GenerateRandomMercenary(Colony cl, Random rand) {
            int iLevel = cl.Location.GetRandomMissionDifficulty(rand);
            Soldier? s = null;
            do {
                int[] Stats = new int[5];
                int Bonus = iLevel + Math.Max(rand.Next(9) - 3, 0); // Some mercs are just better than others
                Stats[0] = cl.Owner.Strength;
                Stats[1] = cl.Owner.Agility;
                Stats[2] = cl.Owner.Insight;
                Stats[3] = cl.Owner.Toughness;
                Stats[4] = cl.Owner.Endurance;
                for (int n = 0; n < 20; n++) Stats[rand.Next(5)]--;
                for (int n = 0; n < 20 + Bonus; n++) Stats[rand.Next(5)]++;
                for (int n = 0; n < 5; n++) {
                    if (Stats[n] < 5) Stats[n] = 5;
                }
                SoldierType soldierClass = Utils.GetClassFromStats(Stats, rand);
                Race mercRace = cl.Location.GetRandomRace(rand);
                GenderType gt = mercRace.GenerateRandomGender(rand);
                string strName = mercRace.GenerateRandomName(rand, gt);

                s = new Soldier(strName, mercRace, Stats[0], Stats[1], Stats[2], Stats[3], Stats[4], gt, iLevel, rand.Next(), soldierClass);
            } while (!s.GenerateRandomItems()); // May fail if no suitable weapon exists. If so then restart.

            int thisExp = ExperienceRequiredToReachLevel(s.Level);
            s.Experience = thisExp + rand.Next(s.ExperienceRequiredToReachNextLevel() - thisExp);
            s.GenerateRandomUtilitySkills();
            s.GenerateSuitableWeaponSkills();
            s.FillEmptyUtilitySlotsFromInventory();
            s.CalculateMaxStats();
            return s;
        }

        // Save this soldier to an Xml file
        public void SaveToFile(StreamWriter file) {
            file.WriteLine("<Soldier Name=\"" + Name + "\">");
            if (!IsActive) file.WriteLine(" <Inactive Loc=\"" + aoLocation?.PrintCoordinates() + "\"/>");
            if (OnMission) file.WriteLine(" <OnMission/>");
            if (PlayerTeam != null) file.WriteLine(" <Location X=\"" + X + "\" Y=\"" + Y + "\"/>");
            if (PlayerTeam != null) file.WriteLine(" <Health>" + Health + "</Health>");
            if (PlayerTeam != null) file.WriteLine(" <Stamina>" + Stamina + "</Stamina>");
            if (PlayerTeam != null) file.WriteLine(" <Shields>" + Shields + "</Shields>");
            if (PlayerTeam != null) file.WriteLine(" <Facing>" + Facing + "</Facing>");
            if (PlayerTeam != null && Math.Abs(Shred) > 0.01) file.WriteLine($" <Shred>{Shred:N2}</Shred>");

            file.WriteLine($" <Level>{Level}</Level>");
            file.WriteLine($" <XP>{Experience}</XP>");
            file.WriteLine($" <Gender>{Gender}</Gender>");
            file.WriteLine($" <Race>{Race.Name}</Race>");
            file.WriteLine($" <Stats>" + BaseStrength + "," + BaseAgility + "," + BaseInsight + "," + BaseToughness + "," + BaseEndurance + "</Stats>");
            if (TrainingCost != 100) file.WriteLine($" <TrainingCost>{TrainingCost}</TrainingCost>");
            if (GoTo != Point.Empty && GoTo != Location) file.WriteLine(" <GoTo X=\"" + GoTo.X + "\" Y=\"" + GoTo.Y + "\"/>");
            file.WriteLine(" <Colour>" + ColorTranslator.ToHtml(PrimaryColor) + "</Colour>");
            if (PointsToSpend > 0) {
                file.WriteLine(" <PointsToSpend>" + PointsToSpend + "</PointsToSpend>");
            }

            if (Inventory.Count > 0) {
                file.WriteLine(" <Inventory>");
                foreach (KeyValuePair<IItem, int> kvp in InventoryGrouped) {
                    file.WriteLine($"  <Inv Count=\"{kvp.Value}\">");
                    kvp.Key.SaveToFile(file);
                    file.WriteLine("  </Inv>");
                }
                file.WriteLine(" </Inventory>");
            }

            if (_loadout.Count > 0) {
                file.WriteLine(" <Loadout>");
                foreach (KeyValuePair<IItem, int> kvp in _loadout) {
                    file.WriteLine($"  <Inv Count=\"{kvp.Value}\">");
                    kvp.Key.SaveToFile(file);
                    file.WriteLine("  </Inv>");
                }
                file.WriteLine(" </Loadout>");
            }

            if (EquippedArmour.Count > 0) {
                file.WriteLine(" <EquippedArmour>");
                foreach (Armour ar in EquippedArmour) ar.SaveToFile(file);
                file.WriteLine(" </EquippedArmour>");
            }

            if (EquippedWeapon != null) {
                file.WriteLine(" <EquippedWeapon>");
                EquippedWeapon.SaveToFile(file);
                file.WriteLine(" </EquippedWeapon>");
            }

            file.WriteLine(" <UtilitySlots>");
            for (int i = 0; i < UtilitySlotCount; i++) {
                if (_utilitySlots[i] is null) continue;
                file.WriteLine($"  <Slot Index=\"{i}\">");
                _utilitySlots[i]!.SaveToFile(file);
                file.WriteLine("  </Slot>");
            }
            file.WriteLine(" </UtilitySlots>");
            file.WriteLine(" <UtilityLoadout>");
            for (int i = 0; i < UtilitySlotCount; i++) {
                if (_utilityLoadout[i] is null) continue;
                file.WriteLine($"  <Slot Index=\"{i}\">");
                _utilityLoadout[i]!.SaveToFile(file);
                file.WriteLine("  </Slot>");
            }
            file.WriteLine(" </UtilityLoadout>");

            if (WeaponExperience.Count > 0) {
                file.WriteLine(" <WeaponExperience>");
                foreach (WeaponType.WeaponClass tp in WeaponExperience.Keys) {
                    file.WriteLine($"  <Exp Type=\"{tp}\">{WeaponExperience[tp]}</Exp>");
                }
                file.WriteLine(" </WeaponExperience>");
            }

            if (UtilitySkills.Count > 0) {
                file.WriteLine(" <UtilityExperience>");
                foreach (UtilitySkill sk in UtilitySkills.Keys) {
                    file.WriteLine("  <Exp Skill=\"" + sk + "\">" + UtilitySkills[sk] + "</Exp>");
                }
                file.WriteLine(" </UtilityExperience>");
            }

            if (_Effects.Count > 0) {
                file.WriteLine(" <Effects>");
                foreach (Effect e in Effects) {
                    e.SaveToFile(file);
                }
                file.WriteLine(" </Effects>");
            }

            if (HasMoved) file.WriteLine(" <Moved/>");

            if (SoldierClass != SoldierType.None) file.WriteLine($" <Class>{SoldierClass.ToString()}</Class>");

            // Statistics
            if (KillCount > 0) file.WriteLine($" <KillCount>{KillCount}</KillCount>");
            if (ToughestKill is not null) {
                file.WriteLine(" <ToughestKill>");
                ToughestKill.SaveToFile(file, true);
                file.WriteLine(" </ToughestKill>");
            }
            if (DamageThisTurn != 0d) file.WriteLine($" <DamageThisTurn>{DamageThisTurn}</DamageThisTurn>");
            if (MaxDamageOneTurn != 0d) file.WriteLine($" <MaxDamageOneTurn>{MaxDamageOneTurn}</MaxDamageOneTurn>");

            file.WriteLine("</Soldier>");
        }

        // How much to hire this soldier as a mercenary? (ignoring race relations)
        public double HireCost() {
            double dBase = Level * Math.Pow(Const.MercenaryCostBase, Const.MercenaryCostExponent * Level) * Const.MercenaryCostScale;

            // Bonus cost if they are better than average
            int Bonus = (BaseStrength + BaseAgility + BaseInsight + BaseToughness + BaseEndurance) - (Race.Strength + Race.Agility + Race.Insight + Race.Toughness + Race.Endurance + Level);
            if (Bonus < 1) Bonus = 0;
            else Bonus++;
            double dStats = 1.0 + ((Bonus * Bonus) / 30.0);

            // Additional cost for the mercenary's equipment
            double dKit = EquipmentCost();

            // Final cost
            return (dBase * dStats) + (dKit * Const.MercenaryKitValueScale);
        }
        public double EquipmentCost() {
            double dCost = 0.0;
            foreach (IItem eq in Inventory) {
                dCost += eq.Cost;
            }
            foreach (Armour ar in EquippedArmour) {
                dCost += ar.Cost;
            }
            if (EquippedWeapon != null) dCost += EquippedWeapon.Cost;
            return dCost;
        }
        public void IncreaseTrainingCost() {
            TrainingCost += 100;
            if (TrainingCost > 1000) TrainingCost = 1000;
        }

        #region Inventory
        public Armour? GetArmourAtLocation(BodyPart bp) {
            foreach (Armour ar in EquippedArmour) {
                if (ar.Type.Locations.Contains(bp)) return ar;
            }
            return null;
        }
        public double CalculateInventoryMass() {
            double w = 0.0;
            foreach (IItem eq in Inventory) w += eq.Mass;
            foreach (Armour ar in EquippedArmour) w += ar.Mass;
            if (EquippedWeapon != null) w += EquippedWeapon.Mass;
            foreach (Equipment? util in _utilitySlots) {
                if (util is not null) w += util.Mass;
            }
            return w;
        }
        public bool Equip(IEquippable eq) {
            if (eq is Equipment util && IsUsableUtilityItem(util)) {
                int slot = FirstEmptyUtilitySlot();
                if (slot < 0) return false;
                if (Inventory.Contains(eq)) Inventory.Remove(eq);
                _utilitySlots[slot] = util;
                _utilityLoadout[slot] = util.Clone();
                CalculateMaxStats();
                return true;
            }
            if (!(eq is Armour || eq is Weapon)) return false;
            // Remove it if it's being carried (otherwise we might be dragging directly onto an equipment slot from outside the character's inventory)
            if (Inventory.Contains(eq)) Inventory.Remove(eq);
            if (eq is Armour ar) {
                HashSet<Armour> hsToUnequip = new HashSet<Armour>();
                foreach (BodyPart bp in ar.Type.Locations) {
                    foreach (Armour aeq in EquippedArmour) {
                        if (aeq.Type.Locations.Contains(bp)) {
                            if (!hsToUnequip.Contains(aeq)) hsToUnequip.Add(aeq);
                        }
                    }
                }
                foreach (Armour aeq in hsToUnequip) Unequip(aeq);
                _equippedArmour.Add(ar);
                CalculateMaxStats();
                return true;
            }
            if (eq is Weapon) {
                Unequip(EquippedWeapon);
                EquippedWeapon = eq as Weapon;
                CalculateMaxStats();
                return true;
            }
            return false;
        }
        public void Unequip(IEquippable? eq) {
            if (eq == null) return;
            if (eq is Equipment) {
                for (int i = 0; i < UtilitySlotCount; i++) {
                    if (!ReferenceEquals(_utilitySlots[i], eq)) continue;
                    Equipment util = _utilitySlots[i]!;
                    _utilitySlots[i] = null;
                    _utilityLoadout[i] = null;
                    AddItem(util);
                    CalculateMaxStats();
                    return;
                }
            }
            if (eq == EquippedWeapon) {
                EquippedWeapon = null;
                AddItem(eq);
                CalculateMaxStats();
                return;
            }
            else if (eq is Armour) {
                foreach (Armour ar in EquippedArmour) {
                    if (ar == eq) {
                        _equippedArmour.Remove(ar);
                        AddItem(eq);
                        CalculateMaxStats();
                        return;
                    }
                }
            }
            else {
                CalculateMaxStats(); // Not equipped, but might be an item that affects stats
            }
        }
        public void DropItem(IItem it, int Count = 1) {
            for (int i = 0; i < Count; i++) {
                if (Inventory.Contains(it)) {
                    if (PlayerTeam?.AddItem(it) == 0) Inventory.Remove(it);
                }
            }
            CalculateMaxStats();
        }
        public void DropAll(IItem it) {
            while (Inventory.Contains(it)) {
                if (PlayerTeam?.AddItem(it) == 0) Inventory.Remove(it);
                else break;
            }
            CalculateMaxStats();
        }
        public void DestroyItem(IItem it, int Count = 1) {
            int tally = 0;
            for (int i = 0; i < UtilitySlotCount && tally < Count; i++) {
                if (_utilitySlots[i] is null || !ReferenceEquals(_utilitySlots[i], it)) continue;
                _utilitySlots[i] = null;
                tally++;
            }
            if (tally >= Count) {
                CalculateMaxStats();
                return;
            }
            while (Inventory.Contains(it)) {
                Inventory.Remove(it);
                tally++;
                if (tally >= Count) return;
            }
            CalculateMaxStats();
        }
        public void RemoveItemByType(ItemType it, int Count = 1) {
            int tally = 0;
            List<IEquippable> allEquippableItems = Inventory.OfType<IEquippable>().ToList();
            foreach (IEquippable eq in allEquippableItems) {
                if (eq.BaseType == it) {
                    DestroyItem(eq);
                    tally++;
                    if (tally >= Count) return;
                }
            }
        }
        public void AddItem(IItem it, int Count = 1) {
            if (it == null || Count < 1) return;
            for (int i = 0; i < Count; i++) {
                Inventory.Add(it.Clone());
            }
            CalculateMaxStats();
        }
        public double BaseArmour {
            get {
                double arm = 0.0;
                foreach (Armour ar in EquippedArmour) {
                    arm += ar.BaseArmour;
                }
                foreach (Effect eff in Effects) {
                    arm += eff.ArmourMod;
                }
                arm -= Shred;
                if (arm < 0.0) arm = 0.0;
                return arm;
            }
        }
        public Dictionary<WeaponType.DamageType, double> GetAllResistances() {
            Dictionary<WeaponType.DamageType, double> AllRes = new Dictionary<WeaponType.DamageType, double>();
            foreach (Armour ar in EquippedArmour) {
                Dictionary<WeaponType.DamageType, double> Res = ar.GetAllResistances();
                foreach (WeaponType.DamageType dt in Res.Keys) {
                    if (AllRes.ContainsKey(dt)) AllRes[dt] += Res[dt];
                    else AllRes.Add(dt, Res[dt]);
                }
            }
            return AllRes;
        }
        private bool GenerateRandomItems() {
            // Firstly, generate a weapon
            int ntries = 0;
            do {
                EquippedWeapon = Utils.GenerateRandomWeaponForSoldier(rnd, this);
                ntries++;
            } while (EquippedWeapon is not null && ntries < 10 && EquippedWeapon.StaminaCost > MaxStamina);
            if (EquippedWeapon is null) return false; // Abort!

            // Next generate armour
            // Start with a base set of kit, then incrementally improve it
            _equippedArmour.Clear();
            SetupBasicArmour();
            int count = Level + rnd.Next(Level / 2) + rnd.Next(Level / 2);
            ntries = 0;
            do {
                count -= UpgradeArmourAtRandom();
                ntries++;
            } while (count > 0 && ntries < 100);

            // Now generate other random stuff
            int num = rnd.Next(2);
            if (Level > 1) num++;
            if (Level > 2) num += rnd.Next(2);
            if (Level > 3) num += rnd.Next(2);
            if (Level > 4) num += rnd.Next(2);
            num = (int)Math.Max(num, Math.Sqrt(Level));
            for (int n = 0; n < num; n++) {
                // Generate a random item suitable for this soldier (not a weapon or armour)
                IItem? eq = Utils.GenerateRandomItem(rnd, Level, Race, false);
                if (eq is not null) AddItem(eq);
            }
            return true;
        }
        private void SetupBasicArmour() {
            Armour? chest = PickLevelAppropriateChestArmour();
            if (chest is not null) _equippedArmour.Add(chest);
            foreach (BodyPart bp in Enum.GetValues(typeof(BodyPart))) {
                if (rnd.NextDouble() * Level > 0.8 && GetArmourAtLocation(bp) == null) {
                    Armour? arm = PickMostBasicArmourForLocation(bp);
                    if (arm is not null) _equippedArmour.Add(arm);
                }
            }
        }
        private Armour? PickMostBasicArmourForLocation(BodyPart bp) {
            MaterialType? mat = null;
            // Get base material
            foreach (MaterialType m in StaticData.Materials.Where(mat => mat.CanBuild(Race))) {
                if (m.IsArmourMaterial && (mat is null || m.Rarity > mat.Rarity)) mat = m; // Pick the most common material
            }
            if (mat is null) return null;
            // Get base armour for this location
            ArmourType? choice = null;
            foreach (ArmourType at in StaticData.ArmourTypes) {
                if (at.MinMatLvl > mat.MaxLevel) continue;
                if (at.Locations.Contains(bp) && (choice is null || at.Rarity > choice.Rarity)) {
                    bool bOK = true;
                    foreach (BodyPart abp in at.Locations) {
                        if (GetArmourAtLocation(abp) is not null) { bOK = false; break; }
                    }
                    if (bOK) choice = at;
                }
            }
            if (choice is null) return null;
            return new Armour(choice, mat, 0);
        }
        private Armour? PickLevelAppropriateChestArmour() {
            // Pick appropriate armour based on the weapon
            if (EquippedWeapon is null || Level < 4) {
                return PickMostBasicArmourForLocation(BodyPart.Chest);
            }

            // Not a low level soldier, so pick more suitable armour choices for the specialisation that they have
            Func<ArmourType, double>? selector = null;
            selector = SoldierClass switch {
                SoldierType.Heavy => AssessChestArmour_Heavy,
                SoldierType.Assassin => AssessChestArmour_Assassin,
                SoldierType.Brute => AssessChestArmour_Brute,
                SoldierType.Sniper => AssessChestArmour_Sniper,
                SoldierType.Assault => AssessChestArmour_Assault,
                _ => AssessChestArmour_Skirmisher,
            };

            // Get base armour for this location, suitable for the level of this Soldier
            ArmourType? choice = null;
            double best = 0d;
            foreach (ArmourType at in StaticData.ArmourTypes) {
                if (!at.CanBuild(Race)) continue;
                if (!at.Locations.Contains(BodyPart.Chest)) continue;
                if (((at.Requirements?.MinLevel ?? 0) * 3) > Level * 2) continue;
                double score = selector(at);
                if (score > best) {
                    best = score;
                    choice = at;
                }
            }
            if (choice is null) return null;

            // Pick a suitable material
            MaterialType? mat = null;
            foreach (MaterialType m in StaticData.Materials.Where(mat => mat.CanBuild(Race))) {
                // Pick a decent material
                if (!m.IsArmourMaterial || m.MaxLevel <= 1) continue;
                // Can be used in this armour?
                if (choice.MinMatLvl > m.MaxLevel) continue;
                // Too high level?
                if ((m.MaxLevel-2) * 4 > Level) continue;
                if ((m.Requirements?.MinLevel ?? 0) * 3 > Level * 2) continue;
                // Class-appropriate
                if (SoldierClass is SoldierType.Sniper or SoldierType.Assassin) {
                    if (m.MassMod > 1.0) continue;
                }
                if (SoldierClass is SoldierType.Heavy or SoldierType.Assault or SoldierType.Brute) {
                    if (m.ArmourMod < 1.0) continue;
                }
                // Pick the most common matching material
                MaterialType? oldmat = mat;
                if (mat is null || m.Rarity > mat.Rarity) mat = m;
                Armour tempArmour = new Armour(choice, mat, 0);
                if (tempArmour.Cost > (Math.Pow(1.4, Level) * 60)) { mat = oldmat; continue; } 
            }
            if (mat is null) return null;
            return new Armour(choice, mat, 0);
        }
        private double AssessChestArmour_Heavy(ArmourType at) {
            return at.BaseArmour + at.Shields + at.Strength + at.Attack;
        }
        private double AssessChestArmour_Assault(ArmourType at) {
            return at.BaseArmour + at.Shields - at.Mass + at.Attack;
        }
        private double AssessChestArmour_Skirmisher(ArmourType at) {
            return at.BaseArmour + at.Shields + ((at.Speed - 1d) * 50d) - (at.Mass * 2d) + at.Attack + at.GetUtilitySkill(UtilitySkill.Stealth);
        }
        private double AssessChestArmour_Sniper(ArmourType at) {
            return (at.BaseArmour * 0.2d) + (at.Shields * 0.3d) + ((at.Speed - 1d) * 70d) - (at.Mass * 2d) + at.Attack + (at.GetUtilitySkill(UtilitySkill.Stealth) * 3d);
        }
        private double AssessChestArmour_Assassin(ArmourType at) {
            return (at.BaseArmour * 0.3d) + at.Shields + ((at.Speed - 1d) * 70d) - (at.Mass * 2d) + (at.GetUtilitySkill(UtilitySkill.Stealth) * 8d) + (at.Attack * 2d);
        }
        private double AssessChestArmour_Brute(ArmourType at) {
            return at.BaseArmour + at.Shields + at.Strength - at.Mass + ((at.Speed - 1d) * 50d) + (at.Attack * 2d);
        }
        private int UpgradeArmourAtRandom() {
            Armour? ar = null;
            BodyPart bp = BodyPart.Head;
            // Try to fill in empty armour slots if at all possible by trying to find an empty slot.
            // Otherwise bias towards improving all pieces evenly by cancelling out the size advantage.
            do {
                bp = Utils.GetRandomBodyPartScaledByArmourCoverage();
                ar = GetArmourAtLocation(bp);
            } while (ar != null && RandomNumberGenerator.GetInt32(ar.Type.Size) > 0);
            // If we found an empty slot then generate something
            if (ar is null) {
                ar = PickMostBasicArmourForLocation(bp);
                if (ar is not null) _equippedArmour.Add(ar);
            }
            // Otherwise upgrade what's in the last slot we found
            else {
                // Is this armour already good enough?
                if (ar.Cost > 60d * Math.Pow(1.3, Level)) return 1;
                // Otherwise, attempt to upgrade it
                if (!ar.UpgradeArmourForSoldier(this)) return 0;
            }
            CalculateMaxStats();
            return ar?.Type?.Size ?? 0; // Upgrade points spent
        }
        public bool HasItem(IItem it) {
            return CountItem(it) > 0;
        }
        public int CountItem(IItem it) {
            int n = Inventory.Contains(it) ? InventoryGrouped[it] : 0;
            foreach (Equipment? util in _utilitySlots) {
                if (util is not null && util.Equals(it)) n++;
            }
            return n;
        }
        public int CountUtilityLoadout(IItem it) {
            int n = 0;
            foreach (IItem? wanted in _utilityLoadout) {
                if (wanted is not null && wanted.Equals(it)) n++;
            }
            return n;
        }
        public int AddLoadout(IItem it) {
            if (_loadout.TryGetValue(it, out int q)) {
                _loadout[it] = q + 1;
                return q + 1;
            }
            _loadout.Add(it, 1);
            return 1;
        }
        public int RemoveLoadout(IItem it) {
            if (!_loadout.TryGetValue(it, out int q)) return 0;
            if (q == 1) {
                _loadout.Remove(it);
                return 0;
            }
            _loadout[it] = q - 1;
            return q - 1;
        }
        public bool LoadoutComplete {
            get {
                foreach ((IItem it, int quantity) in _loadout) {
                    if (quantity > CountItem(it)) return false;
                }
                return true;
            }
        }
        public void Refill() {
            if (PlayerTeam is null) return;
            foreach ((IItem it, int quantity) in _loadout) {
                int required = quantity - CountItem(it);
                if (PlayerTeam.Inventory.TryGetValue(it, out int avail)) {
                    if (avail < required) required = avail;
                    PlayerTeam.RemoveItemFromStores(it, required);
                    AddItem(it, required);
                }
            }
        }
        public void SetLoadout() {
            if (PlayerTeam is null) return;
            UnequipUtilitySlots();
            // Drop excess that isn't required.
            Dictionary<IItem, int> inv = new Dictionary<IItem, int>(InventoryGrouped);
            foreach ((IItem it, int quantity) in inv) {
                int keep = (_loadout.TryGetValue(it, out int lo) ? lo : 0) + CountUtilityLoadout(it);
                int drop = quantity - keep;
                if (drop > 0) DropItem(it, drop);
            }
            // In case there are any items that we don't have enough of, set the loadout
            Refill();
            RestoreUtilitySlotsFromLoadout();
        }
        private void UnequipUtilitySlots() {
            for (int i = 0; i < UtilitySlotCount; i++) {
                if (_utilitySlots[i] is not Equipment util) continue;
                _utilitySlots[i] = null;
                AddItem(util);
            }
        }
        private void RestoreUtilitySlotsFromLoadout() {
            int max = MaxUtilitySlots;
            for (int i = 0; i < max; i++) {
                if (_utilityLoadout[i] is not IItem wanted) continue;
                if (!TryTakeItemForUtilitySlot(wanted, out Equipment? eq) || eq is null) continue;
                if (Inventory.Contains(eq)) Inventory.Remove(eq);
                _utilitySlots[i] = eq;
            }
            CalculateMaxStats();
        }
        private bool TryTakeItemForUtilitySlot(IItem wanted, out Equipment? eq) {
            eq = Inventory.OfType<Equipment>().FirstOrDefault(e => e.Equals(wanted))
                ?? Inventory.OfType<Equipment>().FirstOrDefault(e => SameUtilityKind(wanted, e));
            if (eq is not null) return true;
            if (PlayerTeam is null) return false;
            if (!PlayerTeam.Inventory.TryGetValue(wanted, out int avail) || avail < 1) return false;
            PlayerTeam.RemoveItemFromStores(wanted, 1);
            AddItem(wanted, 1);
            eq = Inventory.OfType<Equipment>().FirstOrDefault(e => e.Equals(wanted))
                ?? Inventory.OfType<Equipment>().FirstOrDefault(e => SameUtilityKind(wanted, e));
            return eq is not null;
        }
        private static bool SameUtilityKind(IItem wanted, Equipment eq) {
            return wanted is Equipment w && w.BaseType == eq.BaseType;
        }
        public IEquippable? GetEquippedItemByName(string strName) {
            foreach (Armour ar in EquippedArmour) {
                if (ar.Name == strName) return ar;
            }
            if (EquippedWeapon?.Name == strName) return EquippedWeapon;
            return null;
        }
        #endregion // Inventory

        // Is this soldier active in the team?
        public void Activate() {
            if (aoLocation != PlayerTeam?.CurrentPosition) return;
            IsActive = true;
            // TODO: Anything else we want to do?
        }
        public void Deactivate() {
            IsActive = false;
            aoLocation = PlayerTeam?.CurrentPosition;
            // TODO: Anything else we want to do?
        }

        // Actions
        public bool Move(Utils.Direction d) {
            if (Stamina < MovementCost) return false;
            SetFacing(d);
            double oldStamina = Stamina;
            if (d == Utils.Direction.West) {
                if (X > 0 && !MissionLevel.IsObstruction(CurrentLevel.Map[X - 1, Y]) && CurrentLevel.GetEntityAt(X - 1, Y) == null) {
                    CurrentLevel.MoveEntityTo(this, new Point(X - 1, Y));
                    Stamina -= MovementCost;
                }
            }
            if (d == Utils.Direction.East) {
                if (X < CurrentLevel.Width - 1 && !MissionLevel.IsObstruction(CurrentLevel.Map[X + 1, Y]) && CurrentLevel.GetEntityAt(X + 1, Y) == null) {
                    CurrentLevel.MoveEntityTo(this, new Point(X + 1, Y));
                    Stamina -= MovementCost;
                }
            }
            if (d == Utils.Direction.North) {
                if (Y < CurrentLevel.Height - 1 && !MissionLevel.IsObstruction(CurrentLevel.Map[X, Y + 1]) && CurrentLevel.GetEntityAt(X, Y + 1) == null) {
                    CurrentLevel.MoveEntityTo(this, new Point(X, Y + 1));
                    Stamina -= MovementCost;
                }
            }
            if (d == Utils.Direction.South) {
                if (Y > 0 && !MissionLevel.IsObstruction(CurrentLevel.Map[X, Y - 1]) && CurrentLevel.GetEntityAt(X, Y - 1) == null) {
                    CurrentLevel.MoveEntityTo(this, new Point(X, Y - 1));
                    Stamina -= MovementCost;
                }
            }
            if (Stamina < oldStamina) {
                HasMoved = true;
                return true;
            }
            return false;
        }
        public bool AttackLocation(MissionLevel level, int tx, int ty, VisualEffect.EffectFactory effectFactory, PlaySoundDelegate playSound) {
            if (level is null) throw new Exception("Null level in AttackLocation");
            if (Stamina < AttackCost) return false;
            // Check that we're attacking a square in range, or an entity part of which is in range
            double range = RangeTo(tx, ty);
            IEntity? en = level.GetEntityAt(tx, ty);
            if (range > AttackRange) {
                if (en == null) return false;
                if (RangeTo(en) > AttackRange) return false;
            }

            // Check that we're attacking a square we can see, or an entity part of which we can see
            if (!SightMap[tx, ty]) {
                if (en == null) return false;
                if (!CanSee(en)) return false;
            }

            // Don't attack a friendly square
            if (level.IsFriendlyAt(tx, ty)) {
                return false;
            }

            Stamina -= AttackCost;
            HasMoved = true;
            EquippedWeapon?.SetHasFired();

            // Rotate soldier
            float dx = X - tx;
            float dy = Y - ty;
            SetFacing(180.0 + Math.Atan2(dy, dx) * (180.0 / Math.PI));

            // Play weapon sound
            if (EquippedWeapon == null) playSound("Punches");
            else playSound(EquippedWeapon.Type.SoundEffect);

            HasMoved = true;
            int nhits = 0;
            int nshots = EquippedWeapon?.Type?.Shots ?? 1;
            double recoil = EquippedWeapon?.Recoil ?? 0d;

            // Resolve the attack(s)
            List<ShotResult> results = [];
            int r = (int)Math.Ceiling(EquippedWeapon?.Type?.Area ?? 0d);
            for (int n = 0; n < nshots; n++) {
                if (r > 0d) {
                    results.Add(new ShotResult(this, true));
                }
                else {
                    if (en is null) return false;
                    // Single target so roll to hit
                    double hit = Utils.GenerateHitRoll(this, en) - (n * recoil);  // Subsequent shots are harder to hit
                    if (hit > 0.0) {
                        nhits++;
                        results.Add(new ShotResult(this, true));
                    }
                    else {
                        results.Add(new ShotResult(this, false));
                    }
                }
            }

            // Set up the projectile shots or auto-resolve melee effect
            if (EquippedWeapon is null || EquippedWeapon.Type.IsMeleeWeapon) {
                double sneakMod = 1d;
                if (en is not null && en is Creature cr && !cr.IsAlert) {
                    sneakMod = SneakAttackMultiplier;
                }
                Utils.CreateMeleeHits(EquippedWeapon, tx, ty, results, sneakMod, effectFactory);
            }
            else {
                Utils.CreateShots(EquippedWeapon, this, tx, ty, en?.Size ?? 1, results, range, effectFactory, (float)(EquippedWeapon?.Type.BaseDelay ?? 0d));
            }
            return true;
        }
        public bool AttackArea(MissionLevel level, int tx, int ty, IReadOnlyCollection<Vector2> aoeTiles, ItemEffect.ApplyItemEffect applyEffect, ShowMessageDelegate showMessage, VisualEffect.EffectFactory effectFactory, PlaySoundDelegate playSound) {
            if (level is null) throw new Exception("Null level in AttackLocation");
            if (EquippedWeapon is null) return false; // Should never happen
            if (Stamina < AttackCost) return false;

            HashSet<IEntity> targets = new HashSet<IEntity>();
            foreach (Vector2 vec in aoeTiles) {
                IEntity? en = level.GetEntityAt((int)vec.X, (int)vec.Y);
                if (en != null) targets.Add(en);
            }

            Stamina -= AttackCost;
            HasMoved = true;
            EquippedWeapon?.SetHasFired();

            // Rotate soldier
            float dx = X - tx;
            float dy = Y - ty;
            SetFacing(180.0 + Math.Atan2(dy, dx) * (180.0 / Math.PI));

            // Play weapon sound
            playSound(EquippedWeapon!.Type.SoundEffect);

            HasMoved = true;

            if (targets.Count == 0) return true;

            // Hits everyone in the area:
            if (EquippedWeapon.Type.WeaponShotType == WeaponType.ShotType.Cone) {
                Utils.ResolveHits(targets, EquippedWeapon, this, effectFactory, applyEffect, showMessage);
            }
            else if (EquippedWeapon.Type.WeaponShotType == WeaponType.ShotType.ConeMulti) {
                // Bias towards hitting nearer entities
                Dictionary<IEntity, double> targetBias = targets.ToDictionary(x => x, x => 1d / (x.RangeTo(this) + 0.5));
                double totalWeight = targetBias.Values.Sum();
                Random rand = new Random();
                Dictionary<IEntity, int> hitTargets = new();
                for (int n = 0; n < EquippedWeapon.Type.Shots; n++) {
                    double r = rand.NextDouble() * totalWeight;
                    foreach (KeyValuePair<IEntity, double> kvp in targetBias) {
                        r -= kvp.Value;
                        if (r <= 0d) {
                            hitTargets.TryAdd(kvp.Key, 0);
                            hitTargets[kvp.Key]++;
                            break;
                        }
                    }
                }
                float sDelay = (float)EquippedWeapon.Type.BaseDelay;
                foreach (IEntity en in hitTargets.Keys) {
                    List<ShotResult> results = new List<ShotResult>();
                    for (int i = 0; i < hitTargets[en]; i++) {
                        double hit = Utils.GenerateHitRoll(this, en) - (i * EquippedWeapon!.Recoil);  // Subsequent shots are harder to hit
                        if (hit > 0.0) {
                            results.Add(new ShotResult(this, true));
                        }
                        else {
                            results.Add(new ShotResult(this, false));
                        }
                    }
                    Utils.CreateShots(EquippedWeapon!, this, en.X, en.Y, en?.Size ?? 1, results, this.RangeTo(en!), effectFactory, sDelay);
                    sDelay += (float)EquippedWeapon.Type.Delay * hitTargets[en!];
                }
            }
            else {
                throw new Exception($"Unexpected shot shape {EquippedWeapon.Type.WeaponShotType} in {nameof(AttackArea)}");
            }

            // Set up the projectile shots or auto-resolve melee effect
            return true;
        }
        public void EndOfTurn(VisualEffect.EffectFactory fact, Action<IEntity> centreView, PlaySoundDelegate playSound, ShowMessageDelegate showMessage, ItemEffect.ApplyItemEffect applyEffect) {
            // Increase Stamina by Endurance + 10 + Bonuses. (i.e. MaxStamina - Level)
            // *OR* Just set to max, instead of recovering a subset of stamina each turn based on Endurance & equipment??
            Stamina = Math.Min(Stamina + StaminaRegen, MaxStamina);
            bool bAnnouncedDmg = false;

            // Handle periodic effects
            foreach (Effect e in Effects) {
                if (Math.Abs(e.Damage) > 0.01) {
                    Dictionary<WeaponType.DamageType, double> AllDam = new Dictionary<WeaponType.DamageType, double> { { e.DamageType, e.Damage } };
                    double TotalDam = InflictDamage(AllDam, applyEffect, fact, null);
                    if (Math.Abs(TotalDam) > 0.01) {
                        // Zoom to this soldier & redraw
                        if (!bAnnouncedDmg) {
                            centreView(this);
                            Thread.Sleep(150);
                            if (!string.IsNullOrEmpty(e.SoundEffect)) playSound(e.SoundEffect);
                            bAnnouncedDmg = true;
                        }
                        if (TotalDam > 0.0) fact(VisualEffect.EffectType.Damage, X + (Size / 2f), Y + (Size / 2f), new Dictionary<string, object>() { { "Value", TotalDam } });
                        else if (TotalDam < 0.0) fact(VisualEffect.EffectType.Healing, X + (Size / 2f), Y + (Size / 2f), new Dictionary<string, object>() { { "Value", -TotalDam } });
                        Thread.Sleep(150);
                    }
                    if (Health <= 0.0) return; // Dead. Abandon update.
                }
                e.ReduceDuration(1);
            }
            _Effects.RemoveAll(e => e.Duration <= 0);

            // Handle any items in inventory that reset/recharge etc.
            foreach (IEquippable eq in Inventory.OfType<IEquippable>()) {
                eq.EndOfTurn();
            }
            foreach (Equipment? util in _utilitySlots) {
                util?.EndOfTurn();
            }
            EquippedWeapon?.EndOfTurn();
            foreach (Armour ar in EquippedArmour) {
                ar.EndOfTurn();
            }

            CalculateMaxStats(); // Just in case

            // Shield Regen
            if (ShieldRegen > 0) {
                Shields += ShieldRegen;
                if (Shields > MaxShields) Shields = MaxShields;
            }

            // Announce records and reset
            if (DamageThisTurn > MaxDamageOneTurn) {
                showMessage($"Soldier {Name} has caused {DamageThisTurn:N2} points of damage this turn!\nThis beats the previous record of {MaxDamageOneTurn:N2} points", null);
                MaxDamageOneTurn = DamageThisTurn;
            }
            DamageThisTurn = 0d;

            HasMoved = false;
        }
        public List<string> PerformActiveSearch(MissionLevel level) {
            HasMoved = true;
            Stamina -= SearchCost;
            return SearchTheArea(level, false);
        }
        public List<string> SearchTheArea(MissionLevel level, bool bPassive) {
            List<string> lFound = new List<string>();
            double rad = bPassive ? PassiveSearchRadius : SearchRadius;
            double dPenalty = Const.EncumbranceSearchPenalty * Encumbrance;
            double baseChance = (bPassive ? PassiveSearchChance : BaseSearchChance) - dPenalty;
            Random rand = new Random();
            for (int y = Math.Max(0, Y - (int)rad); y <= Math.Min(Y + rad, level.Height - 1); y++) {
                for (int x = Math.Max(0, X - (int)rad); x <= Math.Min(X + rad, level.Width - 1); x++) {
                    if ((x - X) * (x - X) + (y - Y) * (y - Y) <= (rad * rad)) {
                        // Is there something hidden here?
                        bool bFound = false;
                        if (level.Map[x, y] == MissionLevel.TileType.SecretDoorHorizontal || level.Map[x, y] == MissionLevel.TileType.SecretDoorVertical) bFound = true;
                        Stash? st = level.GetStashAtPoint(x, y);
                        if (st is not null && st.Hidden) bFound = true;
                        Trap? tr = level.GetTrapAtPoint(x, y);
                        if (tr is not null && tr.Hidden) bFound = true;

                        // TODO Add hidden creatures

                        if (!bFound) continue;

                        // If so, do we have a line of sight?
                        if (!level.CanSee(Location, new Point(x, y))) continue;

                        // If so then check if we spot it
                        double chance = baseChance;
                        chance -= Math.Sqrt((x - X) * (x - X) + (y - Y) * (y - Y)) * (bPassive ? Const.PassiveSearchReduction : Const.BaseSearchReduction);
                        chance -= level.ParentMission.Diff * Const.MissionDifficultySearchScale;
                        if (rand.NextDouble() * 100.0 <= chance) {
                            // Spotted
                            // Hidden door
                            if (level.Map[x, y] == MissionLevel.TileType.SecretDoorHorizontal) {
                                lFound.Add("You found a hidden door");
                                int xx = x;
                                while (xx > 0 && level.Map[xx, y] == MissionLevel.TileType.SecretDoorHorizontal) level.Map[xx--, y] = MissionLevel.TileType.DoorHorizontal;
                                xx = x + 1;
                                while (xx < level.Width && level.Map[xx, y] == MissionLevel.TileType.SecretDoorHorizontal) level.Map[xx++, y] = MissionLevel.TileType.DoorHorizontal;
                            }
                            if (level.Map[x, y] == MissionLevel.TileType.SecretDoorVertical) {
                                lFound.Add("You found a hidden door");
                                int yy = y;
                                while (yy > 0 && level.Map[x, yy] == MissionLevel.TileType.SecretDoorVertical) level.Map[x, yy--] = MissionLevel.TileType.DoorVertical;
                                yy = y + 1;
                                while (yy < level.Height && level.Map[x, yy] == MissionLevel.TileType.SecretDoorVertical) level.Map[x, yy++] = MissionLevel.TileType.DoorVertical;
                            }

                            // Hidden creature
                            // TODO

                            // Hidden treasure
                            if (st != null && st.Hidden) {
                                lFound.Add("You found a hidden stash of items");
                                st.Reveal();
                            }

                            // Hidden traps
                            if (tr != null && tr.Hidden) {
                                lFound.Add("You found a hidden trap");
                                tr.Reveal();
                            }
                        }
                    }
                }
            }
            return lFound;
        }
        public void UseItem(IEquippable? actionItem) {
            if (actionItem is not Equipment eq || !IsLiveUtilitySlot(eq)) return;
            if (eq.BaseType?.ItemEffect?.SingleUse ?? false) DestroyItem(eq);
            int recharge = eq.BaseType?.ItemEffect?.Recharge ?? 0;
            if (recharge > 0) eq.SetRecharge(recharge);
            Stamina -= eq.BaseType?.StaminaCost ?? Const.UseItemCost;
            HasMoved = true;
        }
        private bool IsLiveUtilitySlot(Equipment eq) {
            foreach (Equipment? slot in _utilitySlots) {
                if (ReferenceEquals(slot, eq)) return true;
            }
            return false;
        }
        public void StopMission() {
            OnMission = false;
            _Effects.Clear();
            // ALl inventory items that are recharging, cancel it.
            foreach (IItem it in Inventory) {
                if (it is Equipment eq) {
                    eq.SetRecharge(0);
                }
            }
            foreach (Equipment? util in _utilitySlots) {
                util?.SetRecharge(0);
            }
        }

        // Bonuses from equipped items, effects etc.
        public int StatBonuses(StatType st) {
            int bonus = 0;
            foreach (Armour ar in EquippedArmour) {
                switch (st) {
                    case StatType.Strength: bonus += ar.Type.Strength; break;
                    case StatType.Agility: bonus += ar.Type.Agility; break;
                    case StatType.Insight: bonus += ar.Type.Insight; break;
                    case StatType.Toughness: bonus += ar.Type.Toughness; break;
                    case StatType.Endurance: bonus += ar.Type.Endurance; break;
                    case StatType.Health: bonus += ar.Type.Health; break;
                    case StatType.Stamina: bonus += ar.Type.Stamina; break;
                    case StatType.Attack: bonus += ar.Type.Attack; break;
                    case StatType.Defence: bonus += ar.Type.Defence; break;
                    default: throw new NotImplementedException();
                }
            }

            // Check effects
            foreach (Effect e in Effects) {
                bonus += e.GetStatMod(st);
            }

            return bonus;
        }
        private double SpeedModifier() {
            double mod = 1.0;
            foreach (Effect e in Effects) {
                mod *= e.SpeedMod;
            }
            foreach (Armour ar in EquippedArmour) {
                mod *= ar.Type.Speed;
            }
            return mod;
        }
        private double ShieldsFromItems() {
            double bonus = 0;
            foreach (Armour ar in EquippedArmour) {
                bonus += ar.Shields;
            }
            return bonus;
        }
        private double RegenFromItems() {
            double bonus = 0;
            foreach (Armour ar in EquippedArmour) {
                bonus += ar.ShieldRegen;
            }
            return bonus;
        }
        public bool CanEquipInUtilitySlot(Equipment eq) {
            return IsUsableUtilityItem(eq) && FirstEmptyUtilitySlot() >= 0;
        }
        public bool HasUtilityItems() {
            return GetUtilityItems().Any();
        }
        public IEnumerable<Equipment> GetUtilityItems() {
            foreach (Equipment? slotEq in _utilitySlots) {
                if (slotEq is not null && IsUsableUtilityItem(slotEq)) yield return slotEq;
            }
        }
        private bool IsUsableUtilityItem(Equipment eq) {
            ItemEffect? ie = eq.BaseType.ItemEffect;
            if (ie is null) return false;
            return ie.AssociatedSkill == UtilitySkill.Unspent || !ie.SkillRequired || GetUtilityLevel(ie.AssociatedSkill) > 0;
        }
        private int FirstEmptyUtilitySlot() {
            int max = MaxUtilitySlots;
            for (int i = 0; i < max; i++) {
                if (_utilitySlots[i] is null) return i;
            }
            return -1;
        }
        private void FillEmptyUtilitySlotsFromInventory() {
            List<Equipment> candidates = Inventory.OfType<Equipment>().Where(IsUsableUtilityItem).ToList();
            foreach (Equipment eq in candidates) {
                if (FirstEmptyUtilitySlot() < 0) break;
                Equip(eq);
            }
        }
        private void LoadUtilitySlotsFromXml(XmlNode xml) {
            Array.Clear(_utilitySlots);
            Array.Clear(_utilityLoadout);
            XmlNode? xmlSlots = xml.SelectSingleNode("UtilitySlots");
            if (xmlSlots is not null) {
                foreach (XmlNode xs in xmlSlots.SelectNodesToList("Slot")) {
                    int index = xs.GetAttributeInt("Index", 0);
                    if (index < 0 || index >= UtilitySlotCount) continue;
                    if (Utils.LoadItem(xs.FirstChild) is Equipment eq) _utilitySlots[index] = eq;
                }
            }
            else {
                FillEmptyUtilitySlotsFromInventory();
            }
            XmlNode? xmlLoadout = xml.SelectSingleNode("UtilityLoadout");
            if (xmlLoadout is not null) {
                foreach (XmlNode xs in xmlLoadout.SelectNodesToList("Slot")) {
                    int index = xs.GetAttributeInt("Index", 0);
                    if (index < 0 || index >= UtilitySlotCount) continue;
                    _utilityLoadout[index] = Utils.LoadItem(xs.FirstChild);
                }
            }
            else {
                for (int i = 0; i < UtilitySlotCount; i++) {
                    _utilityLoadout[i] = _utilitySlots[i]?.Clone();
                }
            }
        }
        public double DetectionRange {
            get {
                double range = Const.BaseDetectionRange;
                range += (10d - Agility) / 10d; // Agility has a very minor effect
                range -= GetUtilityLevel(UtilitySkill.Stealth) / 2d; // Stealth makes you harder to spot
                range += Encumbrance * 2d;  // Encumbrance = [0,1]. More easily spotted if heavily encumbered.
                if (range < 1d) range = 1d;
                return range;
            }
        }

        // Display options
        public void DisplaySoldierDetails(ShaderProgram prog, float px, float py, bool bSelected, bool bHover, float aspect, int utilityHover = -1) {
            float PanelHeight = GetGuiPanelHeight(bSelected);
            GL.Enable(EnableCap.Blend);

            // Background selection colour, if selected
            prog.SetUniform("textureEnabled", false);
            if (bSelected) prog.SetUniform("flatColour", new Vector4(0.3f, 0.3f, 0.3f, 0.8f));
            else prog.SetUniform("flatColour", new Vector4(0f, 0f, 0f, 0.6f));
            Matrix4 pScaleM = Matrix4.CreateScale(Const.GUIPanelWidth, PanelHeight, 1f);
            prog.SetUniform("model", pScaleM);
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Flat.BindAndDraw();

            // Hovering over this one
            if (bHover) {
                Matrix4 phTransM = Matrix4.CreateTranslation(-0.005f, -0.005f, 0f);
                Matrix4 phScaleM = Matrix4.CreateScale(Const.GUIPanelWidth + 0.01f, PanelHeight + 0.01f, 1f);
                prog.SetUniform("model", phScaleM * phTransM);
                prog.SetUniform("flatColour", new Vector4(0.2f, 1f, 0.4f, Const.GUIAlpha));
                GL.UseProgram(prog.ShaderProgramHandle);
                SquareRing.Thin.BindAndDraw();
            }

            // Frame
            prog.SetUniform("model", pScaleM);
            prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, Const.GUIAlpha));
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Lines.BindAndDraw();

            // Health/Stamina bars
            float TopBar = 0.045f;
            if (EquippedWeapon != null) TopBar += 0.02f;
            GraphicsFunctions.DisplayBicolourFractBar(prog, Const.GUIPanelWidth * 0.02f, TopBar, Const.GUIPanelWidth * 0.75f, 0.01f, (float)(Health / MaxHealth), new Vector4(0.3f, 1f, 0.3f, 1f), new Vector4(1f, 0f, 0f, 1f));
            GraphicsFunctions.DisplayBicolourFractBar(prog, Const.GUIPanelWidth * 0.02f, TopBar + 0.02f, Const.GUIPanelWidth * 0.75f, 0.01f, (float)(Stamina / MaxStamina), new Vector4(1f, 1f, 1f, 1f), new Vector4(0.6f, 0.6f, 0.6f, 1f));
            if (MaxShields > 0) GraphicsFunctions.DisplayBicolourFractBar(prog, Const.GUIPanelWidth * 0.02f, TopBar + 0.04f, Const.GUIPanelWidth * 0.75f, 0.01f, (float)(Shields / MaxShields), new Vector4(0.2f, 0.5f, 1f, 1f), new Vector4(0.2f, 0.2f, 0.2f, 1f));

            // Text summary
            const float TextScale = 0.015f;
            TextRenderOptions tro = new TextRenderOptions() {
                Alignment = Alignment.TopLeft,
                Aspect = aspect,
                TextColour = Color.White,
                XPos = px + 0.002f,
                YPos = py,
                ZPos = 0.015f,
                Scale = TextScale
            };
            TextRenderer.DrawWithOptions(Name, tro);
            tro.YPos += TextScale * 1.2f;
            TextRenderer.DrawWithOptions($"Level {Level} {Race.Name}", tro);
            if (EquippedWeapon != null) {
                tro.YPos += tro.Scale * 1.2f;
                tro.TextColour = Utils.LevelToColour(EquippedWeapon.Level);
                TextRenderer.DrawWithOptions(EquippedWeapon.Type.Name, tro);
            }

            tro.XPos = px + (Const.GUIPanelWidth * 0.4f);
            tro.YPos = py + TopBar - 0.0015f;
            tro.Alignment = Alignment.TopMiddle;
            tro.Scale = TextScale * 0.7f;
            tro.TextColour = Color.Gray;
            TextRenderer.DrawWithOptions($"{(int)Health}/{(int)MaxHealth}", tro);
            tro.YPos += 0.02f;
            TextRenderer.DrawWithOptions($"{(int)Stamina}/{(int)MaxStamina}", tro);
            if (MaxShields > 0) {
                tro.YPos += 0.02f;
                TextRenderer.DrawWithOptions($"{(int)Shields}/{(int)MaxShields}", tro);
            }

            // Encumbrance icon
            // TODO - Make it look like a weight again
            float encX = Const.GUIPanelWidth - 0.024f;
            float encY = 0.055f;
            float fract = (float)Math.Min(1.0, CalculateInventoryMass() / MaximumCarry);
            prog.SetUniform("textureEnabled", false);
            prog.SetUniform("flatColour", new Vector4(0.1f, 1f, 0.2f, Const.GUIAlpha));
            Matrix4 pTranslateM = Matrix4.CreateTranslation(encX, encY, Const.DoodadLayer);
            pScaleM = Matrix4.CreateScale(0.021f, -0.021f * (float)Math.Min(0.5, fract) * 2f, 1f);
            prog.SetUniform("model", pScaleM * pTranslateM);
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Flat.BindAndDraw();

            if (fract > 0.5) {
                prog.SetUniform("flatColour", new Vector4(1f, 0.1f, 0.1f, Const.GUIAlpha));
                pScaleM = Matrix4.CreateScale(0.021f, -0.021f * (fract - 0.5f) * 2f, 1f);
                prog.SetUniform("model", pScaleM * pTranslateM);
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.Flat.BindAndDraw();
            }
            prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, Const.GUIAlpha));
            pScaleM = Matrix4.CreateScale(0.021f, -0.021f, 1f);
            prog.SetUniform("model", pScaleM * pTranslateM);
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Lines.BindAndDraw();

            if (bSelected) DrawUtilitySlotIcons(prog, utilityHover);
        }
        public const float UtilityIconSize = 0.03f;
        private const float UtilityIconGap = 0.006f;
        public bool TryGetUtilityIconRect(int index, out float x, out float y, out float size) {
            size = UtilityIconSize;
            x = 0f;
            y = 0f;
            if (index < 0 || index >= UtilitySlotCount) return false;
            float total = (UtilitySlotCount * size) + ((UtilitySlotCount - 1) * UtilityIconGap);
            float startX = (Const.GUIPanelWidth - total) / 2f;
            x = startX + (index * (size + UtilityIconGap));
            y = GetGuiPanelHeight(true) - size - 0.006f;
            return true;
        }
        public int UtilitySlotAt(float localX, float localY) {
            for (int i = 0; i < UtilitySlotCount; i++) {
                if (!TryGetUtilityIconRect(i, out float x, out float y, out float size)) continue;
                if (localX >= x && localX <= x + size && localY >= y && localY <= y + size) return i;
            }
            return -1;
        }
        private void DrawUtilitySlotIcons(ShaderProgram prog, int hoverIndex) {
            TexSpecs reuse = Textures.GetTexCoords(Textures.MiscTexture.Reuse);
            TexSpecs stopwatch = Textures.GetTexCoords(Textures.MiscTexture.Stopwatch);
            for (int i = 0; i < UtilitySlotCount; i++) {
                if (!TryGetUtilityIconRect(i, out float x, out float y, out float size)) continue;
                bool locked = i >= MaxUtilitySlots;
                Equipment? eq = locked ? null : _utilitySlots[i];
                Vector4 fill = locked
                    ? new Vector4(0.12f, 0.12f, 0.12f, 0.45f)
                    : new Vector4(0.02f, 0.02f, 0.02f, 0.9f);
                Vector4 frame = locked
                    ? new Vector4(0.28f, 0.28f, 0.28f, 0.45f)
                    : new Vector4(0.55f, 0.55f, 0.55f, 0.95f);
                bool showHover = i == hoverIndex && eq is not null && eq.Recharge == 0;
                DrawPanelQuad(prog, x, y, size, size, fill, false, default);
                if (eq is not null && eq.BaseType.TextureX >= 0 && eq.BaseType.TextureY >= 0) {
                    bool ready = eq.Recharge == 0 && Stamina >= eq.BaseType.StaminaCost;
                    Vector4 tint = ready ? new Vector4(1f, 1f, 1f, 1f) : new Vector4(0.35f, 0.35f, 0.35f, 1f);
                    DrawPanelQuad(prog, x, y, size, size, tint, true, Textures.GetTexCoords(eq.BaseType));
                    if (eq.BaseType.ItemEffect is not null && !eq.BaseType.ItemEffect.SingleUse) {
                        TexSpecs overlay = eq.Recharge == 0 ? reuse : stopwatch;
                        DrawPanelQuad(prog, x + (size * 0.7f), y, size * 0.3f, size * 0.3f, new Vector4(1f, 1f, 1f, 1f), true, overlay);
                    }
                }
                if (showHover) DrawUtilityHoverBand(prog, x, y, size);
                else DrawPanelFrame(prog, x, y, size, frame);
            }
        }
        private static void DrawUtilityHoverBand(ShaderProgram prog, float x, float y, float size) {
            const float pad = 0.003f;
            float band = size + (pad * 2f);
            prog.SetUniform("textureEnabled", false);
            prog.SetUniform("lightEnabled", false);
            prog.SetUniform("flatColour", new Vector4(0.15f, 1f, 0.35f, 1f));
            prog.SetUniform("model", Matrix4.CreateScale(band, band, 1f) * Matrix4.CreateTranslation(x - pad, y - pad, 0.04f));
            GL.UseProgram(prog.ShaderProgramHandle);
            SquareRing.Flat.BindAndDraw();
        }
        private static void DrawPanelQuad(ShaderProgram prog, float x, float y, float w, float h, Vector4 colour, bool textured, TexSpecs tex) {
            prog.SetUniform("lightEnabled", false);
            prog.SetUniform("flatColour", colour);
            prog.SetUniform("textureEnabled", textured);
            Matrix4 model = Matrix4.CreateScale(w, h, 1f) * Matrix4.CreateTranslation(x, y, 0.02f);
            prog.SetUniform("model", model);
            if (textured) {
                prog.SetUniform("texPos", tex.X, tex.Y);
                prog.SetUniform("texScale", tex.W, tex.H);
                GL.BindTexture(TextureTarget.Texture2D, tex.ID);
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.Textured.BindAndDraw();
            }
            else {
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.Flat.BindAndDraw();
            }
        }
        private static void DrawPanelFrame(ShaderProgram prog, float x, float y, float size, Vector4 colour) {
            prog.SetUniform("textureEnabled", false);
            prog.SetUniform("flatColour", colour);
            prog.SetUniform("model", Matrix4.CreateScale(size, size, 1f) * Matrix4.CreateTranslation(x, y, 0.03f));
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Lines.BindAndDraw();
        }
        public float GetGuiPanelHeight(bool bSelected) {
            int nrows = bSelected ? 8 : 4;
            if (MaxShields > 0) nrows++;
            if (EquippedWeapon != null) nrows++;
            return Const.GUIPanelRowHeight * nrows;
        }
        public override string ToString() {
            return Name;
        }
        public void SetPrimaryColour(Color col) {
            PrimaryColor = col;
        }
        public void ShowStatistics(ShowMessageDelegate showMessage) {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"Statistics for {Name}");
            sb.AppendLine($"Enemies Killed : {KillCount}");
            if (ToughestKill is not null) sb.AppendLine($"Toughest Kill : {ToughestKill.Name}");
            sb.AppendLine($"Max Damage in one Turn: {MaxDamageOneTurn:N2}");
            showMessage(sb.ToString(), null);
        }

        // Utility strings
        public string StrengthExplanation => $"{BaseStrength} (base) {(StatBonuses(StatType.Strength) >= 0 ? "+" : "-")} {Math.Abs(StatBonuses(StatType.Strength))} (items)";
        public string AgilityExplanation {
            get {
                int agiPen = EncumbranceAgilityPenalty;
                string encumbranceStr = agiPen > 0 ? $" -{agiPen} (encumbrance)" : string.Empty;
                return $"{BaseAgility} (base) {(StatBonuses(StatType.Agility) >= 0 ? "+" : "-")} {Math.Abs(StatBonuses(StatType.Agility))} (items){encumbranceStr}";
            }
        }
        public string InsightExplanation => $"{BaseInsight} (base) {(StatBonuses(StatType.Insight) >= 0 ? "+" : "-")} {Math.Abs(StatBonuses(StatType.Insight))} (items)";
        public string ToughnessExplanation => $"{BaseToughness} (base) {(StatBonuses(StatType.Toughness) >= 0 ? "+" : "-")} {Math.Abs(StatBonuses(StatType.Toughness))} (items)";
        public string EnduranceExplanation => $"{BaseEndurance} (base) {(StatBonuses(StatType.Endurance) >= 0 ? "+" : "-")} {Math.Abs(StatBonuses(StatType.Endurance))} (items)";
        public string HealthExplanation => $"{BaseHealth} (base) + {StatBonuses(StatType.Health)} (items)";
        public string AttackExplanation {
            get {
                double bfi = StatBonuses(StatType.Attack);
                if (EquippedWeapon != null) {
                    return $"{BaseAttack} (base) + {bfi} (items) + {GetSoldierSkillWithWeapon(EquippedWeapon.Type)} (weapon skills)";
                }
                return $"{BaseAttack} (base) + {bfi} (items)";
            }
        }
        public string DefenceExplanation => $"{BaseDefence} (base) + {StatBonuses(StatType.Defence)} (items)";
        public string ArmourExplanation {
            get {
                double baseArmour = 0d;
                foreach (Armour ar in EquippedArmour) {
                    baseArmour += ar.BaseArmour;
                }
                double effects = 0d;
                foreach (Effect eff in Effects) {
                    effects += eff.ArmourMod;
                }
                string strArmour = $"{baseArmour:N2} (base)";
                if (effects != 0d) strArmour += $" + {effects:N2} (effects)";
                if (Shred != 0d) strArmour += $" - {Shred:N2} (shred)";
                strArmour += Environment.NewLine + $"{100.0 - (Utils.ArmourReduction(BaseArmour) * 100.0):N2}% reduction";
                Dictionary<WeaponType.DamageType, double> AllRes = GetAllResistances();
                if (AllRes.Any()) strArmour += Environment.NewLine + "Bonus Res.:";
                foreach (WeaponType.DamageType tp in AllRes.Keys) {
                    strArmour += Environment.NewLine + tp.ToString() + " : " + (int)Math.Round(AllRes[tp]) + "%";
                }
                return strArmour;
            }
        }
        public string StaminaExplanation => $"{BaseStamina} (base) + {StatBonuses(StatType.Stamina)} (items) / {StaminaRegen} (recharge)";
    }
}
