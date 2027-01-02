// The panel that exchanges a boss's 証 (Trial.Bridge.ProofExchange holds its words and its parts): any scene of the base
// draws it in the box it lends. The first press chooses, the second on the same choice exchanges.
using System;
using System.Collections.Generic;
using System.Linq;
using InheritanceCore;
using TMPro;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;
using PCss = Trial.Bridge.ProofExchange.Css;

namespace Trial.Meta
{
    internal static class ProofExchangePanel
    {
        /// <summary>Draws the panel into <paramref name="b"/>; null when the explorer holds no 証. With no <paramref name="exchange"/> it only shows.</summary>
        public static RectTransform Draw(RectTransform parent, TableBox b, Lineage lineage, Action<string, ProofUse> exchange, MetaSound sound)
        {
            ProofExchange view = ProofExchange.Of(lineage);
            if (view == null) return null;
            TableBox title = ProofExchange.Title(b.W), note = ProofExchange.Note(b.W);
            bool open = view.Options.Count > 0 && exchange != null;
            float h = open ? b.H : note.Bottom + ProofExchange.PadY;
            RectTransform root = BoxGraphic.Make(parent, DepartGate.Css.Box, b.X, b.Y, b.W, h, "ocbg-meta-proof").rectTransform;
            PathGraphic icon = PathGraphic.Icon(root, "seal", ProofExchange.Icon, DsTokens.Amber);
            Ui.Place(icon.rectTransform, ProofExchange.PadX, title.Y + (title.H - ProofExchange.Icon) / 2f);
            Label.Make(root, view.Heading, MetaStyle.Text(PCss.Title), title.X, title.Y, title.W, null, "title");
            TMP_Text words = Label.Make(root, view.NoteText, MetaStyle.Text(PCss.Note), note.X, note.Y, note.W, null, "note");
            if (!open) return root;

            var buttons = new List<DepartureScene.DepButton>();
            int chosen = -1;
            for (int i = 0; i < view.Options.Count; i++)
            {
                int index = i;
                ProofOption o = view.Options[i];
                TableBox c = ProofExchange.Choice(b.W, i, view.Options.Count);
                DepartureScene.DepButton btn = new DepartureScene.DepButton(root, "ocbg-meta-proof-choice", PCss.Choice, focusable: false)
                    .OnHover(PCss.ChoiceHover)
                    .OnClass("is-chosen", PCss.ChoiceChosen)
                    .Done();
                btn.Node.Place(c.X, c.Y, c.W, c.H);
                float top = (c.H - ProofExchange.LabelLine - ProofExchange.ChangeLine) / 2f, w = c.W - 2f * ProofExchange.ChoicePadX;
                TextStyle labelS = MetaStyle.Text(PCss.ChoiceLabel), changeS = MetaStyle.Text(PCss.ChoiceChange);
                labelS.Align = TextAlign.Center;
                changeS.Align = TextAlign.Center;
                Label.Make(btn.Root, o.Label, labelS, ProofExchange.ChoicePadX, top, w, null, "label");
                Label.Make(btn.Root, o.Change, changeS, ProofExchange.ChoicePadX, top + ProofExchange.LabelLine, w, null, "change");
                btn.OnClick = () =>
                {
                    if (chosen == index)
                    {
                        exchange(view.BossId, o.Use);
                        return;
                    }
                    chosen = index;
                    sound?.Play("uiClick");
                    for (int k = 0; k < buttons.Count; k++) buttons[k].Toggle("is-chosen", k == index);
                    Label.SetText(words, o.Ask);
                };
                buttons.Add(btn);
            }
            return root;
        }
    }
}
