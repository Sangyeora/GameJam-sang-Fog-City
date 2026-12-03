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
        public const string ChapelDoorId = "chapel-door";

        readonly Transform root;
        readonly Mesh box;
        readonly Mesh round;
        readonly Mesh paperPage;
        readonly Material ink, slate, stone, cliff, shelf, ivory, teal, rust, ochre, wire, wood, leaf, glass, lamp;
        readonly Material plum, blue, brick, warmPaper, poolOuter, poolInner;
        int printLayer;
        bool hasWindowLights;
        readonly Dictionary<(Material material, Vector2Int cell), List<CombineInstance>> drawing = new();
        readonly RaycastHit[] pathProbe = new RaycastHit[24];
        readonly HashSet<Collider> walkingSurfaces = new();
        readonly HashSet<Collider> solidObjects = new();
        readonly List<CityPoint> points = new();
        readonly List<Vector3> foldoutSpots = new();

        public Vector3 Spawn { get; }
        public Vector3 ChapelReturn { get; }
        public IReadOnlyList<Vector3> FoldoutSpots => foldoutSpots;
        public IReadOnlyList<CityPoint> Points => points;

        PaperCity(Transform parent)
        {
            root = MakeChild("骨脊城 · Boneback district", parent).transform;
            Spawn = root.TransformPoint(new Vector3(-5, .05f, -13.5f));
            ChapelReturn = root.TransformPoint(new Vector3(-5, .05f, 7.4f));
            hasWindowLights = Application.isPlaying;

            Texture2D stock = Resources.Load<Texture2D>("FogCity/Cardstock");
            Shader shader = Shader.Find("Standard") ?? Shader.Find("Diffuse");
            ink = Stock("Soot ink", 0x293943, shader, stock);
            slate = Stock("Blue-grey print", 0x515D69, shader, stock);
            stone = Stock("Pavement", 0x7C7E84, shader, stock);
            cliff = Stock("Shale edge", 0x3F3F60, shader, stock);
            shelf = Stock("Shale fold", 0x636875, shader, stock);
            ivory = Stock("Bone stock", 0xD8C8A5, shader, stock);
            teal = Stock("Petrol blue", 0x447F78, shader, stock);
            rust = Stock("Oxide red", 0xA95843, shader, stock);
            ochre = Stock("Ochre ink", 0xB88958, shader, stock);
            wire = Stock("Dark bronze", 0x6F5447, shader, stock);
            wood = Stock("Weathered wood", 0x9E806C, shader, stock);
            leaf = Stock("Moss print", 0x64886C, shader, stock);
            glass = Stock("Wine-red glass", 0xB06E78, shader, stock);
            plum = Stock("Heather paper", 0x6E657F, shader, stock);
            blue = Stock("Indigo print", 0x3A4D66, shader, stock);
            brick = Stock("Dried garnet print", 0x925E64, shader, stock);
            warmPaper = Stock("Ochre stock", 0xBC986F, shader, stock);
            poolOuter = Stock("Amber spill", 0x9A7A67, shader, stock);
            poolInner = Stock("Golden spill", 0xB88C68, shader, stock);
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

        internal bool HasWalkingSurfaceAt(Vector3 position)
        {
            Vector3 origin = position + Vector3.up * 4.5f;
            int count = Physics.RaycastNonAlloc(origin,Vector3.down,pathProbe,12f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = pathProbe[i];
                if (walkingSurfaces.Contains(hit.collider) && hit.point.y <= position.y+.63f)
                    return true;
            }

            return false;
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
            District("Outpost bluff", -27, 27, -27, -3, 6.5f, stone,
                Gate(4,-6,3.7f), Gate(4,8,3.36f), Gate(4,17,4.0f),
                Gate(0,-11,4.8f), Gate(0,11,5.2f), Gate(6,-15,5), Gate(2,-15,5));
            District("Chapel bluff", -27, 27, 3, 28, 6.5f, stone,
                Gate(0,-6,3.7f), Gate(0,8,3.36f), Gate(0,17,4.0f),
                Gate(4,-12,4.6f), Gate(4,12,5.2f), Gate(6,13,5), Gate(2,13,5));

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

            EnrichCenter();
            ExpandDistricts();
            FarIslands();

            Point("outpost", "哨站货柜", -5, 0, -13.5f);
            Point("market", "齿轮集市", 7.8f, 0, -10.9f);
            Point("bell-bridge", "钟桥", -6, .55f, 0);
            Point("timber-bridge", "木板回桥", 8, 0, 0);
            Point("chapel-yard", "旧骨礼拜堂", -5, 0, 8.4f);
            Point(ChapelDoorId, "旧骨礼拜堂", -5, .46f, 9.9f, "进入旧骨礼拜堂", "门里亮着一盏灯。");
            Point("north-overlook", "雾海望台", 9.7f, 0, 16.1f);
            Point("sign", "街口路牌", -2, 0, -8, "查看路牌",
                "向西是哨站货柜，沿西侧钟桥跨过雾谷可到旧骨礼拜堂。东侧还有一座木板桥，可以从集市那边绕回来。");
            Point("mosskeeper", "苔痕", -1.4f, 0, 10.35f, "与苔痕说话",
                "帕特里克，来歇一会儿。离下一声钟响还早，我给你讲讲那盏迷路的小灯吧。");
        }

        void ExpandDistricts()
        {
            District("Cableworks", -79,-35,-51,-5,6,plum,
                Gate(2,-15,5), Gate(2,-42.8f,4.2f), Gate(4,-62,4.5f), Gate(4,-47,5.4f));
            District("Old ticket yards", -81,-35,2,51,6,slate,
                Gate(2,13,5), Gate(2,42.8f,4.2f), Gate(0,-62,4.5f), Gate(0,-47,5.4f));
            District("Lantern Row", 35,81,-56,-5,6,plum,
                Gate(6,-15,5), Gate(6,-43,4.2f), Gate(4,49,4.1f), Gate(4,66,5.2f));
            District("Lichen Gardens", 35,80,2,53,6,shelf,
                Gate(6,13,5), Gate(6,43,4.2f), Gate(0,49,4.1f), Gate(0,66,5.2f));
            District("Goods Quay", -32,32,-71,-34,5,slate,
                Gate(2,-43,4.2f), Gate(6,-42.8f,4.2f), Gate(4,-11,4.8f), Gate(4,11,5.2f));
            District("Wind Chime Terrace", -32,32,35,79,5,plum,
                Gate(0,-12,4.6f), Gate(0,12,5.2f), Gate(6,42.8f,4.2f), Gate(2,43,4.2f));

            CrossSpan("East market arc",     17,-3, 17,  3,4.0f,true);
            CrossSpan("West cable landing", -27,-15,-35,-15,5.0f,true);
            CrossSpan("East lantern landing",27,-15, 35,-15,5.0f,false);
            CrossSpan("Ticket bridge",      -27,13,-35, 13,5.0f,false);
            CrossSpan("Garden arcade",       27,13, 35, 13,5.0f,true);
            CrossSpan("Covered quay walk", -11,-27,-11,-34,4.8f,true);
            CrossSpan("Goods ramp",         11,-27, 11,-34,5.2f,false);
            CrossSpan("Chapel rear span",  -12, 28,-12, 35,4.6f,false);
            CrossSpan("High Wind Walk",     12, 28, 12, 35,5.2f,true);
            CrossSpan("Cable causeway",    -62, -5,-62,  2,4.5f,true);
            CrossSpan("West walking bridge",-47,-5,-47,  2,5.4f,false);
            CrossSpan("Lantern pavilion",   49, -5, 49,  2,4.1f,true);
            CrossSpan("Lichen bridge",      66, -5, 66,  2,5.2f,false);
            CrossSpan("Quay service bridge",-35,-42.8f,-32,-42.8f,4.2f,false);
            CrossSpan("Quay east bridge",   32,-43,35,-43,4.2f,true);
            CrossSpan("Wind Patio west",   -35, 42.8f,-32, 42.8f,4.2f,true);
            CrossSpan("Wind Patio east",    32, 43,35, 43,4.2f,false);

            // The broad streets form loops with narrower paths branched into each neighborhood.
            Street(-75,-15,-28,-15,5.2f);
            Street(-62,-48,-62,-6,3.4f);
            Street(-47,-49,-47,-6,4.4f);
            Street(-70,-38,-36,-43,3.0f);
            Street(-63,-30,-50,-25,2.3f);
            Street(-36,13,-76,13,5.1f);
            Street(-62,3,-62,44,3.2f);
            Street(-47,3,-47,48,3.6f);
            Street(-74,34,-40,37,3.0f);
            Street(-49,43,-36,43,4.1f);
            Street(36,-15,76,-15,4.7f);
            Street(49,-52,49,-6,3.3f);
            Street(66,-50,66,-6,3.6f);
            Street(36,-43,73,-43,4.2f);
            Street(52,-31,64,-35,2.4f);
            Street(36,13,76,13,5.0f);
            Street(49,3,49,47,3.6f);
            Street(66,3,66,47,4.1f);
            Street(36,43,75,43,3.8f);
            Street(53,23,63,34,2.6f);
            Street(-31,-43,31,-43,4.6f);
            Street(-11,-68,-11,-34,4.3f);
            Street(11,-67,11,-34,4.4f);
            Street(-23,-58,24,-58,4.7f);
            Street(-31,43,31,43,4.0f);
            Street(-12,35,-12,72,4.9f);
            Street(12,35,12,72,4.3f);
            Street(-24,63,23,63,3.9f);
            Street(-18,69,18,69,2.6f);

            Cableworks();
            TicketYards();
            LanternRow();
            LichenGardens();
            Quay();
            WindTerrace();

            Point("cableworks", "缆索工坊", -55,0,-33);
            Point("ticket-yard", "旧票场", -55,0,26);
            Point("lantern-row", "灯火街", 59,0,-23);
            Point("garden", "地衣花埠", 58,0,30);
            Point("quay", "蒸汽货埠", 0,0,-50);
            Point("wind-terrace", "风钟台", 0,0,59);
            Point("covered-bridge", "集市廊桥", 17,.2f,0);
            Point("quay-sign", "蒸汽货埠", 3.8f,0,-44.8f, "查看货埠路牌",
                "西桥通缆索工坊，东桥通灯火街。两条岔路都能绕回齿轮集市。");
            Sign(3.8f,-44.8f);
            Point("wind-sign", "风钟台", 1.2f,0,60.4f, "查看风钟台路牌",
                "风从地衣花埠吹来。沿台地两侧的桥，可以绕回旧骨礼拜堂。");
            Sign(1.2f,60.4f);

            Foldouts(-59,-16,-48,-27,-65,-37,-50,-46,-65,10,-51,19,-59,32,-45,41,
                47,-16,65,-19,60,-35,69,-45,46,15,63,25,52,37,72,41,
                -9,-39,6,-41,-15,-54,13,-63,-15,42,10,47,-9,57,14,67);
        }

        void EnrichCenter()
        {
            Street(-25,-15,-13,-15,3.6f);
            Street(-6,-17,-11,-26,3.4f);
            Street(8,-15,24,-15,4.4f);
            Street(11,-26,11,-18,4.9f);
            Street(17,-13,17,-3,4.3f);
            Street(-26,13,-12,13,4.1f);
            Street(8,13,26,13,3.8f);
            Street(17,3,17,13,3.3f);
            Street(-12,15,-12,28,3.8f);
            Street(12,15,12,28,5.0f);

            Shop(-19,-9,3.7f,4.2f,3.2f,brick,0,0);
            Shop(-17.8f,-21,4,4.8f,3.7f,teal,0,1);
            Shop(-5,-22,4.5f,3.8f,3.4f,blue,0,2);
            Shop(3,-23,3.9f,4.2f,2.8f,plum,-14,0);
            Shop(17,-21,4.2f,4.8f,4.3f,brick,10,1);
            Shop(21,-9,3.7f,4.1f,3.3f,ochre,90,2);
            Shop(-19,8,4.7f,3.8f,3.5f,plum,0,2);
            Shop(-18.3f,19,4.0f,4.2f,3.4f,brick,-8,1);
            Shop(-19,24,4.6f,3.9f,3.0f,blue,5,0);
            Shop(-6,22,4.5f,4.3f,3.4f,teal,0,0);
            Shop(1,22,4.5f,4.1f,4.0f,plum,0,1);
            Shop(7,24,3.7f,3.8f,3.1f,brick,0,2);
            Shop(19,20,5.5f,4.7f,3.5f,blue,-8,0);
            CoveredArcade(V(8,0,-15.1f),V(13.2f,0,-15.1f),3.3f,plum);

            Grove(-21,-6,.95f,0);
            Grove(5,-6.3f,.84f,2);
            Grove(10,-7.3f,.8f,1);
            Grove(-14.8f,8.5f,1.1f,0);
            Grove(22,9.2f,.85f,2);
            Grove(4.7f,18,.77f,1);
            Grove(15.8f,23,1.3f,0);
            Salvage(-16.3f,-11.1f,1);
            Salvage(-12,-16.1f,0);
            Salvage(18.5f,-12,2);
            Salvage(13.6f,8.5f,0);
            Salvage(-10.4f,17.5f,1);
            Banner(V(-17,3.95f,-14.92f),V(-9.6f,3.56f,-15.9f),true);
            Banner(V(2.7f,3.75f,-12.0f),V(11.4f,3.74f,-10.4f),false);
            Banner(V(-10.2f,3.3f,19.2f),V(-.6f,3.65f,19.7f),true);
            Foldouts(-4,-5.9f,-4.1f,5.1f,10.6f,5.2f,-4.3f,-10.7f,6.1f,-9.4f,1.2f,-10.2f,
                -11.7f,-20.3f,13.9f,-14.2f,-15.1f,12.6f,-10.8f,25.7f,11.9f,25.3f,18.1f,6.7f);
        }

        void Foldouts(params float[] locations)
        {
            for (int i = 0; i < locations.Length; i += 2)
                foldoutSpots.Add(root.TransformPoint(V(locations[i],.005f,locations[i+1])));
        }

        void CrossSpan(string name, float x1, float z1, float x2, float z2, float width, bool covered)
        {
            Vector3 origin = V(x1,0,z1);
            Vector3 endpoint = V(x2,0,z2);
            Vector3 forward = (endpoint-origin).normalized;
            Vector3 right = Vector3.Cross(Vector3.up,forward);
            Vector3 near = origin-forward*.76f + Vector3.up*.035f;
            Vector3 far = endpoint+forward*.76f + Vector3.up*.035f;
            Vector3 a = near-right*width*.5f, b = near+right*width*.5f;
            Vector3 c = far+right*width*.5f, d = far-right*width*.5f;
            Mesh deck = ConvexFace(new[] { a,b,c,d },Vector3.up);
            Draw(deck,Matrix4x4.identity,covered ? wood : stone);
            Surface(name,deck);
            Rail(a,d,false);
            Rail(b,c,false);
            Beam(a+Vector3.down*.16f,d+Vector3.down*.16f,.38f,.29f,ink);
            Beam(b+Vector3.down*.16f,c+Vector3.down*.16f,.38f,.29f,ink);
            for (int i = 1, count = Mathf.CeilToInt(Vector3.Distance(near,far)/.46f); i < count; i++)
            {
                Vector3 center = Vector3.Lerp(near,far,(float)i/count)+Vector3.up*.008f;
                Beam(center-right*(width*.47f),center+right*(width*.47f),.026f,.015f,wire);
            }

            if (covered)
                CoveredArcade(near+forward*.25f,far-forward*.25f,width,plum);
        }

        void CoveredArcade(Vector3 start, Vector3 end, float width, Material roof)
        {
            Vector3 direction = (end-start).normalized, side = Vector3.Cross(Vector3.up,direction);
            Vector3 Edge(Vector3 at, float crossed, float raised) => at+side*crossed+Vector3.up*raised;
            const float eaves = 2.62f, peak = 3.38f;
            float overhang = width*.5f+.20f;
            Vector3 ridgeStart = Edge(start-direction*.12f,0,peak);
            Vector3 ridgeEnd = Edge(end+direction*.12f,0,peak);
            int bays = Mathf.Max(2,Mathf.CeilToInt(Vector3.Distance(start,end)/2.8f));

            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 outerStart = Edge(start-direction*.19f,overhang*sign,eaves);
                Vector3 outerEnd = Edge(end+direction*.19f,overhang*sign,eaves);
                RoofLeaf(ridgeStart,ridgeEnd,outerEnd,outerStart,roof,0);
                Beam(outerStart,outerEnd,.12f,.11f,warmPaper);
                if (sign == 1)
                    Beam(ridgeStart,ridgeEnd,.16f,.14f,ink);
                for (int i = 0; i <= bays; i++)
                {
                    Vector3 station = Vector3.Lerp(start,end,(float)i/bays);
                    Vector3 leg = Edge(station,sign*(width*.5f+.13f),.02f);
                    Vector3 post = leg+Vector3.up*(eaves-.06f);
                    Beam(leg,post,.26f,.23f,ink,true,true);
                    Beam(post,Edge(station,sign*(width*.5f-.61f),eaves-.46f),.13f,.16f,warmPaper);
                    if (i == bays/2)
                    {
                        Vector3 bulb = Edge(station,sign*(width*.5f-.34f),2.14f);
                        Block(bulb,V(.22f,.28f,.24f),lamp);
                        Block(bulb+Vector3.up*.165f,V(.28f,.075f,.31f),ink);
                    }
                }
            }
        }

        void Street(float x1, float z1, float x2, float z2, float width)
        {
            // Each crossing is a different paper print layer. Seams sit between their
            // street's surface and the next layer so intersecting strips never fight.
            float layer = .009f + (++printLayer)*.0019f;
            Vector3 a = V(x1,layer,z1), b = V(x2,layer,z2);
            Vector3 right = Vector3.Cross(Vector3.up,(b-a).normalized);
            Beam(a,b,width,.0002f,ink);
            Beam(a+Vector3.up*.0006f,b+Vector3.up*.0006f,width-.12f,.0002f,shelf);
            int slabs = Mathf.CeilToInt(Vector3.Distance(a,b)/1.35f);
            for (int i = 1; i < slabs; i++)
            {
                Vector3 mid = Vector3.Lerp(a,b,(float)i/slabs)+Vector3.up*.00125f;
                float skip = (i%4)*.11f;
                Beam(mid-right*(width*.43f-skip),mid+right*(width*.43f),.028f,.00015f,slate);
                if (width > 4.5f && i%3 == 0)
                    Beam(mid+right*width*.28f,mid+right*width*.41f+Vector3.up*.0003f,.045f,.00015f,warmPaper);
            }
        }

        // Each neighborhood has a distinct silhouette, a busy edge and an open gathering place.
        void Cableworks()
        {
            Shop(-71,-23,6.4f,5.1f,4.3f,blue,0,2);
            Shop(-72,-31,5.1f,4.8f,3.7f,brick,-7,1);
            Shop(-55,-43,7.7f,5.6f,4.6f,teal,12,2);
            Shop(-44,-32,4.6f,5.2f,4f,plum,90,0);
            Shop(-54,-11,4.9f,4.3f,3.4f,brick,0,0);
            Shop(-70,-8.8f,4.2f,4.1f,3.2f,teal,0,1);
            VentStack(-70,-26.9f,5.7f,1.32f);
            VentStack(-67.4f,-28.3f,6.8f,1.02f);
            VentStack(-50.6f,-43.7f,4.9f,.96f);
            CoveredArcade(V(-59,0,-35),V(-49.5f,0,-35),3.1f,brick);
            Spool(-58.7f,-39.2f,1.04f);
            Spool(-57.8f,-40.4f,.67f);
            Spool(-43.4f,-30,.88f);
            Salvage(-68,-24.8f,2);
            Salvage(-52,-42,1);
            Salvage(-54,-13.6f,1);
            StreetLamp(V(-60,0,-16.5f));
            StreetLamp(V(-45,0,-23));
            Grove(-74,-39,1.08f,0);
            Grove(-67,-46,.83f,2);
            Grove(-52,-8.5f,.74f,1);
            Banner(V(-66,3.7f,-32),V(-57,3.7f,-30),true);
        }

        void TicketYards()
        {
            Shop(-72,7,5.1f,4.4f,3.4f,blue,5,0);
            Shop(-69,19.9f,4.7f,5.3f,3.8f,ochre,0,2);
            Shop(-57,8,4.7f,4.2f,3.1f,brick,0,1);
            Shop(-40,21,4.4f,4.7f,3.5f,plum,90,1);
            Shop(-56,27.8f,5.1f,4.9f,3.2f,teal,-6,0);
            Shop(-70,42,5.4f,4.3f,3.8f,brick,14,1);
            Shop(-53,45.8f,6.2f,5.0f,4.2f,plum,0,2);
            Shop(-42,47,4.7f,4.3f,3.3f,blue,0,0);
            CoveredArcade(V(-65,0,27),V(-65,0,36),3.7f,blue);
            CircleInlay(V(-54,.028f,19),1.53f);
            Stall(-56.7f,20.5f,brick,67);
            Stall(-49.5f,20.5f,teal,273);
            Bench(-55.4f,17.1f,14);
            Grove(-73,11,1.4f,2);
            Grove(-72,27,1.04f,0);
            Grove(-57,40.1f,.9f,1);
            Grove(-40,34.8f,1.1f,2);
            Salvage(-50,46,2);
            Salvage(-70,17.5f,0);
            StreetLamp(V(-58,0,32.6f));
            StreetLamp(V(-45,0,16.4f));
            Banner(V(-58.8f,3.73f,23.7f),V(-49.1f,3.67f,22.8f),false);
        }

        void LanternRow()
        {
            Shop(40,-22,4.1f,5.1f,3.4f,brick,17,1);
            Shop(56,-22,5.3f,4.2f,3.7f,plum,0,0);
            Shop(62,-23.9f,4.0f,4.0f,3.4f,blue,0,2);
            Shop(74,-20,5.7f,4.3f,3.7f,brick,12,1);
            Shop(55,-29,4.3f,5.3f,4.2f,blue,0,2);
            Shop(69,-33,4.6f,4.0f,3.1f,teal,-20,1);
            Shop(40,-34,5.0f,4.5f,3.46f,ochre,0,0);
            Shop(51,-50,4.9f,5.4f,3.9f,brick,10,0);
            Shop(63,-51,4.7f,4.3f,3.8f,teal,0,2);
            Shop(72,-47.5f,5.8f,3.5f,3.3f,plum,0,1);
            CoveredArcade(V(53.6f,0,-18),V(62,0,-18),2.9f,brick);
            CoveredArcade(V(55.8f,0,-36.5f),V(63,0,-36.5f),3.2f,blue);
            Banner(V(54.0f,3.32f,-19.7f),V(62.7f,3.39f,-21.7f),false);
            Banner(V(50.3f,3.65f,-28.5f),V(58.8f,3.54f,-30),true);
            Stall(60,-39.2f,ochre,0);
            Stall(61,-46,brick,180);
            Grove(41,-11.6f,1.05f,0);
            Grove(72,-12.0f,1.12f,1);
            Grove(74,-35,1.3f,2);
            Grove(46,-51,.82f,0);
            Salvage(60,-22,1);
            Salvage(68,-39.8f,2);
            StreetLamp(V(43,0,-17.7f));
            StreetLamp(V(70,0,-18.7f));
            StreetLamp(V(63,0,-42));
        }

        void LichenGardens()
        {
            Shop(43,22,5.4f,4.3f,3.28f,teal,0,1);
            Shop(56,9,4.7f,4.7f,3.0f,plum,0,0);
            Shop(71,6.8f,4.8f,4.5f,4.1f,blue,0,2);
            Shop(74,20,5.3f,4.4f,3.7f,brick,90,1);
            Shop(44,33,5.1f,5.4f,3.6f,plum,-12,2);
            Shop(59,44,5.6f,4.6f,3.1f,teal,0,0);
            Shop(70,48,5.4f,4.2f,3.5f,blue,0,1);
            CoveredArcade(V(54,0,25.2f),V(62,0,31.6f),3.0f,teal);
            Grove(54,18.6f,1.18f,2);
            Grove(60,20.8f,1.31f,1);
            Grove(57,37.4f,1.44f,0);
            Grove(53,34,1.1f,2);
            Grove(66.8f,34.8f,.92f,1);
            Grove(73,31.6f,1.12f,0);
            Grove(68,39.5f,1.36f,2);
            Grove(44,46.2f,.93f,1);
            Grove(54,47.2f,.92f,0);
            CircleInlay(V(59,.028f,34),1.75f);
            Bench(60.8f,34.6f,-12);
            Bench(63.8f,18.4f,31);
            Planter(55.7f,33.8f,0);
            Planter(64.9f,25.2f,3);
            Planter(70,34.6f,6);
            StreetLamp(V(43,0,11.1f));
            StreetLamp(V(51,0,22.1f));
            StreetLamp(V(63,0,40.2f));
        }

        void Quay()
        {
            Shop(-23,-49,7.3f,6.4f,4.65f,blue,0,2);
            Shop(-24,-59,6.8f,5.5f,3.8f,brick,0,1);
            Shop(-19,-65,5.2f,4.6f,3.7f,teal,-14,0);
            Shop(19,-52,7.2f,5.0f,4.3f,plum,0,2);
            Shop(25,-57,5.4f,4.5f,3.7f,blue,83,1);
            Shop(19,-64,5.4f,4.7f,3.8f,brick,0,0);
            Cargo(-7,0,-52,brick);
            Cargo(-7,1.5f,-52,ochre);
            Cargo(-3.4f,0,-52,blue);
            Cargo(-7,0,-62,teal);
            Cargo(-3.4f,0,-62,ochre);
            Cargo(7.2f,0,-66,blue);
            VentStack(21.7f,-51.2f,5.2f,.89f);
            VentStack(24.2f,-51.8f,6.0f,.8f);
            CoveredArcade(V(3,0,-46.6f),V(10.7f,0,-46.6f),3.4f,blue);
            Spool(4.9f,-62.2f,.88f);
            Spool(-16.9f,-53.7f,1.04f);
            Salvage(-22,-55,2);
            Salvage(1,-53.2f,1);
            Salvage(16.2f,-56.6f,2);
            Grove(25,-47.2f,1.1f,2);
            Grove(-19.2f,-38.4f,.89f,1);
            StreetLamp(V(-9,0,-47.2f));
            StreetLamp(V(12.8f,0,-54.8f));
            Banner(V(-6.9f,3.55f,-49.5f),V(1.1f,3.6f,-49.8f),true);
        }

        void WindTerrace()
        {
            Shop(-24,52,5.2f,5.1f,3.7f,brick,0,0);
            Shop(-18,57,4.7f,4.4f,3.33f,plum,12,1);
            Shop(-21,67.2f,5.5f,4.6f,3.8f,blue,0,2);
            Shop(-20,73.5f,4.4f,4.6f,3.3f,teal,0,1);
            Shop(19,48.1f,4.9f,5.1f,3.7f,blue,-10,2);
            Shop(22,56,5.8f,4.9f,4.1f,brick,0,0);
            Shop(20,71,4.9f,4.5f,3.25f,teal,0,1);
            CoveredArcade(V(-13,0,48.8f),V(-5,0,50.5f),3.0f,plum);
            CoveredArcade(V(5,0,56),V(10.7f,0,59.2f),3.3f,brick);
            Tower(0,67);

            // Broad low treads in front of the wind tower.
            Block(V(0,.07f,63.2f),V(8,.14f,1.1f),shelf,true,null,true);
            Block(V(0,.14f,64.1f),V(7.7f,.28f,1.1f),plum,true,null,true);
            Block(V(0,.21f,65.65f),V(7.4f,.42f,2.4f),stone,true,null,true);
            CircleInlay(V(0,.035f,58.3f),2.05f);
            Bench(-7.4f,64.2f,75);
            Bench(7.3f,64.2f,106);
            Grove(-24,40,1.2f,2);
            Grove(-11,57.1f,1.09f,0);
            Grove(-7,71,1.5f,2);
            Grove(6,72,1.47f,1);
            Grove(26,61,1.27f,0);
            Grove(22.4f,44.3f,.96f,2);
            StreetLamp(V(-7.2f,0,56));
            StreetLamp(V(2.2f,0,61));
            StreetLamp(V(8.2f,0,67));
            Banner(V(-7,3.24f,51.8f),V(4,3.4f,52.2f),false);
        }

        void Tower(float x, float z)
        {
            Vector3 at = V(x,0,z);
            Block(at+Vector3.up*1.95f,V(4.76f,3.9f,3.3f),ink,true);
            Block(at+Vector3.up*2.18f,V(4.39f,2.9f,3.35f),blue);
            Block(at+Vector3.up*4.92f,V(3.38f,2.1f,2.62f),plum);
            Block(at+Vector3.up*6.04f,V(3.57f,.26f,2.82f),warmPaper);
            ClockFace(x,4.95f,z-1.33f,-1f);
            ClockFace(x,4.95f,z+1.33f,1f);
            for (int i = -1; i <= 1; i++)
            {
                float px = x+i*1.24f;
                FacadePanel(px,2.21f,z-1.712f,.42f,1.05f,ivory);
                FacadePanel(px,2.29f,z-1.733f,.315f,.85f,lamp);
            }

            Vector3 ridgeA = at+V(0,7.25f,-1.51f), ridgeB = at+V(0,7.25f,1.51f);
            RoofLeaf(ridgeA,ridgeB,at+V(-1.98f,6.01f,1.59f),at+V(-1.98f,6.01f,-1.59f),blue,2);
            RoofLeaf(ridgeA,ridgeB,at+V(1.98f,6.01f,1.59f),at+V(1.98f,6.01f,-1.59f),plum,1);
            Beam(ridgeA,ridgeB,.17f,.13f,ivory);
            Cylinder(at+V(0,7.57f,0),V(.21f,.72f,.21f),ink);
            Beam(at+V(-.62f,7.89f,.15f),at+V(.62f,7.89f,.15f),.11f,.09f,warmPaper);
        }

        void Shop(float x, float z, float width, float depth, float eaves, Material wall, float yaw, int silhouette)
        {
            Quaternion turn = Quaternion.Euler(0,yaw,0);
            Vector3 At(float a, float b, float c) => V(x,0,z)+turn*V(a,b,c);
            float hw = width*.5f, hz = depth*.5f;
            Block(At(0,eaves*.5f,0),V(width,eaves,depth),wall,true,turn);
            Block(At(0,.19f,0),V(width+.12f,.36f,depth+.15f),ink,false,turn);
            Block(At(0,eaves-.17f,0),V(width+.16f,.163f,depth+.16f),warmPaper,false,turn);
            float ridge = eaves+(silhouette == 1 ? width*.30f : width*.24f);
            float bend = (silhouette-1)*width*.11f;
            float recess = silhouette == 2 ? hz*.62f : hz+.25f;
            Material roof = silhouette == 1 ? plum : blue;
            Vector3 ridgeA = At(bend,ridge,-recess), ridgeB = At(bend,ridge,hz+.22f);
            for (int sign = -1; sign <= 1; sign+=2)
            {
                float lip = sign*(hw+.25f);
                RoofLeaf(ridgeA,ridgeB,At(lip,eaves+.02f,hz+.35f),At(lip,eaves-.015f,-hz-.35f),roof,
                    (silhouette+sign+4)%3);
                Beam(At(lip,eaves+.02f,hz+.35f),At(lip,eaves-.015f,-hz-.35f),.09f,.14f,wire);
            }

            Beam(ridgeA,ridgeB,.14f,.10f,ivory);
            DrawFace(new[] { At(-hw,eaves,-hz-.012f),At(hw,eaves,-hz-.012f),ridgeA },
                turn*Vector3.back,wall);
            DrawFace(new[] { At(-hw,eaves,hz+.008f),At(hw,eaves,hz+.008f),ridgeB },
                turn*Vector3.forward,wall);

            float face = -hz;
            float step = width*.22f;
            float sill = eaves*.43f;
            bool litShop = silhouette != 2;
            TimberPanel(At(-hw+.13f,eaves*.53f,face-.045f),eaves*.85f,.10f,turn);
            TimberPanel(At(hw-.13f,eaves*.53f,face-.045f),eaves*.85f,.10f,turn);
            float doorway = silhouette == 0 ? 0 : step*.52f;
            Block(At(doorway,.81f,face-.061f),V(width*.244f,1.61f,.087f),ink,false,turn);
            Block(At(doorway,.88f,face-.113f),V(width*.185f,1.43f,.04f),wire,false,turn);
            Block(At(doorway+.15f,.81f,face-.144f),V(.09f,.083f,.036f),ochre,false,turn);

            Window(At(-step*1.38f,sill,face-.069f),width*.199f,eaves*.309f,turn,true);
            Window(At(step*1.35f,sill+.05f,face-.069f),width*.193f,eaves*.34f,turn,litShop);
            Window(At(silhouette == 0 ? 0 : step*.4f,eaves*.805f,face-.085f),
                width*.175f,eaves*.177f,turn,silhouette == 1);

            if (silhouette == 0)
            {
                Vector3 a = At(-hw*.78f,sill+.52f,face-.07f), b = At(hw*.76f,sill+.52f,face-.07f);
                Vector3 c = At(hw*.82f,sill+.24f,face-.77f), d = At(-hw*.82f,sill+.24f,face-.77f);
                RoofLeaf(a,b,c,d,wall,1);
            }
            else
            {
                float chimneyX = -hw*.56f;
                Cylinder(At(chimneyX,ridge-.10f,hz*.46f),V(.43f,1.33f,.53f),ink);
                Cylinder(At(chimneyX,ridge+.59f,hz*.46f),V(.64f,.22f,.67f),wire);
                Cylinder(At(chimneyX,ridge+.726f,hz*.46f),V(.53f,.075f,.56f),slate);
            }

            for (int side = -1; side <= 1; side+=2)
            {
                Quaternion facingSide = turn*Quaternion.Euler(0,side == -1 ? 90 : -90,0);
                Window(At(side*(hw+.065f),eaves*.53f,hz*.27f),depth*.24f,eaves*.29f,
                    facingSide,side > 0);
            }

            FloorGlow(At(-step*1.38f,0,face-.69f),turn,width*.25f,.84f);
            if (litShop)
                FloorGlow(At(step*1.35f,0,face-.67f),turn,width*.23f,.72f);
            if (hasWindowLights && silhouette == 1)
                LitPool(At(-step*1.13f,1.46f,face-.51f));
        }

        void TimberPanel(Vector3 center, float height, float width, Quaternion turn)
        {
            Block(center,V(width,height,.083f),wire,false,turn);
            Block(center+turn*V(-width*.31f,0,-.047f),V(.024f,height*.94f,.027f),warmPaper,false,turn);
        }

        void Window(Vector3 at, float width, float height, Quaternion turn, bool litWindow)
        {
            Block(at,V(width+.199f,height+.21f,.11f),ink,false,turn);
            Block(at+turn*V(0,0,-.069f),V(width+.11f,height+.12f,.058f),warmPaper,false,turn);
            Block(at+turn*V(0,0,-.112f),V(width,height,.050f),litWindow ? lamp : plum,false,turn);
            Block(at+turn*V(0,0,-.145f),V(.044f,height+.014f,.036f),wire,false,turn);
            Block(at+turn*V(0,.019f,-.147f),V(width*.996f,.044f,.038f),wire,false,turn);
            Block(at+turn*V(0,-height*.55f,-.116f),V(width+.20f,.103f,.164f),ivory,false,turn);
        }

        void FloorGlow(Vector3 center, Quaternion turn, float width, float depth)
        {
            Vector3 At(float a, float b, float c) => center+turn*V(a,b,c);
            DrawFace(new[] { At(-width*.81f,.075f,-depth),At(width*.65f,.075f,-depth*.86f),
                At(width*.47f,.075f,depth*.71f),At(-width*.41f,.075f,depth*.8f) },Vector3.up,poolOuter);
            DrawFace(new[] { At(-width*.42f,.077f,-depth*.57f),At(width*.40f,.077f,-depth*.51f),
                At(width*.32f,.077f,depth*.61f),At(-width*.27f,.077f,depth*.63f) },Vector3.up,poolInner);
        }

        void LitPool(Vector3 at)
        {
            var glow = MakeChild("Amber light",root);
            glow.transform.localPosition = at;
            var point = glow.AddComponent<Light>();
            point.type = LightType.Point;
            point.color = new Color(1f,.67f,.33f);
            point.range = 4.4f;
            point.intensity = 1.4f;
            point.shadows = LightShadows.None;
            point.renderMode = LightRenderMode.Auto;
        }

        // Thin sheets and uneven shingle courses leave dark seams and exposed cut-paper edges.
        void RoofLeaf(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Material material, int variant)
        {
            Vector3 up = Vector3.Cross(b-a,d-a).normalized;
            if (up.y < 0)
                up = -up;
            var sheets = new Dictionary<Material, MeshFaces>();
            void Layer(Vector3[] face, Vector3 normal, Material stock, Vector3 offset)
            {
                if (!sheets.TryGetValue(stock,out MeshFaces sheet))
                {
                    sheet = new MeshFaces();
                    sheets.Add(stock,sheet);
                }

                for (int i = 0; i < face.Length; i++)
                    face[i] += offset;
                sheet.Add(face,normal);
            }

            Layer(new[] { a,b,c,d },up,ink,Vector3.zero);
            Layer(new[] { a,b,c,d },-up,ink,-up*.037f);
            Layer(new[] { d,c,c-up*.043f,d-up*.043f },Vector3.Cross(c-d,up),warmPaper,Vector3.zero);
            float slope = (d-a).magnitude;
            int rows = Mathf.Clamp(Mathf.CeilToInt(slope/.66f),1,7);
            Vector3 Strip(float z, float y)
            {
                return Vector3.Lerp(Vector3.Lerp(a,b,z),Vector3.Lerp(d,c,z),y);
            }

            for (int row = 0; row < rows; row++)
            {
                float start = row/(float)rows+.009f, end = (row+1f)/rows-.007f;
                float step = 1/(float)Mathf.Max(2,Mathf.CeilToInt((b-a).magnitude/.86f));
                float z0 = .012f;
                int panel = 0;
                while (z0 < .972f)
                {
                    float z1 = Mathf.Min(.992f,z0+step*(.83f+.11f*((panel+variant+row)%4)));
                    float skew = panel%3==0 ? -.013f : .009f;
                    Vector3[] face = { Strip(z0,start),Strip(z1,start),
                        Strip(z1,end+(panel%2)*.006f),Strip(Mathf.Max(.008f,z0+skew),end) };
                    Material paper = (row+panel*5+variant)%7 == 0 ? shelf : material;
                    float lift = .019f + .0045f*(panel%3);
                    Layer(new[] { face[3],face[2],Strip(z1,end-.013f),Strip(Mathf.Max(.008f,z0+skew),end-.013f) },
                        up, variant == 1 ? warmPaper : slate,up*(lift+.0032f));
                    Layer(face,up,paper,up*lift);
                    z0 = z1+.009f;
                    panel++;
                }
            }

            foreach (var sheet in sheets)
                Draw(sheet.Value.Create(),Matrix4x4.identity,sheet.Key);
        }

        void VentStack(float x, float z, float height, float width)
        {
            Cylinder(V(x,.37f,z),V(width*1.45f,.74f,width*1.4f),ink);
            Cylinder(V(x,height*.51f,z),V(width,height,width),slate);
            for (int band=1; band<6; band++)
                Cylinder(V(x,height*band/6f,z),V(width*1.11f,.095f,width*1.11f),band%2 == 0 ? wire : ink);
            Cylinder(V(x,height+.065f,z),V(width*1.35f,.17f,width*1.35f),ochre);
            Cylinder(V(x,height+.184f,z),V(width*1.11f,.11f,width*1.11f),ink);
            ColliderBox("Vent chimney",V(x,height*.50f,z),V(width*.86f,height,width*.86f),Quaternion.identity,false);
        }

        void Spool(float x, float z, float width)
        {
            Cylinder(V(x,.39f,z),V(width*.91f,.69f,width*.91f),wire);
            Cylinder(V(x,.085f,z),V(width*1.18f,.14f,width*1.18f),ink);
            Cylinder(V(x,.75f,z),V(width*1.21f,.113f,width*1.21f),wood);
            Cylinder(V(x,.821f,z),V(width*.22f,.048f,width*.22f),ink);
            for (int rung = 0; rung < 7; rung++)
                Cylinder(V(x,.14f+rung*.086f,z),V(width*.960f,.031f,width*.960f),rung%2==0 ? ink : ochre);
            ColliderBox("Cable spool",V(x,.39f,z),V(width*.99f,.78f,width*.99f),Quaternion.identity,false);
        }

        void Salvage(float x, float z, int variant)
        {
            Crate(x,z,.87f);
            Crate(x+.88f,z+.28f,.59f);
            if (variant == 0)
                Crate(x-.49f,z+.72f,.46f);
            else if (variant == 1)
                Spool(x-.73f,z+.68f,.61f);
            else
                Planter(x-.8f,z+.45f,3);
        }

        void Grove(float x, float z, float scale, int variation)
        {
            Vector3 origin = V(x,0,z);
            int trees = variation == 1 ? 3 : 2;
            for (int plant = 0; plant < trees; plant++)
            {
                Vector3 foot = origin+V((plant == 2 ? -1.25f : plant*.83f)*scale,0,(plant*(plant==2 ? -.43f : .62f))*scale);
                float size = scale*(plant == 0 ? 1f : .52f+plant*.065f);
                for (int wing = 0; wing < 2; wing++)
                {
                    Quaternion turn = Quaternion.Euler(0,variation*19+wing*91+plant*14,0);
                    Shoots(foot,turn,size,variation);
                }

                ColliderBox("Tree foot",foot+Vector3.up*(size*.31f),V(size*.29f,size*.62f,size*.29f),Quaternion.identity,false);
            }

            DrawFace(new[] { origin+V(-1.02f*scale,.095f,-.65f*scale), origin+V(.8f*scale,.095f,-.57f*scale),
                origin+V(1.33f*scale,.095f,.51f*scale),origin+V(.1f*scale,.095f,1.24f*scale),
                origin+V(-.97f*scale,.095f,.45f*scale) },Vector3.up,ink);
        }

        void Shoots(Vector3 origin, Quaternion turn, float size, int variation)
        {
            Vector3 At(float a, float b, float c) => origin+turn*V(a*size,b*size,c);
            Vector3 face = turn*Vector3.back;
            Block(At(0,.72f,0),V(.22f*size,1.44f*size,.074f),wire,false,turn);
            for (int i=0; i<4; i++)
            {
                float y = .66f+i*.43f;
                float width = 1.42f-i*.26f;
                float depth = .071f+i*.047f;
                float crook = (i%2 == 0 ? -.09f : .12f);
                Vector3[] leafBody = { At(-width*.54f,y,0),At(width*.49f,y-.057f,0),
                    At(width*.27f,y+.31f,0),At(crook,y+.70f,0),At(-width*.28f,y+.26f,0) };
                DrawFace(leafBody,face,ink,face*depth);
                DrawFace(leafBody,-face,ink,-face*depth);
                Vector3[] print = { At(-width*.48f,y+.04f,0),At(width*.45f,y,0),
                    At(width*.24f,y+.31f,0),At(crook,y+.658f,0),At(-width*.23f,y+.26f,0) };
                Material paper = (i+variation)%3 == 0 ? teal : (variation==1 ? leaf : blue);
                DrawFace(print,face,paper,face*(depth+.008f));
                DrawFace(print,-face,paper,-face*(depth+.008f));
                Beam(At(crook,y+.41f,0)+face*(depth+.019f),At(0,y+.083f,0)+face*(depth+.019f),.018f,.021f,slate);
            }
        }

        void Banner(Vector3 a, Vector3 b, bool hanging)
        {
            Vector3 previous = a;
            for (int section=1;section<=16;section++)
            {
                float t = section/16f;
                Vector3 next = Vector3.Lerp(a,b,t)+Vector3.down*Mathf.Sin(t*Mathf.PI)*.40f;
                Beam(previous,next,.029f,.028f,ink);
                previous = next;
                if (section%3!=1)
                    continue;

                Vector3 side = (b-a).normalized;
                Vector3 start = next-side*.21f;
                Vector3 end = next+side*.22f;
                Material dyed = section%2==0 ? rust : (hanging ? warmPaper : teal);
                Vector3[] flag = { start,end,end+Vector3.down*.44f,start+Vector3.down*.35f };
                Vector3 normal = Vector3.Cross(side,Vector3.down).normalized;
                DrawFace(flag,normal,dyed);
                DrawFace(flag,-normal,dyed,-normal*.012f);
            }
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

        readonly struct BridgeGate
        {
            public readonly int Edge;
            public readonly float Center, Width;

            public BridgeGate(int edge, float center, float width)
            {
                Edge = edge;
                Center = center;
                Width = width;
            }
        }

        static BridgeGate Gate(int edge, float center, float width) => new(edge, center, width);

        void District(string name, float west, float east, float south, float north, float cut, Material floor,
            params BridgeGate[] gates)
        {
            Vector2[] shore = Outline(west+cut,south,east-cut,south,east,south+cut,east,north-cut,
                east-cut,north,west+cut,north,west,north-cut,west,south+cut);
            int variation = (int)(Mathf.Abs(west + south)) % 4;
            Island(name, shore, 0, 7.8f + variation, floor, true);

            // Cardinal edges are split precisely at bridge decks. Diagonal corners have no openings.
            for (int edge = 0; edge < shore.Length; edge++)
            {
                Vector2 a = shore[edge];
                Vector2 b = shore[(edge+1)%shore.Length];
                bool acrossX = edge == 0 || edge == 4;
                float axisA = acrossX ? a.x : a.y;
                float axisB = acrossX ? b.x : b.y;
                var breaks = new List<Vector2>();
                foreach (BridgeGate gate in gates)
                {
                    if (gate.Edge != edge)
                        continue;
                    float center = Mathf.InverseLerp(axisA,axisB,gate.Center);
                    float half = gate.Width*.5f/Mathf.Abs(axisA-axisB);
                    breaks.Add(new Vector2(center-half,center+half));
                }

                breaks.Sort((left,right) => left.x.CompareTo(right.x));
                float sectionStart = 0f;
                foreach (Vector2 gap in breaks)
                {
                    Parapet(Vector2.Lerp(a,b,sectionStart), Vector2.Lerp(a,b,gap.x));
                    sectionStart = gap.y;
                }

                Parapet(Vector2.Lerp(a,b,sectionStart), b);
            }
        }

        void Parapet(Vector2 a, Vector2 b)
        {
            Rail(V(a.x,0,a.y),V(b.x,0,b.y),true);
        }

        void Rail(Vector3 a, Vector3 b, bool stoneBase)
        {
            float length = Vector3.Distance(a, b);
            if (length < .04f)
                return;

            int segments = Mathf.Max(1,Mathf.CeilToInt(length / (stoneBase ? 3.4f : 2.05f)));
            Material field = stoneBase ? slate : wood;
            Material rim = stoneBase ? ivory : ochre;
            Beam(a + Vector3.up * .76f, b + Vector3.up * .76f, .34f, 1.52f, field);
            Beam(a + Vector3.up * 1.55f, b + Vector3.up * 1.55f, .43f, .10f, rim);
            Beam(a + Vector3.up * .22f, b + Vector3.up * .22f, .37f, .21f, ink);
            // The protective core also covers the largest jump allowed in CityTuning.
            Beam(a + Vector3.up * 1.63f, b + Vector3.up * 1.63f, .55f, 3.34f, field, false, true);

            Vector3 along = (b-a).normalized;
            Vector3 right = Vector3.Cross(Vector3.up,along).normalized;
            Quaternion facing = Quaternion.LookRotation(along);
            for (int i = 0; i < segments; i++)
            {
                float station = (i+.5f)/segments;
                Vector3 center = Vector3.Lerp(a,b,station);
                Block(center + Vector3.up*.77f,V(.46f,1.54f,.24f),ink,false,facing);
                Block(center + Vector3.up*1.63f,V(.51f,.14f,.30f),rim,false,facing);
                if (!stoneBase || i%2 == 0)
                {
                    Vector3 front = center+right*.237f+Vector3.up*.79f;
                    Block(front,V(.021f,.17f,.12f),lamp,false,facing);
                    Block(front-right*.474f,V(.021f,.17f,.12f),lamp,false,facing);
                }
            }
        }

        void Road(float x, float z, float width, float depth)
        {
            if (depth > width)
                Street(x,z-depth*.5f,x,z+depth*.5f,width);
            else
                Street(x-width*.5f,z,x+width*.5f,z,depth);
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

        void ClockFace(float x, float y, float z, float faceDirection = 0f)
        {
            float side = faceDirection == 0f ? Mathf.Sign(z) : faceDirection;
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
                Rail(a, d, false);
                Rail(b, c, false);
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
            Island("West shales",Outline(-108,-32,-94,-35,-87,-25,-92,-14,-104,-12,-111,-21),-9,10,blue,false);
            Island("East shales",Outline(88,-36,107,-40,115,-27,106,-14,94,-15,85,-22),-13,13,cliff,false);
            Island("North broken crown",Outline(-21,90,-7,85,16,91,20,106,6,114,-22,107,-28,100),-7,17,plum,false);
            Island("Southeast shelf",Outline(36,-86,50,-92,68,-85,66,-72,52,-66,37,-72),-11,11,cliff,false);
            Island("Southwest shelf",Outline(-67,-78,-51,-89,-36,-82,-33,-67,-55,-59,-72,-68),-12,13,blue,false);
            for (int i = 0; i < 7; i++)
            {
                float x = -18+i*5f, z = 96+i%3*1.8f;
                float height = 4.4f+(i%3)*2.5f;
                Block(V(x,-7+height*.5f,z),V(2.45f,height,2.0f),slate);
                Block(V(x,-7+height,z),V(2.7f,.27f,2.16f),ink);
                Block(V(x,-7+height*.68f,z-1.02f),V(.55f,.40f,.065f),ochre);
            }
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
            // Spatial batches keep distant neighborhoods out of the camera and light passes.
            Vector3 center = transform.MultiplyPoint3x4(mesh.bounds.center);
            var cell = new Vector2Int(Mathf.FloorToInt(center.x/24),Mathf.FloorToInt(center.z/24));
            var key = (material,cell);
            if (!drawing.TryGetValue(key,out List<CombineInstance> pieces))
            {
                pieces = new List<CombineInstance>();
                drawing.Add(key,pieces);
            }

            pieces.Add(new CombineInstance { mesh = mesh, transform = transform });
        }

        void BatchIllustration()
        {
            foreach (var entry in drawing)
            {
                string title = entry.Key.material.name + " " + entry.Key.cell;
                var layers = MakeChild(title, root);
                var combined = new Mesh { name = title, indexFormat = IndexFormat.UInt32 };
                combined.CombineMeshes(entry.Value.ToArray(),true,true,false);
                layers.AddComponent<MeshFilter>().sharedMesh = combined;
                layers.AddComponent<MeshRenderer>().sharedMaterial = entry.Key.material;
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
