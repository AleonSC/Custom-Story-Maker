using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>Cigarettes in every state, and what goes with them. A little over life size, so they can be seen in a hand or on a table.</summary>
    public static partial class SetPieces
    {
        const string SmokeCategory = "Cigarettes", Ash = "#8F8C88", Char = "#2A2624", Ember = "#FF5A1E", Tobacco = "#6B4226";

        sealed partial class B
        {
            /// <summary>One cigarette, from its filter towards its tip.</summary>
            /// <param name="left">How much of the paper is left, 0 to 1.</param>
            /// <param name="ash">How long the ash on the tip is.</param>
            public void Cigarette(Vector3 filter, Vector3 way, float left = 1, bool lit = false, bool smoke = false, float ash = 0, string parent = null)
            {
                const float thick = 0.011f; way = way.normalized;
                Vector3 paper = filter + way * 0.03f, tip = paper + way * (0.075f * left);
                Rod("Cylinder", filter, paper, thick, "#D99A56", "Plain", parent).Ghost().Named("Filter"); Rod("Cylinder", paper - way * 0.001f, paper + way * 0.002f, thick * 1.03f, Gold, "Plain", parent).Ghost().Named("Band");
                Rod("Cylinder", paper, tip, thick, "#F7F5EF", "Plain", parent).Ghost().Named("Paper");
                if (lit) { Rod("Cylinder", tip, tip + way * 0.005f, thick * 0.98f, Ember, "Plain", parent).Glow(3.2f).Ghost().Named("Ember"); tip += way * 0.005f; }
                else Rod("Cylinder", tip, tip + way * 0.0015f, thick * 0.9f, left < 1 ? Char : Tobacco, "Plain", parent).Ghost().Named("Tip");
                if (ash > 0) { Rod("Cylinder", tip, tip + way * ash, thick * 0.9f, Ash, "Concrete", parent).Ghost().Named("Ash"); tip += way * ash; }
                if (smoke) Wisp(tip + Vector3.up * 0.004f, 1, parent);
            }

            public void Wisp(Vector3 at, float size = 1, string parent = null) { var e = Make.Effect("Thin smoke", at, size, parent ?? ""); e.name = "Smoke"; Add(e); }

            /// <summary>What is left after stubbing one out: a short, bent end.</summary>
            public void Butt(Vector3 pos, float yaw, float length = 0.014f)
            {
                var q = MathX.Euler(0, yaw, 0); Vector3 a = pos + V(0, 0.0055f, 0), way = q * Vector3.forward, mid = a + way * 0.03f, end = mid + (way + q * V(0.5f, 0, 0)).normalized * length;
                Rod("Cylinder", a, mid, 0.011f, "#D99A56").Ghost().Named("Filter"); Rod("Cylinder", mid, end, 0.0115f, "#E9E4DA").Ghost().Named("Paper"); Rod("Cylinder", end, end + (end - mid).normalized * 0.004f, 0.012f, Char).Ghost().Named("Burnt end");
            }

            public void Ashtray(bool used)
            {
                S("Cylinder", V(0, 0.005f, 0), V(0.17f, 0.01f, 0.17f), "#7FA9B8").Shiny(0.95f).Named("Ashtray"); S("Tube", V(0, 0.02f, 0), V(0.18f, 0.03f, 0.18f), "#8FB9C8").Shiny(0.95f).Named("Ashtray rim");
                foreach (var a in At(0, 120, 240)) S("Cube", MathX.Euler(0, a, 0) * V(0, 0.034f, 0.079f), V(0.016f, 0.005f, 0.026f), "#5F8998", "Plain", V(0, a, 0)).Shiny(0.9f).Ghost().Named("Notch");
                if (used) S("Rock", V(0, 0.011f, 0.004f), V(0.125f, 0.012f, 0.115f), Ash, "Concrete").Ghost().Named("Ash");
            }

            /// <summary>A flip-top pack, standing up. The lid is a group on its hinge.</summary>
            public void Pack(bool open)
            {
                const string red = "#B8332E"; const float w = 0.07f, d = 0.028f;
                S("Cube", V(0, 0.036f, 0), V(w, 0.072f, d), "#F2EFE8").Named("Pack"); S("Cube", V(0, 0.022f, 0), V(w + 0.0006f, 0.012f, d + 0.0006f), red).Ghost().Named("Stripe"); S("Shield", V(0, 0.048f, d / 2 + 0.0004f), V(0.026f, 0.03f, 0.001f), red).Ghost().Named("Badge"); Words("SMOKES", V(0, 0.022f, d / 2 + 0.0016f), 0.011f, "#FFFFFF");
                var lid = Add(Make.Group("Lid", V(0, 0.072f, -d / 2), V(open ? -118 : 0, 0, 0))).id;
                S("Cube", V(0, 0.014f, d / 2), V(w, 0.028f, d), red, "Plain", default, lid).Named("Lid top");
                if (!open) return;
                S("Cube", V(0, 0.076f, 0.0005f), V(w - 0.004f, 0.014f, d - 0.004f), "#D9D6CE", "Metal").Shiny(0.7f, 0.7f).Named("Foil");
                for (int i = 0; i < 9; i++) { int row = i / 5; float up = i == 2 ? 0.03f : i == 7 ? 0.012f : 0; S("Cylinder", V(-0.0245f + (i % 5) * 0.0122f + row * 0.006f, 0.084f + up / 2, 0.0055f - row * 0.011f), V(0.0108f, 0.016f + up, 0.0108f), "#D99A56").Ghost().Named("Cigarette"); }
            }

            public void Lighter(bool lit)
            {
                S("Rounded cube", V(0, 0.033f, 0), V(0.027f, 0.066f, 0.014f), "#D8433A").Shiny(0.9f).Named("Lighter"); S("Cube", V(0.001f, 0.072f, 0), V(0.024f, 0.014f, 0.0125f), Steel, "Metal").Shiny(0.8f, 0.8f).Named("Cap"); S("Cylinder", V(-0.007f, 0.08f, 0), V(0.012f, 0.009f, 0.012f), Iron, "Metal", V(90, 0, 0)).Ghost().Named("Wheel"); S("Cube", V(-0.0125f, 0.073f, 0), V(0.008f, 0.006f, 0.009f), Black).Ghost().Named("Button");
                if (lit) Flame(V(0.005f, 0.096f, 0), 0.036f);
            }

            public void Flame(Vector3 at, float high) { S("Teardrop", at, V(high * 0.42f, high, high * 0.42f), "#FFB54A").Glow(3).Ghost().Named("Flame"); S("Teardrop", at - V(0, high * 0.22f, 0), V(high * 0.3f, high * 0.46f, high * 0.3f), "#6FA8FF").Glow(2).Ghost().Named("Flame core"); Add(Make.Light(at + V(0, high, 0), "#FFB866", 1, 2.2f, "", 0.5f)); }

            public void Cigar(bool lit)
            {
                const float y = 0.0105f;
                Rod("Rounded cylinder", V(-0.09f, y, 0), V(0.075f, y, 0), 0.021f, "#6A4024", "Bark").Tiling(0.12f).Ghost().Named("Cigar"); Rod("Cylinder", V(-0.052f, y, 0), V(-0.036f, y, 0), 0.0218f, "#B8332E").Ghost().Named("Band"); foreach (var x in At(-0.054f, -0.037f)) Rod("Cylinder", V(x, y, 0), V(x + 0.003f, y, 0), 0.022f, Gold).Shiny(0.8f, 0.9f).Ghost().Named("Band edge");
                if (!lit) return;
                Rod("Cylinder", V(0.071f, y, 0), V(0.078f, y, 0), 0.0208f, Ember).Glow(3).Ghost().Named("Ember"); Rod("Rounded cylinder", V(0.076f, y, 0), V(0.094f, y, 0), 0.0195f, Ash, "Concrete").Ghost().Named("Ash"); Wisp(V(0.088f, 0.022f, 0), 1.3f);
            }

            public void TobaccoPipe(bool lit)
            {
                const string briar = "#6B3A20";
                S("Rounded cylinder", V(0, 0.028f, 0), V(0.044f, 0.056f, 0.044f), briar, "Wood").Shiny(0.8f).Named("Bowl"); S("Tube", V(0, 0.056f, 0), V(0.043f, 0.01f, 0.043f), briar, "Wood").Shiny(0.8f).Named("Bowl rim"); S("Cylinder", V(0, 0.0565f, 0), V(0.032f, 0.003f, 0.032f), lit ? Ember : Tobacco, "Dirt").Glow(lit ? 1.8f : 0).Ghost().Named("Tobacco");
                Rod("Cut cone", V(0.012f, 0.016f, 0), V(0.075f, 0.036f, 0), 0.02f, briar, "Wood").Shiny(0.8f).Named("Shank"); Rod("Cylinder", V(0.066f, 0.0335f, 0), V(0.071f, 0.035f, 0), 0.0145f, Gold).Shiny(0.8f, 0.9f).Ghost().Named("Ring"); Rod("Cut cone", V(0.07f, 0.0345f, 0), V(0.15f, 0.056f, 0), 0.013f, Black).Shiny(0.9f).Ghost().Named("Stem");
                if (lit) Wisp(V(0, 0.062f, 0), 1.2f);
            }

            /// <summary>The picture on a sign: a cigarette with two curls of smoke.</summary>
            public void SmokingMark(float y, float z, string color)
            {
                S("Cube", V(-0.035f, y - 0.04f, z), V(0.17f, 0.034f, 0.006f), color).Ghost().Named("Mark"); S("Cube", V(0.075f, y - 0.04f, z), V(0.03f, 0.034f, 0.006f), "#E8702A").Ghost().Named("Mark"); foreach (var x in At(0.06f, 0.09f)) S("Half ring", V(x, y + 0.02f, z), V(0.05f, 0.045f, 0.012f), color, "Plain", V(0, 0, x > 0.07f ? 90 : -90)).Ghost().Named("Mark");
            }
        }

        /// <summary>For <see cref="Smoking.Cigarette"/>.</summary>
        internal static List<SceneObject> InHand() { var b = new B("Cigarette"); b.Cigarette(Vector3.zero, Vector3.right, 0.86f, true, true, 0.004f); return b.list; }

        static void AddSmokingParts()
        {
            Vector3 x = Vector3.right; const float low = 0.0055f;
            // Lit or not, smoking or not.
            Piece(SmokeCategory, "Cigarette", b => b.Cigarette(V(-0.052f, low, 0), x));
            Piece(SmokeCategory, "Lit cigarette", b => b.Cigarette(V(-0.052f, low, 0), x, 0.92f, true));
            Piece(SmokeCategory, "Lit cigarette with smoke", b => b.Cigarette(V(-0.052f, low, 0), x, 0.92f, true, true));
            Piece(SmokeCategory, "Half-smoked cigarette", b => b.Cigarette(V(-0.035f, low, 0), x, 0.5f));
            Piece(SmokeCategory, "Burning cigarette with long ash", b => b.Cigarette(V(-0.045f, low, 0), x, 0.4f, true, true, 0.024f));
            Piece(SmokeCategory, "Cigarette just put out", b => { b.Butt(V(0, 0, -0.022f), 0); b.S("Rock", V(0.012f, 0.002f, 0.03f), V(0.034f, 0.005f, 0.03f), Ash, "Concrete").Ghost().Named("Ash"); b.Wisp(V(0.008f, 0.012f, 0.024f), 0.8f); });
            Piece(SmokeCategory, "Cigarette butt", b => b.Butt(V(0, 0, -0.022f), 0));
            Piece(SmokeCategory, "Cigarette butts", b => { var r = new System.Random(12); for (int i = 0; i < 9; i++) b.Butt(V((float)r.NextDouble() * 0.36f - 0.18f, 0, (float)r.NextDouble() * 0.36f - 0.18f), r.Next(360), 0.008f + 0.014f * (float)r.NextDouble()); for (int i = 0; i < 4; i++) b.S("Rock", V((float)r.NextDouble() * 0.3f - 0.15f, 0.001f, (float)r.NextDouble() * 0.3f - 0.15f), V(0.04f, 0.004f, 0.03f), Ash, "Concrete").Ghost().Named("Ash"); });

            Piece(SmokeCategory, "Cigarette pack", b => b.Pack(false));
            Piece(SmokeCategory, "Open cigarette pack", b => b.Pack(true));
            Piece(SmokeCategory, "Cigarette carton", b => { b.S("Cube", V(0, 0.05f, 0), V(0.3f, 0.1f, 0.075f), "#F2EFE8").Named("Carton"); b.S("Cube", V(0, 0.05f, 0), V(0.301f, 0.034f, 0.076f), "#B8332E").Ghost().Named("Stripe"); b.Words("SMOKES", V(0, 0.05f, 0.0395f), 0.03f, "#FFFFFF"); });

            Piece(SmokeCategory, "Ashtray", b => b.Ashtray(false));
            Piece(SmokeCategory, "Full ashtray", b => { b.Ashtray(true); var r = new System.Random(5); for (int i = 0; i < 9; i++) { float a = i * 40 * MathX.Deg; b.Butt(V(Mathf.Sin(a) * 0.032f, 0.012f + i % 3 * 0.005f, Mathf.Cos(a) * 0.032f), r.Next(360), 0.01f); } });
            Piece(SmokeCategory, "Ashtray with lit cigarette", b => { b.Ashtray(true); b.Butt(V(-0.03f, 0.014f, -0.02f), 70); b.Butt(V(-0.02f, 0.014f, 0.03f), 200, 0.01f); b.Cigarette(V(0, 0.047f, 0.105f), V(0, -0.12f, -1), 0.7f, true, true, 0.008f); });

            Piece(SmokeCategory, "Lighter", b => b.Lighter(false));
            Piece(SmokeCategory, "Lit lighter", b => b.Lighter(true));
            Piece(SmokeCategory, "Matches", b =>
            {
                b.S("Cube", V(0, 0.01f, 0), V(0.07f, 0.02f, 0.045f), "#C8A24A").Named("Matchbox"); b.S("Cube", V(0, 0.01f, 0), V(0.066f, 0.014f, 0.0462f), "#5A3A2C", "Dots").Tiling(0.02f).Ghost().Named("Striker"); b.S("Star", V(0, 0.0205f, 0), V(0.03f, 0.03f, 0.001f), "#B8332E", "Plain", V(90, 0, 0)).Ghost().Named("Label"); b.S("Open box", V(0.032f, 0.0095f, 0), V(0.05f, 0.016f, 0.041f), "#EDE3CC").Named("Drawer");
                for (int i = 0; i < 6; i++) { float z = -0.0145f + i * 0.0058f; b.S("Cube", V(0.026f, 0.012f, z), V(0.05f, 0.0028f, 0.0028f), "#E3C99A").Ghost().Named("Match"); b.S("Sphere", V(0.05f, 0.012f, z), V(0.008f, 0.005f, 0.005f), "#B8332E").Ghost().Named("Match head"); }
                b.Rod("Cube", V(-0.03f, 0.0015f, 0.05f), V(0.02f, 0.0015f, 0.066f), 0.0028f, "#E3C99A").Ghost().Named("Match"); b.S("Sphere", V(0.021f, 0.0025f, 0.0664f), V(0.008f, 0.005f, 0.005f), "#B8332E").Ghost().Named("Match head");
            });
            Piece(SmokeCategory, "Lit match", b => { b.Rod("Cube", V(-0.045f, 0.0015f, 0), V(0.012f, 0.012f, 0), 0.003f, "#E3C99A").Ghost().Named("Match"); b.Rod("Cube", V(0.012f, 0.012f, 0), V(0.028f, 0.015f, 0), 0.0032f, Char).Ghost().Named("Burnt end"); b.Flame(V(0.026f, 0.032f, 0), 0.036f); });

            Piece(SmokeCategory, "Cigar", b => b.Cigar(false));
            Piece(SmokeCategory, "Lit cigar with smoke", b => b.Cigar(true));
            Piece(SmokeCategory, "Tobacco pipe", b => b.TobaccoPipe(false));
            Piece(SmokeCategory, "Lit tobacco pipe with smoke", b => b.TobaccoPipe(true));

            Piece(SmokeCategory, "Smoking bin", b =>
            {
                b.S("Cylinder", V(0, 0.02f, 0), V(0.36f, 0.04f, 0.36f), Iron, "Metal"); b.S("Cylinder", V(0, 0.44f, 0), V(0.24f, 0.84f, 0.24f), Steel, "Metal").Shiny(0.7f, 0.7f); b.S("Tube", V(0, 0.89f, 0), V(0.32f, 0.09f, 0.32f), Iron, "Metal").Shiny(0.6f, 0.5f); b.S("Cylinder", V(0, 0.885f, 0), V(0.28f, 0.05f, 0.28f), "#D9C49A", "Sand").Named("Sand");
                b.Cigarette(V(0.05f, 0.955f, 0.02f), V(0.2f, -1, 0.1f), 0.3f); b.Cigarette(V(-0.06f, 0.95f, -0.03f), V(-0.3f, -1, 0), 0.3f); b.Butt(V(0, 0.91f, 0.06f), 80); b.Butt(V(-0.02f, 0.91f, -0.08f), 210);
                b.S("Rounded square", V(0, 0.6f, 0.122f), V(0.17f, 0.17f, 0.008f), White).Ghost().Named("Label"); b.S("Cube", V(-0.015f, 0.6f, 0.128f), V(0.08f, 0.016f, 0.004f), Black).Ghost().Named("Mark"); b.S("Cube", V(0.036f, 0.6f, 0.128f), V(0.016f, 0.016f, 0.004f), "#E8702A").Ghost().Named("Mark");
            });
            Piece(SmokeCategory, "Smoking area sign", b => { b.S("Cylinder", V(0, 0.02f, 0), V(0.34f, 0.04f, 0.34f), Iron); b.S("Cylinder", V(0, 0.85f, 0), V(0.045f, 1.7f, 0.045f), Steel).Shiny(0.7f, 0.7f); b.S("Rounded square", V(0, 1.6f, 0.03f), V(0.46f, 0.56f, 0.02f), "#2F5F9C").Named("Sign"); b.SmokingMark(1.69f, 0.044f, White); b.Words("SMOKING AREA", V(0, 1.42f, 0.044f), 0.05f, "#FFFFFF"); });
            Piece(SmokeCategory, "No smoking sign", b => { b.S("Cylinder", V(0, 0.02f, 0), V(0.34f, 0.04f, 0.34f), Iron); b.S("Cylinder", V(0, 0.85f, 0), V(0.045f, 1.7f, 0.045f), Steel).Shiny(0.7f, 0.7f); b.S("Rounded square", V(0, 1.6f, 0.03f), V(0.46f, 0.56f, 0.02f), White).Named("Sign"); b.SmokingMark(1.66f, 0.044f, Black); b.S("Ring", V(0, 1.65f, 0.048f), V(0.38f, 0.02f, 0.38f), Red, "Plain", V(90, 0, 0)).Ghost().Named("Ring"); b.Rod("Cube", V(-0.118f, 1.532f, 0.05f), V(0.118f, 1.768f, 0.05f), 0.03f, Red).Ghost().Named("Slash").scale.z = 0.008f; b.Words("NO SMOKING", V(0, 1.38f, 0.044f), 0.055f, "#C93A34"); });
            Piece(SmokeCategory, "Cigarette machine", b =>
            {
                b.S("Rounded cube", V(0, 0.98f, 0), V(1, 1.8f, 0.44f), "#7A2A28").Shiny(0.6f); foreach (var s in Both) b.S("Cube", V(0.4f * s, 0.05f, 0), V(0.08f, 0.1f, 0.36f), Iron); b.S("Cube", V(0, 1.68f, 0.215f), V(0.9f, 0.24f, 0.03f), "#FFE3AE").Glow(1).Named("Sign"); b.Words("CIGARETTES", V(0, 1.68f, 0.235f), 0.13f, "#7A2A28");
                b.S("Cube", V(0, 1.22f, 0.215f), V(0.9f, 0.58f, 0.02f), Black).Named("Window"); string[] brands = { "#B8332E", "#2F5F9C", "#2F7F5A", "#C9A15A", "#E9E2D2", "#4A4F58" };
                for (int i = 0; i < 6; i++) { float px = -0.36f + i * 0.144f; foreach (var y in At(1.07f, 1.35f)) { b.S("Cube", V(px, y, 0.228f), V(0.1f, 0.15f, 0.02f), "#F2EFE8").Ghost().Named("Pack"); b.S("Cube", V(px, y + 0.04f, 0.23f), V(0.1f, 0.055f, 0.02f), brands[(i + (y > 1.2f ? 2 : 0)) % 6]).Ghost().Named("Pack"); } b.S("Cylinder", V(px, 0.83f, 0.24f), V(0.05f, 0.07f, 0.05f), Steel, "Plain", V(90, 0, 0)).Shiny(0.8f, 0.8f).Ghost().Named("Pull knob"); }
                b.S("Cube", V(0.32f, 0.66f, 0.225f), V(0.12f, 0.1f, 0.02f), Steel, "Metal").Named("Coin slot"); b.S("Cube", V(0.32f, 0.67f, 0.236f), V(0.012f, 0.05f, 0.004f), Black).Ghost(); b.S("Cube", V(0, 0.36f, 0.215f), V(0.8f, 0.2f, 0.03f), Black).Named("Tray"); b.S("Cube", V(0, 0.26f, 0.25f), V(0.82f, 0.03f, 0.08f), Steel, "Metal");
            });
        }
    }
}
