using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Graphics.Shapes;

namespace SpaceMercs.Graphics {
    internal static class SectorRenderer {
        private sealed class TradeRouteCache {
            public VertexBuffer? Buffer;
            public VertexArray? Array;
        }
        private static readonly Dictionary<Sector, TradeRouteCache> tradeRoutes = [];

        public static void Draw(Sector sc, ShaderProgram prog, bool bFadeUnvisited, bool bShowLabels, bool bShowFlags, bool bShowPop, float fMapViewX, float fMapViewY, float fMapViewZ, float aspect, double elapsedSeconds, bool bViewSimple) {
            TextRenderOptions tro = new TextRenderOptions() {
                Alignment = Alignment.TopMiddle,
                Aspect = 1.0f,
                TextColour = Color.White,
                XPos = 0.0f,
                YPos = -0.5f,
                ZPos = 0.02f,
                Scale = 0.3f,
                FlipY = true,
                Projection = Matrix4.CreatePerspectiveFieldOfView(Const.MapViewportAngle, aspect, 0.05f, 5000.0f),
            };

            // Faded stars
            // Draw these separately for speed
            prog.SetUniform("textureEnabled", false);
            prog.SetUniform("lightEnabled", false);
            prog.SetUniform("model", Matrix4.Identity);
            GL.UseProgram(prog.ShaderProgramHandle);
            if (fMapViewZ > 20 || bViewSimple) Disc.Disc16.Bind();
            else Disc.Disc32.Bind();
            foreach (Star st in sc.AllStars) {
                // Work out the degree of detail to show in this star
                int iLevel = bViewSimple ? 2 : st.GetDetailLevel(fMapViewX, fMapViewY, fMapViewZ);

                if (iLevel <= 2 || (bFadeUnvisited && !st.Visited)) {
                    // Fade out unvisited stars (if set to do so)
                    float fade = 1f;
                    if (bViewSimple || (bFadeUnvisited && !st.Visited)) fade = 4f;
                    Vector4 col = new Vector4(st.BaseColour.X / fade, st.BaseColour.Y / fade, st.BaseColour.Z / fade, 1.0f);

                    // Translate into the star frame
                    Matrix4 translateM = Matrix4.CreateTranslation(st.MapPos.X - fMapViewX, st.MapPos.Y - fMapViewY, -fMapViewZ);
                    Matrix4 scaleM = Matrix4.CreateScale(st.DrawScale / 8f);
                    Matrix4 viewM = scaleM * translateM;

                    prog.SetUniform("view", viewM);
                    prog.SetUniform("flatColour", col);
                    GL.UseProgram(prog.ShaderProgramHandle);

                    if (fMapViewZ > 20 || bViewSimple) Disc.Disc16.Draw();
                    else Disc.Disc32.Draw();
                }
            }
            if (fMapViewZ > 20 || bViewSimple) Disc.Disc16.Unbind();
            else Disc.Disc32.Unbind();

            if (bViewSimple) return;

            // Precalc matrices
            Matrix4 scaleText = Matrix4.CreateScale(0.5f);
            Matrix4 scaleFlag = Matrix4.CreateScale(0.6f, 0.4f, 0.01f);
            Matrix4 scaleFlagPole = Matrix4.CreateScale(0.05f, 1.0f, 0.01f);

            // Display remaining stars, text, flags etc.
            foreach (Star st in sc.AllStars) {
                // Translate into the star frame
                Matrix4 translateStar = Matrix4.CreateTranslation(st.MapPos.X - fMapViewX, st.MapPos.Y - fMapViewY, -fMapViewZ);

                // Work out the degree of detail to show in this star
                int iLevel = st.GetDetailLevel(fMapViewX, fMapViewY, fMapViewZ);

                // If the star is close to the viewer and not faded then show the textured sphere
                if (iLevel >= 3 && (!bFadeUnvisited || st.Visited)) {
                    Matrix4 viewM = scaleText * translateStar;
                    prog.SetUniform("view", viewM);
                    prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 1f));
                    StarRenderer.DrawSelected(st, prog, iLevel, elapsedSeconds);
                }

                // Draw the name label for this star
                bool hasLabel = false;
                if (bShowLabels && st.Visited && !string.IsNullOrEmpty(st.Name)) {
                    tro.View = Matrix4.CreateScale(0.5f) * translateStar;
                    tro.YPos = -(0.15f + (Const.StarScale * st.DrawScale));
                    tro.TextColour = Color.White;
                    TextRenderer.DrawWithOptions(st.Name, tro);
                    hasLabel = true;
                }

                // Display whether this system has been colonised with a flag
                if (bShowFlags && st.Visited && st.Owner != null) {
                    Matrix4 viewFlag = Matrix4.CreateScale(0.5f) * translateStar;
                    Matrix4 translateFlagPole = Matrix4.CreateTranslation(0.0f, 0.2f + (Const.StarScale * st.DrawScale), 0f);
                    prog.SetUniform("view", viewFlag);
                    prog.SetUniform("model", scaleFlagPole * translateStar * translateFlagPole);
                    prog.SetUniform("textureEnabled", false);
                    prog.SetUniform("lightEnabled", false);
                    prog.SetUniform("flatColour", new Vector4(0.6f, 0.4f, 0.2f, 1.0f));
                    GL.UseProgram(prog.ShaderProgramHandle);
                    Square.Flat.Bind();
                    Square.Flat.Draw();
                    Matrix4 translateFlag = Matrix4.CreateTranslation(0.0f, 0.8f + (Const.StarScale * st.DrawScale), 0f);
                    prog.SetUniform("model", scaleFlag * translateStar * translateFlag);
                    prog.SetUniform("flatColour", new Vector4((float)st.Owner.Colour.R / 255f, (float)st.Owner.Colour.G / 255f, (float)st.Owner.Colour.B / 255f, 1.0f));
                    GL.UseProgram(prog.ShaderProgramHandle);
                    Square.Flat.Draw();
                    Square.Flat.Unbind();
                }

                // Draw the system population
                if (bShowPop && st.Visited) {
                    int pop = st.GetPopulation();
                    if (pop == 0) continue;
                    if (hasLabel) tro.YPos = -0.55f; // Offset under system name
                    else tro.YPos = -0.05f;
                    tro.YPos -= Const.StarScale * st.DrawScale;
                    tro.View = Matrix4.CreateScale(0.5f) * translateStar;
                    tro.TextColour = Color.LightGreen;
                    tro.Scale = 0.5f;
                    TextRenderer.DrawWithOptions(pop.ToString(), tro);
                    tro.Scale = 0.3f;
                }
            }
        }

        public static void DrawTradeRoutes(Sector sc, ShaderProgram prog) {
            List<VertexPos2DCol> vertices = new List<VertexPos2DCol>();
            foreach (Star st in sc.AllStars) {
                foreach (Star targ in st.TradeRoutes) {
                    // Only draw them from left to right, in order not to draw each one twice
                    if (st.MapPos.X < targ.MapPos.X && (st.Visited || targ.Visited)) {
                        Color4 colFrom = st.Owner is null ? Color4.LightGray : new Color4(st.Owner.Colour.R / 255f, st.Owner.Colour.G / 255f, st.Owner.Colour.B / 255f, 1f);
                        Color4 colTo = targ.Owner is null ? Color4.LightGray : new Color4(targ.Owner.Colour.R / 255f, targ.Owner.Colour.G / 255f, targ.Owner.Colour.B / 255f, 1f);
                        VertexPos2DCol v1 = new VertexPos2DCol(new Vector2(st.MapPos.X, st.MapPos.Y), colFrom);
                        VertexPos2DCol v2 = new VertexPos2DCol(new Vector2(targ.MapPos.X, targ.MapPos.Y), colTo);
                        vertices.Add(v1);
                        vertices.Add(v2);
                    }
                }
            }
            if (!vertices.Any()) return;
            TradeRouteCache cache = GetTradeRouteCache(sc);
            // Create the buffer and array if not already created, or if list has changed
            // It's likely only going to change by adding or subtracting routes, and very unlikely to change
            // whilst keep the same number of routes, so test for a change in route count.
            if (cache.Buffer is null || cache.Buffer.VertexCount != vertices.Count) {
                cache.Buffer = new VertexBuffer(vertices.ToArray(), BufferUsageHint.DynamicDraw);
                cache.Array = new VertexArray(cache.Buffer);
            }
            // Just in case it hasn't been set up yet...
            cache.Array ??= new VertexArray(cache.Buffer);

            // Draw the lines
            GL.UseProgram(prog.ShaderProgramHandle);
            GL.BindVertexArray(cache.Array.VertexArrayHandle);
            GL.DrawArrays(PrimitiveType.Lines, 0, cache.Buffer.VertexCount);
            GL.BindVertexArray(0);
        }
        private static TradeRouteCache GetTradeRouteCache(Sector sc) {
            if (!tradeRoutes.TryGetValue(sc, out TradeRouteCache? cache)) {
                cache = new TradeRouteCache();
                tradeRoutes.Add(sc, cache);
            }
            return cache;
        }
    }
}
