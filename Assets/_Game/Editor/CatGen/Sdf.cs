using UnityEngine;

namespace PB.Editor.CatGen
{
    /// <summary>Signed distance primitives (negative inside). All lengths in cell units.</summary>
    public static class Sdf
    {
        public static float RoundedBox(Vector3 p, Vector3 c, Vector3 halfExtents, float radius)
        {
            Vector3 q = new Vector3(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y), Mathf.Abs(p.z - c.z))
                        - (halfExtents - new Vector3(radius, radius, radius));
            Vector3 m = new Vector3(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f), Mathf.Max(q.z, 0f));
            return m.magnitude + Mathf.Min(Mathf.Max(q.x, Mathf.Max(q.y, q.z)), 0f) - radius;
        }

        /// <summary>Vertical cylinder (axis Y) with rounded edges.</summary>
        public static float RoundedCylinder(Vector3 p, Vector3 c, float radius, float halfHeight, float round)
        {
            float dx = new Vector2(p.x - c.x, p.z - c.z).magnitude - (radius - round);
            float dy = Mathf.Abs(p.y - c.y) - (halfHeight - round);
            return new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0f) - round;
        }

        /// <summary>Torus lying flat (axis Y): major radius R, tube radius r.</summary>
        public static float Torus(Vector3 p, Vector3 c, float R, float r)
        {
            float qx = new Vector2(p.x - c.x, p.z - c.z).magnitude - R;
            return new Vector2(qx, p.y - c.y).magnitude - r;
        }

        public static float Sphere(Vector3 p, Vector3 c, float r) => (p - c).magnitude - r;

        /// <summary>Approximate ellipsoid distance (iq).</summary>
        public static float Ellipsoid(Vector3 p, Vector3 c, Vector3 r)
        {
            Vector3 d = p - c;
            float k0 = new Vector3(d.x / r.x, d.y / r.y, d.z / r.z).magnitude;
            float k1 = new Vector3(d.x / (r.x * r.x), d.y / (r.y * r.y), d.z / (r.z * r.z)).magnitude;
            if (k1 < 1e-6f) return -Mathf.Min(r.x, Mathf.Min(r.y, r.z));
            return k0 * (k0 - 1f) / k1;
        }

        /// <summary>Cone with rounded ends along +Y from origin: base radius r1 at y=0, tip radius r2 at y=h (iq).</summary>
        public static float RoundCone(Vector3 p, float r1, float r2, float h)
        {
            float b = (r1 - r2) / h;
            float a = Mathf.Sqrt(1f - b * b);
            float qx = new Vector2(p.x, p.z).magnitude, qy = p.y;
            float k = qx * -b + qy * a;
            if (k < 0f) return new Vector2(qx, qy).magnitude - r1;
            if (k > a * h) return new Vector2(qx, qy - h).magnitude - r2;
            return qx * a + qy * b - r1;
        }

        /// <summary>Polynomial smooth minimum: a union that blends over a width k.</summary>
        public static float SmoothMin(float a, float b, float k)
        {
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        public static Vector3 Gradient(System.Func<Vector3, float> f, Vector3 p, float e = 0.01f)
        {
            return new Vector3(
                f(new Vector3(p.x + e, p.y, p.z)) - f(new Vector3(p.x - e, p.y, p.z)),
                f(new Vector3(p.x, p.y + e, p.z)) - f(new Vector3(p.x, p.y - e, p.z)),
                f(new Vector3(p.x, p.y, p.z + e)) - f(new Vector3(p.x, p.y, p.z - e)));
        }
    }
}
