// The cards of a life that fights with techniques (command_battle_v1 §6, §6.1): what a won fight gives, one of two, and the
// 派生技 a rest teaches. The words of the prototype's rest page (command-battle/game: game.js prep). The rules are the
// expedition's (Reward, TakeShards, TakeItem, LearnChain); the card's parts are the ones of ExploreScene.Results.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Depiction.Bridge;
using Exploration;
using Exploration.Bridge;
using TMPro;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Explore
{
    public sealed partial class ExploreScene
    {
        private const float TechPicture = 64f, TechPadX = 16f, TechPadY = 12f, TechGap = 10f, TechColumnGap = 24f;

        /// <summary>Over this many, the choices stand in two columns.</summary>
        private const int TechColumn = 4;

        private sealed class TechniqueChoice
        {
            public string Picture, Name = "", Text = "";
            public bool Off;

            public RectTransform El;
            public BoxGraphic Box;
            public bool Hover, Focus;
        }

        /// <summary>The choices of a card: a picture, a name and what it gives. One that is Off is shown and cannot be chosen.</summary>
        private ResultsBlock TechChoices(RectTransform plate, float innerW, IReadOnlyList<TechniqueChoice> choices, Func<int> chosen, Action<int> select, Rgba ink)
        {
            RectTransform body = Ui.Div(plate, "ocbg-explore-tech-choices");
            int columns = choices.Count > TechColumn ? 2 : 1, rows = (choices.Count + columns - 1) / columns;
            float w = (innerW - (columns - 1) * TechColumnGap) / columns, bottom = 0f;
            TextStyle name = ResFont(ResTrainRowCss + ResTrainRowStrongCss, ink), text = ResFont(ResSidePCss, ink);
            text.RichText = true;
            for (int c = 0; c < columns; c++)
            {
                float y = 0f;
                for (int i = c * rows; i < Math.Min(choices.Count, (c + 1) * rows); i++)
                {
                    TechniqueChoice choice = choices[i];
                    int at = i;
                    float tx = TechPadX + (choice.Picture == null ? 0f : TechPicture + 16f), tw = w - tx - TechPadX;
                    choice.El = Ui.Div(body, "ocbg-explore-tech-choice");
                    choice.Box = BoxGraphic.On(choice.El, ResTrainRowCss);
                    TMP_Text n = Label.Make(choice.El, choice.Name, name, tx, 0f, tw, null, "name"), t = Label.Make(choice.El, choice.Text, text, tx, 0f, tw, null, "text");
                    float nh = ResCssHeight(n, name, false), th = ResCssHeight(t, text, false);
                    float h = Math.Max(choice.Picture == null ? 0f : TechPicture, nh + th) + 2f * TechPadY;
                    Ui.Place(n.rectTransform, tx, (h - nh - th) / 2f);
                    Ui.Place(t.rectTransform, tx, (h - nh - th) / 2f + nh);
                    if (choice.Picture != null && !ItemPicture.Make(choice.El, choice.Picture, TechPadX, (h - TechPicture) / 2f, TechPicture))
                        Ui.Place(ExploreIcons.Ico(choice.El, "seal", TechPicture / 2f, ink).rectTransform, TechPadX + TechPicture / 4f, (h - TechPicture / 2f) / 2f);
                    UiNode node = UiNode.Of(choice.El);
                    node.Place(c * (w + TechColumnGap), y, w, h);
                    y += h + TechGap;
                    if (choice.Off)
                    {
                        node.Opacity = .5f;
                        continue;
                    }
                    ClickArea area = ClickArea.On(choice.Box);
                    area.Click += _ => select(at);
                    area.HoverChanged += on =>
                    {
                        choice.Hover = on;
                        TechRestyle(choices, chosen());
                    };
                    AddFocus(choice.El, () => select(at), on =>
                    {
                        choice.Focus = on;
                        TechRestyle(choices, chosen());
                    }, null, null);
                }
                bottom = Math.Max(bottom, y - TechGap);
            }
            UiNode.Of(body).Place(0f, 0f, innerW, bottom);
            return new ResultsBlock { El = body, H = bottom };
        }

        private static void TechRestyle(IReadOnlyList<TechniqueChoice> choices, int chosen)
        {
            for (int i = 0; i < choices.Count; i++)
                choices[i].Box.SetCss(ResTrainRowCss + (choices[i].Hover || choices[i].Focus ? ResTrainRowHoverCss : "") + (i == chosen ? ResTrainRowChosenCss : ""));
        }

        /// <summary>The next choice that may be chosen, from <paramref name="at"/> (−1: none yet) by one step.</summary>
        private static int TechNext(IReadOnlyList<TechniqueChoice> choices, int at, int step)
        {
            int next = at < 0 && step < 0 ? 0 : at;
            for (int k = 0; k < choices.Count; k++)
            {
                next = (next + step + choices.Count) % choices.Count;
                if (!choices[next].Off) return next;
            }
            return at;
        }

        private static int TechStep(KeyEvent e) =>
            e.Key == "ArrowUp" || e.Key == "ArrowLeft" ? -1 : e.Key == "ArrowDown" || e.Key == "ArrowRight" ? 1 : 0;

        /// <summary>A won fight's reward: 石板のかけら or the item, with what the journal learned under it.</summary>
        private ResultsBlock TechReward(RectTransform plate, float innerW, IReadOnlyList<TechniqueChoice> choices, Func<int> chosen, Action<int> select, Rgba ink)
        {
            RectTransform body = Ui.Div(plate, "ocbg-explore-tech-reward");
            ResultsBlock head = ResTextBlock(body, innerW, "h3", Expedition.Reward.Both ? ExploreText.TechTakeBoth : ExploreText.TechPickOne, ResFont(ResMainH3Css, ink), false, true);
            ResultsBlock list = TechChoices(body, innerW, choices, chosen, select, ink);
            UiNode.Of(list.El).Place(0f, head.H + 10f);
            float h = head.H + 10f + list.H;
            UiNode.Of(body).Place(0f, 0f, innerW, h);
            return new ResultsBlock { El = body, H = h };
        }

        private List<TechniqueChoice> RewardChoices()
        {
            CommandReward reward = Expedition.Reward;
            return new List<TechniqueChoice>
            {
                new TechniqueChoice
                {
                    Picture = ItemArt.Shard, Name = ExploreText.Shards(reward.Shards), Text = ExploreText.ShardsNote(Expedition.TechniqueRecord.Shards),
                },
                new TechniqueChoice
                {
                    Picture = reward.ItemId, Name = ExplorationText.ItemName(reward.ItemId), Off = !reward.Both && !Expedition.CanTakeItem,
                    Text = reward.Both || Expedition.CanTakeItem ? ExplorationText.ItemNote(reward.ItemId) : ExploreText.ItemNoRoom,
                },
            };
        }

        /// <summary>
        /// TrainingFlow for a life that fights with techniques: a 派生技 that came out often enough becomes a basic technique.
        /// Resolves as TrainingFlow does; with none ready there is nothing to ask and a descent goes on.
        /// </summary>
        private Promise<string> LearnFlow(bool descend)
        {
            var src = new PromiseSource<string>();
            List<TechniqueEntry> ready = CommandGrowth.Ready(Expedition.TechniqueRecord).Select(TechniquePrep.Entry).ToList();
            if (ready.Count == 0 || Session.State.TrainingMarks <= 0)
            {
                if (Session.TrainingWaiting) Session.PutOffTraining();
                src.Resolve(descend ? "descend" : "later");
                return src.Promise;
            }
            List<TechniqueChoice> choices = ready.Select(t => new TechniqueChoice { Name = t.Name, Text = Regex.Replace(t.Text, "間合い [0-9〜]+$", "<nobr>$0</nobr>") }).ToList();
            int chosen = -1;
            bool closed = false;
            OcbgButton learn = null;
            Rgba ink = ExploreStyle.WashiInk;

            void Done(string how)
            {
                if (closed) return;
                closed = true;
                string said = null;
                if (how == "train" && Expedition.LearnChain(ready[chosen].Id))
                {
                    how = "trained";
                    said = ExploreText.Learnt(ready[chosen].Name);
                    Sfx("cardAdded");
                }
                else
                {
                    if (how == "train") how = "later";
                    Sfx("uiCancel");
                    if (Session.TrainingWaiting) Session.PutOffTraining();
                }
                Persist();
                ClosePlate();
                Render();
                if (said != null) NoteBanner(ExploreText.LearntKicker, said, "Rest");
                Timeout(Dur(240), () => src.TryResolve(how));
            }

            void Select(int i)
            {
                chosen = i;
                TechRestyle(choices, i);
                learn.Disabled = false;
                Sfx("rewardPick");
            }

            string later = descend ? ExploreText.LearnDiscard : ExploreText.TrainLater;
            string put = descend ? "descend" : "later";
            RectTransform el = OpenPlate(new PlateOpts
            {
                Cls = "is-washi is-result is-compact",
                W = choices.Count > TechColumn ? ResWide : ResCompact,
                Ht = null,
                Kind = ExploreStyle.PlateTrain,
                Legend = new[] { LegendEntry.Of("↑↓", ExploreText.KeySelect), LegendEntry.Of(ExploreText.KeyEnter, ExploreText.LearnTechnique), LegendEntry.Of("Esc", descend ? ExploreText.TrainStay : later) },
                Keys = e =>
                {
                    int step = TechStep(e);
                    if (step != 0) Select(TechNext(choices, chosen, step));
                    else if (e.Key == "Enter") { if (chosen >= 0) Done("train"); }
                    else if (e.Key == "Escape") Done("later");
                    else return false;
                    return true;
                },
            });
            float innerW = ResInnerW(choices.Count > TechColumn ? ResWide : ResCompact);
            var blocks = new List<ResultsBlock>
            {
                ResHead(el, innerW, ExploreText.LearnTitle, false, ink),
                ResTextBlock(el, innerW, "lead", ExploreText.LearnLead, ResFont(ResSidePCss, ink), false, true),
                TechChoices(el, innerW, choices, () => chosen, Select, ink),
            };
            RectTransform row = Ui.Div(el, "ocbg-explore-plate-buttons");
            OcbgButton skip = ResPlateButton(row, later, false, false, true, () => Done(put));
            learn = ResPlateButton(row, ExploreText.LearnTechnique, true, false, true, () => Done("train"));
            learn.Disabled = true;
            blocks.Add(ResLayButtons(row, innerW, 18f, null, 0f, skip, learn));
            ResLayAutoPlate(el, blocks);
            return src.Promise;
        }
    }
}
