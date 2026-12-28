namespace SpaceMercs {
    public class HyperGate : OrbitalAO {
        public HyperGate(Star parent, double orbit) : base(orbit, parent) {
            // Empty
        }

        // Overrides
        public override float DrawScale { get { return 1.0f; } }
        public override void SetName(string str) {
            // Nothing to do
        }
        public override Star GetSystem() {
            if (Parent is Star st) return st;
            throw new Exception($"HyperSpace Gate has illegal parent type : {Parent?.GetType()}");
        }
        public override string PrintCoordinates() {
            return Parent.PrintCoordinates() + ".HG";
        }
        public override int GetPopulation(Race? rc = null) => 0;
        public override Planet.PlanetType Type => Planet.PlanetType.HyperGate;
    }
}
