using SpaceMercs;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Text;
using System.Xml;

namespace UnitTests {
    public class TestSoldierInventory {
        private Race humanRace = null!;
        private ItemType medikit = null!;
        private ItemType grenade = null!;
        private ItemType medsystem = null!;
        private WeaponType pistol = null!;
        private ArmourType helmet = null!;
        private ArmourType chestplate = null!;
        private MaterialType fabric = null!;

        [SetUp]
        public void Setup() {
            Assert.IsTrue(StaticData.LoadAll());
            humanRace = StaticData.GetRaceByName("Human") ?? throw new Exception("Could not find Human Race");
            medikit = StaticData.GetItemTypeByName("Medikit") ?? throw new Exception("Could not find Medikit");
            grenade = StaticData.GetItemTypeByName("Frag Grenade") ?? throw new Exception("Could not find Frag Grenade");
            medsystem = StaticData.GetItemTypeByName("Medsystem") ?? throw new Exception("Could not find Medsystem");
            pistol = StaticData.GetWeaponTypeByName("Pistol") ?? throw new Exception("Could not find Pistol");
            helmet = StaticData.GetArmourTypeByName("Military Helmet") ?? throw new Exception("Could not find Military Helmet");
            chestplate = StaticData.GetArmourTypeByName("Chestplate") ?? throw new Exception("Could not find Chestplate");
            fabric = StaticData.GetMaterialTypeByName("Fabric") ?? throw new Exception("Could not find Fabric");
            Assert.True(medikit.ItemEffect?.SingleUse ?? false, "Medikit is expected to be single-use");
            Assert.False(medsystem.ItemEffect?.SingleUse ?? false, "Medsystem is expected to be reusable");
            Assert.Greater(medsystem.ItemEffect?.Recharge ?? 0, 0, "Medsystem is expected to recharge");
        }

        private Soldier MakeSoldier(string name = "Bob", int level = 1) {
            return new Soldier(name, humanRace, 10, 10, 10, 10, 10, GenderType.Male, level, 0);
        }

        private static Soldier RoundTrip(Soldier s, Team? team = null) {
            using MemoryStream stream = new MemoryStream();
            using StreamWriter sw = new StreamWriter(stream);
            s.SaveToFile(sw);
            sw.Flush();
            stream.Position = 0;
            XmlDocument xml = new XmlDocument();
            string doc = Encoding.UTF8.GetString(stream.ToArray());
            xml.LoadXml(doc);
            return new Soldier(xml.DocumentElement!, team);
        }

        private static void UseReadyItem(Soldier s, ItemType type) {
            Equipment eq = s.UtilitySlots.OfType<Equipment>().First(e => e.BaseType == type && e.Recharge == 0);
            s.UseItem(eq);
        }

        private static void EndTurn(Soldier s) {
            s.EndOfTurn((_, _, _, _) => { }, _ => { }, _ => { }, (_, _) => { }, (_, _, _, _) => { });
        }

        private static (int Stacks, int Ready, int Recharging) CountByRecharge(Soldier s, ItemType type) {
            int stacks = 0, ready = 0, recharging = 0;
            foreach (KeyValuePair<IItem, int> kvp in s.InventoryGrouped) {
                if (kvp.Key is not Equipment eq || eq.BaseType != type) continue;
                stacks++;
                if (eq.Recharge > 0) recharging += kvp.Value;
                else ready += kvp.Value;
            }
            foreach (Equipment? util in s.UtilitySlots) {
                if (util is null || util.BaseType != type) continue;
                stacks++;
                if (util.Recharge > 0) recharging++;
                else ready++;
            }
            return (stacks, ready, recharging);
        }

        private static Equipment EquipFromInventory(Soldier s, ItemType type) {
            Equipment eq = s.InventoryGrouped.Keys.OfType<Equipment>().First(e => e.BaseType == type);
            Assert.True(s.Equip(eq));
            return eq;
        }

        private static ItemType MakeSkillGatedItem() {
            XmlDocument xml = new XmlDocument();
            xml.LoadXml("""
                <ItemType Name="Test Lockpick">
                  <Mass>0.1</Mass>
                  <Cost>1</Cost>
                  <Desc>Test</Desc>
                  <ItemEffect Name="Pick">
                    <Skill Required="true">Engineer</Skill>
                    <Effect>
                      <Damage Type="Physical">0</Damage>
                    </Effect>
                  </ItemEffect>
                </ItemType>
                """);
            return new ItemType(xml.DocumentElement!);
        }

        #region Adding and stacking

        [Test]
        public void AddItem_DistinctInstancesOfSameType_Stack() {
            Soldier s = MakeSoldier();
            s.AddItem(new Equipment(medikit));
            s.AddItem(new Equipment(medikit));
            ReadOnlyDictionary<IItem, int> grouped = s.InventoryGrouped;
            Assert.AreEqual(1, grouped.Count);
            Assert.AreEqual(2, grouped.Values.Single());
        }

        [Test]
        public void AddItem_DistinctInstancesOfDifferentTypes_DoNotStack() {
            Soldier s = MakeSoldier();
            s.AddItem(new Equipment(medikit));
            s.AddItem(new Equipment(grenade));
            Assert.AreEqual(2, s.InventoryGrouped.Count);
            Assert.AreEqual(1, s.CountItem(new Equipment(medikit)));
            Assert.AreEqual(1, s.CountItem(new Equipment(grenade)));
        }

        [Test]
        public void AddItem_TwoTypes_StackSeparately() {
            Soldier s = MakeSoldier();
            Equipment kit = new Equipment(medikit);
            Equipment nade = new Equipment(grenade);
            s.AddItem(kit);
            s.AddItem(nade);
            s.AddItem(kit);
            s.AddItem(nade);
            s.AddItem(kit);
            ReadOnlyDictionary<IItem, int> grouped = s.InventoryGrouped;
            Assert.AreEqual(2, grouped.Count);
            Assert.AreEqual(3, s.CountItem(kit));
            Assert.AreEqual(2, s.CountItem(nade));
        }

        [Test]
        public void AddItem_CountZeroOrNegative_IsNoOp() {
            Soldier s = MakeSoldier();
            Equipment eq = new Equipment(medikit);
            s.AddItem(eq, 0);
            s.AddItem(eq, -3);
            Assert.AreEqual(0, s.InventoryGrouped.Count);
            Assert.False(s.HasItem(eq));
        }

        [Test]
        public void HasItem_EqualInstanceNotInList_Matches() {
            Soldier s = MakeSoldier();
            s.AddItem(new Equipment(medikit), 3);
            Equipment lookup = new Equipment(medikit);
            Assert.True(s.HasItem(lookup));
            Assert.AreEqual(3, s.CountItem(lookup));
            Assert.False(s.HasItem(new Equipment(grenade)));
            Assert.AreEqual(0, s.CountItem(new Equipment(grenade)));
        }

        [Test]
        public void AddItem_WithCount_Stacks() {
            Soldier s = MakeSoldier();
            Equipment eq = new Equipment(medikit);
            s.AddItem(eq, 4);
            Assert.AreEqual(4, s.CountItem(eq));
            Assert.AreEqual(1, s.InventoryGrouped.Count);
        }

        #endregion

        #region Use / recharge

        [Test]
        public void UseItem_SingleUseTwoDistinctInstances_ConsumesOnlyOne() {
            Soldier s = MakeSoldier();
            s.AddItem(new Equipment(medikit));
            s.AddItem(new Equipment(medikit));
            EquipFromInventory(s, medikit);
            UseReadyItem(s, medikit);
            Assert.AreEqual(1, s.CountItem(new Equipment(medikit)));
            Assert.IsNull(s.UtilitySlots[0]);
            Assert.AreEqual(0, CountByRecharge(s, medikit).Recharging);
        }

        [Test]
        public void UseItem_SingleUseAddedWithCount_ConsumesOnlyOne() {
            Soldier s = MakeSoldier();
            s.AddItem(new Equipment(medikit), 2);
            EquipFromInventory(s, medikit);
            UseReadyItem(s, medikit);
            Assert.AreEqual(1, s.CountItem(new Equipment(medikit)));
            Assert.IsNull(s.UtilitySlots[0]);
        }

        [Test]
        public void UseItem_RechargeableTwoDistinctInstances_OnlyUsedInstanceRecharges() {
            Soldier s = MakeSoldier(level: 5);
            s.AddItem(new Equipment(medsystem));
            s.AddItem(new Equipment(medsystem));
            EquipFromInventory(s, medsystem);
            EquipFromInventory(s, medsystem);
            UseReadyItem(s, medsystem);

            (int stacks, int ready, int recharging) = CountByRecharge(s, medsystem);
            Assert.AreEqual(1, ready, "one medsystem should still be ready");
            Assert.AreEqual(1, recharging, "only the used medsystem should be recharging");
            Assert.AreEqual(2, stacks, "ready and recharging copies should be separate stacks");
            Assert.AreEqual(medsystem.ItemEffect!.Recharge, s.UtilitySlots.OfType<Equipment>().Single(e => e.Recharge > 0).Recharge);
        }

        [Test]
        public void UseItem_RechargeableAddedWithCount_OnlyOneRecharges() {
            Soldier s = MakeSoldier();
            s.AddItem(new Equipment(medsystem), 2);
            EquipFromInventory(s, medsystem);
            UseReadyItem(s, medsystem);

            (int stacks, int ready, int recharging) = CountByRecharge(s, medsystem);
            Assert.AreEqual(1, ready, "backpack copy should still be ready");
            Assert.AreEqual(1, recharging, "only the slotted copy should be recharging");
            Assert.AreEqual(2, ready + recharging);
            Assert.AreEqual(2, stacks, "ready and recharging copies should be separate stacks");
        }

        [Test]
        public void UseItem_BackpackCopy_IsIgnored() {
            Soldier s = MakeSoldier();
            s.AddItem(new Equipment(medikit), 2);
            IItem groupedKey = s.InventoryGrouped.Keys.OfType<Equipment>().Single(e => e.BaseType == medikit);
            s.UseItem((IEquippable)groupedKey);
            Assert.AreEqual(2, s.CountItem(new Equipment(medikit)));
            Assert.IsNull(s.UtilitySlots[0]);
        }

        [Test]
        public void EndOfTurn_TwoRechargingDistinctInstances_EachLosesOneCharge() {
            Soldier s = MakeSoldier(level: 5);
            s.AddItem(new Equipment(medsystem));
            s.AddItem(new Equipment(medsystem));
            EquipFromInventory(s, medsystem);
            EquipFromInventory(s, medsystem);
            UseReadyItem(s, medsystem);
            UseReadyItem(s, medsystem);
            int cooldown = medsystem.ItemEffect!.Recharge;
            EndTurn(s);
            foreach (Equipment eq in s.UtilitySlots.OfType<Equipment>()) {
                Assert.AreEqual(cooldown - 1, eq.Recharge);
            }
            Assert.AreEqual(2, CountByRecharge(s, medsystem).Recharging);
        }

        [Test]
        public void EndOfTurn_RechargeableAddedWithCount_CooldownDropsByOneNotByStackSize() {
            Soldier s = MakeSoldier(level: 13);
            s.AddItem(new Equipment(medsystem), 3);
            EquipFromInventory(s, medsystem);
            EquipFromInventory(s, medsystem);
            EquipFromInventory(s, medsystem);
            UseReadyItem(s, medsystem);
            UseReadyItem(s, medsystem);
            UseReadyItem(s, medsystem);
            int cooldown = medsystem.ItemEffect!.Recharge;
            EndTurn(s);
            foreach (Equipment eq in s.UtilitySlots.OfType<Equipment>()) {
                Assert.AreEqual(cooldown - 1, eq.Recharge, "each slotted copy should tick once per turn");
            }
            (_, _, int recharging) = CountByRecharge(s, medsystem);
            Assert.AreEqual(3, recharging);
        }

        [Test]
        public void StopMission_ClearsRechargeOnSlottedEquipment() {
            Soldier s = MakeSoldier();
            s.AddItem(new Equipment(medsystem));
            EquipFromInventory(s, medsystem);
            UseReadyItem(s, medsystem);
            Assert.Greater(CountByRecharge(s, medsystem).Recharging, 0);
            s.StopMission();
            Assert.AreEqual(0, CountByRecharge(s, medsystem).Recharging);
            Assert.AreEqual(0, s.UtilitySlots.OfType<Equipment>().Single(e => e.BaseType == medsystem).Recharge);
        }

        #endregion

        #region Destroy / remove / drop

        [Test]
        public void DestroyItem_PartialCount() {
            Soldier s = MakeSoldier();
            Equipment eq = new Equipment(medikit);
            s.AddItem(eq, 5);
            s.DestroyItem(eq, 2);
            Assert.AreEqual(3, s.CountItem(eq));
        }

        [Test]
        public void DestroyItem_MoreThanCarried_RemovesAll() {
            Soldier s = MakeSoldier();
            Equipment eq = new Equipment(medikit);
            s.AddItem(eq, 2);
            s.DestroyItem(eq, 10);
            Assert.AreEqual(0, s.CountItem(eq));
            Assert.AreEqual(0, s.InventoryGrouped.Count);
        }

        [Test]
        public void RemoveItemByType_WrongType_IsNoOp() {
            Soldier s = MakeSoldier();
            Equipment eq = new Equipment(medikit);
            s.AddItem(eq);
            s.RemoveItemByType(grenade);
            Assert.AreEqual(1, s.InventoryGrouped.Count);
            Assert.AreEqual(1, s.CountItem(eq));
        }

        [Test]
        public void RemoveItemByType_LeavesOtherTypes() {
            Soldier s = MakeSoldier();
            s.AddItem(new Equipment(medikit), 2);
            s.AddItem(new Equipment(grenade), 1);
            s.RemoveItemByType(medikit, 1);
            Assert.AreEqual(1, s.CountItem(new Equipment(medikit)));
            Assert.AreEqual(1, s.CountItem(new Equipment(grenade)));
        }

        [Test]
        public void RemoveItemByType_TwoDistinctInstances_DoesNotThrow() {
            Soldier s = MakeSoldier();
            s.AddItem(new Equipment(medikit));
            s.AddItem(new Equipment(medikit));
            s.AddItem(new Equipment(grenade));
            Assert.DoesNotThrow(() => s.RemoveItemByType(medikit, 2));
            Assert.AreEqual(0, s.CountItem(new Equipment(medikit)));
            Assert.AreEqual(1, s.CountItem(new Equipment(grenade)));
        }

        [Test]
        public void DropItem_MovesToTeamInventory() {
            Team team = TestUtils.TestTeam();
            Soldier s = MakeSoldier();
            team.AddSoldier(s);
            Equipment eq = new Equipment(medikit);
            s.AddItem(eq, 3);
            s.DropItem(eq, 2);
            Assert.AreEqual(1, s.CountItem(eq));
            Assert.AreEqual(2, team.Inventory[eq]);
        }

        [Test]
        public void DropAll_MovesEntireStackToTeam() {
            Team team = TestUtils.TestTeam();
            Soldier s = MakeSoldier();
            team.AddSoldier(s);
            Equipment eq = new Equipment(medikit);
            s.AddItem(eq, 4);
            s.DropAll(eq);
            Assert.AreEqual(0, s.CountItem(eq));
            Assert.AreEqual(4, team.Inventory[eq]);
        }

        [Test]
        public void DropItem_WithoutTeam_LeavesItemInInventory() {
            Soldier s = MakeSoldier();
            Equipment eq = new Equipment(medikit);
            s.AddItem(eq, 2);
            s.DropItem(eq, 1);
            Assert.AreEqual(2, s.CountItem(eq));
        }

        #endregion

        #region Equip / unequip

        [Test]
        public void EquipWeapon_RemovesFromInventory() {
            Soldier s = MakeSoldier();
            Weapon wp = new Weapon(pistol, 0);
            s.AddItem(wp);
            Assert.True(s.Equip(wp));
            Assert.AreEqual(wp, s.EquippedWeapon);
            Assert.False(s.HasItem(wp));
            Assert.AreEqual(0, s.InventoryGrouped.Count);
        }

        [Test]
        public void UnequipWeapon_ReturnsToInventory() {
            Soldier s = MakeSoldier();
            Weapon wp = new Weapon(pistol, 0);
            s.Equip(wp);
            s.Unequip(wp);
            Assert.IsNull(s.EquippedWeapon);
            Assert.True(s.HasItem(wp));
            Assert.AreEqual(1, s.CountItem(wp));
        }

        [Test]
        public void EquipSecondWeapon_FirstGoesToInventory() {
            Soldier s = MakeSoldier();
            Weapon first = new Weapon(pistol, 0);
            Weapon second = new Weapon(pistol, 1);
            s.Equip(first);
            s.Equip(second);
            Assert.AreEqual(second, s.EquippedWeapon);
            Assert.True(s.HasItem(first));
            Assert.False(s.HasItem(second));
        }

        [Test]
        public void EquipArmour_ThenUnequip_ReturnsToInventory() {
            Soldier s = MakeSoldier();
            Armour ar = new Armour(helmet, fabric, 0);
            s.AddItem(ar);
            Assert.True(s.Equip(ar));
            Assert.AreEqual(ar, s.GetArmourAtLocation(BodyPart.Head));
            Assert.False(s.HasItem(ar));
            s.Unequip(ar);
            Assert.IsNull(s.GetArmourAtLocation(BodyPart.Head));
            Assert.True(s.HasItem(ar));
        }

        [Test]
        public void EquipOverlappingArmour_PreviousPieceGoesToInventory() {
            Soldier s = MakeSoldier();
            Armour first = new Armour(helmet, fabric, 0);
            Armour second = new Armour(helmet, fabric, 1);
            s.Equip(first);
            s.Equip(second);
            Assert.AreEqual(second, s.GetArmourAtLocation(BodyPart.Head));
            Assert.True(s.HasItem(first));
            Assert.AreEqual(1, s.EquippedArmour.Count);
        }

        [Test]
        public void EquipHelmetAndChestplate_BothStayEquipped() {
            Soldier s = MakeSoldier();
            Armour head = new Armour(helmet, fabric, 0);
            Armour chest = new Armour(chestplate, fabric, 0);
            s.Equip(head);
            s.Equip(chest);
            Assert.AreEqual(head, s.GetArmourAtLocation(BodyPart.Head));
            Assert.AreEqual(chest, s.GetArmourAtLocation(BodyPart.Chest));
            Assert.AreEqual(2, s.EquippedArmour.Count);
        }

        [Test]
        public void Equip_ItemsNotCountedInInventory() {
            Soldier s = MakeSoldier();
            Weapon wp = new Weapon(pistol, 0);
            Armour ar = new Armour(helmet, fabric, 0);
            s.Equip(wp);
            s.Equip(ar);
            Assert.False(s.HasItem(wp));
            Assert.False(s.HasItem(ar));
            Assert.AreEqual(0, s.InventoryGrouped.Count);
        }

        [Test]
        public void CalculateInventoryMass_IncludesCarriedAndEquipped() {
            Soldier s = MakeSoldier();
            Equipment kit = new Equipment(medikit);
            Weapon wp = new Weapon(pistol, 0);
            Armour ar = new Armour(helmet, fabric, 0);
            s.AddItem(kit);
            s.Equip(wp);
            s.Equip(ar);
            Assert.AreEqual(kit.Mass + wp.Mass + ar.Mass, s.CalculateInventoryMass(), 0.0001);
        }

        #endregion

        #region Loadout

        [Test]
        public void AddLoadout_AndRemove_TracksQuantity() {
            Soldier s = MakeSoldier();
            Equipment eq = new Equipment(medikit);
            Assert.AreEqual(1, s.AddLoadout(eq));
            Assert.AreEqual(2, s.AddLoadout(eq));
            Assert.AreEqual(1, s.RemoveLoadout(eq));
            Assert.AreEqual(0, s.RemoveLoadout(eq));
            Assert.AreEqual(0, s.RemoveLoadout(eq));
        }

        [Test]
        public void LoadoutComplete_FalseUntilInventoryMatches() {
            Soldier s = MakeSoldier();
            Equipment eq = new Equipment(medikit);
            s.AddLoadout(eq);
            s.AddLoadout(eq);
            Assert.False(s.LoadoutComplete);
            s.AddItem(new Equipment(medikit));
            Assert.False(s.LoadoutComplete);
            s.AddItem(new Equipment(medikit));
            Assert.True(s.LoadoutComplete);
        }

        [Test]
        public void Refill_TakesMatchingItemsFromTeam() {
            Team team = TestUtils.TestTeam();
            Soldier s = MakeSoldier();
            team.AddSoldier(s);
            Equipment loadoutItem = new Equipment(medikit);
            s.AddLoadout(loadoutItem);
            s.AddLoadout(loadoutItem);
            Equipment teamStack = new Equipment(medikit);
            team.AddItem(teamStack, 5);
            s.Refill();
            Assert.True(s.LoadoutComplete);
            Assert.AreEqual(2, s.CountItem(new Equipment(medikit)));
            Assert.AreEqual(3, team.Inventory[teamStack]);
        }

        [Test]
        public void SetLoadout_DropsExcessThenRefills() {
            Team team = TestUtils.TestTeam();
            Soldier s = MakeSoldier();
            team.AddSoldier(s);
            Equipment eq = new Equipment(medikit);
            s.AddItem(eq, 5);
            s.AddLoadout(eq);
            s.AddLoadout(eq);
            s.SetLoadout();
            Assert.AreEqual(2, s.CountItem(eq));
            Assert.AreEqual(3, team.Inventory[eq]);
            Assert.True(s.LoadoutComplete);
        }

        [Test]
        public void CountItem_IncludesUtilitySlot() {
            Soldier s = MakeSoldier();
            s.Equip(new Equipment(medikit));
            s.AddItem(new Equipment(medikit));
            Assert.AreEqual(2, s.CountItem(new Equipment(medikit)));
        }

        [Test]
        public void LoadoutComplete_CountsSlottedItems() {
            Soldier s = MakeSoldier();
            Equipment eq = new Equipment(medikit);
            s.AddLoadout(eq);
            Assert.False(s.LoadoutComplete);
            s.Equip(new Equipment(medikit));
            Assert.True(s.LoadoutComplete);
        }

        [Test]
        public void SetLoadout_KeepsUtilityLoadoutNotInBackpackLoadout() {
            Team team = TestUtils.TestTeam();
            Soldier s = MakeSoldier(level: 5);
            team.AddSoldier(s);
            s.Equip(new Equipment(grenade));
            s.Equip(new Equipment(medikit));
            s.AddItem(new Equipment(medikit), 3);
            Equipment backpack = new Equipment(medikit);
            s.AddLoadout(backpack);
            s.AddLoadout(backpack);
            s.SetLoadout();
            Assert.AreEqual(grenade, s.UtilitySlots[0]!.BaseType);
            Assert.AreEqual(medikit, s.UtilitySlots[1]!.BaseType);
            Assert.AreEqual(2, s.InventoryGrouped[backpack]);
        }

        [Test]
        public void SetLoadout_RestoresConsumedUtilitySlotFromStores() {
            Team team = TestUtils.TestTeam();
            Soldier s = MakeSoldier();
            team.AddSoldier(s);
            Equipment kit = new Equipment(medikit);
            s.Equip(kit);
            s.DestroyItem(kit);
            Assert.IsNull(s.UtilitySlots[0]);
            team.AddItem(new Equipment(medikit), 3);
            s.SetLoadout();
            Assert.AreEqual(medikit, s.UtilitySlots[0]!.BaseType);
            Assert.AreEqual(2, team.CountItemsInStores(new Equipment(medikit)));
        }

        [Test]
        public void CountUtilityLoadout_TracksWantedSlotItems() {
            Soldier s = MakeSoldier();
            Equipment kit = new Equipment(medikit);
            s.Equip(kit);
            Assert.AreEqual(1, s.CountUtilityLoadout(new Equipment(medikit)));
            s.Unequip(kit);
            Assert.AreEqual(0, s.CountUtilityLoadout(new Equipment(medikit)));
        }

        #endregion

        #region Save / load / stash

        [Test]
        public void SaveLoad_PreservesStackedCounts() {
            Soldier s = MakeSoldier();
            s.AddItem(new Equipment(medikit), 3);
            s.AddItem(new Equipment(grenade), 2);
            Soldier loaded = RoundTrip(s);
            Assert.AreEqual(3, loaded.CountItem(new Equipment(medikit)));
            Assert.AreEqual(2, loaded.CountItem(new Equipment(grenade)));
        }

        [Test]
        public void SaveLoad_TwoDistinctRechargeables_UsingOneOnlyRechargesOne() {
            Soldier s = MakeSoldier();
            s.AddItem(new Equipment(medsystem));
            s.AddItem(new Equipment(medsystem));
            Soldier loaded = RoundTrip(s);
            EquipFromInventory(loaded, medsystem);
            UseReadyItem(loaded, medsystem);
            (_, int ready, int recharging) = CountByRecharge(loaded, medsystem);
            Assert.AreEqual(1, ready, "after save/load, using one medsystem should leave the other ready");
            Assert.AreEqual(1, recharging);
        }

        [Test]
        public void SaveLoad_LoadoutAndEquippedWeapon() {
            Soldier s = MakeSoldier();
            Weapon wp = new Weapon(pistol, 2);
            s.Equip(wp);
            Equipment kit = new Equipment(medikit);
            s.AddLoadout(kit);
            s.AddLoadout(kit);
            Soldier loaded = RoundTrip(s);
            Assert.IsNotNull(loaded.EquippedWeapon);
            Assert.AreEqual(pistol, loaded.EquippedWeapon!.Type);
            Assert.AreEqual(2, loaded.EquippedWeapon.Level);
            Assert.AreEqual(2, loaded.Loadout[new Equipment(medikit)]);
        }

        [Test]
        public void GenerateStash_DropsInventoryEquipmentAndCorpse() {
            Soldier s = MakeSoldier();
            Equipment kit = new Equipment(medikit);
            Weapon wp = new Weapon(pistol, 0);
            Armour ar = new Armour(helmet, fabric, 0);
            s.AddItem(kit, 2);
            s.AddItem(new Equipment(grenade), 2);
            s.Equip(wp);
            s.Equip(ar);
            Stash st = s.GenerateStash();
            Assert.AreEqual(0, s.InventoryGrouped.Count);
            Assert.IsNull(s.EquippedWeapon);
            Assert.AreEqual(0, s.EquippedArmour.Count);
            Assert.AreEqual(s.Location, st.Location);
            Assert.False(st.IsEmpty);
            Assert.False(st.Hidden);
            Assert.False(st.ContainsOnlyCorpses);
            Assert.AreEqual(2, st.GetCount(kit));
            Assert.AreEqual(2, st.GetCount(new Equipment(grenade)));
            Assert.AreEqual(1, st.GetCount(wp));
            Assert.AreEqual(1, st.GetCount(ar));
            Assert.AreEqual(7, st.Count); // 2 kits + 2 grenades + weapon + armour + corpse
            Corpse? corpse = st.Items().OfType<Corpse>().SingleOrDefault();
            Assert.IsNotNull(corpse);
            Assert.True(corpse!.IsSoldier);
            Assert.AreEqual($"Corpse of {s.Name}", corpse.Name);
        }

        [Test]
        public void PickupAllFromStash_ThenUseRechargeable_OnlyOneRecharges() {
            Soldier s = MakeSoldier();
            Stash st = new Stash(new Point(0, 0));
            Equipment stack = new Equipment(medsystem);
            st.Add(stack, 2);
            foreach (IItem it in st.Items()) {
                s.AddItem(it, st.GetCount(it));
            }
            EquipFromInventory(s, medsystem);
            UseReadyItem(s, medsystem);
            (_, int ready, int recharging) = CountByRecharge(s, medsystem);
            Assert.AreEqual(1, ready, "picking up a stacked stash item should still allow using one copy");
            Assert.AreEqual(1, recharging);
        }

        #endregion

        #region Utility slots

        [Test]
        public void CheckForLevelUp_AnnouncesNewUtilitySlot() {
            Team team = TestUtils.TestTeam();
            Soldier s = MakeSoldier(level: 4);
            team.AddSoldier(s);
            s.AddExperience(s.ExperienceRequiredToReachNextLevel());
            string? msg = null;
            s.CheckForLevelUp((text, _) => msg = text);
            Assert.AreEqual(5, s.Level);
            Assert.AreEqual(2, s.MaxUtilitySlots);
            Assert.That(msg, Does.Contain("unlocked a new utility slot"));
            Assert.That(msg, Does.Contain("equip 2"));
        }

        [Test]
        public void CheckForLevelUp_NoUtilitySlotAnnouncementWhenCountUnchanged() {
            Team team = TestUtils.TestTeam();
            Soldier s = MakeSoldier(level: 5);
            team.AddSoldier(s);
            s.AddExperience(s.ExperienceRequiredToReachNextLevel());
            string? msg = null;
            s.CheckForLevelUp((text, _) => msg = text);
            Assert.AreEqual(6, s.Level);
            Assert.AreEqual(2, s.MaxUtilitySlots);
            Assert.That(msg, Does.Not.Contain("utility slot"));
        }

        [Test]
        public void UtilitySlotAt_HitsIconCentresInsideExpandedPanel() {
            Soldier s = MakeSoldier();
            Assert.True(s.TryGetUtilityIconRect(0, out float x0, out float y, out float size));
            Assert.True(s.TryGetUtilityIconRect(3, out float x3, out float y3, out _));
            Assert.AreEqual(y, y3);
            Assert.AreEqual(0, s.UtilitySlotAt(x0 + (size * 0.5f), y + (size * 0.5f)));
            Assert.AreEqual(3, s.UtilitySlotAt(x3 + (size * 0.5f), y + (size * 0.5f)));
            Assert.AreEqual(-1, s.UtilitySlotAt(x0 + size + 0.001f, y + (size * 0.5f)));
            Assert.Less(x3 + size, Const.GUIPanelWidth);
            Assert.Less(y + size, s.GetGuiPanelHeight(true));
            Assert.Greater(y, s.GetGuiPanelHeight(false));
        }

        [Test]
        public void MaxUtilitySlots_ByLevel() {
            Assert.AreEqual(1, MakeSoldier(level: 1).MaxUtilitySlots);
            Assert.AreEqual(1, MakeSoldier(level: 4).MaxUtilitySlots);
            Assert.AreEqual(2, MakeSoldier(level: 5).MaxUtilitySlots);
            Assert.AreEqual(3, MakeSoldier(level: 9).MaxUtilitySlots);
            Assert.AreEqual(4, MakeSoldier(level: 13).MaxUtilitySlots);
            Assert.AreEqual(4, MakeSoldier(level: 20).MaxUtilitySlots);
        }

        [Test]
        public void Equip_UtilityItem_MovesOutOfInventoryIntoSlot() {
            Soldier s = MakeSoldier();
            s.AddItem(new Equipment(medikit));
            Equipment carried = s.InventoryGrouped.Keys.OfType<Equipment>().Single();
            Assert.True(s.Equip(carried));
            Assert.False(s.InventoryGrouped.ContainsKey(new Equipment(medikit)));
            Assert.AreEqual(1, s.CountItem(new Equipment(medikit)));
            Assert.AreEqual(medikit, s.UtilitySlots[0]!.BaseType);
            Assert.AreEqual(medikit, ((Equipment)s.UtilityLoadout[0]!).BaseType);
        }

        [Test]
        public void Equip_FifthUtilityAtLevel1_Fails() {
            Soldier s = MakeSoldier(level: 1);
            Assert.True(s.Equip(new Equipment(medikit)));
            Assert.False(s.Equip(new Equipment(grenade)));
            Assert.IsNull(s.UtilitySlots[1]);
        }

        [Test]
        public void Unequip_UtilitySlot_ReturnsToInventoryAndClearsLoadout() {
            Soldier s = MakeSoldier();
            Equipment kit = new Equipment(medikit);
            s.Equip(kit);
            s.Unequip(kit);
            Assert.IsNull(s.UtilitySlots[0]);
            Assert.IsNull(s.UtilityLoadout[0]);
            Assert.AreEqual(1, s.CountItem(new Equipment(medikit)));
        }

        [Test]
        public void CalculateInventoryMass_IncludesUtilitySlot() {
            Soldier s = MakeSoldier();
            double empty = s.CalculateInventoryMass();
            s.Equip(new Equipment(medikit));
            Assert.AreEqual(empty + medikit.Mass, s.CalculateInventoryMass(), 0.0001);
        }

        [Test]
        public void DestroyItem_SlottedSingleUse_ClearsLiveSlotKeepsLoadout() {
            Soldier s = MakeSoldier();
            Equipment kit = new Equipment(medikit);
            s.Equip(kit);
            s.DestroyItem(kit);
            Assert.IsNull(s.UtilitySlots[0]);
            Assert.AreEqual(medikit, ((Equipment)s.UtilityLoadout[0]!).BaseType);
        }

        [Test]
        public void GetUtilityItems_IgnoresBackpackOnly() {
            Soldier s = MakeSoldier(level: 1);
            s.Equip(new Equipment(medikit));
            s.AddItem(new Equipment(grenade));
            List<Equipment> items = s.GetUtilityItems().ToList();
            Assert.AreEqual(1, items.Count);
            Assert.AreEqual(medikit, items[0].BaseType);
            Assert.True(s.HasUtilityItems());
        }

        [Test]
        public void UseItem_BackpackMedikit_DoesNotConsume() {
            Soldier s = MakeSoldier();
            Equipment kit = new Equipment(medikit);
            s.AddItem(kit);
            s.UseItem(s.InventoryGrouped.Keys.OfType<Equipment>().Single());
            Assert.AreEqual(1, s.CountItem(new Equipment(medikit)));
            Assert.IsFalse(s.HasUtilityItems());
        }

        [Test]
        public void Equip_SkillRequired_FailsWithoutSkill() {
            ItemType lockpick = MakeSkillGatedItem();
            Soldier s = MakeSoldier();
            Equipment eq = new Equipment(lockpick);
            Assert.False(s.CanEquipInUtilitySlot(eq));
            Assert.False(s.Equip(eq));
            Assert.IsNull(s.UtilitySlots[0]);
            s.AddUtilitySkill(Soldier.UtilitySkill.Engineer);
            Assert.True(s.CanEquipInUtilitySlot(eq));
            Assert.True(s.Equip(eq));
            Assert.AreEqual(lockpick, s.UtilitySlots[0]!.BaseType);
        }

        [Test]
        public void SaveLoad_UtilitySlotsAndLoadout() {
            Soldier s = MakeSoldier(level: 5);
            s.Equip(new Equipment(medikit));
            s.Equip(new Equipment(grenade));
            Soldier loaded = RoundTrip(s);
            Assert.AreEqual(medikit, loaded.UtilitySlots[0]!.BaseType);
            Assert.AreEqual(grenade, loaded.UtilitySlots[1]!.BaseType);
            Assert.AreEqual(medikit, ((Equipment)loaded.UtilityLoadout[0]!).BaseType);
            Assert.AreEqual(grenade, ((Equipment)loaded.UtilityLoadout[1]!).BaseType);
        }

        [Test]
        public void SaveLoad_OldXmlWithoutUtilitySlots_AutofillsFromInventory() {
            Soldier s = MakeSoldier();
            s.AddItem(new Equipment(medikit));
            s.AddItem(new Equipment(grenade));
            using MemoryStream stream = new MemoryStream();
            using StreamWriter sw = new StreamWriter(stream);
            s.SaveToFile(sw);
            sw.Flush();
            XmlDocument xml = new XmlDocument();
            xml.LoadXml(Encoding.UTF8.GetString(stream.ToArray()));
            xml.DocumentElement!.SelectSingleNode("UtilitySlots")?.ParentNode!.RemoveChild(xml.DocumentElement.SelectSingleNode("UtilitySlots")!);
            xml.DocumentElement.SelectSingleNode("UtilityLoadout")?.ParentNode!.RemoveChild(xml.DocumentElement.SelectSingleNode("UtilityLoadout")!);
            Soldier loaded = new Soldier(xml.DocumentElement, null);
            Assert.AreEqual(medikit, loaded.UtilitySlots[0]!.BaseType);
            Assert.IsNull(loaded.UtilitySlots[1]);
            Assert.False(loaded.InventoryGrouped.ContainsKey(new Equipment(medikit)));
            Assert.AreEqual(1, loaded.CountItem(new Equipment(medikit)));
            Assert.AreEqual(1, loaded.CountItem(new Equipment(grenade)));
        }

        [Test]
        public void GenerateStash_IncludesUtilitySlotItems() {
            Soldier s = MakeSoldier();
            Equipment kit = new Equipment(medikit);
            s.Equip(kit);
            Stash st = s.GenerateStash();
            Assert.IsNull(s.UtilitySlots[0]);
            Assert.AreEqual(1, st.GetCount(kit));
        }

        #endregion
    }
}
