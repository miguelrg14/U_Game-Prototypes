// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.RainySunday
{
    /// <summary> A thing to pile up: its outline seen from above, how high and heavy it is, and where its weight sits </summary>
    public class Piece
    {
        public string Name; public Vector2[] Shape; public float High, Kg; public Vector2 Mass, At, Home; public float Turn;

        public List<Vector2> Outline() { var l = new List<Vector2>(Shape.Length); foreach (var p in Shape) l.Add(At + Spin(p, Turn)); return l; }
        public Vector2 Centre => At + Spin(Mass, Turn);
        public static Vector2 Spin(Vector2 p, float degrees) { float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c); }

        static Vector2[] Box(float x, float z) => new[] { new Vector2(-x, -z) / 2f, new Vector2(x, -z) / 2f, new Vector2(x, z) / 2f, new Vector2(-x, z) / 2f };
        static Vector2[] Eight(float d) { var a = new Vector2[8]; for (int i = 0; i < 8; i++) a[i] = Spin(new Vector2(d / 2f / Mathf.Cos(Mathf.PI / 8f), 0f), i * 45f + 22.5f); return a; }

        public static List<Piece> All() => new List<Piece> {
            new Piece { Name = "dictionary", Shape = Box(.26f, .19f), High = .07f, Kg = 1.4f }, new Piece { Name = "biscuit tin", Shape = Box(.20f, .20f), High = .09f, Kg = .5f },
            new Piece { Name = "shoe box", Shape = Box(.30f, .18f), High = .11f, Kg = .4f, Mass = new Vector2(.05f, 0f) }, new Piece { Name = "flour jar", Shape = Eight(.11f), High = .17f, Kg = .9f },
            new Piece { Name = "toy drum", Shape = Eight(.22f), High = .12f, Kg = .5f }, new Piece { Name = "cereal box", Shape = Box(.07f, .19f), High = .27f, Kg = .35f },
            new Piece { Name = "frying pan", Shape = Box(.24f, .24f), High = .06f, Kg = .8f, Mass = new Vector2(.06f, 0f) } };
    }

    /// <summary> One column of things with flat contacts: it stands while the weight above each contact lies over it </summary>
    public static class Statics
    {
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        /// <summary> What two convex outlines, both counterclockwise, have in common (Sutherland and Hodgman) </summary>
        public static List<Vector2> Overlap(IList<Vector2> a, IList<Vector2> b)
        {
            var poly = new List<Vector2>(a);
            for (int e = 0; e < b.Count && poly.Count > 0; e++)
            {
                Vector2 p = b[e], way = b[(e + 1) % b.Count] - p; var next = new List<Vector2>();
                for (int i = 0; i < poly.Count; i++)
                {
                    Vector2 s = poly[i], t = poly[(i + 1) % poly.Count]; float ds = Cross(way, s - p), dt = Cross(way, t - p);
                    if (ds >= 0f) next.Add(s);
                    if (ds >= 0f != dt >= 0f) next.Add(Vector2.Lerp(s, t, ds / (ds - dt)));
                }
                poly = next;
            }
            return poly;
        }

        /// <summary> Distance from a point to the nearest edge, positive inside </summary>
        public static float Inside(Vector2 p, IList<Vector2> poly) => Inside(p, poly, out _, out _);

        public static float Inside(Vector2 p, IList<Vector2> poly, out Vector2 from, out Vector2 to)
        {
            float least = float.MaxValue; from = to = Vector2.zero;
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Count], way = b - a; float l = way.magnitude;
                if (l < 1e-5f) continue;
                float d = Cross(way, p - a) / l; if (d < least) { least = d; from = a; to = b; }
            }
            return least == float.MaxValue ? -1f : least;
        }

        /// <summary> The contact that is nearest to giving way: its level and how far inside the weight is. Level 0 is on the table </summary>
        public static (int level, float margin) Weakest(IList<Piece> pile)
        {
            int worst = -1; float least = float.MaxValue;
            for (int i = 0; i < pile.Count; i++)
            {
                var contact = i == 0 ? pile[0].Outline() : Overlap(pile[i].Outline(), pile[i - 1].Outline());
                var sum = Vector2.zero; float kg = 0f;
                for (int k = i; k < pile.Count; k++) { sum += pile[k].Centre * pile[k].Kg; kg += pile[k].Kg; }
                float m = contact.Count < 3 ? -1f : Inside(sum / kg, contact);
                if (m < least) { least = m; worst = i; }
            }
            return (worst, least);
        }
    }
}
