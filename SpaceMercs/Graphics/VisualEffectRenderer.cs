using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Graphics.Shapes;
using System.Diagnostics;

namespace SpaceMercs.Graphics {
    internal static class VisualEffectRenderer {
        // Returns true if this is expired and can be removed
        public static bool Display(VisualEffect effect, Stopwatch sw, float aspect, Matrix4 viewM, ShaderProgram prog2D) {
            return effect.Type switch {
                VisualEffect.EffectType.Damage => DisplayDamage(effect, sw, aspect, viewM),
                VisualEffect.EffectType.Healing => DisplayHealing(effect, sw, aspect, viewM),
                VisualEffect.EffectType.Shot => DisplayShot(effect, sw, prog2D),
                VisualEffect.EffectType.Explosion => DisplayExplosion(effect, sw, prog2D),
                VisualEffect.EffectType.Melee => true, // Nothing to display; remove it immediately
                _ => throw new NotImplementedException("Undisplayable Effect Type : " + effect.Type),
            };
        }

        private static bool DisplayDamage(VisualEffect effect, Stopwatch sw, float aspect, Matrix4 viewM) {
            return DisplayText(effect, sw, aspect, viewM, Color.Red);
        }
        private static bool DisplayHealing(VisualEffect effect, Stopwatch sw, float aspect, Matrix4 viewM) {
            return DisplayText(effect, sw, aspect, viewM, Color.Green);
        }
        private static bool DisplayText(VisualEffect effect, Stopwatch sw, float aspect, Matrix4 viewM, Color col) {
            long mili = sw.ElapsedMilliseconds - effect.StartTime;
            if (mili > 600) return true; // Remove this effect after a while
            float fract = ((float)mili / 600f);
            object oVal = effect.Data["Value"];
            float val = (oVal is double) ? (float)((double)oVal) : (float)oVal;
            float scale = effect.Scale * 0.8f;
            if (fract < 0.5) scale *= 0.8f + fract;
            else scale *= 1.3f - ((fract - 0.5f) * 2f);
            TextRenderOptions tro = new TextRenderOptions() {
                Alignment = Alignment.CentreMiddle,
                Aspect = 1f,
                TextColour = col,
                XPos = effect.X,
                YPos = effect.Y + (fract * 1.5f),
                ZPos = 0.02f,
                Scale = scale,
                FlipY = true,
                Projection = Matrix4.CreatePerspectiveFieldOfView(Const.MapViewportAngle, aspect, 0.05f, 5000.0f),
                View = viewM
            };
            TextRenderer.DrawWithOptions(val.ToString("N1"), tro);

            return false;
        }
        private static bool DisplayShot(VisualEffect effect, Stopwatch sw, ShaderProgram prog2D) {
            long mili = sw.ElapsedMilliseconds - effect.StartTime;
            float delay = (float)effect.Data["Delay"];
            if (mili < delay) return false;
            float duration = (float)effect.Data["Duration"];
            float fract = (mili - delay) / duration;
            if (fract < 0f) fract = 0f;
            if (fract > 1f) return true;

            float fx = (float)effect.Data["FX"];
            float fy = (float)effect.Data["FY"];
            float tx = (float)effect.Data["TX"];
            float ty = (float)effect.Data["TY"];
            float size = (float)effect.Data["Size"];
            Color col = (Color)effect.Data["Colour"];
            if (effect.Data.TryGetValue("Length", out object? oLength)) {
                float length = (float)oLength;
                Vector2 tVec = new Vector2(tx - fx, ty - fy);
                float tLen = tVec.Length;
                if (tLen > 0f) {
                    float fEnd = Math.Min(fract, 1.0f);
                    float fStart = Math.Max(0f, fract - length / tLen);
                    tx = fx + fEnd * tVec.X;
                    ty = fy + fEnd * tVec.Y;
                    fx += fStart * tVec.X;
                    fy += fStart * tVec.Y;
                }
            }

            Vector4 vCol = new Vector4((float)col.R / 255f, (float)col.G / 255f, (float)col.B / 255f, 1f);
            prog2D.SetUniform("flatColour", vCol);
            GL.UseProgram(prog2D.ShaderProgramHandle);

            ThickLine line = ThickLine.Make_Vertex3D(fx, fy, 0f, tx, ty, 0f, size);

            line.BindAndDraw();

            return false;
        }
        private static bool DisplayExplosion(VisualEffect effect, Stopwatch sw, ShaderProgram prog2D) {
            long mili = sw.ElapsedMilliseconds - effect.StartTime;
            float duration = (float)effect.Data["Duration"];
            float fract = mili / duration;
            if (fract < 0f) fract = 0f;
            if (fract > 1f) return true;

            float size = (float)effect.Data["Size"];
            if (fract < 0.8) size *= fract * 1.25f;
            Color col = (Color)effect.Data["Colour"];

            GL.Enable(EnableCap.Blend);
            GL.Disable(EnableCap.DepthTest);

            Matrix4 scaleM = Matrix4.CreateScale(size);
            Matrix4 transOriginM = Matrix4.CreateTranslation(new Vector3(effect.X, effect.Y, 0.02f));
            prog2D.SetUniform("model", scaleM * transOriginM);

            Vector4 vCol = new Vector4((float)col.R / 255f, (float)col.G / 255f, (float)col.B / 255f, 0.5f);
            prog2D.SetUniform("flatColour", vCol);

            GL.UseProgram(prog2D.ShaderProgramHandle);
            Disc.Disc32.BindAndDraw();
            //Annulus.Annulus32.BindAndDraw();

            prog2D.SetUniform("model", Matrix4.Identity);
            GL.Enable(EnableCap.DepthTest);
            GL.Disable(EnableCap.Blend);

            return false;
        }
    }
}
