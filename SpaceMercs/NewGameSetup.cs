namespace SpaceMercs {
    public sealed class NewGameSetup {
        public int Seed { get; init; }
        public int StarsPerSector { get; init; }
        public int PlanetDensity { get; init; }
        public int CivSize { get; init; }
        public int AlienCivSize { get; init; }
        public string PlayerName { get; init; } = "Unnamed";
        public int Strength { get; init; }
        public int Agility { get; init; }
        public int Insight { get; init; }
        public int Toughness { get; init; }
        public int Endurance { get; init; }
    }
}
