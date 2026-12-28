using SpaceMercs;
using SpaceMercs.Items;
using System.Xml;

namespace UnitTests {
    public class TestResearch {
        private Race humanRace = null!;
        private Race ogrish = null!;
        private WeaponType magFrag = null!;
        private WeaponType quadShotgun = null!;
        private Requirements requirements = null!;

        [SetUp]
        public void Setup() {
            Assert.IsTrue(StaticData.LoadAll());
            humanRace = StaticData.HumanRace ?? throw new Exception("Could not find Human Race");
            ogrish = StaticData.GetRaceByName("Ogrish") ?? throw new Exception("Could not find Ogrish");
            magFrag = StaticData.GetWeaponTypeByName("MagFrag") ?? throw new Exception("Could not find MagFrag");
            quadShotgun = StaticData.GetWeaponTypeByName("Quad Shotgun") ?? throw new Exception("Could not find Quad Shotgun");
            requirements = magFrag.Requirements ?? throw new Exception("MagFrag has no requirements");

            Map galaxy = new Map();
            galaxy.Generate(new NewGameSetup {
                Seed = 12345,
                StarsPerSector = Const.DefaultStarsPerSector,
                PlanetDensity = Const.DefaultPlanetDensity,
                CivSize = 80,
                AlienCivSize = 15,
                PlayerName = "Test Name",
                Strength = humanRace.Strength,
                Agility = humanRace.Agility,
                Insight = humanRace.Insight,
                Toughness = humanRace.Toughness,
                Endurance = humanRace.Endurance
            }, new GlobalClock(Const.StartingDate));

            Assert.GreaterOrEqual(humanRace.SystemCount, 1);
            Assert.GreaterOrEqual(humanRace.Population, 62);
            Assert.AreEqual(350, requirements.CashCost);
            Assert.AreEqual(10, requirements.MinLevel);
            Assert.That(requirements.Description, Does.Contain("Armoury"));
        }

        private static IItem MakeMaterial(string name) {
            XmlDocument xml = new XmlDocument();
            xml.LoadXml($"<Material Type=\"{name}\"/>");
            return Utils.LoadItem(xml.DocumentElement) ?? throw new Exception($"Could not load {name}");
        }

        private Team MakeQualifiedTeam() {
            Team team = TestUtils.TestTeam();
            team.SetPosition(humanRace.HomePlanet);
            team.AddCash(requirements.CashCost);
            team.AddSoldier(new Soldier("Veteran", humanRace, 10, 10, 10, 10, 10, GenderType.Male, requirements.MinLevel, 0));
            team.PlayerShip.AddBuiltEquipmentAutoSlot(StaticData.GetShipEquipmentByName("Armoury") ?? throw new Exception("Could not find Armoury"));
            foreach ((MaterialType mat, int count) in requirements.RequiredMaterials) {
                team.AddItem(MakeMaterial(mat.Name), count);
            }
            ogrish.SetAsKnownBy(team);
            while (team.GetRelations(ogrish) < requirements.RequiredRaceRelations[ogrish]) {
                team.ImproveRelations(ogrish, 1000, (_, _) => { });
            }
            humanRace.CompleteResearch(quadShotgun);
            return team;
        }

        [Test]
        public void MagFrag_FullyQualifiedTeam_MeetsRequirements() {
            Team team = MakeQualifiedTeam();
            Assert.True(requirements.TeamMeetsRequirements(team));
            Assert.True(requirements.TeamMeetsBasicRequirements(team));
        }

        [Test]
        public void MagFrag_InsufficientCash_FailsResearchButNotViewing() {
            Team team = MakeQualifiedTeam();
            Assert.True(team.TrySpend(team.Cash));

            Assert.False(requirements.TeamMeetsRequirements(team));
            Assert.True(requirements.TeamMeetsBasicRequirements(team));
        }

        [Test]
        public void MagFrag_MissingMaterials_FailsResearchButNotViewing() {
            Team team = TestUtils.TestTeam();
            team.SetPosition(humanRace.HomePlanet);
            team.AddCash(requirements.CashCost);
            team.AddSoldier(new Soldier("Veteran", humanRace, 10, 10, 10, 10, 10, GenderType.Male, requirements.MinLevel, 0));
            team.PlayerShip.AddBuiltEquipmentAutoSlot(StaticData.GetShipEquipmentByName("Armoury") ?? throw new Exception("Could not find Armoury"));
            ogrish.SetAsKnownBy(team);
            while (team.GetRelations(ogrish) < requirements.RequiredRaceRelations[ogrish]) {
                team.ImproveRelations(ogrish, 1000, (_, _) => { });
            }
            humanRace.CompleteResearch(quadShotgun);

            Assert.False(requirements.TeamMeetsRequirements(team));
            Assert.True(requirements.TeamMeetsBasicRequirements(team));
        }

        [Test]
        public void MagFrag_LowSoldierLevel_FailsResearchAndViewing() {
            Team team = MakeQualifiedTeam();
            team.RemoveSoldier(team.SoldiersRO.First(s => s.Level >= requirements.MinLevel));

            Assert.Less(team.MaximumSoldierLevel, requirements.MinLevel);
            Assert.False(requirements.TeamMeetsRequirements(team));
            Assert.False(requirements.TeamMeetsBasicRequirements(team));
        }

        [Test]
        public void MagFrag_PowerDeficit_FailsResearch() {
            Team team = MakeQualifiedTeam();
            int coreRoom = -1;
            for (int i = 0; i < team.PlayerShip.Type.Rooms.Count; i++) {
                if ((team.PlayerShip.GetEquipmentByRoomID(i)?.Generate ?? 0) > 0) {
                    coreRoom = i;
                    break;
                }
            }
            Assert.GreaterOrEqual(coreRoom, 0);
            team.PlayerShip.SalvageRoom(coreRoom, (_, confirm, _) => confirm());

            Assert.Greater(team.PlayerShip.PowerConsumption, team.PlayerShip.PowerGeneration);
            Assert.False(requirements.TeamMeetsRequirements(team));
        }

        [Test]
        public void MagFrag_MissingArmoury_FailsResearch() {
            Team team = MakeQualifiedTeam();
            int armouryRoom = -1;
            for (int i = 0; i < team.PlayerShip.Type.Rooms.Count; i++) {
                if (team.PlayerShip.GetEquipmentByRoomID(i)?.Armoury == true) {
                    armouryRoom = i;
                    break;
                }
            }
            Assert.GreaterOrEqual(armouryRoom, 0);
            team.PlayerShip.SalvageRoom(armouryRoom, (_, confirm, _) => confirm());

            Assert.False(team.PlayerShip.HasArmoury);
            Assert.False(requirements.TeamMeetsRequirements(team));
        }

        [Test]
        public void MagFrag_UnknownOrLowRelations_FailsResearchAndViewing() {
            Team unmet = TestUtils.TestTeam();
            unmet.SetPosition(humanRace.HomePlanet);
            unmet.AddCash(requirements.CashCost);
            unmet.AddSoldier(new Soldier("Veteran", humanRace, 10, 10, 10, 10, 10, GenderType.Male, requirements.MinLevel, 0));
            unmet.PlayerShip.AddBuiltEquipmentAutoSlot(StaticData.GetShipEquipmentByName("Armoury") ?? throw new Exception("Could not find Armoury"));
            foreach ((MaterialType mat, int count) in requirements.RequiredMaterials) {
                unmet.AddItem(MakeMaterial(mat.Name), count);
            }
            humanRace.CompleteResearch(quadShotgun);

            Assert.False(ogrish.Known);
            Assert.False(requirements.TeamMeetsRequirements(unmet));
            Assert.False(requirements.TeamMeetsBasicRequirements(unmet));

            ogrish.SetAsKnownBy(unmet);
            Assert.Less(unmet.GetRelations(ogrish), requirements.RequiredRaceRelations[ogrish]);
            Assert.False(requirements.TeamMeetsRequirements(unmet));
            Assert.False(requirements.TeamMeetsBasicRequirements(unmet));
        }

        [Test]
        public void MagFrag_MissingPrerequisite_FailsResearchAndViewing() {
            Team team = TestUtils.TestTeam();
            team.SetPosition(humanRace.HomePlanet);
            team.AddCash(requirements.CashCost);
            team.AddSoldier(new Soldier("Veteran", humanRace, 10, 10, 10, 10, 10, GenderType.Male, requirements.MinLevel, 0));
            team.PlayerShip.AddBuiltEquipmentAutoSlot(StaticData.GetShipEquipmentByName("Armoury") ?? throw new Exception("Could not find Armoury"));
            foreach ((MaterialType mat, int count) in requirements.RequiredMaterials) {
                team.AddItem(MakeMaterial(mat.Name), count);
            }
            ogrish.SetAsKnownBy(team);
            while (team.GetRelations(ogrish) < requirements.RequiredRaceRelations[ogrish]) {
                team.ImproveRelations(ogrish, 1000, (_, _) => { });
            }

            Assert.False(humanRace.HasResearched(quadShotgun));
            Assert.False(requirements.TeamMeetsRequirements(team));
            Assert.False(requirements.TeamMeetsBasicRequirements(team));
        }
    }
}
