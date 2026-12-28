using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Graphics.Shapes;

namespace SpaceMercs.Graphics {
    internal static class HyperGateRenderer {
        public static void DrawHyperGate(ShaderProgram prog) {
            float scale = Const.PlanetScale;
            Matrix4 pScaleM = Matrix4.CreateScale(scale);
            Matrix4 modelM = pScaleM;
            prog.SetUniform("model", modelM);

            prog.SetUniform("lightEnabled", true);
            prog.SetUniform("textureEnabled", false);
            GL.UseProgram(prog.ShaderProgramHandle);
            Torus.CachedBuildAndDraw(6, 15, true);
        }
        public static void DrawSelected(HyperGate hg, ShaderProgram prog, int Level, double elapsedSeconds) {
            DrawHyperGate(prog);
        }
    }
}
