using System;
using System.Collections.Generic;

// A copy of Ancient Empires' tools/purelogic/UnityStubs.cs (the same owner): just enough of UnityEngine for the shared controls (Runtime/Controls) to run outside the editor.
// Semantics follow Unity (RoundToInt is half-to-even, Approximately uses Unity's tolerance, Random is seedable). Add what a file of yours needs here
// (in this file); anything that touches scenes, components or rendering is not pure and does not belong in the harness.
namespace UnityEngine
{
    public static class Mathf
    {
        public const float PI = (float)Math.PI;
        public const float Infinity = float.PositiveInfinity;
        public const float NegativeInfinity = float.NegativeInfinity;
        public const float Deg2Rad = PI * 2f / 360f;
        public const float Rad2Deg = 1f / Deg2Rad;
        public static readonly float Epsilon = 1.17549435E-38f;

        public static float Sin(float f) => (float)Math.Sin(f);
        public static float Cos(float f) => (float)Math.Cos(f);
        public static float Tan(float f) => (float)Math.Tan(f);
        public static float Asin(float f) => (float)Math.Asin(f);
        public static float Acos(float f) => (float)Math.Acos(f);
        public static float Atan(float f) => (float)Math.Atan(f);
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);
        public static float Sqrt(float f) => (float)Math.Sqrt(f);
        public static float Abs(float f) => Math.Abs(f);
        public static int Abs(int v) => Math.Abs(v);
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Min(params float[] v) { if (v.Length == 0) return 0f; float m = v[0]; for (int i = 1; i < v.Length; i++) if (v[i] < m) m = v[i]; return m; }
        public static int Min(params int[] v) { if (v.Length == 0) return 0; int m = v[0]; for (int i = 1; i < v.Length; i++) if (v[i] < m) m = v[i]; return m; }
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Max(params float[] v) { if (v.Length == 0) return 0f; float m = v[0]; for (int i = 1; i < v.Length; i++) if (v[i] > m) m = v[i]; return m; }
        public static int Max(params int[] v) { if (v.Length == 0) return 0; int m = v[0]; for (int i = 1; i < v.Length; i++) if (v[i] > m) m = v[i]; return m; }
        public static float Pow(float f, float p) => (float)Math.Pow(f, p);
        public static float Exp(float p) => (float)Math.Exp(p);
        public static float Log(float f, float p) => (float)Math.Log(f, p);
        public static float Log(float f) => (float)Math.Log(f);
        public static float Log10(float f) => (float)Math.Log10(f);
        public static float Ceil(float f) => (float)Math.Ceiling(f);
        public static float Floor(float f) => (float)Math.Floor(f);
        public static float Round(float f) => (float)Math.Round(f);          // (half to even, as Unity)
        public static int CeilToInt(float f) => (int)Math.Ceiling(f);
        public static int FloorToInt(float f) => (int)Math.Floor(f);
        public static int RoundToInt(float f) => (int)Math.Round(f);          // (half to even, as Unity: 0.5 -> 0, 1.5 -> 2, 2.5 -> 2)
        public static float Sign(float f) => f >= 0f ? 1f : -1f;
        public static float Clamp(float value, float min, float max) { if (value < min) value = min; else if (value > max) value = max; return value; }
        public static int Clamp(int value, int min, int max) { if (value < min) value = min; else if (value > max) value = max; return value; }
        public static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float LerpAngle(float a, float b, float t) { float d = Repeat(b - a, 360f); if (d > 180f) d -= 360f; return a + d * Clamp01(t); }
        public static float MoveTowards(float current, float target, float maxDelta) => Abs(target - current) <= maxDelta ? target : current + Sign(target - current) * maxDelta;
        public static float MoveTowardsAngle(float current, float target, float maxDelta) { float d = DeltaAngle(current, target); if (-maxDelta < d && d < maxDelta) return target; target = current + d; return MoveTowards(current, target, maxDelta); }
        // (Unity's own sums, so a shared rule gives the same numbers here as in the engine)
        public static float SmoothDamp(float current, float target, ref float currentVelocity, float smoothTime, float maxSpeed, float deltaTime)
        {
            smoothTime = Max(0.0001f, smoothTime);
            float omega = 2f / smoothTime, x = omega * deltaTime, exp = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);
            float change = current - target, original = target, maxChange = maxSpeed * smoothTime;
            change = Clamp(change, -maxChange, maxChange);
            target = current - change;
            float temp = (currentVelocity + omega * change) * deltaTime;
            currentVelocity = (currentVelocity - omega * temp) * exp;
            float output = target + (change + temp) * exp;
            if (original - current > 0f == output > original) { output = original; currentVelocity = (output - original) / deltaTime; }
            return output;
        }
        public static float DeltaAngle(float current, float target) { float d = Repeat(target - current, 360f); if (d > 180f) d -= 360f; return d; }
        public static float Repeat(float t, float length) => Clamp(t - Floor(t / length) * length, 0f, length);
        public static float PingPong(float t, float length) { t = Repeat(t, length * 2f); return length - Abs(t - length); }
        public static float InverseLerp(float a, float b, float value) => a != b ? Clamp01((value - a) / (b - a)) : 0f;
        public static float SmoothStep(float from, float to, float t) { t = Clamp01(t); t = -2f * t * t * t + 3f * t * t; return to * t + from * (1f - t); }
        public static bool Approximately(float a, float b) => Abs(b - a) < Max(0.000001f * Max(Abs(a), Abs(b)), Epsilon * 8f);
        public static bool IsPowerOfTwo(int value) => value > 0 && (value & (value - 1)) == 0;
        public static int NextPowerOfTwo(int value) { int v = 1; while (v < value) v <<= 1; return v; }
        public static int ClosestPowerOfTwo(int value) { int n = NextPowerOfTwo(value), p = n >> 1; return value - p < n - value ? p : n; }
    }

    [Serializable]
    // Unity's Rect (a screen rectangle; y grows down in the IMGUI, but the arithmetic is the same either way): Contains is half-open, Overlaps is strict, as in the engine.
    public struct Rect : IEquatable<Rect>
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public Rect(Vector2 position, Vector2 size) { x = position.x; y = position.y; width = size.x; height = size.y; }
        public Vector2 position { get => new Vector2(x, y); set { x = value.x; y = value.y; } }
        public Vector2 size { get => new Vector2(width, height); set { width = value.x; height = value.y; } }
        public Vector2 center { get => new Vector2(x + width / 2f, y + height / 2f); set { x = value.x - width / 2f; y = value.y - height / 2f; } }
        public Vector2 min { get => new Vector2(xMin, yMin); set { xMin = value.x; yMin = value.y; } }
        public Vector2 max { get => new Vector2(xMax, yMax); set { xMax = value.x; yMax = value.y; } }
        public float xMin { get => x; set { float m = xMax; x = value; width = m - x; } }
        public float yMin { get => y; set { float m = yMax; y = value; height = m - y; } }
        public float xMax { get => width + x; set => width = value - x; }
        public float yMax { get => height + y; set => height = value - y; }
        public bool Contains(Vector2 point) => point.x >= xMin && point.x < xMax && point.y >= yMin && point.y < yMax;
        public bool Contains(Vector3 point) => point.x >= xMin && point.x < xMax && point.y >= yMin && point.y < yMax;
        public bool Overlaps(Rect other) => other.xMax > xMin && other.xMin < xMax && other.yMax > yMin && other.yMin < yMax;
        public static bool operator ==(Rect a, Rect b) => a.x == b.x && a.y == b.y && a.width == b.width && a.height == b.height;
        public static bool operator !=(Rect a, Rect b) => !(a == b);
        public bool Equals(Rect o) => this == o;
        public override bool Equals(object o) => o is Rect r && this == r;
        public override int GetHashCode() => HashCode.Combine(x, y, width, height);
        public override string ToString() => $"(x:{x:F2}, y:{y:F2}, width:{width:F2}, height:{height:F2})";
    }

    public struct Vector2 : IEquatable<Vector2>
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0f, 0f);
        public static Vector2 one => new Vector2(1f, 1f);
        public static Vector2 up => new Vector2(0f, 1f);
        public static Vector2 down => new Vector2(0f, -1f);
        public static Vector2 left => new Vector2(-1f, 0f);
        public static Vector2 right => new Vector2(1f, 0f);
        public float this[int i] { get => i == 0 ? x : y; set { if (i == 0) x = value; else y = value; } }
        public float sqrMagnitude => x * x + y * y;
        public float magnitude => Mathf.Sqrt(sqrMagnitude);
        public Vector2 normalized { get { float m = magnitude; return m > 1E-05f ? new Vector2(x / m, y / m) : zero; } }
        public void Normalize() { this = normalized; }
        public void Set(float nx, float ny) { x = nx; y = ny; }
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static float Angle(Vector2 from, Vector2 to) { float d = Mathf.Sqrt(from.sqrMagnitude * to.sqrMagnitude); if (d < 1E-15f) return 0f; return Mathf.Acos(Mathf.Clamp(Dot(from, to) / d, -1f, 1f)) * Mathf.Rad2Deg; }
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { t = Mathf.Clamp01(t); return new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t); }
        public static Vector2 LerpUnclamped(Vector2 a, Vector2 b, float t) => new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
        public static Vector2 MoveTowards(Vector2 current, Vector2 target, float maxDelta) { var d = target - current; float m = d.magnitude; return m <= maxDelta || m == 0f ? target : current + d / m * maxDelta; }
        public static Vector2 ClampMagnitude(Vector2 v, float maxLength) => v.sqrMagnitude > maxLength * maxLength ? v.normalized * maxLength : v;
        public static Vector2 Min(Vector2 a, Vector2 b) => new Vector2(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y));
        public static Vector2 Max(Vector2 a, Vector2 b) => new Vector2(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static Vector2 operator *(Vector2 a, float d) => new Vector2(a.x * d, a.y * d);
        public static Vector2 operator *(float d, Vector2 a) => new Vector2(a.x * d, a.y * d);
        public static Vector2 operator /(Vector2 a, float d) => new Vector2(a.x / d, a.y / d);
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 9.99999944E-11f;          // (Unity's approximate equality)
        public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0f);
        public bool Equals(Vector2 o) => x == o.x && y == o.y;
        public override bool Equals(object o) => o is Vector2 v && Equals(v);
        public override int GetHashCode() => x.GetHashCode() ^ (y.GetHashCode() << 2);
        public override string ToString() => $"({x:F1}, {y:F1})";
    }

    [Serializable]
    public struct Vector3 : IEquatable<Vector3>
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; z = 0f; }
        public static Vector3 zero => new Vector3(0f, 0f, 0f);
        public static Vector3 one => new Vector3(1f, 1f, 1f);
        public static Vector3 up => new Vector3(0f, 1f, 0f);
        public static Vector3 down => new Vector3(0f, -1f, 0f);
        public static Vector3 left => new Vector3(-1f, 0f, 0f);
        public static Vector3 right => new Vector3(1f, 0f, 0f);
        public static Vector3 forward => new Vector3(0f, 0f, 1f);
        public static Vector3 back => new Vector3(0f, 0f, -1f);
        public float this[int i] { get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => Mathf.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1E-05f ? new Vector3(x / m, y / m, z / m) : zero; } }
        public void Normalize() { this = normalized; }
        public void Set(float nx, float ny, float nz) { x = nx; y = ny; z = nz; }
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Angle(Vector3 from, Vector3 to) { float d = Mathf.Sqrt(from.sqrMagnitude * to.sqrMagnitude); if (d < 1E-15f) return 0f; return Mathf.Acos(Mathf.Clamp(Dot(from, to) / d, -1f, 1f)) * Mathf.Rad2Deg; }
        public static float SignedAngle(Vector3 from, Vector3 to, Vector3 axis) { float u = Angle(from, to); float cx = from.y * to.z - from.z * to.y, cy = from.z * to.x - from.x * to.z, cz = from.x * to.y - from.y * to.x; return u * Mathf.Sign(axis.x * cx + axis.y * cy + axis.z * cz); }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); return new Vector3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t); }
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => new Vector3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
        public static Vector3 MoveTowards(Vector3 current, Vector3 target, float maxDelta) { var d = target - current; float m = d.magnitude; return m <= maxDelta || m == 0f ? target : current + d / m * maxDelta; }
        public static Vector3 ClampMagnitude(Vector3 v, float maxLength) => v.sqrMagnitude > maxLength * maxLength ? v.normalized * maxLength : v;
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) { float s = Dot(n, n); if (s < Mathf.Epsilon) return v; float k = Dot(v, n) / s; return new Vector3(v.x - n.x * k, v.y - n.y * k, v.z - n.z * k); }
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), Mathf.Max(a.z, b.z));
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator *(float d, Vector3 a) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator /(Vector3 a, float d) => new Vector3(a.x / d, a.y / d, a.z / d);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 9.99999944E-11f;          // (Unity's approximate equality)
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public bool Equals(Vector3 o) => x == o.x && y == o.y && z == o.z;
        public override bool Equals(object o) => o is Vector3 v && Equals(v);
        public override int GetHashCode() => x.GetHashCode() ^ (y.GetHashCode() << 2) ^ (z.GetHashCode() >> 2);
        public override string ToString() => $"({x:F1}, {y:F1}, {z:F1})";
    }

    [Serializable]
    public struct Vector2Int : IEquatable<Vector2Int>
    {
        public int x, y;
        public Vector2Int(int x, int y) { this.x = x; this.y = y; }
        public static Vector2Int zero => new Vector2Int(0, 0);
        public static Vector2Int one => new Vector2Int(1, 1);
        public static Vector2Int operator +(Vector2Int a, Vector2Int b) => new Vector2Int(a.x + b.x, a.y + b.y);
        public static Vector2Int operator -(Vector2Int a, Vector2Int b) => new Vector2Int(a.x - b.x, a.y - b.y);
        public static bool operator ==(Vector2Int a, Vector2Int b) => a.x == b.x && a.y == b.y;
        public static bool operator !=(Vector2Int a, Vector2Int b) => !(a == b);
        public bool Equals(Vector2Int o) => x == o.x && y == o.y;
        public override bool Equals(object o) => o is Vector2Int v && Equals(v);
        public override int GetHashCode() => x * 23 ^ y;
        public override string ToString() => $"({x}, {y})";
    }

    [Serializable]
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1f; }
        public static Color white => new Color(1f, 1f, 1f, 1f);
        public static Color black => new Color(0f, 0f, 0f, 1f);
        public static Color clear => new Color(0f, 0f, 0f, 0f);
        public static Color gray => new Color(0.5f, 0.5f, 0.5f, 1f);
        public static Color grey => gray;
        public static Color red => new Color(1f, 0f, 0f, 1f);
        public static Color green => new Color(0f, 1f, 0f, 1f);
        public static Color blue => new Color(0f, 0f, 1f, 1f);
        public static Color yellow => new Color(1f, 0.92f, 0.016f, 1f);
        public static bool operator ==(Color x, Color y) { float dr = x.r - y.r, dg = x.g - y.g, db = x.b - y.b, da = x.a - y.a; return dr * dr + dg * dg + db * db + da * da < 9.99999944E-11f; }          // (the engine's: nearly equal)
        public static bool operator !=(Color x, Color y) => !(x == y);
        public override bool Equals(object o) => o is Color c && r == c.r && g == c.g && b == c.b && a == c.a;
        public override int GetHashCode() => r.GetHashCode() ^ (g.GetHashCode() << 2) ^ (b.GetHashCode() >> 2) ^ (a.GetHashCode() >> 1);
        public static Color operator *(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a * f);
        public static Color operator *(float f, Color c) => new Color(c.r * f, c.g * f, c.b * f, c.a * f);
        public static Color operator *(Color x, Color y) => new Color(x.r * y.r, x.g * y.g, x.b * y.b, x.a * y.a);
        public static Color operator +(Color x, Color y) => new Color(x.r + y.r, x.g + y.g, x.b + y.b, x.a + y.a);
        public static Color operator -(Color x, Color y) => new Color(x.r - y.r, x.g - y.g, x.b - y.b, x.a - y.a);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
    }

    public static class Debug
    {
        public static bool Quiet = true;          // set false in an area to see the game files' own Debug.Log lines
        public static bool isDebugBuild => false;
        public static readonly List<string> Logged = new List<string>();          // everything logged, for a Check on a warning or an error
        public static void Log(object m) { Logged.Add("log: " + m); if (!Quiet) Console.WriteLine("[log] " + m); }
        public static void LogWarning(object m) { Logged.Add("warning: " + m); if (!Quiet) Console.WriteLine("[warning] " + m); }
        public static void LogError(object m) { Logged.Add("error: " + m); if (!Quiet) Console.WriteLine("[error] " + m); }
        public static void LogFormat(string f, params object[] a) => Log(string.Format(f, a));
        public static void LogException(Exception e) => LogError(e);
        public static void Assert(bool c) { if (!c) LogError("Assertion failed"); }
        public static void Assert(bool c, object m) { if (!c) LogError("Assertion failed: " + m); }
    }

    public static class Random
    {
        static System.Random rng = new System.Random(12345);
        public static void InitState(int seed) { rng = new System.Random(seed); }
        public static float value => (float)rng.NextDouble();
        public static float Range(float min, float max) => min + (max - min) * (float)rng.NextDouble();
        public static int Range(int min, int maxExclusive) => rng.Next(min, maxExclusive);
    }

    public static class Time
    {
        public static float time, deltaTime = 0.02f, unscaledTime, unscaledDeltaTime = 0.02f, timeScale = 1f, fixedDeltaTime = 0.02f;
        public static int frameCount;
    }

    [Flags] public enum HideFlags { None = 0, HideInHierarchy = 1, HideInInspector = 2, DontSaveInEditor = 4, NotEditable = 8, DontSaveInBuild = 16, DontUnloadUnusedAsset = 32, DontSave = 52, HideAndDontSave = 61 }

    public class Object
    {
        public string name { get; set; } = ""; public HideFlags hideFlags { get; set; }          // (properties, as in the engine: a dump of an object's public FIELDS does not list them)
        public static void DestroyImmediate(Object o) { }
        public static void Destroy(Object o) { }

        // Instantiate with the engine's rule for a ScriptableObject: a copy of what Unity SERIALIZES (public or [SerializeField] fields that are not [NonSerialized], of a type it can
        // write), nothing else. Arrays and lists are copied, a [Serializable] class is copied (and a null one becomes a default object, as Unity does), a reference to another
        // UnityEngine.Object is kept, a field Unity cannot write (a dictionary, a delegate, a plain class) is left at the new object's default. The name gets "(Clone)".
        public static T Instantiate<T>(T original) where T : Object
        {
            var copy = (T)Activator.CreateInstance(original.GetType());
            FillNullClasses(original);          // (the engine serializes the ORIGINAL to copy it, and that gives the original itself a default object where a [Serializable] class field was null: the buildings golden has the gate's `consumes` so, since the 4 m gate is copied from it)
            CopySerialized(original, copy, 0);
            copy.name = original.name + "(Clone)"; copy.hideFlags = original.hideFlags;
            return copy;
        }

        // A copy of a [Serializable] object by the same rule (what JsonUtility's round trip gives).
        public static object SerializedCopy(object o) { var c = Activator.CreateInstance(o.GetType()); CopySerialized(o, c, 0); return c; }

        static void FillNullClasses(object o)
        {
            for (var t = o.GetType(); t != null && t != typeof(Object) && t != typeof(object); t = t.BaseType)
                foreach (var f in t.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly))
                {
                    var ft = f.FieldType;
                    if (f.IsInitOnly || f.IsLiteral || f.IsNotSerialized || (!f.IsPublic && !f.IsDefined(typeof(SerializeField), false))) continue;
                    if (ft.IsValueType || ft == typeof(string) || ft.IsArray || ft.IsGenericType || typeof(Object).IsAssignableFrom(ft) || !Writes(ft)) continue;
                    if (f.GetValue(o) == null) f.SetValue(o, Activator.CreateInstance(ft));
                }
        }

        static bool Writes(Type t)
        {
            if (t.IsPrimitive || t.IsEnum || t == typeof(string)) return true;
            if (typeof(Object).IsAssignableFrom(t)) return true;
            if (t.IsArray) return t.GetArrayRank() == 1 && !t.GetElementType().IsArray && Writes(t.GetElementType());
            if (t.IsGenericType) return t.GetGenericTypeDefinition() == typeof(List<>) && Writes(t.GetGenericArguments()[0]);
            if (t.Namespace == "UnityEngine") return t.IsValueType;          // (the vectors, Color)
            return t.IsDefined(typeof(SerializableAttribute), false) && !t.IsAbstract;
        }

        static object CopyValue(object v, Type t, int depth)
        {
            if (t.IsPrimitive || t.IsEnum) return v;
            if (t == typeof(string)) return v ?? "";          // (Unity writes a null string as an empty one)
            if (typeof(Object).IsAssignableFrom(t)) return v;
            if (t.IsArray)
            {
                var et = t.GetElementType(); var src = (Array)v; var dst = Array.CreateInstance(et, src == null ? 0 : src.Length);
                for (int i = 0; i < dst.Length; i++) dst.SetValue(CopyValue(src.GetValue(i), et, depth + 1), i);
                return dst;
            }
            if (t.IsGenericType)
            {
                var et = t.GetGenericArguments()[0]; var dst = (System.Collections.IList)Activator.CreateInstance(t);
                if (v != null) foreach (var x in (System.Collections.IEnumerable)v) dst.Add(CopyValue(x, et, depth + 1));
                return dst;
            }
            if (t.IsValueType && t.Namespace == "UnityEngine") return v;
            if (depth > 9) return null;          // (Unity stops at ten levels)
            var o = Activator.CreateInstance(t);
            if (v != null) CopySerialized(v, o, depth + 1);
            return o;
        }

        static void CopySerialized(object from, object to, int depth)
        {
            for (var t = from.GetType(); t != null && t != typeof(Object) && t != typeof(object); t = t.BaseType)
                foreach (var f in t.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly))
                {
                    if (f.IsInitOnly || f.IsLiteral || f.IsNotSerialized) continue;
                    if (!f.IsPublic && !f.IsDefined(typeof(SerializeField), false)) continue;
                    if (!Writes(f.FieldType)) continue;
                    f.SetValue(to, CopyValue(f.GetValue(from), f.FieldType, depth));
                }
        }
    }
    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : ScriptableObject, new() => new T(); }

    // A text file under Assets/_Project/Resources, read from the tree's disk (Resources.Load<TextAsset>("Peoples/rome/units") is `Resources/Peoples/rome/units.json`, .txt or .csv).
    public sealed class TextAsset : Object { public string text; public byte[] bytes; public override string ToString() => text; }
    public static class Resources
    {
        public static T Load<T>(string path) where T : Object
        {
            if (typeof(T) != typeof(TextAsset)) return null;          // (art: not in this suite)
            foreach (var ext in new[] { ".json", ".txt", ".csv", ".bytes", ".xml" })
            {
                string f = System.IO.Path.Combine((Environment.GetEnvironmentVariable("SAECULA_ROOT") ?? "."), "Assets/_Project/Resources", path + ext);
                string core = Environment.GetEnvironmentVariable("SAECULA_CORE_DIR");          // the Saecula Core package's Resources too (run.sh sets it), as Unity merges every package's
                if (!System.IO.File.Exists(f) && !string.IsNullOrEmpty(core)) f = System.IO.Path.Combine(core, "Runtime/Resources", path + ext);
                if (System.IO.File.Exists(f)) return (T)(Object)new TextAsset { name = System.IO.Path.GetFileName(path), text = ext == ".bytes" ? "" : System.IO.File.ReadAllText(f), bytes = System.IO.File.ReadAllBytes(f) };
            }
            return null;
        }
        public static T[] LoadAll<T>(string folder) where T : Object => new T[0];          // (folders of art or data: not read in this suite)
    }

    [AttributeUsage(AttributeTargets.Class)] public sealed class CreateAssetMenuAttribute : Attribute { public string menuName, fileName; public int order; }
    [AttributeUsage(AttributeTargets.Field)] public sealed class TextAreaAttribute : Attribute { public TextAreaAttribute() { } public TextAreaAttribute(int min, int max) { } }
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public sealed class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public sealed class HideInInspector : Attribute { }
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public sealed class HeaderAttribute : Attribute { public HeaderAttribute(string h) { } }
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string t) { } }
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }

    // PlayerPrefs in memory: empty at the start of every run (a check that needs a key sets it; nothing of the machine's real prefs is read or written).
    public static class PlayerPrefs
    {
        static readonly Dictionary<string, object> store = new Dictionary<string, object>();
        public static bool HasKey(string key) => store.ContainsKey(key);
        public static int GetInt(string key, int defaultValue = 0) => store.TryGetValue(key, out var v) && v is int i ? i : defaultValue;
        public static float GetFloat(string key, float defaultValue = 0f) => store.TryGetValue(key, out var v) && v is float f ? f : defaultValue;
        public static string GetString(string key, string defaultValue = "") => store.TryGetValue(key, out var v) && v is string t ? t : defaultValue;
        public static void SetInt(string key, int value) { store[key] = value; }
        public static void SetFloat(string key, float value) { store[key] = value; }
        public static void SetString(string key, string value) { store[key] = value; }
        public static void DeleteKey(string key) { store.Remove(key); }
        public static void DeleteAll() { store.Clear(); }
        public static void Save() { }
    }
    // The harness is "a batch run that is not playing": code that asks keeps to its defaults.
    public enum RuntimePlatform { OSXEditor = 0, OSXPlayer = 1, WindowsPlayer = 2, WindowsEditor = 7, LinuxPlayer = 13, LinuxEditor = 16 }

    public static class Application
    {
        public static RuntimePlatform platform => RuntimePlatform.LinuxPlayer;
        public static bool isBatchMode => true;
        public static bool isPlaying => false;
        public static bool isEditor => false;
        public static string version => "0.0.0-purelogic";
        public static string dataPath => System.IO.Path.Combine((Environment.GetEnvironmentVariable("SAECULA_ROOT") ?? "."), "Assets");
        public static string persistentDataPath => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "purelogic-persistent");
        public static string temporaryCachePath => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "purelogic-cache");
    }
    // JsonUtility is the engine's: code that reaches it is not pure (it throws here, so a check that wanders into it fails loudly).
    // JsonUtility: only the COPY idiom `FromJson<T>(ToJson(x))` (a copy of what Unity serializes, by Object's rule above: a null string comes back empty, a field Unity
    // does not write comes back at its default). ToJson hands out a ticket for the object, not JSON text; anything else (real text in or out) is refused.
    public static class JsonUtility
    {
        const string Ticket = "\u0001purelogic-copy:";
        static readonly Dictionary<string, object> held = new Dictionary<string, object>();
        public static string ToJson(object o, bool pretty = false)
        {
            if (o == null) throw new NotSupportedException("JsonUtility.ToJson(null) is not in the pure-logic suite");
            string t = Ticket + held.Count; held[t] = Object.SerializedCopy(o); return t;
        }
        public static T FromJson<T>(string json)
        {
            if (json == null || !held.TryGetValue(json, out var o) || !(o is T)) throw new NotSupportedException("JsonUtility reads no JSON text in the pure-logic suite (only FromJson<T>(ToJson(x)), the copy)");
            return (T)Object.SerializedCopy(o);
        }
    }
    public enum FullScreenMode { ExclusiveFullScreen = 0, FullScreenWindow = 1, MaximizedWindow = 2, Windowed = 3 }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }
    [AttributeUsage(AttributeTargets.Method)] public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute() { } public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
}

// Namespaces the pure files name in a `using` although nothing of theirs is used once the engine files are left out.
namespace Ancient.Core { }
