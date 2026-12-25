using System;
using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    public sealed class ShapeInfo
    {
        public string name, category;
        public Vector3 size;            // starting size when placed
        public Func<MeshData> build;
        public float smoothing;
        MeshData mesh;
        public MeshData Mesh => mesh ?? (mesh = smoothing > 0 ? build().Smooth(smoothing) : build());
        /// <summary>The shape with a pattern laid out over it for its real size.</summary>
        public MeshData Fitted(Vector3 size, string pattern, float tiling) => pattern == "Soft spot" ? Mesh.OnceMapped(size) : Mesh.BoxMapped(size, tiling, pattern == "Window lights" && size.y > 1f);
    }

    /// <summary>Every building block. Shapes are 1x1x1 around the origin and get stretched by the object's scale.</summary>
    public static class ShapeLibrary
    {
        public static readonly List<ShapeInfo> All = new List<ShapeInfo>();
        static readonly Dictionary<string, ShapeInfo> byName = new Dictionary<string, ShapeInfo>();

        public static ShapeInfo Get(string name) => name != null && byName.TryGetValue(name, out var s) ? s : byName["Cube"];
        public static bool Exists(string name) => name != null && byName.ContainsKey(name);

        static void Add(string category, string name, Vector3 size, float smoothing, Func<MeshData> build)
        {
            var s = new ShapeInfo { name = name, category = category, size = size, smoothing = smoothing, build = build };
            All.Add(s);
            byName[name] = s;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector2 P(float x, float y) => new Vector2(x, y);
        const float H = 0.5f;

        static ShapeLibrary()
        {
            // ---- Basic ----
            Add("Basic", "Cube", V(1, 1, 1), 1, () => new MeshData().Box(V(-H, -H, -H), V(H, H, H)));
            Add("Basic", "Sphere", V(1, 1, 1), 180, () => Lathe(Arc(0, 0, H, -90, 90, 16), 32));
            Add("Basic", "Cylinder", V(1, 1, 1), 40, () => Lathe(new[] { P(0, -H), P(H, -H), P(H, H), P(0, H) }, 32));
            Add("Basic", "Cone", V(1, 1, 1), 40, () => Lathe(new[] { P(0, -H), P(H, -H), P(0, H) }, 32));
            Add("Basic", "Capsule", V(0.6f, 1.2f, 0.6f), 180, () => Lathe(Join(ArcXY(0, -0.25f, H, 0.25f, -90, 0, 8), ArcXY(0, 0.25f, H, 0.25f, 0, 90, 8)), 24));
            Add("Basic", "Pyramid", V(1, 1, 1), 1, () => Lathe(new[] { P(0, -H), P(H * 1.41421f, -H), P(0, H) }, 4, 45));
            Add("Basic", "Wedge", V(1, 1, 1), 1, () => Extrude(Turn, P(-H, -H), P(H, -H), P(H, H)));
            Add("Basic", "Rounded cube", V(1, 1, 1), 60, RoundedCube);
            Add("Basic", "Donut", V(1, 0.3f, 1), 180, () => Torus(0.35f, 0.15f, 36, 16));
            Add("Basic", "Dome", V(1, 0.5f, 1), 60, () => Lathe(Join(new[] { P(0, -H) }, ArcXY(0, -H, H, 1f, 0, 90, 12)), 32));
            Add("Basic", "Egg", V(0.7f, 1, 0.7f), 180, () => Lathe(Join(ArcXY(0, -0.1f, H, 0.4f, -90, 0, 10), ArcXY(0, -0.1f, H, 0.6f, 0, 90, 10)), 28));
            Add("Basic", "Flat panel", V(1, 0.02f, 1), 1, () => new MeshData().Box(V(-H, -H, -H), V(H, H, H)));
            Add("Basic", "Cut cone", V(1, 1, 1), 40, () => Lathe(new[] { P(0, -H), P(H, -H), P(0.28f, H), P(0, H) }, 32));
            Add("Basic", "Cut pyramid", V(1, 1, 1), 1, () => Lathe(new[] { P(0, -H), P(H * 1.41421f, -H), P(0.28f * 1.41421f, H), P(0, H) }, 4, 45));
            Add("Basic", "Triangle pyramid", V(1, 1, 1), 1, () => Lathe(new[] { P(0, -H), P(H, -H), P(0, H) }, 3));
            Add("Basic", "Rounded cylinder", V(1, 1, 1), 60, () => Lathe(Join(new[] { P(0, -H) }, ArcXY(0.38f, -0.38f, 0.12f, 0.12f, -90, 0, 6), ArcXY(0.38f, 0.38f, 0.12f, 0.12f, 0, 90, 6), new[] { P(0, H) }), 32));
            Add("Basic", "Sliced cylinder", V(1, 0.4f, 1), 35, () => Extrude(Up, Join(new[] { P(0, 0) }, Arc(0, 0, H, 135, 405, 28))));
            Add("Basic", "Low-poly ball", V(1, 1, 1), 1, LowPolyBall);
            Add("Basic", "Hollow dome", V(2, 1, 2), 60, () => Lathe(Join(ArcXY(0, -H, 0.47f, 0.94f, 90, 0, 14), ArcXY(0, -H, H, 1f, 0, 90, 14)), 32));
            Add("Basic", "Open box", V(1, 0.6f, 1), 1, () => Lathe(new[] { P(0, -H), P(H * 1.41421f, -H), P(H * 1.41421f, H), P(0.44f * 1.41421f, H), P(0.44f * 1.41421f, -0.4f), P(0, -0.4f) }, 4, 45));
            Add("Basic", "Bent pipe", V(1, 1, 0.4f), 50, () => Pipe(a => V(-H + Mathf.Cos(a) * 0.8f, -H + Mathf.Sin(a) * 0.8f, 0), 0, 90, 14, 0.2f, V(1, 1, 2.5f)));
            Add("Basic", "Half ring", V(1, 0.5f, 0.2f), 50, () => Pipe(a => V(Mathf.Cos(a) * 0.4f, -0.25f + Mathf.Sin(a) * 0.4f, 0), 0, 180, 24, 0.1f, V(1, 2, 5)));

            // ---- Building ----
            Add("Building", "Wall", V(4, 3, 0.2f), 1, () => new MeshData().Box(V(-H, -H, -H), V(H, H, H)));
            Add("Building", "Wall with door", V(4, 3, 0.2f), 1, () => Holes(-0.14f, -H, 0.14f, 0.22f));
            Add("Building", "Wall with window", V(4, 3, 0.2f), 1, () => Holes(-0.2f, -0.15f, 0.2f, 0.25f));
            Add("Building", "Wall with arch", V(4, 3, 0.2f), 35, () => Extrude(null, ArchWall()));
            Add("Building", "Floor", V(4, 0.2f, 4), 1, () => new MeshData().Box(V(-H, -H, -H), V(H, H, H)));
            Add("Building", "Gable roof", V(5, 1.6f, 5), 1, () => Extrude(null, P(-H, -H), P(H, -H), P(0, H)));
            Add("Building", "Hip roof", V(5, 1.6f, 5), 1, () => Lathe(new[] { P(0, -H), P(H * 1.41421f, -H), P(0.12f * 1.41421f, H), P(0, H) }, 4, 45));
            Add("Building", "Gable end", V(4, 1.6f, 0.2f), 1, () => Extrude(null, P(-H, -H), P(H, -H), P(0, H)));
            Add("Building", "Stairs", V(1.6f, 2, 3), 1, () => Extrude(Turn, StairProfile(10)));
            Add("Building", "Spiral stairs", V(3, 3, 3), 1, SpiralStairs);
            Add("Building", "Ramp", V(2, 1, 4), 1, () => Extrude(Turn, P(-H, -H), P(H, -H), P(H, H)));
            Add("Building", "Corner ramp", V(1, 1, 1), 1, CornerWedge);
            Add("Building", "Arch", V(3, 3, 0.6f), 35, () => Extrude(null, ArchBand(0.72f)));
            Add("Building", "Pillar", V(0.6f, 3, 0.6f), 35, () => Lathe(new[] {
                P(0, -H), P(H, -H), P(H, -0.46f), P(0.42f, -0.45f), P(0.36f, -0.42f), P(0.32f, 0.42f), P(0.4f, 0.44f), P(H, 0.46f), P(H, H), P(0, H) }, 24));
            Add("Building", "Half cylinder", V(1, 1, 0.5f), 35, () => Extrude(Up, ArcXY(0, -H, H, 1, 0, 180, 18)));
            Add("Building", "Quarter round", V(1, 1, 1), 35, () => Extrude(Up, Join(new[] { P(-H, -H) }, ArcXY(-H, -H, 1, 1, 0, 90, 12))));
            Add("Building", "Tube", V(1, 1, 1), 35, () => LatheRing(new[] { P(0.38f, -H), P(H, -H), P(H, H), P(0.38f, H) }, 32));
            Add("Building", "Frame", V(1.2f, 1.2f, 0.1f), 1, Frame);
            Add("Building", "Fence panel", V(2, 1, 0.1f), 1, FencePanel);
            Add("Building", "Curved wall", V(3, 3, 3), 35, () => Extrude(Up, CurvedBand(0.88f)));
            Add("Building", "Wall with two windows", V(6, 3, 0.2f), 1, () => Holes(-0.36f, -0.15f, -0.12f, 0.25f, 0.12f, -0.15f, 0.36f, 0.25f));
            Add("Building", "Wall with round window", V(4, 3, 0.2f), 35, RoundWindowWall);
            Add("Building", "Wall with wide door", V(4, 3, 0.2f), 1, () => Holes(-0.3f, -H, 0.3f, 0.3f));
            Add("Building", "Wall with pointed arch", V(4, 3, 0.2f), 25, () => Extrude(null, PointedArchWall()));
            Add("Building", "Window frame", V(1.2f, 1.2f, 0.1f), 1, () => Frame().Box(V(-0.03f, -0.42f, -0.3f), V(0.03f, 0.42f, 0.3f)).Box(V(-0.42f, -0.03f, -0.28f), V(0.42f, 0.03f, 0.28f)));
            Add("Building", "Battlements", V(4, 1, 0.3f), 1, () => Extrude(null, BattlementPoints(4)));
            Add("Building", "Railing", V(2, 1, 0.08f), 1, Railing);
            Add("Building", "Gate bars", V(2, 3, 0.12f), 1, GateBars);
            Add("Building", "Ladder", V(0.5f, 3, 0.08f), 1, Ladder);
            Add("Building", "Front steps", V(2, 0.6f, 1), 1, () => Extrude(Turn, StairProfile(3)));
            Add("Building", "Curved roof", V(5, 2, 5), 35, () => Extrude(null, Join(ArcXY(0, -H, H, 1, 0, 180, 20), ArcXY(0, -H, 0.46f, 0.9f, 180, 0, 20))));
            Add("Building", "Onion dome", V(2, 2.4f, 2), 60, () => Lathe(Join(new[] { P(0, -H) }, Curve(false, P(0.32f, -H), P(0.45f, -0.38f), P(H, -0.22f), P(0.47f, -0.05f), P(0.35f, 0.1f), P(0.19f, 0.22f), P(0.08f, 0.33f), P(0.03f, 0.43f), P(0, H))), 28));
            Add("Building", "Flat roof", V(8, 1, 6), 1, FlatRoof);
            Add("Building", "Building trim", V(8, 12, 6), 1, BuildingTrim);
            Add("Building", "Rooftop units", V(7, 3, 5), 30, RooftopUnits);
            Add("Building", "Shop front frame", V(12, 3.6f, 0.4f), 1, ShopFrontFrame);
            Add("Building", "Stepped tower", V(12, 30, 12), 1, () => Lathe(Around(P(0, -H), P(H, -H), P(H, 0.12f), P(0.485f, 0.12f), P(0.485f, 0.112f), P(0.4f, 0.112f), P(0.4f, 0.34f), P(0.385f, 0.34f), P(0.385f, 0.332f), P(0.27f, 0.332f), P(0.27f, 0.45f), P(0.255f, 0.45f), P(0.255f, 0.442f), P(0.02f, 0.442f), P(0.012f, H), P(0, H)), 4, 45));
            Add("Building", "Fluted pillar", V(0.7f, 3, 0.7f), 30, FlutedPillar);
            Add("Building", "Door frame", V(1.3f, 2.3f, 0.24f), 1, () => Boxes(-H, -H, -0.425f, H, 0.425f, -H, H, H, -0.425f, 0.456f, 0.425f, H));
            Add("Building", "Bookcase", V(1.2f, 2, 0.38f), 1, Bookcase);

            // ---- Prisms ----
            Add("Prisms", "Triangle", V(1, 1, 0.3f), 1, () => Extrude(null, P(-H, -H), P(H, -H), P(0, H)));
            Add("Prisms", "Pentagon", V(1, 1, 0.3f), 1, () => Extrude(null, Ngon(5)));
            Add("Prisms", "Hexagon", V(1, 1, 0.3f), 1, () => Extrude(null, Ngon(6)));
            Add("Prisms", "Octagon", V(1, 1, 0.3f), 1, () => Extrude(null, Ngon(8)));
            Add("Prisms", "Trapezoid", V(1, 1, 1), 1, () => Extrude(null, P(-H, -H), P(H, -H), P(0.25f, H), P(-0.25f, H)));
            Add("Prisms", "L shape", V(1, 1, 1), 1, () => Extrude(Up, P(-H, -H), P(H, -H), P(H, -0.1f), P(-0.1f, -0.1f), P(-0.1f, H), P(-H, H)));
            Add("Prisms", "Cross", V(1, 1, 0.3f), 1, () => Extrude(null,
                P(-0.17f, -H), P(0.17f, -H), P(0.17f, -0.17f), P(H, -0.17f), P(H, 0.17f), P(0.17f, 0.17f), P(0.17f, H), P(-0.17f, H), P(-0.17f, 0.17f), P(-H, 0.17f), P(-H, -0.17f), P(-0.17f, -0.17f)));
            Add("Prisms", "Diamond", V(1, 1, 0.3f), 1, () => Extrude(null, P(0, -H), P(H, 0), P(0, H), P(-H, 0)));
            Add("Prisms", "Half circle", V(1, 0.5f, 0.3f), 35, () => Extrude(null, ArcXY(0, -H, H, 1, 0, 180, 24)));
            Add("Prisms", "Rounded square", V(1, 1, 0.3f), 35, () => Extrude(null, RoundedOutline(-H, -H, H, H, 0.16f, 0.16f)));
            Add("Prisms", "Parallelogram", V(1.2f, 1, 0.3f), 1, () => Extrude(null, P(-H, -H), P(0.2f, -H), P(H, H), P(-0.2f, H)));
            Add("Prisms", "T shape", V(1, 1, 0.3f), 1, () => Extrude(null, P(-0.17f, -H), P(0.17f, -H), P(0.17f, 0.16f), P(H, 0.16f), P(H, H), P(-H, H), P(-H, 0.16f), P(-0.17f, 0.16f)));
            Add("Prisms", "U shape", V(1, 1, 0.3f), 1, () => Extrude(null, P(-H, -H), P(H, -H), P(H, H), P(0.2f, H), P(0.2f, -0.2f), P(-0.2f, -0.2f), P(-0.2f, H), P(-H, H)));

            // ---- Decor ----
            Add("Decor", "Star", V(1, 1, 0.25f), 1, () => Extrude(null, StarPoints(5, H, 0.21f)));
            Add("Decor", "Heart", V(1, 1, 0.3f), 35, () => Extrude(null, HeartPoints()));
            Add("Decor", "Arrow", V(1, 1, 0.2f), 1, () => Extrude(null, P(-H, -0.15f), P(0.05f, -0.15f), P(0.05f, -0.4f), P(H, 0), P(0.05f, 0.4f), P(0.05f, 0.15f), P(-H, 0.15f)));
            Add("Decor", "Crescent", V(1, 1, 0.2f), 35, () => Extrude(null, CrescentPoints()));
            Add("Decor", "Gear", V(1, 1, 0.2f), 1, () => Extrude(null, GearPoints(10)));
            Add("Decor", "Gem", V(0.6f, 0.8f, 0.6f), 1, () => Lathe(new[] { P(0, -H), P(H, 0.18f), P(0.3f, H), P(0, H) }, 8));
            Add("Decor", "Crystal", V(0.4f, 1.2f, 0.4f), 1, () => Lathe(new[] { P(0, -H), P(0.45f, -0.35f), P(H, 0.2f), P(0, H) }, 6));
            Add("Decor", "Teardrop", V(0.6f, 1, 0.6f), 180, () => Lathe(new[] {
                P(0, -H), P(0.2f, -0.46f), P(0.36f, -0.37f), P(0.46f, -0.24f), P(H, -0.08f), P(0.46f, 0.07f), P(0.35f, 0.2f), P(0.22f, 0.32f), P(0.1f, 0.43f), P(0, H) }, 24));
            Add("Decor", "Ring", V(1, 0.1f, 1), 180, () => Torus(0.45f, 0.05f, 48, 10));
            Add("Decor", "Bowl", V(0.6f, 0.3f, 0.6f), 50, () => Lathe(new[] {
                P(0, -H), P(0.22f, -H), P(0.4f, -0.2f), P(H, H), P(0.44f, H), P(0.34f, -0.1f), P(0.18f, -0.36f), P(0, -0.36f) }, 28));
            Add("Decor", "Vase", V(0.4f, 0.8f, 0.4f), 60, () => Lathe(new[] {
                P(0, -H), P(0.26f, -H), P(0.42f, -0.35f), P(H, -0.12f), P(0.42f, 0.1f), P(0.24f, 0.28f), P(0.22f, 0.38f), P(0.34f, H), P(0.28f, H), P(0.16f, 0.38f), P(0, 0.36f) }, 28));
            Add("Decor", "Crater", V(4, 0.5f, 4), 50, () => Lathe(new[] {
                P(0, -H), P(H, -H), P(0.44f, -0.3f), P(0.4f, 0.05f), P(0.37f, 0.38f), P(0.345f, H), P(0.32f, 0.42f), P(0.28f, 0.05f), P(0.22f, -0.22f), P(0.13f, -0.34f), P(0, -0.38f) }, 40));
            Add("Decor", "Rock", V(1.2f, 0.8f, 1), 30, Rock);
            Add("Decor", "Leaf", V(0.5f, 1, 0.05f), 50, () => Extrude(null, LeafPoints()));
            Add("Decor", "Spring", V(0.6f, 1, 0.6f), 180, Spring);
            Add("Decor", "Cloud", V(2, 1, 1.1f), 180, Cloud);
            Add("Decor", "Flower", V(1, 1, 0.2f), 35, () => Extrude(null, FlowerPoints(6)));
            Add("Decor", "Flame", V(0.8f, 1, 0.2f), 40, () => Extrude(null, Curve(true, P(-0.06f, -H), P(0.24f, -0.45f), P(0.44f, -0.28f), P(0.49f, -0.06f), P(0.4f, 0.16f), P(0.3f, 0.06f), P(0.2f, 0.02f),
                P(0.18f, 0.2f), P(0.08f, 0.38f), P(-0.08f, 0.49f), P(-0.06f, 0.3f), P(-0.18f, 0.14f), P(-0.36f, 0), P(-0.47f, -0.18f), P(-0.4f, -0.36f), P(-0.25f, -0.46f))));
            Add("Decor", "Lightning bolt", V(0.6f, 1, 0.15f), 1, () => Extrude(null, P(-0.08f, H), P(-H, -0.06f), P(-0.07f, -0.06f), P(-0.27f, -H), P(H, 0.12f), P(0.08f, 0.12f), P(0.4f, H)));
            Add("Decor", "Speech bubble", V(1.4f, 1, 0.15f), 35, () => Extrude(null, Join(new[] { P(-0.22f, -0.25f), P(-0.3f, -H), P(0, -0.25f) }, RoundedOutline(-H, -0.25f, H, H, 0.12f, 0.17f, 270))));
            Add("Decor", "Shield", V(0.7f, 0.9f, 0.1f), 35, () => Extrude(null, P(0, H), P(-H, 0.4f), P(-0.48f, 0.05f), P(-0.42f, -0.12f), P(-0.31f, -0.27f), P(-0.17f, -0.4f), P(0, -H),
                P(0.17f, -0.4f), P(0.31f, -0.27f), P(0.42f, -0.12f), P(0.48f, 0.05f), P(H, 0.4f)));
            Add("Decor", "Blade", V(0.12f, 1, 0.03f), 1, () => Lathe(new[] { P(0, -H), P(H, -H), P(0.42f, 0.25f), P(0, H) }, 4));
            Add("Decor", "Banner", V(0.8f, 1.6f, 0.04f), 1, () => Extrude(null, P(-H, H), P(-H, -H), P(0, -0.3f), P(H, -H), P(H, H)));
            Add("Decor", "Waving flag", V(1.4f, 0.9f, 0.25f), 60, () => Extrude(Up, WavePoints()));
            Add("Decor", "Bell", V(0.8f, 0.9f, 0.8f), 45, () => Lathe(new[] {
                P(0, 0.2f), P(0.2f, 0.1f), P(0.28f, -0.2f), P(0.42f, -H), P(H, -H), P(0.4f, -0.3f), P(0.34f, -0.08f), P(0.3f, 0.15f), P(0.21f, 0.31f), P(0.07f, 0.37f), P(0.07f, H), P(0, H) }, 28));
            Add("Decor", "Bottle", V(0.22f, 0.6f, 0.22f), 50, () => Lathe(new[] {
                P(0, -H), P(0.44f, -H), P(H, -0.47f), P(H, 0), P(0.42f, 0.11f), P(0.24f, 0.2f), P(0.17f, 0.28f), P(0.17f, 0.42f), P(0.23f, 0.43f), P(0.23f, H), P(0, H) }, 24));
            Add("Decor", "Goblet", V(0.3f, 0.45f, 0.3f), 50, () => Lathe(new[] {
                P(0, -H), P(0.4f, -H), P(0.36f, -0.45f), P(0.1f, -0.38f), P(0.07f, -0.08f), P(0.3f, 0.02f), P(0.46f, 0.2f), P(H, H), P(0.45f, H), P(0.4f, 0.2f), P(0.25f, 0.08f), P(0, 0.06f) }, 24));
            Add("Decor", "Boat hull", V(1.4f, 0.6f, 3.2f), 50, BoatHull);

            AddFitted("Decor", "Bare tree", V(3.6f, 5.4f, 3.4f), 60, BareTree);
            AddFitted("Decor", "Ring of pines", V(60, 8, 60), 40, RingOfPines);
            AddFitted("Decor", "Cobweb", V(0.9f, 0.9f, 0.04f), 1, Cobweb);
            AddFitted("Decor", "Handprint", V(0.17f, 0.2f, 0.01f), 40, Handprint);
            Add("Decor", "Dust sheet", V(1, 0.7f, 1), 60, DustSheet);
            AddFitted("Decor", "Spoked wheel", V(0.6f, 0.05f, 0.6f), 40, SpokedWheel);

            // ---- Goods: many small things in one shape, for filling shelves ----
            AddRow("Row of boxes", V(1.2f, 0.3f, 0.3f), 1, RowOfBoxes);
            AddRow("Row of bottles", V(1, 0.3f, 0.125f), 40, () => RowOf(new[] { P(0, -0.15f), P(0.056f, -0.15f), P(0.056f, 0.03f), P(0.05f, 0.06f), P(0.022f, 0.09f), P(0.022f, 0.15f), P(0, 0.15f) }, 0));
            AddRow("Row of cans", V(1, 0.26f, 0.125f), 40, () => RowOf(new[] { P(0, -0.13f), P(0.055f, -0.13f), P(0.055f, -0.005f), P(0, -0.005f) }, 0.135f));
            AddRow("Row of books", V(1, 0.3f, 0.22f), 1, RowOfBooks);
            AddRow("Pile of balls", V(0.7f, 0.24f, 0.5f), 60, PileOfBalls);
        }

        // ---- Builders ----

        /// <summary>A shape made at its real size, so round things in it stay round and smooth, then squeezed into the usual box.</summary>
        static void AddRow(string name, Vector3 size, float smoothing, Func<MeshData> build) => Add("Goods", name, size, 0, () =>
        {
            var m = build().Smooth(smoothing);
            for (int i = 0; i < m.v.Count; i++)
            {
                m.v[i] = V(m.v[i].x / size.x, m.v[i].y / size.y, m.v[i].z / size.z);
                m.n[i] = Vector3.Scale(m.n[i], size).normalized;
            }
            return m;
        });

        /// <summary>The same for a shape that isn't centred: its own outside measure becomes the usual box.</summary>
        static void AddFitted(string category, string name, Vector3 size, float smoothing, Func<MeshData> build) => Add(category, name, size, 0, () =>
        {
            var m = build().Smooth(smoothing); Vector3 lo = m.v[0], hi = lo;
            foreach (var p in m.v) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
            Vector3 mid = (lo + hi) / 2, full = hi - lo;
            for (int i = 0; i < m.v.Count; i++)
            {
                var p = m.v[i] - mid; m.v[i] = V(p.x / full.x, p.y / full.y, p.z / full.z);
                m.n[i] = Vector3.Scale(m.n[i], full).normalized;
            }
            return m;
        });

        /// <summary>A round bar from one point to another that may get thinner, closed at both ends.</summary>
        static MeshData Limb(MeshData m, Vector3 a, Vector3 b, float ra, float rb, int sides)
        {
            var along = (b - a).normalized; var side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var other = Vector3.Cross(side, along);
            var from = new Vector3[sides]; var to = new Vector3[sides]; var bar = new MeshData();
            for (int s = 0; s < sides; s++) { float t = 2 * Mathf.PI * s / sides; var way = side * Mathf.Cos(t) + other * Mathf.Sin(t); from[s] = a + way * ra; to[s] = b + way * rb; }
            for (int s = 0; s < sides; s++) { int n = (s + 1) % sides; bar.Quad(from[s], to[s], to[n], from[n]); bar.Tri(a, from[s], from[n]); bar.Tri(b, to[n], to[s]); }
            return m.Append(bar.Outward(), Vector3.zero);
        }

        static MeshData BareTree()
        {
            var m = new MeshData(); var r = new System.Random(12); float F(float k) => ((float)r.NextDouble() * 2 - 1) * k;
            for (int i = 0; i < 5; i++) { float a = i * 72 * MathX.Deg; Limb(m, V(Mathf.Sin(a) * 0.08f, 0.3f, Mathf.Cos(a) * 0.08f), V(Mathf.Sin(a) * 0.62f, 0.02f, Mathf.Cos(a) * 0.62f), 0.13f, 0.02f, 6); }
            // Every bough bends a little, then splits in two or three thinner ones.
            void Grow(Vector3 at, Vector3 way, float thick, float length, int left)
            {
                for (int i = 0; i < 2; i++) { var to = at + way * length * 0.5f; Limb(m, at, to, thick, thick * 0.76f, left > 2 ? 9 : 6); at = to; thick *= 0.8f; way = (way + V(F(0.35f), 0.06f, F(0.35f))).normalized; }
                if (left == 0) return;
                int n = left == 4 ? 3 : 2; float turn = F(3);
                for (int i = 0; i < n; i++) { float a = turn + i * 2 * Mathf.PI / n + F(0.5f); Grow(at - way * thick * 0.5f, (way + V(Mathf.Sin(a), 0.12f, Mathf.Cos(a)) * 0.8f).normalized, thick * 0.72f, length * (0.74f + F(0.12f)), left - 1); }
            }
            Grow(V(0, 0, 0), V(0.05f, 1, 0.02f).normalized, 0.27f, 1.9f, 4);
            return m;
        }

        static MeshData RingOfPines()
        {
            // A whole wood in one shape, with a clearing in the middle.
            var m = new MeshData(); var r = new System.Random(8); float F() => (float)r.NextDouble();
            for (int i = 0; i < 130; i++)
            {
                float a = i * 137.508f * MathX.Deg, far = 27 + 22 * Mathf.Sqrt(F()), k = 0.8f + 0.6f * F(); var at = V(Mathf.Sin(a) * far, 0, Mathf.Cos(a) * far);
                foreach (var (y, wide, tall) in new[] { (0.9f, 2.3f, 4.2f), (3.2f, 1.8f, 3.8f), (5.4f, 1.2f, 3.6f) }) m.Append(Lathe(new[] { P(0, 0), P(wide * k, 0), P(0, tall * k) }, 9, 40 * F()), at + V(0, y * k, 0));
                Limb(m, at, at + V(0, 1.4f * k, 0), 0.24f * k, 0.2f * k, 6);
            }
            return m;
        }

        static MeshData Cobweb()
        {
            // It hangs in a corner: the threads all start at the top left, and the ones across sag.
            var m = new MeshData(); var from = V(0, 0, 0); var ends = new Vector3[6];
            for (int i = 0; i < 6; i++) { float a = i * 18 * MathX.Deg, far = i % 5 == 0 ? 1 : 0.74f + 0.09f * (i % 3); ends[i] = V(Mathf.Sin(a) * far, -Mathf.Cos(a) * far, 0); Limb(m, from, ends[i], 0.004f, 0.003f, 4); }
            foreach (float k in new[] { 0.22f, 0.38f, 0.54f, 0.7f, 0.86f }) for (int i = 0; i < 5; i++) { Vector3 p = ends[i] * k, q = ends[i + 1] * k, mid = (p + q) * 0.46f; Limb(m, p, mid, 0.0025f, 0.0025f, 4); Limb(m, mid, q, 0.0025f, 0.0025f, 4); }
            return m;
        }

        static MeshData Handprint()
        {
            MeshData Pad(float x, float y, float w, float h, float turn)
            {
                float a = turn * MathX.Deg, c = Mathf.Cos(a), s = Mathf.Sin(a);
                return Extrude(p => V(p.x, p.y, p.z * 0.01f), Array.ConvertAll(RoundedOutline(-w / 2, -h / 2, w / 2, h / 2, w * 0.48f, w * 0.48f), p => P(x + p.x * c - p.y * s, y + p.x * s + p.y * c)));
            }
            var m = Pad(0, 0, 0.082f, 0.084f, 0);
            foreach (var (x, y, h, turn) in new[] { (-0.035f, 0.083f, 0.062f, 12f), (-0.012f, 0.096f, 0.076f, 4f), (0.012f, 0.094f, 0.072f, -4f), (0.035f, 0.078f, 0.054f, -13f), (0.062f, 0.012f, 0.062f, -50f) }) m.Append(Pad(x, y, 0.019f, h, turn), Vector3.zero);
            return m;
        }

        /// <summary>A cloth thrown over something: a soft block whose hem falls in folds.</summary>
        static MeshData DustSheet()
        {
            const int round = 72; var m = new MeshData();
            var rings = new (float y, float far, float fold)[] { (H, 0.5f, 0), (0.49f, 0.8f, 0), (0.44f, 0.9f, 0), (0.34f, 0.93f, 0.01f), (0.1f, 0.94f, 0.03f), (-0.2f, 0.96f, 0.06f), (-H, 1, 0.1f) };
            Vector3 At(int i, int s)
            {
                float a = 2 * Mathf.PI * (s % round) / round, x = Mathf.Sin(a), z = Mathf.Cos(a), square = Mathf.Pow(Mathf.Pow(Mathf.Abs(x), 7) + Mathf.Pow(Mathf.Abs(z), 7), -1 / 7f);
                float r = H * rings[i].far * square * (1 - rings[i].fold * (0.5f + 0.5f * Mathf.Cos(a * 14 + Mathf.Sin(a * 3))));
                return V(x * r, rings[i].y, z * r);
            }
            for (int s = 0; s < round; s++)
            {
                m.Tri(V(0, H, 0), At(0, s), At(0, s + 1)); m.Tri(V(0, -H, 0), At(rings.Length - 1, s + 1), At(rings.Length - 1, s));
                for (int i = 0; i + 1 < rings.Length; i++) m.Quad(At(i, s), At(i + 1, s), At(i + 1, s + 1), At(i, s + 1));
            }
            return m.Outward();
        }

        static MeshData SpokedWheel()
        {
            var m = Torus(0.47f, 0.03f, 40, 8); for (int i = 0; i < m.v.Count; i++) m.v[i] = V(m.v[i].x, m.v[i].y * 0.06f, m.v[i].z);
            for (int i = 0; i < 12; i++) { float a = i * 30 * MathX.Deg; Limb(m, V(0, i % 2 == 0 ? 0.02f : -0.02f, 0), V(Mathf.Sin(a) * 0.46f, 0, Mathf.Cos(a) * 0.46f), 0.007f, 0.007f, 5); }
            return Limb(m, V(0, -0.04f, 0), V(0, 0.04f, 0), 0.05f, 0.05f, 16);
        }

        static MeshData Bookcase()
        {
            var m = Boxes(-H, -H, -0.46f, H, 0.46f, -H, H, H).Box(V(-0.46f, -H, -H), V(0.46f, H, -0.4f));
            for (int i = 0; i < 5; i++) { float y = -0.48f + i * 0.24f; m.Box(V(-0.46f, y - 0.01f, -0.4f), V(0.46f, y + 0.01f, 0.46f)); }
            return m;
        }

        static MeshData RowOfBoxes()
        {
            var m = new MeshData(); float[] tall = { 1, 1, 0.84f, 0.84f, 1, 0.92f, 0.92f, 1 };
            for (int i = 0; i < 8; i++) m.Box(V(-0.597f + i * 0.15f, -0.15f, -0.15f), V(-0.453f + i * 0.15f, -0.15f + 0.3f * tall[i], 0.15f - 0.02f * (i % 3 == 1 ? 1 : 0)));
            return m;
        }

        static MeshData RowOf(Vector2[] profile, float second)
        {
            var m = new MeshData(); var one = Lathe(profile, 10);
            for (int i = 0; i < 8; i++) { m.Append(one, V(-0.4375f + i * 0.125f, 0, 0)); if (second > 0) m.Append(one, V(-0.4375f + i * 0.125f, second, 0)); }
            return m;
        }

        static MeshData RowOfBooks()
        {
            var m = new MeshData(); var r = new System.Random(5);
            for (float x = -0.5f; x < 0.47f;)
            {
                float w = Mathf.Min(0.035f + 0.045f * (float)r.NextDouble(), 0.5f - x), h = 0.2f + 0.1f * (float)r.NextDouble();
                m.Box(V(x, -0.15f, -0.11f), V(x + w * 0.94f, -0.15f + h, 0.11f - 0.03f * (float)r.NextDouble()));
                x += w;
            }
            return m;
        }

        static MeshData PileOfBalls()
        {
            var m = new MeshData(); var ball = LowPolyBall();
            for (int i = 0; i < ball.v.Count; i++) ball.v[i] *= 0.14f;
            for (int x = 0; x < 5; x++) for (int z = 0; z < 3; z++) m.Append(ball, V(-0.28f + x * 0.14f, -0.05f, -0.18f + z * 0.18f));
            for (int x = 0; x < 4; x++) for (int z = 0; z < 2; z++) m.Append(ball, V(-0.21f + x * 0.14f, 0.05f, -0.09f + z * 0.18f));
            return m;
        }

        /// <summary>Spins a (radius, height) profile around Y.</summary>
        static MeshData Lathe(Vector2[] profile, int segments, float startAngle = 0)
        {
            var m = new MeshData();
            for (int s = 0; s < segments; s++)
            {
                float a = (startAngle + 360f * s / segments) * MathX.Deg, b = (startAngle + 360f * (s + 1) / segments) * MathX.Deg;
                Vector3 At(Vector2 p, float ang) => new Vector3(Mathf.Sin(ang) * p.x, p.y, Mathf.Cos(ang) * p.x);
                for (int i = 0; i + 1 < profile.Length; i++)
                {
                    Vector2 p = profile[i], q = profile[i + 1];
                    if (p.x > 1e-6f) m.Tri(At(p, a), At(q, b), At(p, b));
                    if (q.x > 1e-6f) m.Tri(At(p, a), At(q, a), At(q, b));
                }
            }
            return m.Outward();
        }

        static MeshData LatheRing(Vector2[] loop, int segments, float startAngle = 0)
        {
            var closed = new Vector2[loop.Length + 1];
            loop.CopyTo(closed, 0);
            closed[loop.Length] = loop[0];
            return Lathe(closed, segments, startAngle);
        }

        static MeshData Torus(float radius, float tube, int segments, int sides)
        {
            var p = new Vector2[sides + 1];
            for (int i = 0; i <= sides; i++)
            {
                float a = 360f * (i % sides) / sides * MathX.Deg;
                p[i] = P(radius + Mathf.Cos(a) * tube, Mathf.Sin(a) * H);
            }
            return Lathe(p, segments);
        }

        /// <summary>A round bar that follows a flat path, given in degrees, then gets stretched to fill its box.</summary>
        static MeshData Pipe(Func<float, Vector3> path, float from, float to, int steps, float radius, Vector3 stretch)
        {
            const int sides = 14;
            var rings = new Vector3[steps + 1][];
            for (int i = 0; i <= steps; i++)
            {
                float a = MathX.Lerp(from, to, i / (float)steps) * MathX.Deg;
                Vector3 c = path(a), side = Vector3.Cross((path(a + 0.01f) - path(a - 0.01f)).normalized, Vector3.forward);
                rings[i] = new Vector3[sides];
                for (int s = 0; s < sides; s++) { float b = 2 * Mathf.PI * s / sides; rings[i][s] = Vector3.Scale(c + side * (Mathf.Cos(b) * radius) + Vector3.forward * (Mathf.Sin(b) * radius), stretch); }
            }
            var m = new MeshData();
            for (int i = 0; i < steps; i++) for (int s = 0; s < sides; s++) { int n = (s + 1) % sides; m.Quad(rings[i][s], rings[i + 1][s], rings[i + 1][n], rings[i][n]); }
            for (int s = 1; s + 1 < sides; s++) { m.Tri(rings[0][0], rings[0][s], rings[0][s + 1]); m.Tri(rings[steps][0], rings[steps][s + 1], rings[steps][s]); }
            return m.Outward();
        }

        // Orientation for extruded outlines: null = facing forward, Turn = outline seen from the side, Up = outline seen from above.
        static readonly Func<Vector3, Vector3> Turn = p => new Vector3(p.z, p.y, p.x);
        static readonly Func<Vector3, Vector3> Up = p => new Vector3(p.x, p.z, p.y);

        static MeshData Extrude(Func<Vector3, Vector3> orient, params Vector2[] outline)
        {
            var m = new MeshData();
            Vector3 F(Vector2 p, float z) { var q = new Vector3(p.x, p.y, z); return orient != null ? orient(q) : q; }
            var pts = new List<Vector2>(outline);
            if (Area(pts) < 0) pts.Reverse();
            foreach (var (a, b, c) in Triangulate(pts)) { m.Tri(F(a, -H), F(c, -H), F(b, -H)); m.Tri(F(a, H), F(b, H), F(c, H)); }
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % pts.Count];
                m.Quad(F(a, -H), F(b, -H), F(b, H), F(a, H));
            }
            return m.Outward();
        }

        static float Area(List<Vector2> p)
        {
            float s = 0;
            for (int i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; s += a.x * b.y - b.x * a.y; }
            return s / 2;
        }

        /// <summary>Ear clipping for a simple counter-clockwise outline.</summary>
        static List<(Vector2, Vector2, Vector2)> Triangulate(List<Vector2> outline)
        {
            var r = new List<(Vector2, Vector2, Vector2)>();
            var p = new List<Vector2>(outline);
            float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            int guard = 0;
            while (p.Count > 3 && guard++ < 5000)
            {
                bool cut = false;
                for (int i = 0; i < p.Count; i++)
                {
                    Vector2 a = p[(i + p.Count - 1) % p.Count], b = p[i], c = p[(i + 1) % p.Count];
                    if (Cross(a, b, c) <= 1e-9f) continue;
                    bool inside = false;
                    foreach (var q in p)
                        if (q != a && q != b && q != c && Cross(a, b, q) >= 0 && Cross(b, c, q) >= 0 && Cross(c, a, q) >= 0) { inside = true; break; }
                    if (inside) continue;
                    r.Add((a, b, c));
                    p.RemoveAt(i);
                    cut = true;
                    break;
                }
                if (!cut) p.RemoveAt(0);
            }
            if (p.Count == 3) r.Add((p[0], p[1], p[2]));
            return r;
        }

        /// <summary>Full-depth boxes given as x0,y0,x1,y1 groups.</summary>
        static MeshData Boxes(params float[] b)
        {
            var m = new MeshData();
            for (int i = 0; i < b.Length; i += 4) m.Box(V(b[i], b[i + 1], -H), V(b[i + 2], b[i + 3], H));
            return m;
        }

        /// <summary>A full slab with rectangular holes, given as x0,y0,x1,y1 groups. One sheet of matching squares, so no light leaks through seams.</summary>
        static MeshData Holes(params float[] h)
        {
            var xs = new SortedSet<float> { -H, H }; var ys = new SortedSet<float> { -H, H };
            for (int i = 0; i < h.Length; i += 2) { xs.Add(h[i]); ys.Add(h[i + 1]); }
            var x = new List<float>(xs); var y = new List<float>(ys);
            bool Solid(int i, int j)
            {
                if (i < 0 || j < 0 || i > x.Count - 2 || j > y.Count - 2) return false;
                float cx = (x[i] + x[i + 1]) / 2, cy = (y[j] + y[j + 1]) / 2;
                for (int k = 0; k < h.Length; k += 4) if (cx > h[k] && cy > h[k + 1] && cx < h[k + 2] && cy < h[k + 3]) return false;
                return true;
            }
            var m = new MeshData();
            for (int i = 0; i < x.Count - 1; i++)
                for (int j = 0; j < y.Count - 1; j++)
                {
                    if (!Solid(i, j)) continue;
                    float a = x[i], b = x[i + 1], c = y[j], d = y[j + 1];
                    m.Quad(V(a, c, -H), V(a, d, -H), V(b, d, -H), V(b, c, -H)); m.Quad(V(b, c, H), V(b, d, H), V(a, d, H), V(a, c, H));
                    if (!Solid(i - 1, j)) m.Quad(V(a, c, H), V(a, d, H), V(a, d, -H), V(a, c, -H));
                    if (!Solid(i + 1, j)) m.Quad(V(b, c, -H), V(b, d, -H), V(b, d, H), V(b, c, H));
                    if (!Solid(i, j - 1)) m.Quad(V(a, c, H), V(a, c, -H), V(b, c, -H), V(b, c, H));
                    if (!Solid(i, j + 1)) m.Quad(V(a, d, -H), V(a, d, H), V(b, d, H), V(b, d, -H));
                }
            return m.Outward();
        }

        // ---- Outlines ----

        static Vector2[] Arc(float cx, float cy, float r, float from, float to, int steps) => ArcXY(cx, cy, r, r, from, to, steps);

        static Vector2[] ArcXY(float cx, float cy, float rx, float ry, float from, float to, int steps)
        {
            var p = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float a = MathX.Lerp(from, to, i / (float)steps) * MathX.Deg;
                float x = cx + Mathf.Cos(a) * rx, y = cy + Mathf.Sin(a) * ry;
                p[i] = P(Mathf.Abs(x) < 1e-5f ? 0 : x, y);
            }
            return p;
        }

        static Vector2[] Join(params Vector2[][] parts)
        {
            var l = new List<Vector2>();
            foreach (var a in parts) foreach (var p in a) if (l.Count == 0 || (l[l.Count - 1] - p).sqrMagnitude > 1e-9f) l.Add(p);
            return l.ToArray();
        }

        /// <summary>A smooth line through the given points.</summary>
        static Vector2[] Curve(bool closed, params Vector2[] p)
        {
            const int steps = 4;
            var l = new List<Vector2>();
            Vector2 At(int i) => closed ? p[(i + p.Length) % p.Length] : p[Mathf.Clamp(i, 0, p.Length - 1)];
            int spans = closed ? p.Length : p.Length - 1;
            for (int i = 0; i < spans; i++)
                for (int k = 0; k < steps; k++)
                {
                    float t = k / (float)steps;
                    Vector2 a = At(i - 1), b = At(i), c = At(i + 1), d = At(i + 2);
                    l.Add((b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * (t * t) + (b * 3 - a - c * 3 + d) * (t * t * t)) * 0.5f);
                }
            if (!closed) l.Add(p[p.Length - 1]);
            return l.ToArray();
        }

        static Vector2[] RoundedOutline(float x0, float y0, float x1, float y1, float rx, float ry, float start = 180)
        {
            var parts = new Vector2[4][];
            for (int i = 0; i < 4; i++)
            {
                float a = start + i * 90, mid = (a + 45) * MathX.Deg;
                parts[i] = ArcXY(Mathf.Cos(mid) > 0 ? x1 - rx : x0 + rx, Mathf.Sin(mid) > 0 ? y1 - ry : y0 + ry, rx, ry, a, a + 90, 6);
            }
            return Join(parts);
        }

        static Vector2[] Ngon(int n)
        {
            var p = new Vector2[n];
            for (int i = 0; i < n; i++) { float a = (90 + 360f * i / n + (n % 2 == 0 ? 180f / n : 0)) * MathX.Deg; p[i] = P(Mathf.Cos(a) * H, Mathf.Sin(a) * H); }
            return p;
        }

        static Vector2[] StarPoints(int n, float outer, float inner)
        {
            var p = new Vector2[n * 2];
            for (int i = 0; i < n * 2; i++) { float a = (90 + 180f * i / n) * MathX.Deg, r = i % 2 == 0 ? outer : inner; p[i] = P(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
            return p;
        }

        static Vector2[] GearPoints(int teeth)
        {
            var l = new List<Vector2>();
            for (int i = 0; i < teeth; i++)
                foreach (var (o, r) in new[] { (0f, 0.38f), (0.25f, 0.38f), (0.35f, H), (0.75f, H), (0.85f, 0.38f) })
                { float a = 360f * (i + o) / teeth * MathX.Deg; l.Add(P(Mathf.Cos(a) * r, Mathf.Sin(a) * r)); }
            return l.ToArray();
        }

        static Vector2[] HeartPoints()
        {
            var p = new Vector2[40];
            for (int i = 0; i < p.Length; i++)
            {
                float t = 2 * Mathf.PI * i / p.Length, s = Mathf.Sin(t);
                float y = 13 * Mathf.Cos(t) - 5 * Mathf.Cos(2 * t) - 2 * Mathf.Cos(3 * t) - Mathf.Cos(4 * t);
                p[i] = P(s * s * s * 0.5f, (y + 2.5f) / 29f);
            }
            return p;
        }

        static Vector2[] CrescentPoints()
        {
            var l = new List<Vector2>(Arc(0, 0, H, 60, 300, 24));
            var inner = Arc(0.25f, 0, 0.433f, 270, 90, 20);
            for (int i = 1; i < inner.Length - 1; i++) l.Add(inner[i]);
            return l.ToArray();
        }

        static Vector2[] LeafPoints()
        {
            var l = new List<Vector2>();
            for (int i = 0; i <= 14; i++) { float t = i / 14f; l.Add(P(Mathf.Sin(t * Mathf.PI) * H * (1.2f - 0.5f * t), t - H)); }
            for (int i = 13; i > 0; i--) l.Add(P(-l[i].x, l[i].y));
            return l.ToArray();
        }

        static Vector2[] StairProfile(int steps)
        {
            var l = new List<Vector2> { P(H, -H), P(H, H) };
            for (int i = steps - 1; i >= 0; i--) { float x = -H + i / (float)steps; l.Add(P(x, -H + (i + 1f) / steps)); l.Add(P(x, -H + (float)i / steps)); }
            return l.ToArray();
        }

        static Vector2[] ArchWall()
        {
            var l = new List<Vector2> { P(-H, -H), P(-0.16f, -H) };
            l.AddRange(ArcXY(0, 0.05f, 0.16f, 0.2f, 180, 0, 14));
            l.AddRange(new[] { P(0.16f, -H), P(H, -H), P(H, H), P(-H, H) });
            return l.ToArray();
        }

        static Vector2[] PointedArchWall()
        {
            var l = new List<Vector2> { P(-H, -H), P(-0.16f, -H) };
            l.AddRange(ArcXY(0.16f, -0.02f, 0.32f, 0.4267f, 180, 120, 9));
            var right = ArcXY(-0.16f, -0.02f, 0.32f, 0.4267f, 60, 0, 9);
            for (int i = 1; i < right.Length; i++) l.Add(right[i]);
            l.AddRange(new[] { P(0.16f, -H), P(H, -H), P(H, H), P(-H, H) });
            return l.ToArray();
        }

        static Vector2[] BattlementPoints(int teeth)
        {
            var l = new List<Vector2> { P(-H, -H), P(H, -H), P(H, 0) };
            for (int i = teeth - 1; i >= 0; i--) { float a = -H + (i + 0.2f) / teeth, b = -H + (i + 0.8f) / teeth; l.Add(P(b, 0)); l.Add(P(b, H)); l.Add(P(a, H)); l.Add(P(a, 0)); }
            l.Add(P(-H, 0));
            return l.ToArray();
        }

        static Vector2[] FlowerPoints(int petals)
        {
            var p = new Vector2[petals * 12];
            for (int i = 0; i < p.Length; i++) { float a = 2 * Mathf.PI * i / p.Length, r = 0.2f + 0.3f * Mathf.Sqrt(Mathf.Abs(Mathf.Cos(a * petals / 2))); p[i] = P(Mathf.Sin(a) * r, Mathf.Cos(a) * r); }
            return p;
        }

        static Vector2[] WavePoints()
        {
            const int n = 24;
            var l = new List<Vector2>();
            for (int i = 0; i <= n; i++) l.Add(P(-H + i / (float)n, Mathf.Sin(i * 2.5f * Mathf.PI / n) * 0.42f - 0.08f));
            for (int i = n; i >= 0; i--) l.Add(P(l[i].x, l[i].y + 0.16f));
            return l.ToArray();
        }

        static Vector2[] ArchBand(float inner)
        {
            var l = new List<Vector2> { P(H, -H) };
            l.AddRange(ArcXY(0, 0, H, H, 0, 180, 20));
            l.Add(P(-H, -H)); l.Add(P(-H * inner, -H));
            l.AddRange(ArcXY(0, 0, H * inner, H * inner, 180, 0, 20));
            l.Add(P(H * inner, -H));
            return l.ToArray();
        }

        static Vector2[] CurvedBand(float inner)
        {
            var l = new List<Vector2>(ArcXY(-H, -H, 1, 1, 0, 90, 18));
            l.AddRange(ArcXY(-H, -H, inner, inner, 90, 0, 18));
            return l.ToArray();
        }

        // ---- Special shapes ----

        static MeshData CornerWedge()
        {
            var m = new MeshData();
            Vector3 a = V(-H, -H, -H), b = V(H, -H, -H), c = V(H, -H, H), d = V(-H, -H, H), top = V(H, H, H);
            m.Quad(a, b, c, d); m.Tri(b, top, c); m.Tri(c, top, d); m.Tri(a, top, b); m.Tri(d, top, a);
            return m.Outward();
        }

        static MeshData Frame() => Holes(-0.42f, -0.42f, 0.42f, 0.42f);

        static MeshData RoundWindowWall()
        {
            // Two halves, because an outline can't have a hole in it.
            var left = Join(new[] { P(-H, -H), P(0, -H) }, ArcXY(0, 0.05f, 0.17f, 0.2267f, 270, 90, 20), new[] { P(0, H), P(-H, H) });
            var right = Array.ConvertAll(left, p => P(-p.x, p.y));
            return Extrude(null, left).Append(Extrude(null, right), Vector3.zero);
        }

        /// <summary>Distances to the sides of a square, for a lathe that goes round in four steps.</summary>
        static Vector2[] Around(params Vector2[] p) { for (int i = 0; i < p.Length; i++) p[i].x *= 1.41421f; return p; }

        /// <summary>A deck with a low wall round it, and a coping on the wall.</summary>
        static MeshData FlatRoof() => Lathe(Around(P(0, -H), P(0.488f, -H), P(0.488f, 0.32f), P(H, 0.32f), P(H, H), P(0.462f, H), P(0.462f, 0.32f), P(0.472f, 0.32f), P(0.472f, -0.3f), P(0, -0.3f)), 4, 45);

        /// <summary>What goes round a plain block to make a building of it: corners, ledges, ribs up the front and back, and a roof with a low wall.</summary>
        static MeshData BuildingTrim()
        {
            var m = Lathe(Around(P(0, 0.44f), P(0.486f, 0.44f), P(0.486f, 0.472f), P(H, 0.472f), P(H, H), P(0.468f, H), P(0.468f, 0.458f), P(0, 0.458f)), 4, 45);
            for (int i = 0; i < 5; i++) { float y = -0.494f + i * 0.187f, t = i == 0 ? 0.006f : 0.0045f; m.Append(LatheRing(Around(P(0.462f, y - t), P(H, y - t), P(H, y + t), P(0.462f, y + t)), 4, 45), Vector3.zero); }
            foreach (var x in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 })
            {
                m.Box(V(x < 0 ? -0.4965f : 0.466f, -0.497f, z < 0 ? -0.4965f : 0.466f), V(x < 0 ? -0.466f : 0.4965f, 0.441f, z < 0 ? -0.466f : 0.4965f));
                m.Box(V(0.163f * x - 0.007f, -0.4975f, z < 0 ? -0.4955f : 0.467f), V(0.163f * x + 0.007f, 0.4415f, z < 0 ? -0.467f : 0.4955f));
            }
            return m;
        }

        /// <summary>The way out onto a roof, cooling units, ducts, vents and a water tank.</summary>
        static MeshData RooftopUnits()
        {
            var m = new MeshData().Box(V(-0.45f, -H, -0.34f), V(-0.2f, 0.22f, 0.08f)).Box(V(-0.47f, 0.22f, -0.37f), V(-0.18f, 0.29f, 0.11f)).Box(V(-0.199f, -0.49f, -0.24f), V(-0.192f, 0.1f, -0.08f));
            for (int i = 0; i < 3; i++)
            {
                float x = -0.06f + i * 0.17f; m.Box(V(x, -0.44f, -0.4f), V(x + 0.13f, -0.06f, -0.16f)).Box(V(x + 0.01f, -H, -0.38f), V(x + 0.12f, -0.44f, -0.18f));
                m.Append(Lathe(new[] { P(0, -0.02f), P(0.05f, -0.02f), P(0.05f, 0.02f), P(0, 0.02f) }, 12), V(x + 0.065f, -0.035f, -0.28f));
            }
            m.Box(V(-0.12f, -0.36f, 0.12f), V(0.12f, -0.2f, 0.2f)).Box(V(-0.115f, -H, 0.125f), V(-0.055f, -0.36f, 0.195f)).Box(V(0.055f, -H, 0.125f), V(0.115f, -0.36f, 0.195f));
            foreach (var (x, z) in new[] { (-0.4f, 0.32f), (-0.28f, 0.4f), (-0.14f, 0.36f) }) m.Append(Lathe(new[] { P(0, -0.12f), P(0.016f, -0.12f), P(0.016f, 0.08f), P(0.03f, 0.08f), P(0.03f, 0.12f), P(0, 0.12f) }, 10), V(x, -0.38f, z));
            foreach (var x in new[] { 0.24f, 0.4f }) foreach (var z in new[] { 0.2f, 0.4f }) m.Box(V(x - 0.008f, -H, z - 0.01f), V(x + 0.008f, -0.1f, z + 0.01f));
            m.Append(Lathe(new[] { P(0, -0.26f), P(0.13f, -0.26f), P(0.13f, 0.2f), P(0.137f, 0.2f), P(0.02f, 0.34f), P(0, 0.34f) }, 20), V(0.32f, 0.16f, 0.3f));
            return m;
        }

        /// <summary>Five bays between pillars, below a deep beam and above a plinth.</summary>
        static MeshData ShopFrontFrame()
        {
            var m = new MeshData().Box(V(-H, 0.33f, -H), V(H, H, H)).Box(V(-H, -H, -0.4f), V(H, -0.44f, 0.4f)).Box(V(-0.495f, 0.26f, -0.3f), V(0.495f, 0.33f, 0.3f));
            for (int i = 0; i < 6; i++) { float x = -0.488f + i * 0.1952f, w = i % 5 == 0 ? 0.0115f : 0.008f; m.Box(V(x - w, -0.44f, -0.44f), V(x + w, 0.26f, 0.44f)); }
            return m;
        }

        static MeshData Railing()
        {
            var m = Boxes(-H, 0.42f, H, H, -H, -H, -0.46f, 0.42f, 0.46f, -H, H, 0.42f);
            m.Box(V(-0.46f, -0.4f, -0.3f), V(0.46f, -0.34f, 0.3f));
            for (int i = 0; i < 9; i++) { float x = -0.46f + 0.92f * (i + 1) / 10f; m.Box(V(x - 0.01f, -0.34f, -0.2f), V(x + 0.01f, 0.42f, 0.2f)); }
            return m;
        }

        static MeshData GateBars()
        {
            var m = new MeshData();
            for (int i = 0; i < 7; i++) { float x = -0.47f + 0.94f * i / 6f; m.Box(V(x - 0.03f, -H, -H), V(x + 0.03f, H, H)); }
            for (int i = 0; i < 4; i++) { float y = -0.36f + 0.27f * i; m.Box(V(-H, y - 0.015f, -0.3f), V(H, y + 0.015f, 0.3f)); }
            return m;
        }

        static MeshData Ladder()
        {
            var m = Boxes(-H, -H, -0.38f, H, 0.38f, -H, H, H);
            for (int i = 0; i < 9; i++) { float y = -H + (i + 0.5f) / 9f; m.Box(V(-0.38f, y - 0.008f, -0.35f), V(0.38f, y + 0.008f, 0.35f)); }
            return m;
        }

        static MeshData FlutedPillar()
        {
            var o = new Vector2[96];
            for (int i = 0; i < o.Length; i++) { float a = 2 * Mathf.PI * i / o.Length, r = 0.4f - 0.045f * Mathf.Abs(Mathf.Sin(a * 6)); o[i] = P(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
            var m = Extrude(p => V(p.x, p.z * 0.88f, p.y), o);
            m.Append(Lathe(new[] { P(0, -0.47f), P(0.46f, -0.47f), P(0.46f, -0.44f), P(0, -0.44f) }, 24), Vector3.zero).Append(Lathe(new[] { P(0, 0.43f), P(0.41f, 0.43f), P(H, 0.47f), P(0, 0.47f) }, 24), Vector3.zero);
            return m.Box(V(-H, -H, -H), V(H, -0.47f, H)).Box(V(-H, 0.47f, -H), V(H, H, H));
        }

        static MeshData LowPolyBall()
        {
            const float g = 1.618034f;
            var p = new List<Vector3>();
            foreach (var a in new[] { -1f, 1f }) foreach (var b in new[] { -g, g }) { p.Add(V(0, a, b)); p.Add(V(a, b, 0)); p.Add(V(b, 0, a)); }
            bool Near(int i, int j) => (p[i] - p[j]).sqrMagnitude < 4.1f;
            Vector3 On(Vector3 q) => q.normalized * H;
            var m = new MeshData();
            for (int i = 0; i < 12; i++) for (int j = i + 1; j < 12; j++) for (int k = j + 1; k < 12; k++)
            {
                if (!Near(i, j) || !Near(j, k) || !Near(i, k)) continue;
                Vector3 a = p[i], b = p[j], c = p[k];
                if (Vector3.Dot(a, Vector3.Cross(b, c)) < 0) (b, c) = (c, b);
                Vector3 ab = a + b, bc = b + c, ca = c + a;
                m.Tri(On(a), On(ab), On(ca)); m.Tri(On(b), On(bc), On(ab)); m.Tri(On(c), On(ca), On(bc)); m.Tri(On(ab), On(bc), On(ca));
            }
            return m.Outward();
        }

        static MeshData Cloud()
        {
            var m = new MeshData();
            foreach (var (c, r) in new[] { (V(-0.02f, 0.06f, 0), V(0.25f, 0.44f, 0.42f)), (V(-0.27f, -0.12f, 0.06f), V(0.23f, 0.34f, 0.38f)), (V(0.26f, -0.08f, -0.04f), V(0.24f, 0.38f, 0.4f)), (V(0.06f, -0.14f, 0.2f), V(0.24f, 0.32f, 0.3f)), (V(-0.05f, -0.16f, -0.22f), V(0.26f, 0.32f, 0.28f)) })
                m.Append(CubeSphere(8, p => { p = c + Vector3.Scale(p.normalized, r); p.y = Mathf.Max(p.y, -0.4f) - 0.005f; return p; }), Vector3.zero);
            for (int i = 0; i < m.v.Count; i++) m.v[i] = V(m.v[i].x, (m.v[i].y + 0.405f) / 0.9f - H, m.v[i].z);
            return m;
        }

        /// <summary>An open rowing boat, pointed at both ends, bow towards +Z.</summary>
        static MeshData BoatHull()
        {
            const int along = 20, across = 12;
            Vector3 At(int i, int j, float skin)
            {
                float t = -1 + 2f * i / along, a = Mathf.PI * j / across;
                float w = Mathf.Max(0.02f, 1 - t * t * Mathf.Abs(t)), rim = 0.2f + 0.3f * t * t;
                float half = Mathf.Max(0.006f, H * w - skin), low = -H + 0.35f * t * t * t * t + skin * 1.6f;
                return V(Mathf.Cos(a) * half, rim - Mathf.Pow(Mathf.Max(0, Mathf.Sin(a)), 0.7f) * (rim - low), t * (H - skin * 0.5f));
            }
            var m = new MeshData();
            for (int i = 0; i < along; i++)
            {
                for (int j = 0; j < across; j++)
                {
                    m.Quad(At(i, j, 0), At(i + 1, j, 0), At(i + 1, j + 1, 0), At(i, j + 1, 0));
                    m.Quad(At(i, j + 1, 0.045f), At(i + 1, j + 1, 0.045f), At(i + 1, j, 0.045f), At(i, j, 0.045f));
                }
                m.Quad(At(i, 0, 0.045f), At(i + 1, 0, 0.045f), At(i + 1, 0, 0), At(i, 0, 0));
                m.Quad(At(i, across, 0), At(i + 1, across, 0), At(i + 1, across, 0.045f), At(i, across, 0.045f));
            }
            for (int j = 0; j < across; j++)
            {
                m.Quad(At(0, j + 1, 0), At(0, j + 1, 0.045f), At(0, j, 0.045f), At(0, j, 0));
                m.Quad(At(along, j, 0), At(along, j, 0.045f), At(along, j + 1, 0.045f), At(along, j + 1, 0));
            }
            return m.Outward();
        }

        static MeshData FencePanel()
        {
            var m = new MeshData();
            for (int i = 0; i < 7; i++) { float x = -0.46f + i * 0.1533f; m.Box(V(x - 0.035f, -H, -0.25f), V(x + 0.035f, H, 0.25f)); }
            m.Box(V(-H, -0.25f, 0.1f), V(H, -0.13f, H)); m.Box(V(-H, 0.2f, 0.1f), V(H, 0.32f, H));
            return m;
        }

        static MeshData SpiralStairs()
        {
            var m = new MeshData();
            const int n = 16;
            for (int i = 0; i < n; i++)
            {
                float a = 330f * i / n * MathX.Deg, b = 330f * (i + 1.15f) / n * MathX.Deg, y0 = -H + (float)i / n, y1 = y0 + 1f / n;
                y0 = Mathf.Max(-H, y0 - 0.02f);
                Vector3 At(float ang, float r, float y) => V(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r);
                var s = new MeshData();
                Vector3 p0 = At(a, 0.04f, y0), p1 = At(a, H, y0), p2 = At(b, H, y0), p3 = At(b, 0.04f, y0);
                Vector3 q0 = At(a, 0.04f, y1), q1 = At(a, H, y1), q2 = At(b, H, y1), q3 = At(b, 0.04f, y1);
                s.Quad(p0, p1, p2, p3); s.Quad(q3, q2, q1, q0); s.Quad(p0, q0, q1, p1); s.Quad(p1, q1, q2, p2); s.Quad(p2, q2, q3, p3); s.Quad(p3, q3, q0, p0);
                m.Append(s.Outward(), Vector3.zero);
            }
            return m.Append(Lathe(new[] { P(0, -H), P(0.05f, -H), P(0.05f, H), P(0, H) }, 10), Vector3.zero);
        }

        static MeshData CubeSphere(int n, Func<Vector3, Vector3> f)
        {
            var m = new MeshData();
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var d in dirs)
            {
                var u = new Vector3(d.y, d.z, d.x); var w = Vector3.Cross(d, u);
                Vector3 At(int i, int j) => f(d + u * (2f * i / n - 1) + w * (2f * j / n - 1));
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m.Quad(At(i, j), At(i + 1, j), At(i + 1, j + 1), At(i, j + 1));
            }
            return m.Outward();
        }

        static MeshData RoundedCube() => CubeSphere(8, p =>
        {
            const float r = 0.12f, k = H - r;
            p *= H;
            var c = V(Mathf.Clamp(p.x, -k, k), Mathf.Clamp(p.y, -k, k), Mathf.Clamp(p.z, -k, k));
            return c + (p - c).normalized * ((p - c).sqrMagnitude > 1e-10f ? r : 0);
        });

        static MeshData Rock() => CubeSphere(5, p =>
        {
            p = p.normalized;
            float r = 0.36f + 0.16f * MathX.Noise(p.x * 1.8f + 7.3f, p.y * 1.8f + 2.1f, p.z * 1.8f + 4.7f);
            return V(p.x * r, Mathf.Max(p.y * r, -0.34f) + 0.02f, p.z * r) * 1.02f;
        });

        static MeshData Spring()
        {
            var m = new MeshData();
            const int turns = 5, seg = 20, sides = 6;
            const float R = 0.42f, r = 0.07f;
            Vector3 At(int i, int s)
            {
                float a = 2 * Mathf.PI * i / seg, b = 2 * Mathf.PI * s / sides, h = -H + r + (1 - 2 * r) * i / (turns * seg);
                float rr = R + Mathf.Cos(b) * r;
                return V(Mathf.Cos(a) * rr, h + Mathf.Sin(b) * r, Mathf.Sin(a) * rr);
            }
            int total = turns * seg;
            for (int i = 0; i < total; i++) for (int s = 0; s < sides; s++) m.Quad(At(i, s), At(i + 1, s), At(i + 1, s + 1), At(i, s + 1));
            for (int s = 1; s + 1 < sides; s++) { m.Tri(At(0, 0), At(0, s), At(0, s + 1)); m.Tri(At(total, 0), At(total, s + 1), At(total, s)); }
            return m.Outward();
        }
    }
}
