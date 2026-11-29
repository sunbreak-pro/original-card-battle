using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Trial.Geometry.Tests
{
    // #792: BoxMesh.Build's output pinned bit for bit (every vertex position and colour, every index, in order) over
    // boxes of every kind the screens draw: outer shadows (blurred, hard, spread, offset), inset shadows, backgrounds,
    // borders (solid, dashed, dotted, double, mixed) and outlines. The hashes were taken before the outer shadow was
    // rewritten to mesh without garbage; a change of any bit of the output changes a hash.
    public class BoxMeshGoldenTests
    {
        private const string Face = "background: var(--panel-solid); border: 2px solid var(--steel); border-radius: var(--radius-panel); box-shadow: var(--shadow-card);";

        // the beckon's glow at a few points of its cycle (0 0 18px 2px amber 38 % at the peak)
        private static string Glow(float u) =>
            "border-radius: var(--radius-panel); box-shadow: 0 0 " + F(18f * u) + "px " + F(2f * u) + "px rgba(232,168,76," + F(0.38f * u) + ");";

        private static string F(float v) => v.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

        private static readonly (string name, string css, float w, float h, float feather)[] Cases =
        {
            ("glow 0.02", Glow(0.02f), 88f, 88f, 1f),
            ("glow 0.13", Glow(0.13f), 88f, 88f, 1f),
            ("glow 0.5", Glow(0.5f), 88f, 88f, 1f),
            ("glow 0.77", Glow(0.77f), 88f, 88f, 1f),
            ("glow 1", Glow(1f), 88f, 88f, 1f),
            ("glow 0.5 small", Glow(0.5f), 54f, 54f, 1f),
            ("glow chamber", "border-radius: 58% 42% 55% 45% / 50% 60% 40% 50%; box-shadow: 0 0 9px 1px rgba(232,168,76,.19);", 170f, 104f, 1f),
            ("glow chamber small", "border-radius: 42% 58% 45% 55% / 60% 50% 50% 40%; box-shadow: 0 0 16px 1.8px rgba(232,168,76,.34);", 88f, 54f, 1f),
            ("face reachable", Face + " border-color: var(--amber);", 88f, 88f, 1f),
            ("face current", Face + " border: 3px solid var(--amber); box-shadow: var(--shadow-card), var(--shadow-reach);", 88f, 88f, 1f),
            ("face jump", Face + " border: 2px dashed var(--amber); box-shadow: var(--shadow-reach);", 88f, 88f, 1f),
            ("face far boss", Face + " border: 2px dashed var(--steel); background: color-mix(in srgb, var(--panel-solid) 72%, transparent); box-shadow: none; outline: 2px dashed var(--boss); outline-offset: 4px;", 88f, 88f, 1f),
            ("face hover feather", Face + " border-color: var(--amber); box-shadow: var(--shadow-card), 0 0 9px 1px rgba(232,168,76,.19);", 88f, 88f, 1f / 1.04f),
            ("face half feather", Face + " border: 3px solid var(--amber); box-shadow: var(--shadow-card), var(--shadow-reach);", 88f, 88f, 0.5f),
            ("face no feather", Face + " border: 2px dashed var(--amber); box-shadow: var(--shadow-reach);", 88f, 88f, 0f),
            ("face resolved", Face + " border: 1px solid var(--rule);", 72f, 72f, 1f),
            ("face both layers", Face + " box-shadow: var(--shadow-card), 0 0 9px 1px rgba(232,168,76,.19);", 88f, 88f, 1f),
            ("card lit", "border-radius: var(--radius-panel); background: var(--card); box-shadow: var(--shadow-card), var(--shadow-lamp);", 216f, 304f, 1f),
            ("tile reach", "border-radius: var(--radius-panel); background: linear-gradient(rgba(232,168,76,.55), rgba(232,168,76,.18)); box-shadow: var(--shadow-reach);", 120f, 40f, 1f),
            ("stamp spread", "border-radius: 50%; background: var(--panel-solid); box-shadow: 0 0 0 11px color-mix(in srgb, var(--amber) 35%, transparent);", 60f, 60f, 1f),
            ("pip zero", "border-radius: 50%; background: var(--amber); box-shadow: 0 0 0 0 rgba(255,216,154,.9);", 20f, 20f, 1f),
            ("offset negative spread", "border-radius: 8px; background: #222; box-shadow: 4px 6px 10px -2px rgba(0,0,0,.6), -3px -2px 0 1px rgba(255,0,0,.5);", 100f, 60f, 1f),
            ("sharp blurred", "background: #333; box-shadow: 0 2px 6px rgba(0,0,0,.8);", 40f, 30f, 1f),
            ("thin box", "border-radius: 2px; box-shadow: 0 0 12px rgba(0,0,0,.5);", 200f, 3f, 1f),
            ("inset blurred", "border: 2px solid #555; border-radius: 10px; background: #111; box-shadow: inset 0 0 12px rgba(0,0,0,.7), 0 0 6px rgba(255,255,255,.2);", 120f, 80f, 1f),
            ("inset hard bar", "border-radius: 4px; background: #111; box-shadow: inset 3px 0 0 var(--amber);", 80f, 40f, 1f),
            ("double border", "border: 6px double var(--ink); border-radius: 12px; background: radial-gradient(circle at 30% 30%, #fff, #000);", 90f, 70f, 1f),
            ("dotted border", "border: 3px dotted var(--amber); border-radius: 50%;", 40f, 40f, 1f),
            ("mixed sides", "border-top: 3px solid red; border-left: 1px dashed blue; border-bottom: 2px dotted green; background: linear-gradient(90deg, #f00, #00f);", 80f, 50f, 1f),
            ("outline round", "border-radius: 6px; background: var(--panel); outline: 2px solid var(--wick); outline-offset: 2px;", 160f, 48f, 1f),
        };

        private static ulong Hash(MeshBuilder mb)
        {
            ulong h = 14695981039346656037UL;
            void Mix(int v)
            {
                unchecked
                {
                    for (int b = 0; b < 4; b++) { h ^= (byte)(v >> (8 * b)); h *= 1099511628211UL; }
                }
            }
            void MixF(float f) => Mix(BitConverter.SingleToInt32Bits(f));
            Mix(mb.VertexCount);
            Mix(mb.Idx.Count);
            for (int i = 0; i < mb.VertexCount; i++)
            {
                MixF(mb.Pos[i].X); MixF(mb.Pos[i].Y);
                MixF(mb.Col[i].R); MixF(mb.Col[i].G); MixF(mb.Col[i].B); MixF(mb.Col[i].A);
            }
            foreach (int i in mb.Idx) Mix(i);
            return h;
        }

        private static MeshBuilder Build((string name, string css, float w, float h, float feather) c, MeshBuilder mb = null)
        {
            mb = mb ?? new MeshBuilder();
            BoxMesh.Build(new RectF(0f, 0f, c.w, c.h), Css.Box(c.css), c.feather, mb);
            return mb;
        }

        [Test, Explicit("prints the hashes to pin")]
        public void PrintHashes()
        {
            foreach (var c in Cases)
            {
                MeshBuilder mb = Build(c);
                TestContext.Out.WriteLine("            [\"" + c.name + "\"] = 0x" + Hash(mb).ToString("X16") + "UL, // " + mb.VertexCount + " vertices");
            }
        }

        private static readonly Dictionary<string, ulong> Pinned = new Dictionary<string, ulong>
        {
            ["glow 0.02"] = 0x02CFCCEF0DD95BFAUL, // 2383 vertices
            ["glow 0.13"] = 0x6788720CFF932FB6UL, // 2384 vertices
            ["glow 0.5"] = 0xBF7C5499E392384AUL, // 2838 vertices
            ["glow 0.77"] = 0x690022D5FCA0A65CUL, // 3107 vertices
            ["glow 1"] = 0x798F00CB222015E7UL, // 3336 vertices
            ["glow 0.5 small"] = 0x8B70A86A83992A5EUL, // 2838 vertices
            ["glow chamber"] = 0x19BD60C4B4072638UL, // 2929 vertices
            ["glow chamber small"] = 0x3048944A1834B8F4UL, // 2597 vertices
            ["face reachable"] = 0xA97EC21163BEC3E4UL, // 3333 vertices
            ["face current"] = 0xD2C024DCBCB9BDA0UL, // 5928 vertices
            ["face jump"] = 0x0CE63E43C01505D8UL, // 4783 vertices
            ["face far boss"] = 0x9046115F7EAB6827UL, // 4528 vertices
            ["face hover feather"] = 0x60C5C0BA9DD84A48UL, // 6171 vertices
            ["face half feather"] = 0x3920EAFF1B6C5B6CUL, // 5928 vertices
            ["face no feather"] = 0xF9C4ADFAC8CE2A26UL, // 2891 vertices
            ["face resolved"] = 0xC9CDE4805A646C7DUL, // 3213 vertices
            ["face both layers"] = 0x94408BB229E2A392UL, // 6171 vertices
            ["card lit"] = 0x3A414119EE8CBE4DUL, // 6880 vertices
            ["tile reach"] = 0x0A6B725AF0FA9180UL, // 2529 vertices
            ["stamp spread"] = 0x0EA35F477F502A56UL, // 384 vertices
            ["pip zero"] = 0x88C435C3B959684DUL, // 80 vertices
            ["offset negative spread"] = 0x731CD404E2F8362BUL, // 2751 vertices
            ["sharp blurred"] = 0x0B2BB7894AD874FAUL, // 1963 vertices
            ["thin box"] = 0x2427EB2984254930UL, // 1642 vertices
            ["inset blurred"] = 0xA110BE2491C805FAUL, // 4503 vertices
            ["inset hard bar"] = 0xF044706429FB14C9UL, // 96 vertices
            ["double border"] = 0xD8CB7B5C0189E03BUL, // 1202 vertices
            ["dotted border"] = 0xE46F6DB921D17BF7UL, // 760 vertices
            ["mixed sides"] = 0xB5EE105192A5C7AEUL, // 1549 vertices
            ["outline round"] = 0xAE5A13D850FF295BUL, // 460 vertices
        };

        [Test]
        public void Build_MatchesThePinnedOutput()
        {
            Assert.That(Pinned.Keys, Is.EquivalentTo(Cases.Select(c => c.name)));
            foreach (var c in Cases)
                Assert.That(Hash(Build(c)), Is.EqualTo(Pinned[c.name]), c.name);
        }

        [Test]
        public void Build_IntoAReusedMesh_MatchesAFreshOne()
        {
            // a graphic clears and refills one MeshBuilder; scratch kept between builds must not leak into the output
            var reused = new MeshBuilder();
            foreach (var c in Cases.Concat(Cases.Reverse()))
            {
                reused.Clear();
                Assert.That(Hash(Build(c, reused)), Is.EqualTo(Hash(Build(c))), c.name);
            }
        }
    }
}
