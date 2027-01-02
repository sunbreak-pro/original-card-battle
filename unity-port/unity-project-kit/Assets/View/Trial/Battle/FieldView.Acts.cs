// The enemies' own motions on the field (Depiction.EnemyActs): starting them on the beats, carrying their whole-body moves on the
// figure, and the particles they throw. An enemy without motions of its own keeps EnemyBody's (FieldView.cs).
using System;
using System.Collections.Generic;
using Depiction;
using Trial.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Battle
{
    public sealed partial class FieldView
    {
        private SoftDots _sparkDots;
        // The sparks that are a foe's own painted leaves (ActFx.Painted). One kind of enemy has such, so one picture serves the field.
        private SoftDots _sparkLeaves;
        // Over the backdrop and under every figure: the scene darkens while a boss falls (FoeActs.Night)
        private BoxGraphic _night;
        private const float NightAlpha = 0.62f;

        /// <summary>The figure's own motions; null when it has none, or wears a pose's picture now.</summary>
        private static ActPlayer ActsOf(Fig f) => f.Idle?.Acts;

        /// <summary>Stage px per px written in EnemyActs, which were chosen at the figure's filed height.</summary>
        private static float ActScale(Fig f)
        {
            float filed = FigureHeights.Of(f.ArtId);
            return filed > 0f ? f.Height / filed : 1f;
        }

        /// <summary>
        /// Lays `artId`'s cut parts over the standing picture's rect, with one flash for them all. False when the figure is not cut, or the
        /// shelf misses a part: it is then drawn whole, and only what bends the whole body moves.
        /// </summary>
        private static bool DressParts(Fig f, FoeActs acts, ArtRect r, out RawImage[] arts)
        {
            arts = null;
            string[] names = acts != null ? acts.PartNames() : Array.Empty<string>();
            Sprite[] sprites = names.Length > 0 ? FigureArtShelf.PartsOf(f.ArtId, names.Length) : null;
            if (sprites == null) return false;
            arts = new RawImage[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                ArtRect at = r;
                if (acts.Puppet != null)
                {
                    PuppetPart p = acts.Puppet.Parts[i];
                    float k = r.W / acts.Puppet.ArtWidth;
                    at = new ArtRect(r.X + p.X * k, r.Y + p.Y * k, p.W * k, p.H * k);
                }
                arts[i] = ArtImage.Lay(f.Art, sprites[i], at.X, at.Y, at.W, at.H, 0f, 0f, 1f, 1f, "ocbg-battle-part-" + names[i]);
                ArtFilter.On(arts[i]);
                if (names[i] == FoeActs.BodyPart) f.Picture = arts[i];
            }
            // Each part fading by itself would show the one behind it.
            var reach = new ArtRect(r.X - r.W, r.Y - 0.5f * r.H, 3f * r.W, 2f * r.H);
            f.Sheet = RigSheet.Make(f.Art, arts, reach);
            f.FlashSheet = RigSheet.MakeOutline(f.FlashEl, arts, reach);
            return true;
        }

        /// <summary>A plain fill cut to `picture`'s shape, reaching (mx, my) past its rect, where a moved shape may go.</summary>
        private static RawImage LayFlash(Fig f, Sprite picture, ArtRect r, float mx, float my)
        {
            RawImage cut = ArtImage.Lay(f.FlashEl, picture, r.X, r.Y, r.W, r.H, 0f, 0f, 1f, 1f, "ocbg-battle-flash-cut");
            if (!cut) return null;
            cut.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            f.FlashFills.Add(BoxGraphic.Make(cut.rectTransform, "background: #ffffff", -mx, -my, r.W + 2f * mx, r.H + 2f * my, "ocbg-battle-flash-fill"));
            return cut;
        }

        /// <summary>Begins the figure's attack `kind` at `fromMs` of it, from where it stands.</summary>
        private void StartAttack(Fig f, float fromMs, ActKind kind = ActKind.Attack)
        {
            ActPlayer acts = ActsOf(f);
            int dir = Toward(UnitSide.Enemy);
            f.Pose = FigurePose.Act;
            f.Acting = true;
            f.Rot = 0f;
            f.T[(int)Ch.Body]++;
            f.StrikeToken = ++f.T[(int)Ch.Pos];
            f.StrikeFrom = f.X;
            f.StrikeReach = Math.Max(0f, Math.Min(EnemyBody.OwnReach((_hero.X - f.X) * dir, acts.Foe.Clear * ActScale(f)), RoomToward(f, dir)));
            acts.Start(kind, fromMs);
        }

        /// <summary>The windup of an enemy with motions of its own; null when it has none for this action.</summary>
        private Promise OwnMotion(Fig f, StrikeSystem system, float ms, EnemyDeed deed, string action)
        {
            ActPlayer acts = ActsOf(f);
            if (acts == null) return null;
            ActMove move = acts.Foe.MoveOf(action);
            acts.Choose(move?.Act);
            if (move != null)
            {
                if (move.Kind == ActKind.Cast) acts.Start(ActKind.Cast);
                else StartAttack(f, 0f);
                return _clock.Wait(Math.Max(ms, ActPlayer.WindUpMs));
            }
            if (deed == EnemyDeed.Fuse && acts.Foe.Charge != null)
            {
                acts.Start(ActKind.Charge);
                return _clock.Wait(Math.Max(ms, ActPlayer.WindUpMs));
            }
            if (deed == EnemyDeed.Cast && acts.Foe.Cast != null)
            {
                acts.Start(ActKind.Cast);
                return _clock.Wait(Math.Max(ms, ActPlayer.WindUpMs));
            }
            if (deed == EnemyDeed.Load && acts.Foe.Load != null)
            {
                // The loading is the whole action: no blow follows it that could go on while the figure still moves.
                acts.Start(ActKind.Load);
                return _clock.Wait(Math.Max(ms, acts.LengthOf(ActKind.Load)));
            }
            // An attack that steps in is for blows alone; one from where it stands also carries what it lays on the hero. An
            // attack that ends the figure is the self-destruction's.
            if (deed != EnemyDeed.Blow && deed != EnemyDeed.Burst && (deed != EnemyDeed.Hex || acts.Foe.Attack == null || acts.Foe.Attack.Moves(FoeActs.Go))) return null;
            if (acts.Foe.Attack == null || acts.Foe.Attack.Gone != (deed == EnemyDeed.Burst)) return null;
            StartAttack(f, 0f, system == StrikeSystem.Strike && acts.Foe.Kick != null ? ActKind.Kick : ActKind.Attack);
            return _clock.Wait(Math.Max(ms, ActPlayer.WindUpMs));
        }

        /// <summary>Whether its weapon is empty, as the last frame has it. A shot or a loading that still plays changes it in its own time.</summary>
        private void SetUnloaded(Fig f)
        {
            ActPlayer acts = ActsOf(f);
            if (acts == null || acts.Kind == ActKind.Attack || acts.Kind == ActKind.Load) return;
            List<EnemyFrame> foes = _lastFrame?.Enemies;
            acts.Empty = foes != null && f.Unit >= 0 && f.Unit < foes.Count && foes[f.Unit] != null && foes[f.Unit].Unloaded;
        }

        /// <summary>The step in as the blow comes is part of the attack already running; without a windup before it, the attack begins here.</summary>
        private Promise OwnLunge(Fig f, float ms)
        {
            ActPlayer acts = ActsOf(f);
            if (acts?.Foe.Attack == null) return null;
            bool running = acts.Striking;
            // A generic motion led in (an action EnemyActs has no attack for): its own lunge follows.
            if (!running && (acts.Foe.Attack.Gone || f.Acting)) return null;
            if (!running) StartAttack(f, ActPlayer.WindUpMs);
            else if (acts.Ms >= ActPlayer.ContactMs) StrikeAgain(f);
            return _clock.Wait(ms);
        }

        /// <summary>The second blow of a held action: the last of the drive once more, landing as the strike's light does.</summary>
        private static void StrikeAgain(Fig f)
        {
            ActPlayer acts = ActsOf(f);
            if (acts != null && acts.Striking && !acts.Gone && !acts.Act.Gone && acts.Ms >= ActPlayer.ContactMs)
                acts.Start(acts.Kind, ActPlayer.ContactMs - BattlePacing.StrikeShapeMs, true);
        }

        /// <summary>Whether the enemy stands in an attack that has to be sent home, though it may not have left its place.</summary>
        private static bool Striking(Fig f) => ActsOf(f)?.Striking ?? false;

        /// <summary>Null when the figure has no hit of its own. A blow that lands while it strikes does not stop its attack.</summary>
        private Promise OwnRecoil(Fig f, float ms)
        {
            ActPlayer acts = ActsOf(f);
            if (acts?.Foe.Hit == null) return null;
            if (acts.Gone || Striking(f)) return Promise.Resolved();
            f.Pose = FigurePose.Hit;
            acts.Start(ActKind.Hit);
            float length = Math.Max(ms, ActPlayer.HitMs);
            return _clock.Wait(length).Then(() =>
            {
                if (!f.Falling && f.Pose == FigurePose.Hit) f.Pose = FigurePose.Idle;
            });
        }

        /// <summary>After the figure's own step: its place, and what the motion throws.</summary>
        private void CarryActs(Fig f)
        {
            ActPlayer acts = ActsOf(f);
            if (acts == null) return;
            float k = ActScale(f);
            if (Striking(f) && f.T[(int)Ch.Pos] == f.StrikeToken)
                f.X = f.StrikeFrom + Toward(UnitSide.Enemy) * acts[FoeActs.Go] * f.StrikeReach + k * acts[FoeActs.Wind];
            f.Sparks.Scale = k;
            if (!acts.Still || acts.Kind != ActKind.Rest) f.Sparks.Follow(acts.Act, acts.Ms, f.ToStage, new SwayPoint(_hero.X, L.FeetY));
        }

        /// <summary>
        /// The body's own part of the figure's transform: px right and down, degrees, and the stretch, all about the feet. The
        /// attack's wind is already in f.X.
        /// </summary>
        private static (float X, float Y, float Rot, float Sx, float Sy) BodyShift(Fig f)
        {
            ActPlayer acts = ActsOf(f);
            if (acts == null) return (0f, 0f, 0f, 1f, 1f);
            float k = ActScale(f);
            float wind = acts.Kind == ActKind.Attack || acts.Kind == ActKind.Kick ? 0f : acts[FoeActs.Wind];
            return (k * (wind + acts.ShakeX), -k * acts[FoeActs.Up], acts[FoeActs.Rot] * EnemyBody.OwnAngleShare(f.Height, f.ArtLeft + f.ArtRight, acts.Kind == ActKind.Fall),
                acts[FoeActs.Sx], acts[FoeActs.Sy]);
        }

        /// <summary>Where a point painted at `at` (picture px, on the cut part `ride`) lies on the stage now, bends and body moves included.</summary>
        private SwayPoint ToStage(Fig f, SwayPoint at, string ride)
        {
            SwaySpec spec = FigureSway.Of(f.ArtId);
            if (f.Idle != null) at = f.Idle.Moved(at, ride);
            (float ox, float oy, float rot, float sx, float sy) = BodyShift(f);
            float x = (f.PictureRect.X + at.X * f.PictureRect.W / spec.ArtWidth - f.Cx) * f.Sx * sx;
            float y = (f.PictureRect.Y + at.Y * f.PictureRect.H / spec.ArtHeight - f.Height) * f.Sy * f.Hv * sy;
            double a = (f.Rot + rot) * Math.PI / 180.0;
            float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
            return new SwayPoint(f.X + f.Shake + ox + cos * x - sin * y, L.FeetY + f.Y + oy + sin * x + cos * y);
        }

        /// <summary>Where the floor under a point painted at `at` lies in the moved body: what keeps a shadow down as the body leaps.</summary>
        private static SwayPoint Ground(Fig f, SwayPoint at)
        {
            SwaySpec spec = FigureSway.Of(f.ArtId);
            (float ox, float oy, float rot, float sx, float sy) = BodyShift(f);
            float kx = f.PictureRect.W / spec.ArtWidth, ky = f.PictureRect.H / spec.ArtHeight;
            float x = f.PictureRect.X + at.X * kx - f.Cx - ox, y = f.PictureRect.Y + at.Y * ky - f.Height - oy;
            double a = -rot * Math.PI / 180.0;
            float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
            return new SwayPoint(((cos * x - sin * y) / sx + f.Cx - f.PictureRect.X) / kx, ((sin * x + cos * y) / sy + f.Height - f.PictureRect.Y) / ky);
        }

        /// <summary>The particles of every enemy, the fallen ones' too, over the figures.</summary>
        private void StepSparks(float dtScene)
        {
            bool any = false;
            float night = 0f;
            foreach (Fig f in _foeList)
            {
                f.Sparks.Step(dtScene);
                any |= f.Sparks.Any;
                if (!f.Down) night = Math.Max(night, ActsOf(f)?[FoeActs.Night] ?? 0f);
            }
            if (night > 0f && !_night) _night = BoxGraphic.Make(_env.Layer.Backdrop, "background: #04070a", 0f, 0f, L.W, L.H, "ocbg-battle-night");
            if (_night) _night.Opacity = NightAlpha * night;
            if (!any && (!_sparkDots || _sparkDots.Dots.Count == 0)) return;
            if (!_sparkDots) _sparkDots = SoftDots.Make(_env.Layer.Fx, 0f, 0f, L.W, L.H, L.W, L.H, "ocbg-battle-sparks");
            _sparkDots.Dots.Clear();
            if (_sparkLeaves) _sparkLeaves.Dots.Clear();
            foreach (Fig f in _foeList)
            {
                int painted = ActsOf(f)?.Foe.Orbit?.Painted ?? 0;
                Sprite leaves = painted > 0 && !_sparkLeaves ? FigureArtShelf.LeavesOf(f.ArtId) : null;
                if (leaves) _sparkLeaves = SoftDots.MakeOf(leaves, painted, _env.Layer.Fx, 0f, 0f, L.W, L.H, L.W, L.H, "ocbg-battle-spark-leaves");
                f.Sparks.Fill(_sparkDots.Dots, _sparkLeaves ? _sparkLeaves.Dots : null);
            }
            _sparkDots.Changed();
            if (_sparkLeaves) _sparkLeaves.Changed();
        }
    }
}
