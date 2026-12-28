using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Graphics.Shapes;

namespace SpaceMercs.Graphics {
    internal static class MissionLevelRenderer {
        private const float TexEpsilon = 0.01f;

        public static void DisplayMap(MissionLevel lev, ShaderProgram prog) {
            if (!lev.Initialised) return;
            prog.SetUniform("textureEnabled", true);
            GL.ActiveTexture(TextureUnit.Texture0);
            GL.Disable(EnableCap.DepthTest);

            DisplayTiles(lev, prog);
            DisplayDoors(lev, prog);

            // Entry/exit locations
            foreach (Point p in lev.EntryPoints) DrawEntryLocation(lev, prog, p);
            foreach (Point p in lev.ExitPoints) {
                if (lev.IsLowestLevel) {
                    // This must be a Countdown mission. So this is not stairs down, but a target location.
                    DrawTargetLocation(lev, prog, p);
                }
                else {
                    // Normal level, so this must be stairs down
                    DrawExitLocation(lev, prog, p);
                }
            }

            DrawFogOfWar(lev, prog);
        }
        private static void DisplayDoors(MissionLevel lev, ShaderProgram prog) {
            // Draw all doors
            prog.SetUniform("textureEnabled", false);
            GL.Enable(EnableCap.Blend);
            for (int y = 0; y < lev.Height; y++) {
                for (int x = 0; x < lev.Width; x++) {
                    if (!Const.DEBUG_VISIBLE_ALL && !lev.Explored[x, y]) continue;
                    if (lev.Map[x, y] == MissionLevel.TileType.DoorVertical || lev.Map[x, y] == MissionLevel.TileType.DoorHorizontal) prog.SetUniform("flatColour", new Vector4(0.6f, 0.4f, 0.1f, 1f));
                    else if (lev.Map[x, y] == MissionLevel.TileType.SecretDoorVertical || lev.Map[x, y] == MissionLevel.TileType.SecretDoorHorizontal) prog.SetUniform("flatColour", new Vector4(0.9f, 0.8f, 0f, 1f));
                    else if (lev.Map[x, y] == MissionLevel.TileType.OpenDoorVertical || lev.Map[x, y] == MissionLevel.TileType.OpenDoorHorizontal) prog.SetUniform("flatColour", new Vector4(0.6f, 0.4f, 0.1f, 0.2f));
                    // Draw it
                    if (lev.Map[x, y] == MissionLevel.TileType.DoorVertical || lev.Map[x, y] == MissionLevel.TileType.OpenDoorVertical || (Const.DEBUG_VISIBLE_ALL && lev.Map[x, y] == MissionLevel.TileType.SecretDoorVertical)) {
                        Matrix4 pTranslateM = Matrix4.CreateTranslation(x + 0.2f, y, Const.DoodadLayer);
                        Matrix4 pScaleM = Matrix4.CreateScale(0.6f, 1f, 1f);
                        prog.SetUniform("model", pScaleM * pTranslateM);
                        GL.UseProgram(prog.ShaderProgramHandle);
                        Square.Flat.BindAndDraw();
                    }
                    else if (lev.Map[x, y] == MissionLevel.TileType.DoorHorizontal || lev.Map[x, y] == MissionLevel.TileType.OpenDoorHorizontal || (Const.DEBUG_VISIBLE_ALL && lev.Map[x, y] == MissionLevel.TileType.SecretDoorHorizontal)) {
                        Matrix4 pTranslateM = Matrix4.CreateTranslation(x, y + 0.2f, Const.DoodadLayer);
                        Matrix4 pScaleM = Matrix4.CreateScale(1f, 0.6f, 1f);
                        prog.SetUniform("model", pScaleM * pTranslateM);
                        GL.UseProgram(prog.ShaderProgramHandle);
                        Square.Flat.BindAndDraw();
                    }
                }
            }
            GL.Disable(EnableCap.Blend);
        }
        private static void DisplayTiles(MissionLevel lev, ShaderProgram prog) {
            int[,] textureCoords = lev.GetTextureCoords();
            GL.Disable(EnableCap.Blend);

            // We're using the same shader program and vertex details throughout, so bind them here once.
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Textured.Bind();

            // Draw the visible terrain
            int iLastID = -1;
            int lastItc = -1;
            int tw = -1, th = -1;
            MissionLevel.TileType? lastTile = null;
            for (int y = 0; y < lev.Height; y++) {
                for (int x = 0; x < lev.Width; x++) {
                    if (!Const.DEBUG_VISIBLE_ALL && !lev.Explored[x, y]) continue;
                    if (lev.Map[x, y] != lastTile) {
                        TexDetails? det = lev.Map[x, y] switch {
                            MissionLevel.TileType.Floor => Textures.GenerateFloorTexture(lev),
                            MissionLevel.TileType.DoorVertical => Textures.GenerateFloorTexture(lev),
                            MissionLevel.TileType.DoorHorizontal => Textures.GenerateFloorTexture(lev),
                            MissionLevel.TileType.OpenDoorVertical => Textures.GenerateFloorTexture(lev),
                            MissionLevel.TileType.OpenDoorHorizontal => Textures.GenerateFloorTexture(lev),
                            MissionLevel.TileType.Wall => Textures.GenerateWallTexture(lev, GetWallSides(lev, x, y)),
                            MissionLevel.TileType.SecretDoorHorizontal => Textures.GenerateWallTexture(lev, GetWallSides(lev, x, y)),
                            MissionLevel.TileType.SecretDoorVertical => Textures.GenerateWallTexture(lev, GetWallSides(lev, x, y)),
                            _ => null //throw new Exception("Unhandled texture requested : " + lev.Map[x, y]),
                        };
                        if (det is null) continue;
                        int iTexID = det.Value.ID;
                        if (iTexID != iLastID) {
                            GL.BindTexture(TextureTarget.Texture2D, iTexID);
                            iLastID = iTexID;
                            tw = det.Value.W / Textures.TileSize;
                            th = det.Value.H / Textures.TileSize;
                            prog.SetUniformFast("texScale", (1f / tw) - (TexEpsilon * 2f), (1f / th) - (TexEpsilon * 2f));
                        }
                    }
                    // Setup the correct texture
                    int itc = textureCoords[x, y];
                    if (itc != lastItc) {
                        float tx = (float)((itc & 3) % tw) / (float)tw;
                        float ty = (float)((itc / 4) % th) / (float)th;
                        prog.SetUniformFast("texPos", tx + TexEpsilon, ty + TexEpsilon);
                    }
                    // Draw the tile at the correct place
                    Matrix4 pTranslateM = Matrix4.CreateTranslation(x, y, Const.TileLayer);
                    prog.SetUniformFast("model", pTranslateM);
                    Square.Textured.Draw();
                }
            }
            // Finally unbind the square vertex details
            Square.Textured.Unbind();
        }
        private static Textures.WallSide GetWallSides(MissionLevel lev, int x, int y) {
            // Catch unexpected values
            if (x < 0 || x >= lev.Width || y < 0 || y >= lev.Height) return Textures.AllSides;
            if (!lev.LooksLikeAWall(x, y)) return Textures.AllSides;

            // Is there a floor tile in the eight neighbouring cells?
            Textures.WallSide ws = 0;
            if (x > 0 && !lev.LooksLikeAWall(x - 1, y)) ws |= Textures.WallSide.Left;
            if (x < lev.Width - 1 && !lev.LooksLikeAWall(x + 1, y)) ws |= Textures.WallSide.Right;
            if (y > 0 && !lev.LooksLikeAWall(x, y - 1)) ws |= Textures.WallSide.Up;
            if (y < lev.Height - 1 && !lev.LooksLikeAWall(x, y + 1)) ws |= Textures.WallSide.Down;
            if (x > 0 && y > 0 && !lev.LooksLikeAWall(x - 1, y - 1)) ws |= Textures.WallSide.UpLeft;
            if (x < lev.Width - 1 && y > 0 && !lev.LooksLikeAWall(x + 1, y - 1)) ws |= Textures.WallSide.UpRight;
            if (x > 0 && y < lev.Height - 1 && !lev.LooksLikeAWall(x - 1, y + 1)) ws |= Textures.WallSide.DownLeft;
            if (x < lev.Width - 1 && y < lev.Height - 1 && !lev.LooksLikeAWall(x + 1, y + 1)) ws |= Textures.WallSide.DownRight;
            return ws;
        }
        private static void DrawEntryLocation(MissionLevel lev, ShaderProgram prog, Point p) {
            if (!Const.DEBUG_VISIBLE_ALL && !lev.Explored[p.X, p.Y]) return;
            prog.SetUniform("textureEnabled", false);
            prog.SetUniform("flatColour", new Vector4(1f, 1f, 0f, 1f));
            Matrix4 pTranslateM = Matrix4.CreateTranslation(p.X + 0.1f, p.Y + 0.1f, Const.DoodadLayer);
            Matrix4 pScaleM = Matrix4.CreateScale(0.8f);
            prog.SetUniform("model", pScaleM * pTranslateM);
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Flat.BindAndDraw();

            prog.SetUniform("flatColour", new Vector4(0.3f, 0.3f, 0.3f, 1f));
            pTranslateM = Matrix4.CreateTranslation(p.X + 0.5f, p.Y + 0.3f, Const.DoodadLayer);
            pScaleM = Matrix4.CreateScale(0.3f, 0.4f, 1f);
            prog.SetUniform("model", pScaleM * pTranslateM);
            GL.UseProgram(prog.ShaderProgramHandle);
            Triangle.Flat.BindAndDraw();
        }
        private static void DrawExitLocation(MissionLevel lev, ShaderProgram prog, Point p) {
            if (!Const.DEBUG_VISIBLE_ALL && !lev.Explored[p.X, p.Y]) return;
            prog.SetUniform("textureEnabled", false);
            prog.SetUniform("flatColour", new Vector4(1f, 1f, 0f, 1f));
            Matrix4 pTranslateM = Matrix4.CreateTranslation(p.X + 0.1f, p.Y + 0.1f, Const.DoodadLayer);
            Matrix4 pScaleM = Matrix4.CreateScale(0.8f);
            prog.SetUniform("model", pScaleM * pTranslateM);
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Flat.BindAndDraw();

            prog.SetUniform("flatColour", new Vector4(0.3f, 0.3f, 0.3f, 1f));
            pTranslateM = Matrix4.CreateTranslation(p.X + 0.5f, p.Y + 0.65f, Const.DoodadLayer);
            pScaleM = Matrix4.CreateScale(0.3f, -0.4f, 1f);
            prog.SetUniform("model", pScaleM * pTranslateM);
            GL.UseProgram(prog.ShaderProgramHandle);
            Triangle.Flat.BindAndDraw();
        }
        private static void DrawTargetLocation(MissionLevel lev, ShaderProgram prog, Point p) {
            if (!Const.DEBUG_VISIBLE_ALL && !lev.Explored[p.X, p.Y]) return;
            prog.SetUniform("textureEnabled", false);
            prog.SetUniform("flatColour", new Vector4(1f, 0.6f, 0f, 1f));
            Matrix4 pTranslateM = Matrix4.CreateTranslation(p.X + 0.1f, p.Y + 0.1f, Const.DoodadLayer);
            Matrix4 pScaleM = Matrix4.CreateScale(0.8f);
            prog.SetUniform("model", pScaleM * pTranslateM);
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Flat.BindAndDraw();

            prog.SetUniform("flatColour", new Vector4(0.3f, 0.3f, 0.3f, 1f));
            pTranslateM = Matrix4.CreateTranslation(p.X + 0.2f, p.Y + 0.2f, Const.DoodadLayer);
            pScaleM = Matrix4.CreateScale(0.6f, 0.6f, 1f);
            prog.SetUniform("model", pScaleM * pTranslateM);
            GL.UseProgram(prog.ShaderProgramHandle);
            Cross.Flat.BindAndDraw();
        }
        private static void DrawFogOfWar(MissionLevel lev, ShaderProgram prog) {
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            prog.SetUniform("textureEnabled", true);
            GL.BindTexture(TextureTarget.Texture2D, Textures.FogOfWarTexture);
            prog.SetUniform("texPos", 0f, 0f);
            prog.SetUniform("texScale", 1f, 1f);
            GL.DepthMask(false);
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Textured.Bind();
            for (int y = 0; y < lev.Height; y++) {
                for (int x = 0; x < lev.Width; x++) {
                    if (lev.Map[x, y] == MissionLevel.TileType.Void) continue;
                    if (!Const.DEBUG_VISIBLE_ALL && lev.Explored[x, y] && !lev.Visible[x, y]) {
                        Matrix4 pTranslateM = Matrix4.CreateTranslation(x, y, Const.EntityLayer);
                        prog.SetUniformFast("model", pTranslateM);
                        Square.Textured.Draw();
                    }
                }
            }
            Square.Textured.Unbind();
            GL.DepthMask(true);
            GL.Disable(EnableCap.Blend);
        }
        public static void DisplayEntities(MissionLevel lev, ShaderProgram prog, bool bShowLabels, bool bShowStatBars, bool bShowEffects, float fViewHeight, float aspect, Matrix4 viewM) {
            // Display soldiers & creatures
            GL.Enable(EnableCap.Blend);
            GL.Disable(EnableCap.DepthTest);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            // To handle concurrent access to these lists, create RO copies first, and loop over those
            IEnumerable<Point> lItems = new List<Point>(lev.GroundItems.Keys).AsReadOnly();
            foreach (Point pt in lItems) {
                if (lev.Visible[pt.X, pt.Y] || Const.DEBUG_VISIBLE_ALL) DisplayItemStack(lev, prog, pt);
            }
            IEnumerable<Point> lTraps = new List<Point>(lev.GroundTraps.Keys).AsReadOnly();
            foreach (Point pt in lTraps) {
                if (lev.Visible[pt.X, pt.Y] || Const.DEBUG_VISIBLE_ALL) DisplayTrap(lev, prog, pt);
            }
            IEnumerable<IEntity> lEntities = lev.AllEntities.ToList().AsReadOnly();
            foreach (IEntity e in lEntities) {
                if (lev.Visible[e.X, e.Y] ||
                    lev.Visible[e.X + e.Size - 1, e.Y] ||
                    lev.Visible[e.X, e.Y + e.Size - 1] ||
                    lev.Visible[e.X + e.Size - 1, e.Y + e.Size - 1] ||
                    Const.DEBUG_VISIBLE_ALL) {
                    if (e is Soldier s) SoldierRenderer.Display(s, prog, bShowLabels, bShowStatBars, bShowEffects, fViewHeight, aspect, viewM);
                    else if (e is Creature c) CreatureRenderer.Display(c, prog, bShowLabels, bShowStatBars, bShowEffects, fViewHeight, aspect, viewM);
                    else if (e is ResourceNode rn) ResourceNodeRenderer.Display(rn, prog, bShowLabels, bShowStatBars, bShowEffects, fViewHeight, aspect, viewM);
                    else throw new NotImplementedException($"Unknown IEntity type : {e.GetType()}");
                }
            }
        }
        private static void DisplayItemStack(MissionLevel lev, ShaderProgram prog, Point pt) {
            if (!lev.GroundItems.TryGetValue(pt, out Stash? st)) {
                return; // Happened once. No idea why.
            }
            if (st.Hidden) return;
            TexSpecs ts;
            if (st.ContainsOnlyCorpses) ts = Textures.GetTexCoords(Textures.MiscTexture.Bones, true);
            else if (st.Count < 6) ts = Textures.GetTexCoords(Textures.MiscTexture.Coins, true);
            else ts = Textures.GetTexCoords(Textures.MiscTexture.Treasure, true);

            GL.BindTexture(TextureTarget.Texture2D, ts.ID);
            prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 1f));
            prog.SetUniform("textureEnabled", true);
            prog.SetUniform("texPos", ts.X, ts.Y);
            prog.SetUniform("texScale", ts.W, ts.H);
            Matrix4 pTranslateM = Matrix4.CreateTranslation(pt.X + 0.1f, pt.Y + 0.9f, Const.EntityLayer);
            Matrix4 pScaleM = Matrix4.CreateScale(0.8f, -0.8f, 1f);
            prog.SetUniform("model", pScaleM * pTranslateM);
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Textured.BindAndDraw();
        }
        private static void DisplayTrap(MissionLevel lev, ShaderProgram prog, Point pt) {
            if (lev.GroundTraps[pt].Hidden) return;
            TexSpecs ts = Textures.GetTexCoords(Textures.MiscTexture.Trap, true);
            GL.BindTexture(TextureTarget.Texture2D, ts.ID);
            prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 1f));
            prog.SetUniform("textureEnabled", true);
            prog.SetUniform("texPos", ts.X, ts.Y);
            prog.SetUniform("texScale", ts.W, ts.H);
            Matrix4 pTranslateM = Matrix4.CreateTranslation(pt.X + 0.1f, pt.Y + 0.9f, Const.EntityLayer);
            Matrix4 pScaleM = Matrix4.CreateScale(0.8f, -0.8f, 1f);
            prog.SetUniform("model", pScaleM * pTranslateM);
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Textured.BindAndDraw();
        }
        public static void DrawDetectionMap(MissionLevel lev, ShaderProgram prog, bool[,] DetectionMap) {
            TexSpecs ts = Textures.GetTexCoords(Textures.MiscTexture.Alert, true);
            GL.BindTexture(TextureTarget.Texture2D, ts.ID);
            prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 1f));
            prog.SetUniform("textureEnabled", true);
            prog.SetUniform("texPos", ts.X, ts.Y);
            prog.SetUniform("texScale", ts.W, ts.H);
            GL.UseProgram(prog.ShaderProgramHandle);
            Matrix4 pScaleM = Matrix4.CreateScale(0.8f, -0.8f, 1f);
            Square.Textured.Bind();
            for (int y = 0; y < lev.Height; y++) {
                for (int x = 0; x < lev.Width; x++) {
                    if (!Const.DEBUG_VISIBLE_ALL && !lev.Explored[x, y]) continue;
                    if (!DetectionMap[x, y]) continue;
                    Matrix4 pTranslateM = Matrix4.CreateTranslation(x + 0.1f, y + 0.9f, Const.GUILayer);
                    prog.SetUniformFast("model", pScaleM * pTranslateM);
                    Square.Textured.Draw();
                }
            }
            Square.Textured.Unbind();
        }
        public static void DrawSelectedEntityVis(MissionLevel lev, ShaderProgram prog, IEntity en) {
            prog.SetUniform("flatColour", new Vector4(1f, 1f, 1f, 0.5f));
            prog.SetUniform("textureEnabled", false);
            Matrix4 pScaleM = Matrix4.CreateScale(0.4f);
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            GL.UseProgram(prog.ShaderProgramHandle);
            Square.Textured.Bind();
            for (int y = 0; y < lev.Height; y++) {
                for (int x = 0; x < lev.Width; x++) {
                    if (!en.CanSee(x, y)) continue;
                    Matrix4 pTranslateM = Matrix4.CreateTranslation(x + 0.3f, y + 0.3f, Const.GUILayer);
                    prog.SetUniformFast("model", pScaleM * pTranslateM);
                    Square.Textured.Draw();
                }
            }
            Square.Textured.Unbind();
        }
    }
}
