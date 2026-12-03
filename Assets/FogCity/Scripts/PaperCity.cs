using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FogCity
{
    public sealed class CityPoint
    {
        public readonly string Id;
        public readonly string Place;
        public readonly string Prompt;
        public readonly string Message;
        public readonly Vector3 Position;
        public bool Interactable => !string.IsNullOrEmpty(Message);

        public CityPoint(string id, string place, Vector3 position, string prompt = "", string message = "")
        {
            Id = id;
            Place = place;
            Position = position;
            Prompt = prompt;
            Message = message;
        }
    }

    public sealed class PaperCity
    {
        readonly Transform root;
        readonly Mesh box;
        readonly Mesh round;
        readonly Mesh paperPage;
        readonly Material ink, slate, stone, cliff, shelf, ivory, teal, rust, ochre, wire, wood, leaf, glass, lamp;
        readonly Dictionary<Material, List<CombineInstance>> drawing = new();
        readonly HashSet<Collider> walkingSurfaces = new();
        readonly HashSet<Collider> solidObjects = new();
        readonly List<CityPoint> points = new();

        public Vector3 Spawn { get; }
        public IReadOnlyList<CityPoint> Points => points;

        PaperCity(Transform parent)
        {
            root = MakeChild("骨脊城 · Boneback district", parent).transform;
            Spawn = root.TransformPoint(new Vector3(-5, .05f, -13.5f));

            Texture2D stock = Resources.Load<Texture2D>("FogCity/Cardstock");
            Shader shader = Shader.Find("Standard") ?? Shader.Find("Diffuse");
            ink = Stock("Soot ink", 0x293943, shader, stock);
            slate = Stock("Blue-grey print", 0x596D70, shader, stock);
            stone = Stock("Pavement", 0x8D9690, shader, stock);
            cliff = Stock("Shale edge", 0x424D57, shader, stock);
            shelf = Stock("Shale fold", 0x657271, shader, stock);
            ivory = Stock("Bone stock", 0xD8C8A5, shader, stock);
            teal = Stock("Petrol blue", 0x447F78, shader, stock);
            rust = Stock("Oxide red", 0xA95843, shader, stock);
            ochre = Stock("Ochre ink", 0xB88958, shader, stock);
            wire = Stock("Dark bronze", 0x6F5447, shader, stock);
            wood = Stock("Weathered wood", 0x9E806C, shader, stock);
            leaf = Stock("Moss print", 0x64886C, shader, stock);
            glass = Stock("Wine-red glass", 0xB06E78, shader, stock);
            lamp = Stock("Cut amber light", 0xE7B473, shader, null);
            if (lamp.HasProperty("_EmissionColor"))
            {
                lamp.EnableKeyword("_EMISSION");
                lamp.SetColor("_EmissionColor", new Color(.43f, .18f, .056f));
            }

            box = BoxMesh();
            round = CylinderMesh(12);
            paperPage = CylinderMesh(6);
        }

        public static PaperCity Build(Transform parent)
        {
            var city = new PaperCity(parent);
            city.BuildDistrict();
            city.BatchIllustration();
            Physics.SyncTransforms();
            return city;
        }

        public bool IsSafePosition(Vector3 position)
        {
            Vector3 start = position + Vector3.up * .42f;
            bool hasFloor = false;
            foreach (RaycastHit hit in Physics.RaycastAll(start, Vector3.down, .8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (walkingSurfaces.Contains(hit.collider) && Mathf.Abs(hit.point.y - position.y) <= .30f)
                    hasFloor = true;
            }

            if (!hasFloor)
                return false;

            foreach (Collider overlap in Physics.OverlapCapsule(
                position + Vector3.up * .34f, position + Vector3.up * 1.26f, .285f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (solidObjects.Contains(overlap))
                    return false;
            }

            return true;
        }

        void BuildDistrict()
        {
            Vector2[] south = Outline(-18, -15, -13, -19, 9, -19, 17, -16, 19, -8, 14, -3, -14, -3, -19, -9);
            Vector2[] north = Outline(-14, 3, 14, 3, 18, 7, 17, 17, 11, 21, -11, 20, -18, 15, -19, 8);
            Island("Outpost bluff", south, 0, 6.7f, stone, true);
            Island("Chapel bluff", north, 0, 7.5f, stone, true);

            Fence(south, 5, -8f, -4f, 6.2f, 9.8f);
            Fence(north, 0, -8f, -4f, 6.2f, 9.8f);
            InvisibleBoundary(new Vector3(-2, 1.1f, -18.83f), new Vector3(21, 2.2f, .18f));
            InvisibleBoundary(new Vector3(-1.5f, 1.1f, 20.18f), new Vector3(22, 2.2f, .18f), -2.6f);

            // Sidewalks, solid spans and props leave both quarters connected in a broad loop.
            Road(-6, -10.5f, 2.9f, 13.1f);
            Road(8, -8.1f, 3.0f, 10.5f);
            Road(.2f, -9.3f, 19.6f, 3);
            Road(-6, 7.5f, 3, 8.4f);
            Road(8, 8.4f, 3, 9);
            Road(1, 7.8f, 17, 3);
            ClockBridge();
            TimberBridge();

            Cargo(-13.8f, 0, -12.9f, teal);
            Cargo(-13.8f, 1.5f, -12.9f, rust);
            Cargo(-13.8f, 3, -12.9f, slate);
            Cargo(-10, 0, -12.9f, rust);
            Cargo(-10, 1.5f, -12.9f, ochre);
            Cargo(-13.6f, 0, -8.9f, slate);
            Crate(-16, -15.7f, .95f);
            Crate(-10.6f, -15.4f, .77f);

            Stall(3, -13.7f, rust, 0);
            Stall(11.6f, -13.5f, teal, -17);
            Stall(12.4f, -8.5f, ochre, -78);
            Stall(.2f, -5.8f, teal, 169);
            CircleInlay(V(7.8f, .021f, -10.9f), 1.51f);
            CircleInlay(V(-2, .021f, -8), .78f);

            Chapel();
            Mosskeeper(-1.4f, 10.35f);
            Sign(-2, -8);
            Bench(2, 12.8f, -18);
            Bench(12.2f, 10.5f, -26);
            Bench(7.3f, -16.3f, 0);
            Bench(-7.6f, -6.7f, 90);

            foreach (Vector3 place in new[] { V(-7.9f,0,-12.2f), V(-8.4f,0,-4.9f), V(-3.3f,0,-4.8f),
                V(10.5f,0,-4.9f), V(1.3f,0,-14.2f), V(10.4f,0,5.1f), V(-9.4f,0,5.8f),
                V(-3.6f,0,6.4f), V(.4f,0,14.5f), V(8,0,13.6f), V(4.8f,0,16.8f) })
                StreetLamp(place);

            int bed = 0;
            foreach (Vector3 place in new[] { V(-14.4f,0,-5.4f), V(-17.1f,0,-11), V(-.7f,0,-16.2f),
                V(14.2f,0,-10), V(15.6f,0,-7.4f), V(-14.8f,0,9.3f), V(-12.1f,0,16.5f),
                V(-8.5f,0,16.6f), V(-1.1f,0,14.6f), V(5.0f,0,11.1f), V(12.9f,0,8.3f),
                V(12.9f,0,15.4f), V(8.5f,0,16.5f) })
                Planter(place.x, place.z, bed++);

            FarIslands();

            Point("outpost", "哨站货柜", -5, 0, -13.5f);
            Point("market", "齿轮集市", 7.8f, 0, -10.9f);
            Point("bell-bridge", "钟桥", -6, .55f, 0);
            Point("timber-bridge", "木板回桥", 8, 0, 0);
            Point("chapel-yard", "旧骨礼拜堂", -5, 0, 8.4f);
            Point("north-overlook", "雾海望台", 9.7f, 0, 16.1f);
            Point("sign", "街口路牌", -2, 0, -8, "查看路牌",
                "向西是哨站货柜，沿西侧钟桥跨过雾谷可到旧骨礼拜堂。东侧还有一座木板桥，可以从集市那边绕回来。");
            Point("mosskeeper", "苔痕", -1.4f, 0, 10.35f, "与苔痕说话",
                "帕特里克，来歇一会儿。离下一声钟响还早，我给你讲讲那盏迷路的小灯吧。");
        }

        void Point(string id, string place, float x, float y, float z, string prompt = "", string message = "")
        {
            points.Add(new CityPoint(id, place, root.TransformPoint(V(x, y, z)), prompt, message));
        }

        void Island(string title, Vector2[] outline, float height, float depth, Material top, bool collision)
        {
            Vector3 center = Vector3.zero;
            var rim = new Vector3[outline.Length];
            for (int i = 0; i < outline.Length; i++)
            {
                rim[i] = V(outline[i].x, height, outline[i].y);
                center += rim[i] / outline.Length;
            }

            Mesh deck = ConvexFace(rim, Vector3.up);
            Draw(deck, Matrix4x4.identity, top);
            if (collision)
                Surface(title, deck);

            for (int i = 0; i < rim.Length; i++)
            {
                int next = (i + 1) % rim.Length;
                Vector3 a = rim[i], b = rim[next];
                Vector3 outward = Vector3.Cross(Vector3.up, b - a).normalized;
                Vector3 aLip = a + Vector3.down * .15f, bLip = b + Vector3.down * .15f;
                Vector3 lowA = Vector3.Lerp(a, center, .18f + .035f * (i % 3)) + Vector3.down * depth * (.83f + .07f * (i % 3));
                Vector3 lowB = Vector3.Lerp(b, center, .18f + .035f * (next % 3)) + Vector3.down * depth * (.83f + .07f * (next % 3));
                Vector3 seamA = Vector3.Lerp(a, lowA, .43f), seamB = Vector3.Lerp(b, lowB, .36f);
                DrawFace(new[] { a, b, bLip, aLip }, outward, ivory);
                DrawFace(new[] { aLip, bLip, seamB, seamA }, outward, i % 3 == 1 ? slate : shelf);
                DrawFace(new[] { seamA, seamB, lowB, lowA }, outward, cliff);
                DrawFace(new[] { seamA, seamB, Vector3.Lerp(seamB, lowB, .12f), Vector3.Lerp(seamA, lowA, .12f) },
                    outward, ink, outward * .02f);
            }
        }

        void Fence(Vector2[] outline, int bridgeEdge, float firstStart, float firstEnd, float secondStart, float secondEnd)
        {
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 start = outline[i], end = outline[(i + 1) % outline.Length];
                if (i != bridgeEdge)
                {
                    Rail(V(start.x, 0, start.y), V(end.x, 0, end.y), true);
                    continue;
                }

                float lo = Mathf.Min(start.x, end.x), hi = Mathf.Max(start.x, end.x);
                Rail(V(lo, 0, start.y), V(firstStart, 0, start.y), true);
                Rail(V(firstEnd, 0, start.y), V(secondStart, 0, start.y), true);
                Rail(V(secondEnd, 0, start.y), V(hi, 0, start.y), true);
            }
        }

        void Rail(Vector3 a, Vector3 b, bool stoneBase)
        {
            float length = Vector3.Distance(a, b);
            int segments = Mathf.CeilToInt(length / 2.6f);
            Material bar = stoneBase ? slate : wood;
            Beam(a + Vector3.up * 1.01f, b + Vector3.up * 1.01f, .16f, .13f, bar);
            Beam(a + Vector3.up * .62f, b + Vector3.up * .62f, .08f, .08f, wire);
            Beam(a + Vector3.up * .39f, b + Vector3.up * .39f, .14f, .75f, bar, false, true);
            for (int i = 0; i <= segments; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, (float)i / segments);
                Block(p + Vector3.up * .55f, V(.21f,1.1f,.21f), wire);
                Block(p + Vector3.up * 1.11f, V(.26f,.12f,.26f), stoneBase ? ivory : ochre);
            }
        }

        void InvisibleBoundary(Vector3 center, Vector3 size, float yaw = 0)
        {
            ColliderBox("Outer map limit", center, size, Quaternion.Euler(0,yaw,0), false);
        }

        void Road(float x, float z, float width, float depth)
        {
            bool northSouth = depth > width;
            float crossingLayer = northSouth ? 0f : .032f;
            Block(V(x, crossingLayer + .001f, z), V(width,.018f,depth), shelf);
            float length = northSouth ? depth : width;
            float cross = northSouth ? width : depth;
            int rows = Mathf.CeilToInt(length / .69f);
            for (int row = 0; row < rows; row++)
            {
                float along = (row + .5f) * (length / rows) - length * .5f;
                for (int col = 0; col < 3; col++)
                {
                    float offset = (col - 1) * cross / 3;
                    Material tile = (row + col * 5) % 7 <= 1 ? slate : stone;
                    Vector3 size = northSouth ? V(cross / 3 - .035f,.012f,length / rows - .027f)
                        : V(length / rows - .027f,.012f,cross / 3 - .035f);
                    Block(V(x + (northSouth ? offset : along), crossingLayer + .017f, z + (northSouth ? along : offset)), size, tile);
                }
            }
        }

        void ClockBridge()
        {
            const float x = -6, width = 3.7f;
            float[] stations = { -4.35f, -2.75f, 2.75f, 4.35f };
            float[] levels = { .035f, .55f, .55f, .035f };
            WalkSpan("Stone stair ramps and bell bridge", x, width, stations, levels, ivory, .24f);

            // Clock case and masonry arch sit above a clear walking surface.
            const float half = 1.89f;
            Block(V(x-half,1.54f,0), V(.36f,2.15f,.66f), stone, true);
            Block(V(x+half,1.54f,0), V(.36f,2.15f,.66f), stone, true);
            Vector3 last = V(x + half, 2.53f, 0);
            for (int i = 1; i <= 14; i++)
            {
                float angle = i * Mathf.PI / 14;
                Vector3 next = V(x + Mathf.Cos(angle) * half, 2.53f + Mathf.Sin(angle) * 1.40f, 0);
                Beam(last, next, .48f, .43f, i % 3 == 0 ? ochre : ivory);
                last = next;
            }

            ClockFace(x, 3.73f, -.34f);
            ClockFace(x, 3.73f, .34f);
            Cylinder(V(x,3.24f,0), V(.21f,.26f,.21f), wire);
            Cylinder(V(x,3.09f,0), V(.14f,.07f,.14f), lamp);
            // Laminated side arch visible beneath the span.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 arch = V(x + side * 1.66f, -2.45f, -3);
                for (int i = 1; i <= 12; i++)
                {
                    float z = -3 + i * .5f;
                    Vector3 next = V(arch.x, -2.45f + Mathf.Sin(i * Mathf.PI / 12) * 2.56f, z);
                    Beam(arch, next, .45f, .52f, slate);
                    arch = next;
                }
            }
        }

        void ClockFace(float x, float y, float z)
        {
            float side = Mathf.Sign(z);
            Quaternion facing = Quaternion.Euler(90,0,0);
            Cylinder(V(x,y,z), V(1.16f,.15f,1.16f), ink, facing);
            Cylinder(V(x,y,z + side*.096f), V(.94f,.06f,.94f), ochre, facing);
            Cylinder(V(x,y,z + side*.13f), V(.76f,.038f,.76f), ivory, facing);
            float marks = z + side * .16f;
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6;
                Block(V(x + Mathf.Sin(angle)*.31f, y + Mathf.Cos(angle)*.31f, marks),
                    V(.037f,.074f,.024f), wire, false, Quaternion.Euler(0,0,-angle*Mathf.Rad2Deg));
            }

            Beam(V(x,y,marks),V(x + .05f,y + .23f,marks), .035f,.035f,ink);
            Beam(V(x,y,marks),V(x - .16f,y + .065f,marks), .04f,.04f,ink);
        }

        void TimberBridge()
        {
            const float x = 8, width = 3.36f;
            float[] stations = { -3.55f, -2.95f, 0, 2.95f, 3.55f };
            float[] levels = { .04f, .04f, -.11f, .04f, .04f };
            WalkSpan("Wooden return bridge", x, width, stations, levels, wood, .12f);
            for (int i = 0; i < 15; i++)
            {
                float z = -2.8f + i * .4f;
                float y = -.11f + Mathf.Abs(z) * .15f / 2.95f;
                Block(V(x,y + .005f,z), V(3.29f,.019f,.025f), i % 4 == 0 ? ink : wire);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float edge = x + side * width / 2;
                Beam(V(edge, .07f, -3.19f), V(edge, -.4f, 0), .07f, .08f, wire);
                Beam(V(edge, -.4f, 0), V(edge, .07f, 3.19f), .07f, .08f, wire);
                Block(V(edge,.65f,-3.38f), V(.24f,1.3f,.24f), ink);
                Block(V(edge,.65f,3.38f), V(.24f,1.3f,.24f), ink);
            }
        }

        void WalkSpan(string title, float x, float width, float[] stations, float[] levels, Material material, float lip)
        {
            float lo = x - width * .5f, hi = x + width * .5f;
            for (int i = 0; i < stations.Length - 1; i++)
            {
                Vector3 a = V(lo, levels[i], stations[i]), b = V(hi, levels[i], stations[i]);
                Vector3 c = V(hi, levels[i+1], stations[i+1]), d = V(lo, levels[i+1], stations[i+1]);
                Mesh section = ConvexFace(new[] { a, b, c, d }, Vector3.up);
                Draw(section, Matrix4x4.identity, material);
                Surface(title, section);
                Beam(a + Vector3.down * (lip*.5f),d + Vector3.down * (lip*.5f),.22f,lip,slate);
                Beam(b + Vector3.down * (lip*.5f),c + Vector3.down * (lip*.5f),.22f,lip,slate);
                if (i != 0 && i != stations.Length - 2)
                {
                    Rail(a, d, false);
                    Rail(b, c, false);
                }
            }
        }

        void Cargo(float x, float floor, float z, Material color)
        {
            Block(V(x,floor+.75f,z), V(3.52f,1.5f,2.58f), color, true);
            Block(V(x,floor+1.47f,z), V(3.64f,.09f,2.67f), ivory);
            for (int side = -1; side <= 1; side += 2)
            {
                float front = z + side * 1.31f;
                Block(V(x,floor+.07f,front), V(3.57f,.13f,.10f), ink);
                Block(V(x,floor+1.41f,front), V(3.57f,.10f,.10f), ink);
                for (int i = -4; i <= 4; i++)
                    Block(V(x+i*.346f,floor+.75f,front), V(.043f,1.28f,.065f), i % 2 == 0 ? wire : color);
                for (int end = -1; end <= 1; end += 2)
                    Block(V(x+end*1.72f,floor+.75f,front), V(.09f,1.33f,.08f), ivory);
            }

            Block(V(x-.76f,floor+.92f,z-1.36f), V(.61f,.41f,.039f), ink);
            Block(V(x-.76f,floor+.92f,z-1.386f), V(.48f,.28f,.023f), ochre);
            Beam(V(x-.91f,floor+.88f,z-1.401f), V(x-.61f,floor+.99f,z-1.401f), .04f,.04f,ink);
            Block(V(x+.8f,floor+.74f,z-1.39f),V(.62f,.40f,.09f),ink);
            Block(V(x+.8f,floor+.74f,z-1.449f),V(.50f,.28f,.045f),lamp);

            if (floor != 3)
                return;

            Cylinder(V(x-.98f,4.90f,z+.61f), V(.43f,.77f,.43f), slate);
            Cylinder(V(x-.98f,5.31f,z+.61f), V(.54f,.15f,.54f), ink);
            Cylinder(V(x+.7f,4.82f,z+.3f), V(.48f,.64f,.48f), wire, Quaternion.Euler(0,0,90));
            Cylinder(V(x+1.07f,4.82f,z+.3f), V(.55f,.15f,.55f), ochre, Quaternion.Euler(0,0,90));
        }

        void Crate(float x, float z, float size)
        {
            Block(V(x,size*.3f,z),V(size,size*.6f,size*.86f),wood,true);
            Block(V(x,size*.62f,z),V(size*1.04f,size*.08f,size*.9f),ivory);
            for (int i = -1; i <= 1; i += 2)
                Block(V(x+i*size*.27f,size*.325f,z-size*.435f),V(size*.08f,size*.58f,size*.04f),wire);
        }

        void Stall(float x, float z, Material awning, float yaw)
        {
            Quaternion turn = Quaternion.Euler(0,yaw,0);
            Vector3 origin = V(x,0,z);
            Vector3 At(float a, float b, float c) => origin + turn * V(a,b,c);
            Block(At(0,.37f,.1f), V(2.62f,.74f,1.12f),wood,true,turn);
            Block(At(0,.77f,.1f), V(2.84f,.12f,1.28f),ivory,false,turn);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(At(side*1.22f,1.33f,.55f),V(.12f,2.66f,.12f),wire,false,turn);
                Block(At(side*1.22f,1.10f,-.55f),V(.12f,2.2f,.12f),wire,false,turn);
                Beam(At(side*1.39f,2.58f,.8f),At(side*1.39f,2.07f,-.91f),.12f,.08f,ivory);
            }

            for (int stripe = 0; stripe < 9; stripe++)
            {
                float lo = -1.42f + stripe * .315f;
                float hi = lo + .315f;
                Material color = stripe % 3 == 0 ? ivory : awning;
                DrawFace(new[] { At(lo,2.59f,.82f), At(hi,2.59f,.82f), At(hi,2.08f,-.91f), At(lo,2.08f,-.91f) },
                    Vector3.up, color);
                DrawFace(new[] { At(lo,2.08f,-.91f), At(hi,2.08f,-.91f), At(hi-.05f,1.88f,-.91f), At(lo+.05f,1.88f,-.91f) },
                    turn * Vector3.back, color);
            }

            for (int i = 0; i < 5; i++)
            {
                float height = .14f + (i%3)*.084f;
                Cylinder(At(-.89f+i*.44f,.83f+height*.5f,-.02f),V(.27f,height,.27f),
                    i%2 == 0 ? glass : teal);
                Cylinder(At(-.89f+i*.44f,.88f+height,-.02f),V(.20f,.07f,.20f),ochre);
            }
        }

        void Chapel()
        {
            const float center = -5;
            const float front = 10.15f;
            const float back = 16.5f;
            Block(V(center,1.73f,(front+back)/2),V(5.7f,3.46f,back-front),slate,true);

            // Steps are the same dimensions in the deck mesh and collision.
            Block(V(center,.075f,9.04f),V(3.1f,.15f,.60f),stone,true,null,true);
            Block(V(center,.155f,9.38f),V(2.9f,.31f,.59f),ivory,true,null,true);
            Block(V(center,.23f,9.87f),V(2.76f,.46f,.8f),stone,true,null,true);

            Vector3 peakFront = V(center,5.18f,front-.27f), peakBack = V(center,5.18f,back+.28f);
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = center + side*3.05f;
                Vector3 lowFront = V(edge,3.34f,front-.27f), lowBack = V(edge,3.34f,back+.28f);
                DrawFace(new[] { peakFront, peakBack, lowBack, lowFront },Vector3.up,ink);
                Beam(peakFront,lowFront,.11f,.13f,ivory);
                Beam(peakBack,lowBack,.11f,.13f,ivory);
                Beam(lowFront,lowBack,.19f,.14f,wire);

                // Whale-rib buttresses bend out from the folded panels into the yard.
                for (int rib = 0; rib < 3; rib++)
                {
                    float station = 10.8f + rib*2.16f;
                    Vector3 a = V(center+side*3.35f,.08f,station);
                    Vector3 b = V(center+side*3.09f,2.14f,station);
                    Vector3 c = V(center+side*2.64f,3.7f,station);
                    Vector3 d = V(center+side*1.58f,4.38f,station);
                    Beam(a,b,.27f,.39f,ivory,true,true);
                    Beam(b,c,.25f,.33f,ivory);
                    Beam(c,d,.22f,.26f,ivory);
                }

                for (int seam = 1; seam < 5; seam++)
                {
                    float z = Mathf.Lerp(front-.22f,back+.20f,seam/5f);
                    Beam(V(center,5.192f,z),V(edge,3.352f,z),.055f,.047f,slate);
                }
            }

            DrawFace(new[] { V(center-2.85f,3.42f,front), V(center+2.85f,3.42f,front), V(center,5.12f,front) },
                Vector3.back,slate);
            DrawFace(new[] { V(center-2.85f,3.42f,back), V(center+2.85f,3.42f,back), V(center,5.12f,back) },
                Vector3.forward,slate);

            FacadePanel(center,.45f,front-.034f,1.03f,2.31f,ink);
            FacadePanel(center,.51f,front-.057f,.88f,2.15f,ochre);
            FacadePanel(center,.51f,front-.071f,.74f,1.99f,ink);
            Block(V(center-.035f,1.43f,front-.088f),V(.045f,1.76f,.034f),wire);
            Block(V(center+.25f,1.21f,front-.095f),V(.16f,.12f,.05f),lamp);
            FacadePanel(center,3.05f,front-.046f,.78f,1.58f,ivory);
            FacadePanel(center,3.11f,front-.066f,.67f,1.44f,teal);
            FacadePanel(center,3.21f,front-.089f,.36f,1.19f,glass);
            FacadePanel(center,3.35f,front-.105f,.15f,.83f,lamp);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = center + side * 1.94f;
                FacadePanel(x,1.50f,front-.027f,.44f,1.49f,ivory);
                FacadePanel(x,1.59f,front-.052f,.33f,1.28f,glass);
                Block(V(x,2.07f,front-.075f),V(.49f,.07f,.035f),wire);
            }
        }

        void FacadePanel(float x, float y, float z, float halfWidth, float height, Material color)
        {
            DrawFace(new[] { V(x-halfWidth,y,z), V(x+halfWidth,y,z),V(x+halfWidth,y+.65f*height,z),
                V(x,y+height,z),V(x-halfWidth,y+.65f*height,z) },Vector3.back,color);
        }

        void Mosskeeper(float x, float z)
        {
            CircleInlay(V(x,.022f,z),.77f);
            Block(V(x,.42f,z),V(.76f,.84f,.54f),teal);
            Cylinder(V(x,.75f,z+.03f),V(.77f,.55f,.72f),leaf);
            Cylinder(V(x,1.03f,z-.13f),V(.64f,.39f,.69f),teal);
            Cylinder(V(x,1.07f,z-.19f),V(.36f,.25f,.67f),leaf,Quaternion.Euler(0,0,90));
            Block(V(x,1.04f,z-.53f),V(.36f,.14f,.047f),ivory);
            Block(V(x-.15f,1.08f,z-.558f),V(.083f,.091f,.036f),ink);
            Block(V(x+.15f,1.08f,z-.558f),V(.083f,.091f,.036f),ink);
            Beam(V(x-.3f,.6f,z),V(x-.64f,.15f,z-.23f),.17f,.21f,ochre);
            Beam(V(x+.27f,.26f,z+.14f),V(x+.88f,.1f,z+.68f),.18f,.18f,leaf);
            Block(V(x-.22f,.11f,z-.29f),V(.22f,.20f,.42f),slate);
            Block(V(x+.22f,.11f,z-.29f),V(.22f,.20f,.42f),slate);
            ColliderBox("Mosskeeper",V(x,.51f,z),V(.76f,1.02f,.69f),Quaternion.identity,false);
        }

        void Sign(float x, float z)
        {
            Block(V(x,.76f,z),V(.19f,1.52f,.20f),wire,true);
            Block(V(x,1.51f,z),V(.79f,.38f,.15f),ochre);
            Block(V(x-.035f,1.51f,z-.09f),V(.56f,.24f,.053f),ivory);
            Beam(V(x-.22f,1.51f,z-.122f),V(x+.17f,1.51f,z-.122f),.045f,.045f,ink);
            Beam(V(x+.20f,1.51f,z-.122f),V(x+.06f,1.60f,z-.122f),.043f,.043f,ink);
            Beam(V(x+.20f,1.51f,z-.122f),V(x+.06f,1.42f,z-.122f),.043f,.043f,ink);
        }

        void StreetLamp(Vector3 at)
        {
            Cylinder(at + Vector3.up * .08f,V(.32f,.16f,.32f),wire);
            Block(at + Vector3.up * .93f,V(.112f,1.74f,.112f),ink,true);
            Block(at + Vector3.up * 1.91f,V(.30f,.26f,.30f),lamp);
            Cylinder(at + Vector3.up * 2.07f,V(.42f,.10f,.42f),ink);
            Cylinder(at + Vector3.up * 1.74f,V(.38f,.10f,.38f),ink);
        }

        void Bench(float x, float z, float yaw)
        {
            Quaternion turn = Quaternion.Euler(0,yaw,0);
            Vector3 center = V(x,0,z);
            Vector3 At(float a, float b, float c) => center + turn * V(a,b,c);
            Block(At(0,.39f,0),V(1.79f,.14f,.55f),wood,true,turn);
            Block(At(0,.68f,.22f),V(1.79f,.23f,.12f),ivory,false,turn);
            for (int side = -1; side <= 1; side += 2)
                Block(At(side*.71f,.17f,0),V(.14f,.34f,.48f),wire,false,turn);
        }

        void Planter(float x, float z, int variant)
        {
            Vector3 center = V(x,0,z);
            Cylinder(center + Vector3.up*.16f,V(.89f,.32f,.87f),slate);
            Cylinder(center + Vector3.up*.32f,V(.94f,.11f,.91f),ivory);
            Cylinder(center + Vector3.up*.39f,V(.79f,.09f,.78f),leaf);
            ColliderBox("Moss planter",center+Vector3.up*.17f,V(.69f,.34f,.69f),Quaternion.identity,false);

            for (int item = 0; item < 4; item++)
            {
                float angle = (variant*.71f + item*1.57f);
                Vector3 at = center + V(Mathf.Sin(angle)*.22f,.42f,Mathf.Cos(angle)*.22f);
                float height = .20f+(item+variant)%4*.095f;
                if (variant % 3 == 0)
                {
                    Beam(at,at+V(.053f,height,.02f),.08f,.06f,ivory);
                    Cylinder(at+V(.053f,height,.02f),V(.25f,.09f,.25f),lamp);
                }
                else
                {
                    Vector3 stem = at + V(Mathf.Sin(angle)*.15f,height,Mathf.Cos(angle)*.15f);
                    Beam(at,stem,.034f,.04f,teal);
                    Draw(paperPage, Matrix4x4.TRS(stem,Quaternion.Euler(39,angle*Mathf.Rad2Deg,25),
                        V(.27f,.021f,.41f)),item%2 == 0 ? leaf : teal);
                }
            }
        }

        void CircleInlay(Vector3 at, float radius)
        {
            Cylinder(at,V(radius*2,.016f,radius*2),slate);
            Cylinder(at+Vector3.up*.009f,V(radius*1.83f,.01f,radius*1.83f),ivory);
            Cylinder(at+Vector3.up*.016f,V(radius*1.64f,.01f,radius*1.64f),stone);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45;
                Quaternion rotation = Quaternion.Euler(0,angle,0);
                Block(at + Vector3.up*.022f + rotation*V(0,0,radius*.48f),
                    V(.078f,.012f,radius*.40f),i%2 == 0 ? teal : ochre,false,rotation);
            }
        }

        void FarIslands()
        {
            Island("Collapsed shelf", Outline(-30,-8,-22,-11,-19,-5,-20,1,-29,4,-32,1), -2.6f, 6.3f, shelf, false);
            Island("East steam bluff", Outline(21,-4,24,-8,32,-6,35,0,31,7,24,9,21,3), -3.1f, 8.2f, slate, false);
            Island("Behind the chapel", Outline(-19,25,-8,24,1,27,-3,34,-17,35,-21,30), -1.9f, 7.9f, shelf, false);
            Island("North-east shelf", Outline(8,25,17,23,25,24,27,31,21,37,10,35), -4.5f, 7.7f, slate, false);
            Island("Far pier", Outline(-38,22,-32,19,-24,22,-23,29,-29,34,-36,30), -5.1f, 8.4f, slate, false);
            for (int i = 0; i < 7; i++)
            {
                float x = i < 4 ? -17 + i*3.5f : 10 + (i-4)*4;
                float z = 27+(i%3)*1.1f;
                float baseHeight = i < 4 ? -1.9f : -4.5f;
                float height = 1.55f+(i%3)*1.2f;
                Block(V(x,baseHeight+height/2,z),V(2.2f,height,1.66f),slate);
                Block(V(x,baseHeight+height,z),V(2.34f,.18f,1.9f),ink);
                Block(V(x,baseHeight+height*.68f,z-.85f),V(.52f,.35f,.07f),ochre);
            }

            for (int tower = 0; tower < 3; tower++)
            {
                float x = 24 + tower*3;
                for (int side = -1; side <= 1; side += 2)
                    Beam(V(x+side*.52f,-3.15f,1),V(x+side*.22f,1.9f,1),.19f,.22f,ink);
                Block(V(x,1.84f,1),V(.63f,.23f,.62f),wire);
                Block(V(x,2.06f,1),V(.39f,.28f,.39f),lamp);
            }

            Beam(V(24,1.6f,1),V(30,1.6f,1),.08f,.08f,ink);
        }

        void Block(Vector3 center, Vector3 size, Material material, bool solid = false, Quaternion? rotation = null,
            bool walkable = false)
        {
            Quaternion orientation = rotation ?? Quaternion.identity;
            Draw(box, Matrix4x4.TRS(center, orientation, size), material);
            if (solid)
                ColliderBox("Solid " + material.name, center, size, orientation, walkable);
        }

        void Cylinder(Vector3 center, Vector3 size, Material material, Quaternion? rotation = null)
        {
            Draw(round, Matrix4x4.TRS(center, rotation ?? Quaternion.identity, size), material);
        }

        void Beam(Vector3 a, Vector3 b, float width, float height, Material material, bool visible = true, bool solid = false)
        {
            Vector3 axis = b-a;
            float length = axis.magnitude;
            Vector3 up = Mathf.Abs(axis.y) > length*.96f ? Vector3.right : Vector3.up;
            Quaternion rotation = Quaternion.LookRotation(axis,up);
            Vector3 middle = (a+b)*.5f, dimensions = V(width,height,length);
            if (visible)
                Block(middle,dimensions,material,solid,rotation);
            else if (solid)
                ColliderBox("Railing",middle,dimensions,rotation,false);
        }

        void ColliderBox(string title, Vector3 center, Vector3 size, Quaternion rotation, bool walkable)
        {
            var body = MakeChild(title, root);
            body.transform.SetLocalPositionAndRotation(center,rotation);
            var collider = body.AddComponent<BoxCollider>();
            collider.size = size;
            if (walkable)
                walkingSurfaces.Add(collider);
            else
                solidObjects.Add(collider);
        }

        void Surface(string title, Mesh shape)
        {
            var surface = MakeChild(title, root);
            var collider = surface.AddComponent<MeshCollider>();
            collider.sharedMesh = shape;
            walkingSurfaces.Add(collider);
        }

        void DrawFace(Vector3[] vertices, Vector3 facing, Material material, Vector3 offset = default)
        {
            Draw(ConvexFace(vertices,facing),Matrix4x4.Translate(offset),material);
        }

        void Draw(Mesh mesh, Matrix4x4 transform, Material material)
        {
            if (!drawing.TryGetValue(material,out List<CombineInstance> pieces))
            {
                pieces = new List<CombineInstance>();
                drawing.Add(material,pieces);
            }

            pieces.Add(new CombineInstance { mesh = mesh, transform = transform });
        }

        void BatchIllustration()
        {
            foreach (var entry in drawing)
            {
                var layers = MakeChild(entry.Key.name, root);
                var combined = new Mesh { name = entry.Key.name, indexFormat = IndexFormat.UInt32 };
                combined.CombineMeshes(entry.Value.ToArray(),true,true,false);
                layers.AddComponent<MeshFilter>().sharedMesh = combined;
                layers.AddComponent<MeshRenderer>().sharedMaterial = entry.Key;
            }

            // Face meshes that also serve as collision must remain alive.
            var usedAsSurface = new HashSet<Mesh>();
            foreach (Collider surface in walkingSurfaces)
            {
                if (surface is MeshCollider meshCollider)
                    usedAsSurface.Add(meshCollider.sharedMesh);
            }

            var released = new HashSet<Mesh>();
            foreach (List<CombineInstance> batch in drawing.Values)
            {
                foreach (CombineInstance piece in batch)
                {
                    if (!usedAsSurface.Contains(piece.mesh) && released.Add(piece.mesh))
                    {
                        if (Application.isPlaying)
                            Object.Destroy(piece.mesh);
                        else
                            Object.DestroyImmediate(piece.mesh);
                    }
                }
            }

            drawing.Clear();
        }

        static GameObject MakeChild(string title, Transform parent)
        {
            GameObject child;
#if UNITY_EDITOR
            if (!Application.isPlaying && parent != null &&
                (parent.gameObject.hideFlags & HideFlags.DontSaveInEditor) != 0)
                child = UnityEditor.EditorUtility.CreateGameObjectWithHideFlags(title, parent.gameObject.hideFlags);
            else
#endif
                child = new GameObject(title);

            child.transform.SetParent(parent, false);
            return child;
        }

        static Material Stock(string title, int hex, Shader shader, Texture2D texture)
        {
            var material = new Material(shader)
            {
                name = title,
                color = new Color32((byte)(hex >> 16),(byte)(hex >> 8),(byte)hex,255)
            };
            if (texture != null)
                material.mainTexture = texture;
            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness",0);
            if (material.HasProperty("_SpecularHighlights"))
                material.SetFloat("_SpecularHighlights",0);
            if (material.HasProperty("_GlossyReflections"))
                material.SetFloat("_GlossyReflections",0);
            material.DisableKeyword("_SPECULARHIGHLIGHTS_ON");
            material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            material.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
            return material;
        }

        static Vector3 V(float x, float y, float z) => new(x,y,z);

        static Vector2[] Outline(params float[] coords)
        {
            var vertices = new Vector2[coords.Length/2];
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = new Vector2(coords[i*2],coords[i*2+1]);
            return vertices;
        }

        static Mesh ConvexFace(Vector3[] points, Vector3 facing)
        {
            var geometry = new MeshFaces();
            geometry.Add(points,facing);
            return geometry.Create();
        }

        static Mesh BoxMesh()
        {
            const float low = -.5f, high = .5f;
            Vector3 a = V(low,low,low), b = V(high,low,low), c = V(high,low,high), d = V(low,low,high);
            Vector3 e = V(low,high,low), f = V(high,high,low), g = V(high,high,high), h = V(low,high,high);
            var geometry = new MeshFaces();
            geometry.Add(new[] { a,b,c,d }, Vector3.down);
            geometry.Add(new[] { e,f,g,h }, Vector3.up);
            geometry.Add(new[] { a,b,f,e }, Vector3.back);
            geometry.Add(new[] { b,c,g,f }, Vector3.right);
            geometry.Add(new[] { c,d,h,g }, Vector3.forward);
            geometry.Add(new[] { d,a,e,h }, Vector3.left);
            return geometry.Create();
        }

        static Mesh CylinderMesh(int sides)
        {
            var top = new Vector3[sides];
            var bottom = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * 2 * Mathf.PI / sides;
                top[i] = V(.5f*Mathf.Cos(angle),.5f,.5f*Mathf.Sin(angle));
                bottom[i] = top[i]+Vector3.down;
            }

            var geometry = new MeshFaces();
            geometry.Add(top,Vector3.up);
            geometry.Add(bottom,Vector3.down);
            for (int i = 0; i < sides; i++)
            {
                int next = (i+1)%sides;
                Vector3 radial = top[i] + top[next] - Vector3.up;
                geometry.Add(new[] { top[i],top[next],bottom[next],bottom[i] },radial);
            }

            return geometry.Create();
        }

        sealed class MeshFaces
        {
            readonly List<Vector3> vertices = new();
            readonly List<Vector2> uv = new();
            readonly List<int> triangles = new();

            public void Add(Vector3[] face, Vector3 outward)
            {
                Vector3 u = (face[1]-face[0]).normalized;
                Vector3 normal = Vector3.Cross(face[1]-face[0],face[2]-face[0]).normalized;
                Vector3 v = Vector3.Cross(normal,u);
                bool reverse = Vector3.Dot(normal,outward) < 0;
                int first = vertices.Count;
                foreach (Vector3 corner in face)
                {
                    vertices.Add(corner);
                    Vector3 offset = corner-face[0];
                    uv.Add(new Vector2(Vector3.Dot(offset,u),Vector3.Dot(offset,v)));
                }

                for (int i = 1; i < face.Length-1; i++)
                {
                    triangles.Add(first);
                    triangles.Add(first+(reverse ? i+1 : i));
                    triangles.Add(first+(reverse ? i : i+1));
                }
            }

            public Mesh Create()
            {
                var mesh = new Mesh();
                mesh.SetVertices(vertices);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(triangles,0);
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}
