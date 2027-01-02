// The consumables' slots over the end-turn plate (battle-visual-v1 §4.7.1, battle_core_v4 §9.2). A Unity addition: the JS uses no
// item in battle. A slot is the item's picture alone; a hover opens its name and effect, a click uses it, and a move's click
// opens an arrow for each way that is open. What a slot says and whether it can be used is Depiction.Bridge.ItemSlots'.
using System;
using System.Collections.Generic;
using Depiction.Bridge;
using DungeonCore;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    public sealed class HudItemRow : IHudItems
    {
        private const string SlotCss = "position: absolute; box-sizing: border-box; background: var(--panel); border: var(--stroke-rule) solid var(--steel); border-radius: var(--radius-panel);";
        /// <summary>In the painted frame the altar's hollow is the ground; the thin edge stays, so an empty slot still reads as a place.</summary>
        private const string InStoneCss = "background: transparent;";
        private const string BareCss = "background: transparent; border-color: transparent;";
        private const string LitCss = "border-color: var(--amber);";
        private const string ArrowCss = "position: absolute; box-sizing: border-box; background: var(--panel-solid); border: var(--stroke-rule) solid var(--amber); border-radius: var(--radius-panel);";
        /// <summary>In a leather frame the frame itself says it is shut; the picture all but leaves it.</summary>
        private const float StoneDim = 0.16f;
        private const float Dim = 0.45f, Empty = 0.35f, ArrowIcon = 26f;

        private sealed class Slot
        {
            public RectTransform El;
            public BoxGraphic Box;
            public ArtPlate Stone;
            public UiNode PictureNode;
            public string Id;
            public ItemSlot Item;
        }

        private readonly BattleViewEnv _env;
        private readonly HudTip _tip;
        private readonly Action<int, int> _use;
        private readonly RectTransform _root;
        private readonly ItemPlace _at;
        private readonly bool _stone;
        private readonly Slot[] _slots = new Slot[RunLoadout.ConsumableSlots];
        private readonly object _owner = new object();
        private RectTransform _arrows;
        private int _open = -1;
        private int _hover = -1;

        /// <param name="commands">In the command battle a slot is a leather frame of the pack, as in the header (Koudai-san, 2027-01-02).</param>
        public HudItemRow(BattleViewEnv env, HudTip tip, Action<int, int> use, bool commands = false)
        {
            _at = commands ? ItemPlace.CommandBattle : ItemPlace.CardBattle;
            _stone = commands;
            _env = env ?? throw new ArgumentNullException(nameof(env));
            _tip = tip;
            _use = use;
            _root = Ui.Div(env.Layer.Hud, "ocbg-battle-items", 0f, 0f, L.W, L.H);
            UiNode.Of(_root).PointerEvents = PointerEvents.None;
            if (_stone)
            {
                const float pad = ItemPlace.StripPad;
                PackArt.LayStrip(_root, _at.X - pad, _at.Y - pad, _at.Left(_slots.Length - 1) + _at.Size - _at.X + 2f * pad, _at.Size + 2f * pad, 24f);
            }
            for (int i = 0; i < _slots.Length; i++) _slots[i] = MakeSlot(i);
        }

        private string SlotRule(bool lit) => SlotCss + (_stone ? BareCss : _env.Frame != null ? InStoneCss : "") + (lit && !_stone ? LitCss : "");

        private Slot MakeSlot(int index)
        {
            RectTransform el = Ocb.El(_root, "ocbg-battle-item", SlotRule(false));
            UiNode.Of(el).Place(_at.Left(index), _at.Y, _at.Size, _at.Size);
            UiNode.Of(el).PointerEvents = PointerEvents.Auto;
            UiNode.Of(el).Opacity = _stone ? 1f : Empty;
            BattleHitTag.Mark(el);
            var slot = new Slot { El = el, Box = el.GetComponent<BoxGraphic>() };
            if (_stone) slot.Stone = ArtPlate.Make(el, PackArt.Slot(false, false), 0f, 0f, _at.Size, _at.Size, name: "stone");
            ClickArea area = ClickArea.On(el);
            area.Enter += _ => { _hover = index; ShowTip(); Light(); };
            area.Exit += _ =>
            {
                if (_hover != index) return;
                _hover = -1;
                _tip.Hide(_owner);
                Light();
            };
            area.Click += _ => Press(index);
            return slot;
        }

        public void SetItems(IReadOnlyList<ItemSlot> items)
        {
            if (!_root) return;
            CloseArrows();
            for (int i = 0; i < _slots.Length; i++)
            {
                Slot s = _slots[i];
                s.Item = items != null && i < items.Count ? items[i] : null;
                string id = s.Item?.Id;
                if (s.Id != id)
                {
                    if (s.PictureNode) Ui.Remove(s.PictureNode.GetComponent<RectTransform>());
                    s.PictureNode = null;
                    s.Id = id;
                    if (id != null) s.PictureNode = UiNode.Of(MakePicture(s.El, id));
                }
                UiNode.Of(s.El).Opacity = s.Item == null && !_stone ? Empty : 1f;
                if (s.PictureNode) s.PictureNode.Opacity = s.Item.Usable ? 1f : _stone ? StoneDim : Dim;
            }
            Light();
            if (_hover >= 0) ShowTip();
        }

        private RectTransform MakePicture(RectTransform slot, string id)
        {
            float at = (_at.Size - _at.Picture) / 2f;
            RectTransform art = ItemPicture.Make(slot, id, at, at, _at.Picture);
            if (art) return art;
            float line = _at.Picture * 0.7f;
            RectTransform icon = PathGraphic.Icon(slot, ExploreIcons.Get(ExploreIcons.ItemIcon(id)), line, DsTokens.Ink).rectTransform;
            Ui.Place(icon, (_at.Size - line) / 2f, (_at.Size - line) / 2f);
            return icon;
        }

        private void Press(int index)
        {
            ItemSlot item = _slots[index].Item;
            if (item == null) return;
            if (!item.Moves || !item.Usable)
            {
                _use?.Invoke(index, 1);
                return;
            }
            bool wasOpen = _open == index;
            CloseArrows();
            if (!wasOpen) OpenArrows(index, item);
            Light();
            ShowTip();
        }

        private void OpenArrows(int index, ItemSlot item)
        {
            _open = index;
            _arrows = Ui.Div(_root, "ocbg-battle-item-arrows", 0f, 0f, L.W, L.H);
            UiNode.Of(_arrows).PointerEvents = PointerEvents.None;
            if (item.Back) Arrow(index, -1, "back");
            if (item.Forward) Arrow(index, 1, "forward");
        }

        private void Arrow(int index, int dir, string icon)
        {
            RectTransform el = Ocb.El(_arrows, "ocbg-battle-item-arrow", ArrowCss);
            UiNode.Of(el).Place(_at.ArrowLeft(index, dir), _at.ArrowTop, ItemPlace.ArrowW, ItemPlace.ArrowH);
            UiNode.Of(el).PointerEvents = PointerEvents.Auto;
            PathGraphic g = Ocb.Icon(el, icon, ArrowIcon, DsTokens.Amber);
            if (g) Ui.Place(g.rectTransform, (ItemPlace.ArrowW - ArrowIcon) / 2f, (ItemPlace.ArrowH - ArrowIcon) / 2f);
            BattleHitTag.Mark(el);
            ClickArea.On(el).Click += _ => _use?.Invoke(index, dir);
        }

        private void CloseArrows()
        {
            _open = -1;
            if (_arrows) Ui.Remove(_arrows);
            _arrows = null;
        }

        private void Light()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                Slot s = _slots[i];
                bool lit = s.Item != null && s.Item.Usable && (_hover == i || _open == i);
                if (s.Box) s.Box.SetCss(SlotRule(lit));
                if (s.Stone) s.Stone.Art = PackArt.Slot(lit, s.Item != null && s.Item.Usable);
            }
        }

        private void ShowTip()
        {
            _tip.Hide(_owner);
            ItemSlot item = _hover >= 0 ? _slots[_hover].Item : null;
            if (item == null || _env.Grabbing || _tip.Pinned) return;
            if (_stone)
            {
                var slot = new StageBox(_at.Left(_hover), _open >= 0 ? _at.ArrowTop : _at.Y, _at.Size, _at.Size);
                RectTransform slab = CommandPanel.Item(_env.Layer.Over, item.Name, item.Line, item.Why, slot);
                _tip.Show(slab, _ => { if (_open >= 0) UiNode.Of(slab).Y -= CommandLayout.SlabFoot - _at.ArrowTop + ItemPlace.TipGap; }, _owner);
                return;
            }
            var tip = new HudDetailTip(_env.Layer.Over, ItemPlace.TipW, "ocbg-battle-itemtip");
            tip.Title(item.Name);
            var rows = new List<string> { HudDetailTip.Esc(item.Line) };
            if (item.Why.Length > 0) rows.Add(HudDetailTip.Esc(item.Why));
            float foot = (_open >= 0 ? _at.ArrowTop : _at.Y) - ItemPlace.TipGap;
            _tip.Show(tip.Finish(rows), n => UiNode.Of(n).Place(_at.TipX, foot - UiNode.Of(n).H), _owner);
        }

        public void Destroy()
        {
            _tip.Hide(_owner);
            if (_root) Ui.Remove(_root);
        }
    }
}
