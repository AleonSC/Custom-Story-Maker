using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace StoryMaker.UI
{
    /// <summary>
    /// Small line icons drawn as vectors, so the project needs no image files.
    /// Path language on a 24 x 24 grid: M/L x y, Q cx cy x y, O cx cy r (circle), Z close, F fill what was drawn so far, S stroke it.
    /// </summary>
    public sealed class Icon : VisualElement
    {
        static readonly Dictionary<string, string> Paths = new Dictionary<string, string>
        {
            ["plus"] = "M12 5L12 19M5 12L19 12", ["minus"] = "M5 12L19 12", ["close"] = "M6 6L18 18M18 6L6 18", ["check"] = "M5 13L10 18L19 7",
            ["up"] = "M6 15L12 9L18 15", ["down"] = "M6 9L12 15L18 9", ["right"] = "M9 6L15 12L9 18", ["left"] = "M15 6L9 12L15 18", ["back"] = "M11 5L4 12L11 19M4 12L20 12",
            ["play"] = "M7 4L20 12L7 20ZF", ["playhere"] = "M9 5L20 12L9 19ZFM4 5L4 19S", ["skip"] = "M5 5L15 12L5 19ZFM19 5L19 19S", ["record"] = "O12 12 6.5F", ["stop"] = "M6 6L18 6L18 18L6 18ZF", ["pause"] = "M8 5L8 19M16 5L16 19",
            ["undo"] = "M8 5L4 9L8 13M4 9L14 9Q20 9 20 14.5Q20 19 14 19L10 19", ["redo"] = "M16 5L20 9L16 13M20 9L10 9Q4 9 4 14.5Q4 19 10 19L14 19",
            ["trash"] = "M4 7L20 7M9 7L9 4L15 4L15 7M6 7L7 20L17 20L18 7M10 11L10 16M14 11L14 16", ["copy"] = "M9 9L20 9L20 20L9 20ZM15 9L15 4L4 4L4 15L9 15", ["search"] = "O10 10 6M14.5 14.5L20 20",
            ["hills"] = "M2.5 19L9 7.5L13 14L15.8 10L21.5 19Z", ["wave"] = "M3 14Q7.5 5 12 12Q16.5 19 21 10", ["level"] = "M3 14L21 14M8 4L8 10M5.5 7.5L8 10L10.5 7.5M16 4L16 10M13.5 7.5L16 10L18.5 7.5", ["rough"] = "M3 16L7 9L10 14L14 6L17 13L21 9",
            ["ramp"] = "M3 19L21 7L21 19Z", ["brush"] = "M20.5 3.5L11.5 13M11.5 13Q7.5 11.5 6.8 15.5Q6.3 19 3.5 20Q10 21.8 12.3 17.5Q13.4 15 11.5 13", ["water"] = "M3 9Q6 5.5 9 9Q12 12.5 15 9Q18 5.5 21 9M3 16Q6 12.5 9 16Q12 19.5 15 16Q18 12.5 21 16",
            ["cursor"] = "M6 3L6 18L10 14.5L13 21L15.5 20L12.5 13.5L18 13ZF", ["move"] = "M12 3L12 21M3 12L21 12M9 6L12 3L15 6M9 18L12 21L15 18M6 9L3 12L6 15M18 9L21 12L18 15",
            ["rotate"] = "M19 12Q19 19 12 19Q5 19 5 12Q5 5 12 5L16 5M13 2L16.5 5L13 8", ["scale"] = "M4 20L20 4M13 4L20 4L20 11M4 13L4 20L11 20", ["magnet"] = "M6 4L6 12Q6 18 12 18Q18 18 18 12L18 4M4 8L8 8M16 8L20 8",
            ["globe"] = "O12 12 8.5M3.5 12L20.5 12M12 3.5Q6 12 12 20.5M12 3.5Q18 12 12 20.5", ["roof"] = "M3 10.5L12 3.5L21 10.5M5 14L5 20.5L19 20.5L19 14", ["cube"] = "M12 3L20 7.5L20 16.5L12 21L4 16.5L4 7.5ZM4 7.5L12 12L20 7.5M12 12L12 21",
            ["person"] = "O12 7 4M4.5 21Q4.5 13.5 12 13.5Q19.5 13.5 19.5 21", ["people"] = "O9 8 3.5M2.5 20Q2.5 14 9 14Q15.5 14 15.5 20M15 5Q19 5 19 8.5Q19 11 16.5 11.6M18 14.6Q21.5 16 21.5 20",
            ["group"] = "M3 7L3 3L7 3M17 3L21 3L21 7M21 17L21 21L17 21M7 21L3 21L3 17M8 8L16 8L16 16L8 16Z", ["area"] = "M4 8L4 4L8 4M16 4L20 4L20 8M20 16L20 20L16 20M8 20L4 20L4 16O12 12 3F",
            ["wheel"] = "O12 12 8.5O12 12 2.5M3.5 11L9.5 11.5M14.5 11.5L20.5 11M12 14.5L12 20.5", ["exit"] = "M10 4L4 4L4 20L10 20M9 12L20 12M16 8L20 12L16 16", ["hand"] = "M4 5L20 5L20 19L4 19ZM15 8.5L9.5 8.5L9.5 15.5L15 15.5M9.5 12L14 12", ["talk"] = "M4 5L20 5L20 16L12 16L7 20L7 16L4 16ZM8 9L16 9M8 12L13 12",
            ["bag"] = "M5 8L19 8L20 20L4 20ZM8.5 11L8.5 7Q8.5 3.5 12 3.5Q15.5 3.5 15.5 7L15.5 11", ["door"] = "M6 21L6 3L18 3L18 21M3 21L21 21O15 12 1F", ["camera"] = "M3 7L15 7L15 17L3 17ZM15 11L21 7.5L21 16.5L15 13Z",
            ["bolt"] = "M13 3L5 13L11 13L10 21L19 10L13 10ZF", ["flag"] = "M6 21L6 4L18 4L15 8L18 12L6 12", ["clock"] = "O12 12 8.5M12 7L12 12L16 14", ["loop"] = "M17 3L20.5 6.5L17 10M20 6.5L8 6.5Q4 6.5 4 11M7 21L3.5 17.5L7 14M4 17.5L16 17.5Q20 17.5 20 13",
            ["bulb"] = "M9 17Q9 15 7.5 13.5Q5.5 11.5 5.5 9Q5.5 3 12 3Q18.5 3 18.5 9Q18.5 11.5 16.5 13.5Q15 15 15 17ZM9.5 20.5L14.5 20.5", ["spot"] = "M9 3L15 3L17 9L7 9ZM7 9L3 21M17 9L21 21M12 12L12 20",
            ["pin"] = "M12 21Q5 13.5 5 9Q5 3 12 3Q19 3 19 9Q19 13.5 12 21ZSO12 9 2.5", ["text"] = "M5 7L5 4L19 4L19 7M12 4L12 20M9 20L15 20", ["sound"] = "M4 9L8 9L13 5L13 19L8 15L4 15ZM16 9Q18 12 16 15M18.5 6.5Q22 12 18.5 17.5",
            ["spark"] = "M12 3L13.8 10.2L21 12L13.8 13.8L12 21L10.2 13.8L3 12L10.2 10.2ZF", ["sun"] = "O12 12 4M12 2.5L12 5M12 19L12 21.5M2.5 12L5 12M19 12L21.5 12M5.3 5.3L7 7M17 17L18.7 18.7M18.7 5.3L17 7M7 17L5.3 18.7",
            ["eye"] = "M2.5 12Q12 1.5 21.5 12Q12 22.5 2.5 12ZO12 12 3", ["eyeoff"] = "M2.5 12Q12 1.5 21.5 12Q12 22.5 2.5 12ZM4 20L20 4", ["lock"] = "M6 11L18 11L18 20L6 20ZM8.5 11L8.5 8Q8.5 4 12 4Q15.5 4 15.5 8L15.5 11", ["unlock"] = "M6 11L18 11L18 20L6 20ZM8.5 11L8.5 8Q8.5 4 12 4Q15 4 15.5 7",
            ["gear"] = "O12 12 3.2M12 3L12 6M12 18L12 21M3 12L6 12M18 12L21 12M5.6 5.6L7.8 7.8M16.2 16.2L18.4 18.4M18.4 5.6L16.2 7.8M7.8 16.2L5.6 18.4O12 12 6.6", ["dice"] = "M4 4L20 4L20 20L4 20ZSO8.5 8.5 1.4FO15.5 8.5 1.4FO12 12 1.4FO8.5 15.5 1.4FO15.5 15.5 1.4F",
            ["save"] = "M4 4L16 4L20 8L20 20L4 20ZM8 4L8 9L15 9L15 4M7.5 20L7.5 14L16.5 14L16.5 20", ["share"] = "O6 12 2.6O17.5 5.5 2.6O17.5 18.5 2.6M8.3 10.7L15.2 6.8M8.3 13.3L15.2 17.2", ["folder"] = "M3 6L9 6L11 8.5L21 8.5L21 19L3 19Z", ["edit"] = "M4 20L4.8 16L16 4.8L19.2 8L8 19.2ZM14 7L17 10",
            ["branch"] = "O6 6 2.2O6 18 2.2O18 9 2.2M6 8.2L6 15.8M18 11.2Q18 15 12 15Q6 15 6 15.8", ["question"] = "M8 9Q8 5 12 5Q16 5 16 8.5Q16 11 12 12.5L12 15O12 19 0.8F", ["dots"] = "O5 12 1.6FO12 12 1.6FO19 12 1.6F", ["target"] = "O12 12 7M12 2.5L12 8M12 16L12 21.5M2.5 12L8 12M16 12L21.5 12",
            ["heart"] = "M12 20.5Q3.5 14.5 3.5 9Q3.5 4.5 7.8 4.5Q10.6 4.5 12 7.4Q13.4 4.5 16.2 4.5Q20.5 4.5 20.5 9Q20.5 14.5 12 20.5ZF", ["sword"] = "M4 4L16 16M20 4L8 16M12.5 19.5L19.5 12.5M4.5 12.5L11.5 19.5M16.5 16.5L20.5 20.5M7.5 16.5L3.5 20.5",
            ["ghost"] = "M5 21L5 11Q5 3 12 3Q19 3 19 11L19 21L16.7 19L14.3 21L12 19L9.7 21L7.3 19ZO9.5 10.5 1O14.5 10.5 1",
            ["shield"] = "M12 3L19.5 6L19.5 11.5Q19.5 17.5 12 21Q4.5 17.5 4.5 11.5L4.5 6Z", ["film"] = "M4 5L20 5L20 19L4 19ZM8 5L8 19M16 5L16 19M4 9.7L8 9.7M4 14.3L8 14.3M16 9.7L20 9.7M16 14.3L20 14.3", ["warn"] = "M12 4L21 20L3 20ZM12 10L12 14.5M12 17L12 17.6", ["info"] = "O12 12 8.5M12 11L12 16.5M12 7.6L12 8.2", ["wave"] = "M3 12L6 12L8.5 5L12 19L15.5 5L18 12L21 12", ["map"] = "M3 6L9 4L15 6L21 4L21 18L15 20L9 18L3 20ZM9 4L9 18M15 6L15 20",
        };

        readonly string path;
        public Color tint = Color.clear;       // clear = use the text colour

        public Icon(string name, float size = 16)
        {
            Paths.TryGetValue(name, out path);
            pickingMode = PickingMode.Ignore;
            AddToClassList("icon");
            style.width = size; style.height = size;
            generateVisualContent += Draw;
        }

        public static bool Has(string name) => Paths.ContainsKey(name);

        void Draw(MeshGenerationContext ctx)
        {
            if (path == null) return;
            var r = contentRect;
            if (r.width < 2) return;
            var p = ctx.painter2D;
            float k = r.width / 24f;
            var c = tint.a > 0 ? tint : resolvedStyle.color;
            p.strokeColor = c; p.fillColor = c;
            p.lineWidth = Mathf.Max(1.1f, 1.9f * k); p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            bool open = false;
            void Begin() { if (!open) { p.BeginPath(); open = true; } }
            int i = 0;
            float Next()
            {
                while (i < path.Length && path[i] == ' ') i++;
                int s = i;
                while (i < path.Length && (char.IsDigit(path[i]) || path[i] == '.' || path[i] == '-')) i++;
                return float.Parse(path.Substring(s, i - s), CultureInfo.InvariantCulture) * k;
            }
            Vector2 Point() { float x = Next(); return new Vector2(x, Next()); }
            while (i < path.Length)
            {
                char op = path[i++];
                switch (op)
                {
                    case 'M': Begin(); p.MoveTo(Point()); break;
                    case 'L': p.LineTo(Point()); break;
                    case 'Q': { var a = Point(); p.QuadraticCurveTo(a, Point()); break; }
                    case 'O': { Begin(); var o = Point(); float rad = Next(); p.MoveTo(new Vector2(o.x + rad, o.y)); p.Arc(o, rad, new Angle(0, AngleUnit.Degree), new Angle(360, AngleUnit.Degree)); p.ClosePath(); break; }
                    case 'Z': p.ClosePath(); break;
                    case 'F': p.Fill(); open = false; break;
                    case 'S': p.Stroke(); open = false; break;
                }
            }
            if (open) p.Stroke();
        }
    }
}
