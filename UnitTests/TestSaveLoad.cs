using SpaceMercs;

namespace UnitTests {
    public class TestSaveLoad {
        private readonly List<string> tempFiles = [];

        [SetUp]
        public void Setup() {
            Assert.IsTrue(StaticData.LoadAll());
        }

        [TearDown]
        public void TearDown() {
            foreach (string file in tempFiles) {
                if (File.Exists(file)) File.Delete(file);
            }
            tempFiles.Clear();
        }

        private string TempSavePath() {
            string path = Path.Combine(Path.GetTempPath(), "spacemercs-test-" + Guid.NewGuid().ToString("N") + ".sav");
            tempFiles.Add(path);
            return path;
        }

        private static NewGameSetup MakeSetup(int seed = 4242) {
            Race human = StaticData.HumanRace ?? throw new Exception("Could not find Human Race");
            return new NewGameSetup {
                Seed = seed,
                StarsPerSector = Const.DefaultStarsPerSector,
                PlanetDensity = Const.DefaultPlanetDensity,
                CivSize = 15,
                AlienCivSize = 15,
                PlayerName = "Test Name",
                Strength = human.Strength,
                Agility = human.Agility,
                Insight = human.Insight,
                Toughness = human.Toughness,
                Endurance = human.Endurance
            };
        }

        private static GameSession StartSession(int seed = 4242) {
            GameSession session = new GameSession();
            NewGameSetup setup = MakeSetup(seed);
            session.GalaxyMap.Generate(setup, session.Clock);
            session.StartNewGame(setup);
            return session;
        }

        private static TravelCallbacks DummyTravelCallbacks() {
            return new TravelCallbacks {
                ShowMessage = (_, _) => { },
                ShowConfirmation = (_, _, _) => { },
                MessageActive = () => false,
                UpdateCurrentTime = _ => { },
                ArriveAt = _ => { },
                RunMission = _ => { },
                Aspect = () => 1f
            };
        }

        [Test]
        public void SaveLoad_PreservesMapTeamAndClock() {
            GameSession session = StartSession();
            session.PlayerTeam.AddCash(17.5);
            session.Clock.AddHours(6);
            string location = session.PlayerTeam.CurrentPosition.PrintCoordinates();
            double cash = session.PlayerTeam.Cash;
            int soldiers = session.PlayerTeam.SoldierCount;
            double hull = session.PlayerTeam.PlayerShip.Hull;
            DateTime clock = session.Clock.CurrentTime;
            int seed = session.GalaxyMap.MapSeed;

            string path = TempSavePath();
            session.SaveToFile(path, new GuiSaveFlags { ShowLabels = true, ShowColonies = true });

            GameSession loaded = new GameSession();
            GuiSaveFlags? loadedFlags = null;
            loaded.LoadFromFile(path, DummyTravelCallbacks(), flags => loadedFlags = flags);

            Assert.IsNotNull(loadedFlags);
            Assert.True(loadedFlags!.ShowLabels);
            Assert.True(loadedFlags.ShowColonies);
            Assert.False(loadedFlags.ShowGridLines);
            Assert.AreEqual(seed, loaded.GalaxyMap.MapSeed);
            Assert.AreEqual(clock, loaded.Clock.CurrentTime);
            Assert.AreEqual(cash, loaded.PlayerTeam.Cash, 0.0001);
            Assert.AreEqual(soldiers, loaded.PlayerTeam.SoldierCount);
            Assert.AreEqual(hull, loaded.PlayerTeam.PlayerShip.Hull, 0.0001);
            Assert.AreEqual(location, loaded.PlayerTeam.CurrentPosition.PrintCoordinates());
            Assert.AreEqual("Test Name", loaded.PlayerTeam.SoldiersRO[0].Name);
        }

        [Test]
        public void LoadFromFile_UnknownRoot_Throws() {
            string path = TempSavePath();
            File.WriteAllText(path, "<NotASave><Clock>2150-01-01</Clock></NotASave>");
            GameSession session = new GameSession();
            Exception ex = Assert.Throws<Exception>(() => session.LoadFromFile(path, DummyTravelCallbacks(), _ => { }))!;
            Assert.That(ex.Message, Does.Contain("Not a SpaceMercs save Game"));
        }

        [Test]
        public void LoadFromFile_WrongVersion_Throws() {
            GameSession session = StartSession();
            string path = TempSavePath();
            session.SaveToFile(path, new GuiSaveFlags());
            string text = File.ReadAllText(path).Replace("Version=\"1.0\"", "Version=\"9.9\"");
            File.WriteAllText(path, text);

            GameSession loaded = new GameSession();
            Exception ex = Assert.Throws<Exception>(() => loaded.LoadFromFile(path, DummyTravelCallbacks(), _ => { }))!;
            Assert.That(ex.Message, Does.Contain("Incorrect file version"));
        }

        [Test]
        public void GetSaveGameDetails_ReturnsSeedAndClock() {
            GameSession session = StartSession(777);
            session.Clock.AddHours(3);
            string path = TempSavePath();
            session.SaveToFile(path, new GuiSaveFlags());

            (int? seed, DateTime? clock) = GameSession.GetSaveGameDetails(path);
            Assert.AreEqual(777, seed);
            Assert.AreEqual(session.Clock.CurrentTime, clock);
        }

        [Test]
        public void GetSaveGameDetails_NonSaveFile_ReturnsNulls() {
            string path = TempSavePath();
            File.WriteAllText(path, "<NotASave/>");
            (int? seed, DateTime? clock) = GameSession.GetSaveGameDetails(path);
            Assert.IsNull(seed);
            Assert.IsNull(clock);
        }
    }
}
