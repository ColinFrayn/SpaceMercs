using SpaceMercs;
using System.Drawing;
using System.Xml;

namespace UnitTests {
    public class TestMissionMap {
        private OrbitalAO home = null!;
        private Race humanRace = null!;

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
            home = humanRace.HomePlanet ?? throw new Exception("Home planet was not generated");
        }

        private Mission MakeMission(Mission.MissionType type, int seed, bool withShip = false) {
            string shipXml = "";
            if (withShip) {
                Ship ship = new Ship(StaticData.GetStarterShip() ?? throw new Exception("Could not find starter ship"));
                using MemoryStream stream = new MemoryStream();
                using StreamWriter writer = new StreamWriter(stream);
                ship.SaveToFile(writer);
                writer.Flush();
                shipXml = System.Text.Encoding.UTF8.GetString(stream.ToArray());
            }

            XmlDocument xml = new XmlDocument();
            xml.LoadXml($"""
                <Mission>
                 <Type>{type}</Type>
                 <Goal>KillAll</Goal>
                 {shipXml}
                 <Enemy>Bugs</Enemy>
                 <TimeCost>0</TimeCost>
                 <Reward>0</Reward>
                 <Diff>3</Diff>
                 <LevelCount>2</LevelCount>
                 <CurrentLevel>0</CurrentLevel>
                 <Seed>{seed}</Seed>
                 <Size>2</Size>
                </Mission>
                """);
            return new Mission(xml.DocumentElement!, home);
        }

        private static MissionLevel GenerateLevel(Mission mission) {
            return mission.GetOrCreateCurrentLevel();
        }

        private static int TileChecksum(MissionLevel level) {
            int hash = 17;
            for (int y = 0; y < level.Height; y++) {
                for (int x = 0; x < level.Width; x++) {
                    hash = (hash * 31) + (int)level.Map[x, y];
                }
            }
            return hash;
        }

        private Soldier MakeSoldier() {
            Soldier s = new Soldier("Bob", humanRace, 10, 10, 10, 10, 10, GenderType.Male, 1, 0);
            s.ResetForBattle();
            return s;
        }

        private void AssertConnectedMap(Mission.MissionType type, int seed, bool withShip = false) {
            MissionLevel level = GenerateLevel(MakeMission(type, seed, withShip));
            Assert.Greater(level.Width, 0);
            Assert.Greater(level.Height, 0);
            Assert.IsNotEmpty(level.EntryPoints);
            Assert.IsNotEmpty(level.ExitPoints);

            foreach (Point pt in level.EntryPoints.Concat(level.ExitPoints)) {
                Assert.AreEqual(MissionLevel.TileType.Floor, level.Map[pt.X, pt.Y]);
            }

            Point start = level.EntryPoints.First();
            Point end = level.ExitPoints.First();
            List<Point>? path = level.ShortestPath(MakeSoldier(), start, end, 0, false, ignoreEntities: true);
            Assert.IsNotNull(path);
            Assert.IsNotEmpty(path!);
        }

        [Test]
        public void CaveMap_HasEntranceExitAndPath() {
            AssertConnectedMap(Mission.MissionType.Caves, 101);
        }

        [Test]
        public void DungeonMap_HasEntranceExitAndPath() {
            AssertConnectedMap(Mission.MissionType.AbandonedCity, 202);
        }

        [Test]
        public void ShipMap_HasEntranceExitAndPath() {
            AssertConnectedMap(Mission.MissionType.BoardingParty, 303, withShip: true);
        }

        [Test]
        public void SameSeed_RebuildsSameCaveMap() {
            MissionLevel first = GenerateLevel(MakeMission(Mission.MissionType.Caves, 404));
            MissionLevel second = GenerateLevel(MakeMission(Mission.MissionType.Caves, 404));
            Assert.AreEqual(first.Width, second.Width);
            Assert.AreEqual(first.Height, second.Height);
            Assert.AreEqual(TileChecksum(first), TileChecksum(second));
            Assert.AreEqual(first.EntryPoints.First(), second.EntryPoints.First());
            Assert.AreEqual(first.ExitPoints.First(), second.ExitPoints.First());
        }

        [Test]
        public void CanSee_OpenFloor_IsClear() {
            MissionLevel level = GenerateLevel(MakeMission(Mission.MissionType.Caves, 505));
            Point? from = null;
            Point? to = null;
            for (int y = 1; y < level.Height - 1 && from is null; y++) {
                for (int x = 1; x < level.Width - 4; x++) {
                    if (level.Map[x, y] == MissionLevel.TileType.Floor &&
                        level.Map[x + 1, y] == MissionLevel.TileType.Floor &&
                        level.Map[x + 2, y] == MissionLevel.TileType.Floor &&
                        level.Map[x + 3, y] == MissionLevel.TileType.Floor) {
                        from = new Point(x, y);
                        to = new Point(x + 3, y);
                        break;
                    }
                }
            }
            Assert.IsNotNull(from);
            Assert.IsTrue(level.CanSee(from!.Value, to!.Value));
        }

        [Test]
        public void CanSee_WallBetweenFloors_IsBlocked() {
            MissionLevel level = GenerateLevel(MakeMission(Mission.MissionType.AbandonedCity, 606));
            Point? from = null;
            Point? to = null;
            for (int y = 1; y < level.Height - 1 && from is null; y++) {
                for (int x = 1; x < level.Width - 3; x++) {
                    if (level.Map[x, y] == MissionLevel.TileType.Floor &&
                        MissionLevel.IsObstruction(level.Map[x + 1, y]) &&
                        level.Map[x + 2, y] == MissionLevel.TileType.Floor) {
                        from = new Point(x, y);
                        to = new Point(x + 2, y);
                        break;
                    }
                }
            }
            Assert.IsNotNull(from, "Expected a wall with floor on both sides");
            Assert.IsFalse(level.CanSee(from!.Value, to!.Value));
        }
    }
}
