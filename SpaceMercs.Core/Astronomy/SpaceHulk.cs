using System.IO;
using System.Xml;

namespace SpaceMercs {
    public class SpaceHulk : OrbitalAO {
        public SpaceHulk(Star parent) : base(0d, parent) {
            // Set it up with a placeholder orbit
            AxialRotationPeriod = Const.DayLength * 2.5d;
        }
        
        public void SetupSpaceHulkMissions(Random rnd, Team playerTeam) {
            Mission mh = Mission.CreateSpaceHulkMission(this, rnd, playerTeam);
            AddMission(mh);
            Mission? ma = Mission.TryCreateSpaceHulkArtifactMission(this, rnd, playerTeam);
            if (ma is not null) AddMission(ma);
        }

        // Overrides
        public override float DrawScale { get { return 1.8f; } }
        public override void SetName(string str) {
            // Nothing to do
        }
        public override Star GetSystem() {
            if (Parent is Star st) return st;
            throw new Exception($"SpaceHulk Gate has illegal parent type : {Parent?.GetType()}");
        }
        public override string PrintCoordinates() {
            return Parent.PrintCoordinates() + ".SH";
        }
        public override int GetPopulation(Race? rc = null) => 0;
        public override Planet.PlanetType Type => Planet.PlanetType.SpaceHulk;
        public override void SaveToFile(StreamWriter file, GlobalClock clock) {
            file.WriteLine(" <SpaceHulk>");
            file.WriteLine("  <Orbit>" + Math.Round(OrbitalDistance, 0).ToString() + "</Orbit>");
            SaveMissions(file);
            file.WriteLine(" </SpaceHulk>");
        }
        public void LoadFromFile(Star parent, XmlNode xml) {
            Parent = parent;
            OrbitalDistance = xml.SelectNodeDouble("Orbit", 0.0);
            LoadMissions(xml);
        }
    }
}
