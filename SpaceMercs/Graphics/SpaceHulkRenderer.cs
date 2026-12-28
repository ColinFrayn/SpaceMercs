using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Graphics.Shapes;

namespace SpaceMercs.Graphics {
    internal static class SpaceHulkRenderer {
        public static void DrawSelected(SpaceHulk sh, ShaderProgram prog, int Level, double elapsedSeconds) {
            float scale = Const.PlanetScale * sh.DrawScale;

            Matrix4 pScaleM = Matrix4.CreateScale(scale);
            float rot = RotationAngle(sh, elapsedSeconds);
            Matrix4 pTurnM = Matrix4.CreateRotationY(rot);
            Matrix4 pCounterRotateM = Matrix4.CreateRotationX(rot * 0.23f);
            Matrix4 modelM = pCounterRotateM * pTurnM * pScaleM;
            prog.SetUniform("model", modelM);

            prog.SetUniform("lightEnabled", true);
            prog.SetUniform("textureEnabled", false);
            GL.UseProgram(prog.ShaderProgramHandle);
            Cube.Norm.BindAndDraw();
        }
        private static float RotationAngle(SpaceHulk sh, double elapsedSeconds) => (float)((elapsedSeconds * 2d * Math.PI / sh.AxialRotationPeriod) % (2d * Math.PI));
    }
}
