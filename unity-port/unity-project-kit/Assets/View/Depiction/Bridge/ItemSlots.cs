// The consumables carried into a battle as the screen shows them (battle_core_v4 §9.2, battle-visual-v1 §4.7.1): the words and
// whether a click uses it, read from the core so that the View asks no rule itself.
using System;
using System.Collections.Generic;
using BattleCore;

namespace Depiction.Bridge
{
    /// <summary>One slot: the item, whether a click uses it now, and the word that says why not.</summary>
    public sealed class ItemSlot
    {
        public int Index;
        public string Id = "";
        public string Name = "";
        public string Line = "";
        /// <summary>Why it is not used now; empty when it can be, and while the screen is not asking the player.</summary>
        public string Why = "";
        public bool Usable;
        /// <summary>A move: the ways open to it (the click opens the arrows).</summary>
        public bool Moves, Back, Forward;
    }

    public static class ItemSlots
    {
        public const string OnTheMap = "探索の地図で使う品です。";
        public const string NothingNow = "いま使っても何も変わりません。";

        /// <param name="asking">The screen waits for the player and takes input now.</param>
        public static IReadOnlyList<ItemSlot> Of(ITrialSource source, bool asking)
        {
            var slots = new List<ItemSlot>();
            IReadOnlyList<BattleItem> items = source?.State?.Items ?? Array.Empty<BattleItem>();
            bool ask = asking && source != null && source.WaitingForPlayer;
            for (int i = 0; i < items.Count; i++)
            {
                BattleItem item = items[i];
                bool moves = item.Kind == BattleItemKind.Move;
                ItemRefusal forward = ask ? TurnLoop.CanUseItem(source.State, i, 1) : ItemRefusal.NotPlayerTurn;
                ItemRefusal back = moves && ask ? TurnLoop.CanUseItem(source.State, i, -1) : forward;
                bool usable = forward == ItemRefusal.None || back == ItemRefusal.None;
                slots.Add(new ItemSlot
                {
                    Index = i, Id = item.Id, Name = item.Name, Line = item.Line, Usable = usable,
                    Moves = moves, Back = moves && back == ItemRefusal.None, Forward = moves && forward == ItemRefusal.None,
                    Why = item.Kind == BattleItemKind.None ? OnTheMap : !usable && forward == ItemRefusal.NoEffect ? NothingNow : "",
                });
            }
            return slots;
        }
    }
}
