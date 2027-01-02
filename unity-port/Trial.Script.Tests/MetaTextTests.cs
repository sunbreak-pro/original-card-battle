using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Trial.Script.Tests
{
    /// <summary>
    /// MetaText against the JS text.js, byte for byte: every string and list member, every function (by name), and a
    /// sample call of each function (JsMetaText holds what node printed for them).
    /// </summary>
    public class MetaTextTests
    {
        private static IEnumerable<string> CSharpStrings() =>
            typeof(MetaText).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.FieldType == typeof(string))
                .Select(f => f.Name);

        // Where the C# text departs from text.js on purpose (TRIAL-PORT.md "Where this port departs from the JS"). The JS
        // lives on the trial's own branch, outside this repo's main, so these strings cannot follow it there.
        // #906: the stance example named 岩の構え, a card the v4.11 table dropped.
        private static readonly Dictionary<string, string> UnityDepartures = new Dictionary<string, string>
        {
            ["StanceTermText"] = "置くと戦闘のあいだ効き続ける札の属性（水の構え・鉄壁の構え など）。上の「構え」の規則とは別",
        };

        // Texts the JS has no place for: the command battle's settings (command_battle_v1), which the trial never had.
        private static readonly string[] UnityAdded = { "Lineage", "LineageCards", "LineageNote", "LineWaits", "LineWaitsOn", "LineWaitsOff" };

        // The JS lists the C# leaves out on purpose (TRIAL-PORT.md, same section). JsMetaText is generated from the JS, so
        // the list stays there. #1089: the title no longer writes the vertical tagline, so nothing would read it.
        private static readonly HashSet<string> UnityDroppedLists = new HashSet<string> { "TaglineLines" };

        [Test]
        public void EveryStringMember_IsTheJs()
        {
            foreach (var pair in JsMetaText.Strings)
            {
                FieldInfo field = typeof(MetaText).GetField(pair.Key, BindingFlags.Public | BindingFlags.Static);
                Assert.That(field, Is.Not.Null, pair.Key);
                if (UnityDepartures.ContainsKey(pair.Key)) continue;
                Assert.That(field.GetValue(null), Is.EqualTo(pair.Value), pair.Key);
            }
            Assert.That(CSharpStrings(), Is.EquivalentTo(JsMetaText.Strings.Keys.Concat(UnityAdded)), "no string the JS lacks but the listed ones");
        }

        [Test]
        public void EveryDeparture_HoldsItsOwnText_AndStillDiffersFromTheJs()
        {
            foreach (var pair in UnityDepartures)
            {
                FieldInfo field = typeof(MetaText).GetField(pair.Key, BindingFlags.Public | BindingFlags.Static);
                Assert.That(field, Is.Not.Null, pair.Key);
                Assert.That(field.GetValue(null), Is.EqualTo(pair.Value), pair.Key);
                // When text.js catches up and JsMetaText is regenerated, the departure is no longer one: drop it.
                Assert.That(JsMetaText.Strings[pair.Key], Is.Not.EqualTo(pair.Value), pair.Key + " is the JS again");
            }
        }

        [Test]
        public void EveryListMember_IsTheJs()
        {
            foreach (var pair in JsMetaText.Lists)
            {
                PropertyInfo property = typeof(MetaText).GetProperty(pair.Key, BindingFlags.Public | BindingFlags.Static);
                if (UnityDroppedLists.Contains(pair.Key))
                {
                    Assert.That(property, Is.Null, pair.Key + " is dropped in the C#");
                    continue;
                }
                Assert.That(property, Is.Not.Null, pair.Key);
                Assert.That((IReadOnlyList<string>)property.GetValue(null), Is.EqualTo(pair.Value), pair.Key);
            }
        }

        [Test]
        public void EveryDroppedList_IsStillInTheJs()
        {
            // When text.js drops it too and JsMetaText is regenerated, the entry is no longer a departure: remove it.
            foreach (string name in UnityDroppedLists) Assert.That(JsMetaText.Lists.ContainsKey(name), Is.True, name);
        }

        [Test]
        public void EveryFunctionMember_IsAMethod()
        {
            var methods = typeof(MetaText).GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => !m.IsSpecialName).Select(m => m.Name).Distinct().ToList();
            Assert.That(methods, Is.EquivalentTo(JsMetaText.Functions));
        }

        [Test]
        public void SampleCalls_PrintWhatTheJsPrints()
        {
            foreach (var (name, args, result) in JsMetaText.Calls)
            {
                MethodInfo method = typeof(MetaText).GetMethod(name, BindingFlags.Public | BindingFlags.Static);
                Assert.That(method, Is.Not.Null, name);
                Assert.That(method.Invoke(null, args), Is.EqualTo(result), name + "(" + string.Join(", ", args) + ")");
            }
        }

        [Test]
        public void HallKeysFor_DropsTheTraceAndListKeys_WhenNotNeeded()
        {
            Assert.That(MetaText.HallKeysFor(false, false), Is.EqualTo(MetaText.HallKeysNoTrace));
            Assert.That(MetaText.HallKeysFor(true, false), Is.EqualTo(MetaText.HallKeys));
        }

        [Test]
        public void SaveTexts_ByKind_FallBackToALife()
        {
            Assert.That(MetaText.SaveQuitOf(null), Is.EqualTo(MetaText.SaveQuit));
            Assert.That(MetaText.SaveNoteOf(null), Is.EqualTo(MetaText.SaveNote));
            Assert.That(MetaText.SaveQuitOf("lineage"), Is.EqualTo(MetaText.SaveToTitle));
        }

        [Test]
        public void Numbers_PrintWithoutCulture()
        {
            var saved = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("ar-SA");
                Assert.That(MetaText.DeckCount(1234), Is.EqualTo("デッキ: 1234 枚"));
                Assert.That(MetaText.TraceWaitsMany(-1, 2), Does.StartWith("第 -1 層"));
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = saved;
            }
        }
    }
}
