using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    // Models of the weapons in <see cref="Weapons"/>. They point along +X with +Y up and the hand at x = 0.
    // An author's own weapon follows the same rule.
    public static partial class SetPieces
    {
        const string Gunmetal = "#464C54", Soot = "#1F2226", Olive = "#66704A", Walnut = "#7A4E2D";

        sealed partial class B
        {
            /// <summary>A round part that runs along X.</summary>
            public SceneObject Bar(float from, float to, float y, float thick, string color, string shape = "Cylinder", string pattern = "Plain", float z = 0) =>
                S(shape, V((from + to) / 2, y, z), V(thick, to - from, thick), color, pattern, V(0, 0, -90));
            public SceneObject Block(float x, float y, float w, float h, float deep, string color, float tilt = 0, string shape = "Rounded cube", string pattern = "Plain") =>
                S(shape, V(x, y, 0), V(w, h, deep), color, pattern, V(0, 0, tilt));
            public void Handle(string color, float tilt = -14, float h = 0.12f) => Block(-0.012f, 0.06f, 0.046f, h, 0.032f, color, tilt);
            public void Guard(float x, float y) => S("Ring", V(x, y, 0), V(0.058f, 0.009f, 0.05f), Soot, "Plain", V(90, 0, 0)).Shiny(0.6f, 0.6f);
        }

        static void AddWeapons()
        {
            Piece(Weapons.Category, "Pistol", b =>
            {
                b.Handle(Soot); b.Guard(0.045f, 0.092f);
                b.Block(0.062f, 0.112f, 0.17f, 0.022f, 0.026f, Soot); b.Block(0.066f, 0.138f, 0.205f, 0.036f, 0.03f, Gunmetal).Shiny(0.75f, 0.7f);
                b.Bar(0.16f, 0.174f, 0.138f, 0.017f, Soot); foreach (var x in new[] { -0.028f, 0.158f }) b.Block(x, 0.159f, 0.01f, 0.01f, 0.008f, Soot, 0, "Cube");
            });
            Piece(Weapons.Category, "Revolver", b =>
            {
                b.Handle(Walnut, -20, 0.13f); b.Guard(0.045f, 0.096f);
                b.Block(0.04f, 0.137f, 0.12f, 0.056f, 0.024f, Steel, 0, "Cube").Shiny(0.85f, 0.85f); b.Bar(0.016f, 0.07f, 0.138f, 0.054f, Steel, "Rounded cylinder").Shiny(0.9f, 0.85f);
                b.Bar(0.08f, 0.23f, 0.15f, 0.024f, Steel).Shiny(0.9f, 0.85f); b.Block(0.15f, 0.132f, 0.12f, 0.014f, 0.014f, Steel, 0, "Cube").Shiny(0.85f, 0.85f);
                b.Block(-0.03f, 0.166f, 0.014f, 0.034f, 0.01f, Soot, 30, "Cube"); b.Block(0.22f, 0.168f, 0.016f, 0.014f, 0.006f, Soot, 0, "Cube");
            });
            Piece(Weapons.Category, "Submachine gun", b =>
            {
                b.Handle(Soot); b.Guard(0.045f, 0.096f); b.Block(0.065f, 0.145f, 0.31f, 0.062f, 0.044f, Gunmetal).Shiny(0.6f, 0.5f);
                b.Block(0.11f, 0.05f, 0.032f, 0.17f, 0.026f, Soot, 6); b.Block(0.21f, 0.082f, 0.034f, 0.085f, 0.034f, Soot);
                b.Bar(0.2f, 0.34f, 0.155f, 0.026f, Soot).Shiny(0.7f, 0.7f); b.Bar(0.3f, 0.35f, 0.155f, 0.036f, Soot);
                foreach (var y in new[] { 0.135f, 0.16f }) b.Bar(-0.27f, -0.08f, y, 0.012f, Soot); b.Block(-0.275f, 0.13f, 0.016f, 0.1f, 0.034f, Soot); b.Block(0.06f, 0.184f, 0.09f, 0.014f, 0.016f, Soot, 0, "Cube");
            });
            Piece(Weapons.Category, "Rifle", b =>
            {
                b.Handle(Soot); b.Guard(0.045f, 0.1f); b.Block(0.055f, 0.155f, 0.27f, 0.07f, 0.042f, Gunmetal).Shiny(0.6f, 0.5f);
                b.Block(0.105f, 0.055f, 0.062f, 0.17f, 0.026f, Soot, 10); b.Block(0.315f, 0.166f, 0.27f, 0.054f, 0.048f, Soot); b.Bar(0.43f, 0.62f, 0.17f, 0.02f, Gunmetal).Shiny(0.7f, 0.7f); b.Bar(0.58f, 0.635f, 0.17f, 0.03f, Soot);
                b.Bar(-0.16f, -0.07f, 0.158f, 0.034f, Soot); b.Block(-0.235f, 0.135f, 0.17f, 0.1f, 0.036f, Soot, 5);
                b.Block(0.05f, 0.203f, 0.05f, 0.024f, 0.022f, Soot, 0, "Cube"); b.Bar(0.0f, 0.11f, 0.226f, 0.038f, Gunmetal).Shiny(0.7f, 0.5f); b.Bar(0.108f, 0.113f, 0.226f, 0.03f, "#7FC8E8").Shiny(0.95f).Glow(0.4f); b.Block(0.43f, 0.205f, 0.01f, 0.04f, 0.01f, Soot, 0, "Cube");
            });
            Piece(Weapons.Category, "Shotgun", b =>
            {
                b.Block(-0.03f, 0.09f, 0.05f, 0.12f, 0.034f, Walnut, -38, "Rounded cube", "Wood"); b.Block(-0.23f, 0.088f, 0.32f, 0.1f, 0.038f, Walnut, 9, "Rounded cube", "Wood"); b.Block(-0.392f, 0.062f, 0.016f, 0.1f, 0.04f, Soot, 9);
                b.Guard(0.05f, 0.1f); b.Block(0.075f, 0.142f, 0.23f, 0.068f, 0.042f, Gunmetal).Shiny(0.7f, 0.6f);
                b.Bar(0.17f, 0.72f, 0.158f, 0.027f, Gunmetal).Shiny(0.8f, 0.75f); b.Bar(0.17f, 0.62f, 0.126f, 0.026f, Soot).Shiny(0.7f, 0.6f); b.Bar(0.28f, 0.45f, 0.125f, 0.05f, Walnut, "Rounded cylinder", "Wood"); b.S("Sphere", V(0.705f, 0.175f, 0), V(0.01f, 0.01f, 0.01f), Gold).Shiny(0.9f, 0.9f);
            });
            Piece(Weapons.Category, "Sniper rifle", b =>
            {
                b.Handle(Olive); b.Guard(0.045f, 0.1f); b.Block(0.1f, 0.142f, 0.5f, 0.058f, 0.044f, Olive); b.Block(-0.27f, 0.13f, 0.28f, 0.1f, 0.04f, Olive, 4); b.Block(-0.23f, 0.19f, 0.13f, 0.024f, 0.034f, Soot); b.Block(-0.416f, 0.12f, 0.016f, 0.105f, 0.042f, Soot, 4);
                b.Block(0.1f, 0.095f, 0.07f, 0.05f, 0.028f, Soot, 0, "Cube"); b.Bar(0.02f, 0.82f, 0.165f, 0.022f, Gunmetal).Shiny(0.75f, 0.7f); b.Bar(0.8f, 0.87f, 0.165f, 0.034f, Soot, "Rounded cylinder");
                foreach (var x in new[] { 0.02f, 0.14f }) b.Block(x, 0.198f, 0.02f, 0.045f, 0.022f, Soot, 0, "Cube"); b.Bar(-0.06f, 0.22f, 0.23f, 0.032f, Soot).Shiny(0.7f, 0.4f); b.Bar(0.2f, 0.27f, 0.23f, 0.05f, Soot).Shiny(0.7f, 0.4f); b.Bar(-0.1f, -0.05f, 0.23f, 0.042f, Soot).Shiny(0.7f, 0.4f); b.Bar(0.268f, 0.273f, 0.23f, 0.04f, "#8A7BE8").Shiny(0.95f).Glow(0.3f);
                foreach (var s in Both) b.Rod("Cylinder", V(0.33f, 0.125f, 0.012f * s), V(0.52f, 0.105f, 0.03f * s), 0.012f, Soot);
            });
            Piece(Weapons.Category, "Ray gun", b =>
            {
                b.Handle("#C4473A", -18); b.Guard(0.05f, 0.1f); b.S("Egg", V(0.055f, 0.16f, 0), V(0.1f, 0.23f, 0.09f), "#D9DEE4", "Plain", V(0, 0, -90)).Shiny(0.9f, 0.8f);
                b.Bar(0.14f, 0.25f, 0.16f, 0.022f, Steel).Shiny(0.9f, 0.8f); foreach (var (x, r) in new[] { (0.155f, 0.075f), (0.182f, 0.062f), (0.206f, 0.05f) }) b.S("Ring", V(x, 0.16f, 0), V(r, 0.012f, r), "#C4473A", "Plain", V(0, 0, 90)).Shiny(0.8f, 0.4f);
                b.S("Sphere", V(0.262f, 0.16f, 0), V(0.034f, 0.034f, 0.034f), "#5CFFB0").Glow(2.4f); b.S("Dome", V(0.03f, 0.21f, 0), V(0.06f, 0.05f, 0.05f), "#5CFFB0").Glow(1.2f); b.Block(-0.06f, 0.19f, 0.06f, 0.06f, 0.01f, "#C4473A", 24, "Triangle");
            });
            Piece(Weapons.Category, "Bow", b =>
            {
                b.S("Rounded cylinder", V(0, 0.6f, 0), V(0.036f, 0.2f, 0.036f), Soot, "Leather");
                foreach (var s in Both)
                {
                    b.Rod("Cylinder", V(0, 0.6f + 0.08f * s, 0), V(0.025f, 0.6f + 0.26f * s, 0), 0.03f, "#A9753F", "Wood"); b.Rod("Cylinder", V(0.025f, 0.6f + 0.25f * s, 0), V(-0.02f, 0.6f + 0.46f * s, 0), 0.025f, "#A9753F", "Wood"); b.Rod("Cylinder", V(-0.02f, 0.6f + 0.455f * s, 0), V(-0.13f, 0.6f + 0.59f * s, 0), 0.019f, "#A9753F", "Wood");
                    b.Rod("Cylinder", V(-0.125f, 0.6f + 0.58f * s, 0), V(-0.15f, 0.6f, 0), 0.004f, "#EDE6D2");
                }
                b.Bar(-0.15f, 0.5f, 0.6f, 0.009f, "#D9B98A", "Cylinder", "Wood"); b.S("Cone", V(0.52f, 0.6f, 0), V(0.022f, 0.05f, 0.022f), Steel, "Plain", V(0, 0, -90)).Shiny(0.8f, 0.8f);
                foreach (var a in new[] { 0, 90 }) b.S("Parallelogram", V(-0.1f, 0.6f, 0), V(0.08f, 0.035f, 0.003f), "#C4473A", "Plain", V(a, 0, 0));
            });
            Piece(Weapons.Category, "Crossbow", b =>
            {
                b.Handle(Walnut, -30); b.Guard(0.05f, 0.095f); b.Block(0.1f, 0.12f, 0.62f, 0.05f, 0.05f, Walnut, 0, "Rounded cube", "Wood"); b.Block(-0.23f, 0.098f, 0.16f, 0.09f, 0.042f, Walnut, 8, "Rounded cube", "Wood"); b.Block(0.14f, 0.148f, 0.46f, 0.012f, 0.03f, Gunmetal, 0, "Cube").Shiny(0.7f, 0.7f);
                foreach (var s in Both) { b.Rod("Cylinder", V(0.37f, 0.135f, 0.02f * s), V(0.32f, 0.135f, 0.2f * s), 0.028f, Gunmetal).Shiny(0.7f, 0.7f); b.Rod("Cylinder", V(0.32f, 0.135f, 0.195f * s), V(0.2f, 0.135f, 0.32f * s), 0.02f, Gunmetal).Shiny(0.7f, 0.7f); b.Rod("Cylinder", V(0.2f, 0.137f, 0.315f * s), V(0.04f, 0.16f, 0), 0.005f, "#EDE6D2"); }
                b.Bar(0.04f, 0.42f, 0.162f, 0.011f, "#D9B98A", "Cylinder", "Wood"); b.S("Cone", V(0.44f, 0.162f, 0), V(0.024f, 0.05f, 0.024f), Steel, "Plain", V(0, 0, -90)).Shiny(0.8f, 0.8f); b.S("Ring", V(0.43f, 0.115f, 0), V(0.09f, 0.01f, 0.07f), Soot, "Plain", V(90, 0, 0));
            });
            Piece(Weapons.Category, "Rocket launcher", b =>
            {
                b.Handle(Soot); b.Guard(0.045f, 0.1f); b.Block(0.24f, 0.075f, 0.036f, 0.1f, 0.034f, Soot, -8); b.Block(0.1f, 0.115f, 0.22f, 0.026f, 0.03f, Soot, 0, "Cube");
                b.Bar(-0.42f, 0.5f, 0.19f, 0.13f, Olive); b.Bar(0.44f, 0.52f, 0.19f, 0.15f, "#555E3D", "Rounded cylinder"); b.S("Cut cone", V(-0.46f, 0.19f, 0), V(0.19f, 0.12f, 0.19f), "#555E3D", "Plain", V(0, 0, -90)); foreach (var x in new[] { -0.2f, 0.32f }) b.Bar(x, x + 0.03f, 0.19f, 0.142f, Soot);
                b.S("Cone", V(0.585f, 0.19f, 0), V(0.1f, 0.16f, 0.1f), "#C4473A", "Plain", V(0, 0, -90)).Shiny(0.6f); b.Block(0.14f, 0.29f, 0.09f, 0.07f, 0.03f, Soot); b.Bar(0.185f, 0.19f, 0.295f, 0.03f, "#7FC8E8").Glow(0.5f);
            });
            Piece(Weapons.Category, "Magic staff", b =>
            {
                b.Bar(-0.62f, 0.6f, 0.03f, 0.036f, DarkWood, "Cylinder", "Wood"); b.S("Rounded cylinder", V(-0.62f, 0.03f, 0), V(0.048f, 0.08f, 0.048f), Gold, "Plain", V(0, 0, 90)).Shiny(0.8f, 0.9f); b.Bar(0.5f, 0.6f, 0.03f, 0.05f, Gold, "Rounded cylinder").Shiny(0.8f, 0.9f);
                for (int i = 0; i < 4; i++) { float a = (i * 90 + 45) * MathX.Deg; var side = V(0, Mathf.Sin(a), Mathf.Cos(a)); b.Rod("Cone", V(0.58f, 0.03f, 0) + side * 0.02f, V(0.68f, 0.03f, 0) + side * 0.07f, 0.022f, Gold).Shiny(0.8f, 0.9f); b.Rod("Cone", V(0.67f, 0.03f, 0) + side * 0.068f, V(0.78f, 0.03f, 0) + side * 0.03f, 0.016f, Gold).Shiny(0.8f, 0.9f); }
                b.S("Gem", V(0.71f, 0.03f, 0), V(0.085f, 0.14f, 0.085f), "#A57BFF", "Plain", V(0, 0, -90)).Glow(2.2f);
            });
            Piece(Weapons.Category, "Grenade", b =>
            {
                b.S("Egg", V(0, 0.044f, 0), V(0.068f, 0.088f, 0.068f), Olive).Shiny(0.3f); foreach (var y in new[] { 0.028f, 0.05f }) b.S("Ring", V(0, y, 0), V(0.074f, 0.008f, 0.074f), "#4F5838");
                b.S("Cylinder", V(0, 0.092f, 0), V(0.028f, 0.02f, 0.028f), Gunmetal).Shiny(0.7f, 0.7f); b.Block(0.028f, 0.082f, 0.06f, 0.008f, 0.016f, Steel, -50, "Cube").Shiny(0.8f, 0.8f); b.S("Ring", V(-0.028f, 0.1f, 0), V(0.034f, 0.005f, 0.034f), Steel, "Plain", V(90, 0, 0)).Shiny(0.8f, 0.8f);
            });
            Piece(Weapons.Category, "Knife", b =>
            {
                b.Bar(-0.055f, 0.06f, 0.02f, 0.028f, Soot, "Rounded cylinder", "Leather"); b.Block(0.064f, 0.02f, 0.01f, 0.05f, 0.022f, Gunmetal).Shiny(0.7f, 0.7f);
                b.S("Blade", V(0.145f, 0.02f, 0), V(0.034f, 0.16f, 0.008f), Steel, "Plain", V(0, 0, -90)).Shiny(0.95f, 0.9f);
            });
            Piece(Weapons.Category, "Sword", b =>
            {
                b.Bar(-0.09f, 0.09f, 0.06f, 0.03f, "#5A2F26", "Cylinder", "Leather"); b.S("Sphere", V(-0.105f, 0.06f, 0), V(0.045f, 0.045f, 0.045f), Gold).Shiny(0.85f, 0.9f); b.Block(0.1f, 0.06f, 0.028f, 0.21f, 0.036f, Gold).Shiny(0.85f, 0.9f);
                b.S("Blade", V(0.5f, 0.06f, 0), V(0.058f, 0.78f, 0.014f), "#DDE3E8", "Plain", V(0, 0, -90)).Shiny(0.95f, 0.9f); b.Bar(0.12f, 0.6f, 0.06f, 0.012f, "#AEB7C0").Shiny(0.8f, 0.8f);
            });
            Piece(Weapons.Category, "Katana", b =>
            {
                b.Bar(-0.13f, 0.12f, 0.05f, 0.028f, Soot, "Cylinder", "Fabric"); for (int i = 0; i < 5; i++) b.S("Diamond", V(-0.095f + i * 0.045f, 0.05f, 0), V(0.03f, 0.018f, 0.031f), "#D9D2C0"); b.S("Rounded cylinder", V(0.128f, 0.05f, 0), V(0.075f, 0.01f, 0.065f), Gunmetal, "Plain", V(0, 0, 90)).Shiny(0.7f, 0.8f);
                b.Block(0.265f, 0.051f, 0.27f, 0.028f, 0.007f, Steel, 0, "Cube").Shiny(0.97f, 0.9f); b.Block(0.51f, 0.057f, 0.235f, 0.027f, 0.0068f, Steel, 3, "Cube").Shiny(0.97f, 0.9f); b.S("Blade", V(0.735f, 0.075f, 0), V(0.027f, 0.24f, 0.0066f), Steel, "Plain", V(0, 0, -84)).Shiny(0.97f, 0.9f);
            });
            Piece(Weapons.Category, "Battle axe", b =>
            {
                b.at = V(0, -0.04f, 0); b.Bar(-0.22f, 0.78f, 0.2f, 0.034f, DarkWood, "Cylinder", "Wood"); b.Bar(-0.24f, -0.19f, 0.2f, 0.046f, Iron, "Rounded cylinder").Shiny(0.6f, 0.7f); b.Bar(0.56f, 0.74f, 0.2f, 0.05f, Iron).Shiny(0.6f, 0.7f); b.S("Cone", V(0.81f, 0.2f, 0), V(0.03f, 0.08f, 0.03f), Steel, "Plain", V(0, 0, -90)).Shiny(0.9f, 0.9f);
                foreach (var s in Both) { b.S("Trapezoid", V(0.65f, 0.2f + 0.055f * s, 0), V(0.2f, 0.1f, 0.026f), Iron, "Plain", V(0, 0, s > 0 ? 180 : 0)).Shiny(0.6f, 0.7f); b.S("Half circle", V(0.65f, 0.2f + 0.13f * s, 0), V(0.29f, 0.07f, 0.014f), Steel, "Plain", V(0, 0, s > 0 ? 0 : 180)).Shiny(0.95f, 0.9f); }
            });
            Piece(Weapons.Category, "War hammer", b =>
            {
                b.Bar(-0.22f, 0.66f, 0.11f, 0.034f, DarkWood, "Cylinder", "Wood"); b.Bar(-0.14f, 0.06f, 0.11f, 0.04f, "#5A2F26", "Cylinder", "Leather"); b.Block(0.7f, 0.11f, 0.12f, 0.24f, 0.12f, "#7D858E", 0, "Rounded cube", "Metal").Shiny(0.6f, 0.6f); foreach (var s in Both) b.Block(0.7f, 0.11f + 0.1f * s, 0.135f, 0.03f, 0.135f, Gold).Shiny(0.8f, 0.9f);
            });
            Piece(Weapons.Category, "Spear", b =>
            {
                b.Bar(-0.72f, 0.96f, 0.03f, 0.03f, WoodCol, "Cylinder", "Wood"); b.Bar(0.88f, 0.97f, 0.03f, 0.04f, Iron, "Rounded cylinder").Shiny(0.6f, 0.7f); b.S("Blade", V(1.08f, 0.03f, 0), V(0.066f, 0.24f, 0.016f), Steel, "Plain", V(0, 0, -90)).Shiny(0.95f, 0.9f); b.S("Cone", V(0.84f, 0.018f, 0), V(0.06f, 0.11f, 0.06f), "#C4473A", "Fabric", V(0, 0, -90));
            });
            Piece(Weapons.Category, "Baseball bat", b =>
            {
                b.Bar(-0.15f, 0.2f, 0.035f, 0.027f, "#C99B62", "Cylinder", "Wood"); b.Bar(-0.14f, 0.08f, 0.035f, 0.031f, Soot, "Cylinder", "Fabric"); b.Bar(-0.165f, -0.145f, 0.035f, 0.044f, "#C99B62", "Rounded cylinder", "Wood");
                b.S("Cut cone", V(0.31f, 0.035f, 0), V(0.066f, 0.26f, 0.066f), "#C99B62", "Wood", V(0, 0, 90)); b.Bar(0.43f, 0.68f, 0.035f, 0.066f, "#C99B62", "Rounded cylinder", "Wood");
            });
            Piece(Weapons.Category, "Crowbar", b =>
            {
                b.Bar(-0.16f, 0.42f, 0.03f, 0.022f, "#C4473A").Shiny(0.5f, 0.3f); b.Rod("Cylinder", V(0.415f, 0.03f, 0), V(0.475f, 0.05f, 0), 0.022f, "#C4473A").Shiny(0.5f, 0.3f); b.Rod("Cylinder", V(0.47f, 0.045f, 0), V(0.49f, 0.0f, 0), 0.022f, "#C4473A").Shiny(0.5f, 0.3f); b.Rod("Cone", V(0.49f, 0.005f, 0), V(0.465f, -0.06f, 0), 0.026f, "#3A3E44").Shiny(0.7f, 0.7f); b.Rod("Cone", V(-0.155f, 0.03f, 0), V(-0.24f, 0.012f, 0), 0.026f, "#3A3E44").Shiny(0.7f, 0.7f);
            });
            Piece(Weapons.Category, "Frying pan", b =>
            {
                b.Bar(-0.09f, 0.13f, 0.028f, 0.027f, Soot, "Rounded cylinder"); b.Bar(0.12f, 0.24f, 0.03f, 0.018f, Iron).Shiny(0.5f, 0.6f);
                b.S("Rounded cylinder", V(0.365f, 0.012f, 0), V(0.27f, 0.016f, 0.27f), Iron, "Metal").Shiny(0.5f, 0.6f); b.S("Tube", V(0.365f, 0.032f, 0), V(0.29f, 0.05f, 0.29f), Iron, "Metal").Shiny(0.5f, 0.6f);
            });

            // ---- Things to use in a fight. These come with their own triggers. ----
            Piece("Combat", "Explosive barrel", b =>
            {
                b.S("Rounded cylinder", V(0, 0.45f, 0), V(0.6f, 0.9f, 0.6f), "#C93A2E", "Metal").Shiny(0.5f, 0.3f); foreach (var y in new[] { 0.06f, 0.32f, 0.6f, 0.86f }) b.S("Ring", V(0, y, 0), V(0.63f, 0.035f, 0.63f), "#8E2720").Shiny(0.5f, 0.4f);
                b.S("Diamond", V(0, 0.46f, 0.3f), V(0.22f, 0.22f, 0.02f), "#FFC93A"); b.S("Flame", V(0, 0.45f, 0.312f), V(0.09f, 0.12f, 0.02f), Soot);
                var t = Make.Trigger("When shot", TriggerWhen.AreaHit, V(0, 0.46f, 0), V(0.72f, 0.98f, 0.72f)); t.trigger.volume = VolumeShape.Cylinder; t.trigger.color = Hex.Parse(AreaRed);
                t.trigger.actions.Add(Make.Do("blast", "at", t.id, "damage", "90", "radius", "4.5")); t.trigger.actions.Add(Make.Do("hide", "style", "Instant")); b.Add(t);
            });
            Piece("Combat", "Practice target", b =>
            {
                foreach (var s in Both) b.Rod("Cylinder", V(0.28f * s, 0, 0.05f), V(0.06f * s, 1.5f, -0.02f), 0.04f, WoodCol, "Wood"); b.Rod("Cylinder", V(0, 0, -0.5f), V(0, 1.45f, -0.04f), 0.04f, WoodCol, "Wood");
                float d = 0.7f; foreach (var c in new[] { "#F2EEE2", "#26282C", "#3F7FD0", "#D8433A", "#FFD23A" }) { b.S("Cylinder", V(0, 1.2f, 0.06f + (0.7f - d) * 0.03f), V(d, 0.05f, d), c, "Plain", V(90, 0, 0)); d -= 0.14f; }
                var t = Make.Trigger("When hit", TriggerWhen.AreaHit, V(0, 1.2f, 0.07f), V(0.72f, 0.72f, 0.14f), Make.Do("sound", "sound", "Bell", "pitch", "1.7", "volume", "0.5"), Make.Do("effect", "effect", "Sparkles", "size", "0.5", "seconds", "0.2"));
                t.trigger.color = Hex.Parse(AreaRed); t.trigger.once = false; t.trigger.cooldown = 0.1f; t.trigger.actions[1].args["at"] = t.id; b.Add(t);
            });
            Piece("Combat", "First aid kit", b =>
            {
                b.S("Rounded cube", V(0, 0.13f, 0), V(0.42f, 0.26f, 0.2f), "#F2F2EE").Shiny(0.5f); b.S("Cross", V(0, 0.13f, 0.1f), V(0.15f, 0.15f, 0.02f), "#D8332E"); b.S("Cube", V(0, 0.175f, 0), V(0.426f, 0.012f, 0.206f), "#C9C9C2"); b.S("Half ring", V(0, 0.28f, 0), V(0.16f, 0.1f, 0.06f), "#8A8F96");
                b.Add(Use("Use first aid kit", "Use first aid", V(0, 0.4f, 0), Make.Do("heal", "how", "An amount", "amount", "50"), Make.Do("sound", "sound", "Success", "volume", "0.5"), Make.Do("effect", "effect", "Hearts", "at", ActionCatalog.Player, "size", "0.8", "seconds", "0.4"), Make.Do("hide")));
            });
            Piece("Combat", "Ammo box", b =>
            {
                b.S("Cube", V(0, 0.11f, 0), V(0.36f, 0.22f, 0.18f), Olive, "Metal").Shiny(0.4f, 0.3f); b.S("Cube", V(0, 0.225f, 0), V(0.38f, 0.03f, 0.2f), "#555E3D", "Metal").Shiny(0.4f, 0.3f); b.S("Half ring", V(0, 0.255f, 0), V(0.16f, 0.08f, 0.06f), Soot);
                for (int i = 0; i < 4; i++) b.S("Capsule", V(-0.06f + i * 0.04f, 0.11f, 0.093f), V(0.022f, 0.1f, 0.02f), Gold).Shiny(0.8f, 0.8f);
                b.Add(Use("Take ammo", "Take ammo", V(0, 0.4f, 0), Make.Do("give", "item", Weapons.NewItem + "Ammo", "count", "30"), Make.Do("sound", "sound", "Reload", "volume", "0.6"), Make.Do("hide")));
            });
            Piece("Combat", "Sandbags", b =>
            {
                var r = new System.Random(8);
                for (int y = 0; y < 5; y++) for (int i = 0; i < (y % 2 == 0 ? 4 : 3); i++) b.S("Rounded cube", V((i - (y % 2 == 0 ? 1.5f : 1)) * 0.5f, 0.1f + y * 0.18f, 0), V(0.52f, 0.21f, 0.34f), y % 2 == 0 ? "#B7A277" : "#AD986E", "Fabric", V(0, (float)r.NextDouble() * 10 - 5, (float)r.NextDouble() * 4 - 2));
            });
        }

        const string AreaRed = "#FF6B5E";

        static SceneObject Use(string name, string prompt, Vector3 at, params StoryAction[] actions)
        {
            var t = Make.Trigger(name, TriggerWhen.Interact, at, V(2.2f, 1.6f, 2.2f), actions);
            t.trigger.prompt = prompt; t.trigger.color = Hex.Parse("#FFC24B");
            return t;
        }

        /// <summary>A weapon lying on the ground that the player can take.</summary>
        public static List<SceneObject> PickUp(string weapon)
        {
            var kind = Weapons.Find(weapon);
            var root = Make.Group(weapon + " to pick up");
            var list = new List<SceneObject> { root };
            var model = Build(weapon);
            float thick = 0;
            foreach (var o in model) if (o.shape != null) { o.shape.solid = false; var x = Xf.World(model, o); foreach (var v in ShapeLibrary.Get(o.shape.shape).Mesh.v) thick = Mathf.Max(thick, x.Point(v).z); }
            // Lying on its side, with the middle of it over the spot.
            model[0].parent = root.id; model[0].rot = V(90, 0, 0); model[0].pos = V(-(kind.muzzle.x + kind.grip.x) / 2, thick, kind.grip.y);
            list.AddRange(model);
            list.Add(Use("Pick up " + weapon.ToLowerInvariant(), "Pick up " + weapon.ToLowerInvariant(), V(0, 0.7f, 0), Make.Do("anim", "who", ActionCatalog.Player, "anim", "Pick up", "seconds", "0.8", "wait", "yes"),
                Make.Do("equip", "item", Weapons.NewItem + weapon), Make.Do("sound", "sound", "Reload", "volume", "0.6"), Make.Do("hide", "what", root.id)));
            list[list.Count - 1].parent = root.id;
            return list;
        }
    }
}
