using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Graphics.Shapes;

namespace SpaceMercs.Graphics {
    internal static class CreatureRenderer {
        public static void Display(Creature cr, ShaderProgram prog, bool bLabel, bool bStatBars, bool bShowEffects, float fViewHeight, float aspect, Matrix4 viewM) {
            bool bShields = cr.Shields > 0.001d;
            TexSpecs ts = cr.Type.GetTexture(bShields);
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
