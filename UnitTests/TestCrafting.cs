using SpaceMercs;
using System.Xml;

namespace UnitTests {
    public class TestCrafting {
        private WeaponType pistol = null!;
        private WeaponType gaussCannon = null!;
        private ArmourType stealthHelmet = null!;
        private MaterialType steel = null!;
        private MaterialType carbonFibre = null!;
        private WeaponMod silencer = null!;

        [SetUp]
        public void Setup() {
            Assert.IsTrue(StaticData.LoadAll());
            pistol = StaticData.GetWeaponTypeByName("Pistol") ?? throw new Exception("Could not find Pistol");
            gaussCannon = StaticData.GetWeaponTypeByName("Gauss Cannon") ?? throw new Exception("Could not find Gauss Cannon");
            stealthHelmet = StaticData.GetArmourTypeByName("Stealth Helmet") ?? throw new Exception("Could not find Stealth Helmet");
            steel = StaticData.GetMaterialTypeByName("Steel") ?? throw new Exception("Could not find Steel");
            carbonFibre = StaticData.GetMaterialTypeByName("Carbon Fibre") ?? throw new Exception("Could not find Carbon Fibre");
            silencer = StaticData.GetWeaponModByName("Silencer") ?? throw new Exception("Could not find Silencer");
        }

        private static IItem MakeMaterial(MaterialType mat) {
            XmlDocument xml = new XmlDocument();
            xml.LoadXml($"<Material Type=\"{mat.Name}\"/>");
            return Utils.LoadItem(xml.DocumentElement) ?? throw new Exception($"Could not load {mat.Name}");
        }

        private static void AddMaterials(Team team, IReadOnlyDictionary<MaterialType, int> mats, int copies = 1) {
            foreach ((MaterialType mat, int count) in mats) {
                team.AddItem(MakeMaterial(mat), count * copies);
            }
        }

        private static Team TeamWithSkill(Soldier.UtilitySkill skill, int level = 1) {
            Team team = TestUtils.TestTeam();
            team.SoldiersRO[0].AddUtilitySkill(skill, level);
            return team;
        }

        [Test]
        public void ConstructionChance_StaysInRangeAndRisesWithSkill() {
            double low = Utils.ConstructionChance(20.0, 0.0);
            double mid = Utils.ConstructionChance(5.0, 5.0);
            double high = Utils.ConstructionChance(0.0, 20.0);

            Assert.AreEqual(1.0, low, 0.0000001);
            Assert.AreEqual(99.0, high, 0.0000001);
            Assert.GreaterOrEqual(mid, 1.0);
            Assert.LessOrEqual(mid, 99.0);
            Assert.Greater(Utils.ConstructionChance(5.0, 8.0), Utils.ConstructionChance(5.0, 4.0));
        }

        [Test]
        public void GetUpgradeSuccessChance_ClampsToConstructionRange() {
            Weapon easy = new Weapon(pistol, 0);
            Weapon hard = new Weapon(gaussCannon, Const.MaxItemLevel - 1);

            double high = Team.GetUpgradeSuccessChance(easy, 40, 10);
            double low = Team.GetUpgradeSuccessChance(hard, 0, 0);

            Assert.AreEqual(99.0, high, 0.0000001);
            Assert.AreEqual(1.0, low, 0.0000001);
            Assert.Greater(Team.GetUpgradeSuccessChance(easy, 8, 0), Team.GetUpgradeSuccessChance(easy, 2, 0));
        }

        [Test]
        public void GetModifySuccessChance_Clamps() {
            Weapon easy = new Weapon(pistol, 0);
            Weapon hard = new Weapon(gaussCannon, Const.MaxItemLevel);

            Assert.AreEqual(0.99, Team.GetModifySuccessChance(easy, 20, 20, 10), 0.0000001);
            Assert.AreEqual(0.0, Team.GetModifySuccessChance(hard, 0, 0, 0), 0.0000001);
        }

        [Test]
        public void TryUpgradeItem_InsufficientCash_DoesNotSpend() {
            Team team = TestUtils.TestTeam();
            Weapon weapon = new Weapon(pistol, 0);
            double cash = team.Cash;

            Team.ItemUpgradeResult result = team.TryUpgradeItem(weapon, cash + 1.0, 100.0);

            Assert.True(result.SpendFailed);
            Assert.IsNull(result.NewItem);
            Assert.False(result.Destroyed);
            Assert.AreEqual(0, result.NewLevel);
            Assert.AreEqual(0, weapon.Level);
            Assert.AreEqual(cash, team.Cash, 0.0001);
        }

        [Test]
        public void TryModifyWeapon_InsufficientCash_DoesNotSpend() {
            Team team = TestUtils.TestTeam();
            Weapon weapon = new Weapon(pistol, 0);
            double cash = team.Cash;

            Team.WeaponModifyResult result = team.TryModifyWeapon(weapon, silencer, cash + 1.0, 1.0);

            Assert.True(result.SpendFailed);
            Assert.IsNull(result.NewItem);
            Assert.False(result.Succeeded);
            Assert.False(result.Destroyed);
            Assert.AreEqual(0, weapon.Level);
            Assert.IsNull(weapon.Mod);
            Assert.AreEqual(cash, team.Cash, 0.0001);
        }

        [Test]
        public void TryUpgradeItem_GuaranteedSuccess_RaisesLevelAndSpends() {
            Team team = TestUtils.TestTeam();
            team.AddCash(100.0);
            Weapon weapon = new Weapon(pistol, 0);
            double cost = Team.GetUpgradeCost(weapon, 1.0);
            double cash = team.Cash;

            Team.ItemUpgradeResult result = team.TryUpgradeItem(weapon, cost, 100.0);

            Assert.False(result.SpendFailed);
            Assert.False(result.Destroyed);
            Assert.AreEqual(1, result.NewLevel);
            Assert.IsNotNull(result.NewItem);
            Assert.AreEqual(1, result.NewItem!.Level);
            Assert.AreEqual(0, weapon.Level);
            Assert.AreEqual(cash - cost, team.Cash, 0.0001);
        }

        [Test]
        public void TryModifyWeapon_GuaranteedSuccess_AppliesModAndSpends() {
            Team team = TestUtils.TestTeam();
            team.AddCash(100.0);
            Weapon weapon = new Weapon(pistol, 0);
            Assert.True(silencer.CanBeFittedTo(weapon));
            double cost = Team.GetModifyCost(weapon, silencer, 1.0);
            double cash = team.Cash;

            Team.WeaponModifyResult result = team.TryModifyWeapon(weapon, silencer, cost, 1.0);

            Assert.False(result.SpendFailed);
            Assert.True(result.Succeeded);
            Assert.False(result.Destroyed);
            Assert.IsNotNull(result.NewItem);
            Assert.AreEqual(silencer.Name, ((Weapon)result.NewItem!).Mod?.Name);
            Assert.AreEqual(0, result.NewItem.Level);
            Assert.IsNull(weapon.Mod);
            Assert.AreEqual(cash - cost, team.Cash, 0.0001);
        }

        [Test]
        public void TryPrepareConstruction_NoSkill_DoesNotConsume() {
            Team team = TestUtils.TestTeam();
            AddMaterials(team, pistol.Materials);
            int steelBefore = team.CountMaterial(steel);

            Team.PrepareConstructionResult result = team.TryPrepareConstruction(
                pistol, new Dictionary<MaterialType, int>(pistol.Materials), null, out Team.ConstructionJob? job);

            Assert.AreEqual(Team.PrepareConstructionResult.NoSkill, result);
            Assert.IsNull(job);
            Assert.AreEqual(steelBefore, team.CountMaterial(steel));
        }

        [Test]
        public void TryPrepareConstruction_ArmourMaterialTooWeak_DoesNotConsume() {
            Team team = TeamWithSkill(Soldier.UtilitySkill.Armoursmith);
            team.AddItem(MakeMaterial(carbonFibre), 4);
            int before = team.CountMaterial(carbonFibre);

            Team.PrepareConstructionResult result = team.TryPrepareConstruction(
                stealthHelmet, new Dictionary<MaterialType, int>(stealthHelmet.Materials), carbonFibre, out Team.ConstructionJob? job);

            Assert.AreEqual(Team.PrepareConstructionResult.ArmourMaterialTooWeak, result);
            Assert.IsNull(job);
            Assert.AreEqual(before, team.CountMaterial(carbonFibre));
        }

        [Test]
        public void GetMissingMaterials_ReportsShortfall_AndPrepareDoesNotConsume() {
            Team team = TeamWithSkill(Soldier.UtilitySkill.Gunsmith);
            Dictionary<MaterialType, int> needed = new Dictionary<MaterialType, int>(pistol.Materials);
            Dictionary<MaterialType, int> missing = team.GetMissingMaterials(needed);

            Assert.AreEqual(needed.Count, missing.Count);
            foreach (MaterialType mat in needed.Keys) {
                Assert.AreEqual(0, missing[mat]);
            }

            AddMaterials(team, needed);
            Assert.IsEmpty(team.GetMissingMaterials(needed));

            Team.PrepareConstructionResult result = team.TryPrepareConstruction(pistol, needed, null, out Team.ConstructionJob? job);
            Assert.AreEqual(Team.PrepareConstructionResult.Ready, result);
            Assert.IsNotNull(job);
            foreach ((MaterialType mat, int count) in needed) {
                Assert.AreEqual(count, team.CountMaterial(mat));
            }
        }

        [Test]
        public void ExecuteConstruction_FailedRoll_ConsumesMaterials() {
            Team team = TeamWithSkill(Soldier.UtilitySkill.Gunsmith);
            Dictionary<MaterialType, int> mats = new Dictionary<MaterialType, int>(pistol.Materials);
            AddMaterials(team, mats);
            Team.ConstructionJob job = new Team.ConstructionJob {
                Type = pistol,
                Materials = mats,
                Crafter = team.SoldiersRO[0],
                Skill = 1,
                AIBoost = 0,
                Chance = 0.0
            };

            IEquippable? built = team.ExecuteConstruction(job);

            Assert.IsNull(built);
            foreach (MaterialType mat in mats.Keys) {
                Assert.AreEqual(0, team.CountMaterial(mat));
            }
        }
    }
}
