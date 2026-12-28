using SpaceMercs;
using System.Xml;

namespace UnitTests {
    public class TestCombat {
        private Race humanRace = null!;
        private ArmourType chestplate = null!;
        private ArmourType shieldedChestplate = null!;
        private ArmourType powerArmour = null!;
        private MaterialType steel = null!;

        [SetUp]
        public void Setup() {
            Assert.IsTrue(StaticData.LoadAll());
            humanRace = StaticData.GetRaceByName("Human") ?? throw new Exception("Could not find Human Race");
            chestplate = StaticData.GetArmourTypeByName("Chestplate") ?? throw new Exception("Could not find Chestplate");
            shieldedChestplate = StaticData.GetArmourTypeByName("Shielded Chestplate") ?? throw new Exception("Could not find Shielded Chestplate");
            powerArmour = StaticData.GetArmourTypeByName("Power Armour") ?? throw new Exception("Could not find Power Armour");
            steel = StaticData.GetMaterialTypeByName("Steel") ?? throw new Exception("Could not find Steel");
        }

        private Soldier MakeSoldier() {
            Soldier s = new Soldier("Bob", humanRace, 10, 10, 10, 10, 10, GenderType.Male, 1, 0);
            s.ResetForBattle();
            return s;
        }

        private static Dictionary<WeaponType.DamageType, double> Damage(WeaponType.DamageType type, double amount) {
            return new Dictionary<WeaponType.DamageType, double> { { type, amount } };
        }

        [Test]
        public void ArmourReduction_ZeroArmour_IsOne() {
            Assert.AreEqual(1.0, Utils.ArmourReduction(0.0), 0.0000001);
        }

        [Test]
        public void ArmourReduction_IncreasesWithArmour() {
            double none = Utils.ArmourReduction(0.0);
            double light = Utils.ArmourReduction(10.0);
            double heavy = Utils.ArmourReduction(40.0);
            Assert.Less(light, none);
            Assert.Less(heavy, light);
            Assert.Greater(heavy, 0.0);
        }

        [Test]
        public void HitToMod_KnownBreakpoints() {
            Assert.AreEqual(0.0, Utils.HitToMod(-1.0), 0.0000001);
            Assert.AreEqual(0.5, Utils.HitToMod(0.0), 0.0000001);
            Assert.AreEqual(1.0, Utils.HitToMod(5.0), 0.0000001);
            Assert.AreEqual(2.0, Utils.HitToMod(25.0), 0.0000001);
            Assert.AreEqual(3.0, Utils.HitToMod(85.0), 0.0000001);
            Assert.AreEqual(4.0, Utils.HitToMod(185.0), 0.0000001);
        }

        [Test]
        public void CalculateDamage_Empty_ReturnsZero() {
            Soldier s = MakeSoldier();
            Assert.AreEqual(0.0, s.CalculateDamage(new Dictionary<WeaponType.DamageType, double>()));
        }

        [Test]
        public void CalculateDamage_UnarmouredPhysical_EqualsInput() {
            Soldier s = MakeSoldier();
            Assert.AreEqual(0.0, s.BaseArmour);
            Assert.AreEqual(12.0, s.CalculateDamage(Damage(WeaponType.DamageType.Physical, 12.0)), 0.0000001);
        }

        [Test]
        public void CalculateDamage_DoesNotChangeHealthOrShields() {
            Soldier s = MakeSoldier();
            Armour shield = new Armour(shieldedChestplate, steel, 0);
            Assert.True(s.Equip(shield));
            s.ResetForBattle();
            double health = s.Health;
            double shields = s.Shields;
            Assert.Greater(shields, 0.0);

            s.CalculateDamage(Damage(WeaponType.DamageType.Physical, 4.0));

            Assert.AreEqual(health, s.Health);
            Assert.AreEqual(shields, s.Shields);
        }

        [Test]
        public void CalculateDamage_ShieldsAbsorbPhysicalFirst() {
            Soldier s = MakeSoldier();
            Armour shield = new Armour(shieldedChestplate, steel, 0);
            Assert.True(s.Equip(shield));
            s.ResetForBattle();
            Assert.AreEqual(10.0, s.Shields, 0.0000001);

            double leftover = s.CalculateDamage(Damage(WeaponType.DamageType.Physical, 16.0));
            double expected = 6.0 * s.GetDamageReductionByDamageType(WeaponType.DamageType.Physical);
            Assert.AreEqual(expected, leftover, 0.0000001);
        }

        [Test]
        public void CalculateDamage_ShieldsIgnoreNonPhysical() {
            Soldier s = MakeSoldier();
            Armour shield = new Armour(shieldedChestplate, steel, 0);
            Assert.True(s.Equip(shield));
            s.ResetForBattle();

            double fire = s.CalculateDamage(Damage(WeaponType.DamageType.Fire, 8.0));
            double expected = 8.0 * s.GetDamageReductionByDamageType(WeaponType.DamageType.Fire);
            Assert.AreEqual(expected, fire, 0.0000001);
            Assert.Greater(fire, 0.0);
        }

        [Test]
        public void CalculateDamage_ArmourReducesDamage() {
            Soldier s = MakeSoldier();
            Armour chest = new Armour(chestplate, steel, 0);
            Assert.True(s.Equip(chest));
            s.ResetForBattle();
            Assert.Greater(s.BaseArmour, 0.0);

            double taken = s.CalculateDamage(Damage(WeaponType.DamageType.Physical, 20.0));
            double expected = 20.0 * s.GetDamageReductionByDamageType(WeaponType.DamageType.Physical);
            Assert.AreEqual(expected, taken, 0.0000001);
            Assert.Less(taken, 20.0);
        }

        [Test]
        public void CalculateDamage_HealingIgnoresArmour() {
            Soldier unarmoured = MakeSoldier();
            Soldier armoured = MakeSoldier();
            Assert.True(armoured.Equip(new Armour(chestplate, steel, 0)));
            armoured.ResetForBattle();
            unarmoured.InflictDamage(Damage(WeaponType.DamageType.Physical, 10.0), (_, _, _, _) => { }, null, null);
            armoured.InflictDamage(Damage(WeaponType.DamageType.Physical, 10.0), (_, _, _, _) => { }, null, null);

            double healBare = unarmoured.CalculateDamage(Damage(WeaponType.DamageType.Physical, -7.0));
            double healArmoured = armoured.CalculateDamage(Damage(WeaponType.DamageType.Physical, -7.0));
            Assert.AreEqual(-7.0, healBare, 0.0000001);
            Assert.AreEqual(-7.0, healArmoured, 0.0000001);
        }

        [Test]
        public void CalculateDamage_ResistanceOverOneHundred_DoesNotHeal() {
            Soldier s = MakeSoldier();
            Assert.True(s.Equip(new Armour(powerArmour, steel, 0)));
            s.ResetForBattle();

            Assert.AreEqual(0.0, s.GetDamageReductionByDamageType(WeaponType.DamageType.Poison), 0.0000001);
            Assert.AreEqual(0.0, s.CalculateDamage(Damage(WeaponType.DamageType.Poison, 25.0)), 0.0000001);
        }

        [Test]
        public void InflictDamage_ShieldsThenHealth() {
            Soldier s = MakeSoldier();
            Assert.True(s.Equip(new Armour(shieldedChestplate, steel, 0)));
            s.ResetForBattle();
            double health = s.Health;

            double taken = s.InflictDamage(Damage(WeaponType.DamageType.Physical, 16.0), (_, _, _, _) => { }, null, null);

            Assert.AreEqual(0.0, s.Shields, 0.0000001);
            Assert.AreEqual(health - taken, s.Health, 0.0000001);
            Assert.Greater(taken, 0.0);
        }
    }

    public class TestShipDamage {
        [SetUp]
        public void Setup() {
            Assert.IsTrue(StaticData.LoadAll());
        }

        private static Ship MakeShip(bool withShields, string? typeName = null, string? armourName = null) {
            ShipType type = typeName is null
                ? StaticData.GetStarterShip() ?? throw new Exception("Could not find starter ship")
                : StaticData.GetShipTypeByName(typeName) ?? throw new Exception("Could not find ship type " + typeName);
            Ship ship = new Ship(type);
            if (withShields) {
                ship.AddBuiltEquipmentAutoSlot(StaticData.GetShipEquipmentByName("Shield Generator") ?? throw new Exception("Could not find Shield Generator"));
                ship.InitialiseForBattle();
            }
            if (armourName is not null) {
                XmlDocument xml = new XmlDocument();
                xml.LoadXml($"""
                    <Ship Type="{type.Name}">
                     <Name>Test Ship</Name>
                     <Hull>{ship.Type.MaxHull}</Hull>
                     <Seed>1</Seed>
                     <Armour>{armourName}</Armour>
                     <Shield>0</Shield>
                    </Ship>
                    """);
                ship = new Ship(xml.DocumentElement!, null);
            }
            return ship;
        }

        [Test]
        public void DamageShip_NonPositive_IsNoOp() {
            Ship ship = MakeShip(withShields: true);
            double hull = ship.Hull;
            double shield = ship.Shield;
            Assert.AreEqual(0.0, ship.DamageShip(0.0));
            Assert.AreEqual(0.0, ship.DamageShip(-4.0));
            Assert.AreEqual(hull, ship.Hull);
            Assert.AreEqual(shield, ship.Shield);
        }

        [Test]
        public void DamageShip_ShieldAbsorbsFullHit() {
            Ship ship = MakeShip(withShields: true);
            Assert.AreEqual(6.0, ship.Shield, 0.0000001);
            double hull = ship.Hull;

            Assert.AreEqual(0.0, ship.DamageShip(4.0));
            Assert.AreEqual(2.0, ship.Shield, 0.0000001);
            Assert.AreEqual(hull, ship.Hull);
        }

        [Test]
        public void DamageShip_LeftoverAfterShield_HitsHull() {
            Ship ship = MakeShip(withShields: true);
            Assert.AreEqual(0, ship.Armour);
            Assert.AreEqual(6.0, ship.Shield, 0.0000001);
            double hull = ship.Hull;

            double applied = ship.DamageShip(10.0);

            Assert.AreEqual(0.0, ship.Shield, 0.0000001);
            Assert.AreEqual(4.0, applied, 0.0000001);
            Assert.AreEqual(hull - 4.0, ship.Hull, 0.0000001);
        }

        [Test]
        public void DamageShip_ArmourReducesHullDamage() {
            Ship ship = MakeShip(withShields: false, typeName: "Light Freighter", armourName: "Reinforced Plating");
            Assert.AreEqual(0.0, ship.Shield);
            Assert.Greater(ship.Armour, 0);
            double hull = ship.Hull;
            double expected = 20.0 * (100 - ship.Armour) / 100.0;

            double applied = ship.DamageShip(20.0);

            Assert.AreEqual(expected, applied, 0.0000001);
            Assert.AreEqual(hull - expected, ship.Hull, 0.0000001);
        }

        [Test]
        public void DamageShip_Overkill_ReducesHullByAppliedDamage() {
            Ship ship = MakeShip(withShields: false);
            double hull = ship.Hull;
            double applied = ship.DamageShip(hull + 15.0);
            Assert.AreEqual(hull + 15.0, applied, 0.0000001);
            Assert.AreEqual(-15.0, ship.Hull, 0.0000001);
        }
    }
}
