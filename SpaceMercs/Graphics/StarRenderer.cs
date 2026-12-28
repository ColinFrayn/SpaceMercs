using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Graphics.Shapes;

namespace SpaceMercs.Graphics {
    internal static class StarRenderer {
        private sealed class TextureCache {
            public byte[]? Texture;
            public int TextureID = -1;
        }
        private static readonly Dictionary<Star, TextureCache> textures = [];

        // Draw a simplified version on the map
        public static void DrawMap(Star st, ShaderProgram prog, int Level = 7) {
            // Sort out scaling and rotation
            Matrix4 scaleM = Matrix4.CreateScale(Const.StarScale * st.DrawScale);
            prog.SetUniform("model", scaleM);

            // Setup the colour & draw it
            prog.SetUniform("flatColour", new Vector4(st.BaseColour.X, st.BaseColour.Y, st.BaseColour.Z, 1f));
            prog.SetUniform("lightEnabled", true);
            GL.UseProgram(prog.ShaderProgramHandle);
            Sphere.CachedBuildAndDraw(Level, true);
        }

        // Draw a name label (and construct one if it doesn't exist yet)
        public static void DrawName(Star st) {
            if (string.IsNullOrEmpty(st.Name)) return;
            TextRenderer.Draw(st.Name, Alignment.TopMiddle);
        }

        public static void DrawSelected(Star st, ShaderProgram prog, int Level, double elapsedSeconds) {
            // Sort out scaling and rotation
            float scale = Const.StarScale * st.DrawScale;
            Matrix4 pScaleM = Matrix4.CreateScale(scale);
            Matrix4 pTurnM = Matrix4.CreateRotationY(RotationAngle(st, elapsedSeconds));
            Matrix4 pRotateM = Matrix4.CreateRotationX((float)Math.PI / 2f);
            Matrix4 modelM = pRotateM * pTurnM * pScaleM;
            prog.SetUniform("model", modelM);

            // Setup the texture & draw it
            prog.SetUniform("lightEnabled", true);
            prog.SetUniform("textureEnabled", true);
            prog.SetUniform("texPos", 0f, 0f);
            prog.SetUniform("texScale", 1f, 1f);
            SetupTextureMap(st, 64, 32);
            TextureCache cache = GetCache(st);
            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, cache.TextureID);
            GL.UseProgram(prog.ShaderProgramHandle);
            Sphere.CachedBuildAndDraw(Level, true);
            GL.BindTexture(TextureTarget.Texture2D, 0);
        }
        public static void SetupTextureMap(Star st, int width, int height) {
            TextureCache cache = GetCache(st);
            if (cache.TextureID == -1 || cache.Texture == null) cache.TextureID = GL.GenTexture();
            else {
                // Have we already built a texture of sufficient detail?
                if (cache.Texture.Length >= (width * height * 3)) return;
            }
            cache.Texture = Terrain.GenerateMap(st, width, height);
            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, cache.TextureID);
            GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgb, width, height, 0, PixelFormat.Rgb, PixelType.UnsignedByte, cache.Texture);
            GL.TexEnv(TextureEnvTarget.TextureEnv, TextureEnvParameter.TextureEnvMode, (float)TextureEnvMode.Modulate);
            Textures.SetTextureParameters();
        }
        public static void ClearTexture(Star st) {
            if (!textures.TryGetValue(st, out TextureCache? cache)) return;
            if (cache.TextureID != -1) GL.DeleteTexture(cache.TextureID);
            cache.Texture = null;
            cache.TextureID = -1;
            textures.Remove(st);
        }
        private static TextureCache GetCache(Star st) {
            if (!textures.TryGetValue(st, out TextureCache? cache)) {
                cache = new TextureCache();
                textures.Add(st, cache);
            }
            return cache;
        }
        private static float RotationAngle(Star st, double elapsedSeconds) => (float)((elapsedSeconds * 2d * Math.PI / st.AxialRotationPeriod) % (2d * Math.PI));
    }
}
