using System.Collections.Generic;
using UnityEngine;

namespace FogCity
{
    internal sealed class FogCityFoldouts : MonoBehaviour
    {
        private const float OpeningRange = 4.55f;
        private const float ClosingRange = 5.85f;
        private const float FoldedAngle = 86f;

        private static readonly Color Ink = Pigment(0x25353e);
        private static readonly Color Cream = Pigment(0xe4d4aa);
        private static readonly Color Moss = Pigment(0x566e61);
        private static readonly Color Sage = Pigment(0x839674);
        private static readonly Color Teal = Pigment(0x40787b);
        private static readonly Color Blue = Pigment(0x659295);
        private static readonly Color BlueShade = Pigment(0x3e566e);
        private static readonly Color Rust = Pigment(0xb36750);
        private static readonly Color Amber = Pigment(0xc99b59);

        private readonly List<Cluster> clusters = new();
        private Mesh[] stock;
        private Material cardMaterial;
        private int previousQuality = -1;
        private bool previousReducedMotion;

        private sealed class Cluster
        {
            public Vector3 Crease;
            public Part[] Cards;
            public bool Raised;
        }

        private sealed class Part
        {
            public Transform Hinge;
            public float Delay;
            public float Amount;
            public float Speed;
            public bool Latched;

            public void Settle(bool open)
            {
                Amount = open ? 1f : 0f;
                Delay = 0f;
                Speed = 0f;
                Latched = open;
                ShowAngle();
            }

            public void Step(bool open, float dt)
            {
                if (Delay > 0f)
                {
                    Delay -= dt;
                    if (Delay >= 0f)
                        return;
                    dt = -Delay;
                }

                float target = open ? 1f : 0f;
                if (Amount == target && Speed == 0f)
                    return;

                int count = Mathf.Max(1, Mathf.CeilToInt(dt * 240f));
                float step = dt / count;
                for (int i = 0; i < count; i++)
                {
                    if (open)
                    {
                        if (Amount >= 1f)
                            Latched = true;
                        float acceleration = Latched
                            ? 570f * (1f - Amount) -
                              (14f + Mathf.Abs(Speed) * 1.4f) * Speed
                            : 113f * (1f - Amount) - 9.2f * Speed;
                        Speed += acceleration * step;
                        Amount += Speed * step;
                    }
                    else
                    {
                        Speed += (-25f * Amount - 7.5f * Speed - 2.3f) * step;
                        Amount += Speed * step;
                        if (Amount <= 0f)
                        {
                            Amount = 0f;
                            Speed = 0f;
                            break;
                        }
                    }
                }

                if (Mathf.Abs(target - Amount) < .002f && Mathf.Abs(Speed) < .032f)
                    Settle(open);
                else
                    ShowAngle();
            }

            private void ShowAngle() =>
                Hinge.localRotation = Quaternion.AngleAxis(FoldedAngle * (1f - Amount), Vector3.right);
        }

        internal static FogCityFoldouts Build(Transform parent, IReadOnlyList<Vector3> spots)
        {
            var root = new GameObject("Paper gardens");
            root.transform.SetParent(parent, false);
            var set = root.AddComponent<FogCityFoldouts>();
            set.CreateStock();
            for (int i = 0; i < spots.Count; i++)
                set.AddCluster(spots[i], i);
            return set;
        }

        internal void Tick(Vector3 position, float dt, bool reducedMotion, int quality)
        {
            dt = Mathf.Clamp(dt, 0f, .08f);
            bool qualityChanged = previousQuality != quality;
            bool motionChanged = previousReducedMotion != reducedMotion;
            previousQuality = quality;
            previousReducedMotion = reducedMotion;

            foreach (Cluster cluster in clusters)
            {
                if (qualityChanged)
                    cluster.Cards[2].Hinge.gameObject.SetActive(quality > 0);

                if (reducedMotion)
                {
                    if (motionChanged)
                    {
                        cluster.Raised = true;
                        foreach (Part card in cluster.Cards)
                            card.Settle(true);
                    }
                    continue;
                }

                Vector3 delta = position - cluster.Crease;
                float range = cluster.Raised ? ClosingRange : OpeningRange;
                bool open = Mathf.Abs(delta.y) < 2.8f && delta.x * delta.x + delta.z * delta.z < range * range;
                if (open != cluster.Raised)
                {
                    cluster.Raised = open;
                    for (int i = 0; i < cluster.Cards.Length; i++)
                    {
                        Part card = cluster.Cards[i];
                        card.Latched = false;
                        int order = open ? i : cluster.Cards.Length - 1 - i;
                        card.Delay = order * .077f;
                    }
                }

                foreach (Part card in cluster.Cards)
                    card.Step(open, dt);
            }
        }

        private void CreateStock()
        {
            var shader = Resources.Load<Shader>("FogCity/FoldoutCardstock");
            cardMaterial = new Material(shader != null ? shader : Shader.Find("Legacy Shaders/Diffuse"))
            {
                name = "Foldout printed cardstock",
                mainTexture = Resources.Load<Texture2D>("FogCity/Cardstock")
            };
            stock = new[]
            {
                Fern(false), Sign(), Wheel(), Rubble(),
                Fern(true), Grass(), Flowers()
            };
        }

        private void AddCluster(Vector3 crease, int seed)
        {
            var random = new System.Random(312211 + seed * 51);
            float yaw = (float)random.NextDouble() * 100f - 50f;
            Vector3 along = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Vector3 across = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            int primary = seed % stock.Length;
            Mesh secondary = stock[primary == 4 || primary == 0 ? 3 : 0];
            Mesh accent = stock[primary == 6 ? 5 : 6];
            var cluster = new Cluster
            {
                Crease = crease,
                Cards = new[]
                {
                    MakePart(stock[primary], crease, yaw, Range(random, .85f, 1.22f)),
                    MakePart(secondary, crease - along * .62f + across * .37f, yaw + 24f, Range(random, .46f, .72f)),
                    MakePart(accent, crease + along * .65f + across * .11f, yaw - 25f, Range(random, .45f, .67f))
                }
            };
            clusters.Add(cluster);
        }

        private Part MakePart(Mesh mesh, Vector3 crease, float yaw, float scale)
        {
            var baseObject = new GameObject(mesh.name);
            baseObject.transform.SetParent(transform, false);
            baseObject.transform.SetPositionAndRotation(crease + Vector3.up * .009f, Quaternion.Euler(0f, yaw, 0f));
            var hinge = new GameObject("Crease").transform;
            hinge.SetParent(baseObject.transform, false);
            hinge.localScale = Vector3.one * scale;
            var filter = hinge.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = hinge.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = cardMaterial;
            var part = new Part { Hinge = hinge };
            part.Settle(false);
            return part;
        }

        private static Mesh Fern(bool russet)
        {
            var cut = new Cut();
            Color leaf = russet ? Rust : Moss;
            Color tip = russet ? Amber : Sage;
            cut.Quad(new(-.055f, 0f), new(.044f, 0f), new(.111f, 1.23f), new(.081f, 1.3f), Moss, .02f);
            for (int i = 0; i < 6; i++)
            {
                float y = .23f + i * .156f;
                float width = .135f - i * .012f;
                float length = .59f - i * .079f;
                float stemX = Mathf.Lerp(-.02f, .10f, y / 1.3f);
                cut.Blade(new(stemX, y), new(stemX - length, y + .17f), width, .046f,
                    Color.Lerp(leaf, tip, i * .12f), -.027f - i * .002f);
                cut.Blade(new(stemX, y + .079f), new(stemX + length * .86f, y + .31f), width * .9f, -.042f,
                    Color.Lerp(leaf, tip, .15f + i * .1f), -.038f - i * .002f);
            }
            cut.Blade(new(.065f, 1.05f), new(.24f, 1.45f), .086f, .022f, tip, -.044f);
            return cut.Build(russet ? "Copper fern" : "Marginal fern");
        }

        private static Mesh Grass()
        {
            var cut = new Cut();
            cut.Blade(new(-.19f, 0f), new(-.69f, .75f), .109f, -.06f, BlueShade, .03f);
            cut.Blade(new(-.20f, 0f), new(-.30f, 1.13f), .095f, .097f, Blue, -.012f);
            cut.Blade(new(-.02f, 0f), new(.16f, 1.27f), .108f, -.067f, Teal, -.025f);
            cut.Blade(new(.12f, 0f), new(.61f, .91f), .118f, .091f, Sage, -.038f);
            cut.Blade(new(.04f, 0f), new(.49f, .58f), .115f, -.038f, BlueShade, -.052f);
            return cut.Build("Blue sedge");
        }

        private static Mesh Sign()
        {
            var cut = new Cut();
            cut.Quad(new(-.071f, 0f), new(.08f, 0f), new(.038f, 1.32f), new(-.077f, 1.38f), Rust, .03f);
            cut.Shape(new[]
            {
                new Vector2(-.67f, .88f), new(-.65f, 1.17f), new(.32f, 1.19f), new(.63f, 1.055f),
                new(.33f, .881f), new(-.37f, .855f)
            }, Amber, -.026f);
            cut.Stroke(new(-.44f, 1.025f), new(.33f, 1.035f), .018f, Ink, -.036f);
            cut.Stroke(new(.21f, 1.092f), new(.34f, 1.035f), .023f, Ink, -.037f);
            cut.Stroke(new(.23f, .968f), new(.34f, 1.032f), .019f, Ink, -.038f);
            cut.Stroke(new(-.54f, 1.108f), new(-.30f, 1.126f), .01f, Cream, -.039f);
            cut.Shape(new[]
            {
                new Vector2(-.33f, .43f), new(-.49f, .56f), new(-.29f, .73f),
                new(.40f, .755f), new(.415f, .48f)
            }, Teal, -.037f);
            cut.Stroke(new(.21f, .63f), new(-.29f, .585f), .022f, Cream, -.047f);
            cut.Disc(new(.08f, .22f), .10f, .082f, 7, BlueShade, -.018f);
            return cut.Build("Painted signpost");
        }

        private static Mesh Wheel()
        {
            var cut = new Cut();
            cut.Quad(new(-.42f, 0f), new(.39f, 0f), new(.29f, .31f), new(-.35f, .27f), BlueShade, .03f);
            Vector2 center = new(.03f, .57f);
            const int teeth = 9;
            var outside = new Vector2[teeth * 4];
            for (int i = 0; i < outside.Length; i++)
            {
                float angle = i * 2f * Mathf.PI / outside.Length;
                float radius = i % 4 == 1 || i % 4 == 2 ? .52f : .407f;
                outside[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }
            cut.Shape(outside, Rust, -.022f, center);
            cut.Disc(center, .333f, .333f, 14, Amber, -.039f);
            cut.Disc(center, .236f, .231f, 11, Teal, -.054f);
            cut.Disc(center, .086f, .089f, 7, Ink, -.07f);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI / 2f + .31f;
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                cut.Stroke(center + direction * .121f, center + direction * .213f, .02f, Sage, -.078f);
            }
            return cut.Build("Salvaged clockwork");
        }

        private static Mesh Rubble()
        {
            var cut = new Cut();
            cut.Shape(new[]
            {
                new Vector2(-.64f, 0f), new(-.83f, .19f), new(-.69f, .49f), new(-.19f, .65f),
                new(.25f, .51f), new(.58f, .21f), new(.53f, 0f)
            }, BlueShade, .029f);
            cut.Quad(new(-.59f, .11f), new(-.48f, .42f), new(-.18f, .56f), new(.18f, .44f),
                Blue, -.018f);
            cut.Shape(new[]
            {
                new Vector2(-.08f, .02f), new(.13f, .29f), new(.59f, .37f), new(.72f, .19f), new(.62f, .02f)
            }, Moss, -.038f);
            cut.Disc(new(.39f, .22f), .032f, .025f, 5, Amber, -.049f);
            cut.Disc(new(.48f, .16f), .024f, .02f, 5, Cream, -.048f);
            cut.Stroke(new(-.18f, .38f), new(-.10f, .49f), .016f, BlueShade, -.045f);
            return cut.Build("Folded shale");
        }

        private static Mesh Flowers()
        {
            var cut = new Cut();
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * .38f;
                float y = i == 1 ? .95f : .64f + i * .04f;
                float depth = .012f - i * .018f;
                cut.Blade(new(x * .33f, 0f), new(x, y), .028f, .029f, Moss, depth);
                cut.Blade(new(x * .56f, .21f), new(x + .16f, .47f), .075f, -.026f, Sage, depth - .006f);
                var center = new Vector2(x, y);
                for (int petal = 0; petal < 5; petal++)
                {
                    float angle = petal * 2f * Mathf.PI / 5f + i * .34f;
                    Vector2 axis = new(Mathf.Cos(angle), Mathf.Sin(angle));
                    cut.Disc(center + axis * .112f, .093f, .107f, 7,
                        petal % 2 == 0 ? Cream : Amber, depth - .012f - petal * .007f);
                }
                cut.Disc(center, .052f, .049f, 7, Rust, depth - .056f);
            }
            return cut.Build("Pressed lampwort");
        }

        private sealed class Cut
        {
            private readonly List<Vector3> vertices = new();
            private readonly List<Vector2> uv = new();
            private readonly List<Color> colours = new();
            private readonly List<int> triangles = new();
            private const float Thickness = .0173f;
            private const float PrintedLine = .008f;
            private const float HingeDepth = .05f;

            public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color fill, float z) =>
                Shape(new[] { a, b, c, d }, fill, z);

            public void Disc(Vector2 center, float x, float y, int steps, Color fill, float z)
            {
                var border = new Vector2[steps];
                for (int i = 0; i < steps; i++)
                {
                    float angle = Mathf.PI * 2f * i / steps;
                    float nick = 1f + Mathf.Sin(i * 12.987f) * .032f;
                    border[i] = center + new Vector2(Mathf.Cos(angle) * x, Mathf.Sin(angle) * y) * nick;
                }
                Shape(border, fill, z, center);
            }

            public void Blade(Vector2 start, Vector2 tip, float width, float bow, Color fill, float z)
            {
                Vector2 axis = tip - start;
                Vector2 side = new Vector2(-axis.y, axis.x).normalized;
                var edge = new Vector2[12];
                edge[0] = start;
                edge[6] = tip;
                for (int i = 1; i <= 5; i++)
                {
                    float t = i / 6f;
                    float wave = Mathf.Sin(t * Mathf.PI);
                    Vector2 spine = start + axis * t + side * bow * wave;
                    float swell = wave * width * (1f + Mathf.Sin(i * 77.1f) * .092f);
                    edge[i] = spine + side * swell;
                    edge[edge.Length - i] = spine - side * swell * .81f;
                }
                Shape(edge, fill, z, start + axis * .49f + side * bow);
                Stroke(start + axis * .12f, start + axis * .75f + side * (bow * .7f),
                    Mathf.Min(width * .205f, .012f), Color.Lerp(fill, Ink, .47f), z - .0015f);
            }

            public void Stroke(Vector2 a, Vector2 b, float width, Color tone, float z)
            {
                Vector2 line = b - a;
                Vector2 edge = new Vector2(-line.y, line.x).normalized * width * .5f;
                int tip = Add(a, z, tone);
                int left = Add(Vector2.Lerp(a, b, .15f) + edge, z, tone);
                int end = Add(b, z, tone);
                int right = Add(Vector2.Lerp(a, b, .74f) - edge, z, tone);
                Tri(tip, left, end);
                Tri(tip, end, right);
            }

            public void Shape(Vector2[] outline, Color fill, float z, Vector2? knownCenter = null)
            {
                float area = 0f;
                Vector2 sum = Vector2.zero;
                for (int i = 0; i < outline.Length; i++)
                {
                    Vector2 a = outline[i];
                    Vector2 b = outline[(i + 1) % outline.Length];
                    area += a.x * b.y - a.y * b.x;
                    sum += a;
                }
                if (area < 0f)
                    System.Array.Reverse(outline);

                Vector2 center = knownCenter ?? sum / outline.Length;
                var inner = new Vector2[outline.Length];
                for (int i = 0; i < inner.Length; i++)
                {
                    Vector2 ray = center - outline[i];
                    inner[i] = outline[i] + ray * Mathf.Min(PrintedLine / Mathf.Max(.001f, ray.magnitude), .12f);
                }

                int frontCenter = Add(center, z, Color.Lerp(fill, Cream, .10f));
                int backCenter = Add(center, z + Thickness, Color.Lerp(fill, Cream, .22f));
                Color edgeInk = Color.Lerp(Ink, fill, .38f);
                Color backInk = Color.Lerp(fill, Ink, .10f);
                int n = outline.Length;
                for (int i = 0; i < n; i++)
                {
                    int next = (i + 1) % n;
                    Color margin = outline[i].y + outline[next].y > center.y * 2f
                        ? Color.Lerp(edgeInk, Cream, .23f)
                        : edgeInk;
                    Color inkA = Color.Lerp(fill, i % 3 == 0 ? Cream : Ink, .17f);
                    Color inkB = Color.Lerp(fill, next % 3 == 0 ? Cream : Ink, .17f);
                    int outerA = Add(outline[i], z, margin);
                    int outerB = Add(outline[next], z, margin);
                    int innerA = Add(inner[i], z, inkA);
                    int innerB = Add(inner[next], z, inkB);
                    Tri(frontCenter, innerB, innerA);
                    Tri(outerA, innerA, innerB);
                    Tri(outerA, innerB, outerB);
                    Tri(backCenter, Add(outline[i], z + Thickness, backInk),
                        Add(outline[next], z + Thickness, backInk));

                    Color cutEdge = Color.Lerp(inkA, Cream, .55f);
                    int sideA = Add(outline[i], z, cutEdge);
                    int sideB = Add(outline[next], z, cutEdge);
                    int sideC = Add(outline[next], z + Thickness, cutEdge);
                    int sideD = Add(outline[i], z + Thickness, cutEdge);
                    Tri(sideA, sideB, sideC);
                    Tri(sideA, sideC, sideD);
                }
            }

            private int Add(Vector2 point, float z, Color colour)
            {
                int index = vertices.Count;
                vertices.Add(new Vector3(point.x, point.y, z - HingeDepth));
                uv.Add(point * .84f + new Vector2(.43f, .21f));
                colours.Add(colour);
                return index;
            }

            private void Tri(int a, int b, int c)
            {
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetColors(colours);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static Color Pigment(uint rgb) =>
            new((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        private static float Range(System.Random random, float low, float high) =>
            Mathf.Lerp(low, high, (float)random.NextDouble());

        private void OnDestroy()
        {
            if (stock != null)
            {
                foreach (Mesh mesh in stock)
                    Destroy(mesh);
            }
            if (cardMaterial != null)
                Destroy(cardMaterial);
        }
    }
}
