using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Graphics.Shapes;

namespace SpaceMercs.Graphics {
    internal static class MoonRenderer {
        private sealed class TextureCache {
            public byte[]? Texture;
            public int TextureID = -1;
        }
        private static readonly Dictionary<Moon, TextureCache> textures = [];

        public static void DrawBaseIcon(Moon mn, ShaderProgram prog) {
            if (mn.Colony is null) return;
            float scale = Const.PlanetScale * Const.MoonScale * 1.5f;
            ColonyRenderer.DrawBaseIcon(mn.Colony, prog, scale);
        }
        public static void DrawSelected(Moon mn, ShaderProgram prog, int Level, double elapsedSeconds) {
            float scale = mn.DrawScale * Const.PlanetScale * Const.MoonScale;
            Matrix4 pScaleM = Matrix4.CreateScale(scale);
            Matrix4 pTurnM = Matrix4.CreateRotationY(RotationAngle(mn, elapsedSeconds));
            Matrix4 pRotateM = Matrix4.CreateRotationX((float)Math.PI / 2f);
            Matrix4 modelM = pRotateM * pTurnM * pScaleM;
            prog.SetUniform("model", modelM);

            prog.SetUniform("lightEnabled", true);
            prog.SetUniform("textureEnabled", true);
            prog.SetUniform("texPos", 0f, 0f);
            prog.SetUniform("texScale", 1f, 1f);

            SetupTextureMap(mn, 32, 16);
            TextureCache cache = GetCache(mn);
            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, cache.TextureID);
            GL.UseProgram(prog.ShaderProgramHandle);
            Sphere.CachedBuildAndDraw(Level, true);
            GL.BindTexture(TextureTarget.Texture2D, 0);
        }
        public static void SetupTextureMap(Moon mn, int width, int height) {
            TextureCache cache = GetCache(mn);
            if (cache.TextureID == -1 || cache.Texture == null) cache.TextureID = GL.GenTexture();
            else {
                if (cache.Texture.Length >= (width * height * 3)) return;
            }
            cache.Texture = Terrain.GenerateMap(mn, width, height);
            GL.BindTexture(TextureTarget.Texture2D, cache.TextureID);
            GL.TexEnv(TextureEnvTarget.TextureEnv, TextureEnvParameter.TextureEnvMode, (float)TextureEnvMode.Modulate);
            GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgb, width, height, 0, PixelFormat.Rgb, PixelType.UnsignedByte, cache.Texture);
            Textures.SetTextureParameters();
        }
        public static void ClearTexture(Moon mn) {
            if (!textures.TryGetValue(mn, out TextureCache? cache)) return;
            if (cache.TextureID != -1) GL.DeleteTexture(cache.TextureID);
            cache.Texture = null;
            cache.TextureID = -1;
            textures.Remove(mn);
        }
        private static TextureCache GetCache(Moon mn) {
            if (!textures.TryGetValue(mn, out TextureCache? cache)) {
                cache = new TextureCache();
                textures.Add(mn, cache);
            }
            return cache;
        }
        private static float RotationAngle(Moon mn, double elapsedSeconds) => (float)((elapsedSeconds * 2d * Math.PI / mn.AxialRotationPeriod) % (2d * Math.PI));
    }
}
