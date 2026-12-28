using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Graphics.Shapes;

namespace SpaceMercs.Graphics {
    internal static class PlanetRenderer {
        private const int PlanetHaloTextureSize = 256;
        private static int iPlanetHalo = -1;
        private static byte[]? bytePlanetHalo;
        private sealed class TextureCache {
            public byte[]? Texture;
            public int TextureID = -1;
        }
        private static readonly Dictionary<Planet, TextureCache> textures = [];

        // Build texture maps for the planets' radial brightness maps
        public static void BuildPlanetHalo() {
            double RMin = 0.8;
            GL.ActiveTexture(TextureUnit.Texture0);
            iPlanetHalo = GL.GenTexture();
            bytePlanetHalo = new byte[PlanetHaloTextureSize * PlanetHaloTextureSize * 3];
            for (int y = 0; y < PlanetHaloTextureSize; y++) {
                double dy = ((double)PlanetHaloTextureSize / 2.0) - ((double)y + 0.5);
                for (int x = 0; x < PlanetHaloTextureSize; x++) {
                    double dx = ((double)PlanetHaloTextureSize / 2.0) - ((double)x + 0.5);
                    double r = Math.Pow((dx * dx) + (dy * dy), 0.5) * 2.0 / (double)PlanetHaloTextureSize;
                    byte val;
                    if (r > 1.0) val = 0;
                    else if (r < RMin) val = 255;
                    else val = (byte)((1.0 - ((r - RMin) / (1.0 - RMin))) * 255.0);
                    bytePlanetHalo[((y * PlanetHaloTextureSize) + x) * 3 + 0] = val;
                    bytePlanetHalo[((y * PlanetHaloTextureSize) + x) * 3 + 1] = val;
                    bytePlanetHalo[((y * PlanetHaloTextureSize) + x) * 3 + 2] = val;
                }
            }
            GL.BindTexture(TextureTarget.Texture2D, iPlanetHalo);
            GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgb, PlanetHaloTextureSize, PlanetHaloTextureSize, 0, PixelFormat.Rgb, PixelType.UnsignedByte, bytePlanetHalo);
            Textures.SetTextureParameters();
            GL.TexEnv(TextureEnvTarget.TextureEnv, TextureEnvParameter.TextureEnvMode, (float)TextureEnvMode.Modulate);
        }

        // Draw a halo-type atmosphere effect round a planet
        public static void DrawHalo(Planet pl, ShaderProgram prog) {
            if (pl.Type == Planet.PlanetType.Gas) return;

            float pscale = pl.DrawScale * Const.PlanetScale * 2.16f;
            if (pl.Type == Planet.PlanetType.Oceanic) pscale *= 1.1f;
            if (pl.Type == Planet.PlanetType.Ice) pscale *= 1.05f;

            Matrix4 pScaleM = Matrix4.CreateScale(pscale);
            Matrix4 pTranslationM = Matrix4.CreateTranslation(-0.5f, -0.5f, 0f);
            prog.SetUniform("model", pTranslationM * pScaleM);

            prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 1f));
            prog.SetUniform("textureEnabled", true);
            prog.SetUniform("lightEnabled", false);
            prog.SetUniform("texPos", 0f, 0f);
            prog.SetUniform("texScale", 1f, 1f);

            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, iPlanetHalo);

            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Textured.BindAndDraw();
        }
        public static void DrawBaseIcon(Planet pl, ShaderProgram prog) {
            if (pl.Colony is null) return;
            float scale = Const.PlanetScale * 1.8f;
            ColonyRenderer.DrawBaseIcon(pl.Colony, prog, scale);
        }
        public static void DrawSelected(Planet pl, ShaderProgram prog, int Level, double elapsedSeconds) {
            float scale = pl.DrawScale * Const.PlanetScale;
            Matrix4 pScaleM = Matrix4.CreateScale(scale);
            Matrix4 pTurnM = Matrix4.CreateRotationY(RotationAngle(pl, elapsedSeconds));
            Matrix4 pRotateM = Matrix4.CreateRotationX((float)Math.PI / 2f);
            Matrix4 modelM = pRotateM * pTurnM * pScaleM;
            prog.SetUniform("model", modelM);

            prog.SetUniform("lightEnabled", true);
            prog.SetUniform("textureEnabled", true);
            prog.SetUniform("texPos", 0f, 0f);
            prog.SetUniform("texScale", 1f, 1f);
            GL.ActiveTexture(TextureUnit.Texture0);
            SetupTextureMap(pl, 64, 32);
            TextureCache cache = GetCache(pl);
            GL.BindTexture(TextureTarget.Texture2D, cache.TextureID);
            GL.UseProgram(prog.ShaderProgramHandle);
            Sphere.CachedBuildAndDraw(Level, true);
            GL.BindTexture(TextureTarget.Texture2D, 0);
        }
        public static void SetupTextureMap(Planet pl, int width, int height) {
            TextureCache cache = GetCache(pl);
            if (cache.TextureID == -1 || cache.Texture == null) cache.TextureID = GL.GenTexture();
            else {
                if (cache.Texture.Length >= (width * height * 3)) return;
            }
            cache.Texture = Terrain.GenerateMap(pl, width, height);
            GL.BindTexture(TextureTarget.Texture2D, cache.TextureID);
            GL.TexEnv(TextureEnvTarget.TextureEnv, TextureEnvParameter.TextureEnvMode, (float)TextureEnvMode.Modulate);
            GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgb, width, height, 0, PixelFormat.Rgb, PixelType.UnsignedByte, cache.Texture);
            Textures.SetTextureParameters();
        }
        public static void ClearTexture(Planet pl) {
            if (!textures.TryGetValue(pl, out TextureCache? cache)) return;
            if (cache.TextureID != -1) GL.DeleteTexture(cache.TextureID);
            cache.TextureID = -1;
            cache.Texture = null;
            textures.Remove(pl);
        }
        private static TextureCache GetCache(Planet pl) {
            if (!textures.TryGetValue(pl, out TextureCache? cache)) {
                cache = new TextureCache();
                textures.Add(pl, cache);
            }
            return cache;
        }
        private static float RotationAngle(Planet pl, double elapsedSeconds) => (float)((elapsedSeconds * 2d * Math.PI / pl.AxialRotationPeriod) % (2d * Math.PI));
    }
}
