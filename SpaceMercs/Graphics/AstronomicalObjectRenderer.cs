namespace SpaceMercs.Graphics {
    internal static class AstronomicalObjectRenderer {
        public static void DrawSelected(AstronomicalObject ao, ShaderProgram prog, int Level, double elapsedSeconds) {
            if (ao is Star st) StarRenderer.DrawSelected(st, prog, Level, elapsedSeconds);
            else if (ao is Planet pl) PlanetRenderer.DrawSelected(pl, prog, Level, elapsedSeconds);
            else if (ao is Moon mn) MoonRenderer.DrawSelected(mn, prog, Level, elapsedSeconds);
            else if (ao is HyperGate hg) HyperGateRenderer.DrawSelected(hg, prog, Level, elapsedSeconds);
            else if (ao is SpaceHulk sh) SpaceHulkRenderer.DrawSelected(sh, prog, Level, elapsedSeconds);
            else throw new NotImplementedException($"Unknown AstronomicalObject type : {ao.GetType()}");
        }
    }
}
