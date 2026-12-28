using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Graphics.Shapes;

namespace SpaceMercs.Graphics {
    internal static class SoldierRenderer {
        private sealed class TextureCache {
            public int TextureID = -1;
            public bool ShieldsInTexture;
        }
        private static readonly Dictionary<Soldier, TextureCache> textures = [];

        public static void Invalidate(Soldier s) {
            if (!textures.TryGetValue(s, out TextureCache? cache)) return;
            if (cache.TextureID != -1) {
                GL.DeleteTexture(cache.TextureID);
                cache.TextureID = -1;
            }
            textures.Remove(s);
        }

        public static void Display(Soldier s, ShaderProgram prog, bool bLabel, bool bStatBars, bool bShowEffects, float fViewHeight, float aspect, Matrix4 viewM) {
            TextureCache cache = GetCache(s);
            if (cache.TextureID > -1 && (cache.ShieldsInTexture != (s.Shields > 0.0))) {
                GL.DeleteTexture(cache.TextureID);
                cache.TextureID = -1;
            }
            if (cache.TextureID == -1) {
                cache.TextureID = Textures.GenerateSoldierTexture(s);
                cache.ShieldsInTexture = (s.Shields > 0.0);
            }
            GL.BindTexture(TextureTarget.Texture2D, cache.TextureID);
            GL.Enable(EnableCap.Blend);
            GL.Disable(EnableCap.DepthTest);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

            prog.SetUniform("textureEnabled", true);
            prog.SetUniform("texPos", 0f, 0f);
            prog.SetUniform("texScale", 1f, 1f);
            Matrix4 pTranslateM = Matrix4.CreateTranslation(s.X + 0.5f, s.Y + 0.5f, Const.EntityLayer);
            Matrix4 pScaleM = Matrix4.CreateScale((float)s.Race.Scale);
            Matrix4 pRotateM = Matrix4.CreateRotationZ((float)((s.Facing + 180) * Math.PI / 180));
            prog.SetUniform("model", pRotateM * pScaleM * pTranslateM);
            prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 1f));
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.TexturedCentred.BindAndDraw();
            prog.SetUniform("textureEnabled", false);

            if (bLabel) {
                TextRenderOptions tro = new TextRenderOptions() {
                    Alignment = Alignment.BottomMiddle,
                    Aspect = 1f,
                    TextColour = Color.White,
                    XPos = s.X + 0.5f,
                    YPos = s.Y - 0f,
                    ZPos = 0.02f,
                    Scale = 0.35f,
                    FlipY = true,
                    Projection = Matrix4.CreatePerspectiveFieldOfView(Const.MapViewportAngle, aspect, 0.05f, 5000.0f),
                    View = viewM
                };
                TextRenderer.DrawWithOptions(s.Name, tro);
            }
            if (bStatBars) {
                GraphicsFunctions.DisplayBicolourFractBar(prog, s.X, s.Y - 0.1f, 1.0f, 0.09f, (float)(s.Health / s.MaxHealth), new Vector4(0.3f, 1f, 0.3f, 1f), new Vector4(1f, 0f, 0f, 1f));
                GraphicsFunctions.DisplayBicolourFractBar(prog, s.X, s.Y - 0.25f, 1.0f, 0.09f, (float)(s.Stamina / s.MaxStamina), new Vector4(1f, 1f, 1f, 1f), new Vector4(0.6f, 0.6f, 0.6f, 1f));
                if (s.MaxShields > 0) GraphicsFunctions.DisplayBicolourFractBar(prog, s.X, s.Y - 0.4f, 1.0f, 0.09f, (float)(s.Shields / s.MaxShields), new Vector4(0.2f, 0.5f, 1f, 1f), new Vector4(0.2f, 0.2f, 0.2f, 1f));
            }

            List<Effect> effects = s.Effects.ToList();
            if (bShowEffects && effects.Count > 0) {
                int nEffects = effects.Count;
                if (nEffects > 4) nEffects = 4;
                pScaleM = Matrix4.CreateScale(0.08f);
                Matrix4 pbScaleM = Matrix4.CreateScale(0.1f);
                pRotateM = Matrix4.CreateRotationZ((float)Math.PI / 4f);
                for (int i = 0; i < nEffects; i++) {
                    pTranslateM = Matrix4.CreateTranslation(s.X + 0.94f, s.Y + (i * 0.2f) - 0.01f, Const.EntityLayer);
                    prog.SetUniform("model", pRotateM * pbScaleM * pTranslateM);
                    prog.SetUniform("flatColour", new Vector4(0.5f, 0.2f, 0.2f, 0.5f));
                    GL.UseProgram(prog.ShaderProgramHandle);
                    Square.Flat.BindAndDraw();
                    pTranslateM = Matrix4.CreateTranslation(s.X + 0.95f, s.Y + (i * 0.2f), Const.EntityLayer);
                    prog.SetUniform("model", pRotateM * pScaleM * pTranslateM);
                    prog.SetUniform("flatColour", new Vector4(1f, 0f, 0f, 1f));
                    GL.UseProgram(prog.ShaderProgramHandle);
                    Square.Flat.BindAndDraw();
                }
                if (effects.Count > 4) {
                    pTranslateM = Matrix4.CreateTranslation(s.X + 0.91f, s.Y + 0.8f, Const.EntityLayer);
                    prog.SetUniform("model", pScaleM * pTranslateM);
                    prog.SetUniform("flatColour", new Vector4(1f, 0f, 0f, 1f));
                    GL.UseProgram(prog.ShaderProgramHandle);
                    Cross.Flat.BindAndDraw();
                }
            }
        }

        public static void DisplayDetails(Soldier s, ShaderProgram prog, float px, float py, bool bSelected, bool bHover, float aspect, int utilityHover = -1) {
            float PanelHeight = s.GetGuiPanelHeight(bSelected);
            GL.Enable(EnableCap.Blend);

            prog.SetUniform("textureEnabled", false);
            if (bSelected) prog.SetUniform("flatColour", new Vector4(0.3f, 0.3f, 0.3f, 0.8f));
            else prog.SetUniform("flatColour", new Vector4(0f, 0f, 0f, 0.6f));
            Matrix4 pScaleM = Matrix4.CreateScale(Const.GUIPanelWidth, PanelHeight, 1f);
            prog.SetUniform("model", pScaleM);
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Flat.BindAndDraw();

            if (bHover) {
                Matrix4 phTransM = Matrix4.CreateTranslation(-0.005f, -0.005f, 0f);
                Matrix4 phScaleM = Matrix4.CreateScale(Const.GUIPanelWidth + 0.01f, PanelHeight + 0.01f, 1f);
                prog.SetUniform("model", phScaleM * phTransM);
                prog.SetUniform("flatColour", new Vector4(0.2f, 1f, 0.4f, Const.GUIAlpha));
                GL.UseProgram(prog.ShaderProgramHandle);
                SquareRing.Thin.BindAndDraw();
            }

            prog.SetUniform("model", pScaleM);
            prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, Const.GUIAlpha));
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Lines.BindAndDraw();

            float TopBar = 0.045f;
            if (s.EquippedWeapon != null) TopBar += 0.02f;
            GraphicsFunctions.DisplayBicolourFractBar(prog, Const.GUIPanelWidth * 0.02f, TopBar, Const.GUIPanelWidth * 0.75f, 0.01f, (float)(s.Health / s.MaxHealth), new Vector4(0.3f, 1f, 0.3f, 1f), new Vector4(1f, 0f, 0f, 1f));
            GraphicsFunctions.DisplayBicolourFractBar(prog, Const.GUIPanelWidth * 0.02f, TopBar + 0.02f, Const.GUIPanelWidth * 0.75f, 0.01f, (float)(s.Stamina / s.MaxStamina), new Vector4(1f, 1f, 1f, 1f), new Vector4(0.6f, 0.6f, 0.6f, 1f));
            if (s.MaxShields > 0) GraphicsFunctions.DisplayBicolourFractBar(prog, Const.GUIPanelWidth * 0.02f, TopBar + 0.04f, Const.GUIPanelWidth * 0.75f, 0.01f, (float)(s.Shields / s.MaxShields), new Vector4(0.2f, 0.5f, 1f, 1f), new Vector4(0.2f, 0.2f, 0.2f, 1f));

            const float TextScale = 0.015f;
            TextRenderOptions tro = new TextRenderOptions() {
                Alignment = Alignment.TopLeft,
                Aspect = aspect,
                TextColour = Color.White,
                XPos = px + 0.002f,
                YPos = py,
                ZPos = 0.015f,
                Scale = TextScale
            };
            TextRenderer.DrawWithOptions(s.Name, tro);
            tro.YPos += TextScale * 1.2f;
            TextRenderer.DrawWithOptions($"Level {s.Level} {s.Race.Name}", tro);
            if (s.EquippedWeapon != null) {
                tro.YPos += tro.Scale * 1.2f;
                tro.TextColour = Utils.LevelToColour(s.EquippedWeapon.Level);
                TextRenderer.DrawWithOptions(s.EquippedWeapon.Type.Name, tro);
            }

            tro.XPos = px + (Const.GUIPanelWidth * 0.4f);
            tro.YPos = py + TopBar - 0.0015f;
            tro.Alignment = Alignment.TopMiddle;
            tro.Scale = TextScale * 0.7f;
            tro.TextColour = Color.Gray;
            TextRenderer.DrawWithOptions($"{(int)s.Health}/{(int)s.MaxHealth}", tro);
            tro.YPos += 0.02f;
            TextRenderer.DrawWithOptions($"{(int)s.Stamina}/{(int)s.MaxStamina}", tro);
            if (s.MaxShields > 0) {
                tro.YPos += 0.02f;
                TextRenderer.DrawWithOptions($"{(int)s.Shields}/{(int)s.MaxShields}", tro);
            }

            DrawEncumbranceStack(prog, s);

            if (bSelected) DrawUtilitySlotIcons(prog, s, utilityHover);
        }

        private static TextureCache GetCache(Soldier s) {
            if (!textures.TryGetValue(s, out TextureCache? cache)) {
                cache = new TextureCache();
                textures.Add(s, cache);
            }
            return cache;
        }
        private static void DrawUtilitySlotIcons(ShaderProgram prog, Soldier s, int hoverIndex) {
            TexSpecs reuse = Textures.GetTexCoords(Textures.MiscTexture.Reuse);
            TexSpecs stopwatch = Textures.GetTexCoords(Textures.MiscTexture.Stopwatch);
            for (int i = 0; i < Soldier.UtilitySlotCount; i++) {
                if (!s.TryGetUtilityIconRect(i, out float x, out float y, out float size)) continue;
                bool locked = i >= s.MaxUtilitySlots;
                Equipment? eq = locked ? null : s.UtilitySlots[i];
                Vector4 fill = locked
                    ? new Vector4(0.12f, 0.12f, 0.12f, 0.45f)
                    : new Vector4(0.02f, 0.02f, 0.02f, 0.9f);
                Vector4 frame = locked
                    ? new Vector4(0.28f, 0.28f, 0.28f, 0.45f)
                    : new Vector4(0.55f, 0.55f, 0.55f, 0.95f);
                bool showHover = i == hoverIndex && eq is not null && eq.Recharge == 0;
                DrawPanelQuad(prog, x, y, size, size, fill, false, default);
                if (eq is not null && eq.BaseType.TextureX >= 0 && eq.BaseType.TextureY >= 0) {
                    bool ready = eq.Recharge == 0 && s.Stamina >= eq.BaseType.StaminaCost;
                    Vector4 tint = ready ? new Vector4(1f, 1f, 1f, 1f) : new Vector4(0.35f, 0.35f, 0.35f, 1f);
                    DrawPanelQuad(prog, x, y, size, size, tint, true, Textures.GetTexCoords(eq.BaseType));
                    if (eq.BaseType.ItemEffect is not null && !eq.BaseType.ItemEffect.SingleUse) {
                        TexSpecs overlay = eq.Recharge == 0 ? reuse : stopwatch;
                        DrawPanelQuad(prog, x + (size * 0.7f), y, size * 0.3f, size * 0.3f, new Vector4(1f, 1f, 1f, 1f), true, overlay);
                    }
                }
                if (showHover) DrawUtilityHoverBand(prog, x, y, size);
                else DrawPanelFrame(prog, x, y, size, size, frame);
            }
        }
        private static void DrawUtilityHoverBand(ShaderProgram prog, float x, float y, float size) {
            const float pad = 0.003f;
            float band = size + (pad * 2f);
            prog.SetUniform("textureEnabled", false);
            prog.SetUniform("lightEnabled", false);
            prog.SetUniform("flatColour", new Vector4(0.15f, 1f, 0.35f, 1f));
            prog.SetUniform("model", Matrix4.CreateScale(band, band, 1f) * Matrix4.CreateTranslation(x - pad, y - pad, 0.04f));
            GL.UseProgram(prog.ShaderProgramHandle);
            SquareRing.Flat.BindAndDraw();
        }
        private static void DrawPanelQuad(ShaderProgram prog, float x, float y, float w, float h, Vector4 colour, bool textured, TexSpecs tex) {
            prog.SetUniform("lightEnabled", false);
            prog.SetUniform("flatColour", colour);
            prog.SetUniform("textureEnabled", textured);
            Matrix4 model = Matrix4.CreateScale(w, h, 1f) * Matrix4.CreateTranslation(x, y, 0.02f);
            prog.SetUniform("model", model);
            if (textured) {
                prog.SetUniform("texPos", tex.X, tex.Y);
                prog.SetUniform("texScale", tex.W, tex.H);
                GL.BindTexture(TextureTarget.Texture2D, tex.ID);
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.Textured.BindAndDraw();
            }
            else {
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.Flat.BindAndDraw();
            }
        }
        private static void DrawEncumbranceStack(ShaderProgram prog, Soldier s) {
            const int plates = 4;
            const float plateW = 0.020f;
            const float plateH = 0.0042f;
            const float gap = 0.0016f;
            float carry = (float)s.MaximumCarry;
            float load = carry <= 0f ? 0f : Math.Clamp((float)(s.CalculateInventoryMass() / carry), 0f, 1f);
            int filled = load <= 0f ? 0 : (int)Math.Ceiling(load * plates);
            Vector4 ink = load < 0.5f
                ? new Vector4(0.15f, 0.9f, 0.25f, 1f)
                : load < 0.85f
                    ? new Vector4(0.95f, 0.82f, 0.15f, 1f)
                    : new Vector4(0.95f, 0.22f, 0.15f, 1f);
            float x = Const.GUIPanelWidth - plateW - 0.003f;
            float y = 0.046f;
            prog.SetUniform("textureEnabled", false);
            prog.SetUniform("lightEnabled", false);
            for (int i = 0; i < plates; i++) {
                int fromBottom = plates - 1 - i;
                bool on = fromBottom < filled;
                DrawPanelQuad(prog, x, y, plateW, plateH, on ? ink : new Vector4(0.1f, 0.1f, 0.1f, 0.9f), false, default);
                DrawPanelFrame(prog, x, y, plateW, plateH, on ? ink : new Vector4(0.55f, 0.55f, 0.55f, 0.95f));
                y += plateH + gap;
            }
        }
        private static void DrawPanelFrame(ShaderProgram prog, float x, float y, float w, float h, Vector4 colour) {
            prog.SetUniform("textureEnabled", false);
            prog.SetUniform("flatColour", colour);
            prog.SetUniform("model", Matrix4.CreateScale(w, h, 1f) * Matrix4.CreateTranslation(x, y, 0.03f));
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Lines.BindAndDraw();
        }
    }
}
