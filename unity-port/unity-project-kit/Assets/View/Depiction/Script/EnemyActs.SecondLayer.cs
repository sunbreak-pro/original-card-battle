// What the enemies of layer 2 do (EnemyActs.cs holds layer 1's). Values only: EnemyAct.cs holds what they mean and how they are played.
//
// Written by enemies/layer2-acts/src/gen_cs.py from acts.js, string for string, so the two can be compared.
using System;
using System.Collections.Generic;

namespace Depiction
{
    public static partial class EnemyActs
    {
        private static readonly Dictionary<string, FoeActs> SecondLayer = new Dictionary<string, FoeActs>(StringComparer.Ordinal)
        {
            // 錆剣の霊兵: it salutes over and over while it waits; it dies as the miasma inside leaves it, and sword, shield and helmet drop one after another
            ["rust_blade_wraith"] = new FoeActs
            {
                Apart = true,
                Bends = new[]
                {
                    new ActBend("sword", P(382f, 654f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("fore", P(432f, 491f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("shield", P(612f, 536f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("helm", P(552f, 251f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("sink", P(562f, 1156f), P(562f, 1151f), P(562f, 276f)),
                    new ActBend("waist", P(562f, 1006f), P(562f, 1066f), P(562f, 806f)) { Carries = new[] { "w_fore", "w_sword", "w_shield", "w_helm" } },
                },
                Pieces = new[]
                {
                    new ActPiece("w_fore", true, new[] { "fore" }),
                    new ActPiece("w_sword", true, new[] { "sword", "fore" }, "sink") { Stays = true },
                    new ActPiece("w_shield", true, new[] { "shield" }, "sink") { Stays = true },
                    new ActPiece("w_helm", true, new[] { "helm" }, "sink") { Stays = true },
                },
                Idle = new FoeAct
                {
                    PeriodMs = 6400f,
                    Tracks = new[]
                    {
                        ("fore", "0:0 1500:0 2150:58 3700:58 4400:0 6400:0"),
                        ("sword", "0:0 1500:0 2150:82 3700:82 4400:0 6400:0"),
                        ("helm", "0:0 1900:0 2400:-9 3500:-9 4100:0 6400:0"),
                        ("waist", "0:0 1900:0 2400:-3 3500:-3 4200:0 6400:0"),
                    },
                },
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 260:30 340:16"),
                        ("go", "0:0 270:0 410:0.9i 450:1 760:1"),
                        ("fore", "0:0 250:112 330:120 450:22i 520:10 760:14"),
                        ("sword", "0:0 250:62 330:74 450:8i 520:-16 760:-10"),
                        ("waist", "0:0 250:9 330:11 450:-13i 540:-16 760:-13"),
                        ("helm", "0:0 250:5 450:-5 760:-4"),
                        ("shield", "0:0 250:-10 450:12 760:6"),
                    },
                    Fx = new[]
                    {
                        new ActFx(405f, ActFxKind.Claw, 2, 150f, 190f, 240f, 0xe4dccb, 0xb9744e) { At = P(20f, 150f), OnHero = true, Box = P(40f, 60f), Direction = 250f, Spread = 8f, Near = 10f, Far = 40f },
                        new ActFx(445f, ActFxKind.Shard, 8, 6f, 14f, 480f, 0x8a4f35, 0x5f3a2c) { At = P(10f, 140f), OnHero = true, Direction = 200f, Spread = 120f, Near = 30f, Far = 110f, Drop = 80f },
                    },
                },
                Cast = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("fore", "0:0 240:60o 760:58"),
                        ("sword", "0:0 240:84o 760:82"),
                        ("shield", "0:0 240:-6 760:-4"),
                        ("helm", "0:0 240:-7o 760:-6"),
                        ("waist", "0:0 240:-2 760:-2"),
                        ("glow", "0:0 240:0 330:0.16 760:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(230f, ActFxKind.Flash, 1, 20f, 110f, 320f, 0xbfe9e2) { At = P(242f, 366f), Alpha = 0.6f, Near = 0f, Far = 0f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:38o 420:0"),
                        ("waist", "0:0 90:11o 250:-3 420:0"),
                        ("helm", "0:0 80:15o 230:-7 420:0"),
                        ("shield", "0:0 90:14o 260:-5 420:0"),
                        ("fore", "0:0 90:20o 420:0"),
                        ("sword", "0:0 90:12o 420:0"),
                        ("shake", "0:11 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Wisp, 7, 40f, 90f, 560f, 0x6b4a9c, 0x3c2a60) { At = P(562f, 506f), Box = P(260f, 420f), Spread = 120f, Near = 20f, Far = 80f },
                    },
                },
                Fall = new FoeAct
                {
                    LengthMs = 1900f,
                    Tracks = new[]
                    {
                        ("wind", "0:0 150:34o 1900:34"),
                        ("waist", "0:0 150:9o 420:-4 800:-4"),
                        ("sinkY", "0:0 330:0 820:-640i 1900:-660"),
                        ("bare", "0:1 420:1 860:0"),
                        ("fore", "0:0 150:16o 330:0 1900:0"),
                        ("sword", "0:0 150:12o 300:0 560:52i 630:45o 700:52i 1900:52"),
                        ("swordX", "0:0 300:0 560:-40 1900:-50"),
                        ("swordY", "0:0 270:0 560:-478i 630:-440o 700:-478i 1900:-478"),
                        ("shield", "0:0 150:12o 330:4 640:16i 920:78i 1000:73o 1080:78i 1900:78"),
                        ("shieldX", "0:0 330:0 640:110 920:190 1900:196"),
                        ("shieldY", "0:0 340:0 640:-395i 720:-370o 790:-395i 920:-424 1900:-424"),
                        ("helm", "0:0 150:16o 430:-6 880:-52i 980:-38 1100:-62 1900:-62"),
                        ("helmX", "0:0 430:0 880:-60 1100:-120 1900:-126"),
                        ("helmY", "0:0 430:0 880:-866i 980:-770o 1100:-866i 1900:-866"),
                        ("dark", "0:1 900:1 1700:0.6"),
                        ("fade", "0:1 1450:1 1900:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(260f, ActFxKind.Wisp, 22, 70f, 170f, 1000f, 0x6b4a9c, 0x3c2a60, 0x8a68c0) { At = P(562f, 706f), Box = P(330f, 760f), Direction = -90f, Spread = 50f, Near = 60f, Far = 190f },
                        new ActFx(560f, ActFxKind.Wisp, 6, 30f, 80f, 520f, 0x8a8274, 0x6f685c) { At = P(212f, 1136f), Box = P(420f, 20f), Direction = -90f, Spread = 150f, Near = 10f, Far = 50f },
                        new ActFx(860f, ActFxKind.Wisp, 7, 30f, 90f, 560f, 0x8a8274, 0x6f685c) { At = P(512f, 1136f), Box = P(260f, 20f), Direction = -90f, Spread = 150f, Near = 10f, Far = 60f },
                    },
                },
                Moves = new[]
                {
                    new ActMove("rust_cut", ActKind.Attack),
                    new ActMove("late_sweep", ActKind.Attack, new FoeAct
                    {
                        Tracks = new[]
                        {
                            ("wind", "0:0 250:26 340:20"),
                            ("go", "0:0 270:0 410:0.7i 450:0.8 760:0.8"),
                            ("fore", "0:0 250:-38 330:-44 450:52i 540:74 760:66"),
                            ("sword", "0:0 250:-20 330:-26 450:26i 540:44 760:34"),
                            ("waist", "0:0 250:7 330:8 450:-9i 760:-6"),
                            ("shield", "0:0 250:8 450:-14 760:-6"),
                            ("helm", "0:0 250:4 450:-4 760:0"),
                        },
                        Fx = new[]
                        {
                            new ActFx(400f, ActFxKind.Claw, 2, 170f, 220f, 260f, 0xe4dccb, 0x9e8fc4) { At = P(10f, 130f), OnHero = true, Box = P(40f, 50f), Direction = 190f, Spread = 8f, Near = 20f, Far = 60f },
                        },
                    }),
                    new ActMove("sword_salute", ActKind.Cast),
                },
            },
            // 石の手: a hand that drums its fingers, slams, flicks and crawls; it breaks at its cracks into a heap of stone
            ["stone_palm"] = new FoeActs
            {
                Clear = 150f,
                Apart = true,
                Bends = new[]
                {
                    new ActBend("tips", P(151f, 830f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("fingers", P(201f, 645f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("thumb", P(536f, 545f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("far", P(421f, 665f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("wrist", P(361f, 235f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("hand", P(331f, 705f), P(-9999f, 0f), P(-9998f, 0f)),
                },
                Pieces = new[]
                {
                    new ActPiece("p_far", false, new[] { "far" }),
                    new ActPiece("p_wrist", false, new[] { "wrist" }),
                    new ActPiece("p_tips", true, new[] { "tips", "fingers" }),
                    new ActPiece("p_fingers", true, new[] { "fingers" }),
                    new ActPiece("p_thumb", true, new[] { "thumb" }),
                },
                Idle = new FoeAct
                {
                    PeriodMs = 5200f,
                    Tracks = new[]
                    {
                        ("tips", "0:0 700:0 860:9 1000:0i 1180:9 1320:0i 3300:0 3800:-5 4600:0 5200:0"),
                        ("fingers", "0:0 700:0 860:3 1000:0i 1180:3 1320:0i 5200:0"),
                        ("thumb", "0:0 500:0 660:-9 800:0i 1500:0 3300:0 3800:5 4600:0 5200:0"),
                        ("far", "0:0 820:0 980:8 1120:0i 5200:0"),
                        ("wrist", "0:0 2200:3 3600:-3 5200:0"),
                        ("hand", "0:0 2200:1.4 3600:-1.4 5200:0"),
                        ("handY", "0:0 1700:10 3400:-4 5200:0"),
                    },
                },
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 280:34 350:14"),
                        ("go", "0:0 280:0 410:0.85i 450:1 760:1"),
                        ("up", "0:0 280:120o 350:128 450:0i"),
                        ("hand", "0:0 280:20 350:22 450:-9i 540:-5 760:-5"),
                        ("fingers", "0:0 280:38 350:44 450:20i 760:16"),
                        ("tips", "0:0 280:16 350:20 450:4i 760:4"),
                        ("thumb", "0:0 280:-24 350:-28 450:-10i 760:-8"),
                        ("far", "0:0 280:-14 450:0 760:0"),
                        ("wrist", "0:0 280:-8 450:7i 560:-2 760:0"),
                        ("shake", "0:0 445:0 455:12 640:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(450f, ActFxKind.Ring, 1, 200f, 900f, 420f, 0xb9b2a4) { At = P(171f, 1095f), Near = 0f, Far = 0f, Flat = 0.2f },
                        new ActFx(450f, ActFxKind.Wisp, 16, 50f, 130f, 620f, 0x8f887a, 0x6f695e) { At = P(171f, 1090f), Box = P(760f, 20f), Direction = -90f, Spread = 170f, Near = 20f, Far = 110f },
                        new ActFx(450f, ActFxKind.Shard, 16, 10f, 26f, 620f, 0x6d6f70, 0x4a4d50) { At = P(151f, 1065f), Box = P(600f, 20f), Direction = -90f, Spread = 130f, Near = 50f, Far = 170f, Drop = 120f },
                    },
                },
                Cast = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("up", "0:0 300:96o 760:90"),
                        ("hand", "0:0 300:17o 760:15"),
                        ("fingers", "0:0 300:34o 760:30"),
                        ("tips", "0:0 300:16o 760:12"),
                        ("thumb", "0:0 300:-22o 760:-20"),
                        ("wrist", "0:0 300:-7o 760:-6"),
                    },
                    Fx = new[]
                    {
                        new ActFx(60f, ActFxKind.Shard, 9, 8f, 16f, 480f, 0x6d6f70, 0x4a4d50) { At = P(191f, 1055f), Box = P(460f, 40f), Direction = 90f, Spread = 50f, Near = 10f, Far = 50f, Drop = 90f },
                        new ActFx(220f, ActFxKind.Light, 8, 14f, 26f, 560f, 0x8a5ce0) { At = P(381f, 240f), Box = P(300f, 30f), Direction = -90f, Spread = 90f, Near = 20f, Far = 70f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:22o 420:0"),
                        ("hand", "0:0 90:8o 240:-3 420:0"),
                        ("fingers", "0:0 90:16o 420:0"),
                        ("tips", "0:0 90:-14o 420:0"),
                        ("thumb", "0:0 90:-15o 420:0"),
                        ("wrist", "0:0 80:11o 240:-5 420:0"),
                        ("shake", "0:12 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Shard, 10, 8f, 20f, 560f, 0x6d6f70, 0x4a4d50) { At = P(251f, 465f), Box = P(260f, 260f), Direction = -30f, Spread = 180f, Near = 40f, Far = 130f, Drop = 110f },
                    },
                },
                Fall = new FoeAct
                {
                    LengthMs = 1900f,
                    Tracks = new[]
                    {
                        ("shake", "0:0 60:8 330:12 420:0 690:0 700:7 860:0"),
                        ("up", "0:0 200:18o 330:22 430:0i"),
                        ("hand", "0:0 330:3 700:-13i 1900:-13"),
                        ("handY", "0:0 330:0 690:-345i 745:-325o 800:-345i 1900:-345"),
                        ("tips", "0:0 330:0 480:-46i 700:-22 1900:-22"),
                        ("tipsX", "0:0 430:0 700:-60 1900:-66"),
                        ("tipsY", "0:0 480:0 700:-30 1900:-30"),
                        ("fingers", "0:0 330:0 690:94i 1900:96"),
                        ("fingersY", "0:0 690:-30 1900:-30"),
                        ("thumb", "0:0 330:0 690:-64i 1900:-66"),
                        ("thumbX", "0:0 330:0 690:60 1900:66"),
                        ("thumbY", "0:0 330:0 690:-120i 1900:-120"),
                        ("far", "0:0 330:0 640:70i 1900:70"),
                        ("farY", "0:0 640:80 1900:80"),
                        ("wrist", "0:0 200:-4 420:8 860:74i 930:66 1010:76 1900:76"),
                        ("wristX", "0:0 420:0 860:215 1900:232"),
                        ("wristY", "0:0 420:0 860:-345i 930:-310o 1010:-345i 1900:-345"),
                        ("dark", "0:1 1000:1 1800:0.6"),
                        ("fade", "0:1 1450:1 1900:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(60f, ActFxKind.Light, 22, 16f, 34f, 700f, 0x8a5ce0, 0xb08cf0) { At = P(351f, 245f), Box = P(340f, 40f), Direction = -90f, Spread = 120f, Near = 20f, Far = 110f },
                        new ActFx(200f, ActFxKind.Flash, 1, 60f, 420f, 420f, 0x8a5ce0) { At = P(381f, 245f), Alpha = 0.7f, Near = 0f, Far = 0f },
                        new ActFx(430f, ActFxKind.Shard, 14, 10f, 28f, 700f, 0x6d6f70, 0x4a4d50) { At = P(191f, 805f), Box = P(420f, 380f), Direction = -90f, Spread = 200f, Near = 30f, Far = 140f, Drop = 190f },
                        new ActFx(690f, ActFxKind.Wisp, 20, 60f, 170f, 820f, 0x8f887a, 0x6f695e) { At = P(291f, 1095f), Box = P(900f, 20f), Direction = -90f, Spread = 170f, Near = 20f, Far = 130f },
                        new ActFx(860f, ActFxKind.Wisp, 8, 40f, 110f, 620f, 0x8f887a) { At = P(591f, 1095f), Box = P(240f, 10f), Direction = -90f, Spread = 160f, Near = 10f, Far = 70f },
                        new ActFx(800f, ActFxKind.Wisp, 12, 50f, 130f, 1000f, 0x6b4a9c, 0x3c2a60) { At = P(331f, 985f), Box = P(520f, 120f), Direction = -90f, Spread = 40f, Near = 60f, Far = 200f },
                    },
                },
                Moves = new[]
                {
                    new ActMove("palm_raise", ActKind.Cast),
                    new ActMove("palm_slam", ActKind.Attack),
                    new ActMove("palm_flick", ActKind.Attack, new FoeAct
                    {
                        Tracks = new[]
                        {
                            ("wind", "0:0 260:18 340:12"),
                            ("go", "0:0 280:0 420:0.9i 450:0.95 760:0.95"),
                            ("hand", "0:0 260:10 450:4 760:2"),
                            ("handY", "0:0 260:40 760:30"),
                            ("fingers", "0:0 260:-16 360:-22 450:66i 520:72 760:50"),
                            ("tips", "0:0 260:-58 360:-70 450:10i 520:20 760:4"),
                            ("thumb", "0:0 260:12 450:-10 760:-4"),
                            ("wrist", "0:0 260:5 450:-6 760:0"),
                        },
                        Fx = new[]
                        {
                            new ActFx(430f, ActFxKind.Streak, 3, 90f, 140f, 220f, 0xd8d2c4) { At = P(40f, 140f), OnHero = true, Box = P(30f, 50f), Direction = 180f, Spread = 8f, Near = 30f, Far = 90f },
                            new ActFx(450f, ActFxKind.Shard, 9, 8f, 18f, 520f, 0x6d6f70, 0x4a4d50) { At = P(20f, 140f), OnHero = true, Direction = 185f, Spread = 90f, Near = 40f, Far = 130f, Drop = 90f },
                        },
                    }),
                    new ActMove("palm_crawl", ActKind.Attack, new FoeAct
                    {
                        Tracks = new[]
                        {
                            ("go", "0:0 140:0.08 200:0.3 300:0.36 370:0.66 450:1i 760:1"),
                            ("up", "0:0 100:16 190:0i 280:18 370:0i 450:0"),
                            ("hand", "0:0 100:8 190:-7 280:8 370:-9 450:-12 760:-4"),
                            ("fingers", "0:0 100:40 190:-14 280:42 370:-16 450:24 760:8"),
                            ("tips", "0:0 100:-10 190:14 280:-10 370:14 450:0 760:0"),
                            ("thumb", "0:0 100:-22 190:16 280:-22 370:16 760:0"),
                            ("far", "0:0 100:14 190:-16 280:14 370:-16 760:0"),
                            ("wrist", "0:0 100:-5 190:5 280:-5 370:6 760:0"),
                        },
                        Fx = new[]
                        {
                            new ActFx(190f, ActFxKind.Wisp, 6, 30f, 80f, 420f, 0x8f887a) { At = P(151f, 1090f), Box = P(300f, 10f), Direction = -40f, Spread = 90f, Near = 20f, Far = 80f },
                            new ActFx(370f, ActFxKind.Wisp, 6, 30f, 80f, 420f, 0x8f887a) { At = P(151f, 1090f), Box = P(300f, 10f), Direction = -40f, Spread = 90f, Near = 20f, Far = 80f },
                            new ActFx(450f, ActFxKind.Shard, 8, 8f, 18f, 480f, 0x6d6f70) { At = P(21f, 705f), Direction = 190f, Spread = 110f, Near = 30f, Far = 110f, Drop = 90f },
                        },
                    }),
                },
            },
            // 香炉の煙: smoke that hangs from its censer; it thins out, and the censer falls, rocks and stands
            ["censer_smoke"] = new FoeActs
            {
                Clear = 130f,
                Apart = true,
                Bends = new[]
                {
                    new ActBend("palm", P(436f, 581f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("left", P(431f, 776f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("right", P(613f, 776f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("pot", P(521f, 536f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("rock", P(521f, 993f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("hood", P(531f, 596f), P(531f, 596f), P(511f, 416f), new SwayZone(95f, 190f, P(531f, 586f), P(521f, 456f), P(511f, 366f))) { Carries = new[] { "c_hand" } },
                    new ActBend("cloud", P(541f, 456f), P(601f, 456f), P(201f, 156f)),
                },
                Pieces = new[]
                {
                    new ActPiece("c_left", false, new[] { "left", "pot", "rock" }) { Stays = true },
                    new ActPiece("c_right", false, new[] { "right", "pot", "rock" }) { Stays = true },
                    new ActPiece("c_pot", false, new[] { "pot", "rock" }) { Stays = true },
                    new ActPiece("c_hand", true, new[] { "palm" }),
                },
                Idle = new FoeAct
                {
                    PeriodMs = 6000f,
                    Tracks = new[]
                    {
                        ("pot", "0:0 750:7 1500:0 2250:-7 3000:0 3750:6 4500:0 5250:-6 6000:0"),
                        ("hood", "0:0 2200:0 2900:-10 3900:-10 4700:0 6000:0"),
                        ("palm", "0:0 1500:10 3000:-6 4500:10 6000:0"),
                        ("cloud", "0:0 1500:2.5 4500:-2.5 6000:0"),
                        ("up", "0:0 1500:6 3000:0 4500:6 6000:0"),
                    },
                },
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 280:30 350:18"),
                        ("go", "0:0 290:0 450:0.5o 760:0.44"),
                        ("cloud", "0:0 280:9 450:-10i 560:-8 760:-6"),
                        ("cloudX", "0:0 280:40 450:-80i 760:-45"),
                        ("hood", "0:0 280:13 350:14 450:-16i 760:-11"),
                        ("palm", "0:0 280:34 450:-22i 760:-8"),
                        ("palmX", "0:0 280:20 450:-70i 760:-40"),
                        ("pot", "0:0 280:-16 450:24 600:10 760:-6"),
                    },
                    Fx = new[]
                    {
                        new ActFx(380f, ActFxKind.Wisp, 22, 70f, 190f, 760f, 0x5b4690, 0x3a3060, 0x7a62b4) { At = P(321f, 456f), To = P(150f, 200f), Land = 140f, Lift = 10f, Box = P(180f, 200f), Near = 20f, Far = 70f },
                        new ActFx(380f, ActFxKind.Gust, 4, 120f, 190f, 400f, 0x8f80bc) { At = P(201f, 456f), Box = P(80f, 200f), Direction = 180f, Spread = 14f, Near = 120f, Far = 260f },
                    },
                },
                Cast = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("cloud", "0:0 300:8o 760:5"),
                        ("cloudX", "0:0 300:70o 760:50"),
                        ("hood", "0:0 300:7o 760:5"),
                        ("palm", "0:0 300:40o 760:34"),
                        ("pot", "0:0 300:-8 520:6 760:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(80f, ActFxKind.Wisp, 20, 80f, 190f, 800f, 0x5b4690, 0x3a3060, 0x7a62b4) { At = P(491f, 536f), Box = P(460f, 620f), Direction = -90f, Spread = 120f, Near = 10f, Far = 60f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:36o 420:0"),
                        ("cloud", "0:0 90:12o 250:-5 420:0"),
                        ("cloudX", "0:0 90:50o 420:0"),
                        ("hood", "0:0 80:20o 230:-7 420:0"),
                        ("palm", "0:0 90:26o 420:0"),
                        ("pot", "0:0 100:-26o 250:14 420:0"),
                        ("shake", "0:9 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Wisp, 12, 50f, 130f, 640f, 0x5b4690, 0x3a3060) { At = P(401f, 316f), Box = P(420f, 320f), Spread = 160f, Near = 30f, Far = 120f },
                    },
                },
                Fall = new FoeAct
                {
                    LengthMs = 1900f,
                    Tracks = new[]
                    {
                        ("wind", "0:0 140:34o 1900:34"),
                        ("hood", "0:0 140:18o 420:-16 800:-26"),
                        ("palm", "0:0 140:40o 420:60 800:60"),
                        ("cloud", "0:0 140:10o 800:16"),
                        ("cloudX", "0:0 800:90"),
                        ("bare", "0:1 260:1 820:0"),
                        ("pot", "0:0 140:-22o 360:12 560:0i 1900:0"),
                        ("potY", "0:0 360:0 560:-72i 650:-34o 740:-72i 1900:-72"),
                        ("rock", "0:0 560:0 650:-13 760:9 870:-6 980:4 1090:-2 1200:0 1900:0"),
                        ("left", "0:0 420:0 640:-120i 740:-168 820:-150 920:-162 1900:-162"),
                        ("right", "0:0 440:0 670:120i 770:168 850:152 950:162 1900:162"),
                        ("dark", "0:1 1000:1 1750:0.6"),
                        ("fade", "0:1 1450:1 1900:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(180f, ActFxKind.Wisp, 34, 80f, 210f, 1100f, 0x5b4690, 0x3a3060, 0x7a62b4) { At = P(361f, 316f), Box = P(620f, 560f), Direction = -80f, Spread = 110f, Near = 40f, Far = 210f },
                        new ActFx(560f, ActFxKind.Wisp, 7, 30f, 80f, 520f, 0x8f887a) { At = P(521f, 1061f), Box = P(220f, 10f), Direction = -90f, Spread = 160f, Near = 10f, Far = 60f },
                        new ActFx(980f, ActFxKind.Wisp, 7, 18f, 90f, 1000f, 0x7a62b4, 0x5b4690) { At = P(521f, 796f), Box = P(40f, 20f), Direction = -90f, Spread = 30f, Near = 40f, Far = 190f },
                    },
                },
                Moves = new[]
                {
                    new ActMove("heavy_smoke", ActKind.Attack, new FoeAct
                    {
                        Tracks = new[]
                        {
                            ("pot", "0:0 220:-30 450:34i 620:-14 760:6"),
                            ("cloud", "0:0 220:5 450:-8 760:-4"),
                            ("hood", "0:0 220:6 450:-10 760:-6"),
                            ("up", "0:0 220:10 450:-8 760:0"),
                        },
                        Fx = new[]
                        {
                            new ActFx(300f, ActFxKind.Wisp, 30, 70f, 180f, 900f, 0x5b4690, 0x3a3060, 0x7a62b4) { At = P(501f, 956f), To = P(190f, 60f), Land = 40f, Lift = -6f, Box = P(160f, 40f), Near = 10f, Far = 50f },
                        },
                    }),
                    new ActMove("choking_smoke", ActKind.Attack),
                    new ActMove("smoke_veil", ActKind.Cast),
                },
            },
            // 子どもの影: it runs up and tugs at the hero; its dead lamp lights up, the child rises as light, and the lamp alone drops
            ["shade_child"] = new FoeActs
            {
                Apart = true,
                Bends = new[]
                {
                    new ActBend("lamp", P(72f, 398f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("arm", P(314f, 351f), P(339f, 351f), P(269f, 356f)),
                    new ActBend("hood", P(419f, 301f), P(449f, 321f), P(379f, 231f), new SwayZone(170f, 260f, P(429f, 301f), P(369f, 201f), P(349f, 91f))),
                    new ActBend("sink", P(429f, 1101f), P(429f, 1091f), P(429f, 401f)),
                    new ActBend("waist", P(449f, 901f), P(449f, 981f), P(429f, 521f)) { Carries = new[] { "s_arm", "s_lamp" } },
                },
                Pieces = new[]
                {
                    new ActPiece("s_lamp", true, new[] { "lamp", "arm" }) { Stays = true },
                    new ActPiece("s_arm", true, new[] { "arm" }),
                },
                Idle = new FoeAct
                {
                    PeriodMs = 5600f,
                    Tracks = new[]
                    {
                        ("lamp", "0:0 700:9 1400:-8 2100:6 2800:0 3500:9 4200:-9 4900:5 5600:0"),
                        ("hood", "0:0 1500:0 2000:13 3300:13 3700:0 5600:0"),
                        ("arm", "0:0 1700:0 2200:9 3200:9 3900:0 5600:0"),
                        ("waist", "0:0 1900:2 3800:-2 5600:0"),
                    },
                },
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 220:22 300:6"),
                        ("go", "0:0 230:0 380:0.96i 450:1 560:0.84 660:0.9 760:0.84"),
                        ("up", "0:0 260:0 320:12o 380:0i"),
                        ("sinkY", "0:0 220:-90 380:-20 450:0 560:-60 760:-50"),
                        ("waist", "0:0 220:10 380:-13 450:-10 560:7o 660:2 760:5"),
                        ("hood", "0:0 220:-8 450:10 560:-6 760:4"),
                        ("arm", "0:0 220:-16 400:30 450:24 560:4o 660:14 760:8"),
                        ("lamp", "0:0 220:20 380:-34 560:38 760:-10"),
                    },
                    Fx = new[]
                    {
                        new ActFx(440f, ActFxKind.Streak, 3, 60f, 90f, 240f, 0xcfd6e6) { At = P(20f, 130f), OnHero = true, Box = P(30f, 60f), Spread = 10f, Near = 20f, Far = 60f },
                        new ActFx(300f, ActFxKind.Wisp, 8, 40f, 90f, 560f, 0x6b4a9c, 0x3c2a60) { At = P(529f, 1031f), Box = P(200f, 60f), Spread = 40f, Near = 20f, Far = 90f },
                    },
                },
                Cast = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("sinkY", "0:0 260:-250o 760:-240"),
                        ("waist", "0:0 260:-9o 760:-8"),
                        ("hood", "0:0 260:-15o 760:-14"),
                        ("arm", "0:0 260:-14o 760:-12"),
                        ("lamp", "0:0 260:16 480:-10 760:0"),
                        ("dark", "0:1 260:0.66 760:0.7"),
                    },
                    Fx = new[]
                    {
                        new ActFx(80f, ActFxKind.Wisp, 14, 60f, 150f, 800f, 0x6b4a9c, 0x3c2a60) { At = P(469f, 961f), Box = P(420f, 180f), Direction = -90f, Spread = 90f, Near = 10f, Far = 60f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:44o 420:0"),
                        ("up", "0:0 90:10o 200:0i 420:0"),
                        ("waist", "0:0 90:12o 250:-4 420:0"),
                        ("hood", "0:0 80:15o 240:-7 420:0"),
                        ("arm", "0:0 90:26o 420:0"),
                        ("lamp", "0:0 90:-40o 250:26 420:0"),
                        ("shake", "0:10 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Wisp, 7, 40f, 90f, 560f, 0x6b4a9c, 0x3c2a60) { At = P(429f, 601f), Box = P(240f, 420f), Spread = 120f, Near = 20f, Far = 90f },
                    },
                },
                Fall = new FoeAct
                {
                    LengthMs = 2100f,
                    Tracks = new[]
                    {
                        ("wind", "0:0 130:24o 2100:24"),
                        ("waist", "0:0 130:8o 420:0 1100:3"),
                        ("hood", "0:0 130:10o 420:-6 760:17 1300:19"),
                        ("arm", "0:0 130:14o 520:12 760:20 1250:20"),
                        ("lamp", "0:0 130:-24o 420:12 700:0 1160:0 1450:-10i 1540:-76 1620:-84 2100:-84"),
                        ("lampX", "0:0 1160:0 1450:0 1620:-40 2100:-40"),
                        ("lampY", "0:0 1160:0 1450:-500i 1540:-620 1620:-660 2100:-660"),
                        ("bare", "0:1 720:1 1250:0"),
                        ("dark", "0:1 1500:1 2000:0.5"),
                        ("fade", "0:1 1750:1 2100:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(480f, ActFxKind.Flash, 1, 60f, 380f, 1100f, 0xffc46a) { At = P(71f, 591f), Ride = "s_lamp", Alpha = 0.6f, Near = 0f, Far = 0f },
                        new ActFx(480f, ActFxKind.Light, 4, 60f, 90f, 1000f, 0xffd890) { At = P(71f, 601f), Ride = "s_lamp", Box = P(20f, 20f), Direction = -90f, Spread = 20f, Near = 0f, Far = 8f },
                        new ActFx(680f, ActFxKind.Light, 70, 10f, 26f, 1200f, 0xffd890, 0xfff2cc, 0x9fe0d8) { At = P(429f, 581f), Box = P(360f, 1000f), Direction = -90f, Spread = 40f, Near = 60f, Far = 260f },
                        new ActFx(1450f, ActFxKind.Wisp, 5, 24f, 60f, 500f, 0x8f887a) { At = P(59f, 1086f), Box = P(100f, 10f), Direction = -90f, Spread = 120f, Near = 10f, Far = 50f },
                    },
                },
                Moves = new[]
                {
                    new ActMove("shade_tug", ActKind.Attack),
                    new ActMove("shade_hide", ActKind.Cast),
                },
            },
        };
    }
}
