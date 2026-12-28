using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Graphics.Shapes;

namespace SpaceMercs.Graphics {
    internal static class ShipRenderer {
        // Draw this ship on the ShipView dialog, including room types etc.
        public static void DrawSchematic(Ship sh, ShaderProgram prog, int iHover, bool bHoverHull) {
            double maxy = 0.0;
            TexSpecs? ts = null;
            if (sh.ArmourType != null) ts = Textures.GetTexCoords(sh.ArmourType);

            // Shields
            if (sh.MaxShield > 0.0) {
                prog.SetUniform("flatColour", new Vector4(0f, 0f, 1f, 1f));
                ShipTypeRenderer.DrawShields(sh.Type, prog);
            }

            // Background / corridors
            foreach (ShipRoomDesign r in sh.Type.Rooms) {
                prog.SetUniform("flatColour", new Vector4(0.2f, 0.2f, 0.2f, 1f));
                if (r.Size == ShipEquipment.RoomSize.Weapon || r.Size == ShipEquipment.RoomSize.Engine) { // No border
                    Matrix4 pTranslateM = Matrix4.CreateTranslation(r.XPos, r.YPos, 0f);
                    Matrix4 pScaleM = Matrix4.CreateScale(r.Width, r.Height, 0f);
                    prog.SetUniform("model", pScaleM * pTranslateM);
                    GL.UseProgram(prog.ShaderProgramHandle);
                    Square.Flat.BindAndDraw();
                }
                else {
                    if (sh.ArmourType != null && ts != null) {
                        prog.SetUniform("textureEnabled", true);
                        GL.ActiveTexture(TextureUnit.Texture0);
                        GL.BindTexture(TextureTarget.Texture2D, ts.Value.ID);
                        prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 0.7f));

                        float tx = ts.Value.X, ty = ts.Value.Y, tw = ts.Value.W, th = ts.Value.H;
                        for (int y = r.YPos - 1; y <= r.YPos + r.Height; y++) {
                            for (int x = r.XPos - 1; x <= r.XPos + r.Width; x++) {
                                if (y == r.YPos - 1 || x == r.XPos - 1 || y == r.YPos + r.Height || x == r.XPos + r.Width) {
                                    prog.SetUniform("texPos", tx, ty);
                                    prog.SetUniform("texScale", tw, th);
                                    Matrix4 paTranslateM = Matrix4.CreateTranslation(x, y, 0f);
                                    Matrix4 paScaleM = Matrix4.CreateScale(1f, 1f, 0f);
                                    prog.SetUniform("model", paScaleM * paTranslateM);
                                    GL.UseProgram(prog.ShaderProgramHandle);
                                    Square.Textured.BindAndDraw();
                                }
                            }
                        }
                        GL.BindTexture(TextureTarget.Texture2D, 0);
                        prog.SetUniform("textureEnabled", false);
                        Matrix4 pTranslateM = Matrix4.CreateTranslation(r.XPos, r.YPos, 0f);
                        Matrix4 pScaleM = Matrix4.CreateScale(r.Width, r.Height, 0f);
                        prog.SetUniform("model", pScaleM * pTranslateM);
                        prog.SetUniform("flatColour", new Vector4(0.2f, 0.2f, 0.2f, 1f));
                        GL.UseProgram(prog.ShaderProgramHandle);
                        Square.Flat.BindAndDraw();
                    }
                    else {
                        Matrix4 pTranslateM = Matrix4.CreateTranslation(r.XPos - 1f, r.YPos - 1f, 0f);
                        Matrix4 pScaleM = Matrix4.CreateScale(r.Width + 2f, r.Height + 2f, 0f);
                        prog.SetUniform("model", pScaleM * pTranslateM);
                        prog.SetUniform("flatColour", new Vector4(0.2f, 0.2f, 0.2f, 1f));
                        GL.UseProgram(prog.ShaderProgramHandle);
                        Square.Flat.BindAndDraw();
                    }
                }
                if (r.YPos + r.Height > maxy) maxy = r.YPos + r.Height;
            }

            // Display fillers
            if (sh.Type.Fillers.Any()) {
                Matrix4 pScaleM = Matrix4.CreateScale(1f, 1f, 0f);
                foreach (Point pt in sh.Type.Fillers) {
                    Matrix4 pTranslateM = Matrix4.CreateTranslation(pt.X, pt.Y, 0f);
                    prog.SetUniform("model", pScaleM * pTranslateM);
                    if (sh.ArmourType is null || ts is null) {
                        prog.SetUniform("flatColour", new Vector4(0.2f, 0.2f, 0.2f, 1f));
                        Square.Flat.BindAndDraw();
                    }
                    else {
                        float tx = ts.Value.X, ty = ts.Value.Y, tw = ts.Value.W, th = ts.Value.H;
                        GL.BindTexture(TextureTarget.Texture2D, ts.Value.ID);
                        prog.SetUniform("textureEnabled", true);
                        prog.SetUniform("texPos", tx, ty);
                        prog.SetUniform("texScale", tw, th);
                        prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 1f));
                        Square.Textured.BindAndDraw();
                        prog.SetUniform("textureEnabled", false);
                    }
                }
            }

            // Display boundary for currently hovering room
            if (iHover >= 0 && iHover < sh.Type.Rooms.Count) {
                ShipRoomDesign rHover = sh.Type.Rooms[iHover];
                Matrix4 pTranslateM = Matrix4.CreateTranslation(rHover.XPos - 0.2f, rHover.YPos - 0.2f, 0f);
                Matrix4 pScaleM = Matrix4.CreateScale(rHover.Width + 0.4f, rHover.Height + 0.4f, 0f);
                prog.SetUniform("model", pScaleM * pTranslateM);
                prog.SetUniform("flatColour", new Vector4(1f, 0f, 0f, 1f));
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.Lines.BindAndDraw();
            }
            // Display all rooms
            for (int n = 0; n < sh.Type.Rooms.Count; n++) {
                ShipRoomDesign r = sh.Type.Rooms[n];
                Matrix4 pTranslateM = Matrix4.CreateTranslation(r.XPos, r.YPos, 0f);
                Matrix4 pScaleM = Matrix4.CreateScale(r.Width, r.Height, 0f);
                prog.SetUniform("model", pScaleM * pTranslateM);
                prog.SetUniform("flatColour", new Vector4(0.6f, 0.6f, 0.6f, 1f));
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.Lines.BindAndDraw();
                if (sh.GetEquipmentByRoomID(n) != null) DrawEquipment(sh, prog, n);
            }

            // Display ship perimeter
            if (bHoverHull) prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 1f));
            else prog.SetUniform("flatColour", new Vector4(0.4f, 0.4f, 0.4f, 1f));
            prog.SetUniform("model", Matrix4.Identity);
            ShipTypeRenderer.DrawPerimeter(sh.Type, prog);
        }

        // Draw this ship when in battle
        public static void DrawBattle(Ship sh, ShaderProgram prog) {
            // Shields
            if (sh.Shield > 0.0) {
                float shieldVis = (sh.ShieldFract > 0.6) ? 1.0f : (float)(sh.ShieldFract * 0.8 / 0.6) + 0.2f;
                prog.SetUniform("flatColour", new Vector4(0f, Math.Max(0.0f, shieldVis - 0.6f), shieldVis, 1.0f));
                prog.SetUniform("model", Matrix4.CreateScale(1.0f));
                ShipTypeRenderer.DrawShields(sh.Type, prog);
            }

            for (int rno = 0; rno < sh.Type.Rooms.Count; rno++) {
                ShipRoomDesign r = sh.Type.Rooms[rno];
                if (r.Size != ShipEquipment.RoomSize.Weapon && r.Size != ShipEquipment.RoomSize.Engine) { // draw a border?
                    prog.SetUniform("flatColour", new Vector4(0.2f, 0.2f, 0.2f, 1f));
                    Matrix4 piTranslateM = Matrix4.CreateTranslation(r.XPos - 1f, r.YPos - 1f, 0f);
                    Matrix4 piScaleM = Matrix4.CreateScale(r.Width + 2f, r.Height + 2f, 0f);
                    prog.SetUniform("model", piScaleM * piTranslateM);
                    GL.UseProgram(prog.ShaderProgramHandle);
                    Square.Flat.BindAndDraw();
                }
                if (sh.GetEquipmentByRoomID(rno) != null) {
                    if (sh.GetIsRoomActive(rno)) prog.SetUniform("flatColour", new Vector4(0.4f, 0.4f, 0.4f, 1f));
                    else prog.SetUniform("flatColour", new Vector4(0.3f, 0.3f, 0.3f, 1f));
                }
                else prog.SetUniform("flatColour", new Vector4(0.2f, 0.2f, 0.2f, 1f));
                Matrix4 pTranslateM = Matrix4.CreateTranslation(r.XPos, r.YPos, 0f);
                Matrix4 pScaleM = Matrix4.CreateScale(r.Width, r.Height, 0f);
                prog.SetUniform("model", pScaleM * pTranslateM);
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.Flat.BindAndDraw();
            }

            // Display fillers
            prog.SetUniform("flatColour", new Vector4(0.2f, 0.2f, 0.2f, 1f));
            if (sh.Type.Fillers.Any()) {
                foreach (Point pt in sh.Type.Fillers) {
                    Matrix4 pTranslateM = Matrix4.CreateTranslation(pt.X, pt.Y, 0f);
                    prog.SetUniform("model", pTranslateM);
                    GL.UseProgram(prog.ShaderProgramHandle);
                    Square.Flat.BindAndDraw();
                }
            }

            prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 1f));
            prog.SetUniform("model", Matrix4.Identity);
            ShipTypeRenderer.DrawPerimeter(sh.Type, prog);
        }

        // Draw the equipment in a room
        private static void DrawEquipment(Ship sh, ShaderProgram prog, int id) {
            ShipEquipment? se = sh.GetEquipmentByRoomID(id);
            if (se is null) throw new Exception("Attempting to draw non-existent ship equipment!");
            ShipRoomDesign rd = sh.Type.Rooms[id];
            float fIconSize = (float)Math.Min(rd.Width, rd.Height);
            if (fIconSize > 1f) fIconSize = 1f + (fIconSize - 1f) / 2f;
            else fIconSize = 0.85f;
            float sx = rd.XPos + (rd.Width - fIconSize) / 2f;
            float sy = rd.YPos + (rd.Height - fIconSize) / 2f;
            TexSpecs ts = Textures.GetTexCoords(se);

            Matrix4 pScaleM = Matrix4.CreateScale(fIconSize);
            Matrix4 pTranslateM = Matrix4.CreateTranslation(sx, sy, 0f);
            prog.SetUniform("model", pScaleM * pTranslateM);
            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, ts.ID);
            prog.SetUniform("textureEnabled", true);
            prog.SetUniform("texPos", ts.X, ts.Y + ts.H);
            prog.SetUniform("texScale", ts.W, -ts.H);
            prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 1f));
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Textured.BindAndDraw();
            prog.SetUniform("textureEnabled", false);

            if (!sh.GetIsRoomActive(id)) {
                Matrix4 piSquashM = Matrix4.CreateScale(1.2f, 0.2f, 1f);
                Matrix4 piRotateM = Matrix4.CreateRotationZ((float)Math.PI / 4f);
                Matrix4 piTranslateM = Matrix4.CreateTranslation(sx + (fIconSize*0.1f), sy + (fIconSize * 0.0f), 0f);
                prog.SetUniform("model", piSquashM * piRotateM * pScaleM * piTranslateM);
                prog.SetUniform("flatColour", new Vector4(1f, 0f, 0f, 1f));
                GL.UseProgram(prog.ShaderProgramHandle);
                Square.Flat.BindAndDraw();
            }
        }
    }
}
