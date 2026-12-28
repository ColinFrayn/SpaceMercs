using SpaceMercs;

namespace UnitTests {
    public class TestColonyTrade {
        private Race humanRace = null!;
        private Colony homeColony = null!;
        private ItemType medikit = null!;
        private WeaponType pistol = null!;

        [SetUp]
        public void Setup() {
            Assert.IsTrue(StaticData.LoadAll());
            humanRace = StaticData.HumanRace ?? throw new Exception("Could not find Human Race");
            Map galaxy = new Map();
            galaxy.Generate(new NewGameSetup {
                Seed = 12345,
                StarsPerSector = Const.DefaultStarsPerSector,
                PlanetDensity = Const.DefaultPlanetDensity,
                CivSize = 15,
                AlienCivSize = 15,
                PlayerName = "Test Name",
                Strength = humanRace.Strength,
                Agility = humanRace.Agility,
                Insight = humanRace.Insight,
                Toughness = humanRace.Toughness,
                Endurance = humanRace.Endurance
            }, new GlobalClock(Const.StartingDate));
            homeColony = humanRace.HomePlanet?.Colony ?? throw new Exception("Home colony was not generated");
            medikit = StaticData.GetItemTypeByName("Medikit") ?? throw new Exception("Could not find Medikit");
            pistol = StaticData.GetWeaponTypeByName("Pistol") ?? throw new Exception("Could not find Pistol");
        }

        private Team MakeTeam() {
            Team team = TestUtils.TestTeam();
            team.SetPosition(humanRace.HomePlanet);
            return team;
        }

        private double PriceMod(Team team) {
            return team.GetPriceModifier(homeColony.Owner, homeColony.Location.GetSystem());
        }

        private IItem FirstStockItem() {
            homeColony.ResetStock();
            IItem? item = homeColony.InventoryList().FirstOrDefault();
            Assert.IsNotNull(item, "Home colony stock was empty");
            return item!;
        }

        private Soldier FirstMercenary() {
            homeColony.ResetMercenaries();
            Soldier? merc = homeColony.MercenariesList().FirstOrDefault();
            Assert.IsNotNull(merc, "Home colony had no mercenaries");
            return merc!;
        }

        [Test]
        public void BuyAndSellPrice_UseColonyCostAndPriceModifier() {
            Team team = MakeTeam();
            Equipment kit = new Equipment(medikit);
            double priceMod = PriceMod(team);

            Assert.AreEqual(homeColony.CostModifier * kit.Cost * priceMod, homeColony.BuyPrice(kit, priceMod), 0.0001);
            Assert.AreEqual(2 * kit.Cost * Const.SellDiscount * homeColony.CostModifier / priceMod, homeColony.SellPrice(kit, 2, priceMod), 0.0001);
        }

        [Test]
        public void TryBuyItem_MovesCashStockAndStores() {
            Team team = MakeTeam();
            IItem item = FirstStockItem();
            double priceMod = PriceMod(team);
            double cost = homeColony.BuyPrice(item, priceMod);
            team.AddCash(cost);
            double cash = team.Cash;
            int stock = homeColony.GetAvailability(item);
            int stores = team.CountItemsInStores(item);

            Assert.True(homeColony.TryBuyItem(team, item, priceMod));

            Assert.AreEqual(cash - cost, team.Cash, 0.0001);
            Assert.AreEqual(stock - 1, homeColony.GetAvailability(item));
            Assert.AreEqual(stores + 1, team.CountItemsInStores(item));
        }

        [Test]
        public void TryBuyItem_InsufficientCash_LeavesBothSidesUnchanged() {
            Team team = MakeTeam();
            IItem item = FirstStockItem();
            double priceMod = PriceMod(team);
            Assert.True(team.TrySpend(team.Cash));
            int stock = homeColony.GetAvailability(item);
            int stores = team.CountItemsInStores(item);

            Assert.False(homeColony.TryBuyItem(team, item, priceMod));

            Assert.AreEqual(0.0, team.Cash, 0.0001);
            Assert.AreEqual(stock, homeColony.GetAvailability(item));
            Assert.AreEqual(stores, team.CountItemsInStores(item));
        }

        [Test]
        public void TryHireMercenary_CannotAfford() {
            Team team = MakeTeam();
            Soldier merc = FirstMercenary();
            double priceMod = PriceMod(team);
            double cost = homeColony.HirePrice(merc, priceMod);
            if (team.Cash >= cost) Assert.True(team.TrySpend(team.Cash - cost + 0.01));
            double cash = team.Cash;
            int soldiers = team.SoldierCount;

            Colony.HireMercenaryResult result = homeColony.TryHireMercenary(team, merc, priceMod);

            Assert.AreEqual(Colony.HireMercenaryResult.CannotAfford, result);
            Assert.AreEqual(cash, team.Cash, 0.0001);
            Assert.AreEqual(soldiers, team.SoldierCount);
            Assert.True(homeColony.MercenariesList().Contains(merc));
        }

        [Test]
        public void TryHireMercenary_NoBerth() {
            Team team = MakeTeam();
            Soldier merc = FirstMercenary();
            double priceMod = PriceMod(team);
            team.AddCash(homeColony.HirePrice(merc, priceMod) + 10.0);
            while (team.GetSpareBerths() > 0) {
                team.AddSoldier(new Soldier("Berth " + team.SoldierCount, humanRace, 10, 10, 10, 10, 10, GenderType.Male, 1, 0));
            }
            double cash = team.Cash;
            int soldiers = team.SoldierCount;

            Colony.HireMercenaryResult result = homeColony.TryHireMercenary(team, merc, priceMod);

            Assert.AreEqual(Colony.HireMercenaryResult.NoAccommodation, result);
            Assert.AreEqual(cash, team.Cash, 0.0001);
            Assert.AreEqual(soldiers, team.SoldierCount);
            Assert.True(homeColony.MercenariesList().Contains(merc));
        }

        [Test]
        public void TryHireMercenary_Success_SpendsAndAddsSoldier() {
            Team team = MakeTeam();
            Soldier merc = FirstMercenary();
            double priceMod = PriceMod(team);
            double cost = homeColony.HirePrice(merc, priceMod);
            team.AddCash(cost);
            Assert.Greater(team.GetSpareBerths(), 0);
            double cash = team.Cash;
            int soldiers = team.SoldierCount;

            Colony.HireMercenaryResult result = homeColony.TryHireMercenary(team, merc, priceMod);

            Assert.AreEqual(Colony.HireMercenaryResult.Hired, result);
            Assert.AreEqual(cash - cost, team.Cash, 0.0001);
            Assert.AreEqual(soldiers + 1, team.SoldierCount);
            Assert.True(team.SoldiersRO.Contains(merc));
            Assert.False(homeColony.MercenariesList().Contains(merc));
        }

        [Test]
        public void SpecialSale_LeavesCorpsesAndMissionItems() {
            Team team = MakeTeam();
            Equipment kit = new Equipment(medikit);
            Corpse corpse = new Corpse(team.SoldiersRO[0]);
            MissionItem missionItem = new MissionItem("Relic", 1, 1.0);
            team.AddItem(kit);
            team.AddItem(corpse);
            team.AddItem(missionItem);
            Team.SpecialSaleOptions options = new() {
                Weapons = true,
                Armour = true,
                Equipment = true,
                Materials = true,
                MaxLevel = Const.MaxItemLevel
            };

            (int count, double proceeds) = team.QuoteSpecialSale(homeColony, options);
            Assert.AreEqual(1, count);
            Assert.Greater(proceeds, 0.0);

            team.CompleteSpecialSale(homeColony, options, proceeds);

            Assert.AreEqual(0, team.CountItemsInStores(kit));
            Assert.AreEqual(1, team.CountItemsInStores(corpse));
            Assert.AreEqual(1, team.CountItemsInStores(missionItem));
        }

        [Test]
        public void SpecialSale_KeepsLoadoutAndUtilityLoadout() {
            Team team = MakeTeam();
            Soldier soldier = team.SoldiersRO[0];
            Equipment kit = new Equipment(medikit);
            soldier.AddItem(kit, 4);
            Equipment equipped = soldier.InventoryGrouped.Keys.OfType<Equipment>().First(e => e.BaseType == medikit);
            Assert.True(soldier.Equip(equipped));
            soldier.AddLoadout(kit);
            Team.SpecialSaleOptions options = new() {
                Equipment = true,
                IncludeSoldierInventory = true,
                MaxLevel = Const.MaxItemLevel
            };

            (int count, double proceeds) = team.QuoteSpecialSale(homeColony, options);
            Assert.AreEqual(1, count);

            team.CompleteSpecialSale(homeColony, options, proceeds);

            Assert.AreEqual(3, soldier.CountItem(kit));
            Assert.AreEqual(1, soldier.Loadout[kit]);
            Assert.AreEqual(1, soldier.CountUtilityLoadout(kit));
        }

        [Test]
        public void SpecialSale_RespectsMaxLevel() {
            Team team = MakeTeam();
            Weapon cheap = new Weapon(pistol, 0);
            Weapon fine = new Weapon(pistol, 2);
            team.AddItem(cheap);
            team.AddItem(fine);
            Team.SpecialSaleOptions options = new() {
                Weapons = true,
                MaxLevel = 0
            };

            (int count, double proceeds) = team.QuoteSpecialSale(homeColony, options);
            Assert.AreEqual(1, count);

            team.CompleteSpecialSale(homeColony, options, proceeds);

            Assert.AreEqual(0, team.CountItemsInStores(cheap));
            Assert.AreEqual(1, team.CountItemsInStores(fine));
        }

        [Test]
        public void CanDismissSoldier_FalseForLastSoldier() {
            Team team = MakeTeam();
            Assert.AreEqual(1, team.SoldierCount);
            Assert.False(team.CanDismissSoldier());

            team.AddSoldier(new Soldier("Ally", humanRace, 10, 10, 10, 10, 10, GenderType.Male, 1, 0));
            Assert.True(team.CanDismissSoldier());
        }
    }
}
