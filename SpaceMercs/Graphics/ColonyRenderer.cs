using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Graphics.Shapes;

namespace SpaceMercs.Graphics {
    internal static class ColonyRenderer {
        // Draw on the system view
        public static void DrawBaseIcon(Colony col, ShaderProgram prog, float scale) {
            GL.Disable(EnableCap.DepthTest);
            prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 1f));
            Matrix4 pScaleM = Matrix4.CreateScale(scale * 1.0f);

            // Might be a metropolis
            if (col.BaseSize == 6) {
                Matrix4 pmScaleM = Matrix4.CreateScale(1.1f);
                Matrix4 pmTranslateM = Matrix4.CreateTranslation(-0.55f, -0.55f, 0f);
                prog.SetUniform("model", pmScaleM * pmTranslateM * pScaleM);
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.Lines.BindAndDraw();
            }

            Matrix4 pTranslateM = Matrix4.CreateTranslation(-0.5f, -0.5f, 0f);
            prog.SetUniform("model", pTranslateM * pScaleM);

            // Square framework
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Lines.BindAndDraw();

            // Colony type indicators
            Matrix4 piScaleM = Matrix4.CreateScale(0.2f);
            Matrix4 bgScaleM = Matrix4.CreateScale(0.25f);
            Matrix4 piRotateM = Matrix4.CreateRotationZ((float)Math.PI / 4f);
            if (col.HasBaseType(Colony.BaseType.Colony)) {
                Matrix4 piTranslateM = Matrix4.CreateTranslation(-0.5f, -0.5f, 0f);
                prog.SetUniform("model", piRotateM * bgScaleM * piTranslateM * pScaleM);
                prog.SetUniform("flatColour", new Vector4(0.3f, 0.3f, 0.3f, 1f));
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.FlatCentred.BindAndDraw();
                prog.SetUniform("model", piRotateM * piScaleM * piTranslateM * pScaleM);
                prog.SetUniform("flatColour", new Vector4(0f, 1f, 0f, 1f));
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.FlatCentred.BindAndDraw();
            }
            if (col.HasBaseType(Colony.BaseType.Trading)) {
                Matrix4 piTranslateM = Matrix4.CreateTranslation(0.5f, -0.5f, 0f);
                prog.SetUniform("model", piRotateM * bgScaleM * piTranslateM * pScaleM);
                prog.SetUniform("flatColour", new Vector4(0.3f, 0.3f, 0.3f, 1f));
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.FlatCentred.BindAndDraw();
                prog.SetUniform("model", piRotateM * piScaleM * piTranslateM * pScaleM);
                prog.SetUniform("flatColour", new Vector4(1f, 1f, 0f, 1f));
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.FlatCentred.BindAndDraw();
            }
            if (col.HasBaseType(Colony.BaseType.Research)) {
                Matrix4 piTranslateM = Matrix4.CreateTranslation(-0.5f, 0.5f, 0f);
                prog.SetUniform("model", piRotateM * bgScaleM * piTranslateM * pScaleM);
                prog.SetUniform("flatColour", new Vector4(0.3f, 0.3f, 0.3f, 1f));
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.FlatCentred.BindAndDraw();
                prog.SetUniform("model", piRotateM * piScaleM * piTranslateM * pScaleM);
                prog.SetUniform("flatColour", new Vector4(0f, 0f, 1f, 1f));
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.FlatCentred.BindAndDraw();
            }
            if (col.HasBaseType(Colony.BaseType.Military)) {
                Matrix4 piTranslateM = Matrix4.CreateTranslation(0.5f, 0.5f, 0f);
                prog.SetUniform("model", piRotateM * bgScaleM * piTranslateM * pScaleM);
                prog.SetUniform("flatColour", new Vector4(0.3f, 0.3f, 0.3f, 1f));
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.FlatCentred.BindAndDraw();
                prog.SetUniform("model", piRotateM * piScaleM * piTranslateM * pScaleM);
                prog.SetUniform("flatColour", new Vector4(1f, 0f, 0f, 1f));
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.FlatCentred.BindAndDraw();
            }
            GL.Enable(EnableCap.DepthTest);
        }
    }
}
