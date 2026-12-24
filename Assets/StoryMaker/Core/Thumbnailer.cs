using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>A tiny software renderer for palette pictures. Runs on any thread and needs no camera.</summary>
    public static class Thumbnailer
    {
        public struct Item { public MeshData mesh; public Xf xf; public Color color; public float glow; public bool skin; }

        public static Color32[] Shape(string shape, Color color, int size)
        {
            var info = ShapeLibrary.Get(shape);
            return Render(new List<Item> { new Item { mesh = info.Mesh, xf = new Xf { rot = Quaternion.identity, scale = info.size }, color = color } }, size);
        }

        public static Color32[] Objects(List<SceneObject> objects, int size) => Render(Collect(objects), size);

        /// <summary>A place from higher up and with its own roof off, so the picture shows what is inside.</summary>
        public static Color32[] Place(List<SceneObject> objects, int size)
        {
            var off = objects.FindAll(o => o.kind == ObjKind.Group && o.parent == objects[0].id && SetPieces.IsRoof(o)).ConvertAll(o => o.id);
            var seen = objects.FindAll(o => !off.Contains(o.id));
            foreach (var o in objects) if (off.Contains(o.parent)) { off.Add(o.id); seen.Remove(o); }
            return Render(Collect(seen), size, -24, off.Count > 0 ? 46 : 32);
        }

        static List<Item> Collect(List<SceneObject> objects)
        {
            var l = new List<Item>();
            foreach (var o in objects)
            {
                if (o.shape != null)
                {
                    // These pictures leave patterns out, so a tower of lit windows gets the colour it has from afar.
                    var s = o.shape.surface; bool lights = s.pattern == "Window lights"; var c = lights ? Color.Lerp(Hex.Parse("#39414E"), s.color, 0.3f) : s.color; c.a = s.color.a;
                    l.Add(new Item { mesh = ShapeLibrary.Get(o.shape.shape).Mesh, xf = Xf.World(objects, o), color = c, glow = lights ? 0 : s.glow });
                }
                else if (o.effect != null && o.effect.effect == "Fire")
                {
                    var x = Xf.World(objects, o); x.pos += Vector3.up * 0.3f * o.effect.size; x.scale = new Vector3(0.36f, 0.62f, 0.36f) * o.effect.size;
                    l.Add(new Item { mesh = ShapeLibrary.Get("Teardrop").Mesh, xf = x, color = Hex.Parse("#FF9A3D"), glow = 1 });
                }
                else if (o.effect != null && o.effect.effect == "Thin smoke")
                {
                    // Only the start of the curl, so what is smoking stays big in the picture.
                    var from = Xf.World(objects, o).pos; float size = o.effect.size;
                    for (int i = 0; i < 9; i++)
                        l.Add(new Item { mesh = ShapeLibrary.Get("Sphere").Mesh, xf = new Xf { pos = from + new Vector3(Mathf.Sin(i * 0.8f) * 0.0012f * i, 0.005f + i * 0.0075f, 0) * size, rot = Quaternion.identity, scale = new Vector3(0.004f + i * 0.0011f, 0.013f, 0.004f + i * 0.0011f) * size }, color = Hex.Parse("#DCE0E8C0"), glow = 0.4f });
                }
            }
            return l;
        }

        /// <summary>A bird's-eye picture of a scene, for the story list.</summary>
        public static Color32[] Scene(StoryScene scene, int size)
        {
            var seen = scene.objects.FindAll(o => !o.hidden && (o.shape != null || o.kind == ObjKind.Group));
            if (seen.Count == 0 && !scene.env.ground) return new Color32[size * size];
            var items = Collect(seen);
            Vector3 lo = Vector3.zero, hi = Vector3.zero;
            foreach (var i in items) { lo = Vector3.Min(lo, i.xf.pos); hi = Vector3.Max(hi, i.xf.pos); }
            float r = Mathf.Clamp(Mathf.Max(hi.x - lo.x, hi.z - lo.z) * 0.42f, 5, 60);
            var c = new Vector3((lo.x + hi.x) / 2, 0, (lo.z + hi.z) / 2);
            if (scene.env.ground && scene.env.terrain != null)
            {
                var land = Land.From(scene.env); r = Mathf.Clamp(land.size * 0.5f, 5, 60); c = new Vector3(0, land.Height(0, 0), 0);
                foreach (var (mesh, color) in land.Pictured(scene.env, 48)) items.Add(new Item { mesh = mesh, xf = Xf.Identity, color = color });
                items.Add(new Item { mesh = land.Rim(2f), xf = Xf.Identity, color = scene.env.groundColor });
                if (scene.env.terrain.water) items.Add(new Item { mesh = ShapeLibrary.Get("Cube").Mesh, xf = new Xf { pos = new Vector3(0, scene.env.terrain.waterHeight - 0.02f, 0), rot = Quaternion.identity, scale = new Vector3(land.size, 0.04f, land.size) }, color = scene.env.terrain.waterColor });
            }
            else if (scene.env.ground) items.Add(new Item { mesh = ShapeLibrary.Get("Cylinder").Mesh, xf = new Xf { pos = c + Vector3.down * 0.5f, rot = Quaternion.identity, scale = new Vector3(r * 2.3f, 1, r * 2.3f) }, color = scene.env.groundColor });
            return Render(items, size, -150, 27, c + Vector3.up * r * 0.16f, r * 0.98f);
        }

        /// <summary>A head-and-shoulders portrait.</summary>
        public static Color32[] Portrait(CharacterDef d, int size)
        {
            var m = CharacterBuilder.Build(d, 1.7f);
            var l = StandingStill(d, m, "Happy");
            var head = m.bindPos[(int)Bone.Head] * m.scale;
            return Render(l, size, -22, 6, head + new Vector3(0, 0.075f, 0), 0.235f);
        }

        /// <summary>Every piece of a character in its bind pose.</summary>
        public static List<Item> StandingStill(CharacterDef d, CharacterModel m, string expression)
        {
            var l = new List<Item>();
            var body = new Xf { rot = Quaternion.identity, scale = Vector3.one * m.scale };
            foreach (var p in m.parts) l.Add(new Item { mesh = p.mesh, xf = body, color = CharacterCatalog.Color(d, p.slot), skin = p.slot == "skin" });
            var f = m.face;
            var shape = FaceMeshes.Shape(expression, 0);
            var head = body.Child(new Xf { pos = m.bindPos[(int)Bone.Head], rot = Quaternion.identity, scale = Vector3.one * f.scale });
            foreach (int side in new[] { 1, -1 })
            {
                var flip = new Xf { rot = Quaternion.identity, scale = new Vector3(side, 1, 1) };
                foreach (var part in FaceMeshes.EyeParts(f))
                    l.Add(new Item { mesh = part.mesh, xf = head.Child(flip).Child(new Xf { pos = f.eye, rot = FaceMeshes.LidRotation(f, part.group, shape.lids), scale = Vector3.one }), color = FaceMeshes.Slot(d, part.slot) });
                l.Add(new Item { mesh = f.brow, xf = head.Child(flip).Child(new Xf { pos = f.browPos + Vector3.up * shape.browRaise * 0.006f, rot = FaceMeshes.BrowRotation(f, shape.browAngle), scale = Vector3.one }), color = FaceMeshes.Slot(d, "brows") });
            }
            var mouth = FaceMeshes.Mouth(f, shape);
            l.Add(new Item { mesh = mouth.lips, xf = head, color = CharacterCatalog.Color(d, "lips") });
            l.Add(new Item { mesh = mouth.inside, xf = head, color = Hex.Parse(FaceMeshes.Inside) });
            l.Add(new Item { mesh = mouth.teeth, xf = head, color = Hex.Parse(FaceMeshes.Teeth) });
            foreach (var a in d.parts)
            {
                int b = (int)Skeleton.FromLabel(a.bone);
                var part = new Xf { pos = a.pos, rot = MathX.Euler(a.rot), scale = a.scale };
                l.Add(new Item { mesh = ShapeLibrary.Get(a.shape).Mesh, xf = body.Child(new Xf { pos = m.bindPos[b], rot = m.bindRot[b], scale = Vector3.one }).Child(part), color = a.surface.color, glow = a.surface.glow });
            }
            return l;
        }

        public static Color32[] Render(List<Item> items, int size, float yaw = -32, float pitch = 24, Vector3? centre = null, float radius = 0)
        {
            const int AA = 2;
            int w = size * AA;
            // The camera looks along +z after turning the world; characters face +z, so turn them round to face it.
            var view = MathX.Euler(-pitch, 0, 0) * MathX.Euler(0, 180 + yaw, 0);
            var pts = new List<Vector3[]>();
            Vector3 lo = Vector3.one * 1e9f, hi = -lo;
            foreach (var it in items)
            {
                var p = new Vector3[it.mesh.v.Count];
                for (int i = 0; i < p.Length; i++) { p[i] = view * it.xf.Point(it.mesh.v[i]); lo = Vector3.Min(lo, p[i]); hi = Vector3.Max(hi, p[i]); }
                pts.Add(p);
            }
            var c = centre.HasValue ? view * centre.Value : (lo + hi) * 0.5f;
            float r = radius > 0 ? radius : Mathf.Max(hi.x - lo.x, hi.y - lo.y) * 0.54f + 1e-4f, k = w * 0.5f / r;
            var rgb = new Vector3[w * w]; var depth = new float[w * w];
            for (int i = 0; i < depth.Length; i++) depth[i] = 1e9f;
            var light = new Vector3(0.28f, 0.66f, -0.7f).normalized;
            // Glass goes last, so what stands behind it shows through.
            for (int pass = 0; pass < 2; pass++) for (int n = 0; n < items.Count; n++)
            {
                bool clear = items[n].color.a < 0.996f;
                if (clear != (pass == 1)) continue;
                var it = items[n]; var p = pts[n]; var t = it.mesh.t; var nr = it.mesh.n;
                var turn = view * it.xf.rot;
                var shade = new Vector3[p.Length];
                var col = new Vector3(it.color.r, it.color.g, it.color.b);
                for (int i = 0; i < p.Length; i++)
                {
                    var q = (turn * Xf.Div(nr[i], it.xf.scale)).normalized;
                    if (q.z > 0.2f) q = -q;                                    // inside faces
                    var own = col; if (it.skin) { var f = FaceMeshes.Flushed(it.mesh.uv[i].x); own = new Vector3(col.x * f.r, col.y * f.g, col.z * f.b); }
                    shade[i] = own * (0.4f + 0.14f * q.y + 0.6f * Mathf.Max(0, Vector3.Dot(q, light)) + it.glow * 0.5f);
                }
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    Vector3 a = p[t[i]], b = p[t[i + 1]], d = p[t[i + 2]];
                    float ax = (a.x - c.x) * k + w * 0.5f, ay = (a.y - c.y) * k + w * 0.5f, bx = (b.x - c.x) * k + w * 0.5f, by = (b.y - c.y) * k + w * 0.5f, dx = (d.x - c.x) * k + w * 0.5f, dy = (d.y - c.y) * k + w * 0.5f;
                    float area = (bx - ax) * (dy - ay) - (dx - ax) * (by - ay);
                    if (Mathf.Abs(area) < 1e-6f) continue;
                    int x0 = Mathf.Max(0, (int)Mathf.Min(ax, Mathf.Min(bx, dx))), x1 = Mathf.Min(w - 1, (int)Mathf.Max(ax, Mathf.Max(bx, dx)) + 1);
                    int y0 = Mathf.Max(0, (int)Mathf.Min(ay, Mathf.Min(by, dy))), y1 = Mathf.Min(w - 1, (int)Mathf.Max(ay, Mathf.Max(by, dy)) + 1);
                    for (int y = y0; y <= y1; y++)
                        for (int x = x0; x <= x1; x++)
                        {
                            float px = x + 0.5f, py = y + 0.5f;
                            float wb = ((px - ax) * (dy - ay) - (dx - ax) * (py - ay)) / area, wd = ((bx - ax) * (py - ay) - (px - ax) * (by - ay)) / area, wa = 1 - wb - wd;
                            if (wa < 0 || wb < 0 || wd < 0) continue;
                            float z = a.z * wa + b.z * wb + d.z * wd; int o = y * w + x;
                            if (z >= depth[o]) continue;
                            var tint = shade[t[i]] * wa + shade[t[i + 1]] * wb + shade[t[i + 2]] * wd;
                            if (clear && depth[o] < 1e8f) { rgb[o] = Vector3.Lerp(rgb[o], tint, it.color.a); continue; }
                            depth[o] = z;
                            rgb[o] = tint;
                        }
                }
            }
            var px8 = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var s = Vector3.zero; int hit = 0;
                    for (int j = 0; j < AA * AA; j++) { int o = (y * AA + j / AA) * w + x * AA + j % AA; if (depth[o] < 1e8f) { s += rgb[o]; hit++; } }
                    if (hit > 0) s /= hit;
                    px8[y * size + x] = new Color32(B(s.x), B(s.y), B(s.z), (byte)(255 * hit / (AA * AA)));
                }
            return px8;
        }

        static byte B(float f) => (byte)(Mathf.Clamp01(f) * 255f);
    }
}
