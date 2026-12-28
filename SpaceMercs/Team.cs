using SpaceMercs.Dialogs;
using SpaceMercs.Items;
using System.IO;
using System.Text;
using System.Xml;
using static SpaceMercs.Delegates;

namespace SpaceMercs {
    public class Team {
        public AstronomicalObject CurrentPosition { get; private set; }
        public HabitableAO? CurrentPositionHAO {  get { if (CurrentPosition is HabitableAO hao) return hao; return null; } }
        private readonly List<Soldier> _Soldiers = [];
        public IReadOnlyList<Soldier> SoldiersRO => _Soldiers;
        public int SoldierCount { get { return _Soldiers.Count; } }
        public Ship PlayerShip { get; private set; }
        public double Cash { get; private set; }

        public void AddCash(double amount) {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Cannot add a negative amount");
            Cash += amount;
        }
        public bool TrySpend(double amount) {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Cannot spend a negative amount");
            if (amount > Cash) return false;
            Cash -= amount;
            return true;
        }
        private readonly Dictionary<Race, int> Relations = [];  // This is the experience level
        private readonly Dictionary<IItem, int> _inventory = [];
        public IReadOnlyDictionary<IItem, int> Inventory => _inventory;
        public Mission? CurrentMission { get; private set; }
        public bool Mission_ShowLabels { get; set; }
        public bool Mission_ShowStatBars { get; set; }
        public bool Mission_ShowTravel { get; set; }
        public bool Mission_ShowPath { get; set; }
        public bool Mission_ShowEffects { get; set; }
        public bool Mission_ViewDetection { get; set; }
        public bool Mission_FastAI { get; set; }

        // Calculated
        public double CargoMass { get { double c = 0.0; foreach (KeyValuePair<IItem, int> kvp in Inventory) c += kvp.Key.Mass * kvp.Value; return c; } }
        public int ActiveSoldiers { get { return _Soldiers.Where(x => x.IsActive).Count(); } }

        // Stats
        public int PrecursorCoreCount { get; private set; }
        public int PrecursorCoreRecord { get; private set; }
        public int SpaceHulkCoreCount { get; private set; }
        public int SpaceHulkCoreRecord { get; private set; }
        public int CompletedMissions { get; private set; }
        public int ToughestMission { get; private set; }

        public Team() {
            CurrentPosition = Planet.Empty;
            PlayerShip = Ship.Empty;
        }
        public Team(NewGame newGame, Race playerRace) {
            CurrentPosition = playerRace.HomePlanet;
            Random rand = new Random();
            Soldier s = new Soldier(newGame.PlayerName, playerRace, newGame.Strength, newGame.Agility, newGame.Insight, newGame.Toughness, newGame.Endurance, GenderType.Male, 1, rand.Next());
            s.PlayerTeam = this;
            _Soldiers.Add(s);
            PlayerShip = Ship.GenerateStarterShip(this);
            Cash = Const.InitialCash + Const.DEBUG_ADDITIONAL_STARTING_CASH;
            Relations.Add(playerRace, Const.StartingRelationsWithHomeRace);
            Mission_ShowLabels = Mission_ShowStatBars = false;
            Mission_ShowTravel = Mission_ShowPath = true;
        }
        public Team(XmlNode xml, Map map) {
            XmlNode? xmll = xml.SelectSingleNode("Pos") ?? throw new Exception("Could not locate Team Position node");
            string strLoc = xmll.InnerText;
            try {
                AstronomicalObject? ao = map.GetAOFromLocationString(strLoc);
                if (ao is null) throw new NullReferenceException($"Could not decode Team Position : {xmll.InnerText} : Got null location");
                CurrentPosition = ao;
            }
            catch (NullReferenceException) {
                throw; // This is really bad
            }
            catch {
                // Here we couldn't identify the location. We might be able to rescue this in case it was a missing moon that was regenerated differently.
                // In this case, skip back to the parent planet
                int pos = strLoc.IndexOf('.');
                if (pos == -1) throw; // OK we're totally screwed as this was not a moon
                strLoc = strLoc.Substring(0, pos); // This was a moon, so try the parent planet
                AstronomicalObject? ao = map.GetAOFromLocationString(strLoc);
                if (ao is null) throw new NullReferenceException($"Could not decode Team Position : {xmll.InnerText} : Also could not move back to parent planet. Aborting game load.");
                CurrentPosition = ao;
            }

            Cash = xml.SelectNodeDouble("Cash");

            XmlNode xmls = xml.SelectSingleNode("Soldiers") ?? throw new Exception("Could not find team Soldiers data");
            foreach (XmlNode xs in xmls.ChildNodes) {
                Soldier s = new Soldier(xs, this);
                _Soldiers.Add(s);
            }

            PlayerShip = new Ship(xml.SelectSingleNode("Ship") ?? throw new Exception("Could not find team Ship data"), this);

            // Mission GUI options
            Mission_ShowLabels = (xml.SelectSingleNode("Mission_ShowLabels") != null);
            Mission_ShowStatBars = (xml.SelectSingleNode("Mission_ShowStatBars") != null);
            Mission_ShowTravel = (xml.SelectSingleNode("Mission_ShowTravel") != null);
            Mission_ShowPath = (xml.SelectSingleNode("Mission_ShowPath") != null);
            Mission_ShowEffects = (xml.SelectSingleNode("Mission_ShowEffects") != null);
            Mission_ViewDetection = (xml.SelectSingleNode("Mission_ViewDetection") != null);
            Mission_FastAI = (xml.SelectSingleNode("Mission_FastAI") != null);

            XmlNode xmlr = xml.SelectSingleNode("Relations") ?? throw new Exception("Could not find team Relations data");
            Relations.Clear();
            foreach (XmlNode xr in xmlr.ChildNodes) {
                string strRace = xr.GetAttributeText("Race");
                Race rc = StaticData.GetRaceByName(strRace) ?? throw new Exception($"Found unknown Race : {strRace}");
                int rel = xr.GetAttributeInt("Value");
                Relations.Add(rc, rel);
            }

            XmlNode xmli = xml.SelectSingleNode("Inventory") ?? throw new Exception("Could not find team Inventory data");
            _inventory.Clear();
            foreach (XmlNode xi in xmli.ChildNodes) {
                int count = xi.GetAttributeInt("Count");
                IItem eq = (Utils.LoadItem(xi.FirstChild) ?? throw new Exception("Could not load inventory item!")).Clone();
                if (_inventory.ContainsKey(eq)) _inventory[eq] += count;
                else _inventory.Add(eq, count);
            }

            XmlNode? xMission = xml.SelectSingleNode("Mission");
            if (xMission is not null) {
                if (CurrentPosition is not OrbitalAO missionLocation) {
                    throw new Exception($"Could not load mission: team position '{CurrentPosition.PrintCoordinates()}' is not an orbital body");
                }
                CurrentMission = new Mission(xMission, missionLocation);
                // If it's a tactical mission then insert all participating soldiers
                if (CurrentMission.IsTacticalMission) {
                    foreach (Soldier s in _Soldiers) {
                        if (s.OnMission) CurrentMission.GetOrCreateCurrentLevel().AddSoldierAtCurrentLocation(s);
                    }
                    CurrentMission.SetCreatureTargets();
                }
            }

            // Stats
            PrecursorCoreCount = xml.SelectNodeInt("PrecursorCoreCount", 0);
            SpaceHulkCoreCount = xml.SelectNodeInt("SpaceHulkCoreCount", 0);
            PrecursorCoreRecord = xml.SelectNodeInt("PrecursorCoreRecord", 0);
            SpaceHulkCoreRecord = xml.SelectNodeInt("SpaceHulkCoreRecord", 0);
            CompletedMissions = xml.SelectNodeInt("CompletedMissions", 0);
            ToughestMission = xml.SelectNodeInt("ToughestMission", 0);
        }

        public static Team Empty() => new Team();

        // Save this team to an Xml file
        public void SaveToFile(StreamWriter file) {
            file.WriteLine("<Team>");
            file.WriteLine(" <Pos>" + CurrentPosition.PrintCoordinates() + "</Pos>");
            file.WriteLine(" <Cash>" + Cash.ToString() + "</Cash>");

            file.WriteLine(" <Soldiers>");
            foreach (Soldier s in _Soldiers) {
                s.SaveToFile(file);
            }
            file.WriteLine(" </Soldiers>");

            PlayerShip.SaveToFile(file);

            if (Mission_ShowLabels) file.WriteLine(" <Mission_ShowLabels/>");
            if (Mission_ShowStatBars) file.WriteLine(" <Mission_ShowStatBars/>");
            if (Mission_ShowTravel) file.WriteLine(" <Mission_ShowTravel/>");
            if (Mission_ShowPath) file.WriteLine(" <Mission_ShowPath/>");
            if (Mission_ShowEffects) file.WriteLine(" <Mission_ShowEffects/>");
            if (Mission_ViewDetection) file.WriteLine(" <Mission_ViewDetection/>");
            if (Mission_FastAI) file.WriteLine(" <Mission_FastAI/>");

            file.WriteLine(" <Relations>");
            foreach (Race rc in Relations.Keys) {
                file.WriteLine($"  <Relation Race=\"{rc.Name}\" Value=\"{Relations[rc]}\"/>");
            }
            file.WriteLine(" </Relations>");

            file.WriteLine(" <Inventory>");
            foreach (IItem it in Inventory.Keys) {
                file.WriteLine($"  <Inv Count=\"{Inventory[it]}\">");
                it.SaveToFile(file);
                file.WriteLine("  </Inv>");
            }
            file.WriteLine(" </Inventory>");

            if (CurrentMission != null) CurrentMission.SaveToFile(file);

            // Statistics
            if (SpaceHulkCoreCount > 0) file.WriteLine($" <SpaceHulkCoreCount>{SpaceHulkCoreCount}</SpaceHulkCoreCount>");
            if (PrecursorCoreCount > 0) file.WriteLine($" <PrecursorCoreCount>{PrecursorCoreCount}</PrecursorCoreCount>");
            if (SpaceHulkCoreRecord > 0) file.WriteLine($" <SpaceHulkCoreRecord>{SpaceHulkCoreRecord}</SpaceHulkCoreRecord>");
            if (PrecursorCoreRecord > 0) file.WriteLine($" <PrecursorCoreRecord>{PrecursorCoreRecord}</PrecursorCoreRecord>");
            if (CompletedMissions > 0) file.WriteLine($" <CompletedMissions>{CompletedMissions}</CompletedMissions>");
            if (ToughestMission > 0) file.WriteLine($" <ToughestMission>{ToughestMission}</ToughestMission>");

            file.WriteLine("</Team>");
        }

        public bool CanTravel(AstronomicalObject aoTarget) {
            double dist = AstronomicalObject.CalculateDistance(CurrentPosition, aoTarget);
            if (dist < 0.0) return false; // Error
            double range = PlayerShip.Range;
            return (range >= dist);
        }
        public void SetPosition(AstronomicalObject aoTarget) {
            CurrentPosition = aoTarget;
            foreach (Soldier s in _Soldiers) {
                if (s.IsActive) s.aoLocation = aoTarget;
            }
        }

        public double GetPriceModifier(Race? rc, Star st) {
            // We have not met this race, or it doesn't exist, so impossible to trade
            if (rc is null || !Relations.ContainsKey(rc)) return 100.0;
            // Cost mod based on relations with the owning race
            double mod = Utils.RelationsToCostMod(GetRelations(rc));
            // Unconnected systems are expensive because it's hard to get goods there
            if (!st.TradeRoutes.Any()) mod *= Const.UnconnectedColonyCostMod;
            return mod;
        }
        public double GetLocalPriceModifier() {
            return GetPriceModifier(CurrentPosition.GetSystem().Owner, CurrentPosition.GetSystem());
        }
        public int GetRelations(Race rc) {
            if (rc == null) return 0;
            int exp = Relations.ContainsKey(rc) ? Relations[rc] : rc.BaseAttitude;
            return Utils.ExperienceToRelations(exp);
        }
        public double GetRelationsProgress(Race rc) {
            if (rc == null) return 0;
            int exp = Relations.ContainsKey(rc) ? Relations[rc] : rc.BaseAttitude;
            double fract = Utils.ExperienceToRelationsFraction(exp);
            return fract;
        }
        public int GetRelations(AstronomicalObject ao) {
            if (ao == null) return 0;
            Star sys = ao.GetSystem();
            if (sys.Owner is null) return 0;
            return GetRelations(sys.Owner);
        }
        public void ImproveRelations(Race? rc, int exp, ShowMessageDelegate showMessage, string? worsenReason = null) {
            if (rc == null) return;
            int oldRelations = GetRelations(rc);
            // Get all currently unresearchable techs
            HashSet<IResearchable> oldUnresearchable = UnresearchableItems.ToHashSet();
            if (!Relations.ContainsKey(rc)) {
                Relations.Add(rc, rc.BaseAttitude + exp);
            }
            else Relations[rc] += exp;
            int newRelations = GetRelations(rc);
            if (newRelations > oldRelations) {
                showMessage($"Thanks to your efforts, relations with the {rc.Name} race have improved\nYou are now considered {Utils.RelationsToString(newRelations)}", null);
                IEnumerable<IResearchable> newResearchable = oldUnresearchable.Except(UnresearchableItems);
                if (newResearchable.Any()) {
                    string msg = $"Collaboration with {rc.Name} scientists have made available new technological advances.\n";
                    if (newResearchable.OfType<BaseItemType>().Any()) {
                        msg += $"The following new item research is now available:\n{String.Join("\n", newResearchable.OfType<BaseItemType>().Select(it => it.Name))}\n";
                    }
                    if (newResearchable.OfType<MaterialType>().Any()) {
                        msg += $"The following new material research is now available:\n{String.Join("\n", newResearchable.OfType<MaterialType>().Select(it => it.Name))}";
                    }
                    showMessage(msg, null);
                }
            }
            if (newRelations < oldRelations) {
                string why = worsenReason ?? "your actions";
                showMessage($"Because of {why}, relations with the {rc.Name} race have worsened\nYou are now considered {Utils.RelationsToString(newRelations)}", null);
            }
        }
        public void SetBaselineRelations(Race rc) {
            if (!Relations.ContainsKey(rc)) {
                Relations.Add(rc, rc.BaseAttitude);
            }
        }

        // Add a list of items to the team's inventory if we have space
        public Dictionary<IItem, int> AddItems(Dictionary<IItem, int> dEquip) {
            Dictionary<IItem, int> dRemainder = [];
            foreach (IItem e in dEquip.Keys) {
                int rem = AddItem(e, dEquip[e]);
                if (rem > 0) dRemainder.Add(e, rem);
            }
            return dRemainder;
        }

        // Add a single item, if we can, and return how many were left over
        public int AddItem(IItem? equip, int Count = 1) {
            if (equip is null || Count < 1) return Count;
            int CargoMax = PlayerShip.Type.Capacity;
            int NumToTake;
            if (equip.Mass <= 0) {
                NumToTake = Count;
            }
            else {
                if (CargoMax - CargoMass < equip.Mass) return Count;
                NumToTake = Math.Min((int)Math.Floor((CargoMax - CargoMass) / equip.Mass), Count);
            }
            if (NumToTake < 1) return Count;
            IItem stored = equip.Clone();
            if (_inventory.TryGetValue(stored, out int have)) _inventory[stored] = have + NumToTake;
            else _inventory.Add(stored, NumToTake);
            return Count - NumToTake;
        }

        public int GetSpareBerths() {
            int total = PlayerShip.TotalBerths;
            foreach (Soldier s in _Soldiers) {
                if (s.IsActive) total--;
            }
            return total;
        }
        public void AddSoldier(Soldier merc) {
            if (GetSpareBerths() < 1) throw new Exception("Cannot add soldier: no spare berths");
            _Soldiers.Add(merc);
            merc.PlayerTeam = this;
        }
        public void RemoveSoldier(Soldier s) {
            _Soldiers.Remove(s);
            s.PlayerTeam = null;
        }
        public void SetTeamShip(ShipType st) {
            PlayerShip = new Ship(st);
            PlayerShip.SetOwner(this);
            PlayerShip.AddBuiltEquipmentAutoSlot(StaticData.GetShipEquipmentByName("Fission Core"));
            PlayerShip.AddBuiltEquipmentAutoSlot(StaticData.GetShipWeaponByName("Chain Gun"));
            PlayerShip.AddBuiltEquipmentAutoSlot(StaticData.GetShipEngineByName("Thrusters"));
            PlayerShip.InitialiseForBattle();
        }

        public void SetCurrentMission(Mission? miss) {
            CurrentMission = miss;
        }
        public void CeaseMission() {
            foreach (Soldier s in _Soldiers) {
                s.StopMission();
            }
            CurrentMission = null;
        }
        public void RegisterMissionCompletion(Mission miss) {
            CompletedMissions++;
            if (miss.Diff > ToughestMission) ToughestMission = miss.Diff;
        }
        public void RegisterMissionItem(MissionItem mitem) {
            if (mitem.IsPrecursorCore) {
                PrecursorCoreCount++;
                if (mitem.Level > PrecursorCoreRecord) PrecursorCoreRecord = mitem.Level;
            }
            else if (mitem.IsSpaceHulkCore) {
                SpaceHulkCoreCount++;
                if (mitem.Level > SpaceHulkCoreRecord) SpaceHulkCoreRecord = mitem.Level;
            }
        }

        public void RemoveItemFromStores(IItem? equip, int Count = 1) {
            if (equip is null) return;
            if (!_inventory.ContainsKey(equip)) return;
            if (Count >= _inventory[equip]) _inventory.Remove(equip);
            else _inventory[equip] -= Count;
        }
        public bool RemoveItemFromStoresOrSoldiers(IItem? equip, int Count = 1) {
            if (equip is null) return false;
            if (_inventory.ContainsKey(equip)) {
                if (Count >= _inventory[equip]) {
                    Count -= _inventory[equip];
                    _inventory.Remove(equip);
                    if (Count == 0) return true;
                }
                else {
                    _inventory[equip] -= Count;
                    return true;
                }
            }
            foreach (Soldier s in _Soldiers) {
                if (s.HasItem(equip)) {
                    if (Count >= s.InventoryGrouped[equip]) {
                        int n = s.InventoryGrouped[equip];
                        s.DestroyItem(equip, Count);
                        Count -= n;
                        if (Count == 0) return true;
                    }
                    else {
                        s.DestroyItem(equip, Count);
                        return true;
                    }

                }
            }
            return false;
        }
        public int CountMaterial(MaterialType mat) {
            int count = 0;
            foreach (IItem it in Inventory.Keys) {
                if (it is Material m) {
                    if (m.BaseType == mat) count += Inventory[it];
                }
            }
            foreach (Soldier s in _Soldiers.Where(s => s.IsActive)) {
                foreach (IItem it in s.InventoryGrouped.Keys) {
                    if (it is Material m) {
                        if (m.BaseType == mat) count += s.InventoryGrouped[it];
                    }
                }
            }
            return count;
        }
        public void RemoveMaterial(MaterialType mat, int num) {
            // Remove what we can from ship's inventory
            foreach (IItem it in _inventory.Keys.ToList()) {
                if (it is Material m) {
                    if (m.BaseType == mat) {
                        int left = num - _inventory[it];
                        RemoveItemFromStores(it, num);
                        if (left <= 0) return;
                        num = left;
                    }
                }
            }

            // If there's any left, take it from soldiers
            foreach (Soldier s in _Soldiers.Where(s => s.IsActive)) {
                foreach (IItem it in s.InventoryGrouped.Keys.ToList()) {
                    if (it is Material m) {
                        if (m.BaseType == mat) {
                            int left = num - s.InventoryGrouped[it];
                            s.DestroyItem(it, num);
                            if (left <= 0) return;
                            num = left;
                        }
                    }
                }
            }

            // If there's any left, error
            throw new Exception("Couldn't delete materials from Team - insufficient avaialble");
        }
        public int CountItems(IItem itFind) {
            int count = 0;
            if (Inventory.ContainsKey(itFind)) count += Inventory[itFind];
            foreach (Soldier s in _Soldiers.Where(s => s.IsActive)) {
                if (s.InventoryGrouped.ContainsKey(itFind)) count += s.InventoryGrouped[itFind];
            }
            return count;
        }
        public int CountItemsInStores(IItem itFind) {
            if (Inventory.ContainsKey(itFind)) return Inventory[itFind];
            return 0;
        }
        public IEnumerable<IResearchable> UnresearchableItems {
            get => GetItemsByResearchable(false);
        }
        public IEnumerable<IResearchable> ResearchableItems {
            get => GetItemsByResearchable(true);
        }
        private List<IResearchable> GetItemsByResearchable(bool bResearchable) {
            List<IResearchable> items = [];
            Race humanRace = StaticData.HumanRace;
            foreach (BaseItemType it in StaticData.ResearchableBaseItems) {
                if (humanRace.HasResearched(it)) continue;
                if (it.Requirements?.TeamMeetsBasicRequirements(this) == bResearchable) {
                    items.Add(it);
                }
            }
            foreach (MaterialType mat in StaticData.ResearchableMaterialTypes) {
                if (humanRace.HasResearched(mat)) continue;
                if (mat.Requirements?.TeamMeetsBasicRequirements(this) == bResearchable) {
                    items.Add(mat);
                }
            }
            return items;
        }
        public bool HasSpaceHulkCore {
            get {
                foreach (IItem it in Inventory.Keys) {
                    if (it is MissionItem m && m.IsSpaceHulkCore) return true;
                }
                foreach (Soldier s in _Soldiers.Where(s => s.IsActive)) {
                    foreach (IItem it in s.InventoryGrouped.Keys) {
                        if (it is MissionItem m && m.IsSpaceHulkCore) return true;
                    }
                }
                return false;
            }
        }
        public bool HasPrecursorCore {
            get {
                foreach (IItem it in Inventory.Keys) {
                    if (it is MissionItem m && m.IsPrecursorCore) return true;
                }
                foreach (Soldier s in _Soldiers.Where(s => s.IsActive)) {
                    foreach (IItem it in s.InventoryGrouped.Keys) {
                        if (it is MissionItem m && m.IsPrecursorCore) return true;
                    }
                }
                return false;
            }
        }

        // Skill stuff
        public bool HasSkill(Soldier.UtilitySkill sk) {
            foreach (Soldier s in _Soldiers.Where(s => s.IsActive)) {
                if (s.GetUtilityLevel(sk) > 0) return true;
            }
            return false;
        }
        public int MaxSkillLevel(Soldier.UtilitySkill sk) {
            int lvl = 0;
            foreach (Soldier s in _Soldiers.Where(s => s.IsActive)) {
                if (s.GetUtilityLevel(sk) > lvl) lvl = s.GetUtilityLevel(sk);
            }
            return lvl;
        }
        public Soldier MaxSkillSoldier(Soldier.UtilitySkill sk) {
            Soldier? sbest = null;
            foreach (Soldier s in _Soldiers.Where(s => s.IsActive)) {
                if (sbest is null || s.GetUtilityLevel(sk) > sbest.GetUtilityLevel(sk)) sbest = s;
            }
            if (sbest is null) throw new Exception($"Couldn't find any active soldier (needed for skill {sk})");
            return sbest!;
        }
        public int GetMaxSkillByItemType(ItemType newType) {
            if (newType is ArmourType) return MaxSkillLevel(Soldier.UtilitySkill.Armoursmith);
            else if (newType is WeaponType) {
                if (((WeaponType)newType).IsMeleeWeapon) return MaxSkillLevel(Soldier.UtilitySkill.Bladesmith);
                else return MaxSkillLevel(Soldier.UtilitySkill.Gunsmith);
            }
            if (newType.Source == ItemType.ItemSource.Medlab) return MaxSkillLevel(Soldier.UtilitySkill.Medic);
            else if (newType.Source == ItemType.ItemSource.Workshop) return MaxSkillLevel(Soldier.UtilitySkill.Engineer);
            throw new Exception("Unknown skill required in item construction: " + newType.Source.ToString());
        }
        public Soldier GetSoldierWithMaxSkillByItemType(ItemType newType) {
            if (newType is ArmourType) return MaxSkillSoldier(Soldier.UtilitySkill.Armoursmith);
            else if (newType is WeaponType) {
                if (((WeaponType)newType).IsMeleeWeapon) return MaxSkillSoldier(Soldier.UtilitySkill.Bladesmith);
                else return MaxSkillSoldier(Soldier.UtilitySkill.Gunsmith);
            }
            if (newType.Source == ItemType.ItemSource.Medlab) return MaxSkillSoldier(Soldier.UtilitySkill.Medic);
            else if (newType.Source == ItemType.ItemSource.Workshop) return MaxSkillSoldier(Soldier.UtilitySkill.Engineer);
            throw new Exception("Unknown skill required in item construction: " + newType.Source.ToString());
        }
        public int GetMaxSkillByItem(IItem it) {
            if (it is Armour) return MaxSkillLevel(Soldier.UtilitySkill.Armoursmith);
            else if (it is Weapon wp) {
                if (wp.Type.IsMeleeWeapon) return MaxSkillLevel(Soldier.UtilitySkill.Bladesmith);
                else return MaxSkillLevel(Soldier.UtilitySkill.Gunsmith);
            }
            if (it is Equipment eq) {
                if (eq.BaseType.Source == ItemType.ItemSource.Medlab) return MaxSkillLevel(Soldier.UtilitySkill.Medic);
                else if (eq.BaseType.Source == ItemType.ItemSource.Workshop) return MaxSkillLevel(Soldier.UtilitySkill.Engineer);
            }
            throw new Exception("Unknown skill required in item construction: " + it.ToString());
        }
        public Soldier GetSoldierWithMaxSkillByItem(IItem it) {
            if (it is Armour) return MaxSkillSoldier(Soldier.UtilitySkill.Armoursmith);
            else if (it is Weapon wp) {
                if (wp.Type.IsMeleeWeapon) return MaxSkillSoldier(Soldier.UtilitySkill.Bladesmith);
                else return MaxSkillSoldier(Soldier.UtilitySkill.Gunsmith);
            }
            if (it is Equipment eq) {
                if (eq.BaseType.Source == ItemType.ItemSource.Medlab) return MaxSkillSoldier(Soldier.UtilitySkill.Medic);
                else if (eq.BaseType.Source == ItemType.ItemSource.Workshop) return MaxSkillSoldier(Soldier.UtilitySkill.Engineer);
            }
            throw new Exception("Unknown skill required in item construction: " + it.ToString());
        }
        public int MaximumSoldierLevel => _Soldiers.Where(s => s.IsActive)?.MaxBy(s => s.Level)?.Level ?? 0;

        // Utility
        public readonly record struct HeldItem(IItem Item, Soldier? Soldier, bool Equipped, int Count);

        public readonly record struct ShipPurchaseQuote(double Cost, double SalvageValue, bool IsDowngrade);
        public enum ShipPurchaseResult { Purchased, NullShip, SameShip, CannotAfford, SpendFailed }
        public ShipPurchaseQuote GetShipPurchaseQuote(Colony colony, ShipType st, double priceMod) {
            double salvageValue = Math.Round(PlayerShip.CalculateSalvageValue(), 2);
            double cost = Math.Round((st.Cost * priceMod) - salvageValue, 2);
            return new ShipPurchaseQuote(cost, salvageValue, PlayerShip.Type.Cost > st.Cost);
        }
        public ShipPurchaseResult TryPurchaseShip(Colony colony, ShipType? st, double priceMod) {
            if (st is null) return ShipPurchaseResult.NullShip;
            if (st == PlayerShip.Type) return ShipPurchaseResult.SameShip;
            ShipPurchaseQuote quote = GetShipPurchaseQuote(colony, st, priceMod);
            if (quote.Cost > 0 && quote.Cost > Cash) return ShipPurchaseResult.CannotAfford;
            if (quote.Cost > 0 && !TrySpend(quote.Cost)) return ShipPurchaseResult.SpendFailed;
            SetTeamShip(st);
            if (quote.Cost < 0) AddCash(-quote.Cost);
            return ShipPurchaseResult.Purchased;
        }
        public void SellItems(IEnumerable<HeldItem> items, bool sellAll, double totalValue) {
            foreach (HeldItem tp in items) {
                IItem eq = tp.Item;
                if (tp.Soldier is null) RemoveItemFromStores(eq, sellAll ? tp.Count : 1);
                else {
                    if (tp.Equipped) tp.Soldier.Unequip(eq as IEquippable);
                    tp.Soldier.DestroyItem(eq, sellAll ? tp.Count : 1);
                }
            }
            AddCash(totalValue);
        }
        public bool TryDismantleItems(Colony colony, IEnumerable<HeldItem> items, bool completeBatch, out int count, out Dictionary<IItem, int> remains) {
            remains = new Dictionary<IItem, int>();
            count = 0;
            int lvl = colony.FoundryLevel(this);
            foreach (HeldItem tp in items) {
                if (tp.Item is not IEquippable eqp) return false;
                Dictionary<IItem, int> dr = Utils.DismantleEquipment(eqp, lvl);
                foreach (IItem it in dr.Keys) {
                    if (remains.ContainsKey(it)) remains[it] += dr[it];
                    else remains.Add(it, dr[it]);
                }
                if (tp.Soldier is null) RemoveItemFromStores(tp.Item);
                else {
                    if (tp.Equipped) tp.Soldier.Unequip(eqp);
                    tp.Soldier.DestroyItem(tp.Item);
                }
                count++;
            }
            if (!completeBatch) return false;
            if (count == 0) return true;
            foreach (IItem r in remains.Keys) {
                AddItem(r, remains[r]);
            }
            return true;
        }
        public bool TryDonateCash(Race rc, int amount, ShowMessageDelegate showMessage) {
            if (!TrySpend(amount)) return false;
            int exp = (int)((double)amount * Const.CashRelationsFactor);
            ImproveRelations(rc, exp, showMessage);
            return true;
        }
        public void DonateCore(Race rc, MissionItem core, bool spaceHulk, ShowMessageDelegate showMessage) {
            int exp = core.Level * (spaceHulk ? Const.SpaceHulkCoreExpScale : Const.PrecursorCoreExpScale);
            ImproveRelations(rc, exp, showMessage);
            RemoveItemFromStoresOrSoldiers(core);
        }
        public enum ForgetSkillResult { Forgotten, NoSkill, CannotAfford, SpendFailed }
        public ForgetSkillResult TryForgetUtilitySkill(Soldier s, Soldier.UtilitySkill sk) {
            if (s.GetRawUtilityLevel(sk) == 0) return ForgetSkillResult.NoSkill;
            if (s.TrainingCost > Cash) return ForgetSkillResult.CannotAfford;
            if (!TrySpend(s.TrainingCost)) return ForgetSkillResult.SpendFailed;
            s.AddUtilitySkill(sk, -1);
            s.AddUtilitySkill(Soldier.UtilitySkill.Unspent, 1);
            s.IncreaseTrainingCost();
            return ForgetSkillResult.Forgotten;
        }

        public int CountBuildable(ItemType thisItem) {
            int count = 999;
            foreach (MaterialType mat in thisItem.Materials.Keys) {
                int req = thisItem.Materials[mat];
                int num = CountMaterial(mat);
                int amount = num / req;
                if (amount < count) count = amount;
            }
            return count;
        }
        public Dictionary<MaterialType, int> GetMissingMaterials(IReadOnlyDictionary<MaterialType, int> mats) {
            Dictionary<MaterialType, int> missing = new();
            foreach (MaterialType mt in mats.Keys) {
                int num = mats[mt];
                int count = CountMaterial(mt);
                if (count < num) missing.Add(mt, count);
            }
            return missing;
        }
        public sealed class ConstructionJob {
            public required ItemType Type { get; init; }
            public required Dictionary<MaterialType, int> Materials { get; init; }
            public MaterialType? ArmourMaterial { get; init; }
            public required Soldier Crafter { get; init; }
            public int Skill { get; init; }
            public int AIBoost { get; init; }
            public int TotalSkill => Skill + AIBoost;
            public double Chance { get; init; }
        }
        public enum PrepareConstructionResult { Ready, NoSkill, ArmourMaterialTooWeak }
        public PrepareConstructionResult TryPrepareConstruction(ItemType newType, Dictionary<MaterialType, int> mats, MaterialType? armourMat, out ConstructionJob? job) {
            job = null;
            if (newType is ArmourType at && armourMat is not null && armourMat.MaxLevel < at.MinMatLvl) {
                return PrepareConstructionResult.ArmourMaterialTooWeak;
            }
            int maxlev = GetMaxSkillByItemType(newType);
            if (maxlev == 0) return PrepareConstructionResult.NoSkill;
            int aiboost = PlayerShip.AIBoost;
            Soldier s = GetSoldierWithMaxSkillByItemType(newType);
            int TotalSkill = maxlev + aiboost;
            IEquippable preview = newType switch {
                ArmourType at2 => new Armour(at2, armourMat!, 0),
                WeaponType wt => new Weapon(wt, 0),
                _ => new Equipment(newType)
            };
            job = new ConstructionJob {
                Type = newType,
                Materials = mats,
                ArmourMaterial = armourMat,
                Crafter = s,
                Skill = maxlev,
                AIBoost = aiboost,
                Chance = Utils.ConstructionChance(preview.BuildDiff, TotalSkill)
            };
            return PrepareConstructionResult.Ready;
        }
        public IEquippable? ExecuteConstruction(ConstructionJob job) {
            foreach (KeyValuePair<MaterialType, int> tp in job.Materials) {
                RemoveMaterial(tp.Key, tp.Value);
            }

            IEquippable newItem = job.Type switch {
                ArmourType at2 => new Armour(at2, job.ArmourMaterial!, 0),
                WeaponType wt => new Weapon(wt, 0),
                _ => new Equipment(job.Type)
            };

            Random rnd = new Random();
            double r = rnd.NextDouble() * 100.0;
            if (r > job.Chance) return null;

            if (Const.AllowFabricationOfHigherLevelItems && (job.Type is ArmourType || job.Type is WeaponType)) {
                int lvl = 1;
                do {
                    if (job.Type is ArmourType && job.ArmourMaterial != null && lvl > job.ArmourMaterial.MaxLevel) break;
                    IEquippable upgradedItem = job.Type switch {
                        ArmourType at2 => new Armour(at2, job.ArmourMaterial!, lvl),
                        WeaponType wt => new Weapon(wt, lvl),
                        _ => throw new Exception($"Illegal item type in fabrication level enhancement: {job.Type}")
                    };
                    double ugChance = Utils.ConstructionChance(upgradedItem.BuildDiff, job.TotalSkill);
                    double ugRand = rnd.NextDouble() * 100.0;
                    if (ugRand > ugChance) break;
                    newItem = upgradedItem;
                    lvl++;
                } while (lvl < 4);
            }

            return newItem;
        }
        public Dictionary<IItem, int> DismantleHeldItem(Soldier? s, IEquippable eq, bool bEquipped) {
            int maxlev = GetMaxSkillByItem(eq);
            int aiboost = PlayerShip.AIBoost;
            Dictionary<IItem, int> dRemains = Utils.DismantleEquipment(eq, maxlev + aiboost);
            if (s is null) {
                RemoveItemFromStores(eq);
            }
            else {
                if (bEquipped) s.Unequip(eq);
                s.DestroyItem(eq);
            }
            foreach (IItem r in dRemains.Keys) {
                AddItem(r, dRemains[r]);
            }
            return dRemains;
        }
        public int DismantleHeldItems(IEnumerable<(Soldier? Soldier, IItem Item, bool Equipped)> items, out Dictionary<IItem, int> dTotalRemains) {
            int noskill = 0;
            dTotalRemains = new();
            foreach ((Soldier? s, IItem it, bool bEquipped) in items) {
                if (it is not IEquippable eq) continue;
                int count = 0;
                if (s is null) {
                    count = CountItemsInStores(eq);
                }
                else {
                    if (bEquipped) count = 1;
                    else count = s.CountItem(it);
                }
                int maxlev = GetMaxSkillByItem(it);
                if (maxlev == 0) { noskill++; continue; }
                int aiboost = PlayerShip.AIBoost;
                Dictionary<IItem, int> dRemains = Utils.DismantleEquipment(eq, maxlev + aiboost, count);
                foreach (IItem rem in dRemains.Keys) {
                    dTotalRemains.TryAdd(rem, 0);
                    dTotalRemains[rem] += dRemains[rem];
                }
                if (s is null) {
                    RemoveItemFromStores(eq, count);
                }
                else {
                    if (bEquipped) s.Unequip(eq);
                    s.DestroyItem(eq, count);
                }
            }
            foreach (IItem r in dTotalRemains.Keys) {
                AddItem(r, dTotalRemains[r]);
            }
            return noskill;
        }

        public static double GetUpgradeCost(IEquippable item, double priceMod) => item.UpgradeCost * priceMod;
        public static double GetUpgradeSuccessChance(IEquippable eq, int skill, int aiboost) {
            IEquippable newItem = eq switch {
                Armour ar => new Armour(ar.Type, ar.Material, ar.Level + 1),
                Weapon wp => new Weapon(wp.Type, wp.Level + 1),
                _ => throw new Exception("Cannot upgrade this type!")
            };
            double ItemLevel = newItem.BuildDiff - 1; // Easier to upgrade to this level than it is to build it anew, hence -1
            double TotalSkill = skill + aiboost;
            return Utils.ConstructionChance(ItemLevel, TotalSkill);
        }
        public readonly record struct ItemUpgradeResult(IEquippable? NewItem, bool Destroyed, int NewLevel, bool SpendFailed);
        public ItemUpgradeResult TryUpgradeItem(IEquippable item, double upgradeCost, double successChance) {
            if (!TrySpend(upgradeCost)) return new ItemUpgradeResult(null, false, item.Level, true);
            Random rand = new Random();
            double r = rand.NextDouble() * 100d;
            int iNewLevel = item.Level;
            if (r <= successChance) iNewLevel++;
            else iNewLevel -= (int)Math.Floor((r - successChance) / 15d);
            IEquippable? newItem = null;
            if (iNewLevel >= 0) {
                if (item is Armour) newItem = new Armour(item, iNewLevel);
                else newItem = new Weapon(item, iNewLevel);
            }
            return new ItemUpgradeResult(newItem, iNewLevel < 0, iNewLevel, false);
        }
        public static double GetModifySuccessChance(Weapon wp, int skill1, int skill2, int aiboost) {
            double successChance = 0.75 - 0.05 * (wp.Level * 4 - (skill1 + skill2 + aiboost * 2)) - 0.03 * (wp.BaseType.Requirements?.MinLevel ?? 1);
            if (successChance > 0.99) successChance = 0.99;
            if (successChance < 0.0) successChance = 0.0;
            return successChance;
        }
        public static double GetModifyCost(Weapon wp, WeaponMod mod, double priceMod) {
            return (wp.UnmodifiedCost * mod.CostMod * Math.Sqrt(wp.Type.Shots) + Const.ModificationCost) * priceMod;
        }
        public readonly record struct WeaponModifyResult(IEquippable? NewItem, bool Destroyed, int NewLevel, bool Succeeded, bool SpendFailed);
        public WeaponModifyResult TryModifyWeapon(Weapon weapon, WeaponMod mod, double modifyCost, double successChance) {
            if (!TrySpend(modifyCost)) return new WeaponModifyResult(null, false, weapon.Level, false, true);
            Random rand = new Random();
            double r = rand.NextDouble();
            if (r <= successChance) {
                Weapon newItem = new Weapon(weapon);
                newItem.SetModifier(mod);
                return new WeaponModifyResult(newItem, false, weapon.Level, true, false);
            }
            int iNewLevel = weapon.Level - (int)Math.Floor((r - successChance) / 0.35);
            IEquippable? damaged = null;
            if (iNewLevel >= 0) {
                damaged = new Weapon(weapon, iNewLevel);
            }
            return new WeaponModifyResult(damaged, iNewLevel < 0, iNewLevel, false, false);
        }

        public bool CanDismissSoldier() => SoldierCount > 1;
        public bool TryMoveStoreItemToSoldier(Soldier s, IItem eq, int count = 1) {
            if (!_inventory.ContainsKey(eq)) return false;
            s.AddItem(eq, count);
            RemoveItemFromStores(eq, count);
            return true;
        }
        public sealed class SpecialSaleOptions {
            public bool Weapons { get; init; }
            public bool Armour { get; init; }
            public bool Equipment { get; init; }
            public bool Materials { get; init; }
            public bool IncludeSoldierInventory { get; init; }
            public int MaxLevel { get; init; }
        }
        public (int Count, double Proceeds) QuoteSpecialSale(Colony colony, SpecialSaleOptions options) {
            Dictionary<IItem, int> inv = new Dictionary<IItem, int>(Inventory);
            if (options.IncludeSoldierInventory) {
                foreach (Soldier s in SoldiersRO) {
                    if (s.aoLocation == colony.Location) {
                        foreach ((IItem it, int quantity) in s.InventoryGrouped) {
                            int invQ = quantity;
                            if (s.Loadout.TryGetValue(it, out int loq)) invQ -= loq;
                            invQ -= s.CountUtilityLoadout(it);
                            if (invQ <= 0) continue;
                            if (inv.ContainsKey(it)) inv[it] += invQ;
                            else inv.Add(it, invQ);
                        }
                    }
                }
            }
            int count = 0;
            double proceeds = 0d;
            double costMod = Const.SellDiscount * colony.CostModifier / GetPriceModifier(colony.Owner, colony.Location.GetSystem());
            foreach ((IItem it, int quantity) in inv) {
                if (!SpecialSaleIncludes(it, options)) continue;
                count += quantity;
                proceeds += it.Cost * quantity * costMod;
            }
            return (count, proceeds);
        }
        public void CompleteSpecialSale(Colony colony, SpecialSaleOptions options, double proceeds) {
            if (options.IncludeSoldierInventory) {
                foreach (Soldier s in SoldiersRO) {
                    if (s.aoLocation == colony.Location) {
                        Dictionary<IItem, int> sinv = new Dictionary<IItem, int>(s.InventoryGrouped);
                        foreach ((IItem it, int quantity) in sinv) {
                            if (!SpecialSaleIncludes(it, options)) continue;
                            int invQ = quantity;
                            if (s.Loadout.TryGetValue(it, out int loq)) invQ -= loq;
                            invQ -= s.CountUtilityLoadout(it);
                            if (invQ <= 0) continue;
                            s.DestroyItem(it, invQ);
                        }
                    }
                }
            }
            Dictionary<IItem, int> inv = new Dictionary<IItem, int>(Inventory);
            foreach ((IItem it, int quantity) in inv) {
                if (!SpecialSaleIncludes(it, options)) continue;
                RemoveItemFromStores(it, quantity);
            }
            AddCash(proceeds);
        }
        private static bool SpecialSaleIncludes(IItem it, SpecialSaleOptions options) {
            if (it is Corpse || it is MissionItem) return false;
            if (it is Weapon && !options.Weapons) return false;
            if (it is Armour && !options.Armour) return false;
            if (it is Equipment && !options.Equipment) return false;
            if (it is Material && !options.Materials) return false;
            if (it is Armour ar && ar.Level > options.MaxLevel) return false;
            if (it is Weapon wp && wp.Level > options.MaxLevel) return false;
            return true;
        }

        public void ShowStatistics(ShowMessageDelegate showMessage) {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Team Statistics");
            sb.AppendLine($"Completed Missions : {CompletedMissions}");
            if (ToughestMission > 0) sb.AppendLine($"Toughest Mission : Level {ToughestMission}");
            if (SpaceHulkCoreCount > 0) sb.AppendLine($"SpaceHulk Cores Found : {SpaceHulkCoreCount}");
            if (SpaceHulkCoreRecord > 0) sb.AppendLine($"Highest Difficulty SpaceHulk Core : {SpaceHulkCoreRecord}");
            if (PrecursorCoreCount > 0) sb.AppendLine($"Precursor Cores Found : {PrecursorCoreCount}");
            if (PrecursorCoreRecord > 0) sb.AppendLine($"Highest Difficulty Precursor Core : {PrecursorCoreRecord}");
            showMessage(sb.ToString(), null);
        }
    }
}