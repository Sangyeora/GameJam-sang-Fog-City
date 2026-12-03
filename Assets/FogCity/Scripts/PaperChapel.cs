using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FogCity
{
    internal sealed class PaperChapel
    {
        private readonly Transform root;
        private readonly Material floor, paver, paperLip, ink, wall, bone, wood, cutWood;
        private readonly Material bronze, fabric, fabricCut, fadedGold, shadow, glassBlue, glassPale, glassAmber, flame;
        private readonly Material blueLightPrint, amberLightPrint;
        private readonly Dictionary<Material, StockMesh> sheets = new();
        private readonly HashSet<Collider> surfaces = new();
        private readonly HashSet<Collider> obstacles = new();
        private readonly List<CityPoint> points = new();

        public Vector3 Spawn { get; }
        public IReadOnlyList<CityPoint> Points => points;

        private PaperChapel(Transform parent)
        {
            root = new GameObject("旧骨礼拜堂 · 内部").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(400f, 0f, 0f);

            Texture2D texture = Resources.Load<Texture2D>("FogCity/Cardstock");
            Shader shader = Shader.Find("Standard") ?? Shader.Find("Diffuse");
            floor = Stock("Chapel slate stock", 0x696C6C, shader, texture);
            paver = Stock("Dusted slate ink", 0x757A76, shader, texture);
            paperLip = Stock("Exposed card edge", 0xACA185, shader, texture);
            ink = Stock("Dense midnight ink", 0x30383A, shader, texture);
            wall = Stock("Smoke-stained blue card", 0x566766, shader, texture);
            bone = Stock("Pressed ivory ribs", 0xCCBE9B, shader, texture);
            wood = Stock("Chestnut board", 0x795747, shader, texture);
            cutWood = Stock("Worn edges", 0xA9815E, shader, texture);
            bronze = Stock("Oxidised bronze", 0x6B6046, shader, texture);
            fabric = Stock("Faded wine-red print", 0x6B4549, shader, texture);
            fabricCut = Stock("Runner cut edge", 0x966766, shader, texture);
            fadedGold = Stock("Old gold ink", 0xB7A369, shader, texture);
            shadow = Stock("Slate contact ink", 0x575D5D, shader, texture);
            glassBlue = Stock("Lake-blue window paper", 0x3E8D9F, shader, texture, new Color(.045f, .095f, .11f));
            glassPale = Stock("Clouded-cyan window paper", 0x8FBDC0, shader, texture, new Color(.07f, .12f, .13f));
            glassAmber = Stock("Ochre window paper", 0xD4A364, shader, texture, new Color(.14f, .075f, .031f));
            flame = Stock("Candle filament", 0xF7BD67, shader, null, new Color(.52f, .184f, .043f));
            blueLightPrint = Stock("Cold window light print", 0x6E8A8B, shader, texture);
            amberLightPrint = Stock("Warm window light print", 0x978568, shader, texture);

            Spawn = root.TransformPoint(new Vector3(0f, .05f, -4.65f));
            AddPoint("chapel-floor", 0f, -1.6f);
            AddPoint("chapel-exit", 0f, -6.67f, "返回外面", "返回礼拜堂外");
            AddPoint("chapel-plaque", -3.32f, 4.45f, "读铜牌", "给晚归的人留一盏灯。");
        }

        public static PaperChapel Build(Transform parent)
        {
            var chapel = new PaperChapel(parent);
            chapel.BuildFloor();
            chapel.BuildWalls();
            chapel.BuildInterior();
            chapel.BakeSheets();
            Physics.SyncTransforms();
            return chapel;
        }

        public bool IsSafePosition(Vector3 worldPosition)
        {
            Vector3 start = worldPosition + Vector3.up * .42f;
            bool onFloor = false;
            foreach (RaycastHit hit in Physics.RaycastAll(start, Vector3.down, .8f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (surfaces.Contains(hit.collider) && Mathf.Abs(hit.point.y - worldPosition.y) <= .27f)
                {
                    onFloor = true;
                    break;
                }
            }

            if (!onFloor)
                return false;

            foreach (Collider hit in Physics.OverlapCapsule(worldPosition + Vector3.up * .34f,
                worldPosition + Vector3.up * 1.26f, .285f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (obstacles.Contains(hit))
                    return false;
            }

            return true;
        }

        private void AddPoint(string id, float x, float z, string prompt = "", string message = "")
        {
            points.Add(new CityPoint(id, "旧骨礼拜堂", root.TransformPoint(new Vector3(x, 0f, z)), prompt, message));
        }

        private static readonly Vector2[] Outline =
        {
            new(-7.85f, -7.5f), new(7.85f, -7.5f), new(8.55f, -5.9f), new(8.55f, 5.5f),
            new(6.15f, 7.55f), new(2.9f, 8.60f), new(-2.9f, 8.60f), new(-6.15f, 7.55f),
            new(-8.55f, 5.5f), new(-8.55f, -5.9f)
        };

        private void BuildFloor()
        {
            Vector3[] deck = OnFloor(Outline, 0f);
            Face(floor, deck, Vector3.up);
            var collidingFloor = new StockMesh();
            collidingFloor.Add(deck, Vector3.up);
            var floorBody = MakeChild("Chapel floor collision");
            var floorCollider = floorBody.AddComponent<MeshCollider>();
            floorCollider.sharedMesh = collidingFloor.Bake("Chapel floor collision mesh");
            surfaces.Add(floorCollider);

            for (int i = 0; i < deck.Length; i++)
            {
                Vector3 a = deck[i], b = deck[(i + 1) % deck.Length];
                Vector3 normal = Vector3.Cross(Vector3.up, b - a).normalized;
                Face(paperLip, new[] { a, b, b + Vector3.down * .12f, a + Vector3.down * .12f }, normal);
                Face(ink, new[] { a + Vector3.down * .12f, b + Vector3.down * .12f,
                    b + Vector3.down * .38f, a + Vector3.down * .38f }, normal);
                Face(wall, new[] { a + Vector3.down * .38f, b + Vector3.down * .38f,
                    b + Vector3.down * .62f, a + Vector3.down * .62f }, normal);
            }

            for (int row = 0; row < 11; row++)
            {
                for (int column = 0; column < 12; column++)
                {
                    if ((row + column * 2) % 3 == 0)
                        continue;

                    float x = -7.15f + column * 1.30f;
                    float z = -6.3f + row * 1.15f;
                    RectOnFloor(paver, x, z, 1.27f, 1.12f, .003f + ((row + column) % 2) * .001f);
                }
            }

            Vector2[] runner =
            {
                new(-1.05f, -5.66f), new(1.05f, -5.66f), new(1.34f, -5.36f), new(1.34f, 3.95f),
                new(1.08f, 4.23f), new(-1.08f, 4.23f), new(-1.34f, 3.95f), new(-1.34f, -5.36f)
            };
            Face(fabricCut, OnFloor(runner, .019f), Vector3.up);
            for (int i = 0; i < runner.Length; i++)
                runner[i] = new Vector2(runner[i].x * .93f, (runner[i].y + .715f) * .976f - .715f);
            Face(fabric, OnFloor(runner, .024f), Vector3.up);

            for (int side = -1; side <= 1; side += 2)
            {
                RectOnFloor(fadedGold, side * 1.14f, -.74f, .024f, 9.62f, .027f);
                for (int mark = 0; mark < 34; mark++)
                    RectOnFloor(fabricCut, side * 1.02f, -5.45f + mark * .281f, .075f, .025f, .028f);
            }

            for (int i = 0; i < 4; i++)
                FloorMedallion(0f, -4.4f + i * 2.48f, .45f);

            FloorMedallion(0f, -6.66f, .40f);
            RectOnFloor(ink, 0f, -7.19f, 2.55f, .26f, .014f);
            RectOnFloor(paperLip, 0f, -7.08f, 2.60f, .039f, .018f);
        }

        private void FloorMedallion(float x, float z, float radius)
        {
            Face(fadedGold, OnFloor(Ring(x, z, radius, 4, 0f), .032f), Vector3.up);
            Face(fabric, OnFloor(Ring(x, z, radius * .83f, 4, 0f), .038f), Vector3.up);
            Face(fabricCut, OnFloor(Ring(x, z, radius * .51f, 8, Mathf.PI * .125f), .042f), Vector3.up);
            Face(fadedGold, OnFloor(Ring(x, z, radius * .24f, 4, Mathf.PI * .25f), .046f), Vector3.up);
        }

        private void BuildWalls()
        {
            for (int i = 0; i < Outline.Length; i++)
            {
                Vector2 start = Outline[i], end = Outline[(i + 1) % Outline.Length];
                Vector3 a = new Vector3(start.x, 0f, start.y);
                Vector3 b = new Vector3(end.x, 0f, end.y);
                float wallHeight = i == 0 ? .40f : i >= 3 && i <= 6 ? 4.15f : 1.65f;

                // Tall collision follows the cutaway silhouette without covering the camera.
                Boundary(a, b);

                if (i == 0)
                {
                    WallPanel(a, new Vector3(-1.36f, 0f, a.z), wallHeight);
                    WallPanel(new Vector3(1.36f, 0f, a.z), b, wallHeight);
                }
                else
                {
                    WallPanel(a, b, wallHeight);
                }
            }

            DoorJamb(-1.24f);
            DoorJamb(1.24f);
            Box(new Vector3(0f, .21f, 8.40f), new Vector3(5.67f, .39f, .16f), ink);
            Windows();
            Ribs();
        }

        private void Boundary(Vector3 a, Vector3 b)
        {
            Vector3 along = b - a;
            Vector3 center = (a + b) * .5f + Vector3.up * 1.61f;
            CollisionBox("Chapel wall collision", center, new Vector3(.32f, 3.60f, along.magnitude + .20f),
                false, Quaternion.LookRotation(along));
        }

        private void WallPanel(Vector3 a, Vector3 b, float height)
        {
            Quaternion angle = Quaternion.LookRotation(b - a);
            Vector3 center = (a + b) * .5f;
            var along = (b - a).normalized;
            float length = (b - a).magnitude;
            Vector3 inner = Vector3.Cross(along, Vector3.up) * .135f;
            Box(center + Vector3.up * height * .5f, new Vector3(.23f, height, length + .032f), wall, angle);
            Box(center + Vector3.up * height, new Vector3(.29f, .085f, length + .07f), bone, angle);
            Box(center + inner + Vector3.up * .23f, new Vector3(.065f, .37f, length), ink, angle);
            Box(center + inner + Vector3.up * .43f, new Vector3(.078f, .05f, length), paperLip, angle);
            if (height > 1.6f)
            {
                Box(center + inner + Vector3.up * 1.05f, new Vector3(.065f, .084f, length), paperLip, angle);
                for (float distance = .37f; distance < length - .21f; distance += .76f)
                {
                    Box(a + along * distance + inner + Vector3.up * .745f,
                        new Vector3(.046f, .47f, .043f), ink, angle);
                }
            }
        }

        private void DoorJamb(float x)
        {
            Box(new Vector3(x, .11f, -7.23f), new Vector3(.51f, .22f, .48f), ink);
            Bar(new Vector3(x, .14f, -7.26f), new Vector3(x * 1.19f, 1.49f, -7.31f), .32f, .29f, bone);
            Box(new Vector3(x * 1.19f, 1.56f, -7.31f), new Vector3(.41f, .18f, .38f), fadedGold);
            Box(new Vector3(x * 1.19f, 1.66f, -7.31f), new Vector3(.19f, .15f, .18f), glassAmber);
        }

        private void Windows()
        {
            Lancet(0f, 1.18f, 2.36f, 2.78f);
            Lancet(-1.96f, 1.25f, 1.19f, 2.02f);
            Lancet(1.96f, 1.25f, 1.19f, 2.02f);
            WindowLight(-3.73f, -1f);
            WindowLight(3.73f, 1f);
        }

        private void WindowLight(float x, float side)
        {
            CardFacet(blueLightPrint, .013f,
                new Vector2(x, 6.72f), new Vector2(x + side * 1.27f, 6.02f), new Vector2(x + side * .40f, 5.81f));
            CardFacet(amberLightPrint, .014f,
                new Vector2(x - side * .152f, 6.59f), new Vector2(x + side * .28f, 5.84f),
                new Vector2(x - side * .62f, 5.40f), new Vector2(x - side * .87f, 5.67f));
        }

        private void CardFacet(Material material, float height, params Vector2[] outline)
        {
            Face(material, OnFloor(outline, height), Vector3.up);
        }

        private void Lancet(float x, float bottom, float width, float height)
        {
            Vector3[] outer = WindowShape(x, bottom, width, height, 8.444f);
            Vector3[] border = WindowShape(x, bottom + .075f, width * .91f, height * .945f, 8.399f);
            Vector3[] panes = WindowShape(x, bottom + .15f, width * .79f, height * .886f, 8.358f);
            Face(ink, outer, Vector3.back);
            Face(bone, border, Vector3.back);
            Face(bronze, panes, Vector3.back);

            Vector3 center = new Vector3(x, bottom + height * .46f, 8.330f);
            for (int i = 0; i < panes.Length; i++)
            {
                int next = (i + 1) % panes.Length;
                Vector3 a = Vector3.Lerp(panes[i], center, .065f), b = Vector3.Lerp(panes[next], center, .065f);
                a.z = b.z = center.z;
                Vector3[] facet = { Vector3.Lerp(a, b, .018f), Vector3.Lerp(b, a, .018f),
                    Vector3.Lerp(center, (a + b) * .5f, .055f) };
                Material tint = i == 0 || i == 3 ? glassAmber : i % 2 == 0 ? glassPale : glassBlue;
                Face(tint, facet, Vector3.back);
            }

            float rose = width * .113f;
            Face(ink, OnWall(Ring(x, center.y, rose * 1.43f, 8, 0f), 8.300f), Vector3.back);
            Face(glassAmber, OnWall(Ring(x, center.y, rose, 4, 0f), 8.282f), Vector3.back);
            Face(glassPale, OnWall(Ring(x, center.y, rose * .39f, 8, 0f), 8.271f), Vector3.back);
            Box(new Vector3(x, bottom - .018f, 8.40f), new Vector3(width * 1.08f, .085f, .24f), paperLip);
        }

        private static Vector3[] WindowShape(float x, float y, float width, float height, float z)
        {
            float half = width * .5f;
            return new[]
            {
                new Vector3(x-half,y,z), new Vector3(x+half,y,z),
                new Vector3(x+half,y+height*.57f,z), new Vector3(x+half*.66f,y+height*.77f,z),
                new Vector3(x,y+height,z), new Vector3(x-half*.66f,y+height*.77f,z),
                new Vector3(x-half,y+height*.57f,z)
            };
        }

        private void Ribs()
        {
            foreach (float z in new[] { -3.82f, .20f, 4.19f, 6.12f })
            {
                float x = z > 5.9f ? 6.52f : 8.33f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float innerEdge = z > 4f ? 4.23f : 6.48f;
                    Vector3 a = new Vector3(side * x, .18f, z);
                    Vector3 b = new Vector3(side * (x - .10f), 1.52f, z);
                    Vector3 c = new Vector3(side * (x - .55f), 2.78f, z - .031f);
                    Vector3 d = new Vector3(side * innerEdge, z > 4f ? 4.38f : 3.08f, z - .19f);
                    Box(a, new Vector3(.55f, .36f, .49f), ink);
                    CollisionBox("Rib column foot", a, new Vector3(.55f, .36f, .49f));
                    Bar(a, b, .29f, .31f, bone);
                    Bar(b, c, .24f, .27f, bone);
                    Bar(c, d, .17f, .19f, bone);
                    Vector3 cut = new Vector3(side * -.039f, 0f, -.139f);
                    Bar(a + cut, b + cut, .095f, .075f, paperLip);
                    Bar(b + cut, c + cut, .075f, .065f, paperLip);
                    Bar(c + cut, d + cut, .053f, .048f, paperLip);
                }
            }

            Vector3 shoulderL = new(-3.05f, 3.05f, 8.15f);
            Vector3 tip = new(0f, 4.66f, 8.12f);
            Vector3 shoulderR = new(3.05f, 3.05f, 8.15f);
            Bar(shoulderL, new Vector3(-2.10f, 3.91f, 8.12f), .19f, .23f, bone);
            Bar(new Vector3(-2.10f, 3.91f, 8.12f), tip, .17f, .18f, bone);
            Bar(tip, new Vector3(2.10f, 3.91f, 8.12f), .17f, .18f, bone);
            Bar(new Vector3(2.10f, 3.91f, 8.12f), shoulderR, .19f, .23f, bone);
        }

        private void BuildInterior()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = 0; row < 4; row++)
                    Pew(side * 3.66f, -3.70f + row * 1.68f);

                Candle(side * 6.90f, .99f, 4.96f, .18f);
                Candle(side * 6.59f, .99f, 4.73f, .27f);
                SideTable(side * 6.75f, 4.83f);
                Chandelier(side * 2.11f, 3.45f, side < 0 ? 1.66f : -2.05f);
            }

            Step("First chapel step", 3.95f, .10f, 5.84f, .45f);
            Step("Second chapel step", 4.38f, .20f, 5.65f, .45f);
            Step("Altar dais", 5.74f, .30f, 5.47f, 2.32f);
            Altar();
            Plaque();

            WarmLight("Altar candle glow", new Vector3(0f, 1.6f, 5.92f), 6.2f, .78f);
            WarmLight("Door lamp glow", new Vector3(0f, 1.5f, -5.34f), 4.9f, .44f);
        }

        private void Pew(float x, float z)
        {
            RectOnFloor(shadow, x, z - .10f, 2.73f, .78f, .010f);
            Box(new Vector3(x, .45f, z), new Vector3(2.53f, .16f, .61f), wood);
            Box(new Vector3(x, .542f, z - .012f), new Vector3(2.49f, .036f, .55f), cutWood);
            Box(new Vector3(x, .77f, z + .28f), new Vector3(2.57f, .44f, .12f), wood);
            Box(new Vector3(x, 1.008f, z + .28f), new Vector3(2.63f, .05f, .158f), cutWood);
            for (int side = -1; side <= 1; side += 2)
            {
                float end = x + side * 1.18f;
                Box(new Vector3(end, .29f, z + .066f), new Vector3(.18f, .58f, .62f), ink);
                Box(new Vector3(end, .62f, z - .13f), new Vector3(.24f, .07f, .49f), cutWood);
                Box(new Vector3(end, .385f, z - .271f), new Vector3(.035f, .32f, .04f), paperLip);
            }

            for (int notch = -4; notch <= 4; notch++)
                Box(new Vector3(x + notch * .245f, .849f, z + .213f), new Vector3(.026f, .12f, .019f), bronze);

            CollisionBox("Pew collision", new Vector3(x, .52f, z + .016f), new Vector3(2.64f, 1.04f, .69f));
        }

        private void SideTable(float x, float z)
        {
            RectOnFloor(shadow, x, z, 1.30f, .87f, .010f);
            Box(new Vector3(x, .47f, z), new Vector3(1.05f, .91f, .68f), wood);
            Box(new Vector3(x, .86f, z), new Vector3(1.25f, .10f, .77f), paperLip);
            Box(new Vector3(x, .94f, z), new Vector3(1.14f, .085f, .72f), cutWood);
            Box(new Vector3(x, .56f, z - .356f), new Vector3(.94f, .25f, .038f), ink);
            Box(new Vector3(x, .57f, z - .385f), new Vector3(.29f, .036f, .024f), fadedGold);
            CollisionBox("Candle table collision", new Vector3(x, .5f, z), new Vector3(1.26f, 1f, .8f));
        }

        private void Step(string title, float z, float height, float width, float depth)
        {
            Box(new Vector3(0f, height * .5f, z), new Vector3(width, height, depth), ink);
            Box(new Vector3(0f, height - .025f, z), new Vector3(width + .043f, .05f, depth), paperLip);
            Box(new Vector3(0f, height + .002f, z + .025f), new Vector3(width - .152f, .005f, depth - .063f), paver);
            CollisionBox(title, new Vector3(0f, height * .5f, z), new Vector3(width, height, depth), true);
        }

        private void Altar()
        {
            const float z = 6.12f;
            RectOnFloor(shadow, 0f, z - .08f, 3.10f, 1.26f, .307f);
            Box(new Vector3(0f, .73f, z), new Vector3(2.73f, .86f, .99f), wall);
            Box(new Vector3(0f, .88f, z - .507f), new Vector3(1.96f, .48f, .036f), ink);
            Box(new Vector3(0f, .87f, z - .539f), new Vector3(1.83f, .31f, .033f), fabric);
            Face(fadedGold, OnWall(Ring(0f, .87f, .14f, 4, 0f), z - .565f), Vector3.back);
            Box(new Vector3(0f, 1.20f, z), new Vector3(2.96f, .10f, 1.12f), paperLip);
            Box(new Vector3(0f, 1.26f, z), new Vector3(2.88f, .055f, 1.07f), bone);
            Box(new Vector3(0f, 1.293f, z), new Vector3(.84f, .022f, 1.04f), fabric);
            for (int side = -1; side <= 1; side += 2)
            {
                Candle(side * .96f, 1.29f, z + .16f, .31f);
                Candle(side * .65f, 1.29f, z + .021f, .23f);
                Candle(side * 1.19f, 1.29f, z - .21f, .19f);
            }

            Box(new Vector3(0f, 1.335f, z + .20f), new Vector3(.38f, .063f, .36f), wood);
            Box(new Vector3(0f, 1.378f, z + .20f), new Vector3(.35f, .029f, .33f), bone);
            Box(new Vector3(0f, 1.397f, z + .20f), new Vector3(.022f, .012f, .31f), cutWood);
            CollisionBox("Altar collision", new Vector3(0f, .80f, z), new Vector3(2.96f, 1f, 1.13f));
        }

        private void Plaque()
        {
            Box(new Vector3(-3.32f, .065f, 4.55f), new Vector3(.47f, .13f, .45f), ink);
            Box(new Vector3(-3.32f, .45f, 4.56f), new Vector3(.17f, .76f, .20f), bronze);
            Quaternion angle = Quaternion.Euler(18f, 0f, 0f);
            Box(new Vector3(-3.32f, .86f, 4.51f), new Vector3(.62f, .41f, .074f), ink, angle);
            Box(new Vector3(-3.32f, .874f, 4.463f), new Vector3(.53f, .32f, .032f), fadedGold, angle);
            for (int i = 0; i < 3; i++)
                Box(new Vector3(-3.32f, .814f + .061f * i, 4.432f + .019f * i), new Vector3(.33f - i * .024f, .017f, .016f), bronze, angle);
            CollisionBox("Plaque stand collision", new Vector3(-3.32f, .50f, 4.54f), new Vector3(.64f, 1f, .46f));
        }

        private void Chandelier(float x, float y, float z)
        {
            var center = new Vector3(x, y, z);
            Vector3[] ring = OnFloor(Ring(x, z, .48f, 8, 0f), y);
            for (int index = 0; index < ring.Length; index++)
            {
                Vector3 anchor = ring[index];
                Bar(anchor, ring[(index + 1) % ring.Length], .048f, .062f, bronze);
                Candle(anchor.x, anchor.y + .027f, anchor.z, .092f + .017f * (index % 3));
                if (index % 2 == 0)
                    Bar(anchor, center + Vector3.up * .56f, .022f, .025f, bronze);
            }

            Bar(center + Vector3.up * .55f, center + Vector3.up * .98f, .031f, .036f, bronze);
            Box(center + Vector3.up * 1.02f, new Vector3(.18f, .12f, .18f), bronze);
            float side = Mathf.Sign(x);
            Vector3 shoulder = new(side * 6.73f, 3.56f, z + .08f);
            Vector3 wallJoint = new(side * 8.41f, 1.56f, z + .14f);
            Bar(wallJoint, shoulder, .108f, .14f, bone);
            Bar(shoulder, center + Vector3.up * 1.03f, .074f, .116f, bone);
        }

        private void Candle(float x, float y, float z, float height)
        {
            Box(new Vector3(x, y + .022f, z), new Vector3(.144f, .046f, .144f), bronze,
                Quaternion.Euler(0f, 45f, 0f));
            Box(new Vector3(x, y + height * .52f, z), new Vector3(.073f, height, .073f), bone);
            Box(new Vector3(x, y + height + .024f, z), new Vector3(.024f, .033f, .024f), ink);
            float cy = y + height + .078f;
            float flameSize = .043f;
            Face(flame, new[]
            {
                new Vector3(x - flameSize, cy, z), new Vector3(x, cy - .043f, z),
                new Vector3(x + flameSize, cy, z), new Vector3(x + .008f, cy + .072f, z)
            }, Vector3.back);
            Face(flame, new[]
            {
                new Vector3(x, cy, z - flameSize), new Vector3(x, cy - .043f, z),
                new Vector3(x, cy, z + flameSize), new Vector3(x, cy + .073f, z - .01f)
            }, Vector3.right);
        }

        private void WarmLight(string title, Vector3 position, float range, float intensity)
        {
            GameObject child = MakeChild(title);
            child.transform.localPosition = position;
            Light light = child.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .71f, .42f);
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        private GameObject MakeChild(string title)
        {
            var child = new GameObject(title);
            child.transform.SetParent(root, false);
            return child;
        }

        private void CollisionBox(string title, Vector3 center, Vector3 size,
            bool walkable = false, Quaternion? rotation = null)
        {
            GameObject body = MakeChild(title);
            body.transform.localPosition = center;
            body.transform.localRotation = rotation ?? Quaternion.identity;
            var collider = body.AddComponent<BoxCollider>();
            collider.size = size;
            if (walkable)
                surfaces.Add(collider);
            else
                obstacles.Add(collider);
        }

        private void Bar(Vector3 a, Vector3 b, float width, float thickness, Material material)
        {
            Vector3 axis = b - a;
            Vector3 up = Mathf.Abs(Vector3.Dot(axis.normalized, Vector3.up)) > .95f ? Vector3.forward : Vector3.up;
            Box((a + b) * .5f, new Vector3(width, thickness, axis.magnitude + .025f),
                material, Quaternion.LookRotation(axis, up));
        }

        private void Box(Vector3 center, Vector3 size, Material material, Quaternion? rotation = null)
        {
            Quaternion angle = rotation ?? Quaternion.identity;
            Vector3 x = (angle * Vector3.right) * (size.x * .5f);
            Vector3 y = (angle * Vector3.up) * (size.y * .5f);
            Vector3 z = (angle * Vector3.forward) * (size.z * .5f);
            BoxSide(material, center + x, y, z, angle * Vector3.right);
            BoxSide(material, center - x, y, z, angle * Vector3.left);
            BoxSide(material, center + y, x, z, angle * Vector3.up);
            BoxSide(material, center - y, x, z, angle * Vector3.down);
            BoxSide(material, center + z, x, y, angle * Vector3.forward);
            BoxSide(material, center - z, x, y, angle * Vector3.back);
        }

        private void BoxSide(Material material, Vector3 center, Vector3 a, Vector3 b, Vector3 normal)
        {
            Face(material, new[] { center - a - b, center + a - b, center + a + b, center - a + b }, normal);
        }

        private void RectOnFloor(Material material, float x, float z, float width, float length, float height)
        {
            BoxSide(material, new Vector3(x, height, z), Vector3.right * (width * .5f),
                Vector3.forward * (length * .5f), Vector3.up);
        }

        private void Face(Material material, Vector3[] outline, Vector3 normal)
        {
            if (!sheets.TryGetValue(material, out StockMesh sheet))
            {
                sheet = new StockMesh();
                sheets.Add(material, sheet);
            }

            sheet.Add(outline, normal);
        }

        private void BakeSheets()
        {
            foreach (KeyValuePair<Material, StockMesh> sheet in sheets)
            {
                GameObject child = MakeChild(sheet.Key.name);
                child.AddComponent<MeshFilter>().sharedMesh = sheet.Value.Bake(sheet.Key.name);
                child.AddComponent<MeshRenderer>().sharedMaterial = sheet.Key;
            }

            sheets.Clear();
        }

        private static Vector2[] Ring(float x, float other, float radius, int count, float start)
        {
            var ring = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float theta = start + i * (2f * Mathf.PI / count);
                ring[i] = new Vector2(x + Mathf.Cos(theta) * radius, other + Mathf.Sin(theta) * radius);
            }

            return ring;
        }

        private static Vector3[] OnFloor(Vector2[] shape, float y)
        {
            var result = new Vector3[shape.Length];
            for (int i = 0; i < shape.Length; i++)
                result[i] = new Vector3(shape[i].x, y, shape[i].y);

            return result;
        }

        private static Vector3[] OnWall(Vector2[] shape, float z)
        {
            var result = new Vector3[shape.Length];
            for (int i = 0; i < shape.Length; i++)
                result[i] = new Vector3(shape[i].x, shape[i].y, z);

            return result;
        }

        private static Material Stock(string title, int rgb, Shader shader, Texture2D texture, Color emission = default)
        {
            var material = new Material(shader)
            {
                name = title,
                color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255),
                mainTexture = texture
            };
            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", 0f);
                material.SetFloat("_SpecularHighlights", 0f);
                material.SetFloat("_GlossyReflections", 0f);
                material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                material.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
            }
            if (emission.maxColorComponent > 0f && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission);
            }

            return material;
        }

        private sealed class StockMesh
        {
            private readonly List<Vector3> vertices = new();
            private readonly List<Vector3> normals = new();
            private readonly List<Vector2> uv = new();
            private readonly List<int> triangles = new();

            internal void Add(Vector3[] outline, Vector3 normal)
            {
                int start = vertices.Count;
                Vector3 along = (outline[1] - outline[0]).normalized;
                Vector3 across = Vector3.Cross(normal, along);
                foreach (Vector3 point in outline)
                {
                    vertices.Add(point);
                    normals.Add(normal);
                    uv.Add(new Vector2(Vector3.Dot(point, along), Vector3.Dot(point, across)) * .61f);
                }

                bool reverse = Vector3.Dot(Vector3.Cross(outline[1] - outline[0], outline[2] - outline[0]), normal) < 0f;
                for (int i = 1; i + 1 < outline.Length; i++)
                {
                    triangles.Add(start);
                    triangles.Add(start + (reverse ? i + 1 : i));
                    triangles.Add(start + (reverse ? i : i + 1));
                }
            }

            internal Mesh Bake(string title)
            {
                var mesh = new Mesh { name = title, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(triangles, 0, true);
                return mesh;
            }
        }
    }
}
