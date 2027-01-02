// What each enemy with a standing picture does while it waits, strikes, is struck and falls (Koudai-san, 2026-12-31: every
// enemy its own motion). Values only: EnemyAct.cs holds what they mean and how they are played.
//
// Written over from the approved page's values (enemy-acts/src/acts.js), string for string, so the two can be compared.
// Points are in px of the standing picture, whose enemies face left: a plus angle leans away from the hero.
using System;
using System.Collections.Generic;

namespace Depiction
{
    public static partial class EnemyActs
    {
        private static readonly Dictionary<string, FoeActs> ByArtId = new Dictionary<string, FoeActs>(StringComparer.Ordinal)
        {
            // 錆槍の竜兵: it hardly moves while it waits. It lifts its spear over its head in both hands and brings it down in a long step; it dies on one knee, its head bowed, still holding on to the spear. Its arms are painted anew as parts that bend at the shoulder, elbow and wrist; their angles are worked out from where the hands hold the spear
            ["polearm_warped"] = new FoeActs
            {
                Clear = 175f,
                Bends = new[]
                {
                    new ActBend("head", P(335f, 640f), P(340f, 715f), P(325f, 612f), new SwayZone(100f, 160f, P(235f, 565f), P(300f, 530f), P(375f, 455f), P(390f, 560f))),
                    new ActBend("fist", P(121.5f, 825f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("fore", P(222f, 848f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("upper", P(250f, 712f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("rfist", P(475f, 1006f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("rfore", P(490f, 862f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("rupper", P(452f, 738f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("shin", P(255f, 1240f), P(255f, 1215f), P(250f, 1275f), new SwayZone(50f, 80f, P(255f, 1240f), P(270f, 1420f), P(160f, 1470f))),
                    new ActBend("leg", P(290f, 1110f), P(290f, 1090f), P(285f, 1140f), new SwayZone(50f, 80f, P(290f, 1110f), P(255f, 1240f), P(270f, 1420f), P(160f, 1470f))),
                    new ActBend("nearshin", P(425f, 1235f), P(425f, 1200f), P(430f, 1270f), new SwayZone(45f, 75f, P(425f, 1235f), P(450f, 1400f), P(460f, 1500f))),
                    new ActBend("tail", P(470f, 1200f), P(465f, 1190f), P(540f, 1300f), new SwayZone(45f, 90f, P(480f, 1229f), P(520f, 1309f), P(575f, 1354f), P(618f, 1314f), P(618f, 1259f), P(578f, 1231f))),
                    new ActBend("knee", P(425f, 1235f), P(-9999f, 0f), P(-9998f, 0f)),
                    new ActBend("waist", P(340f, 1110f), P(340f, 1180f), P(340f, 1060f)) { Carries = new[] { "soldier_rupper", "soldier_upper", "soldier_fore", "soldier_fist", "soldier_rfist", "soldier_rfore" } },
                },
                Pieces = new[]
                {
                    new ActPiece("soldier_rupper", false, new[] { "rupper" }),
                    new ActPiece("soldier_upper", false, new[] { "upper" }),
                    new ActPiece("soldier_fore", false, new[] { "fore", "upper" }),
                    new ActPiece("soldier_leg", false, new[] { "leg", "shin" }),
                    new ActPiece("soldier_near", true, new[] { "nearshin" }) { Turned = false },
                    new ActPiece("soldier_kneel", true, new[] { "nearshin" }) { Turned = true },
                    new ActPiece("soldier_knee", true, new[] { "knee" }) { Turned = true },
                    new ActPiece("soldier_tail", false, new[] { "tail" }),
                    new ActPiece("soldier_fist", true, new[] { "fist", "fore", "upper" }),
                    new ActPiece("soldier_rfist", true, new[] { "rfist", "rfore", "rupper" }),
                    new ActPiece("soldier_rfore", true, new[] { "rfore", "rupper" }),
                },
                Layer = new ActLayer("spear", P(95f, 812f)) { Foot = P(95f, 1478f), On = "soldier_fist" },
                Idle = new FoeAct
                {
                    PeriodMs = 6400f,
                    Tracks = new[]
                    {
                        ("spear", "0:0 700:0l 1000:0l 1300:0l 1390:0l 1480:0l 6400:0l"),
                        ("upper", "0:0 700:0l 1000:1.9l 1300:5.1l 1390:3.3l 1480:0l 6400:0l"),
                        ("fore", "0:0 700:0l 1000:8l 1300:14.9l 1390:11.6l 1480:0l 6400:0l"),
                        ("fist", "0:0 700:0l 1000:-9.9l 1300:-20l 1390:-15l 1480:0l 6400:0l"),
                        ("head", "0:0 1300:4 1480:-6i 1900:0 6400:0"),
                        ("rot", "0:0 1300:1.5 1480:-1i 1900:0 6400:0"),
                    },
                },
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 230:34 330:38"),
                        ("go", "0:0 300:0 420:0.92i 450:1 760:1"),
                        ("rot", "0:0 230:10 330:14 450:-17i 530:-14 760:-13"),
                        ("up", "0:0 230:0 270:-4 370:26o 450:-10i 760:-8"),
                        ("spear", "0:0 40:0.3l 80:1.1l 120:2.1l 160:3.1l 200:3.8l 240:4.1l 280:6.5l 320:8.9l 340:7.9l 355:2.3l 370:-8l 385:-23.2l 400:-40.4l 415:-53.5l 432:-68.3l 450:-84l 475:-89.9l 500:-93.2l 560:-93.9l 640:-93l 760:-92l"),
                        ("upper", "0:0 40:0.2l 80:15.1l 120:64.8l 160:103.2l 200:124.5l 240:130.5l 280:132.6l 320:134.6l 340:133.1l 355:125l 370:110.3l 385:88.4l 400:62.6l 415:40.3l 432:25.9l 450:31l 475:31.5l 500:36.1l 560:35.4l 640:31.7l 760:27.9l"),
                        ("fore", "0:0 40:14.2l 80:41l 120:49.3l 160:23.7l 200:-6.7l 240:-17.1l 280:-19.6l 320:-22.2l 340:-20.2l 355:-10l 370:4.3l 385:15.6l 400:18.3l 415:15.7l 432:-4.5l 450:-53l 475:-66.6l 500:-83.9l 560:-84l 640:-74.9l 760:-65.6l"),
                        ("fist", "0:0 40:-14.2l 80:-55.2l 120:-112.4l 160:-124.4l 200:-114.7l 240:-110.1l 280:-107.8l 320:-105.3l 340:-106.6l 355:-113.2l 370:-121l 385:-122.6l 400:-113.2l 415:-98.7l 432:-76.1l 450:-45.2l 475:-36.8l 500:-26.7l 560:-26.5l 640:-31.2l 760:-35.9l"),
                        ("rupper", "0:0 40:0l 80:3.8l 120:30l 160:59.2l 200:88.8l 240:93.9l 280:95.9l 320:98.2l 340:94.7l 355:85.3l 370:72.6l 385:59.9l 400:48.9l 415:37.7l 432:31.2l 450:32l 475:30.1l 500:29.5l 560:29.2l 640:28l 760:26.7l"),
                        ("rfore", "0:0 40:0l 80:-0.8l 120:-2.4l 160:25l 200:39.5l 240:39.6l 280:36.7l 320:33.6l 340:35.8l 355:42.7l 370:51.2l 385:58.6l 400:64.1l 415:68.5l 432:68.6l 450:63.2l 475:66l 500:67l 560:67.3l 640:68.3l 760:69.4l"),
                        ("rfist", "0:0 40:0l 80:1l 120:1.6l 160:-22.2l 200:-44.9l 240:-48.7l 280:-45.8l 320:-42.8l 340:-42.4l 355:-44.9l 370:-50.1l 385:-58.4l 400:-68.4l 415:-73.3l 432:-80.2l 450:-89.8l 475:-96l 500:-99.4l 560:-100l 640:-99.1l 760:-97.9l"),
                        ("head", "0:0 230:7 330:9 450:-8i 540:6 760:4"),
                        ("leg", "0:0 230:-10 330:-14 370:20 450:38i 760:35"),
                        ("shin", "0:0 230:-6 370:-46 450:-20 760:-18"),
                        ("nearshin", "0:0 300:0 450:-20 760:-18"),
                        ("tail", "0:0 230:-14 330:-18 450:22 760:12"),
                        ("shake", "0:0 445:0 450:7 620:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(415f, ActFxKind.Claw, 1, 330f, 330f, 260f, 0xfff2d8) { At = P(40f, 170f), OnHero = true, Direction = 125f },
                        new ActFx(445f, ActFxKind.Flash, 1, 30f, 130f, 200f, 0xffe9c8) { At = P(10f, 150f), OnHero = true },
                        new ActFx(445f, ActFxKind.Wisp, 9, 26f, 76f, 560f, 0xb0a588, 0x8d8570) { At = P(0f, 6f), OnHero = true, Box = P(150f, 0f), Direction = -90f, Spread = 170f, Near = 20f, Far = 80f },
                        new ActFx(440f, ActFxKind.Wisp, 7, 24f, 60f, 480f, 0xb0a588) { At = P(40f, 1480f), Box = P(140f, 0f), Direction = 10f, Spread = 60f, Near = 20f, Far = 80f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:40o 420:0"),
                        ("rot", "0:0 90:11o 420:0"),
                        ("head", "0:0 80:16o 240:-5 420:0"),
                        ("spear", "0:0 45:10.5l 90:14l 150:8l 210:-1.2l 280:-2.6l 350:-1l 420:0l"),
                        ("upper", "0:0 45:-3.7l 90:-4.8l 150:-3.8l 210:-2l 280:-1.5l 350:-0.6l 420:0l"),
                        ("fore", "0:0 45:7.6l 90:10l 150:8.3l 210:5.6l 280:4.4l 350:1.7l 420:0l"),
                        ("fist", "0:0 45:4.5l 90:6l 150:1.9l 210:-4.5l 280:-5.1l 350:-1.9l 420:0l"),
                        ("rupper", "0:0 90:-16o 420:0"),
                        ("rfore", "0:0 90:34o 420:0"),
                        ("leg", "0:0 90:18o 420:0"),
                        ("shin", "0:0 90:-12o 420:0"),
                        ("tail", "0:0 100:-12 420:0"),
                        ("shake", "0:10 300:0"),
                    },
                },
                Fall = new FoeAct
                {
                    LengthMs = 1500f,
                    Tracks = new[]
                    {
                        ("wind", "0:0 170:9o 600:22 1500:24"),
                        ("waist", "0:0 170:5o 600:-10i 780:-18 1500:-22"),
                        ("up", "0:0 170:0 600:-52i 690:-48 1500:-51"),
                        ("head", "0:0 170:13o 600:-8 860:-25 1500:-29"),
                        ("spear", "0:0 60:1.7l 120:2.7l 170:3l 240:3l 310:2.6l 380:1.1l 440:0.2l 500:-0.5l 550:-0.9l 600:-1l 645:-1l 690:-1.1l 780:-1.2l 900:-1.5l 1100:-2.2l 1500:-3l"),
                        ("spearX", "0:0 60:0l 120:0l 170:0l 240:0.1l 310:0.2l 380:0.3l 440:0.1l 500:-0.3l 550:-0.7l 600:-1.1l 645:-1.1l 690:-1.2l 780:-1.3l 900:-1.8l 1100:-2.7l 1500:-4.1l"),
                        ("spearY", "0:0 60:0l 120:0l 170:0l 240:1.6l 310:6.6l 380:14.8l 440:24.4l 500:36.5l 550:48.4l 600:62l 645:62.1l 690:62.4l 780:63.6l 900:66.1l 1100:71.3l 1500:77.9l"),
                        ("upper", "0:0 60:5.1l 120:8.3l 170:9.3l 240:11.6l 310:17.3l 380:24.8l 440:32.3l 500:41.3l 550:51.2l 600:65.7l 645:64.4l 690:66.4l 780:77.3l 900:77.4l 1100:80.6l 1500:86.9l"),
                        ("fore", "0:0 60:-13.7l 120:-22.7l 170:-25.2l 240:-25.9l 310:-26.3l 380:-24.2l 440:-19.1l 500:-10.7l 550:-2.1l 600:6.1l 645:11.8l 690:21.7l 780:31.2l 900:29.8l 1100:28.5l 1500:27.4l"),
                        ("fist", "0:0 60:7.2l 120:11.9l 170:13.3l 240:11.9l 310:7.2l 380:-1.2l 440:-12.1l 500:-27.1l 550:-43.2l 600:-62.6l 645:-65.8l 690:-74.9l 780:-91.5l 900:-90.2l 1100:-91.1l 1500:-94.7l"),
                        ("rupper", "0:0 170:-12o 600:12i 800:24 1500:28"),
                        ("rfore", "0:0 170:26o 600:10i 800:4 1500:2"),
                        ("leg", "0:0 170:6 600:103 1500:103"),
                        ("shin", "0:0 170:-6 600:-103 1500:-103"),
                        ("turn", "0:0 240:0 241:1l"),
                        ("nearshin", "0:0 150:0 360:-44 600:-80 1500:-82"),
                        ("nearshinY", "0:0 170:0 600:-35 1500:-35"),
                        ("knee", "0:0 170:0 600:6 1500:6"),
                        ("kneeY", "0:0 170:0 600:-35 1500:-35"),
                        ("tail", "0:0 170:-9 600:-46 680:-40 1500:-42"),
                        ("dark", "0:1 700:1 1350:0.45"),
                        ("fade", "0:1 1080:1 1500:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(595f, ActFxKind.Wisp, 10, 30f, 80f, 640f, 0xb0a588, 0x8d8570) { At = P(347f, 1500f), Box = P(6f, 0f), Direction = -90f, Spread = 190f, Near = 16f, Far = 70f },
                        new ActFx(1000f, ActFxKind.Light, 30, 10f, 20f, 900f, 0xd88a4a, 0xa85a30) { At = P(300f, 1050f), Box = P(420f, 820f), Direction = -70f, Spread = 50f, Near = 30f, Far = 150f },
                        new ActFx(1000f, ActFxKind.Wisp, 14, 40f, 100f, 850f, 0x7a4a30, 0x5a4636) { At = P(300f, 1100f), Box = P(420f, 700f), Direction = -70f, Spread = 40f, Near = 30f, Far = 110f },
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
                    new ActBend("sink", P(600f, 600f), P(600f, 610f), P(600f, 330f)),
                },
                Pieces = new[]
                {
                    new ActPiece("hound_tail", false, new[] { "tail" }),
                },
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
                        ("up", "0:0 130:20o 420:0i"),
                        ("sinkY", "0:0 250:0 470:-100i 540:-88 1000:-104"),
                        ("neck", "0:0 130:24o 440:-24i 540:-18 640:-24 1000:-26"),
                        ("tail", "0:0 160:-9 470:2i 1000:4"),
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
                    new ActBend("sink", P(400f, 860f), P(400f, 850f), P(400f, 470f)),
                },
                Pieces = new[]
                {
                    new ActPiece("fawn_leaf", false, new[] { "leaf" }, "neck"),
                    new ActPiece("fawn_leg", true, new[] { "leg" }),
                },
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
                        ("wind", "0:0 160:44o 1000:42"),
                        ("up", "0:0 130:10o 330:0i"),
                        ("sinkY", "0:0 200:0 520:-150i 600:-138 1000:-156"),
                        ("neck", "0:0 160:18o 520:-44i 640:-52 1000:-56"),
                        ("leg", "0:0 160:12 520:16 1000:16"),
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
            // 蔓冠の大鹿: it bows its head to the hero and rams him with its antlers, or rears and stamps (Kick); it dies in pillars of light, rising as light itself, and leaves two lights where its leaves gather
            ["vine_crown_stag"] = new FoeActs
            {
                Bends = new[]
                {
                    new ActBend("head", P(390f, 470f), P(440f, 560f), P(380f, 450f), new SwayZone(190f, 270f, P(270f, 470f), P(330f, 400f), P(300f, 260f), P(560f, 220f))),
                    new ActBend("neck", P(500f, 760f), P(530f, 820f), P(420f, 610f), new SwayZone(260f, 380f, P(470f, 640f), P(340f, 450f), P(300f, 250f), P(560f, 220f))),
                    new ActBend("farshin", P(425f, 1165f), P(428f, 1110f), P(425f, 1215f), new SwayZone(60f, 100f, P(425f, 1165f), P(420f, 1400f), P(360f, 1470f))),
                    new ActBend("far", P(450f, 930f), P(450f, 900f), P(445f, 980f), new SwayZone(60f, 100f, P(450f, 930f), P(425f, 1165f), P(420f, 1400f), P(360f, 1470f))),
                    new ActBend("nearshin", P(522f, 1165f), P(522f, 1110f), P(522f, 1215f), new SwayZone(50f, 80f, P(522f, 1165f), P(520f, 1400f), P(470f, 1500f))),
                    new ActBend("near", P(545f, 930f), P(545f, 900f), P(540f, 980f), new SwayZone(50f, 80f, P(545f, 930f), P(522f, 1165f), P(520f, 1400f), P(470f, 1500f))),
                    new ActBend("mane", P(1000f, 900f), P(950f, 840f), P(1300f, 1130f), new SwayZone(260f, 480f, P(1000f, 850f), P(1250f, 1050f), P(1500f, 1350f))),
                },
                Pieces = new[]
                {
                    new ActPiece("stag_far", false, new[] { "far", "farshin" }),
                    new ActPiece("stag_near", false, new[] { "near", "nearshin" }),
                    new ActPiece("stag_head", true, new[] { "neck", "head" }),
                },
                GlowColor = new AuraColor(220, 255, 196),
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 280:46 360:24"),
                        ("go", "0:0 290:0 410:0.36i 450:0.42 760:0.38"),
                        ("rot", "0:0 280:5 450:-17i 760:-15"),
                        ("up", "0:0 280:0 450:-10 760:-10"),
                        ("neck", "0:0 280:-58 450:-82 540:-76 760:-78"),
                        ("head", "0:0 280:-40 450:-46 540:-36 760:-40"),
                        ("far", "0:0 280:-10 450:26 760:22"),
                        ("farshin", "0:0 280:0 380:-40 450:-34 760:-30"),
                        ("near", "0:0 280:12 450:-16 760:-12"),
                        ("nearshin", "0:0 450:-14 760:-12"),
                        ("mane", "0:0 280:-6 450:9 620:-4 760:2"),
                    },
                    Fx = new[]
                    {
                        new ActFx(100f, ActFxKind.Light, 26, 24f, 46f, 420f, 0xc8f578, 0x8cf0d4) { At = P(420f, 330f), Box = P(900f, 700f), Direction = 180f, Spread = 60f, Near = 40f, Far = 160f },
                        new ActFx(440f, ActFxKind.Flash, 1, 50f, 210f, 240f, 0xdcffa0) { At = P(10f, 140f), OnHero = true },
                        new ActFx(440f, ActFxKind.Light, 30, 22f, 46f, 700f, 0xc8f578, 0x8cf0d4, 0xf0ffc0) { At = P(20f, 140f), OnHero = true, Box = P(60f, 120f), Direction = 200f, Spread = 200f, Near = 60f, Far = 220f },
                        new ActFx(440f, ActFxKind.Leaf, 14, 16f, 32f, 760f, 0x3d5a38, 0x6e9048, 0x2c4030) { At = P(40f, 160f), OnHero = true, Box = P(80f, 120f), Direction = 190f, Spread = 160f, Near = 50f, Far = 180f, Drop = 80f },
                    },
                },
                Kick = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 300:60 360:52"),
                        ("go", "0:0 310:0 450:0.85i 760:0.8"),
                        ("rot", "0:0 300:30 350:32 450:8i 540:-5 760:-4"),
                        ("up", "0:0 300:46 350:50 450:12i 540:-4 760:0"),
                        ("neck", "0:0 300:14 450:-26 760:-16"),
                        ("head", "0:0 300:-22 450:-6 760:-8"),
                        ("near", "0:0 300:84 370:92 450:62i 540:24 760:20"),
                        ("nearshin", "0:0 300:-108 370:-60 450:-34i 540:-26 760:-22"),
                        ("far", "0:0 300:62 370:74 450:46i 540:12 760:10"),
                        ("farshin", "0:0 300:-116 370:-80 450:-40i 540:-16 760:-14"),
                        ("mane", "0:0 300:-9 450:9 760:2"),
                        ("shake", "0:0 445:0 450:9 640:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(440f, ActFxKind.Ring, 1, 60f, 430f, 480f, 0xc8f578) { At = P(30f, 4f), OnHero = true, Flat = 0.24f },
                        new ActFx(440f, ActFxKind.Flash, 1, 50f, 190f, 220f, 0xdcffa0) { At = P(20f, 90f), OnHero = true },
                        new ActFx(440f, ActFxKind.Wisp, 18, 40f, 120f, 700f, 0x8d8f70, 0x5f6a50) { At = P(30f, 6f), OnHero = true, Box = P(220f, 0f), Direction = -90f, Spread = 170f, Near = 30f, Far = 130f },
                        new ActFx(440f, ActFxKind.Leaf, 16, 16f, 30f, 800f, 0x3d5a38, 0x6e9048, 0x2c4030) { At = P(30f, 10f), OnHero = true, Box = P(200f, 10f), Direction = -90f, Spread = 130f, Near = 50f, Far = 190f, Drop = 110f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:26o 420:0"),
                        ("rot", "0:0 90:4o 420:0"),
                        ("neck", "0:0 90:12o 260:-4 420:0"),
                        ("head", "0:0 80:12o 250:-5 420:0"),
                        ("near", "0:0 90:9o 420:0"),
                        ("far", "0:0 90:-6o 420:0"),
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
                    LengthMs = 3600f,
                    Tracks = new[]
                    {
                        ("night", "0:0 700:1 2900:1 3600:0"),
                        ("wind", "0:0 200:24o 3600:20"),
                        ("rot", "0:0 200:4o 850:-8 1500:-8 2300:4 3600:7"),
                        ("up", "0:0 300:0 850:-46 1450:-46 2200:10 3600:260i"),
                        ("neck", "0:0 200:14o 850:-34 1450:-38 2250:10 3600:16"),
                        ("head", "0:0 200:12o 850:-26 1450:-30 2250:6 3600:12"),
                        ("near", "0:0 300:0 850:44 1500:44 2300:16 3600:30"),
                        ("nearshin", "0:0 300:0 850:-96 1500:-96 2300:-40 3600:-60"),
                        ("far", "0:0 300:0 850:26 1500:26 2300:6 3600:12"),
                        ("farshin", "0:0 300:0 850:-74 1500:-74 2300:-14 3600:-30"),
                        ("mane", "0:0 200:-7 850:8 2250:-8 3600:-14"),
                        ("glow", "0:0 900:0 1500:0.35 2200:0.72 3600:0.85"),
                        ("fade", "0:1 1700:1 2300:0.8 3500:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(300f, ActFxKind.Light, 40, 20f, 44f, 1500f, 0xc8f578, 0x8cf0d4, 0xf0ffc0) { At = P(760f, 900f), Box = P(1300f, 900f), Direction = -90f, Spread = 40f, Near = 60f, Far = 240f },
                        new ActFx(850f, ActFxKind.Ring, 1, 120f, 900f, 1300f, 0xc8f578) { At = P(745f, 1500f), Flat = 0.2f },
                        new ActFx(1250f, ActFxKind.Ring, 1, 100f, 1000f, 1400f, 0x8cf0d4) { At = P(745f, 1500f), Flat = 0.2f },
                        new ActFx(1650f, ActFxKind.Ring, 1, 80f, 1100f, 1500f, 0xf0ffc0) { At = P(745f, 1500f), Flat = 0.2f },
                        new ActFx(950f, ActFxKind.Flash, 6, 40f, 110f, 2300f, 0x8cf0b0, 0xc8f578) { At = P(745f, 600f), Even = true, Alpha = 0.42f, Box = P(1500f, 0f), Flat = 13f },
                        new ActFx(1500f, ActFxKind.Flash, 7, 30f, 90f, 2100f, 0xc8f578, 0x8cf0d4) { At = P(700f, 500f), Even = true, Alpha = 0.42f, Box = P(1700f, 0f), Flat = 15f },
                        new ActFx(1000f, ActFxKind.Light, 70, 20f, 50f, 2100f, 0xc8f578, 0x8cf0d4, 0xf0ffc0) { At = P(760f, 1000f), Box = P(1400f, 1000f), Direction = -90f, Spread = 24f, Near = 160f, Far = 520f },
                        new ActFx(1700f, ActFxKind.Light, 80, 20f, 54f, 2200f, 0xc8f578, 0x8cf0d4, 0xf0ffc0) { At = P(760f, 800f), Box = P(1300f, 1100f), Direction = -90f, Spread = 50f, Near = 160f, Far = 560f },
                        new ActFx(1500f, ActFxKind.Leaf, 40, 16f, 34f, 2100f, 0x6e9048, 0x9cc060, 0x3d5a38) { At = P(900f, 800f), Box = P(1200f, 700f), Direction = -80f, Spread = 80f, Near = 120f, Far = 420f },
                        new ActFx(2550f, ActFxKind.Light, 44, 18f, 44f, 1300f, 0xc8f578, 0xf0ffc0) { At = P(745f, 1050f), Even = true, Box = P(760f, 260f), Direction = 90f, Spread = 50f, Near = 20f, Far = 120f },
                        new ActFx(2700f, ActFxKind.Flash, 2, 40f, 260f, 1150f, 0xdcffa0) { At = P(745f, 1090f), Even = true, Alpha = 0.8f, Box = P(1200f, 0f) },
                        new ActFx(2750f, ActFxKind.Leaf, 26, 18f, 34f, 1100f, 0x6e9048, 0x9cc060) { At = P(745f, 1000f), Box = P(1300f, 500f), Direction = 90f, Spread = 120f, Near = 20f, Far = 140f },
                        new ActFx(2500f, ActFxKind.Flash, 1, 160f, 900f, 1100f, 0xe8ffd0) { At = P(560f, 300f), Alpha = 0.6f },
                        new ActFx(2600f, ActFxKind.Light, 60, 14f, 36f, 1700f, 0xc8f578, 0xf0ffc0, 0x8cf0d4) { At = P(700f, 200f), Box = P(1500f, 700f), Direction = 90f, Spread = 60f, Near = 60f, Far = 300f },
                    },
                },
            },
            // 茸の小人: it never strikes with its staff: it raises it and sends its spores to the hero, or lets them fall on itself (Cast)
            ["mushroom_folk"] = new FoeActs
            {
                Clear = 135f,
                Bends = new[]
                {
                    new ActBend("staff", P(150f, 440f), P(330f, 445f), P(235f, 445f)),
                    new ActBend("arm", P(380f, 425f), P(400f, 425f), P(320f, 425f)),
                    new ActBend("cap", P(470f, 370f), P(470f, 440f), P(470f, 372f)),
                    new ActBend("trunk", P(500f, 780f), P(500f, 800f), P(490f, 500f)) { Carries = new[] { "folk_arm" } },
                },
                Pieces = new[]
                {
                    new ActPiece("folk_arm", false, new[] { "staff", "arm" }, "cap"),
                },
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("rot", "0:0 230:6 280:6 370:-5 760:-3"),
                        ("arm", "0:0 230:52 280:54 370:30i 760:33"),
                        ("staff", "0:0 230:2 280:4 370:-66i 440:-58 760:-60"),
                        ("cap", "0:0 230:9 370:-8 500:4 760:-3"),
                    },
                    Fx = new[]
                    {
                        new ActFx(60f, ActFxKind.Light, 16, 12f, 22f, 300f, 0x96ecd4, 0xe6fff4) { At = P(60f, 90f), Ride = "folk_arm", Box = P(260f, 240f), Direction = 90f, Spread = 60f, Near = 6f, Far = 30f },
                        new ActFx(170f, ActFxKind.Flash, 1, 24f, 100f, 240f, 0x96ecd4) { At = P(60f, 80f), Ride = "folk_arm" },
                        new ActFx(345f, ActFxKind.Light, 34, 14f, 32f, 500f, 0x96ecd4, 0xbee2be, 0x8f8ad6) { At = P(60f, 80f), Ride = "folk_arm", To = P(120f, 170f), Land = 130f, Lift = 60f, Box = P(90f, 90f), Near = 10f, Far = 50f },
                        new ActFx(345f, ActFxKind.Wisp, 12, 40f, 110f, 540f, 0x4d8f86, 0x6a62a8) { At = P(60f, 80f), Ride = "folk_arm", To = P(110f, 150f), Land = 130f, Lift = 40f, Box = P(70f, 70f), Near = 10f, Far = 50f },
                        new ActFx(450f, ActFxKind.Flash, 1, 60f, 220f, 260f, 0x96ecd4) { At = P(0f, 130f), OnHero = true },
                    },
                },
                Cast = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("rot", "0:0 260:-3 760:0"),
                        ("arm", "0:0 260:50o 600:54 760:50"),
                        ("staff", "0:0 260:-10 600:-4 760:-8"),
                        ("cap", "0:0 200:-7 420:7 760:0"),
                        ("up", "0:0 260:8o 760:4"),
                        ("glow", "0:0 380:0 480:0.22 760:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(120f, ActFxKind.Ring, 1, 60f, 330f, 620f, 0x96ecd4) { At = P(470f, 830f), Flat = 0.24f },
                        new ActFx(160f, ActFxKind.Light, 34, 14f, 30f, 900f, 0x96ecd4, 0xbee2be, 0x8f8ad6) { At = P(460f, 60f), Box = P(760f, 120f), Direction = 90f, Spread = 30f, Near = 60f, Far = 210f },
                        new ActFx(240f, ActFxKind.Flash, 1, 30f, 130f, 360f, 0x96ecd4) { At = P(60f, 80f), Ride = "folk_arm" },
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
                        ("wind", "0:0 180:46o 1000:50"),
                        ("trunk", "0:0 180:8o 380:2 640:-22i 1000:-26"),
                        ("cap", "0:0 180:12o 420:-4 660:-18i 1000:-22"),
                        ("arm", "0:0 180:12 640:16 1000:16"),
                        ("staff", "0:0 180:10 640:-4i 1000:-6"),
                        ("dark", "0:1 300:1 850:0.4"),
                        ("fade", "0:1 660:1 1000:0"),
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
            // 散り葉の芽: its body does not turn; the leaves that float round it do, and it sends them to the hero
            ["vine_crown_stag_sprout"] = new FoeActs
            {
                Middle = P(357f, 375f),
                Bends = new[]
                {
                    new ActBend("root", P(342f, 650f), P(345f, 640f), P(342f, 700f)),
                },
                Orbit = new ActOrbit(P(355f, 420f), 470f, 14, 178f, 0x4f8a42, 0x8ab84e, 0x2f6644, 0xa8c860) { Flat = 0.36f, Tilt = -12f, Painted = 6 },
                Idle = new FoeAct
                {
                    PeriodMs = 6400f,
                    Tracks = new[]
                    {
                        ("orbit", "0:0 6400:360l"),
                    },
                },
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 260:20 340:4"),
                        ("go", "0:0 270:0 450:0.3i 760:0.28"),
                        ("rot", "0:0 260:7 450:-9i 760:-5"),
                        ("orbit", "0:0 260:150 450:420i 760:700o"),
                        ("orbitR", "0:0 260:-0.4 330:-0.42 450:0.2o 760:0"),
                        ("root", "0:0 260:-14 450:20 760:9"),
                    },
                    Fx = new[]
                    {
                        new ActFx(320f, ActFxKind.Leaf, 24, 18f, 34f, 660f, 0x4f8a42, 0x8ab84e, 0x2f6644) { At = P(355f, 400f), Painted = 6, To = P(110f, 170f), Land = 130f, Lift = 50f, Box = P(360f, 300f), Near = 30f, Far = 120f },
                        new ActFx(445f, ActFxKind.Claw, 3, 80f, 120f, 220f, 0xd8f5a8) { At = P(10f, 140f), OnHero = true, Box = P(50f, 110f), Direction = 200f, Near = 20f, Far = 50f },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:40o 420:0"),
                        ("rot", "0:0 90:12o 420:0"),
                        ("up", "0:0 100:10o 420:0"),
                        ("orbit", "0:0 110:-60o 420:0"),
                        ("orbitR", "0:0 90:0.42o 420:0"),
                        ("root", "0:0 90:-22o 240:14 420:0"),
                        ("shake", "0:11 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Leaf, 10, 14f, 28f, 620f, 0x4f8a42, 0x8ab84e, 0x2c5a40) { At = P(355f, 375f), Painted = 6, Box = P(400f, 400f), Direction = -20f, Spread = 220f, Near = 50f, Far = 150f, Drop = 60f },
                    },
                },
                Fall = new FoeAct
                {
                    LengthMs = 1300f,
                    Tracks = new[]
                    {
                        ("up", "0:0 160:12o 1300:-14"),
                        ("big", "0:1 160:1.05 700:0.92 1300:0.72"),
                        ("orbit", "0:0 1300:620o"),
                        ("orbitR", "0:0 200:0.25 500:-0.3 1300:1.3i"),
                        ("root", "0:0 500:16 1300:26"),
                        ("dark", "0:1 500:1 1100:0.55"),
                        ("glow", "0:0 160:0.3 420:0"),
                        ("fade", "0:1 800:1 1300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(520f, ActFxKind.Leaf, 34, 18f, 36f, 1000f, 0x4f8a42, 0x8ab84e, 0x2c5a40) { At = P(355f, 375f), Painted = 6, Box = P(460f, 460f), Spread = 360f, Near = 80f, Far = 260f, Drop = 60f },
                        new ActFx(480f, ActFxKind.Light, 34, 18f, 38f, 1100f, 0xc4ec78, 0xaade8c) { At = P(355f, 375f), Box = P(320f, 320f), Direction = -90f, Spread = 90f, Near = 60f, Far = 240f },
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
                        ("wind", "0:0 150:30o 1000:34"),
                        ("stem", "0:0 150:16o 460:-22i 700:-44 1000:-50"),
                        ("flower", "0:0 150:20o 460:-24 700:-54 1000:-62"),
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
            // 大きな蛾: it rears up and fans its wings; it dies without coming down: its wings droop, and it comes apart into light in the air
            ["great_moth"] = new FoeActs
            {
                Bends = new[]
                {
                    new ActBend("far", P(330f, 560f), P(345f, 590f), P(285f, 480f), new SwayZone(190f, 260f, P(330f, 560f), P(180f, 330f), P(90f, 130f))),
                    new ActBend("near", P(510f, 620f), P(480f, 655f), P(560f, 570f), new SwayZone(260f, 330f, P(540f, 590f), P(760f, 420f), P(1000f, 80f))),
                    new ActBend("low", P(560f, 680f), P(540f, 670f), P(680f, 720f), new SwayZone(190f, 250f, P(570f, 690f), P(800f, 740f), P(1040f, 930f))),
                },
                Pieces = new[]
                {
                    new ActPiece("moth_legs", false, Array.Empty<string>()),
                    new ActPiece("moth_far", false, new[] { "far" }),
                    new ActPiece("moth_low", false, new[] { "low" }),
                    new ActPiece("moth_near", false, new[] { "near" }),
                },
                GlowColor = new AuraColor(180, 244, 236),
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
                    LengthMs = 1900f,
                    Tracks = new[]
                    {
                        ("wind", "0:0 130:46o 620:14 1150:60 1900:52"),
                        ("up", "0:0 130:22o 1100:-14 1900:-4"),
                        ("roll", "0:0 130:13o 620:-14 1150:3 1900:-4"),
                        ("near", "0:0 130:16 620:26 1150:44 1900:52"),
                        ("far", "0:0 130:-13 620:-24 1150:-40 1900:-48"),
                        ("low", "0:0 130:12 620:10 1150:22 1900:28"),
                        ("glow", "0:0 500:0 1150:0.62 1600:0.85"),
                        ("fade", "0:1 850:1 1650:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(60f, ActFxKind.Light, 24, 12f, 26f, 1000f, 0x6ed6ce, 0x82a0d2) { At = P(560f, 460f), Box = P(760f, 560f), Direction = 90f, Spread = 90f, Near = 10f, Far = 80f, Drop = 70f },
                        new ActFx(520f, ActFxKind.Light, 50, 12f, 26f, 1300f, 0x6ed6ce, 0x82a0d2, 0xc8fff6) { At = P(540f, 420f), Box = P(980f, 800f), Direction = -90f, Spread = 90f, Near = 30f, Far = 130f },
                        new ActFx(850f, ActFxKind.Light, 90, 12f, 30f, 1500f, 0x6ed6ce, 0x82a0d2, 0xc8fff6) { At = P(540f, 460f), Box = P(900f, 720f), Direction = -80f, Spread = 120f, Near = 40f, Far = 190f },
                        new ActFx(1050f, ActFxKind.Light, 80, 10f, 26f, 1500f, 0x6ed6ce, 0xa8c4f0, 0xc8fff6) { At = P(540f, 500f), Box = P(760f, 620f), Direction = -80f, Spread = 160f, Near = 40f, Far = 210f },
                        new ActFx(900f, ActFxKind.Wisp, 12, 60f, 150f, 1100f, 0x4a8f98, 0x5a74a8) { At = P(540f, 480f), Box = P(700f, 500f), Direction = -90f, Spread = 80f, Near = 20f, Far = 90f },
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
                    new ActBend("sink", P(300f, 1060f), P(300f, 1050f), P(300f, 760f)),
                },
                Pieces = new[]
                {
                    new ActPiece("imp_arm", true, new[] { "arm" }),
                },
                Layer = new ActLayer("hood", P(232f, 410f)) { Tilts = true, Front = true },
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
                        ("up", "0:0 130:22o 330:0i"),
                        ("sinkY", "0:0 330:0 620:-90i 700:-80 1000:-96"),
                        ("hood", "0:0 130:20o 330:-8 700:-44i 1000:-52"),
                        ("hoodX", "0:0 330:0 700:-80 1000:-96"),
                        ("hoodY", "0:0 330:0 700:-330i 780:-300 860:-332 1000:-335"),
                        ("arm", "0:0 330:-18 700:-42"),
                        ("tail", "0:0 330:9 1000:9"),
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
                    new ActBend("trunk", P(300f, 760f), P(300f, 830f), P(300f, 600f)) { Carries = new[] { "hop_front", "hop_back" } },
                    new ActBend("sink", P(300f, 1060f), P(300f, 1050f), P(300f, 700f)),
                },
                Pieces = new[]
                {
                    new ActPiece("hop_front", true, new[] { "front" }),
                    new ActPiece("hop_back", true, new[] { "back" }),
                },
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
                        ("wind", "0:0 330:70o 1000:78"),
                        ("up", "0:0 170:46o 340:0i"),
                        ("sinkY", "0:0 330:0 460:-70o 620:-150i 700:-138 1000:-154"),
                        ("trunk", "0:0 170:10o 460:-6 700:-24i 1000:-28"),
                        ("hood", "0:0 170:18o 460:-10 700:-30i 1000:-36"),
                        ("front", "0:0 170:44 460:10 700:26 1000:28"),
                        ("back", "0:0 170:-38 460:-6 700:24 1000:26"),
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
            // 灰弩の竜兵: it holds the crossbow in both arms and now and then checks its aim. It shoots from where it stands and its next turn goes into drawing the string and laying a new bolt; who comes close is kicked off. It dies on its knees: the crossbow slips out of its hands, its head sinks and it crumbles to ash
            ["crossbow_hunter"] = new FoeActs
            {
                Clear = 130f,
                Puppet = new CrossbowFigure(),
                Attack = new FoeAct
                {
                    LengthMs = 980f, SpendsMs = CrossbowFigure.ShotMs,
                    Tracks = new[]
                    {
                        ("shake", "0:0 329:0 332:3 430:0"),
                        ("px", "0:0 190:10o 320:4 330:4 385:30o 520:20 760:14 980:0"),
                        ("py", "0:0 190:16o 320:20 330:20 385:12o 520:14 760:10 980:0"),
                        ("tw", "0:0 190:-3o 320:-4 330:-4 385:6o 520:1 760:0"),
                        ("hd", "0:0 190:-3o 320:-5 330:-5 385:2o 520:-3 760:-2 980:0"),
                        ("gx", "0:0 190:28o 320:24 330:24 385:56o 520:34 760:26 980:0"),
                        ("gy", "0:0 190:-108o 320:-112 330:-112 385:-120o 520:-110 760:-90 980:0"),
                        ("ga", "0:0 190:7o 320:6 330:6 385:19o 520:9 760:6 980:0"),
                        ("tail", "0:0 190:-3o 330:-3 385:6o 520:2 760:0"),
                        ("calm", "0:0 150:-1l 780:-1 980:0l"),
                    },
                    Fx = new[]
                    {
                        new ActFx(330f, ActFxKind.Streak, 1, 96f, 96f, 300f, 0x26242a) { At = P(500f, 488f), To = P(0f, 0f), Land = 140f, Direction = 180f },
                        new ActFx(336f, ActFxKind.Streak, 1, 150f, 150f, 300f, 0xc9d2d6) { At = P(500f, 488f), To = P(0f, 0f), Land = 140f, Direction = 180f, Alpha = 0.5f },
                        new ActFx(330f, ActFxKind.Wisp, 7, 16f, 46f, 360f, 0xa8a59c, 0x7d7a74) { At = P(520f, 480f), Box = P(40f, 90f), Direction = 180f, Spread = 100f, Near = 10f, Far = 46f },
                        new ActFx(450f, ActFxKind.Flash, 1, 30f, 150f, 190f, 0xdfe6ea) { At = P(0f, 130f), OnHero = true },
                        new ActFx(450f, ActFxKind.Shard, 9, 8f, 18f, 480f, 0x3a383c, 0x8f8b82) { At = P(0f, 130f), OnHero = true, Box = P(30f, 40f), Direction = 190f, Spread = 150f, Near = 40f, Far = 150f, Drop = 110f },
                    },
                },
                Kick = new FoeAct
                {
                    LengthMs = 980f,
                    Tracks = new[]
                    {
                        ("go", "0:0 300:0 450:1i 620:1 760:0.25"),
                        ("shake", "0:0 445:0 450:5 600:0"),
                        ("px", "0:0 230:26o 320:30 440:-14i 540:-8o 680:0"),
                        ("py", "0:0 230:6o 320:6 440:14i 680:14 800:8i 980:0"),
                        ("tw", "0:0 230:5o 320:8 440:15i 540:13o 680:6 800:-2i 980:0"),
                        ("hd", "0:0 230:-4o 320:-4 440:-12i 680:-12 800:0i"),
                        ("gx", "0:0 230:22o 800:22 980:0"),
                        ("gy", "0:0 230:-40o 800:-40 980:0"),
                        ("ga", "0:0 230:36o 320:36 440:44i 680:44 800:16i 980:0"),
                        ("fx", "0:0 230:-40o 320:-60 440:-392i 540:-380o 680:-150 800:0i"),
                        ("fy", "0:0 230:-270o 320:-300 440:-395i 540:-385o 680:-210 800:0i"),
                        ("fr", "0:0 230:12o 320:12 440:74i 540:74 680:24 800:0i"),
                        ("tail", "0:0 230:-8o 320:-8 440:9i 540:9 680:2 800:2 980:0"),
                        ("calm", "0:0 150:-1l 780:-1 980:0l"),
                    },
                    Fx = new[]
                    {
                        new ActFx(450f, ActFxKind.Flash, 1, 30f, 140f, 190f, 0xe6dfd2) { At = P(20f, 110f), OnHero = true },
                        new ActFx(450f, ActFxKind.Wisp, 10, 24f, 70f, 480f, 0xa8a59c, 0x7d7a74) { At = P(10f, 100f), OnHero = true, Box = P(30f, 60f), Direction = 180f, Spread = 130f, Near = 30f, Far = 110f },
                        new ActFx(880f, ActFxKind.Wisp, 5, 16f, 40f, 380f, 0xa8a59c, 0x7d7a74) { At = P(860f, 1400f), Box = P(120f, 0f), Direction = -90f, Spread = 150f, Near = 8f, Far = 30f },
                    },
                },
                Load = new FoeAct
                {
                    LengthMs = 1900f, FillsMs = CrossbowFigure.LaidMs,
                    Tracks = new[]
                    {
                        ("py", "0:0 260:44 430:62 500:62 840:6i 900:12o 930:12 1180:8 1620:8 1900:0"),
                        ("tw", "0:0 260:-9 430:-13 500:-13 840:5i 900:2o 930:2 1180:0 1230:0 1480:-3 1620:-3 1900:0"),
                        ("hd", "0:0 260:-8 430:-10 500:-10 840:-2i 900:-6o 930:-6 1180:3 1230:3 1480:-6 1620:-6 1900:0"),
                        ("gx", "0:0 260:-46 500:-46 840:-26i 1230:-26 1480:0"),
                        ("gy", "0:0 260:30 500:30 840:0i"),
                        ("ga", "0:0 260:-52 500:-52 840:-44i 930:-44 1180:-28 1230:-28 1480:-10 1620:-10 1900:0"),
                        ("u", "0:0 260:0 430:-490 500:-490 840:-130i 1620:-130 1900:0"),
                        ("fu", "0:0 260:50 1620:50 1900:0"),
                        ("n", "0:0 930:0 1180:1 1580:1 1620:0"),
                        ("nx", "0:0 900:0 930:120 1180:386 1230:386 1480:-20 1560:-8"),
                        ("ny", "0:0 900:0 930:-40 1180:-228 1230:-228 1480:-40 1560:-26"),
                        ("na", "0:0 930:0 1180:120 1230:120 1480:0"),
                        ("tail", "0:0 260:-4 500:-4 840:5i 900:2o 1620:2 1900:0"),
                        ("calm", "0:0 150:-1l 1700:-1 1900:0l"),
                    },
                    Fx = new[]
                    {
                        new ActFx(848f, ActFxKind.Flash, 1, 10f, 46f, 170f, 0xdfe6ea) { At = P(800f, 590f) },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("shake", "0:9 300:0"),
                        ("px", "0:0 80:26o 230:12 420:0"),
                        ("py", "0:0 80:10o 230:12 420:0"),
                        ("tw", "0:0 80:11o 230:-3 420:0"),
                        ("hd", "0:0 80:9o 230:-6 420:0"),
                        ("gx", "0:0 80:22o 230:22 420:0"),
                        ("gy", "0:0 80:-20o 230:-20 420:0"),
                        ("ga", "0:0 80:21o 230:-6 420:0"),
                        ("tail", "0:0 80:-8o 230:4 420:0"),
                        ("calm", "0:0 150:-1l 220:-1 420:0l"),
                    },
                    Fx = new[]
                    {
                        new ActFx(10f, ActFxKind.Shard, 8, 7f, 15f, 520f, 0x9a9c9e, 0x6f7276, 0xc2c2be) { At = P(980f, 560f), Box = P(160f, 260f), Direction = -20f, Spread = 130f, Near = 30f, Far = 100f, Drop = 120f },
                    },
                },
                Fall = new FoeAct
                {
                    LengthMs = 2900f,
                    Tracks = new[]
                    {
                        ("fade", "0:1 1900:1 2850:0"),
                        ("px", "0:0 160:34o 330:30 331:30 600:26i 800:26 1120:30"),
                        ("py", "0:0 160:6o 330:60 331:60 600:330i 680:316o 800:330i"),
                        ("tw", "0:0 160:12o 330:3 331:3 600:-7i 680:-4o 800:-8i 1120:-5 1260:-9 1261:-9 1480:-16i 1560:-16 1650:-21i 2600:-23"),
                        ("hd", "0:0 160:11o 330:-2 331:-2 600:-12i 680:-8o 800:-12i 1120:-6 1260:-12 1261:-12 1480:-20i 1560:-20 1650:-27i 2600:-30"),
                        ("gx", "0:0 160:18o 331:18 600:-58i"),
                        ("gy", "0:0 160:-30o 331:-30 600:-15i"),
                        ("ga", "0:0 160:22o 330:-8 331:-8 600:-40i 800:-40 1120:-34 1260:-40"),
                        ("n", "0:0 1260:0 1261:1l"),
                        ("nx", "0:0 1260:0 1261:20l 1480:80i 1560:80 1650:90i"),
                        ("ny", "0:0 1260:0 1261:60l 1480:210i 1560:210 1650:215i"),
                        ("na", "0:0 1260:0 1261:-30l 1480:-75i"),
                        ("fx", "0:0 331:0 600:-60i"),
                        ("tail", "0:0 160:-8o 330:4 331:4 600:-50i 680:-46o 800:-50i 1560:-50 1650:-53i"),
                        ("kneel", "0:0 330:0 331:1l"),
                        ("kb", "0:0 331:0 600:1i"),
                        ("drop", "0:0 1260:0 1261:1l"),
                        ("fn", "0:0 1260:0 1261:1l"),
                        ("wx", "0:0 1120:0 1260:372 1261:372 1480:330i"),
                        ("wy", "0:0 1120:0 1260:890 1261:890 1480:1418i 1560:1398o 1650:1420i"),
                        ("wa", "0:0 1120:0 1260:-52 1261:-52 1480:14i 1560:19o 1650:15i"),
                        ("calm", "0:0 200:-1l"),
                    },
                    Fx = new[]
                    {
                        new ActFx(595f, ActFxKind.Wisp, 12, 26f, 76f, 640f, 0xa8a59c, 0x7d7a74) { At = P(1100f, 1470f), Box = P(200f, 0f), Direction = -90f, Spread = 190f, Near = 16f, Far = 70f },
                        new ActFx(1480f, ActFxKind.Wisp, 8, 20f, 54f, 520f, 0xa8a59c, 0x7d7a74) { At = P(680f, 1470f), Box = P(360f, 0f), Direction = -90f, Spread = 170f, Near = 10f, Far = 46f },
                        new ActFx(1950f, ActFxKind.Shard, 34, 5f, 13f, 1200f, 0x9a9c9e, 0x6f7276, 0xc2c2be) { At = P(960f, 980f), Box = P(420f, 700f), Direction = -60f, Spread = 60f, Near = 30f, Far = 130f, Drop = -20f },
                        new ActFx(2100f, ActFxKind.Wisp, 22, 34f, 96f, 1100f, 0x9a9c9e, 0x6f7276, 0xc2c2be) { At = P(980f, 1100f), Box = P(520f, 620f), Direction = -50f, Spread = 50f, Near = 30f, Far = 120f },
                    },
                },
            },
            // 大黒蛇: only its neck moves, from its root at the top of the screen; the lower jaw is a part of its own. It bites, sweeps the hero off with the side of its head (Kick),
            // lights its crystals one after another and breathes miasma; it dies with a last roar and sinks to the floor. Values of the command prototype (command-battle/game/foe-serpent.js)
            // The neck and its root let go of the picture slowly (900 px), so the body that runs off to the right bends with them without a corner.
            ["miasma_priest"] = new FoeActs
            {
                Bends = new[]
                {
                    new ActBend("jaw", P(368f, 778f), P(374f, 800f), P(300f, 824f)),
                    new ActBend("head", P(430f, 650f), P(500f, 560f), P(370f, 700f), new SwayZone(230f, 330f, P(440f, 660f), P(280f, 770f), P(130f, 860f))),
                    new ActBend("neck", P(600f, 360f), P(625f, 280f), P(520f, 560f), new SwayZone(230f, 900f, P(620f, 300f), P(570f, 540f), P(440f, 660f), P(280f, 770f), P(130f, 860f))),
                    new ActBend("base", P(690f, 20f), P(690f, 40f), P(600f, 420f), new SwayZone(230f, 900f, P(680f, 40f), P(620f, 300f), P(570f, 540f), P(440f, 660f), P(280f, 770f), P(130f, 860f))),
                },
                Pieces = new[] { new ActPiece("serpent_jaw", false, new[] { "jaw" }) },
                GlowColor = new AuraColor(176, 124, 240),
                Idle = new FoeAct
                {
                    PeriodMs = 6000f,
                    Tracks = new[]
                    {
                        ("base", "0:0 1500:1.1 4500:-1.1 6000:0"),
                        ("neck", "0:0 700:-0.8 2200:2.2 5200:-2 6000:0"),
                        ("head", "0:0 1100:-1 2700:2.6 5600:-1.6 6000:0"),
                        ("jaw", "0:0 2200:0 3000:-4 4200:0 6000:0"),
                    },
                },
                Attack = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 290:34 360:30"),
                        ("go", "0:0 320:0 450:0.72i 560:0.66 760:0.6"),
                        ("base", "0:0 290:-7 360:-7 450:5i 560:5 760:4"),
                        ("baseY", "0:0 290:70 360:74 450:-95i 560:-100 760:-70"),
                        ("neck", "0:0 290:-10 360:-11 450:6i 560:5 760:4"),
                        ("neckX", "0:0 360:0 450:-46i 760:-30"),
                        ("head", "0:0 290:20 360:22 450:-6i 560:-10 760:-6"),
                        ("jaw", "0:0 220:-16 360:-27 430:-27 470:0i 760:0"),
                        ("shake", "0:0 445:0 450:9 640:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(120f, ActFxKind.Light, 2, 13.44f, 28.56f, 420f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(600f, 90f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(120f, ActFxKind.Light, 2, 13.44f, 28.56f, 420f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(570f, 175f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(120f, ActFxKind.Light, 2, 13.44f, 28.56f, 420f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(545f, 270f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(120f, ActFxKind.Light, 2, 13.44f, 28.56f, 420f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(530f, 362f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(120f, ActFxKind.Light, 2, 13.44f, 28.56f, 420f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(512f, 428f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(120f, ActFxKind.Light, 2, 13.44f, 28.56f, 420f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(484f, 482f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(120f, ActFxKind.Light, 2, 13.44f, 28.56f, 420f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(452f, 534f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(120f, ActFxKind.Light, 2, 13.44f, 28.56f, 420f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(386f, 575f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(440f, ActFxKind.Flash, 1, 50.4f, 201.6f, 240f, 0xdcb8ff) { At = P(20f, 130f), OnHero = true },
                        new ActFx(440f, ActFxKind.Shard, 12, 10.08f, 21.84f, 620f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(30f, 130f), OnHero = true, Box = P(70f, 110f), Direction = 200f, Spread = 180f, Near = 54f, Far = 189f, Drop = 120f },
                        new ActFx(440f, ActFxKind.Wisp, 12, 33.6f, 100.8f, 700f, 0x4c6a68, 0x33504e) { At = P(30f, 6f), OnHero = true, Box = P(240f, 0f), Direction = -90f, Spread = 170f, Near = 27f, Far = 117f },
                    },
                },
                Kick = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 300:44 360:44"),
                        ("go", "0:0 320:0 450:0.62i 540:0.58 760:0.5"),
                        ("base", "0:0 300:-9 360:-9 450:6i 560:6 760:4"),
                        ("baseY", "0:0 300:30 360:30 450:-130i 560:-120 760:-70"),
                        ("neck", "0:0 300:-7 360:-7 450:5i 760:3"),
                        ("neckX", "0:0 360:0 450:-70i 760:-36"),
                        ("head", "0:0 300:-14 360:-16 450:8i 560:14 760:8"),
                        ("shake", "0:0 445:0 450:12 660:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(400f, ActFxKind.Gust, 4, 151.2f, 268.8f, 420f, 0xcfe6e0) { At = P(60f, 120f), OnHero = true, Box = P(60f, 150f), Direction = 180f, Spread = 20f, Near = 108f, Far = 270f },
                        new ActFx(440f, ActFxKind.Ring, 1, 50.4f, 361.2f, 480f, 0xb07cf0) { At = P(30f, 4f), OnHero = true, Flat = 0.24f },
                        new ActFx(440f, ActFxKind.Wisp, 20, 33.6f, 100.8f, 700f, 0x4c6a68, 0x33504e) { At = P(30f, 6f), OnHero = true, Box = P(240f, 0f), Direction = -90f, Spread = 170f, Near = 27f, Far = 117f },
                    },
                },
                Cast = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 300:26 760:10"),
                        ("base", "0:0 280:-5 420:1 760:2"),
                        ("neck", "0:0 280:-9 400:3i 760:2"),
                        ("head", "0:0 280:13 390:-7i 760:-4"),
                        ("jaw", "0:0 180:-6 330:-10 395:-26 640:-24 760:-10"),
                        ("glow", "0:0 300:0.12 420:0 760:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(20f, ActFxKind.Flash, 1, 33.6f, 159.6f, 300f, 0xc89aff) { At = P(600f, 90f) },
                        new ActFx(56f, ActFxKind.Flash, 1, 33.6f, 159.6f, 300f, 0xc89aff) { At = P(570f, 175f) },
                        new ActFx(92f, ActFxKind.Flash, 1, 33.6f, 159.6f, 300f, 0xc89aff) { At = P(545f, 270f) },
                        new ActFx(128f, ActFxKind.Flash, 1, 33.6f, 159.6f, 300f, 0xc89aff) { At = P(530f, 362f) },
                        new ActFx(164f, ActFxKind.Flash, 1, 33.6f, 159.6f, 300f, 0xc89aff) { At = P(512f, 428f) },
                        new ActFx(200f, ActFxKind.Flash, 1, 33.6f, 159.6f, 300f, 0xc89aff) { At = P(484f, 482f) },
                        new ActFx(236f, ActFxKind.Flash, 1, 33.6f, 159.6f, 300f, 0xc89aff) { At = P(452f, 534f) },
                        new ActFx(272f, ActFxKind.Flash, 1, 33.6f, 159.6f, 300f, 0xc89aff) { At = P(386f, 575f) },
                        new ActFx(260f, ActFxKind.Light, 14, 11.76f, 25.2f, 260f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(160f, 800f), Box = P(150f, 120f), Direction = 0f, Spread = 300f, Near = 3.6f, Far = 18f },
                        new ActFx(345f, ActFxKind.Light, 30, 11.76f, 26.88f, 500f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(160f, 800f), Box = P(50f, 50f), To = P(100.8f, 142.8f), Land = 130f, Lift = 14f, Near = 9f, Far = 54f },
                        new ActFx(345f, ActFxKind.Wisp, 24, 50.4f, 126f, 620f, 0x4a2c78, 0x33204f, 0x6b46a0, 0x8a5ad0) { At = P(160f, 800f), Box = P(50f, 50f), To = P(109.2f, 159.6f), Land = 120f, Lift = 14f, Near = 9f, Far = 63f },
                        new ActFx(450f, ActFxKind.Flash, 1, 50.4f, 201.6f, 260f, 0xb07cf0) { At = P(0f, 130f), OnHero = true },
                    },
                },
                Hit = new FoeAct
                {
                    Tracks = new[]
                    {
                        ("wind", "0:0 90:30o 420:0"),
                        ("base", "0:0 90:-3o 420:0"),
                        ("neck", "0:0 90:-6o 260:2 420:0"),
                        ("head", "0:0 80:12o 250:-5 420:0"),
                        ("jaw", "0:0 80:-15o 300:-4 420:0"),
                        ("shake", "0:10 300:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(10f, ActFxKind.Shard, 9, 8.4f, 18.48f, 620f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(330f, 680f), Box = P(220f, 120f), Direction = -50f, Spread = 170f, Near = 45f, Far = 153f, Drop = 140f },
                    },
                },
                Fall = new FoeAct
                {
                    LengthMs = 2600f,
                    Tracks = new[]
                    {
                        ("wind", "0:0 160:30o 800:24 2600:24"),
                        ("shake", "0:12 300:0 380:0 420:7 1000:5 1100:0 1560:0 1580:12 1900:0"),
                        ("base", "0:0 160:-4o 700:-8 1000:-8 1580:4i 2600:5"),
                        ("neck", "0:0 160:-7o 700:-15 1000:-15 1580:6i 1760:4 2600:6"),
                        ("head", "0:0 160:14o 700:27 1000:27 1580:-9i 1740:-5 2600:-8"),
                        ("jaw", "0:0 160:-15o 420:-27 1000:-27 1500:-8 1640:-13 2600:-10"),
                        ("up", "0:0 1000:0 1580:-9i 1700:-7 2600:-9"),
                        ("baseY", "0:0 1000:0 1580:-62i 1700:-56 2600:-64"),
                        ("dark", "0:1 1000:1 1900:0.45 2600:0.3"),
                        ("fade", "0:1 1750:1 2550:0"),
                    },
                    Fx = new[]
                    {
                        new ActFx(380f, ActFxKind.Light, 7, 13.44f, 28.56f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(600f, 90f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(380f, ActFxKind.Light, 7, 13.44f, 28.56f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(570f, 175f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(380f, ActFxKind.Light, 7, 13.44f, 28.56f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(545f, 270f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(380f, ActFxKind.Light, 7, 13.44f, 28.56f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(530f, 362f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(380f, ActFxKind.Light, 7, 13.44f, 28.56f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(512f, 428f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(380f, ActFxKind.Light, 7, 13.44f, 28.56f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(484f, 482f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(380f, ActFxKind.Light, 7, 13.44f, 28.56f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(452f, 534f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(380f, ActFxKind.Light, 7, 13.44f, 28.56f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(386f, 575f), Box = P(40f, 60f), Direction = -90f, Spread = 120f, Near = 18f, Far = 81f },
                        new ActFx(560f, ActFxKind.Flash, 1, 50.4f, 218.4f, 420f, 0xdcb8ff) { At = P(600f, 90f) },
                        new ActFx(620f, ActFxKind.Flash, 1, 50.4f, 218.4f, 420f, 0xdcb8ff) { At = P(570f, 175f) },
                        new ActFx(680f, ActFxKind.Flash, 1, 50.4f, 218.4f, 420f, 0xdcb8ff) { At = P(545f, 270f) },
                        new ActFx(740f, ActFxKind.Flash, 1, 50.4f, 218.4f, 420f, 0xdcb8ff) { At = P(530f, 362f) },
                        new ActFx(800f, ActFxKind.Flash, 1, 50.4f, 218.4f, 420f, 0xdcb8ff) { At = P(512f, 428f) },
                        new ActFx(860f, ActFxKind.Flash, 1, 50.4f, 218.4f, 420f, 0xdcb8ff) { At = P(484f, 482f) },
                        new ActFx(920f, ActFxKind.Flash, 1, 50.4f, 218.4f, 420f, 0xdcb8ff) { At = P(452f, 534f) },
                        new ActFx(980f, ActFxKind.Flash, 1, 50.4f, 218.4f, 420f, 0xdcb8ff) { At = P(386f, 575f) },
                        new ActFx(1000f, ActFxKind.Shard, 5, 10.08f, 25.2f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(600f, 90f), Box = P(40f, 50f), Direction = -60f, Spread = 200f, Near = 54f, Far = 198f, Drop = 300f },
                        new ActFx(1050f, ActFxKind.Shard, 5, 10.08f, 25.2f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(570f, 175f), Box = P(40f, 50f), Direction = -60f, Spread = 200f, Near = 54f, Far = 198f, Drop = 300f },
                        new ActFx(1100f, ActFxKind.Shard, 5, 10.08f, 25.2f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(545f, 270f), Box = P(40f, 50f), Direction = -60f, Spread = 200f, Near = 54f, Far = 198f, Drop = 300f },
                        new ActFx(1150f, ActFxKind.Shard, 5, 10.08f, 25.2f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(530f, 362f), Box = P(40f, 50f), Direction = -60f, Spread = 200f, Near = 54f, Far = 198f, Drop = 300f },
                        new ActFx(1200f, ActFxKind.Shard, 5, 10.08f, 25.2f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(512f, 428f), Box = P(40f, 50f), Direction = -60f, Spread = 200f, Near = 54f, Far = 198f, Drop = 300f },
                        new ActFx(1250f, ActFxKind.Shard, 5, 10.08f, 25.2f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(484f, 482f), Box = P(40f, 50f), Direction = -60f, Spread = 200f, Near = 54f, Far = 198f, Drop = 300f },
                        new ActFx(1300f, ActFxKind.Shard, 5, 10.08f, 25.2f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(452f, 534f), Box = P(40f, 50f), Direction = -60f, Spread = 200f, Near = 54f, Far = 198f, Drop = 300f },
                        new ActFx(1350f, ActFxKind.Shard, 5, 10.08f, 25.2f, 900f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(386f, 575f), Box = P(40f, 50f), Direction = -60f, Spread = 200f, Near = 54f, Far = 198f, Drop = 300f },
                        new ActFx(1570f, ActFxKind.Ring, 1, 100.8f, 756f, 800f, 0xb07cf0) { At = P(290f, 935f), Flat = 0.2f },
                        new ActFx(1570f, ActFxKind.Wisp, 30, 58.8f, 168f, 1000f, 0x4c6a68, 0x33504e) { At = P(300f, 930f), Box = P(520f, 20f), Direction = -90f, Spread = 170f, Near = 27f, Far = 171f },
                        new ActFx(1700f, ActFxKind.Wisp, 40, 67.2f, 184.8f, 1200f, 0x4a2c78, 0x33204f, 0x6b46a0) { At = P(480f, 600f), Box = P(620f, 700f), Direction = -90f, Spread = 70f, Near = 36f, Far = 198f },
                        new ActFx(1700f, ActFxKind.Light, 50, 11.76f, 30.24f, 1300f, 0xb07cf0, 0x7a48c8, 0xdcb8ff) { At = P(460f, 560f), Box = P(600f, 760f), Direction = -90f, Spread = 50f, Near = 54f, Far = 288f },
                    },
                },
            },
        };

        public static IReadOnlyCollection<string> Ids
        {
            get
            {
                var ids = new List<string>(ByArtId.Keys);
                ids.AddRange(SecondLayer.Keys);
                return ids;
            }
        }

        /// <summary>The acts of `artId`, or null: it then moves as EnemyBody moves every enemy.</summary>
        public static FoeActs Of(string artId) => !string.IsNullOrEmpty(artId) && (ByArtId.TryGetValue(artId, out FoeActs acts) || SecondLayer.TryGetValue(artId, out acts)) ? acts : null;

        private static SwayPoint P(float x, float y) => new SwayPoint(x, y);
    }
}
