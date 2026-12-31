// What each enemy with a standing picture does while it waits, strikes, is struck and falls (Koudai-san, 2026-12-31: every
// enemy its own motion). Values only: EnemyAct.cs holds what they mean and how they are played.
//
// Written over from the approved page's values (enemy-acts/src/acts.js), string for string, so the two can be compared.
// Points are in px of the standing picture, whose enemies face left: a plus angle leans away from the hero.
using System;
using System.Collections.Generic;

namespace Depiction
{
    public static class EnemyActs
    {
        private static readonly Dictionary<string, FoeActs> ByArtId = new Dictionary<string, FoeActs>(StringComparer.Ordinal)
        {
            // 錆槍の竜兵: it lifts its spear and sets the butt down twice, lunges with the spear laid flat, and sinks on it as it falls
            ["polearm_warped"] = new FoeActs
            {
                Clear = 175f,
                Bends = new[]
                {
                    new ActBend("head", P(335f, 640f), P(340f, 715f), P(325f, 612f), new SwayZone(100f, 160f, P(235f, 565f), P(300f, 530f), P(375f, 455f), P(390f, 560f))),
                    new ActBend("arm", P(285f, 760f), P(262f, 800f), P(150f, 812f), new SwayZone(75f, 110f, P(95f, 812f), P(200f, 830f), P(280f, 800f))),
                    new ActBend("tail", P(470f, 1200f), P(465f, 1190f), P(540f, 1300f), new SwayZone(45f, 90f, P(480f, 1229f), P(520f, 1309f), P(575f, 1354f), P(618f, 1314f), P(618f, 1259f), P(578f, 1231f))),
                },
                Pieces = new[]
                {
                    new ActPiece("soldier_tail", false, new[] { "tail" }),
                },
                Layer = new ActLayer("spear", P(95f, 812f)) { Foot = P(95f, 1478f) },
                StrongShare = 1.4f,
                Idle = new FoeAct
                {
                    PeriodMs = 7200f,
                    Tracks = new[]
                    {
                        ("armY", "0:0 700:0 1250:34 1390:0i 1440:5 1500:0 1900:0 2350:24 2470:0i 7200:0"),
                        ("head", "0:0 700:0 1250:3 1390:-4i 1750:0 2350:2 2470:-3i 2850:0 7200:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(1385f, ActFxKind.Ring, 1, 16f, 130f, 420f, 0xcdbf9c) { At = P(95f, 1478f), Flat = 0.24f },
                        new ActFx(1385f, ActFxKind.Wisp, 7, 16f, 44f, 620f, 0xb0a588, 0x8d8570) { At = P(95f, 1475f), Box = P(60f, 0f), Direction = -90f, Spread = 175f, Near = 14f, Far = 46f },
                        new ActFx(2465f, ActFxKind.Ring, 1, 14f, 95f, 380f, 0xcdbf9c) { At = P(95f, 1478f), Flat = 0.24f },
                        new ActFx(2465f, ActFxKind.Wisp, 5, 14f, 36f, 560f, 0xb0a588) { At = P(95f, 1475f), Box = P(50f, 0f), Direction = -90f, Spread = 175f, Near = 12f, Far = 36f },
                    },
                },
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 260:26 350:6"),
                        ("go", "0:0 270:0 410:0.9i 450:1 760:1"),
                        ("rot", "0:0 260:5 450:-6i 760:-4"),
                        ("head", "0:0 260:5 450:-7 760:-4"),
                        ("armX", "0:0 260:62 370:40 450:-34o 760:-26"),
                        ("armY", "0:0 260:36 450:30 760:28"),
                        ("spear", "0:0 260:-74 760:-80"),
                        ("tail", "0:0 260:-9 450:10 760:3"),
                    },
                    Fx = new[]
                    {
                        new ActFx(425f, ActFxKind.Streak, 5, 60f, 130f, 230f, 0xffe9c8) { At = P(-560f, 830f), Box = P(40f, 40f), Direction = 180f, Spread = 4f, Near = 30f, Far = 110f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:26o 420:0"),
                        ("rot", "0:0 90:7o 420:0"),
                        ("head", "0:0 80:13o 240:-4 420:0"),
                        ("armX", "0:0 90:14o 420:0"),
                        ("spear", "0:0 90:9o 260:-3 420:0"),
                        ("tail", "0:0 100:-10 420:0"),
                        ("shake", "0:10 300:0"),
                    },
                },
                Fall = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 160:20o 1000:26"),
                        ("rot", "0:0 160:8o 420:-4 760:-15i 1000:-19"),
                        ("up", "0:0 420:-22 760:-46i 1000:-52"),
                        ("head", "0:0 160:12o 420:-17 1000:-23"),
                        ("armY", "0:0 420:22 1000:36"),
                        ("spear", "0:0 160:5o 480:3 820:-54i 1000:-66"),
                        ("tail", "0:0 160:-9 760:14 1000:16"),
                        ("dark", "0:1 300:1 850:0.4"),
                        ("fade", "0:1 660:1 1000:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(700f, ActFxKind.Wisp, 12, 30f, 80f, 640f, 0xb0a588, 0x8d8570) { At = P(280f, 1450f), Box = P(520f, 20f), Direction = -90f, Spread = 150f, Near = 16f, Far = 70f },
                    },
                },
            },
            // 瘴牙の走竜: it crouches, leaps and worries its bite
            ["shadow_hound"] = new FoeActs
            {
                Bends = new[]
                {
                    new ActBend("neck", P(430f, 290f), P(510f, 290f), P(390f, 290f), new SwayZone(140f, 200f, P(520f, 235f), P(300f, 240f), P(205f, 260f), P(60f, 310f))),
                    new ActBend("tail", P(960f, 290f), P(960f, 290f), P(1130f, 420f), new SwayZone(50f, 95f, P(975f, 300f), P(1090f, 380f), P(1200f, 470f), P(1275f, 535f), P(1282f, 585f), P(1240f, 606f), P(1164f, 575f))),
                },
                Pieces = new[]
                {
                    new ActPiece("hound_tail", false, new[] { "tail" }),
                },
                StrongShare = 1.45f,
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 240:52 340:0"),
                        ("go", "0:0 240:0 400:0.9i 450:1 760:1"),
                        ("up", "0:0 240:0 330:44o 450:0i"),
                        ("rot", "0:0 240:6 340:9 450:-6 760:-3"),
                        ("neck", "0:0 240:17 370:22 450:-15o 520:-21 590:-9 660:-19 760:-13"),
                        ("tail", "0:0 240:-7 450:9 760:3"),
                    },
                    Fx = new[]
                    {
                        new ActFx(430f, ActFxKind.Wisp, 9, 40f, 90f, 420f, 0x7848b0, 0x9e74d2) { At = P(70f, 350f), Direction = 175f, Spread = 70f, Near = 30f, Far = 110f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:46o 420:0"),
                        ("rot", "0:0 90:7o 420:0"),
                        ("neck", "0:0 80:24o 240:-8 420:0"),
                        ("tail", "0:0 120:-9 280:6 420:0"),
                        ("shake", "0:12 300:0"),
                    },
                },
                Fall = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 180:50o 1000:58"),
                        ("up", "0:0 130:26o 420:-14i 1000:-20"),
                        ("rot", "0:0 130:8o 420:-3 1000:-4"),
                        ("neck", "0:0 130:26o 420:-27i 520:-22 600:-27 1000:-29"),
                        ("tail", "0:0 160:-9 460:9i 1000:11"),
                        ("dark", "0:1 300:1 850:0.4"),
                        ("fade", "0:1 620:1 1000:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(420f, ActFxKind.Wisp, 14, 60f, 130f, 700f, 0x7848b0, 0x402868) { At = P(640f, 560f), Box = P(1000f, 60f), Direction = -90f, Spread = 60f, Near = 10f, Far = 60f },
                        new ActFx(560f, ActFxKind.Wisp, 16, 50f, 110f, 700f, 0x7848b0, 0x402868) { At = P(600f, 330f), Box = P(900f, 260f), Direction = -90f, Spread = 30f, Near = 50f, Far = 130f },
                    },
                },
            },
            // 瘴角の芽鹿: it rears, then brings its antlers down
            ["sprout_stag"] = new FoeActs
            {
                Bends = new[]
                {
                    new ActBend("neck", P(165f, 320f), P(205f, 370f), P(130f, 255f)),
                    new ActBend("leg", P(195f, 515f), P(212f, 512f), P(150f, 525f), new SwayZone(36f, 66f, P(285f, 495f), P(122f, 545f), P(149f, 707f), P(138f, 815f))),
                    new ActBend("leaf", P(262f, 285f), P(262f, 290f), P(300f, 180f), new SwayZone(95f, 150f, P(290f, 210f), P(330f, 40f), P(540f, 130f))),
                },
                Pieces = new[]
                {
                    new ActPiece("fawn_leaf", false, new[] { "leaf" }, "neck"),
                    new ActPiece("fawn_leg", true, new[] { "leg" }),
                },
                StrongShare = 1.4f,
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 250:34 350:10"),
                        ("go", "0:0 270:0 410:0.9i 450:1 760:1"),
                        ("up", "0:0 250:10 330:24 450:0i"),
                        ("rot", "0:0 250:19 330:15 450:-10i 760:-5"),
                        ("neck", "0:0 250:14 350:4 450:-33 560:-27 760:-29"),
                        ("leg", "0:0 250:26 450:-16 760:-6"),
                        ("leaf", "0:0 250:-14 450:22 580:-7 760:3"),
                    },
                    Fx = new[]
                    {
                        new ActFx(440f, ActFxKind.Leaf, 9, 12f, 22f, 620f, 0x3d5a48, 0x58785a) { At = P(250f, 170f), Direction = 190f, Spread = 110f, Near = 40f, Far = 130f, Drop = 50f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:34o 420:0"),
                        ("rot", "0:0 90:10o 420:0"),
                        ("neck", "0:0 80:22o 250:-7 420:0"),
                        ("leg", "0:0 90:20o 420:0"),
                        ("leaf", "0:0 90:-22o 240:15 420:0"),
                        ("shake", "0:11 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Leaf, 6, 12f, 20f, 600f, 0x3d5a48, 0x58785a) { At = P(320f, 140f), Direction = -60f, Spread = 130f, Near = 40f, Far = 100f, Drop = 70f },
                    },
                },
                Fall = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 160:30o 1000:22"),
                        ("rot", "0:0 160:12o 520:-17i 600:-15 1000:-18"),
                        ("up", "0:0 520:-26i 1000:-32"),
                        ("neck", "0:0 160:18o 520:-32i 640:-40 1000:-43"),
                        ("leg", "0:0 160:18 520:-24 1000:-28"),
                        ("leaf", "0:0 160:-20 520:26 700:18 1000:30"),
                        ("dark", "0:1 300:1 850:0.4"),
                        ("fade", "0:1 620:1 1000:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(480f, ActFxKind.Leaf, 18, 12f, 26f, 800f, 0x3d5a48, 0x58785a, 0x2b3f36) { At = P(330f, 200f), Box = P(260f, 260f), Direction = -90f, Spread = 150f, Near = 40f, Far = 130f, Drop = 90f },
                        new ActFx(520f, ActFxKind.Wisp, 9, 40f, 90f, 700f, 0x7848b0, 0x402868) { At = P(360f, 520f), Box = P(420f, 420f), Direction = -90f, Spread = 40f, Near = 40f, Far = 110f },
                    },
                },
            },
            // 蔓冠の大鹿: it lowers its antlers and tosses them up; it dies into fireflies
            ["vine_crown_stag"] = new FoeActs
            {
                Bends = new[]
                {
                    new ActBend("neck", P(520f, 640f), P(600f, 800f), P(400f, 540f), new SwayZone(260f, 380f, P(470f, 640f), P(340f, 450f), P(300f, 250f), P(560f, 220f))),
                    new ActBend("head", P(400f, 480f), P(430f, 560f), P(370f, 460f), new SwayZone(190f, 270f, P(270f, 470f), P(330f, 400f), P(300f, 260f), P(560f, 220f))),
                    new ActBend("mane", P(1000f, 900f), P(950f, 840f), P(1300f, 1130f), new SwayZone(260f, 480f, P(1000f, 850f), P(1250f, 1050f), P(1500f, 1350f))),
                },
                StrongShare = 1.4f,
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 280:40 380:8"),
                        ("go", "0:0 290:0 410:0.9i 450:1 760:1"),
                        ("rot", "0:0 280:4 420:-4 520:3 760:1"),
                        ("neck", "0:0 280:-17 420:-22 520:9o 640:4 760:6"),
                        ("head", "0:0 280:-13 420:-19 520:11o 760:5"),
                        ("mane", "0:0 280:-6 450:9 620:-4 760:2"),
                        ("up", "0:0 280:0 360:16 450:0i"),
                    },
                    Fx = new[]
                    {
                        new ActFx(150f, ActFxKind.Light, 26, 24f, 46f, 420f, 0xc8f578, 0x8cf0d4) { At = P(420f, 330f), Box = P(900f, 700f), Direction = 180f, Spread = 60f, Near = 40f, Far = 160f },
                        new ActFx(440f, ActFxKind.Light, 34, 24f, 50f, 700f, 0xc8f578, 0x8cf0d4, 0xf0ffc0) { At = P(260f, 300f), Box = P(240f, 260f), Direction = 200f, Spread = 120f, Near = 90f, Far = 300f },
                        new ActFx(445f, ActFxKind.Ring, 1, 60f, 380f, 380f, 0xc8f578) { At = P(240f, 300f) },
                        new ActFx(440f, ActFxKind.Leaf, 14, 16f, 32f, 760f, 0x3d5a38, 0x6e9048, 0x2c4030) { At = P(420f, 520f), Box = P(300f, 300f), Direction = 190f, Spread = 100f, Near = 60f, Far = 200f, Drop = 60f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:26o 420:0"),
                        ("rot", "0:0 90:3o 420:0"),
                        ("neck", "0:0 90:9o 260:-4 420:0"),
                        ("head", "0:0 80:10o 250:-5 420:0"),
                        ("mane", "0:0 100:-9 260:6 420:0"),
                        ("shake", "0:10 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(10f, ActFxKind.Leaf, 14, 16f, 30f, 760f, 0x3d5a38, 0x6e9048, 0x2c4030) { At = P(760f, 760f), Box = P(700f, 260f), Direction = -50f, Spread = 170f, Near = 50f, Far = 150f, Drop = 90f },
                        new ActFx(10f, ActFxKind.Light, 16, 22f, 44f, 700f, 0xc8f578, 0x8cf0d4) { At = P(640f, 640f), Box = P(600f, 300f), Direction = -70f, Spread = 170f, Near = 60f, Far = 180f },
                    },
                },
                Fall = new FoeAct
                {
                    LengthMs = 1600f,
                    Tracks = new[]
                    {
                        ("wind", "0:0 200:26o 1600:26"),
                        ("rot", "0:0 200:4o 760:-6i 1600:-8"),
                        ("up", "0:0 200:0 760:-44i 1600:-56"),
                        ("neck", "0:0 200:9o 760:-19i 1600:-23"),
                        ("head", "0:0 200:9o 760:-19 1600:-25"),
                        ("mane", "0:0 200:-7 760:9 1600:12"),
                        ("dark", "0:1 500:1 1300:0.5"),
                        ("fade", "0:1 900:1 1600:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(300f, ActFxKind.Light, 60, 24f, 54f, 1300f, 0xc8f578, 0x8cf0d4, 0xf0ffc0) { At = P(760f, 850f), Box = P(1200f, 900f), Direction = -90f, Spread = 40f, Near = 90f, Far = 330f },
                        new ActFx(800f, ActFxKind.Light, 60, 24f, 54f, 1300f, 0xc8f578, 0x8cf0d4, 0xf0ffc0) { At = P(760f, 900f), Box = P(1200f, 900f), Direction = -90f, Spread = 40f, Near = 90f, Far = 360f },
                        new ActFx(700f, ActFxKind.Leaf, 34, 16f, 34f, 1100f, 0x3d5a38, 0x6e9048, 0x2c4030) { At = P(900f, 850f), Box = P(1000f, 600f), Direction = -70f, Spread = 160f, Near = 50f, Far = 190f, Drop = 110f },
                    },
                },
            },
            // 茸の小人: it swings its staff down over its cap; the staff stays straight
            ["mushroom_folk"] = new FoeActs
            {
                Clear = 135f,
                Bends = new[]
                {
                    new ActBend("staff", P(150f, 440f), P(330f, 445f), P(235f, 445f)),
                    new ActBend("arm", P(380f, 425f), P(400f, 425f), P(320f, 425f)),
                    new ActBend("cap", P(470f, 370f), P(470f, 440f), P(470f, 372f)),
                },
                Pieces = new[]
                {
                    new ActPiece("folk_arm", false, new[] { "staff", "arm" }, "cap"),
                },
                StrongShare = 1.4f,
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 250:26 350:0"),
                        ("go", "0:0 260:0 410:0.9i 450:1 760:1"),
                        ("up", "0:0 260:0 350:20 450:0i"),
                        ("rot", "0:0 250:10 450:-11i 760:-7"),
                        ("arm", "0:0 250:22 450:-13i 520:-9 760:-11"),
                        ("staff", "0:0 250:17 450:-27i 520:-22 760:-24"),
                        ("cap", "0:0 250:7 450:-11 560:5 760:-3"),
                    },
                    Fx = new[]
                    {
                        new ActFx(450f, ActFxKind.Light, 18, 18f, 34f, 600f, 0x96ecd4, 0xbee2be) { At = P(60f, 120f), Box = P(90f, 90f), Direction = 180f, Spread = 170f, Near = 40f, Far = 130f },
                        new ActFx(445f, ActFxKind.Ring, 1, 20f, 150f, 260f, 0x96ecd4) { At = P(60f, 130f) },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:36o 420:0"),
                        ("rot", "0:0 90:11o 420:0"),
                        ("cap", "0:0 80:13o 230:-9 420:0"),
                        ("arm", "0:0 90:9o 420:0"),
                        ("staff", "0:0 90:8o 420:0"),
                        ("shake", "0:11 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Light, 14, 14f, 26f, 620f, 0x96ecd4, 0xbee2be) { At = P(450f, 370f), Box = P(420f, 30f), Direction = 90f, Spread = 90f, Near = 30f, Far = 90f, Drop = 20f },
                    },
                },
                Fall = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 180:30o 1000:36"),
                        ("rot", "0:0 180:12o 380:6 620:34i 1000:40"),
                        ("up", "0:0 1000:-16"),
                        ("cap", "0:0 180:12o 420:-12 640:17i 1000:21"),
                        ("arm", "0:0 180:14 620:-14 1000:-18"),
                        ("staff", "0:0 180:14 620:-42i 1000:-50"),
                        ("dark", "0:1 300:1 850:0.4"),
                        ("fade", "0:1 620:1 1000:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(420f, ActFxKind.Light, 34, 14f, 30f, 800f, 0x96ecd4, 0xbee2be, 0x8f8ad6) { At = P(470f, 330f), Box = P(560f, 120f), Direction = -90f, Spread = 200f, Near = 30f, Far = 140f },
                    },
                },
            },
            // 森のスライム: it has no head to keep whole, so it may stretch: it flattens, leaps and lands on the hero
            ["forest_slime"] = new FoeActs
            {
                Bends = new[]
                {
                    new ActBend("crown", P(450f, 430f), P(450f, 470f), P(460f, 150f)),
                },
                StrongShare = 1.35f,
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 230:16 330:0"),
                        ("go", "0:0 240:0 400:0.92i 450:1 760:1"),
                        ("up", "0:0 230:0 340:58o 450:0i"),
                        ("sx", "0:1 230:1.24 340:0.84 450:1.3o 560:0.93 660:1.05 760:1"),
                        ("sy", "0:1 230:0.7 340:1.26 450:0.66o 560:1.13 660:0.96 760:1"),
                        ("crown", "0:0 230:12 340:20 450:-22 560:12 760:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(450f, ActFxKind.Wisp, 12, 30f, 70f, 460f, 0x3a5c5c, 0x46aa78) { At = P(441f, 790f), Box = P(600f, 20f), Direction = -90f, Spread = 170f, Near = 40f, Far = 120f },
                        new ActFx(450f, ActFxKind.Light, 12, 14f, 26f, 560f, 0x78dc96) { At = P(441f, 700f), Box = P(500f, 60f), Direction = -90f, Spread = 150f, Near = 60f, Far = 150f, Drop = 60f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:30o 420:0"),
                        ("sx", "0:1 80:0.78o 190:1.17 300:0.95 420:1"),
                        ("sy", "0:1 80:1.13o 190:0.85 300:1.05 420:1"),
                        ("crown", "0:0 80:26o 220:-14 420:0"),
                        ("shake", "0:10 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Light, 8, 14f, 26f, 520f, 0x78dc96) { At = P(380f, 480f), Direction = -20f, Spread = 130f, Near = 50f, Far = 120f, Drop = 70f },
                    },
                },
                Fall = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("sx", "0:1 120:0.82o 330:1.12 1000:1.6i"),
                        ("sy", "0:1 120:1.2o 330:0.9 760:0.3i 1000:0.16"),
                        ("crown", "0:0 120:18o 400:-20 1000:-34"),
                        ("dark", "0:1 300:1 900:0.55"),
                        ("fade", "0:1 680:1 1000:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(260f, ActFxKind.Light, 26, 16f, 32f, 860f, 0x78dc96, 0xb4f0b4) { At = P(441f, 520f), Box = P(420f, 420f), Direction = -90f, Spread = 50f, Near = 60f, Far = 190f },
                        new ActFx(500f, ActFxKind.Wisp, 12, 50f, 110f, 600f, 0x3a5c5c, 0x2c424e) { At = P(441f, 780f), Box = P(800f, 40f), Direction = -90f, Spread = 60f, Near = 20f, Far = 70f },
                    },
                },
            },
            // 落ち角の芽: it leans back with its petals open and spits light
            ["sprout_stag_bud"] = new FoeActs
            {
                Bends = new[]
                {
                    new ActBend("left", P(250f, 195f), P(262f, 215f), P(230f, 130f), new SwayZone(34f, 62f, P(245f, 195f), P(228f, 125f), P(168f, 68f))),
                    new ActBend("right", P(395f, 195f), P(380f, 215f), P(412f, 140f), new SwayZone(34f, 62f, P(395f, 195f), P(418f, 130f), P(482f, 106f))),
                    new ActBend("head", P(320f, 260f), P(320f, 330f), P(320f, 235f), new SwayZone(200f, 260f, P(320f, 280f), P(320f, 10f))),
                    new ActBend("stem", P(325f, 640f), P(325f, 670f), P(322f, 420f), new SwayZone(200f, 260f, P(325f, 670f), P(320f, 10f))),
                },
                Pieces = new[]
                {
                    new ActPiece("bud_left", false, new[] { "left" }),
                    new ActPiece("bud_right", false, new[] { "right" }),
                },
                StrongShare = 1.45f,
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 280:10 380:0"),
                        ("go", "0:0 290:0 420:0.55i 450:0.62 760:0.62"),
                        ("stem", "0:0 280:15 450:-17i 540:-10 760:-13"),
                        ("head", "0:0 280:17 450:-22i 540:-13 760:-17"),
                        ("left", "0:0 280:-24 450:-34 760:-18"),
                        ("right", "0:0 280:24 450:34 760:18"),
                    },
                    Fx = new[]
                    {
                        new ActFx(120f, ActFxKind.Light, 12, 16f, 30f, 300f, 0xbee878) { At = P(318f, 60f), Box = P(260f, 200f), Direction = 90f, Spread = 60f, Near = 20f, Far = 60f },
                        new ActFx(420f, ActFxKind.Light, 22, 22f, 44f, 560f, 0xbee878, 0xe6ffb0) { At = P(230f, 60f), Box = P(70f, 70f), Direction = 186f, Spread = 40f, Near = 90f, Far = 270f },
                        new ActFx(430f, ActFxKind.Flash, 1, 50f, 170f, 220f, 0xdcffa0) { At = P(240f, 70f) },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("stem", "0:0 90:14o 240:-6 420:0"),
                        ("head", "0:0 80:18o 230:-9 420:0"),
                        ("left", "0:0 90:14o 420:0"),
                        ("right", "0:0 90:-14o 420:0"),
                        ("wind", "0:0 90:16o 420:0"),
                        ("shake", "0:10 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Light, 9, 16f, 30f, 560f, 0xbee878) { At = P(318f, 90f), Box = P(100f, 60f), Direction = -60f, Spread = 180f, Near = 30f, Far = 100f, Drop = 30f },
                    },
                },
                Fall = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("stem", "0:0 150:14o 480:-19 760:-46i 1000:-52"),
                        ("head", "0:0 150:16o 480:-22 760:-42i 820:-37 1000:-43"),
                        ("left", "0:0 400:24 1000:30"),
                        ("right", "0:0 400:-24 1000:-30"),
                        ("up", "0:0 1000:-12"),
                        ("dark", "0:1 260:1 800:0.32"),
                        ("fade", "0:1 720:1 1000:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(120f, ActFxKind.Light, 26, 18f, 40f, 1000f, 0xbee878, 0xe6ffb0) { At = P(318f, 110f), Box = P(120f, 160f), Direction = -90f, Spread = 60f, Near = 70f, Far = 240f },
                    },
                },
            },
            // 散り葉の芽: the whirl of leaves turns about its middle for good
            ["vine_crown_stag_sprout"] = new FoeActs
            {
                Middle = P(357f, 375f),
                Bends = new[]
                {
                    new ActBend("root", P(342f, 650f), P(345f, 640f), P(342f, 700f)),
                },
                Layer = new ActLayer("whirl", P(355f, 375f)) { Spins = true },
                StrongShare = 1.35f,
                Idle = new FoeAct
                {
                    PeriodMs = 6400f,
                    Tracks = new[]
                    {
                        ("whirl", "0:0 6400:360l"),
                    },
                },
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 250:30 340:0"),
                        ("go", "0:0 260:0 410:0.92i 450:1 760:1"),
                        ("up", "0:0 250:16 450:0"),
                        ("whirl", "0:0 250:-70 450:380i 760:900o"),
                        ("big", "0:1 250:0.92 450:1.14 760:1.05"),
                        ("root", "0:0 250:-14 450:24 760:9"),
                    },
                    Fx = new[]
                    {
                        new ActFx(420f, ActFxKind.Leaf, 24, 16f, 32f, 560f, 0x4f8a42, 0x8ab84e, 0x2c5a40) { At = P(355f, 375f), Box = P(420f, 420f), Direction = 184f, Spread = 100f, Near = 90f, Far = 260f },
                        new ActFx(430f, ActFxKind.Arc, 3, 210f, 280f, 300f, 0xc8f59a) { At = P(355f, 375f) },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:44o 420:0"),
                        ("up", "0:0 100:12o 420:0"),
                        ("whirl", "0:0 110:-96o 420:0"),
                        ("big", "0:1 80:0.9o 220:1.05 420:1"),
                        ("root", "0:0 90:-22o 240:14 420:0"),
                        ("shake", "0:11 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Leaf, 12, 14f, 28f, 620f, 0x4f8a42, 0x8ab84e, 0x2c5a40) { At = P(355f, 375f), Box = P(400f, 400f), Direction = -20f, Spread = 220f, Near = 50f, Far = 150f, Drop = 60f },
                    },
                },
                Fall = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("up", "0:0 1000:-22"),
                        ("whirl", "0:0 1000:560o"),
                        ("big", "0:1 160:1.08 420:0.95 1000:0.42i"),
                        ("root", "0:0 500:16 1000:26"),
                        ("dark", "0:1 300:1 850:0.5"),
                        ("glow", "0:0 160:0.3 420:0"),
                        ("fade", "0:1 600:1 1000:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(160f, ActFxKind.Leaf, 26, 18f, 36f, 860f, 0x4f8a42, 0x8ab84e, 0x2c5a40) { At = P(355f, 375f), Box = P(460f, 460f), Spread = 360f, Near = 80f, Far = 240f, Drop = 60f },
                        new ActFx(460f, ActFxKind.Leaf, 26, 18f, 36f, 860f, 0x4f8a42, 0x8ab84e, 0x2c5a40) { At = P(355f, 375f), Box = P(360f, 360f), Spread = 360f, Near = 80f, Far = 240f, Drop = 60f },
                        new ActFx(400f, ActFxKind.Light, 26, 18f, 38f, 960f, 0xc4ec78, 0xaade8c) { At = P(355f, 375f), Box = P(260f, 260f), Direction = -90f, Spread = 90f, Near = 60f, Far = 220f },
                    },
                },
            },
            // 捕り花: the flower draws back and bites; it dies wilting to the ground
            ["snare_bloom"] = new FoeActs
            {
                Clear = 150f,
                Bends = new[]
                {
                    new ActBend("flower", P(805f, 370f), P(835f, 440f), P(775f, 330f), new SwayZone(270f, 330f, P(800f, 340f), P(660f, 150f))),
                    new ActBend("stem", P(725f, 740f), P(715f, 800f), P(780f, 520f), new SwayZone(270f, 330f, P(718f, 800f), P(720f, 650f), P(830f, 480f), P(800f, 330f), P(660f, 150f))),
                    new ActBend("vine", P(560f, 725f), P(640f, 760f), P(430f, 700f), new SwayZone(62f, 115f, P(640f, 750f), P(480f, 715f), P(330f, 660f), P(270f, 560f), P(170f, 530f), P(100f, 600f))),
                    new ActBend("tip", P(300f, 590f), P(325f, 640f), P(250f, 540f), new SwayZone(70f, 120f, P(300f, 600f), P(240f, 540f), P(170f, 530f), P(60f, 620f))),
                },
                Pieces = new[]
                {
                    new ActPiece("bloom_head", false, new[] { "flower", "stem" }),
                    new ActPiece("bloom_vine", true, new[] { "tip", "vine" }),
                },
                StrongShare = 1.4f,
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 260:14 350:0"),
                        ("go", "0:0 280:0 410:0.9i 450:1 760:1"),
                        ("rot", "0:0 260:3 450:-5 760:-3"),
                        ("stem", "0:0 260:19 450:-23i 540:-17 760:-19"),
                        ("flower", "0:0 260:17 400:21 450:-26 520:-12 600:-23 760:-17"),
                        ("vine", "0:0 260:24 450:-11i 760:-5"),
                        ("tip", "0:0 260:27 380:17 450:-26 760:-9"),
                    },
                    Fx = new[]
                    {
                        new ActFx(440f, ActFxKind.Light, 16, 16f, 30f, 600f, 0xd696e2, 0xffd0f0) { At = P(560f, 260f), Box = P(160f, 160f), Direction = 170f, Spread = 120f, Near = 50f, Far = 150f, Drop = 30f },
                        new ActFx(440f, ActFxKind.Petal, 5, 14f, 24f, 650f, 0xa03070, 0x6d2258) { At = P(560f, 260f), Direction = 190f, Spread = 120f, Near = 50f, Far = 120f, Drop = 60f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("stem", "0:0 90:15o 240:-6 420:0"),
                        ("flower", "0:0 80:20o 230:-11 420:0"),
                        ("vine", "0:0 90:13o 420:0"),
                        ("tip", "0:0 110:18 260:-9 420:0"),
                        ("wind", "0:0 90:14o 420:0"),
                        ("shake", "0:11 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Petal, 6, 14f, 24f, 640f, 0xa03070, 0x6d2258) { At = P(640f, 220f), Direction = -40f, Spread = 160f, Near = 40f, Far = 110f, Drop = 80f },
                    },
                },
                Fall = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("stem", "0:0 150:16o 460:-24i 700:-52 1000:-60"),
                        ("flower", "0:0 150:20o 460:-20 700:-46 1000:-54"),
                        ("vine", "0:0 150:14 600:-15 1000:-19"),
                        ("tip", "0:0 150:16 600:-22 1000:-28"),
                        ("up", "0:0 1000:-10"),
                        ("dark", "0:1 260:1 850:0.34"),
                        ("fade", "0:1 700:1 1000:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(430f, ActFxKind.Petal, 15, 14f, 28f, 800f, 0xa03070, 0x6d2258, 0xc05090) { At = P(520f, 420f), Box = P(320f, 240f), Direction = -90f, Spread = 200f, Near = 20f, Far = 90f, Drop = 110f },
                    },
                },
            },
            // 大きな蛾: it rises with its wings wide and beats a gust forward
            ["great_moth"] = new FoeActs
            {
                Bends = new[]
                {
                    new ActBend("far", P(330f, 560f), P(345f, 590f), P(285f, 480f), new SwayZone(190f, 260f, P(330f, 560f), P(180f, 330f), P(90f, 130f))),
                    new ActBend("near", P(510f, 620f), P(500f, 640f), P(620f, 520f), new SwayZone(260f, 330f, P(540f, 590f), P(760f, 420f), P(1000f, 80f))),
                    new ActBend("low", P(560f, 680f), P(540f, 670f), P(680f, 720f), new SwayZone(190f, 250f, P(570f, 690f), P(800f, 740f), P(1040f, 930f))),
                },
                Pieces = new[]
                {
                    new ActPiece("moth_far", false, new[] { "far" }),
                    new ActPiece("moth_low", false, new[] { "low" }),
                    new ActPiece("moth_near", false, new[] { "near" }),
                },
                StrongShare = 1.35f,
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 280:40 370:20"),
                        ("go", "0:0 290:0 450:0.7o 760:0.62"),
                        ("up", "0:0 280:58 450:18i 760:26"),
                        ("rot", "0:0 280:12 450:-13i 560:-8 760:-6"),
                        ("near", "0:0 90:-9 180:5 280:20 450:-29i 560:-17 660:-24 760:-10"),
                        ("far", "0:0 90:8 180:-4 280:-13 450:17i 560:9 760:5"),
                        ("low", "0:0 90:-6 280:15 450:-18i 760:-6"),
                    },
                    Fx = new[]
                    {
                        new ActFx(400f, ActFxKind.Gust, 6, 120f, 210f, 420f, 0xbfeee8, 0x8fd0dc) { At = P(120f, 620f), Box = P(80f, 420f), Direction = 180f, Spread = 16f, Near = 150f, Far = 330f },
                        new ActFx(400f, ActFxKind.Light, 26, 14f, 26f, 620f, 0x6ed6ce, 0x82a0d2) { At = P(260f, 520f), Box = P(300f, 420f), Direction = 180f, Spread = 50f, Near = 120f, Far = 330f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:46o 420:0"),
                        ("up", "0:0 120:-26o 420:0"),
                        ("rot", "0:0 90:18o 260:-5 420:0"),
                        ("near", "0:0 80:18o 200:-16 310:9 420:0"),
                        ("far", "0:0 80:-14o 200:11 420:0"),
                        ("low", "0:0 80:12o 200:-11 420:0"),
                        ("shake", "0:11 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Light, 16, 12f, 24f, 700f, 0x6ed6ce, 0x82a0d2) { At = P(560f, 460f), Box = P(420f, 320f), Spread = 200f, Near = 30f, Far = 110f, Drop = 50f },
                    },
                },
                Fall = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 180:36o 1000:56"),
                        ("up", "0:0 160:22o 760:-86i 1000:-90"),
                        ("rot", "0:0 160:20o 420:-16 760:44 1000:48"),
                        ("near", "0:0 160:18 420:-34 760:-46 1000:-52"),
                        ("far", "0:0 160:-13 420:14 1000:19"),
                        ("low", "0:0 160:13 420:-22 1000:-30"),
                        ("dark", "0:1 300:1 850:0.4"),
                        ("fade", "0:1 700:1 1000:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(120f, ActFxKind.Light, 38, 12f, 26f, 900f, 0x6ed6ce, 0x82a0d2) { At = P(560f, 460f), Box = P(760f, 560f), Direction = 90f, Spread = 90f, Near = 10f, Far = 80f, Drop = 80f },
                    },
                },
            },
            // 枝の小鬼: it tilts its head left and right, then shakes it; its hood falls off as it dies
            ["twig_imp"] = new FoeActs
            {
                Bends = new[]
                {
                    new ActBend("arm", P(140f, 570f), P(165f, 560f), P(105f, 625f), new SwayZone(44f, 80f, P(140f, 570f), P(70f, 650f), P(30f, 730f))),
                    new ActBend("tail", P(390f, 840f), P(380f, 820f), P(490f, 930f), new SwayZone(80f, 140f, P(430f, 880f), P(510f, 960f), P(760f, 960f))),
                },
                Pieces = new[]
                {
                    new ActPiece("imp_arm", true, new[] { "arm" }),
                },
                Layer = new ActLayer("hood", P(232f, 410f)) { Tilts = true, Front = true },
                StrongShare = 1.3f,
                Idle = new FoeAct
                {
                    PeriodMs = 5200f,
                    Tracks = new[]
                    {
                        ("hood", "0:0 500:0 760:15 1350:15 1560:-13 2150:-13 2380:0 3300:0 3400:9 3520:-9 3640:9 3760:-9 3880:7 4000:-4 4140:0 5200:0"),
                        ("hoodX", "0:0 500:0 760:9 1350:9 1560:-12 2150:-12 2380:0 3300:0 3400:-8 3520:8 3640:-8 3760:8 3880:-5 4140:0 5200:0"),
                        ("arm", "0:0 3250:0 3450:16 3650:4 3850:16 4200:0 5200:0"),
                        ("tail", "0:0 760:-5 1560:5 2380:0 5200:0"),
                    },
                },
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 230:24 330:0"),
                        ("go", "0:0 240:0 400:0.92i 450:1 760:1"),
                        ("up", "0:0 230:0 340:72o 450:0i"),
                        ("rot", "0:0 230:9 340:15 450:-19i 560:-10 760:-10"),
                        ("hood", "0:0 230:11 340:14 450:-19 560:-4 760:-9"),
                        ("arm", "0:0 230:30 360:78 450:-26i 760:-12"),
                        ("tail", "0:0 230:8 340:-15 450:14 760:3"),
                    },
                    Fx = new[]
                    {
                        new ActFx(440f, ActFxKind.Claw, 3, 80f, 120f, 220f, 0xfff2d8) { At = P(-10f, 640f), Box = P(60f, 130f), Direction = 200f, Spread = 10f, Near = 20f, Far = 50f },
                        new ActFx(450f, ActFxKind.Leaf, 6, 10f, 18f, 580f, 0x8a7a58, 0xa9d238) { At = P(240f, 300f), Direction = 190f, Spread = 140f, Near = 40f, Far = 110f, Drop = 60f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 100:52o 420:0"),
                        ("up", "0:0 100:24o 230:0i 420:0"),
                        ("rot", "0:0 100:20o 420:0"),
                        ("hood", "0:0 80:26o 220:-15 330:7 420:0"),
                        ("arm", "0:0 90:42o 420:0"),
                        ("tail", "0:0 100:-14 420:0"),
                        ("shake", "0:10 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Twig, 6, 14f, 24f, 600f, 0x6b5f50, 0x8a7a58) { At = P(240f, 520f), Direction = -40f, Spread = 150f, Near = 40f, Far = 110f, Drop = 100f },
                    },
                },
                Fall = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 160:34o 1000:38"),
                        ("up", "0:0 130:22o 330:0i 1000:-16"),
                        ("rot", "0:0 130:14o 330:5 1000:9"),
                        ("hood", "0:0 130:20o 330:-8 700:-44i 1000:-52"),
                        ("hoodX", "0:0 330:0 700:-80 1000:-96"),
                        ("hoodY", "0:0 330:0 700:-390i 780:-360 860:-392 1000:-395"),
                        ("arm", "0:0 330:-18 700:-42"),
                        ("tail", "0:0 330:9 1000:15"),
                        ("dark", "0:1 300:1 850:0.45"),
                        ("fade", "0:1 700:1 1000:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(330f, ActFxKind.Twig, 22, 16f, 34f, 740f, 0x6b5f50, 0x8a7a58, 0x4a4238) { At = P(260f, 680f), Box = P(240f, 420f), Direction = -90f, Spread = 170f, Near = 40f, Far = 120f, Drop = 190f },
                        new ActFx(330f, ActFxKind.Leaf, 12, 12f, 22f, 860f, 0x8a7a58, 0xa9d238, 0x6b7a3a) { At = P(250f, 420f), Box = P(300f, 260f), Direction = -90f, Spread = 170f, Near = 40f, Far = 130f, Drop = 90f },
                    },
                },
            },
            // 枝の小鬼, the second picture: it hops, and somersaults into its blow
            ["twig_imp_b"] = new FoeActs
            {
                Bends = new[]
                {
                    new ActBend("hood", P(225f, 345f), P(245f, 430f), P(215f, 325f), new SwayZone(250f, 310f, P(190f, 300f), P(220f, 180f), P(400f, 50f))),
                    new ActBend("front", P(130f, 470f), P(155f, 455f), P(105f, 530f), new SwayZone(44f, 78f, P(130f, 470f), P(55f, 570f), P(30f, 650f))),
                    new ActBend("back", P(420f, 430f), P(405f, 410f), P(480f, 490f), new SwayZone(46f, 82f, P(430f, 430f), P(480f, 500f), P(520f, 700f))),
                },
                Pieces = new[]
                {
                    new ActPiece("hop_front", true, new[] { "front" }),
                    new ActPiece("hop_back", true, new[] { "back" }),
                },
                StrongShare = 1.3f,
                Idle = new FoeAct
                {
                    PeriodMs = 4400f,
                    Tracks = new[]
                    {
                        ("hood", "0:0 300:0 420:-13 560:12 700:-13 840:12 980:-7 1120:0 2300:0 2600:17 3500:17 3750:0 4400:0"),
                        ("hoodX", "0:0 300:0 420:9 560:-9 700:9 840:-9 980:4 1120:0 2300:0 2600:10 3500:10 3750:0 4400:0"),
                        ("up", "0:0 1200:0 1340:15o 1480:0i 1600:0 1740:15o 1880:0i 4400:0"),
                        ("front", "0:0 1200:0 1340:22 1480:0 1740:22 1880:0 4400:0"),
                        ("back", "0:0 1200:0 1340:-20 1480:0 1740:-20 1880:0 4400:0"),
                    },
                },
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 210:22 300:0"),
                        ("go", "0:0 210:0 420:0.95 450:1 760:1"),
                        ("up", "0:0 210:0 320:92o 450:0i"),
                        ("roll", "0:0 210:12 430:-352i 470:-366 560:-360 760:-360"),
                        ("hood", "0:0 210:10 340:-10 450:-15 560:4 760:-6"),
                        ("front", "0:0 210:34 450:-20i 760:-8"),
                        ("back", "0:0 210:-24 450:34i 760:12"),
                    },
                    Fx = new[]
                    {
                        new ActFx(440f, ActFxKind.Claw, 3, 80f, 120f, 220f, 0xfff2d8) { At = P(0f, 560f), Box = P(60f, 130f), Direction = 200f, Spread = 10f, Near = 20f, Far = 50f },
                        new ActFx(450f, ActFxKind.Leaf, 6, 10f, 18f, 580f, 0x8a7a58, 0xa9d238) { At = P(240f, 300f), Direction = 190f, Spread = 140f, Near = 40f, Far = 110f, Drop = 60f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 100:52o 420:0"),
                        ("up", "0:0 100:30o 230:0i 420:0"),
                        ("rot", "0:0 100:23o 420:0"),
                        ("hood", "0:0 80:24o 220:-14 330:7 420:0"),
                        ("front", "0:0 90:38o 420:0"),
                        ("back", "0:0 90:-32o 420:0"),
                        ("shake", "0:10 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Twig, 6, 14f, 24f, 600f, 0x6b5f50, 0x8a7a58) { At = P(260f, 500f), Direction = -40f, Spread = 150f, Near = 40f, Far = 110f, Drop = 100f },
                    },
                },
                Fall = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 460:96o 1000:104"),
                        ("up", "0:0 180:60o 460:-8i 540:6 620:-10 1000:-16"),
                        ("roll", "0:0 460:150 620:172 1000:176"),
                        ("hood", "0:0 200:24 460:-14 620:6 1000:9"),
                        ("front", "0:0 300:60 1000:44"),
                        ("back", "0:0 300:-56 1000:-40"),
                        ("dark", "0:1 300:1 850:0.45"),
                        ("fade", "0:1 680:1 1000:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(440f, ActFxKind.Twig, 20, 16f, 34f, 740f, 0x6b5f50, 0x8a7a58, 0x4a4238) { At = P(320f, 900f), Box = P(300f, 200f), Direction = -90f, Spread = 160f, Near = 40f, Far = 130f, Drop = 150f },
                        new ActFx(440f, ActFxKind.Leaf, 12, 12f, 22f, 860f, 0x8a7a58, 0xa9d238, 0x6b7a3a) { At = P(300f, 800f), Box = P(300f, 260f), Direction = -90f, Spread = 170f, Near = 40f, Far = 130f, Drop = 90f },
                    },
                },
            },
            // はじけ種: its attack is the burst of BattleCore's SelfDestruct (it is gone after it), Charge the turn of Fuse before
            ["forest_pelter"] = new FoeActs
            {
                Middle = P(400f, 430f),
                Bends = new[]
                {
                    new ActBend("stalk", P(505f, 170f), P(500f, 185f), P(535f, 85f), new SwayZone(60f, 100f, P(505f, 170f), P(540f, 75f), P(600f, 35f), P(650f, 55f))),
                    new ActBend("roots", P(430f, 740f), P(430f, 735f), P(440f, 880f)),
                },
                StrongShare = 1.3f,
                Idle = new FoeAct
                {
                    PeriodMs = 4800f,
                    Tracks = new[]
                    {
                        ("roll", "0:0 1200:9 2400:0 3600:-9 4800:0"),
                        ("stalk", "0:0 1300:-13 2500:4 3700:13 4800:0"),
                        ("roots", "0:0 1400:13 2600:-4 3800:-13 4800:0"),
                    },
                },
                Attack = new FoeAct
                {
                    Gone = true,
                    Tracks = new[]
                    {
                        ("big", "0:1.18 200:1.02 330:1.3 390:1.24 450:1.62i 520:1.9"),
                        ("wind", "0:0 200:14 330:0"),
                        ("go", "0:0 200:0 450:0.62i"),
                        ("shake", "0:4 330:14 450:22"),
                        ("up", "0:10 200:2 450:26"),
                        ("glow", "0:0.2 200:0.1 330:0.6 390:0.3 450:1"),
                        ("stalk", "0:0 200:-20 450:28"),
                        ("roots", "0:0 200:12 450:-24"),
                        ("fade", "0:1 440:1 500:0l"),
                    },
                    Fx = new[]
                    {
                        new ActFx(440f, ActFxKind.Flash, 1, 160f, 560f, 300f, 0xd8fff0) { At = P(400f, 430f) },
                        new ActFx(445f, ActFxKind.Ring, 1, 90f, 720f, 460f, 0xa8f0d8) { At = P(400f, 430f) },
                        new ActFx(460f, ActFxKind.Ring, 1, 40f, 460f, 560f, 0xc88fd0) { At = P(400f, 430f) },
                        new ActFx(445f, ActFxKind.Shard, 26, 18f, 44f, 760f, 0x6d4258, 0x8d5a70, 0x4a2f42) { At = P(400f, 430f), Box = P(300f, 300f), Direction = 180f, Spread = 360f, Near = 140f, Far = 430f, Drop = 90f },
                        new ActFx(450f, ActFxKind.Light, 30, 18f, 40f, 820f, 0x78d6b4, 0xb8fff0) { At = P(400f, 430f), Box = P(200f, 200f), Direction = 180f, Spread = 360f, Near = 80f, Far = 360f },
                        new ActFx(470f, ActFxKind.Wisp, 18, 90f, 190f, 900f, 0x5a4860, 0x3f5a58) { At = P(400f, 430f), Box = P(320f, 300f), Direction = -90f, Spread = 300f, Near = 40f, Far = 170f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 100:56o 420:0"),
                        ("up", "0:0 100:20o 250:0 420:0"),
                        ("roll", "0:0 110:32o 280:-12 420:0"),
                        ("big", "0:1 70:0.9o 190:1.06 420:1"),
                        ("stalk", "0:0 90:-28o 230:18 420:0"),
                        ("roots", "0:0 90:15o 230:-10 420:0"),
                        ("shake", "0:9 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Light, 9, 16f, 30f, 520f, 0x78d6b4) { At = P(215f, 405f), Box = P(40f, 200f), Direction = 180f, Spread = 200f, Near = 30f, Far = 100f },
                    },
                },
                Charge = new FoeAct
                {
                    LengthMs = 1150f,
                    Tracks = new[]
                    {
                        ("big", "0:1 180:0.93 420:1.13 560:1.07 760:1.2 880:1.14 1150:1.18"),
                        ("shake", "0:0 240:3 760:9 1150:4"),
                        ("up", "0:0 180:-8 420:14 1150:10"),
                        ("glow", "0:0 420:0.3 560:0.06 760:0.42 900:0.1 1150:0.2"),
                        ("stalk", "0:0 420:-22 560:16 760:-24 1150:0"),
                        ("roots", "0:0 420:15 760:-15 1150:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(260f, ActFxKind.Light, 18, 18f, 34f, 700f, 0x78d6b4, 0xb8fff0) { At = P(215f, 405f), Box = P(60f, 260f), Direction = 180f, Spread = 170f, Near = 40f, Far = 130f },
                        new ActFx(640f, ActFxKind.Light, 16, 18f, 34f, 700f, 0x78d6b4, 0xb8fff0) { At = P(215f, 405f), Box = P(60f, 260f), Direction = 180f, Spread = 170f, Near = 40f, Far = 150f },
                    },
                },
                Fall = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 420:36o 1000:112"),
                        ("up", "0:0 120:20o 420:-50i 520:-28o 620:-50i 1000:-50"),
                        ("roll", "0:0 420:46 1000:128o"),
                        ("big", "0:1 120:1.05 420:0.93 1000:0.74"),
                        ("stalk", "0:0 420:-30 1000:-46"),
                        ("roots", "0:0 420:15 1000:18"),
                        ("dark", "0:1 250:1 800:0.36"),
                        ("fade", "0:1 700:1 1000:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(60f, ActFxKind.Light, 14, 18f, 32f, 800f, 0x78d6b4) { At = P(215f, 405f), Box = P(40f, 240f), Direction = 170f, Spread = 120f, Near = 40f, Far = 130f, Drop = 40f },
                        new ActFx(420f, ActFxKind.Wisp, 9, 40f, 90f, 520f, 0x5a4860) { At = P(410f, 1000f), Box = P(420f, 20f), Direction = -90f, Spread = 170f, Near = 20f, Far = 70f },
                    },
                },
            },
            // 柳の巫: it lifts its bough and sweeps its strands of leaves forward
            ["forest_piper"] = new FoeActs
            {
                Clear = 150f,
                Bends = new[]
                {
                    new ActBend("s1", P(255f, 190f), P(252f, 190f), P(250f, 420f), new SwayZone(90f, 140f, P(245f, 190f), P(245f, 500f), P(258f, 950f))),
                    new ActBend("s2", P(395f, 220f), P(395f, 220f), P(392f, 400f), new SwayZone(58f, 100f, P(395f, 230f), P(392f, 520f))),
                    new ActBend("s3", P(510f, 180f), P(510f, 200f), P(505f, 420f), new SwayZone(55f, 92f, P(510f, 220f), P(500f, 740f))),
                    new ActBend("bough", P(560f, 235f), P(600f, 240f), P(470f, 235f), new SwayZone(170f, 240f, P(60f, 150f), P(60f, 330f), P(470f, 235f), P(245f, 400f), P(258f, 950f))),
                    new ActBend("hood", P(560f, 190f), P(690f, 230f), P(500f, 130f), new SwayZone(150f, 230f, P(380f, 60f), P(480f, 150f), P(600f, 130f))),
                    new ActBend("trunk", P(735f, 900f), P(735f, 930f), P(710f, 560f)),
                },
                Pieces = new[]
                {
                    new ActPiece("piper_s1", false, new[] { "s1", "bough" }, "hood"),
                    new ActPiece("piper_s2", false, new[] { "s2", "bough" }, "hood"),
                },
                StrongShare = 1.4f,
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 280:20 370:0"),
                        ("go", "0:0 290:0 420:0.7i 450:0.8 760:0.8"),
                        ("trunk", "0:0 280:7 450:-8i 760:-5"),
                        ("hood", "0:0 280:8 450:-10 760:-5"),
                        ("bough", "0:0 280:20 450:-13i 560:-6 760:-8"),
                        ("s1", "0:0 280:-10 380:-22 480:30 620:10 760:14"),
                        ("s2", "0:0 280:-8 380:-18 490:26 640:8 760:12"),
                        ("s3", "0:0 280:-6 380:-14 500:22 660:6 760:9"),
                    },
                    Fx = new[]
                    {
                        new ActFx(400f, ActFxKind.Leaf, 24, 12f, 24f, 640f, 0x7ab050, 0xa8dc8c, 0x4a7850) { At = P(220f, 480f), Box = P(240f, 520f), Direction = 184f, Spread = 46f, Near = 130f, Far = 320f },
                        new ActFx(400f, ActFxKind.Gust, 3, 100f, 170f, 380f, 0xc8eeb8) { At = P(160f, 520f), Box = P(60f, 380f), Direction = 180f, Spread = 14f, Near = 110f, Far = 230f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:22o 420:0"),
                        ("trunk", "0:0 90:8o 250:-3 420:0"),
                        ("hood", "0:0 80:11o 240:-5 420:0"),
                        ("bough", "0:0 90:9o 420:0"),
                        ("s1", "0:0 110:-22 260:14 420:0"),
                        ("s2", "0:0 110:-19 270:12 420:0"),
                        ("s3", "0:0 110:-16 280:10 420:0"),
                        ("shake", "0:10 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Leaf, 12, 12f, 22f, 700f, 0x7ab050, 0xa8dc8c) { At = P(420f, 330f), Box = P(420f, 300f), Direction = 20f, Spread = 200f, Near = 30f, Far = 100f, Drop = 90f },
                    },
                },
                Fall = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("trunk", "0:0 160:8o 560:-13i 1000:-19"),
                        ("hood", "0:0 160:10o 560:-19 1000:-25"),
                        ("bough", "0:0 160:8 560:-17 1000:-24"),
                        ("s1", "0:0 160:-16 560:16 1000:24"),
                        ("s2", "0:0 160:-14 560:14 1000:22"),
                        ("s3", "0:0 160:-12 560:13 1000:20"),
                        ("up", "0:0 1000:-22"),
                        ("dark", "0:1 260:1 850:0.36"),
                        ("fade", "0:1 640:1 1000:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(240f, ActFxKind.Leaf, 44, 12f, 24f, 980f, 0x7ab050, 0xa8dc8c, 0x4a7850) { At = P(430f, 420f), Box = P(640f, 700f), Direction = 180f, Spread = 130f, Near = 20f, Far = 120f, Drop = 90f },
                    },
                },
            },
        };

        public static IReadOnlyCollection<string> Ids => ByArtId.Keys;

        /// <summary>The acts of `artId`, or null: it then moves as EnemyBody moves every enemy.</summary>
        public static FoeActs Of(string artId) => !string.IsNullOrEmpty(artId) && ByArtId.TryGetValue(artId, out FoeActs acts) ? acts : null;

        private static SwayPoint P(float x, float y) => new SwayPoint(x, y);
    }
}
