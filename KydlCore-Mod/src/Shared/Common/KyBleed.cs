// KyBleed.cs - SHARED (KydlCore 1.3.0): the bleeding effect of every KydlDev weapon ...

using System.Globalization;
using System.Linq;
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

    // The game clones status effects when it applies them; serialized fields are copied along.
    [SerializeField] private float m_damagePerTick;
    [SerializeField] private int m_ticksTotal;

    private Character _attacker;
    private float _tickTimer;
    private int _ticksDone;

    /// <summary>Damage of one tick (one tick a second).</summary>
    public float DamagePerTick => m_damagePerTick;

    /// <summary>How many ticks the bleeding lasts.</summary>
    public int TicksTotal => m_ticksTotal;

    /// <summary>True while this bleeding still has ticks left.</summary>
    public bool IsBleeding => _ticksDone < m_ticksTotal;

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
        KyBleed running = effects?.GetStatusEffects().OfType<KyBleed>().FirstOrDefault(e => e.IsBleeding);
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
        ModLog.Verbose($"KyBleed.SetAttacker: '{name}' by {CoreLog.Shown(attacker)}");
        base.SetAttacker(attacker);
        _attacker = attacker;
    }

    /// <summary>The bleeding starts on the character.</summary>
    public override void Setup(Character character)
    {
        base.Setup(character);
        _tickTimer = KyBleedRules.TickSeconds;
        _ticksDone = 0;
        if (character != null)
        {
            FlightRecorder.Track(character, "KyBleed", Describe);
        }

        ModLog.Verbose("KyBleed.Setup: started on " + CoreLog.Shown(character) + ": " + Describe());
    }

    /// <summary>
    ///     Hit again with the same weapon: a running bleeding is left alone, a finished one starts again.
    /// </summary>
    public override void ResetTime()
    {
        if (!IsBleeding)
        {
            base.ResetTime();
            _ticksDone = 0;
            _tickTimer = KyBleedRules.TickSeconds;
        }

        ModLog.Verbose("KyBleed.ResetTime: hit again: " + Describe());
    }

    /// <summary>Hit with another weapon: no second bleeding while one is running.</summary>
    public override bool CanAdd(Character character)
    {
        KyBleed running = RunningOn(character);
        bool canAdd = running == null && base.CanAdd(character);
        ModLog.Verbose($"KyBleed.CanAdd: '{name}' {canAdd}, running: {(running != null ? running.name : "none")}");
        return canAdd;
    }

    /// <summary>Called by the game in every frame while the effect is on the character.</summary>
    public override void UpdateStatusEffect(float dt)
    {
        base.UpdateStatusEffect(dt);
        bool due = m_character != null && IsBleeding && KyBleedRules.TickDue(ref _tickTimer, dt);
        if (due)
        {
            _ticksDone++;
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

        ModLog.Verbose("KyBleed.Tick: on '" + m_character.name + "': " + Describe());
        m_character.ApplyDamage(hit, true, false);
    }

    private string Describe()
    {
        string describe = "bleeding '" + name + "' " + _ticksDone + "/" + m_ticksTotal + " ticks of " +
                          m_damagePerTick.ToString("0.#", CultureInfo.InvariantCulture) + " damage, attacker " +
                          (_attacker != null ? _attacker.name : "none");
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyBleed.Describe", LogSeconds, $"KyBleed.Describe: returns {describe}");
        }

        return describe;
    }
}
