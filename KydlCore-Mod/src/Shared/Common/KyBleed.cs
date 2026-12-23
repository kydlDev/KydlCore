// KyBleed.cs - SHARED (KydlCore 1.3.0): the bleeding effect of every KydlDev weapon ...

using System.Globalization;
using KydlCore.Core;
using KydlCore.Features.Diagnostics.Contracts;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.3.0): the bleeding effect of every KydlDev weapon. A weapon hands it to the game as its
///     attack status effect; the target then loses a fixed amount of health once a second. The damage has no type, so
///     armour and resistances do not reduce it, and a kill counts for the attacker. A target has ONE bleeding at a
///     time, also when two mods are used against it: while it bleeds, further hits neither start a second one nor
///     restart the running one.
/// </summary>
public sealed class KyBleed : StatusEffect
{
    private const double LogSeconds = 2d;

    // how many bleedings started in this frame already
    private static int _startFrame = -1;
    private static int _startsInFrame;

    // The game clones status effects when it applies them; serialized fields are copied along.
    [SerializeField] private float m_damagePerTick;
    [SerializeField] private int m_ticksTotal;

    private Character _attacker;
    private KyBleedCounter _ticks; // null before Setup: the game copies the effect, each copy needs its own

    /// <summary>Damage of one tick (one tick a second).</summary>
    public float DamagePerTick => m_damagePerTick;

    /// <summary>How many ticks the bleeding lasts.</summary>
    public int TicksTotal => m_ticksTotal;

    /// <summary>True while this bleeding still has ticks left.</summary>
    public bool IsBleeding => _ticks != null && _ticks.IsRunning;

    /// <summary>How many ticks are done.</summary>
    public int TicksDone => _ticks?.Done ?? 0;

    /// <summary>
    ///     A new effect with that object name (every weapon needs its own). Set its shown name, tooltip and icon, then
    ///     register it with <see cref="KyStatusEffects.Add" />. Expected outcome: the effect.
    /// </summary>
    public static KyBleed Create(string effectName, float damagePerSecond, float seconds)
    {
        KyBleed effect = CreateInstance<KyBleed>();
        effect.name = effectName;
        effect.m_damagePerTick = damagePerSecond * KyBleedRules.TickSeconds;
        effect.m_ticksTotal = KyBleedRules.Ticks(seconds);
        effect.m_ttl = KyBleedRules.Lifetime(effect.m_ticksTotal);
        ModLog.Verbose("KyBleed.Create: " + effect.Describe());
        return effect;
    }

    /// <summary>The bleeding that is running on the character now, or null.</summary>
    public static KyBleed RunningOn(Character character)
    {
        SEMan effects = character != null ? character.GetSEMan() : null;
        KyBleed running = null;
        if (effects != null)
        {
            // asked for every hit on every creature: no LINQ, nothing to clean up after it
            foreach (StatusEffect effect in effects.GetStatusEffects())
            {
                if (effect is KyBleed { IsBleeding: true } bleed)
                {
                    running = bleed;
                    break;
                }
            }
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyBleed.RunningOn({CoreLog.Shown(character)}): " +
                           $"{(running != null ? running.name : "none")}");
        }

        return running;
    }

    /// <summary>The game says who made the target bleed: without it a kill gives the player no credit.</summary>
    public override void SetAttacker(Character attacker)
    {
        base.SetAttacker(attacker);
        _attacker = attacker;
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyBleed.SetAttacker: '{name}' by {CoreLog.Shown(attacker)}");
        }
    }

    /// <summary>The bleeding starts on the character.</summary>
    public override void Setup(Character character)
    {
        base.Setup(character);
        StartTicks();
        if (character != null)
        {
            FlightRecorder.Track(character, "KyBleed", Describe);
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyBleed.Setup: started on {CoreLog.Shown(character)}: {Describe()}");
        }
    }

    // creatures hit by one swing start in the same frame: each one's ticks come a little later than the last one's, so
    // a frame never has the damage of all of them
    private void StartTicks()
    {
        float delay = NextDelay(Time.frameCount);
        _ticks = new KyBleedCounter(m_ticksTotal, delay);
        m_ttl = KyBleedRules.Lifetime(m_ticksTotal) + delay;
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyBleed.StartTicks: {m_ticksTotal} tick(s), {delay} s later");
        }
    }

    private static float NextDelay(int frame)
    {
        _startsInFrame = frame == _startFrame ? _startsInFrame + 1 : 0;
        _startFrame = frame;
        float delay = KyBleedRules.StartDelay(_startsInFrame);
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyBleed.NextDelay: number {_startsInFrame} in frame {frame}, returns {delay}");
        }

        return delay;
    }

    /// <summary>
    ///     Hit again with the same weapon: a running bleeding is left alone, a finished one starts again.
    /// </summary>
    public override void ResetTime()
    {
        if (!IsBleeding)
        {
            base.ResetTime();
            StartTicks();
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyBleed.ResetTime: hit again: {Describe()}");
        }
    }

    /// <summary>The effect stays until its last tick is done, also when the game stood still for seconds.</summary>
    public override bool IsDone()
    {
        bool done = !IsBleeding && base.IsDone();
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyBleed.IsDone", LogSeconds, $"KyBleed.IsDone: returns {done}");
        }

        return done;
    }

    /// <summary>Hit with another weapon: no second bleeding while one is running.</summary>
    public override bool CanAdd(Character character)
    {
        KyBleed running = RunningOn(character);
        bool canAdd = running == null && base.CanAdd(character);
        if (CoreLog.IsOn())
        {
            ModLog.Verbose(
                $"KyBleed.CanAdd: '{name}' {canAdd}, running: {(running != null ? running.name : "none")}");
        }

        return canAdd;
    }

    /// <summary>Called by the game in every frame while the effect is on the character.</summary>
    public override void UpdateStatusEffect(float dt)
    {
        base.UpdateStatusEffect(dt);
        bool due = m_character != null && _ticks != null && _ticks.Advance(dt);
        if (due)
        {
            Tick();
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyBleed.UpdateStatusEffect", LogSeconds, $"KyBleed.UpdateStatusEffect: tick {due}: " +
                                                                   $"{Describe()}");
        }
    }

    private void Tick()
    {
        var hit = new HitData
        {
            m_point = m_character.GetCenterPoint(),
            m_hitType = HitData.HitType.Undefined
        };
        hit.m_damage.m_damage = m_damagePerTick;
        if (_attacker != null)
        {
            hit.SetAttacker(_attacker);
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyBleed.Tick: on '{m_character.name}': {Describe()}");
        }

        m_character.ApplyDamage(hit, true, false);
    }

    private string Describe()
    {
        string describe = "bleeding '" + name + "' " + TicksDone + "/" + m_ticksTotal + " ticks of " +
                          m_damagePerTick.ToString("0.#", CultureInfo.InvariantCulture) + " damage, attacker " +
                          (_attacker != null ? _attacker.name : "none");
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyBleed.Describe", LogSeconds, $"KyBleed.Describe: returns {describe}");
        }

        return describe;
    }
}
