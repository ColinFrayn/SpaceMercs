using SpaceMercs;

namespace UnitTests {
    internal class TestUtils {
        internal static Team TestTeam() {
            Race rc = StaticData.GetRaceByName("Human") ?? throw new Exception("Could not ID Human race");
            NewGameSetup setup = new NewGameSetup {
                PlayerName = "Test Name",
                Strength = rc.Strength,
                Agility = rc.Agility,
                Insight = rc.Insight,
                Toughness = rc.Toughness,
                Endurance = rc.Endurance
            };
            Team team = new Team(setup, rc);
            team.PlayerShip.AddBuiltEquipmentAutoSlot(StaticData.GetShipEquipmentByName("Cabin") ?? throw new Exception("Could not find Cabin equipment"));
            return team;
        }
    }
}
