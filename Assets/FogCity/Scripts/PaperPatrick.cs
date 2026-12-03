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
            Pewter, Slate, Brass, Gold, Lantern, Frost, Blush, Lining, Stitch, Rust
        }

        private static readonly int[] Palette =
        {
            0xe9d0a8, 0xf0e8d8, 0xd0c7b5, 0xce9994, 0x9b6b6d,
            0xf0d7a5, 0xcda974, 0xa17e5d, 0x76977c, 0x4b735e,
            0x2e5244, 0xbe936c, 0x8d5d42, 0x593d30, 0x362b27,
            0xa6aa9f, 0x5b6c68, 0xb98c51, 0xe1b677, 0xffd47e,
            0xffeeb7, 0xd7a797, 0xdcd0b8, 0xb38b57, 0xa6564a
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
                legs[i].localPosition = new Vector3(side * .119f,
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
                leftSwing * amount * motion * 6f, leftSwing * amount * motion * 2f);
        }

        public void LookAt(Vector3 worldPoint, float dt, float response = 13f)
        {
            Vector3 aim = body.InverseTransformPoint(worldPoint) - head.localPosition;
            float blend = 1f - Mathf.Exp(-Mathf.Max(dt, 0f) * Mathf.Max(response, 0f));
            float yaw = aim.x * aim.x + aim.z * aim.z > .02f
                ? Mathf.Clamp(Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg, -15f, 15f)
                : 0f;
            head.localRotation = Quaternion.Slerp(head.localRotation,
                Quaternion.Euler(0f, yaw, 0f), blend);

            for (int i = 0; i < eyes.Length; i++)
            {
                Vector3 direction = eyes[i].InverseTransformDirection(worldPoint - eyes[i].position);
                float shift = direction.x / Mathf.Max(.1f, new Vector2(direction.x, direction.z).magnitude);
                Vector3 target = new Vector3(shift * .010f, -.002f, .018f);
                pupils[i].localPosition = Vector3.Lerp(pupils[i].localPosition, target, blend);
            }
        }

        private void BuildFigure()
        {
            body = Joint(transform, "Coat rig", Vector3.zero);
            head = Joint(body, "Head and hat", new Vector3(0f, 1.178f, .025f));
            tail = Joint(body, "Tail hinge", new Vector3(0f, .447f, -.113f));
            BuildCoat();
            BuildPack();
            BuildHead();
            BuildLimbs();
            BuildTail();
        }

        private void BuildHead()
        {
            CardMesh card = new CardMesh();
            card.Loft(Vector3.zero, Quaternion.identity, Ink.FurShade, Ink.Paper, 20,
                new Ring(-.168f, .103f, .122f, .051f),
                new Ring(-.144f, .187f, .194f, .039f),
                new Ring(-.094f, .236f, .235f, .018f),
                new Ring(-.014f, .251f, .212f, -.016f),
                new Ring(.079f, .238f, .183f, -.033f),
                new Ring(.155f, .178f, .142f, -.050f));
            card.Loft(new Vector3(0f, -.076f, .194f), Quaternion.Euler(-92f, 0f, 0f),
                Ink.Fur, Ink.Lining, 18,
                new Ring(-.154f, .050f, .039f),
                new Ring(-.128f, .074f, .050f),
                new Ring(-.064f, .117f, .073f),
                new Ring(.003f, .164f, .086f),
                new Ring(.103f, .188f, .091f, -.004f),
                new Ring(.169f, .153f, .055f, -.013f));
            card.Cut(new Vector3(0f, -.055f, .347f), Quaternion.Euler(-12f, 0f, 0f),
                CardMesh.Contour(.000f, -.026f, -.033f, -.003f, -.040f, .016f,
                    -.013f, .027f, .018f, .024f, .039f, .012f, .029f, -.004f),
                .018f, Ink.Umber, Ink.InkBlack);
            card.Oval(new Vector3(-.011f, -.043f, .360f), Quaternion.identity,
                .011f, .006f, .003f, Ink.Paper, Ink.FurShade, 8);

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Quaternion ear = Quaternion.Euler(-16f, side * 18f, -side * 25f);
                Vector3 earCenter = new Vector3(side * .213f, .320f + .017f * side, -.093f);
                card.Cut(earCenter, ear,
                    CardMesh.Contour(-.027f, -.154f, -.093f, -.081f, -.111f, .004f,
                        -.084f, .103f, -.014f, .151f, .064f, .142f, .115f, .085f,
                        .114f, .010f, .076f, -.077f, .017f, -.146f),
                    .026f, Ink.FurShade, Ink.Paper);
                card.Cut(earCenter + ear * new Vector3(.006f, .004f, .015f), ear,
                    CardMesh.Contour(-.018f, -.118f, -.061f, -.066f, -.078f, .007f,
                        -.052f, .076f, -.001f, .114f, .055f, .098f, .084f, .045f,
                        .070f, -.015f, .039f, -.080f),
                    .012f, Ink.Rose, Ink.RoseShade);
                card.Cut(earCenter + ear * new Vector3(.005f, .002f, .022f), ear,
                    CardMesh.Contour(-.028f, -.090f, -.010f, -.012f, .034f, .057f,
                        .063f, .078f, .057f, .023f, .024f, -.024f, .004f, -.076f),
                    .005f, Ink.Blush, Ink.Rose);

                Quaternion cheekFacing = Quaternion.Euler(-4f, side * 50f, side * 7f);
                Vector3 cheek = new Vector3(side * .163f, -.073f, .203f);
                card.Cut(cheek, cheekFacing,
                    new[] { new Vector2(-side * .079f, -.038f), new Vector2(-side * .048f, -.066f),
                            new Vector2(-side * .014f, -.070f), new Vector2(side * .049f, -.055f),
                            new Vector2(side * .085f, -.033f), new Vector2(side * .065f, -.026f),
                            new Vector2(side * .102f, -.013f), new Vector2(side * .067f, -.004f),
                            new Vector2(side * .093f, .016f), new Vector2(side * .006f, .032f),
                            new Vector2(-side * .050f, .023f) }, .012f, Ink.Fur, Ink.Lining);
                Vector3 freckles = cheek + cheekFacing * new Vector3(side * -.015f, -.006f, .009f);
                for (int mark = 0; mark < 3; mark++)
                    card.Oval(freckles + cheekFacing * new Vector3(side * .018f * mark,
                        (mark == 1 ? -.014f : 0f), 0f), cheekFacing, .0033f, .0035f,
                        .002f, Ink.FurShade, Ink.Paper, 7);
                card.Stroke(new Vector3(side * .047f, -.111f, .332f),
                    new Vector3(side * .085f, -.131f, .301f),
                    new Vector3(side * .111f, -.112f, .276f), .007f,
                    new Vector3(side * .32f, -.28f, .9f), Ink.Umber);

                eyes[i] = Joint(head, "Eye", new Vector3(side * .146f, .006f, .168f));
                eyes[i].localRotation = Quaternion.Euler(-9f, side * 35f, -side * 7f);
                CardMesh socket = new CardMesh();
                socket.Oval(new Vector3(0f, 0f, .012f), Quaternion.identity, .033f, .038f,
                    .003f, Ink.Fur, Ink.FurShade, 15);
                socket.Stroke(new Vector3(-.026f, .034f, .014f), new Vector3(-.003f, .059f, .017f),
                    new Vector3(.026f, .039f, .015f), .006f, Vector3.forward, Ink.Umber);
                Mount(eyes[i], socket, "Warm ink eyelid");
                pupils[i] = Joint(eyes[i], "Ink pupil", new Vector3(0f, -.002f, .018f));
                CardMesh iris = new CardMesh();
                iris.Cut(Vector3.zero, Quaternion.identity,
                    CardMesh.Contour(-.021f, -.009f, -.019f, .015f, -.008f, .030f,
                        .006f, .034f, .021f, .017f, .022f, -.003f, .016f, -.020f,
                        .003f, -.026f, -.013f, -.021f), .005f, Ink.InkBlack, Ink.Umber);
                iris.Oval(new Vector3(-.007f, .015f, .004f), Quaternion.identity, .005f, .006f,
                    .002f, Ink.Frost, Ink.Frost, 9);
                Mount(pupils[i], iris, "Ink pupil and reflected light");
            }

            Quaternion hat = Quaternion.Euler(-6f, -3f, -8f);
            Vector3 brim = new Vector3(-.010f, .164f, .041f);
            card.Oval(brim, hat * Quaternion.Euler(90f, 0f, 0f), .330f, .271f, .024f,
                Ink.Leather, Ink.Umber, 26);
            card.Oval(brim + hat * new Vector3(0f, .016f, 0f),
                hat * Quaternion.Euler(-90f, 0f, 0f), .324f, .266f, .010f, Ink.Leather, Ink.Tan, 26);
            card.Loft(brim, hat, Ink.Leather, Ink.Tan, 22,
                new Ring(.015f, .211f, .165f),
                new Ring(.037f, .208f, .162f),
                new Ring(.127f, .196f, .148f, -.013f),
                new Ring(.161f, .177f, .135f, -.027f));
            card.Loft(brim, hat, Ink.Umber, Ink.Umber, 16,
                new Ring(.026f, .217f, .170f), new Ring(.069f, .212f, .164f));
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Quaternion lens = hat * Quaternion.Euler(-7f, side * 16f, 0f);
                Vector3 center = brim + hat * new Vector3(side * .086f, .083f, .150f);
                card.Oval(center, lens, .067f, .071f, .026f, Ink.Brass, Ink.Umber, 14);
                card.Oval(center + lens * Vector3.forward * .018f, lens, .053f, .056f,
                    .012f, Ink.Slate, Ink.InkBlack, 14);
                card.Ribbon(center + lens * new Vector3(-.025f, -.021f, .025f),
                    center + lens * new Vector3(.015f, .034f, .025f), .010f,
                    lens * Vector3.forward, Ink.Pewter);
            }

            Quaternion clip = Quaternion.Euler(-14f, 11f, -28f);
            card.Badge(new Vector3(.280f, .405f, -.046f), clip, .054f, .027f,
                Ink.Slate, Ink.Pewter);
            Mount(head, card, "Layered mouse head and goggle hat");
        }

        private void BuildCoat()
        {
            CardMesh card = new CardMesh();
            card.Loft(Vector3.zero, Quaternion.identity, Ink.Coat, Ink.CoatShadow, 12,
                new Ring(.351f, .175f, .123f),
                new Ring(.432f, .197f, .147f),
                new Ring(.593f, .166f, .132f),
                new Ring(.748f, .181f, .135f),
                new Ring(.842f, .196f, .128f),
                new Ring(.951f, .128f, .105f));
            card.Cut(new Vector3(-.046f, .566f, .129f), Quaternion.Euler(3f, -17f, -5f),
                CardMesh.Contour(-.101f, -.164f, -.130f, -.114f, -.135f, -.030f,
                    -.127f, .041f, -.108f, .156f, -.047f, .224f, .039f, .195f,
                    .082f, .118f, .072f, .026f, .052f, -.136f, .004f, -.171f),
                .012f, Ink.Cream, Ink.Lining);
            card.Cut(new Vector3(.065f, .574f, .122f), Quaternion.Euler(4f, 20f, 6f),
                CardMesh.Contour(-.067f, -.126f, -.065f, -.029f, -.072f, .092f,
                    -.127f, .213f, -.035f, .216f, .054f, .144f, .085f, .017f,
                    .102f, -.083f, .085f, -.132f, .016f, -.165f),
                .013f, Ink.Coat, Ink.Paper);
            card.Stroke(new Vector3(.036f, .452f, .162f), new Vector3(.031f, .614f, .161f),
                new Vector3(-.024f, .768f, .163f), .012f, Vector3.forward, Ink.CoatShadow);
            for (int i = 0; i < 3; i++)
                card.Oval(new Vector3(.018f - i * .011f, .521f + i * .078f, .162f),
                    Quaternion.identity, .012f, .013f, .006f, Ink.Brass, Ink.Umber, 10);

            card.Loft(Vector3.zero, Quaternion.identity, Ink.Umber, Ink.Leather, 12,
                new Ring(.409f, .200f, .153f), new Ring(.454f, .197f, .154f));
            card.Badge(new Vector3(0f, .437f, .172f), Quaternion.identity,
                .077f, .051f, Ink.Gold, Ink.Brass);
            card.Badge(new Vector3(0f, .437f, .181f), Quaternion.identity,
                .047f, .025f, Ink.Leather, Ink.Umber);

            card.Loft(Vector3.zero, Quaternion.identity, Ink.Moss, Ink.DeepGreen, 14,
                new Ring(.882f, .148f, .147f),
                new Ring(.919f, .204f, .166f),
                new Ring(.972f, .223f, .163f),
                new Ring(1.022f, .207f, .144f),
                new Ring(1.050f, .177f, .125f));
            Quaternion scarfFacing = Quaternion.Euler(-8f, 2f, -9f);
            Vector3 scarfFront = new Vector3(0f, .913f, .173f);
            card.Cut(scarfFront, scarfFacing,
                CardMesh.Contour(-.206f, .059f, -.169f, -.015f, -.102f, -.086f,
                    -.036f, -.111f, .046f, -.088f, .143f, -.020f, .215f, .102f,
                    .098f, .078f, .013f, .056f, -.075f, .054f),
                .026f, Ink.DeepGreen, Ink.Paper);
            card.Cut(scarfFront + new Vector3(0f, .027f, .016f), scarfFacing,
                CardMesh.Contour(-.197f, .033f, -.133f, -.007f, -.054f, -.046f,
                    .046f, -.049f, .136f, -.005f, .208f, .076f, .116f, .054f,
                    .022f, .029f, -.086f, .017f),
                .014f, Ink.Moss, Ink.DeepGreen);
            card.Stroke(new Vector3(-.160f, .930f, .203f), new Vector3(-.046f, .874f, .221f),
                new Vector3(.095f, .904f, .210f), .012f, Vector3.forward, Ink.Leaf);
            card.Stroke(new Vector3(-.103f, .857f, .195f), new Vector3(-.043f, .820f, .209f),
                new Vector3(.020f, .834f, .204f), .006f, Vector3.forward, Ink.Leaf);
            card.Cut(new Vector3(.148f, .904f, -.154f), Quaternion.Euler(1f, 142f, -11f),
                CardMesh.Contour(-.041f, .072f, -.061f, -.019f, -.065f, -.138f,
                    -.035f, -.217f, .014f, -.171f, .059f, -.190f, .066f, -.094f, .052f, .069f),
                .021f, Ink.Moss, Ink.DeepGreen);
            for (int stitch = 0; stitch < 5; stitch++)
            {
                float y = .489f + .041f * stitch;
                card.Ribbon(new Vector3(-.109f, y, .145f), new Vector3(-.105f, y + .018f, .146f),
                    .005f, Vector3.forward, Ink.Stitch);
            }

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
                    new Vector3(side * .119f, 0f, 0f));
                CardMesh boot = new CardMesh();
                boot.Loft(new Vector3(0f, 0f, .036f), Quaternion.identity, Ink.Slate, Ink.InkBlack, 12,
                    new Ring(.010f, .078f, .123f, .046f),
                    new Ring(.035f, .093f, .140f, .045f),
                    new Ring(.083f, .089f, .137f, .043f),
                    new Ring(.122f, .077f, .109f, .020f),
                    new Ring(.172f, .056f, .082f, -.016f),
                    new Ring(.238f, .053f, .073f, -.020f));
                boot.Loft(Vector3.zero, Quaternion.identity, Ink.Pewter, Ink.Slate, 10,
                    new Ring(.170f, .064f, .073f), new Ring(.198f, .065f, .075f));
                boot.Loft(Vector3.zero, Quaternion.identity, Ink.Coat, Ink.CoatShadow, 10,
                    new Ring(.211f, .063f, .075f), new Ring(.280f, .092f, .086f),
                    new Ring(.405f, .091f, .096f));
                boot.Oval(new Vector3(0f, .271f, .089f), Quaternion.Euler(-8f, 0f, 0f),
                    .061f, .065f, .022f, Ink.Pewter, Ink.Umber, 10);
                boot.Oval(new Vector3(0f, .272f, .103f), Quaternion.Euler(-8f, 0f, 0f),
                    .044f, .046f, .010f, Ink.Slate, Ink.Brass, 10);
                for (int groove = -1; groove <= 1; groove++)
                    boot.Ribbon(new Vector3(groove * .031f, .109f, .132f),
                        new Vector3(groove * .032f, .093f, .164f), .007f,
                        new Vector3(0f, .8f, .6f), Ink.Pewter);
                Mount(legs[i], boot, "Boot and paper knee guard");

                arms[i] = Joint(body, i == 0 ? "Lantern arm" : "Claw arm",
                    new Vector3(side * .169f, .805f, -.006f));
                CardMesh arm = new CardMesh();
                Vector3 elbow = new Vector3(side * .084f, -.182f, .043f);
                Vector3 wrist = new Vector3(side * .127f, -.211f - .090f * i, .196f - .102f * i);
                Vector3 upper = elbow;
                arm.Loft(Vector3.zero, Quaternion.FromToRotation(Vector3.up, upper),
                    Ink.Coat, Ink.Lining, 16, new Ring(-.037f, .044f, .042f),
                    new Ring(.006f, .083f, .068f), new Ring(.058f, .088f, .065f),
                    new Ring(.145f, .074f, .056f), new Ring(upper.magnitude + .031f, .060f, .052f));
                Vector3 forearm = wrist - elbow;
                arm.Loft(elbow, Quaternion.FromToRotation(Vector3.up, forearm),
                    Ink.Tan, Ink.Leather, 16, new Ring(-.021f, .059f, .053f),
                    new Ring(.031f, .070f, .062f), new Ring(forearm.magnitude - .022f, .056f, .057f),
                    new Ring(forearm.magnitude + .023f, .051f, .050f));
                arm.Link(Vector3.Lerp(elbow, wrist, .74f), Vector3.Lerp(elbow, wrist, .85f),
                    .066f, .065f, Ink.Leather, Ink.Umber, 12);
                Vector3 seam = new Vector3(side * .012f, 0f, .065f);
                arm.Stroke(new Vector3(side * .035f, -.015f, .062f),
                    elbow * .55f + seam, elbow + seam, .009f, Vector3.forward, Ink.Cream);
                for (int stitch = 1; stitch <= 3; stitch++)
                {
                    Vector3 start = Vector3.Lerp(elbow, wrist, stitch * .18f) + seam;
                    arm.Ribbon(start, start + new Vector3(side * .010f, -.007f, .004f),
                        .005f, Vector3.forward, Ink.CoatShadow);
                }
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
            // The first control span stays on the spine as it leaves the coat.
            Vector3[] curve =
            {
                Vector3.zero, new Vector3(0f, -.021f, -.130f),
                new Vector3(.037f, -.039f, -.270f), new Vector3(.169f, -.028f, -.420f),
                new Vector3(.300f, -.017f, -.570f), new Vector3(.423f, .115f, -.650f),
                new Vector3(.433f, .290f, -.682f),
                new Vector3(.443f, .465f, -.714f), new Vector3(.363f, .619f, -.701f),
                new Vector3(.488f, .745f, -.679f)
            };
            const int steps = 14;
            Vector3[] path = new Vector3[steps * 3 + 1];
            for (int i = 0; i < path.Length; i++)
            {
                int span = Mathf.Min(i / steps, 2);
                float t = (i - span * steps) / (float)steps;
                int start = span * 3;
                Vector3 first = Vector3.Lerp(curve[start], curve[start + 1], t);
                Vector3 middle = Vector3.Lerp(curve[start + 1], curve[start + 2], t);
                Vector3 last = Vector3.Lerp(curve[start + 2], curve[start + 3], t);
                path[i] = Vector3.Lerp(Vector3.Lerp(first, middle, t), Vector3.Lerp(middle, last, t), t);
            }
            card.Tube(path, .043f, .004f, Ink.Rose, Ink.RoseShade, 10, Ink.Rust);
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
                    float pulp = Mathf.Sin(x * .12f + y * .19f) * Mathf.Cos(y * .26f - x * .04f);
                    float fibres = Mathf.Sin(x * .61f + y * .16f) * Mathf.Sin(y * .19f);
                    int tone = Mathf.RoundToInt(grainValue + pulp * 4f + fibres * 2f) + grain.Next(-6, 8);
                    if (grain.Next(22) == 0)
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
            public static Vector2[] Contour(params float[] coordinates)
            {
                int count = coordinates.Length / 2;
                Vector2[] controls = new Vector2[count];
                for (int i = 0; i < count; i++)
                    controls[i] = new Vector2(coordinates[2 * i], coordinates[2 * i + 1]);

                const int steps = 3;
                Vector2[] outline = new Vector2[count * steps];
                for (int i = 0; i < count; i++)
                {
                    Vector2 a = controls[(i + count - 1) % count];
                    Vector2 b = controls[i];
                    Vector2 c = controls[(i + 1) % count];
                    Vector2 d = controls[(i + 2) % count];
                    for (int step = 0; step < steps; step++)
                    {
                        float t = step / (float)steps;
                        outline[steps * i + step] = b + (c - a) * (.5f * t)
                            + (a * 2f - b * 5f + c * 4f - d) * (.5f * t * t)
                            + (d - a + (b - c) * 3f) * (.5f * t * t * t);
                    }
                }
                return outline;
            }

            public void Stroke(Vector3 start, Vector3 middle, Vector3 end, float width,
                Vector3 normal, Ink ink)
            {
                Vector3 previous = start;
                const int steps = 7;
                for (int i = 1; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    Vector3 point = Vector3.Lerp(Vector3.Lerp(start, middle, t), Vector3.Lerp(middle, end, t), t);
                    Ribbon(previous, point, width * (1f - .46f * t), normal, ink);
                    previous = point;
                }
            }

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

            public void Tube(Vector3[] path, float startRadius, float endRadius, Ink face, Ink seam,
                int segments, Ink? tip = null)
            {
                Vector3[,] rings = new Vector3[path.Length, segments];
                for (int row = 0; row < path.Length; row++)
                {
                    Vector3 tangent = (path[Mathf.Min(row + 1, path.Length - 1)]
                        - path[Mathf.Max(row - 1, 0)]).normalized;
                    Vector3 right = Vector3.Cross(tangent, tip.HasValue ? Vector3.right : Vector3.forward).normalized;
                    Vector3 up = Vector3.Cross(right, tangent);
                    float radius = Mathf.Lerp(startRadius, endRadius, row / (float)(path.Length - 1));

                    for (int i = 0; i < segments; i++)
                    {
                        float angle = i * Mathf.PI * 2f / segments;
                        rings[row, i] = path[row] +
                            radius * (Mathf.Cos(angle) * right + Mathf.Sin(angle) * up * (tip.HasValue ? .68f : 1f));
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
                        Ink pigment = face;
                        if (tip.HasValue)
                        {
                            if (row > last - 6)
                                pigment = tip.Value;
                            else if (row > 4 && row % 7 == 4 && (i == 4 || i == 5 || i == 6))
                                pigment = seam;
                        }
                        Quad(rings[row, i], rings[row, next], rings[row + 1, next], rings[row + 1, i],
                            outward, i == 2 ? seam : pigment);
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
