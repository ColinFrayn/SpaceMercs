using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Graphics.Shapes;

namespace SpaceMercs.Graphics {
    internal static class TravelRenderer {
        private static VertexBuffer? vbShot = null;
        private static VertexArray? vaShot = null;
        private const float ShipYPos = 0.5f;
        private const float YScale = 4f;

        public static void Display(Travel travel, ShaderProgram prog, ShaderProgram colprog, double elapsedSeconds, float aspect) {
            Matrix4 projectionM = Matrix4.CreateOrthographicOffCenter(0.0f, 1.0f, 1.0f, 0.0f, -1.0f, 1.0f);
            prog.SetUniform("projection", projectionM);
            prog.SetUniform("view", Matrix4.Identity);
            prog.SetUniform("model", Matrix4.Identity);
            prog.SetUniform("textureEnabled", false);
            prog.SetUniform("lightEnabled", false);
            prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 1f));
            GL.Disable(EnableCap.DepthTest);

            // Draw a large box in the centre of the screen
            Matrix4 translateM = Matrix4.CreateTranslation(0.2f, 0.2f, 0f);
            Matrix4 scaleM = Matrix4.CreateScale(0.6f);
            Matrix4 modelM = scaleM * translateM;
            prog.SetUniform("model", modelM);
            prog.SetUniform("flatColour", new Vector4(0f, 0f, 0f, 1.0f));
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Flat.BindAndDraw();
            prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 1.0f));
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Lines.BindAndDraw();

            //  Task specific stuff
            if (travel.PlayerTeam.CurrentMission == null) DrawTravelProgress(travel, prog, elapsedSeconds, aspect);
            else if (travel.PlayerTeam.CurrentMission.Type == Mission.MissionType.Repair) DrawRepair(travel, prog, aspect);
            else if (travel.PlayerTeam.CurrentMission.Type == Mission.MissionType.Salvage) DrawSalvage(travel, prog, aspect);
            else if (travel.PlayerTeam.CurrentMission.Type == Mission.MissionType.ShipCombat) DrawBattle(travel, prog, colprog, aspect);
        }
        private static void DrawTravelProgress(Travel travel, ShaderProgram prog, double elapsedSeconds, float aspect) {
            // Set up the text
            string strDist = Utils.PrintDistance(AstronomicalObject.CalculateDistance(travel.TravelFrom, travel.TravelTo));
            string strTime = string.Format("({0:%d}d {0:%h}h {0:%m}m {0:%s}s)", TimeSpan.FromSeconds(travel.TravelTime));
            TextRenderOptions tro = new TextRenderOptions() {
                Alignment = Alignment.TopMiddle,
                Aspect = aspect,
                TextColour = Color.White,
                XPos = 0.5f,
                YPos = 0.55f,
                ZPos = 0.015f,
                Scale = 0.05f
            };
            TextRenderer.DrawWithOptions(strDist + " " + strTime, tro);

            // Progress Bar
            float fract = travel.Elapsed / travel.TravelTime;
            GraphicsFunctions.DrawFramedFractBar(prog, 0.3f, 0.4f, 0.4f, 0.05f, fract, new Vector4(0f, 1f, 0f, 1f));

            // Source and Target AOs
            GL.Enable(EnableCap.DepthTest);
            GL.DepthMask(true);
            Matrix4 translateM = Matrix4.CreateTranslation(0.25f, 0.42f, 0f);
            Matrix4 scaleM = Matrix4.CreateScale(1f / aspect, 1f, 1f);
            Matrix4 starScaleM = Matrix4.CreateScale(0.1f, 0.1f, 0.1f);
            prog.SetUniform("view", (travel.TravelFrom is Star ? starScaleM : Matrix4.Identity) * scaleM * translateM);
            AstronomicalObjectRenderer.DrawSelected(travel.TravelFrom, prog, 8, elapsedSeconds);
            translateM = Matrix4.CreateTranslation(0.75f, 0.42f, 0f);
            prog.SetUniform("view", (travel.TravelTo is Star ? starScaleM : Matrix4.Identity) * scaleM * translateM);
            AstronomicalObjectRenderer.DrawSelected(travel.TravelTo, prog, 8, elapsedSeconds);
        }
        private static void DrawSalvage(Travel travel, ShaderProgram prog, float aspect) {
            if (travel.PlayerTeam.CurrentMission is null) return;
            // Set up the text
            string strTime = string.Format("({0:%d}d {0:%h}h {0:%m}m {0:%s}s)", TimeSpan.FromSeconds(travel.PlayerTeam.CurrentMission.TimeCost));
            string strText = "Salvaging " + strTime;
            TextRenderOptions tro = new TextRenderOptions() {
                Alignment = Alignment.TopMiddle,
                Aspect = aspect,
                TextColour = Color.White,
                XPos = 0.5f,
                YPos = 0.55f,
                ZPos = 0.015f,
                Scale = 0.05f
            };
            TextRenderer.DrawWithOptions(strText, tro);
            // Progress Bar
            float fract = travel.MissionElapsed / travel.PlayerTeam.CurrentMission.TimeCost;
            GraphicsFunctions.DrawFramedFractBar(prog, 0.3f, 0.4f, 0.4f, 0.05f, fract, new Vector4(1f, 0f, 0f, 1f));
        }
        private static void DrawRepair(Travel travel, ShaderProgram prog, float aspect) {
            if (travel.PlayerTeam.CurrentMission is null) return;
            // Set up the text
            string strTime = String.Format("({0:%d}d {0:%h}h {0:%m}m {0:%s}s)", TimeSpan.FromSeconds(travel.PlayerTeam.CurrentMission.TimeCost));
            string strText = "Repairing " + strTime;
            TextRenderOptions tro = new TextRenderOptions() {
                Alignment = Alignment.TopMiddle,
                Aspect = aspect,
                TextColour = Color.White,
                XPos = 0.5f,
                YPos = 0.55f,
                ZPos = 0.015f,
                Scale = 0.05f
            };
            TextRenderer.DrawWithOptions(strText, tro);
            // Progress Bar
            float fract = travel.MissionElapsed / travel.PlayerTeam.CurrentMission.TimeCost;
            GraphicsFunctions.DrawFramedFractBar(prog, 0.3f, 0.4f, 0.4f, 0.05f, fract, new Vector4(0f, 0f, 1f, 1f));
        }
        private static void DrawBattle(Travel travel, ShaderProgram prog, ShaderProgram colprog, float aspect) {
            if (travel.PlayerTeam.PlayerShip is null) throw new Exception("Battle without Player Team Ship");
            if (travel.PlayerTeam.CurrentMission?.ShipTarget is null) throw new Exception("Battle without Enemy Ship");
            string strText = "Battle versus unidentified alien ship";
            if (travel.PlayerTeam.CurrentMission?.RacialOpponent is not null && travel.PlayerTeam.CurrentMission.RacialOpponent.Known) strText = $"Battle versus {travel.PlayerTeam.CurrentMission.RacialOpponent.Name} ship";
            TextRenderOptions tro = new TextRenderOptions() {
                Alignment = Alignment.TopMiddle,
                Aspect = aspect,
                TextColour = Color.White,
                XPos = 0.5f,
                YPos = 0.65f,
                ZPos = 0.015f,
                Scale = 0.05f
            };
            TextRenderer.DrawWithOptions(strText, tro);

            // Setup and draw status text
            // Player Ship Stats:
            string strStatus = Math.Round(travel.PlayerTeam.PlayerShip.Hull, 1) + "/" + Math.Round(travel.PlayerTeam.PlayerShip.Type.MaxHull, 0);
            GraphicsFunctions.DrawFramedFractBar(prog, 0.22f, 0.25f, 0.1f, 0.02f, travel.PlayerTeam.PlayerShip.HullFract, new Vector4(0f, 1f, 0f, 1f));
            tro.Scale = 0.04f;
            tro.XPos = 0.27f;
            tro.YPos = 0.27f;
            tro.Alignment = Alignment.TopMiddle;
            TextRenderer.DrawWithOptions(strStatus, tro);
            if (travel.PlayerTeam.PlayerShip.MaxShield > 0.0) {
                strStatus = Math.Round(travel.PlayerTeam.PlayerShip.Shield, 1) + "/" + travel.PlayerTeam.PlayerShip.MaxShield;
                GraphicsFunctions.DrawFramedFractBar(prog, 0.22f, 0.32f, 0.1f, 0.02f, (float)travel.PlayerTeam.PlayerShip.ShieldFract, new Vector4(0f, 0f, 1f, 1f));
                tro.YPos = 0.34f;
                TextRenderer.DrawWithOptions(strStatus, tro);
            }

            // Enemy Ship Stats:
            double stHull = Math.Max(0.0, Math.Round(travel.PlayerTeam.CurrentMission!.ShipTarget.Hull, 1));
            strStatus = stHull + "/" + Math.Round(travel.PlayerTeam.CurrentMission.ShipTarget.Type.MaxHull, 0);
            GraphicsFunctions.DrawFramedFractBar(prog, 0.68f, 0.25f, 0.1f, 0.02f, travel.PlayerTeam.CurrentMission.ShipTarget.HullFract, new Vector4(0f, 1f, 0f, 1f));
            tro.Scale = 0.04f;
            tro.XPos = 0.73f;
            tro.YPos = 0.27f;
            tro.Alignment = Alignment.TopMiddle;
            TextRenderer.DrawWithOptions(strStatus, tro);
            if (travel.PlayerTeam.CurrentMission.ShipTarget.MaxShield > 0.0) {
                strStatus = Math.Round(travel.PlayerTeam.CurrentMission.ShipTarget.Shield, 1) + "/" + travel.PlayerTeam.CurrentMission.ShipTarget.MaxShield;
                GraphicsFunctions.DrawFramedFractBar(prog, 0.68f, 0.32f, 0.1f, 0.02f, (float)travel.PlayerTeam.CurrentMission.ShipTarget.ShieldFract, new Vector4(0f, 0f, 1f, 1f));
                tro.YPos = 0.34f;
                TextRenderer.DrawWithOptions(strStatus, tro);
            }

            // -- Display ships
            float fSpace = travel.Separation * Const.DrawBattleScale;

            // Player Ship
            Matrix4 translateM = Matrix4.CreateTranslation(0.46f - fSpace, ShipYPos + travel.YLeft * Const.DrawBattleScale * YScale, 0f);
            Matrix4 scaleM = Matrix4.CreateScale(-0.005f / aspect, 0.005f, 0.005f);
            Matrix4 rotateM = Matrix4.CreateRotationZ(-(float)Math.Atan((travel.YRight - travel.YLeft) / (travel.Separation * YScale)));
            prog.SetUniform("view", rotateM * scaleM * translateM);
            if (travel.PlayerTeam.PlayerShip.Hull > 0) ShipRenderer.DrawBattle(travel.PlayerTeam.PlayerShip, prog);
            // Enemy Ship
            translateM = Matrix4.CreateTranslation(0.54f + fSpace, ShipYPos + travel.YRight * Const.DrawBattleScale * YScale, 0f);
            scaleM = Matrix4.CreateScale(0.005f / aspect, 0.005f, 0.005f);
            rotateM = Matrix4.CreateRotationZ((float)Math.Atan((travel.YRight - travel.YLeft) / (travel.Separation * YScale)));
            prog.SetUniform("view", rotateM * scaleM * translateM);
            if (travel.PlayerTeam.CurrentMission.ShipTarget.Hull > 0) ShipRenderer.DrawBattle(travel.PlayerTeam.CurrentMission.ShipTarget, prog);

            // Draw weapon shots (Blue = player, red = enemy, width = power) and Frag
            UpdateShotLines(travel);
            if (vaShot is not null && vbShot is not null && vbShot.VertexCount > 0 && travel.Shots.Any()) {
                GL.UseProgram(colprog.ShaderProgramHandle);
                GL.BindVertexArray(vaShot.VertexArrayHandle);
                GL.DrawArrays(PrimitiveType.Lines, 0, vbShot.VertexCount);
                GL.BindVertexArray(0);
            }

            // Draw & update any frag items
            prog.SetUniform("view", Matrix4.Identity);
            foreach (Travel.Frag fr in travel.Frags) {
                DrawFrag(fr, prog, aspect);
                fr.Update();
            }
            travel.Frags.RemoveAll(f => f.Faded);
        }
        private static void DrawFrag(Travel.Frag fr, ShaderProgram prog, float aspect) {
            Matrix4 translateM = Matrix4.CreateTranslation(fr.X - 0.0015f / aspect, fr.Y - 0.0015f, 0f);
            Matrix4 scaleM = Matrix4.CreateScale(0.003f / aspect, 0.003f, 1f);
            prog.SetUniform("model", scaleM * translateM);
            prog.SetUniform("flatColour", new Vector4(0.2f + fr.F * 0.8f, 0.2f + fr.F * 0.8f, 0.2f + fr.F * 0.8f, 1f));
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Flat.BindAndDraw();
        }
        private static void UpdateShotLines(Travel travel) {
            if (!travel.Shots.Any()) return;
            List<VertexPos2DCol> lines = new List<VertexPos2DCol>();
            foreach (Travel.Shot sh in travel.Shots) {
                if (sh.Life <= 0) continue;
                float fract = sh.Life / 20f;
                if (fract > 1.0f) fract = 1.0f;
                Color4 col = new Color4(sh.ColourR * fract, sh.ColourG * fract, sh.ColourB * fract, sh.ColourA);
                lines.Add(new VertexPos2DCol(new Vector2(sh.FromX, sh.FromY), col));
                lines.Add(new VertexPos2DCol(new Vector2(sh.ToX, sh.ToY), col));
                sh.Update();
            }
            travel.Shots.RemoveAll(s => s.Life <= 0);

            // Display the shots that are still valid
            if (vbShot is null) {
                vbShot = new VertexBuffer(lines.ToArray(), BufferUsageHint.StreamDraw);
                vaShot = new VertexArray(vbShot);
            }
            else vbShot.SetData(lines.ToArray());
        }
    }
}
