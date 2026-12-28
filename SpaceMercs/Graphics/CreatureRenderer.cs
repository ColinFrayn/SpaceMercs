using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Graphics.Shapes;
using System.Drawing.Imaging;
using System.IO;

namespace SpaceMercs.Graphics {
    internal static class CreatureRenderer {
        private sealed class GroupTextureCache {
            public BitmapData? TextureData;
            public int TextureID = -1;
        }
        private sealed class TypeTextureCache {
            public int TextureID = -1;
            public int TextureShieldsID = -1;
        }
        private static readonly Dictionary<CreatureGroup, GroupTextureCache> groupTextures = [];
        private static readonly Dictionary<CreatureType, TypeTextureCache> typeTextures = [];

        public static void LoadGroupTextures(string bitmapsLocation) {
            foreach (CreatureGroup gp in StaticData.CreatureGroups) {
                string strCreatureTextureFile = Path.Combine(bitmapsLocation, gp.Filename.Replace(".xml", ".bmp"));
                if (!File.Exists(strCreatureTextureFile)) continue;
                SetTextureBitmap(gp, new Bitmap(strCreatureTextureFile));
            }
        }
        private static void SetTextureBitmap(CreatureGroup gp, Bitmap bmp) {
            GroupTextureCache cache = GetGroupCache(gp);
            cache.TextureData = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        }
        public static TexSpecs GetTexture(CreatureType tp, bool bShields) {
            TexSpecs? ts = GetTexDetails(tp.Group, tp.TexX, tp.TexY, tp.TexSz);
            if (ts is not null) return ts.Value;
            TypeTextureCache cache = GetTypeCache(tp);
            int itexid = -1;
            if (bShields) {
                if (cache.TextureShieldsID == -1) cache.TextureShieldsID = Textures.GenerateDefaultCreatureTexture(tp, true);
                itexid = cache.TextureShieldsID;
            }
            else {
                if (cache.TextureID == -1) cache.TextureID = Textures.GenerateDefaultCreatureTexture(tp, false);
                itexid = cache.TextureID;
            }
            return new TexSpecs(itexid, 0f, 0f, 1f, 1f);
        }
        private static TexSpecs? GetTexDetails(CreatureGroup gp, int x, int y, int sz) {
            GroupTextureCache cache = GetGroupCache(gp);
            if (cache.TextureData is null || x == -1 || y == -1 || sz == -1) return null;
            if (cache.TextureID == -1) {
                cache.TextureID = GL.GenTexture();
                GL.BindTexture(TextureTarget.Texture2D, cache.TextureID);
                GL.TexEnv(TextureEnvTarget.TextureEnv, TextureEnvParameter.TextureEnvMode, (float)TextureEnvMode.Modulate);

                // Make white colours all transparent
                int texture_size = cache.TextureData.Width * cache.TextureData.Height * 4;
                byte[] bytes = new byte[texture_size];
                System.Runtime.InteropServices.Marshal.Copy(cache.TextureData.Scan0, bytes, 0, texture_size);
                for (int i = 0; i < cache.TextureData.Width * cache.TextureData.Height; i++) {
                    if (bytes[i * 4 + 0] == 255 && bytes[i * 4 + 1] == 255 && bytes[i * 4 + 2] == 255) bytes[i * 4 + 3] = 0;
                }
                GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, cache.TextureData.Width, cache.TextureData.Height, 0, OpenTK.Graphics.OpenGL.PixelFormat.Bgra, PixelType.UnsignedByte, bytes);

                Textures.SetTextureParameters();
            }
            float tx = (float)x / ((float)cache.TextureData.Width / 64f);
            float ty = (float)y / ((float)cache.TextureData.Height / 64f);
            float tw = (float)sz / ((float)cache.TextureData.Width / 64f);
            float th = (float)sz / ((float)cache.TextureData.Height / 64f);
            return new TexSpecs(cache.TextureID, tx, ty, tw, th);
        }
        private static GroupTextureCache GetGroupCache(CreatureGroup gp) {
            if (!groupTextures.TryGetValue(gp, out GroupTextureCache? cache)) {
                cache = new GroupTextureCache();
                groupTextures.Add(gp, cache);
            }
            return cache;
        }
        private static TypeTextureCache GetTypeCache(CreatureType tp) {
            if (!typeTextures.TryGetValue(tp, out TypeTextureCache? cache)) {
                cache = new TypeTextureCache();
                typeTextures.Add(tp, cache);
            }
            return cache;
        }

        public static void Display(Creature cr, ShaderProgram prog, bool bLabel, bool bStatBars, bool bShowEffects, float fViewHeight, float aspect, Matrix4 viewM) {
            bool bShields = cr.Shields > 0.001d;
            TexSpecs ts = GetTexture(cr.Type, bShields);
            GL.BindTexture(TextureTarget.Texture2D, ts.ID);
            GL.Enable(EnableCap.Blend);
            GL.Disable(EnableCap.DepthTest);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

            prog.SetUniform("textureEnabled", true);
            prog.SetUniform("texPos", ts.X, ts.Y);
            prog.SetUniform("texScale", ts.W, ts.H);
            Matrix4 pTranslateM = Matrix4.CreateTranslation(cr.X + ((float)cr.Type.Size / 2.0f), cr.Y + ((float)cr.Type.Size / 2.0f), Const.EntityLayer);
            Matrix4 pScaleM = Matrix4.CreateScale((float)cr.Type.Scale);
            Matrix4 pRotateM = Matrix4.CreateRotationZ((float)((cr.Facing - 90d) * Math.PI / 180d));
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
                    XPos = cr.X + ((float)cr.Type.Size / 2.0f),
                    YPos = cr.Y - 0f,
                    ZPos = 0.02f,
                    Scale = 0.35f,
                    FlipY = true,
                    Projection = Matrix4.CreatePerspectiveFieldOfView(Const.MapViewportAngle, aspect, 0.05f, 5000.0f),
                    View = viewM
                };
                TextRenderer.DrawWithOptions(cr.Name, tro);
            }
            if (bStatBars) {
                prog.SetUniform("textureEnabled", false);
                GraphicsFunctions.DisplayBicolourFractBar(prog, cr.X, cr.Y - 0.1f, (float)cr.Type.Size, 0.09f, (float)(cr.Health / cr.MaxHealth), new Vector4(0.3f, 1f, 0.3f, 1f), new Vector4(1f, 0f, 0f, 1f));
                GraphicsFunctions.DisplayBicolourFractBar(prog, cr.X, cr.Y - 0.25f, (float)cr.Type.Size, 0.09f, (float)(cr.Stamina / cr.MaxStamina), new Vector4(1f, 1f, 1f, 1f), new Vector4(0.6f, 0.6f, 0.6f, 1f));
                if (cr.MaxShields > 0) GraphicsFunctions.DisplayBicolourFractBar(prog, cr.X, cr.Y - 0.4f, (float)cr.Type.Size, 0.09f, (float)(cr.Shields / cr.MaxShields), new Vector4(0.2f, 0.5f, 1f, 1f), new Vector4(0.2f, 0.2f, 0.2f, 1f));
            }
            List<Effect> effects = cr.Effects.ToList();
            if (bShowEffects && effects.Count > 0) {
                int nEffects = effects.Count;
                if (nEffects > 4) nEffects = 4;
                pScaleM = Matrix4.CreateScale(0.08f);
                Matrix4 pbScaleM = Matrix4.CreateScale(0.1f);
                pRotateM = Matrix4.CreateRotationZ((float)Math.PI / 4f);
                for (int i = 0; i < nEffects; i++) {
                    pTranslateM = Matrix4.CreateTranslation(cr.X + 0.94f, cr.Y + (i * 0.2f) - 0.01f, Const.EntityLayer);
                    prog.SetUniform("model", pRotateM * pbScaleM * pTranslateM);
                    prog.SetUniform("flatColour", new Vector4(0.5f, 0.2f, 0.2f, 0.5f));
                    GL.UseProgram(prog.ShaderProgramHandle);
                    Square.Flat.BindAndDraw();
                    pTranslateM = Matrix4.CreateTranslation(cr.X + 0.95f, cr.Y + (i * 0.2f), Const.EntityLayer);
                    prog.SetUniform("model", pRotateM * pScaleM * pTranslateM);
                    prog.SetUniform("flatColour", new Vector4(1f, 0f, 0f, 1f));
                    GL.UseProgram(prog.ShaderProgramHandle);
                    Square.Flat.BindAndDraw();
                }
                if (effects.Count > 4) {
                    pTranslateM = Matrix4.CreateTranslation(cr.X + 0.91f, cr.Y + 0.8f, Const.EntityLayer);
                    prog.SetUniform("model", pScaleM * pTranslateM);
                    prog.SetUniform("flatColour", new Vector4(1f, 0f, 0f, 1f));
                    GL.UseProgram(prog.ShaderProgramHandle);
                    Cross.Flat.BindAndDraw();
                }
            }
        }
    }
}
