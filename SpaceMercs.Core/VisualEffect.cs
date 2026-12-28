using System.Diagnostics;
using static SpaceMercs.Delegates;

namespace SpaceMercs {
    public class VisualEffect {
        public enum EffectType { Damage, Healing, Shot, Frag, Explosion, Melee }
        internal EffectType Type { get; }
        internal long StartTime { get; }
        internal Dictionary<string, object> Data { get; }
        internal float X { get; }
        internal float Y { get; }
        internal float Scale { get; }

        // Delegate
        public delegate void EffectFactory(EffectType tp, float xpos, float ypos, Dictionary<string, object> dict);

        public VisualEffect(EffectType tp, float x, float y, Stopwatch sw, float scale, Dictionary<string, object> dict) {
            Type = tp;
            StartTime = sw.ElapsedMilliseconds;
            Data = dict;
            Scale = scale;
            X = x;
            Y = y;
        }

        public void ResolveEffect(MissionLevel level, EffectFactory effectFactory, ItemEffect.ApplyItemEffect applyEffect, ShowMessageDelegate showMessage, PlaySoundDelegate playSound) {
            if (Type != EffectType.Shot && Type != EffectType.Melee) return;
            int tx = (int)X;
            int ty = (int)Y;

            if (Data.TryGetValue("Effect", out object? effect) && effect is ItemEffect iEffect) {
                Color col = Color.FromArgb(150, 150, 50, 50);
                if (iEffect.Radius > 0d) {
                    effectFactory(EffectType.Explosion, tx + 0.5f, ty + 0.5f, new Dictionary<string, object>() { { "Duration", 250f }, { "Size", (float)iEffect.Radius }, { "Colour", col } });
                }
                if (Data.TryGetValue("Source", out object? oSrc) && oSrc is IEntity eSrc) {
                    applyEffect(eSrc, iEffect, tx, ty);
                }
                else applyEffect(null, iEffect, tx, ty);
                return;
            }
            if (!Data.TryGetValue("Result", out object? oResult) || oResult is not ShotResult result) return;
            if (!result.Hit) return;
            Weapon? wp = null;
            IEntity? source = null;
            if (result.Source is IEntity src) {
                wp = src.EquippedWeapon;
                source = src;
            }

            HashSet<IEntity> hsAttacked = new HashSet<IEntity>();

            // Is this an AoE Weapon then resolve the AoE
            if (wp?.Type?.WeaponShotType == WeaponType.ShotType.Grenade) {
                int r = (int)Math.Ceiling(wp?.Type?.Area ?? 0d);
                Color col = Color.FromArgb(150, 150, 50, 50);
                effectFactory(EffectType.Explosion, tx + 0.5f, ty + 0.5f, new Dictionary<string, object>() { { "Duration", 250f }, { "Size", (float)r }, { "Colour", col } });
                for (int y = Math.Max(0, ty - r); y <= Math.Min(level.Height - 1, ty + r); y++) {
                    for (int x = Math.Max(0, tx - r); x <= Math.Min(level.Width - 1, tx + r); x++) {
                        int dr2 = (ty - y) * (ty - y) + (tx - x) * (tx - x);
                        if (dr2 > r * r) continue;
                        IEntity? en = level.GetEntityAt(x, y);
                        if (en != null && !hsAttacked.Contains(en)) {
                            hsAttacked.Add(en);
                        }
                    }
                }
            }
            // Single target shot
            else {
                IEntity? en = level.GetEntityAt(tx, ty);
                if (en is null) return; // Weird!
                hsAttacked.Add(en);
            }

            // Sort out graphics for damage (if tgt is still alive)
            playSound("Smash");
            if (!Data.TryGetValue("SneakMod", out object? oSneak) || oSneak is not double sneakMod) {
                sneakMod = 1d;
            }
            Utils.ResolveHits(hsAttacked, wp, source, effectFactory, applyEffect, showMessage, sneakMod);
        }
    }
}
