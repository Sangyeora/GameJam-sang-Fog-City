using System.Collections.Generic;
using UnityEngine;

namespace FogCity
{
    public sealed class PaperPatrick : MonoBehaviour
    {
        private enum Ink
        {
            Paper, Fur, FurShade, Rose, RoseShade, Cream, Coat, CoatShadow,
            Leaf, Moss, DeepGreen, Tan, Leather, Umber, InkBlack,
            Pewter, Slate, Brass, Gold, Lantern, Frost, Blush
        }

        private static readonly int[] Palette =
        {
            0xdac8a9, 0xe9e4dc, 0xb7b3b0, 0xca8389, 0x925662,
            0xeee0b8, 0xd9bf8c, 0xb6a078, 0x598269, 0x386350,
            0x234938, 0xb48a65, 0x8b5e42, 0x574030, 0x312c2b,
            0x929e9e, 0x556468, 0xa67c43, 0xe8bd6a, 0xffdb83,
            0xffefc0, 0xdcaaa5
        };

        private const int TileSize = 64;
        private const int AtlasSize = 512;

        private static Material paperMaterial;
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly Transform[] eyes = new Transform[2];
        private readonly Transform[] pupils = new Transform[2];
        private readonly Transform[] legs = new Transform[2];
        private readonly Transform[] arms = new Transform[2];

        private Transform body;
        private Transform head;
        private Transform tail;
        private Transform lantern;
        private Quaternion headNeutral = Quaternion.identity;

        public static PaperPatrick Build(Transform parent)
        {
            Transform root = Joint(parent, "Patrick - cardstock figure", Vector3.zero);
            PaperPatrick patrick = root.gameObject.AddComponent<PaperPatrick>();
            patrick.BuildFigure();
            patrick.Pose(0f, 0f, true, 0f, 0f, 1f);
            return patrick;
        }

        public void Pose(float gait, float moveAmount, bool grounded, float verticalSpeed,
            float landing, float motionScale)
        {
            float amount = Mathf.Clamp01(moveAmount);
            float motion = Mathf.Clamp01(motionScale);
            float leftSwing = Mathf.Sin(gait);
            float groundedWeight = grounded ? 1f : 0f;
            float impact = Mathf.Clamp01(landing) * motion;
            float inAir = 1f - groundedWeight;
            float fall = Mathf.Clamp(verticalSpeed, -4f, 4f) * inAir;
            float bounce = Mathf.Abs(Mathf.Cos(gait)) * .034f * amount * motion * groundedWeight;

            body.localPosition = new Vector3(0f, bounce - impact * .028f, 0f);
            body.localScale = new Vector3(1f + impact * .025f, 1f - impact * .032f, 1f);
            body.localRotation = Quaternion.Euler(2f * amount - fall * motion,
                0f, leftSwing * amount * motion * 3f);

            for (int i = 0; i < legs.Length; i++)
            {
                float side = i == 0 ? -1f : 1f;
                float swing = i == 0 ? leftSwing : -leftSwing;
                float lift = Mathf.Max(0f, swing) * amount * groundedWeight;
                legs[i].localPosition = new Vector3(side * .133f,
                    lift * .058f + inAir * (.024f + .025f * i),
                    swing * .144f * amount * groundedWeight - inAir * .044f * side);
                legs[i].localRotation = Quaternion.Euler(-lift * 9f + inAir * (8f + side * 5f),
                    side * 5f, 0f);
            }

            arms[0].localRotation = Quaternion.Euler(leftSwing * amount * motion * 14f, 0f, 0f);
            arms[1].localRotation = Quaternion.Euler(-leftSwing * amount * motion * 23f, 0f, 0f);
            lantern.localRotation = Quaternion.Euler(-leftSwing * amount * motion * 20f,
                0f, -leftSwing * amount * motion * 7f);
            tail.localRotation = Quaternion.Euler(-fall * motion * 2f,
                leftSwing * amount * motion * 9f, leftSwing * amount * motion * 4f);
        }

        public void LookAt(Vector3 worldPoint, float dt, float response = 13f)
        {
            Vector3 aim = body.InverseTransformPoint(worldPoint) - head.localPosition;
            float blend = 1f - Mathf.Exp(-Mathf.Max(dt, 0f) * Mathf.Max(response, 0f));
            float yaw = aim.x * aim.x + aim.z * aim.z > .02f
                ? Mathf.Clamp(Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg, -15f, 15f)
                : 0f;
            head.localRotation = Quaternion.Slerp(head.localRotation,
                headNeutral * Quaternion.Euler(0f, yaw, 0f), blend);

            for (int i = 0; i < eyes.Length; i++)
            {
                Vector3 direction = eyes[i].InverseTransformDirection(worldPoint - eyes[i].position);
                float shift = direction.x / Mathf.Max(.1f, new Vector2(direction.x, direction.z).magnitude);
                Vector3 target = new Vector3(shift * .021f, -.002f, .016f);
                pupils[i].localPosition = Vector3.Lerp(pupils[i].localPosition, target, blend);
            }
        }

        private void BuildFigure()
        {
            body = Joint(transform, "Coat rig", Vector3.zero);
            head = Joint(body, "Head and hat", new Vector3(0f, 1.195f, .026f));
            tail = Joint(body, "Tail hinge", new Vector3(.09f, .43f, -.168f));
            BuildCoat();
            BuildPack();
            BuildHead();
            BuildLimbs();
            BuildTail();
        }

        private void BuildHead()
        {
            CardMesh card = new CardMesh();
            card.Loft(Vector3.zero, Quaternion.identity, Ink.Fur, Ink.FurShade, 16,
                new Ring(-.174f, .155f, .135f, .045f),
                new Ring(-.124f, .259f, .232f, .035f),
                new Ring(-.015f, .306f, .239f, -.015f),
                new Ring(.104f, .285f, .213f, -.02f),
                new Ring(.193f, .197f, .143f, -.03f));
            card.Loft(new Vector3(0f, -.085f, .179f), Quaternion.Euler(86f, 0f, 0f),
                Ink.Fur, Ink.Paper, 12,
                new Ring(-.100f, .064f, .05f),
                new Ring(-.036f, .128f, .076f),
                new Ring(.056f, .185f, .096f),
                new Ring(.111f, .197f, .087f));
            card.Oval(new Vector3(0f, -.064f, .284f), Quaternion.Euler(-10f, 0f, 0f),
                .048f, .032f, .028f, Ink.InkBlack, Ink.Slate, 10);
            card.Oval(new Vector3(-.010f, -.050f, .301f), Quaternion.identity,
                .013f, .009f, .003f, Ink.FurShade, Ink.FurShade, 7);

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Quaternion ear = Quaternion.Euler(-16f, side * 16f, -side * 24f);
                Vector3 earCenter = new Vector3(side * .255f, .302f, -.037f);
                card.Oval(earCenter, ear, .133f, .184f, .040f, Ink.Fur, Ink.FurShade, 14);
                card.Oval(earCenter + ear * new Vector3(0f, .008f, .025f), ear,
                    .095f, .137f, .011f, Ink.Rose, Ink.RoseShade, 14);
                card.Ribbon(earCenter + ear * new Vector3(-.038f, -.084f, .032f),
                    earCenter + ear * new Vector3(.032f, .046f, .032f),
                    .013f, ear * Vector3.forward, Ink.Blush);

                Vector3 cheek = new Vector3(side * .208f, -.080f, .178f);
                Quaternion cheekFacing = Quaternion.Euler(-8f, side * 48f, 0f);
                card.Oval(cheek, cheekFacing, .062f, .024f, .009f, Ink.Blush, Ink.Paper, 10);
                for (int mark = 0; mark < 3; mark++)
                {
                    Vector3 whisker = cheek + cheekFacing * new Vector3(side * -.035f, .011f - mark * .012f, .008f);
                    card.Ribbon(whisker, whisker + cheekFacing * new Vector3(side * .103f, .020f - mark * .015f, .006f),
                        .005f, cheekFacing * Vector3.forward, Ink.Umber);
                }

                eyes[i] = Joint(head, "Eye", new Vector3(side * .172f, .026f, .187f));
                eyes[i].localRotation = Quaternion.Euler(-4f, side * 37f, 0f);
                CardMesh socket = new CardMesh();
                socket.Oval(Vector3.zero, Quaternion.identity, .060f, .073f, .006f,
                    Ink.Umber, Ink.FurShade, 14);
                socket.Oval(new Vector3(0f, 0f, .006f), Quaternion.identity, .052f, .064f, .008f,
                    Ink.Frost, Ink.Paper, 14);
                Mount(eyes[i], socket, "Paper eye");
                pupils[i] = Joint(eyes[i], "Ink pupil", new Vector3(0f, 0f, .016f));
                CardMesh iris = new CardMesh();
                iris.Oval(Vector3.zero, Quaternion.identity, .028f, .044f, .005f,
                    Ink.InkBlack, Ink.InkBlack, 14);
                iris.Oval(new Vector3(-.010f, .015f, .004f), Quaternion.identity, .008f, .010f, .002f,
                    Ink.Fur, Ink.Fur, 9);
                Mount(pupils[i], iris, "Pupil and catchlight");
            }

            Quaternion hat = Quaternion.Euler(-6f, -3f, -8f);
            Vector3 brim = new Vector3(-.012f, .177f, .040f);
            card.Oval(brim, hat * Quaternion.Euler(90f, 0f, 0f), .373f, .295f, .030f,
                Ink.Leather, Ink.Umber, 18);
            card.Oval(brim + hat * new Vector3(0f, .016f, 0f),
                hat * Quaternion.Euler(-90f, 0f, 0f), .367f, .290f, .010f, Ink.Leather, Ink.Tan, 18);
            card.Loft(brim, hat, Ink.Leather, Ink.Tan, 16,
                new Ring(.015f, .235f, .173f),
                new Ring(.038f, .229f, .172f),
                new Ring(.173f, .218f, .149f, -.022f),
                new Ring(.196f, .199f, .138f, -.030f));
            card.Loft(brim, hat, Ink.Umber, Ink.Umber, 16,
                new Ring(.030f, .239f, .180f), new Ring(.074f, .233f, .174f));
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Quaternion lens = hat * Quaternion.Euler(-7f, side * 16f, 0f);
                Vector3 center = brim + hat * new Vector3(side * .091f, .087f, .163f);
                card.Oval(center, lens, .067f, .071f, .026f, Ink.Brass, Ink.Umber, 14);
                card.Oval(center + lens * Vector3.forward * .018f, lens, .053f, .056f,
                    .012f, Ink.Slate, Ink.InkBlack, 14);
                card.Ribbon(center + lens * new Vector3(-.025f, -.021f, .025f),
                    center + lens * new Vector3(.015f, .034f, .025f), .010f,
                    lens * Vector3.forward, Ink.Pewter);
            }

            Quaternion clip = Quaternion.Euler(-14f, 11f, -28f);
            card.Badge(new Vector3(.322f, .391f, -.006f), clip, .054f, .027f,
                Ink.Slate, Ink.Pewter);
            Mount(head, card, "Layered mouse head and goggle hat");
        }

        private void BuildCoat()
        {
            CardMesh card = new CardMesh();
            card.Loft(Vector3.zero, Quaternion.identity, Ink.Coat, Ink.CoatShadow, 12,
                new Ring(.343f, .215f, .142f),
                new Ring(.439f, .244f, .160f),
                new Ring(.680f, .213f, .142f),
                new Ring(.832f, .226f, .135f),
                new Ring(.951f, .134f, .100f));
            card.Cut(new Vector3(0f, .560f, .146f), Quaternion.identity,
                new[] { new Vector2(-.152f, -.154f), new Vector2(.103f, -.159f),
                        new Vector2(.179f, .136f), new Vector2(-.097f, .194f) },
                .013f, Ink.Cream, Ink.Paper);
            card.Ribbon(new Vector3(.047f, .427f, .166f), new Vector3(.007f, .750f, .168f),
                .016f, Vector3.forward, Ink.CoatShadow);
            for (int i = 0; i < 3; i++)
                card.Oval(new Vector3(.048f - i * .013f, .513f + i * .076f, .166f),
                    Quaternion.identity, .016f, .016f, .006f, Ink.Brass, Ink.Umber, 10);

            card.Loft(Vector3.zero, Quaternion.identity, Ink.Umber, Ink.Leather, 12,
                new Ring(.405f, .239f, .166f), new Ring(.462f, .247f, .169f));
            card.Badge(new Vector3(0f, .437f, .172f), Quaternion.identity,
                .077f, .051f, Ink.Gold, Ink.Brass);
            card.Badge(new Vector3(0f, .437f, .181f), Quaternion.identity,
                .047f, .025f, Ink.Leather, Ink.Umber);

            card.Loft(Vector3.zero, Quaternion.identity, Ink.Moss, Ink.DeepGreen, 14,
                new Ring(.879f, .176f, .150f),
                new Ring(.946f, .258f, .184f),
                new Ring(1.021f, .246f, .176f),
                new Ring(1.059f, .185f, .131f));
            card.Cut(new Vector3(0f, .909f, .176f), Quaternion.Euler(-8f, 2f, -8f),
                new[] { new Vector2(-.232f, .067f), new Vector2(-.069f, -.135f),
                        new Vector2(.130f, -.081f), new Vector2(.230f, .113f),
                        new Vector2(.046f, .099f) },
                .022f, Ink.Moss, Ink.DeepGreen);
            card.Ribbon(new Vector3(-.189f, .947f, .198f), new Vector3(-.048f, .797f, .210f),
                .009f, Vector3.forward, Ink.Leaf);
            card.Ribbon(new Vector3(-.048f, .797f, .210f), new Vector3(.118f, .849f, .206f),
                .009f, Vector3.forward, Ink.Leaf);
            card.Cut(new Vector3(.150f, .904f, -.178f), Quaternion.Euler(1f, 142f, -11f),
                new[] { new Vector2(-.046f, .070f), new Vector2(-.072f, -.212f),
                        new Vector2(.022f, -.176f), new Vector2(.082f, -.217f),
                        new Vector2(.054f, .069f) },
                .017f, Ink.Moss, Ink.DeepGreen);

            Quaternion pouch = Quaternion.Euler(3f, 41f, -10f);
            card.Badge(new Vector3(.207f, .414f, .100f), pouch, .187f, .177f, Ink.Leather, Ink.Umber);
            card.Cut(new Vector3(.217f, .453f, .113f), pouch,
                new[] { new Vector2(-.094f, .046f), new Vector2(-.094f, -.022f),
                        new Vector2(0f, -.057f), new Vector2(.094f, -.022f),
                        new Vector2(.094f, .046f) }, .013f, Ink.Tan, Ink.Leather);
            card.Oval(new Vector3(.226f, .418f, .134f), pouch, .016f, .014f, .008f, Ink.Gold, Ink.Brass, 10);

            Mount(body, card, "Coat, scarf and satchel");
        }

        private void BuildPack()
        {
            CardMesh card = new CardMesh();
            card.Loft(new Vector3(0f, 0f, -.166f), Quaternion.identity, Ink.Leather, Ink.Umber, 12,
                new Ring(.538f, .154f, .082f),
                new Ring(.570f, .218f, .118f),
                new Ring(.862f, .225f, .132f),
                new Ring(.934f, .171f, .101f));
            Quaternion back = Quaternion.Euler(0f, 180f, 0f);
            card.Badge(new Vector3(0f, .701f, -.279f), back, .386f, .272f, Ink.Tan, Ink.Leather);
            card.Badge(new Vector3(0f, .643f, -.295f), back, .240f, .139f, Ink.Leather, Ink.Umber);
            card.Badge(new Vector3(0f, .673f, -.306f), back, .229f, .053f, Ink.Tan, Ink.Umber);
            card.Badge(new Vector3(.090f, .643f, -.323f), back, .044f, .029f, Ink.Brass, Ink.Umber);
            card.Link(new Vector3(-.241f, .915f, -.245f), new Vector3(.241f, .915f, -.245f),
                .111f, .111f, Ink.Tan, Ink.Paper, 14);
            card.Ribbon(new Vector3(-.178f, .908f, -.356f), new Vector3(.178f, .908f, -.356f),
                .014f, Vector3.back, Ink.Leather);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                float x = side * .128f;
                card.Link(new Vector3(x - .020f, .915f, -.245f), new Vector3(x + .020f, .915f, -.245f),
                    .116f, .116f, Ink.Umber, Ink.Leather, 14);
                card.Badge(new Vector3(x, .888f, -.357f), back, .060f, .047f, Ink.Gold, Ink.Umber);
                card.Badge(new Vector3(x, .888f, -.366f), back, .036f, .026f, Ink.Umber, Ink.Umber);
                Vector3 end = new Vector3(side * .246f, .915f, -.245f);
                Quaternion rollFace = Quaternion.Euler(0f, side * 90f, 0f);
                card.Oval(end, rollFace, .092f, .091f, .010f, Ink.Cream, Ink.Tan, 14);
                card.Oval(end + Vector3.right * side * .006f, rollFace, .066f, .065f, .010f,
                    Ink.Tan, Ink.Leather, 14);
                card.Oval(end + Vector3.right * side * .012f, rollFace, .039f, .038f, .010f,
                    Ink.Paper, Ink.Tan, 12);
                card.Link(new Vector3(side * .202f, .674f, -.205f),
                    new Vector3(side * .239f, .809f, -.209f), .057f, .051f, Ink.Slate, Ink.Pewter, 8);
                card.Link(new Vector3(side * .235f, .805f, -.209f),
                    new Vector3(side * .255f, .860f, -.237f), .027f, .032f, Ink.Pewter, Ink.Slate, 8);
                card.Ribbon(new Vector3(side * .148f, .857f, .127f),
                    new Vector3(side * .128f, .465f, .160f), .034f, Vector3.forward, Ink.Leather);
            }

            Mount(body, card, "Steam pack with rolled canvas");
        }

        private void BuildLimbs()
        {
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                legs[i] = Joint(transform, i == 0 ? "Left foot hinge" : "Right foot hinge",
                    new Vector3(side * .133f, 0f, 0f));
                CardMesh boot = new CardMesh();
                boot.Loft(new Vector3(0f, 0f, .036f), Quaternion.identity, Ink.Slate, Ink.InkBlack, 12,
                    new Ring(.014f, .099f, .140f, .024f),
                    new Ring(.049f, .106f, .153f, .025f),
                    new Ring(.114f, .104f, .143f, .022f),
                    new Ring(.157f, .081f, .095f, -.014f),
                    new Ring(.238f, .065f, .077f, -.035f));
                boot.Loft(Vector3.zero, Quaternion.identity, Ink.Pewter, Ink.Slate, 10,
                    new Ring(.170f, .077f, .075f), new Ring(.201f, .080f, .076f));
                boot.Loft(Vector3.zero, Quaternion.identity, Ink.Coat, Ink.CoatShadow, 10,
                    new Ring(.218f, .080f, .077f), new Ring(.278f, .098f, .093f),
                    new Ring(.407f, .107f, .102f));
                boot.Oval(new Vector3(0f, .271f, .089f), Quaternion.Euler(-8f, 0f, 0f),
                    .061f, .065f, .022f, Ink.Pewter, Ink.Umber, 10);
                boot.Oval(new Vector3(0f, .272f, .103f), Quaternion.Euler(-8f, 0f, 0f),
                    .044f, .046f, .010f, Ink.Slate, Ink.Brass, 10);
                for (int groove = -1; groove <= 1; groove++)
                    boot.Ribbon(new Vector3(groove * .042f, .123f, .139f),
                        new Vector3(groove * .043f, .111f, .183f), .007f,
                        new Vector3(0f, .8f, .6f), Ink.Pewter);
                Mount(legs[i], boot, "Boot and paper knee guard");

                arms[i] = Joint(body, i == 0 ? "Lantern arm" : "Claw arm",
                    new Vector3(side * .209f, .806f, -.005f));
                CardMesh arm = new CardMesh();
                Vector3 elbow = new Vector3(side * .099f, -.176f, .044f);
                Vector3 wrist = new Vector3(side * .122f, -.225f - .044f * i, .185f - .070f * i);
                arm.Link(Vector3.zero, elbow, .089f, .073f, Ink.Coat, Ink.Cream, 11);
                arm.Link(elbow, wrist, .073f, .058f, Ink.Leather, Ink.Umber, 10);
                arm.Link(Vector3.Lerp(elbow, wrist, .72f), Vector3.Lerp(elbow, wrist, .88f),
                    .069f, .068f, Ink.Brass, Ink.Umber, 10);
                arm.Oval(wrist + new Vector3(0f, -.012f, .038f), Quaternion.Euler(15f, side * 24f, 0f),
                    .056f, .055f, .033f, Ink.Pewter, Ink.Slate, 10);
                Quaternion dial = Quaternion.Euler(-20f, side * 18f, 0f);
                Vector3 dialCenter = Vector3.Lerp(elbow, wrist, .39f) + new Vector3(0f, .018f, .059f);
                arm.Oval(dialCenter, dial, .040f, .044f, .019f, Ink.Brass, Ink.Umber, 11);
                arm.Oval(dialCenter + dial * Vector3.forward * .012f, dial,
                    .026f, .030f, .006f, i == 0 ? Ink.Frost : Ink.Slate, Ink.Slate, 10);
                if (i == 1)
                {
                    Vector3 knuckle = wrist + new Vector3(.019f, -.036f, .017f);
                    for (int t = -1; t <= 1; t++)
                    {
                        Vector3 finger = knuckle + new Vector3(t * .032f, 0f, 0f);
                        Vector3 bend = finger + new Vector3(t * .011f, -.043f, .024f);
                        arm.Link(finger, bend, .018f, .014f, Ink.Pewter, Ink.Slate, 6);
                        arm.Link(bend, bend + new Vector3(-t * .008f, -.029f, .023f),
                            .014f, .005f, Ink.Slate, Ink.Pewter, 6);
                    }
                }

                Mount(arms[i], arm, i == 0 ? "Meter glove" : "Articulated claw silhouette");
                if (i == 0)
                    BuildLantern(wrist + new Vector3(-.026f, -.031f, .062f));
            }
        }

        private void BuildLantern(Vector3 socket)
        {
            lantern = Joint(arms[0], "Lantern hinge", socket);
            CardMesh card = new CardMesh();
            card.Tube(new[] { new Vector3(-.042f, -.082f, 0f), new Vector3(-.049f, -.021f, 0f),
                    new Vector3(-.027f, .006f, 0f), new Vector3(.027f, .006f, 0f),
                    new Vector3(.049f, -.021f, 0f), new Vector3(.042f, -.082f, 0f) },
                .009f, .009f, Ink.Brass, Ink.Brass, 6);
            card.Loft(Vector3.zero, Quaternion.identity, Ink.Lantern, Ink.Gold, 6,
                new Ring(-.274f, .058f, .055f), new Ring(-.113f, .058f, .055f));
            card.Loft(Vector3.zero, Quaternion.identity, Ink.Brass, Ink.Umber, 6,
                new Ring(-.295f, .067f, .063f), new Ring(-.284f, .076f, .072f),
                new Ring(-.261f, .074f, .070f));
            card.Loft(Vector3.zero, Quaternion.identity, Ink.Umber, Ink.Brass, 6,
                new Ring(-.121f, .075f, .069f), new Ring(-.102f, .073f, .068f),
                new Ring(-.053f, .028f, .028f));
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3f;
                Vector3 column = new Vector3(Mathf.Cos(angle) * .061f, 0f, Mathf.Sin(angle) * .058f);
                card.Link(column + Vector3.down * .269f, column + Vector3.down * .108f,
                    .008f, .008f, Ink.Umber, Ink.Brass, 6);
            }
            for (int i = 0; i < 2; i++)
            {
                Quaternion facing = Quaternion.Euler(0f, 180f * i, 0f);
                card.Cut(facing * new Vector3(0f, -.190f, .049f), facing,
                    new[] { new Vector2(0f, .050f), new Vector2(-.017f, .003f),
                            new Vector2(-.008f, -.029f), new Vector2(.016f, -.012f) },
                    .006f, Ink.Frost, Ink.Gold);
            }
            Mount(lantern, card, "Folded brass lantern");
        }

        private void BuildTail()
        {
            CardMesh card = new CardMesh();
            card.Tube(new[]
                {
                    Vector3.zero, new Vector3(.061f, -.013f, -.117f),
                    new Vector3(.176f, -.002f, -.241f), new Vector3(.309f, .057f, -.326f),
                    new Vector3(.425f, .162f, -.369f), new Vector3(.478f, .267f, -.381f),
                    new Vector3(.476f, .372f, -.377f), new Vector3(.449f, .473f, -.379f),
                    new Vector3(.463f, .552f, -.383f), new Vector3(.532f, .611f, -.365f),
                    new Vector3(.603f, .619f, -.331f)
                },
                .049f, .009f, Ink.Rose, Ink.RoseShade, 7);
            Mount(tail, card, "Curved rolled-paper tail");
        }

        private static Transform Joint(Transform parent, string name, Vector3 position)
        {
            Transform joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        private void Mount(Transform parent, CardMesh card, string name)
        {
            Transform part = Joint(parent, name, Vector3.zero);
            Mesh mesh = card.ToMesh(name);
            meshes.Add(mesh);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = GetPaperMaterial();
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in meshes)
                Destroy(mesh);
        }

        private static Material GetPaperMaterial()
        {
            if (paperMaterial != null)
                return paperMaterial;

            Texture2D atlas = new Texture2D(AtlasSize, AtlasSize, TextureFormat.RGBA32, true, false)
            {
                name = "Patrick - printing inks and paper fibres",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            Color32[] pixels = new Color32[AtlasSize * AtlasSize];
            System.Random grain = new System.Random(2563);
            for (int ink = 0; ink < Palette.Length; ink++)
            {
                int originX = (ink % (AtlasSize / TileSize)) * TileSize;
                int originY = (ink / (AtlasSize / TileSize)) * TileSize;
                int red = (Palette[ink] >> 16) & 255;
                int green = (Palette[ink] >> 8) & 255;
                int blue = Palette[ink] & 255;
                for (int y = 0; y < TileSize; y++)
                for (int x = 0; x < TileSize; x++)
                {
                    float grainValue = Mathf.Sin(x * .46f + y * .13f) * 1.5f;
                    int tone = Mathf.RoundToInt(grainValue) + grain.Next(-5, 6);
                    if (grain.Next(18) == 0)
                        tone -= 7;
                    pixels[(originY + y) * AtlasSize + originX + x] = new Color32(
                        (byte)Mathf.Clamp(red + tone, 0, 255), (byte)Mathf.Clamp(green + tone, 0, 255),
                        (byte)Mathf.Clamp(blue + tone, 0, 255), 255);
                }
            }
            atlas.SetPixels32(pixels);
            atlas.Apply(true, true);
            paperMaterial = new Material(Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Standard"))
            {
                name = "Patrick - matte ink on cardstock",
                mainTexture = atlas
            };
            if (paperMaterial.HasProperty("_Glossiness"))
                paperMaterial.SetFloat("_Glossiness", 0f);
            return paperMaterial;
        }

        private readonly struct Ring
        {
            public readonly float Height;
            public readonly float RadiusX;
            public readonly float RadiusZ;
            public readonly float CenterZ;

            public Ring(float height, float radiusX, float radiusZ, float centerZ = 0f)
            {
                Height = height;
                RadiusX = radiusX;
                RadiusZ = radiusZ;
                CenterZ = centerZ;
            }
        }

        private sealed class CardMesh
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();

            public Mesh ToMesh(string name)
            {
                Mesh mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }

            public void Oval(Vector3 position, Quaternion rotation, float radiusX, float radiusY,
                float depth, Ink face, Ink edge, int segments)
            {
                Vector2[] outline = new Vector2[segments];
                for (int i = 0; i < segments; i++)
                {
                    float angle = i * Mathf.PI * 2f / segments;
                    outline[i] = new Vector2(radiusX * Mathf.Cos(angle), radiusY * Mathf.Sin(angle));
                }
                Cut(position, rotation, outline, depth, face, edge);
            }

            public void Badge(Vector3 position, Quaternion rotation, float width, float height,
                Ink face, Ink edge)
            {
                float x = width * .5f;
                float y = height * .5f;
                float corner = Mathf.Min(x, y) * .33f;
                Cut(position, rotation, new[]
                    {
                        new Vector2(-x + corner, -y), new Vector2(x - corner, -y),
                        new Vector2(x, -y + corner), new Vector2(x, y - corner),
                        new Vector2(x - corner, y), new Vector2(-x + corner, y),
                        new Vector2(-x, y - corner), new Vector2(-x, -y + corner)
                    },
                    .018f, face, edge);
            }

            public void Cut(Vector3 position, Quaternion rotation, Vector2[] outline, float depth,
                Ink face, Ink edge)
            {
                Vector3 normal = rotation * Vector3.forward;
                Vector3 offset = normal * (depth * .5f);
                Vector3[] front = new Vector3[outline.Length];
                Vector3 center = Vector3.zero;
                for (int i = 0; i < outline.Length; i++)
                {
                    front[i] = position + rotation * new Vector3(outline[i].x, outline[i].y, 0f) + offset;
                    center += front[i];
                }
                center /= outline.Length;

                // The costume silhouettes are convex or star-shaped about this center.
                for (int i = 0; i < front.Length; i++)
                {
                    Vector3 a = front[i];
                    Vector3 b = front[(i + 1) % front.Length];
                    Vector3 edgeNormal = (a + b) * .5f - center;
                    Triangle(center, a, b, normal, face);
                    Triangle(center - 2f * offset, b - 2f * offset, a - 2f * offset, -normal, face);
                    Quad(a, a - 2f * offset, b - 2f * offset, b, edgeNormal, edge);
                }
            }

            public void Ribbon(Vector3 start, Vector3 end, float width, Vector3 normal, Ink ink)
            {
                Vector3 offset = Vector3.Cross(end - start, normal).normalized * (width * .5f);
                Quad(start - offset, start + offset, end + offset, end - offset, normal, ink);
            }

            public void Link(Vector3 start, Vector3 end, float startRadius, float endRadius,
                Ink face, Ink edge, int segments)
            {
                Vector3 axis = end - start;
                Loft(start, Quaternion.FromToRotation(Vector3.up, axis), face, edge, segments,
                    new Ring(0f, startRadius, startRadius), new Ring(axis.magnitude, endRadius, endRadius));
            }

            public void Loft(Vector3 position, Quaternion rotation, Ink face, Ink edge, int segments,
                params Ring[] profile)
            {
                Vector3[,] rings = new Vector3[profile.Length, segments];
                int last = profile.Length - 1;
                for (int row = 0; row < profile.Length; row++)
                for (int i = 0; i < segments; i++)
                {
                    float angle = i * Mathf.PI * 2f / segments;
                    rings[row, i] = position + rotation * new Vector3(
                        Mathf.Cos(angle) * profile[row].RadiusX, profile[row].Height,
                        Mathf.Sin(angle) * profile[row].RadiusZ + profile[row].CenterZ);
                }

                Vector3 bottom = position + rotation * new Vector3(0f, profile[0].Height, profile[0].CenterZ);
                Vector3 top = position + rotation * new Vector3(0f, profile[last].Height, profile[last].CenterZ);
                Vector3 up = rotation * Vector3.up;
                for (int i = 0; i < segments; i++)
                {
                    int next = (i + 1) % segments;
                    float angle = (i + .5f) * Mathf.PI * 2f / segments;
                    Vector3 outward = rotation * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Triangle(bottom, rings[0, i], rings[0, next], -up, edge);
                    Triangle(top, rings[last, i], rings[last, next], up, face);
                    for (int row = 0; row < last; row++)
                        Quad(rings[row, i], rings[row, next], rings[row + 1, next],
                            rings[row + 1, i], outward, face);
                }
            }

            public void Tube(Vector3[] path, float startRadius, float endRadius, Ink face, Ink seam, int segments)
            {
                Vector3[,] rings = new Vector3[path.Length, segments];
                for (int row = 0; row < path.Length; row++)
                {
                    Vector3 tangent = (path[Mathf.Min(row + 1, path.Length - 1)]
                        - path[Mathf.Max(row - 1, 0)]).normalized;
                    Vector3 right = Vector3.Cross(tangent, Vector3.forward).normalized;
                    Vector3 up = Vector3.Cross(right, tangent);
                    float radius = Mathf.Lerp(startRadius, endRadius, row / (float)(path.Length - 1));

                    for (int i = 0; i < segments; i++)
                    {
                        float angle = i * Mathf.PI * 2f / segments;
                        rings[row, i] = path[row] +
                            radius * (Mathf.Cos(angle) * right + Mathf.Sin(angle) * up);
                    }
                }

                int last = path.Length - 1;
                for (int i = 0; i < segments; i++)
                {
                    int next = (i + 1) % segments;
                    Triangle(path[0], rings[0, i], rings[0, next], path[0] - path[1], seam);
                    Triangle(path[last], rings[last, i], rings[last, next], path[last] - path[last - 1], face);
                    for (int row = 0; row < last; row++)
                    {
                        Vector3 outward = rings[row, i] + rings[row, next] - 2f * path[row];
                        Quad(rings[row, i], rings[row, next], rings[row + 1, next], rings[row + 1, i],
                            outward, i == 2 ? seam : face);
                    }
                }
            }

            private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Ink ink)
            {
                Triangle(a, b, c, outward, ink);
                Triangle(a, c, d, outward, ink);
            }

            private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Ink ink)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(normal, outward) < 0f)
                {
                    (b, c) = (c, b);
                    normal = -normal;
                }
                int first = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                normals.Add(normal);
                normals.Add(normal);
                normals.Add(normal);

                int tile = (int)ink;
                Vector2 offset = new Vector2(tile % (AtlasSize / TileSize), tile / (AtlasSize / TileSize)) * TileSize;
                uv.Add((offset + new Vector2(12f, 12f)) / AtlasSize);
                uv.Add((offset + new Vector2(52f, 14f)) / AtlasSize);
                uv.Add((offset + new Vector2(30f, 50f)) / AtlasSize);
                triangles.Add(first);
                triangles.Add(first + 1);
                triangles.Add(first + 2);
            }
        }
    }
}
