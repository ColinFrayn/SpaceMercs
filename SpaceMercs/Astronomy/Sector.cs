using OpenTK.Mathematics;
using System.IO;
using System.Xml;

namespace SpaceMercs {
    public class Sector {
        private readonly List<Star> Stars = new List<Star>();
        public Race? Inhabitant = null;
        public int SectorX { get; private set; }
        public int SectorY { get; private set; }
        public Map ParentMap { get; private set; }
        public int Seed => ParentMap.MapSeed ^ ((SectorX * 85091) + (SectorY * 29527)) ^ ((SectorX * 34501) + (SectorY * 61819));
        public IReadOnlyList<Star> AllStars { get { return Stars; } }
        public int SectorRing => Math.Max(Math.Abs(SectorX), Math.Abs(SectorY));

        public Sector() {
            ParentMap = Map.Empty;
        }
        public Sector(int sx, int sy, Map map) {
            SectorX = sx;
            SectorY = sy;
            ParentMap = map;
            Generate();
        }
        public Sector(XmlNode xml, Map map) {
            SectorX = xml.GetAttributeInt("X");
            SectorY = xml.GetAttributeInt("Y");
            ParentMap = map;
            Inhabitant = StaticData.GetRaceByName(xml.GetAttributeText("Inhabitant")); // May be blank

            IEnumerable<XmlNode> xStars = xml.SelectNodesToList("Star");
            if (xStars.Any()) {
                foreach (XmlNode xmls in xStars) {
                    Star st = new Star(xmls, this);
                    Stars.Add(st);
                }
            }
            else {
                Generate();
            }
        }
        public static Sector Empty { get { return new Sector(); } }

        private void Generate() {
            int seed = Seed; // Non-random seed; repeatable
            Random rand = new Random(seed);
            // Setup the stars in this sector
            float yoffset = (float)(((SectorY * 2) - 1) * Const.SectorSize) / 2.0f;
            float xoffset = (float)(((SectorX * 2) - 1) * Const.SectorSize) / 2.0f;
            for (int sno = 0; sno < ParentMap.StarsPerSector; sno++) {
                float X, Y;
                do {
                    // Create a star somewhere in the sector, but avoid the edges (so we don't end up overlapping with other stars in other sectors.)
                    // Note we can't really just check the neighbouring sectors, because then the details of this sector would depend on which other sectors were built first, which would make this unrepeatable.
                    X = (float)rand.NextDouble() * ((float)Const.SectorSize * 0.96f) + xoffset + ((float)Const.SectorSize * 0.02f);
                    Y = (float)rand.NextDouble() * ((float)Const.SectorSize * 0.96f) + yoffset + ((float)Const.SectorSize * 0.02f);
                } while (CheckProximity(X, Y));
                Star st = new Star(X, Y, rand.Next(10000000), this, sno);
                Stars.Add(st);
            }
        }

        // Save this sector to an Xml file
        public void SaveToFile(StreamWriter file, GlobalClock clock) {
            file.WriteLine($" <Sector X=\"{SectorX}\" Y=\"{SectorY}\" Inhabitant=\"{((Inhabitant == null) ? "" : Inhabitant.Name)}\">");
            foreach (Star st in Stars) {
                st.SaveToFile(file, clock);
            }
            file.WriteLine(" </Sector>");
        }
        public bool ShouldBeSaved() {
            foreach (Star st in Stars) {
                if (st.Owner != null || st.Visited || st.Scanned || st.Renamed) return true;
            }
            return false;
        }

            // Is this star too close to another? Note that we need to check neighbouring sectors, too...
        private bool CheckProximity(double x, double y) {
            double MD2 = Const.MinStarDistance * Const.MinStarDistance;
            foreach (Star st in Stars) {
                double dx = st.MapPos.X - x;
                double dy = st.MapPos.Y - y;
                double r2 = (dx * dx) + (dy * dy);
                if (r2 < MD2) return true;
            }
            return false;
        }

        public Star? CheckHover(double x, double y, double fMapViewZ) {
            foreach (Star st in Stars) {
                double dx = x - st.MapPos.X;
                double dy = y - st.MapPos.Y;
                double d2 = (dx * dx) + (dy * dy);
                double StarScale = (st.DrawScale * 0.1) + 0.03; // Scale to our view units. Add a border to make this a bit more forgiving
                if (d2 < (StarScale * StarScale)) return st;
            }
            return null;
        }

        public Star? GetMostCentralStar() {
            double AveX = 0.0, AveY = 0.0;
            foreach (Star st in Stars) {
                AveX += st.MapPos.X;
                AveY += st.MapPos.Y;
            }
            AveX /= Stars.Count;
            AveY /= Stars.Count;
            Star? stClosest = null;
            double dClosest = 100000.0;
            foreach (Star st in Stars) {
                double dx = st.MapPos.X - AveX;
                double dy = st.MapPos.Y - AveY;
                double d2 = ((dx * dx) + (dy * dy));
                if (stClosest == null || d2 < dClosest) {
                    dClosest = d2;
                    stClosest = st;
                }
            }
            return stClosest;
        }

        public Star? GetClosestNonColonisedSystemTo(Star stCentral) {
            Star? stClosest = null;
            double dClosest = 100000.0;
            foreach (Star st in Stars) {
                if (st.Owner != null) continue;
                double dx = st.MapPos.X - stCentral.MapPos.X;
                double dy = st.MapPos.Y - stCentral.MapPos.Y;
                double d2 = ((dx * dx) + (dy * dy));
                if (stClosest == null || d2 < dClosest) {
                    dClosest = d2;
                    stClosest = st;
                }
            }
            return stClosest;
        }
        public Star? GetRandomColonisedSystem(Random rand) {
            List<Star> colonisedStars = new List<Star>();
            foreach (Star st in Stars) {
                if (st.Owner != null) colonisedStars.Add(st);
            }
            if (colonisedStars.Count == 0) return null;
            return colonisedStars[rand.Next(colonisedStars.Count)];
        }
        public List<Star> GetStarsInDistanceOrderFrom(Star stCentral) {
            return Stars.OrderBy(st => (st.MapPos - stCentral.MapPos).LengthFast).ToList();
        }

        public Star? GetStarByID(int id) {
            if (id < 0 || id >= Stars.Count) return null;
            return Stars[id];
        }

        public AstronomicalObject? GetAOFromLocationString(string strLoc) {
            if (!strLoc.StartsWith("(") || !strLoc.Contains(')')) throw new Exception("Illegal location string:" + strLoc);
            string strMapLoc = strLoc.Substring(0, strLoc.IndexOf(")") + 1);
            string[] bits = strMapLoc.Replace("(", "").Replace(")", "").Split(',');
            if (bits.Length != 2) throw new Exception("Couldn't parse location string : " + strLoc + " - Sector location invalid : " + strMapLoc);
            int sX = int.Parse(bits[0]);
            int sY = int.Parse(bits[1]);
            if (sX != SectorX || sY != SectorY) return null;
            return GetAOFromLocationWithinSector(strLoc.Substring(strLoc.IndexOf(")") + 1));
        }
        public AstronomicalObject? GetAOFromLocationWithinSector(string strAOID) {
            string[] bits = strAOID.Split('.');
            if (bits.Length == 0 || bits.Length > 3) throw new Exception("Illegal location within sector : \"" + strAOID + "\"");
            int sno = int.Parse(bits[0]);
            Star? st = GetStarByID(sno);
            if (st == null || bits.Length == 1) return st;
            if (string.Equals(bits[1], "HG")) return st.GetHyperGate() ?? throw new Exception($"Could not find saved HyperGate location {strAOID}");
            if (string.Equals(bits[1], "SH")) return st.SpaceHulk ?? throw new Exception($"Could not find saved SpaceHulk location {strAOID}");
            if (!int.TryParse(bits[1], out int pno)) {
                throw new Exception($"Could not parse planet in location string {strAOID}");
            }
            Planet? pl = st.GetPlanetByID(pno);
            if (pl == null || bits.Length == 2) return pl;
            if (!int.TryParse(bits[2], out int mno)) {
                throw new Exception($"Could not parse moon in location string {strAOID}");
            }
            Moon? mn = pl.GetMoonByID(mno);
            return mn;
        }

        public string PrintCoordinates() {
            return "(" + SectorX + "," + SectorY + ")";
        }
    }
}
