using SpaceMercs.Items;
using System.IO;
using System.Xml;
using static SpaceMercs.Delegates;

namespace SpaceMercs {
    public sealed class GuiSaveFlags {
        public bool ShowLabels { get; set; }
        public bool ShowGridLines { get; set; }
        public bool FadeUnvisited { get; set; }
        public bool ShowRangeCircles { get; set; }
        public bool ShowTradeRoutes { get; set; }
        public bool ShowFlags { get; set; }
        public bool ShowColonies { get; set; }
        public bool ShowPopulation { get; set; }
    }

    internal sealed class GameSession {
        public const string FileVersion = "1.0";

        public Map GalaxyMap { get; set; } = new Map();
        public Team PlayerTeam { get; set; } = Team.Empty();
        public GlobalClock Clock { get; } = new(Const.StartingDate);
        public Travel? TravelDetails { get; set; }
        public ViewMode View { get; set; } = ViewMode.ViewMap;
        public Mission? ThisMission { get; set; }
        public MissionLevel? CurrentLevel { get; set; }
        public MissionResult MissionOutcome { get; set; }
        public LinkedList<Star> RecentlyVisited { get; } = new LinkedList<Star>();
        public bool JustLoaded { get; set; }

        public Star? CurrentSystem { get { return PlayerTeam?.CurrentPosition?.GetSystem(); } }
        public bool MapReady { get { return GalaxyMap.MapIsInitialised; } }
        public bool IsGameOver {
            get {
                return GalaxyMap.MapIsInitialised && (PlayerTeam.PlayerShip.Hull <= 0.0 || PlayerTeam.SoldierCount == 0);
            }
        }

        public void StartNewGame(NewGameSetup ng) {
            PlayerTeam = new Team(ng, StaticData.HumanRace);
            if (PlayerTeam.CurrentPosition is not HabitableAO hao || hao.Colony == null) throw new Exception("Did not set up PlayerTeam correctly - not at home planet!");
        }

        public void LoadFromFile(string strFile, TravelCallbacks travelCallbacks, Action<GuiSaveFlags> applyGuiFlags) {
            XmlDocument xDoc = new XmlDocument();
            xDoc.Load(strFile);
            XmlNodeList xnl = xDoc.GetElementsByTagName("SpaceMercsSaveFile");
            if (xnl.Count == 0) {
                throw new Exception("Unknown File Type - Not a SpaceMercs save Game");
            }
            XmlNode xml = xnl.Item(0)!;
            string version = xml.GetAttributeText("Version");
            double thisVersion = double.Parse(FileVersion);
            double fileVersion = double.Parse(version);
            if (thisVersion != fileVersion) {
                throw new Exception($"Incorrect file version. Expected = {FileVersion}, found {version}.");
            }

            XmlNode xGUI = xml.SelectSingleNode("GUI") ?? throw new Exception("Could not find GUI details in save file");
            GuiSaveFlags flags = new GuiSaveFlags {
                ShowLabels = (xGUI.SelectSingleNode("ShowLabels") != null),
                ShowGridLines = (xGUI.SelectSingleNode("ShowMapGrid") != null),
                FadeUnvisited = (xGUI.SelectSingleNode("FadeStars") != null),
                ShowRangeCircles = (xGUI.SelectSingleNode("ShowRangeCircles") != null),
                ShowTradeRoutes = (xGUI.SelectSingleNode("ShowTradeRoutes") != null),
                ShowFlags = (xGUI.SelectSingleNode("ShowFlags") != null),
                ShowColonies = (xGUI.SelectSingleNode("ShowColonies") != null),
                ShowPopulation = (xGUI.SelectSingleNode("ShowPopulation") != null)
            };
            applyGuiFlags(flags);

            foreach (Race rc in StaticData.Races) rc.Reset();

            DateTime newTime = DateTime.Parse(xml.SelectNodeText("Clock"));
            Clock.SetTime(newTime);

            XmlNode? xMap = xml.SelectSingleNode("Map");
            if (xMap is null) {
                throw new Exception("Could not find Map details in save file");
            }
            Map newMap = new Map(xMap);

            XmlNode? xTeam = xml.SelectSingleNode("Team");
            if (xTeam is null) {
                throw new Exception("Could not find Player Team details in save file");
            }
            Team newTeam = new Team(xTeam, newMap);

            foreach (XmlNode xr in xml.SelectNodesToList("Races/Race")) {
                string strName = xr.GetAttributeText("Name");
                Race r = StaticData.GetRaceByName(strName) ?? throw new Exception("Could not ID Race : " + strName);
                r.LoadAdditionalData(xr, newMap);
            }

            Travel? newTravel = null;
            XmlNode? xTravel = xml.SelectSingleNode("Travel");
            if (xTravel is not null) {
                newTravel = new Travel(xTravel, newTeam, Clock, travelCallbacks);
            }

            GalaxyMap = newMap;
            PlayerTeam = newTeam;
            TravelDetails = newTravel;
        }

        public static (int? Seed, DateTime? clock) GetSaveGameDetails(string strFile) {
            try {
                XmlDocument xDoc = new XmlDocument();
                xDoc.Load(strFile);
                XmlNodeList xnl = xDoc.GetElementsByTagName("SpaceMercsSaveFile");
                if (xnl.Count == 0) return (null, null);
                XmlNode xml = xnl.Item(0)!;

                DateTime newTime = DateTime.Parse(xml.SelectNodeText("Clock"));

                XmlNode? xMap = xml.SelectSingleNode("Map");
                int? seed = xMap?.GetAttributeInt("Seed", null);

                return (seed, newTime);
            }
            catch {
                return (null, null);
            }
        }

        public void SaveToFile(string strFile, GuiSaveFlags flags) {
            using (StreamWriter file = new StreamWriter(strFile)) {
                file.WriteLine("<SpaceMercsSaveFile Version=\"" + FileVersion.ToString() + "\">");

                file.WriteLine("<GUI>");
                if (flags.ShowLabels) file.WriteLine("<ShowLabels/>");
                if (flags.ShowGridLines) file.WriteLine("<ShowMapGrid/>");
                if (flags.ShowRangeCircles) file.WriteLine("<ShowRangeCircles/>");
                if (flags.ShowTradeRoutes) file.WriteLine("<ShowTradeRoutes/>");
                if (flags.FadeUnvisited) file.WriteLine("<FadeStars/>");
                if (flags.ShowFlags) file.WriteLine("<ShowFlags/>");
                if (flags.ShowColonies) file.WriteLine("<ShowColonies/>");
                if (flags.ShowPopulation) file.WriteLine("<ShowPopulation/>");
                file.WriteLine("</GUI>");

                file.WriteLine("<Clock>" + Clock.CurrentTime.ToString() + "</Clock>");
                GalaxyMap.SaveToFile(file, Clock);
                PlayerTeam.SaveToFile(file);

                file.WriteLine("<Races>");
                foreach (Race r in StaticData.Races) {
                    r.SaveAdditionalData(file);
                }
                file.WriteLine("</Races>");

                if (TravelDetails != null) TravelDetails.SaveToFile(file);

                file.WriteLine("</SpaceMercsSaveFile>");
                file.Close();
            }
        }

        public void ClearGame() {
            GalaxyMap.Unload();
            PlayerTeam = Team.Empty();
        }

        public void TickOutsideMission(long elapsedMilliseconds) {
            if (TravelDetails is not null) TravelDetails.ClockTickProcessor();
            if (GalaxyMap.MapIsInitialised) {
                Clock.AddMilliseconds(elapsedMilliseconds);
            }
        }

        public void UpdateCurrentTime(DateTime newTime, ShowMessageDelegate showMessage) {
            DateTime oldTime = Clock.CurrentTime;
            Clock.SetTime(newTime);
            TimeSpan tDiff = (newTime - oldTime);
            CheckPopulationGrowth(tDiff, showMessage);
        }

        public void CheckPopulationGrowth(TimeSpan tDiff, ShowMessageDelegate showMessage) {
            int oldHumanPop = StaticData.HumanRace.Population;
            HashSet<IResearchable> oldUnresearchable = PlayerTeam.UnresearchableItems.ToHashSet();
            int maxLevel = PlayerTeam.MaximumSoldierLevel;

            foreach (Race rc in StaticData.Races) {
                if (!rc.IsPlayer) rc.CheckForNewColonySystems(showMessage, Clock);
                rc.CheckGrowthForAllColonies(Clock);
                rc.CheckColonySeeds(showMessage, tDiff, Clock);
                rc.CheckResearch(tDiff, maxLevel);
            }

            int newHumanPop = StaticData.HumanRace.Population;
            if (newHumanPop != oldHumanPop) {
                showMessage($"The Human population has increased to {newHumanPop}", null);
            }

            IEnumerable<IResearchable> newResearchable = oldUnresearchable.Except(PlayerTeam.UnresearchableItems);
            if (newResearchable.Any()) {
                string msg = $"Human scientists have made technological advances.\n";
                if (newResearchable.OfType<BaseItemType>().Any()) {
                    msg += $"The following new research is now available:\n{String.Join("\n", newResearchable.OfType<BaseItemType>().Select(it => it.Name))}\n";
                }
                if (newResearchable.OfType<MaterialType>().Any()) {
                    msg += $"The following new materials have been discovered:\n{String.Join("\n", newResearchable.OfType<MaterialType>().Select(it => it.Name))}";
                }
                showMessage(msg, null);
            }
        }

        public void ArriveAt(AstronomicalObject aoTo, ShowMessageDelegate showMessage) {
            aoTo.GetSystem().SetVisited();
            showMessage("You have arrived at your destination", null);
            PlayerTeam.SetPosition(aoTo);
            if (PlayerTeam.CurrentPosition is HabitableAO hao && hao.Colony != null) {
                if (!hao.Colony.Owner.Known) {
                    showMessage($"You arrive at a planet colonised by a previously unknown alien race!\nThey announce themselves to be called {hao.Colony.Owner.Name}\nThe {StaticData.HumanRace.Name} race rewards you with {Const.DiscoverAliensCashBonus}cr!", null);
                    hao.Colony.Owner.SetAsKnownBy(PlayerTeam);
                    PlayerTeam.AddCash(Const.DiscoverAliensCashBonus);
                    PlayerTeam.ImproveRelations(StaticData.HumanRace, Const.DiscoverAliensRelationsBonus, showMessage);
                }
            }
            TravelDetails = null;
        }

        public string? GetCannotFlyReason() {
            if (PlayerTeam.PlayerShip.CanFly) return null;
            if (PlayerTeam.PlayerShip.PowerConsumption > PlayerTeam.PlayerShip.PowerGeneration) return "You cannot take off - power consumption exceeds generation!";
            if (PlayerTeam.PlayerShip.Engine == null) return "Your ship doesn't have an engine installed!";
            if (!PlayerTeam.PlayerShip.EngineEnabled) return "Your ship's engine is powered down!";
            if (PlayerTeam.GetSpareBerths() < 0) return "You can't travel as you don't have enough accommodation\nfor all your active soldiers!";
            return "Cannot take off - Unspecified reason (possible bug?)";
        }

        public void StartTravel(AstronomicalObject destination, float journeyTime, TravelCallbacks callbacks) {
            TravelDetails = new Travel(PlayerTeam.CurrentPosition, destination, journeyTime, PlayerTeam, Clock, callbacks);
        }

        public void FoundColony(ShowMessageDelegate showMessage) {
            if (PlayerTeam.CurrentPosition is not HabitableAO hao) return;
            Race? systemOwner = hao.GetSystem().Owner;
            Race? sectorOwner = hao.GetSystem().Sector.Inhabitant;
            hao.SetupBase(StaticData.HumanRace, 1, Clock);
            if (systemOwner == null) {
                StaticData.HumanRace.AddSystem(hao.GetSystem());
            }
            PlayerTeam.PlayerShip.RemoveColonyBuilder(hao);
            showMessage("Colony Founded.\nYour renown has increased with the human race!", null);
            if (systemOwner != null && systemOwner != StaticData.HumanRace) {
                PlayerTeam.ImproveRelations(systemOwner, Const.FoundColonyInContestedSystemRelationsPenalty, showMessage, "your colony in their claimed system");
            }
            else if (sectorOwner != null && sectorOwner != StaticData.HumanRace) {
                PlayerTeam.ImproveRelations(sectorOwner, Const.FoundColonyInHomeSectorRelationsPenalty, showMessage, "your colony in their home sector");
            }
        }

        public void BeginMission(Mission m) {
            ThisMission = m;
            if (!m.Soldiers.Any()) ThisMission.Initialise();
        }

        public void AbortMissionStart() {
            MissionOutcome = MissionResult.Aborted;
            ThisMission!.ClearSoldiers();
            ThisMission = null;
        }

        public void DeployMission(IEnumerable<Soldier> selected) {
            if (ThisMission is null) throw new Exception("Starting MissionView with empty mission!");
            ThisMission.AddSoldiers(selected);
            CurrentLevel = ThisMission.GetOrCreateCurrentLevel();
            CurrentLevel.AddSoldiers(selected);
            Random rnd = new Random();
            Clock.AddHours(4.0 + rnd.NextDouble() * 2.0);
        }

        public void ResumeMission() {
            if (ThisMission is null) throw new Exception("Starting MissionView with empty mission!");
            CurrentLevel = ThisMission.GetOrCreateCurrentLevel();
        }

        public void AnnounceFirstContact(ShowMessageDelegate showMessage) {
            Race? ra = ThisMission?.RacialOpponent;
            if (ra is not null && !ra.Known) {
                showMessage($"Your opponents on this mission are from a previously unknown alien race!\nThey claim the name of their species is {ra.Name}\nThe {StaticData.HumanRace.Name} race rewards you with {Const.DiscoverAliensCashBonus}cr!", null);
                ra.SetAsKnownBy(PlayerTeam);
                PlayerTeam.AddCash(Const.DiscoverAliensCashBonus);
                PlayerTeam.ImproveRelations(StaticData.HumanRace, Const.DiscoverAliensRelationsBonus, showMessage);
            }
        }

        public void CeaseMission(MissionResult outcome, ShowMessageDelegate showMessage, ShowMessageDelegate announceMessage) {
            MissionOutcome = outcome;
            if (PlayerTeam is null) throw new Exception("PlayerTeam is null in CeaseMission()");
            if (PlayerTeam.CurrentPosition is null) throw new Exception("PlayerTeam.CurrentPosition is null in CeaseMission()");
            if (ThisMission is null) throw new Exception("ThisMission is null in CeaseMission()");
            Colony? thisColony = PlayerTeam.CurrentPositionHAO?.Colony;

            PlayerTeam.CeaseMission();
            Random rnd = new Random();

            if ((MissionOutcome == MissionResult.Evacuated || MissionOutcome == MissionResult.Aborted) && TravelDetails == null && ThisMission.Goal != Mission.MissionGoal.Countdown) {
                ThisMission.ResetMission();
                if (PlayerTeam.CurrentPositionHAO?.Colony != null) PlayerTeam.CurrentPositionHAO.Colony.AddMission(ThisMission);
                else PlayerTeam.CurrentPositionHAO?.AddMission(ThisMission);
            }

            View = ViewMode.ViewSystem;

            if (MissionOutcome == MissionResult.Victory) {
                PlayerTeam.RegisterMissionCompletion(ThisMission);
                if (TravelDetails != null) {
                    if (ThisMission.ShipTarget is null) throw new Exception("ThisMission.ShipTarget is null in CeaseMission()");
                    double dBounty = ThisMission.ShipTarget.EstimatedBountyValue * (0.5 + rnd.NextDouble());
                    if (ThisMission.Type == Mission.MissionType.RepelBoarders) {
                        showMessage("You have repelled the boarders.\nYou search the attacking vessel and retrieve " + dBounty.ToString("N2") + " credits in bounty", null);
                        PlayerTeam.AddCash(dBounty);
                    }
                    else if (ThisMission.Type == Mission.MissionType.BoardingParty) {
                        showMessage("You successfully neutralise the enemy crew\nYou receive " + dBounty.ToString("N2") + " credits in bounty", null);
                        PlayerTeam.AddCash(dBounty);
                    }
                    else throw new NotImplementedException();
                }
                else {
                    if (ThisMission.Goal == Mission.MissionGoal.Gather) {
                        showMessage($"You returned safely to your ship\nYou can sell any gathered {ThisMission.MItem}s at the nearest Colony\nBonus Experience = {ThisMission.ExperienceEach}xp each", null);
                    }
                    else if (ThisMission.Goal == Mission.MissionGoal.FindItem && ThisMission.MItem is not null) {
                        if (ThisMission.MItem.IsPrecursorCore) {
                            showMessage($"You marvel at the extraordinary {ThisMission.MItem} pulsating with alien power.\nYou can sell it for a large reward\nor swap it for renown with any alien race at their Homeworld\nBonus Experience = {ThisMission.ExperienceEach}xp each", null);
                            PlayerTeam.RegisterMissionItem(ThisMission.MItem);
                        }
                        else if (ThisMission.MItem.IsSpaceHulkCore) {
                            showMessage($"You examine the mysterious {ThisMission.MItem}, full of encrypted alien knowledge.\nYou can sell it for a large reward\nor swap it for renown with any alien race at their Homeworld\nBonus Experience = {ThisMission.ExperienceEach}xp each", null);
                            PlayerTeam.RegisterMissionItem(ThisMission.MItem);
                        }
                        else {
                            showMessage($"You return the {ThisMission.MItem} to the mission agent\nCash Reward = {ThisMission.Reward:0.##}cr\nBonus Experience = {ThisMission.ExperienceEach}xp each", null);
                            if (!PlayerTeam.RemoveItemFromStoresOrSoldiers(ThisMission.MItem)) throw new Exception("Could not find quest item on Team");
                        }
                    }
                    else if (ThisMission.Goal == Mission.MissionGoal.Artifact) {
                        showMessage($"You analyse the {ThisMission.MItem} and marvel at the extraordinary workmanship!\nYour new artifact is stored securely in the ship's hold\nBonus Experience = {ThisMission.ExperienceEach}xp each", null);
                        IItem? artifact = ThisMission.MItem?.LegendaryItem;
                        if (!PlayerTeam.RemoveItemFromStoresOrSoldiers(ThisMission.MItem)) throw new Exception("Could not find quest item on Team");
                        PlayerTeam.AddItem(artifact);
                    }
                    else showMessage("You were victorious\nCash Reward = " + ThisMission.Reward.ToString("0.##") + "cr\nBonus Experience = " + ThisMission.ExperienceEach + "xp each", null);
                    PlayerTeam.AddCash(ThisMission.Reward);
                    foreach (Soldier s in ThisMission.Soldiers) {
                        s.AddExperience(ThisMission.ExperienceEach);
                    }
                    foreach (Soldier s in ThisMission.Psylinked) {
                        s.AddExperience((int)(ThisMission.Experience * Const.PsylinkExperienceFraction));
                    }

                    if (thisColony is not null) {
                        PlayerTeam.ImproveRelations(thisColony.Owner, ThisMission.Experience / Const.RelationsExpPenaltyScaleColony, announceMessage);

                        if (thisColony.CanGrow) {
                            double expFract = ThisMission.Experience / thisColony.GetAverageMissionExperience();
                            double nDaysThisGrowth = (thisColony.dtNextGrowth - thisColony.dtLastGrowth).TotalDays;
                            double nDays = nDaysThisGrowth * expFract * Const.ColonyMissionGrowthRate;
                            TimeSpan tDiff = TimeSpan.FromDays(nDays);
                            thisColony.UpdateGrowthProgress(tDiff, Clock);
                        }
                    }
                    else if (PlayerTeam.CurrentPosition.GetSystem().Owner is Race ra) {
                        PlayerTeam.ImproveRelations(ra, ThisMission.Experience / Const.RelationsExpPenaltyScale, announceMessage);
                    }
                }
            }
            else if (MissionOutcome == MissionResult.Evacuated) {
                if (ThisMission.MItem != null) PlayerTeam.RemoveItemFromStoresOrSoldiers(ThisMission.MItem, 10000);
            }

            Clock.AddHours(4.0 + rnd.NextDouble() * 2.0);

            if (TravelDetails != null) {
                TravelDetails.ResumeTravelling();
            }

            foreach (Soldier s in ThisMission.Soldiers) {
                s.CheckForLevelUp(announceMessage);
            }
            foreach (Soldier s in ThisMission.Psylinked) {
                s.CheckForLevelUp(announceMessage);
            }
        }
    }
}
