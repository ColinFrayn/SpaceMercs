using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SpaceMercs.Graphics.Shapes;

namespace SpaceMercs.Graphics {
    internal static class ShipTypeRenderer {
        private sealed class ShapeCache {
            public GLShape? Perimeter;
            public GLShape? Shields;
        }
        private static readonly Dictionary<ShipType, ShapeCache> shapes = [];

        public static void DrawPerimeter(ShipType tp, ShaderProgram prog) {
            GLShape? perimeter = GetPerimeter(tp);
            if (perimeter is null) return;
            GL.UseProgram(prog.ShaderProgramHandle);
            perimeter.BindAndDraw();
        }
        public static void DrawShields(ShipType tp, ShaderProgram prog) {
            GLShape? shields = GetShields(tp);
            if (shields is null) return;
            GL.UseProgram(prog.ShaderProgramHandle);
            shields.BindAndDraw();
        }
        private static GLShape? GetPerimeter(ShipType tp) {
            ShapeCache cache = GetCache(tp);
            if (cache.Perimeter is null) {
                // Set up the render list
                List<VertexPos3D> vertices = new List<VertexPos3D>();
                foreach (var pt in tp.Perimeter) {
                    vertices.Add(new VertexPos3D(new Vector3(pt.X, pt.Y, 0f)));
                }
                cache.Perimeter = new GLShape(vertices.ToArray(), Enumerable.Range(0, vertices.Count).ToArray(), PrimitiveType.LineLoop);
            }
            return cache.Perimeter;
        }
        private static GLShape? GetShields(ShipType tp) {
            ShapeCache cache = GetCache(tp);
            if (cache.Shields is null) {
                // Triangulate the shield perimeter
                List<Vector2> shield = tp.ShieldShape.Select(p => new Vector2(p.X, p.Y)).ToList();
                List<Vector2> triangles = GraphicsUtils.Triangulate(shield);
                List<VertexPos3D> vertices = new List<VertexPos3D>();
                // Set up the render list
                foreach (Vector2 pt in triangles) {
                    vertices.Add(new VertexPos3D(new Vector3(pt.X, pt.Y, 0f)));
                }
                cache.Shields = new GLShape(vertices.ToArray(), Enumerable.Range(0, vertices.Count).ToArray(), PrimitiveType.Triangles);
            }
            return cache.Shields;
        }
        private static ShapeCache GetCache(ShipType tp) {
            if (!shapes.TryGetValue(tp, out ShapeCache? cache)) {
                cache = new ShapeCache();
                shapes.Add(tp, cache);
            }
            return cache;
        }
    }
}
