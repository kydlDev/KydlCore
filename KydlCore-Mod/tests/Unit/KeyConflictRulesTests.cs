// KeyConflictRulesTests.cs - KydlCore 1.3.0: which keys clash, which hub key is used, when the window shows.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace KydlCore.Tests.Unit;

/// <summary>
///     The game-free decisions of the key conflict window and the hub key fallback (F6 taken -> F8). Reached in the
///     built DLL like KyKeyRulesTests.
/// </summary>
[TestFixture]
public class KeyConflictRulesTests
{
    private const BindingFlags Any = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public |
                                     BindingFlags.Instance;

    private static readonly Type Rules = ModAssembly.Type("KydlCore.Features.Hub.Domain.KeyConflictRules");
    private static readonly Type Owner = ModAssembly.Type("KydlCore.Features.Hub.Domain.KeyOwner");
    private static readonly Type Conflict = ModAssembly.Type("KydlCore.Features.Hub.Domain.KeyConflict");

    private static object Make(string id, string text, bool ours, string context = null)
    {
        return Activator.CreateInstance(Owner, Any, null, new object[] { id, "Mod", text, ours, null, context }, null);
    }

    private static string ContextForUnknown(string text)
    {
        return (string)Rules.GetMethod("ContextForUnknown", Any).Invoke(null, new object[] { text, "M" });
    }

    private static List<object> Find(params object[] owners)
    {
        var list = Array.CreateInstance(Owner, owners.Length);
        for (int i = 0; i < owners.Length; i++)
        {
            list.SetValue(owners[i], i);
        }

        return ((IEnumerable)Rules.GetMethod("Find", Any).Invoke(null, new object[] { list })).Cast<object>().ToList();
    }

    private static string Signature(List<object> conflicts)
    {
        var typed = Array.CreateInstance(Conflict, conflicts.Count);
        for (int i = 0; i < conflicts.Count; i++)
        {
            typed.SetValue(conflicts[i], i);
        }

        return (string)Rules.GetMethod("Signature", Any).Invoke(null, new object[] { typed });
    }

    private static string HubKeyFor(string current, bool moved, params string[] taken)
    {
        return (string)Rules.GetMethod("HubKeyFor", Any)
            .Invoke(null, new object[] { current, moved, new HashSet<string>(taken) });
    }

    private static bool ShouldShow(bool had, bool has, string sig, string dismissed)
    {
        return (bool)Rules.GetMethod("ShouldShow", Any).Invoke(null, new object[] { had, has, sig, dismissed });
    }

    [Test]
    public void Find_TwoSettingsWithTheSameKeyAndOneOfOurs_IsAConflict()
    {
        Assert.That(Find(Make("A/x", "F6", true), Make("B/y", "F6", false)), Has.Count.EqualTo(1));
    }

    [Test]
    public void Find_SameKeyInDifferentContexts_IsNoConflict()
    {
        // ours works only at the pump, the other mod's Alt+E fills a kiln
        Assert.That(Find(Make("A/pump", "Alt+E", true, "pump"), Make("B/kiln", "Alt+E", false, "other:B")), Is.Empty);
    }

    [Test]
    public void Find_SameKeyInTheSameContext_IsAConflict()
    {
        Assert.That(Find(Make("A/pump", "Alt+E", true, "pump"), Make("C/pump", "Alt+E", true, "pump")),
            Has.Count.EqualTo(1));
    }

    [Test]
    public void Find_OurGlobalKeyAgainstAContextKey_IsAConflict()
    {
        Assert.That(Find(Make("A/hub", "E", true), Make("B/kiln", "E", false, "other:B")), Has.Count.EqualTo(1));
    }

    [Test]
    public void Find_OurContextKeyAgainstAnotherModsGlobalKey_IsAConflict()
    {
        Assert.That(Find(Make("A/ride", "F6", true, "riding"), Make("B/menu", "F6", false)), Has.Count.EqualTo(1));
    }

    [Test]
    public void Find_ThirdKeyInAnotherContext_IsNotListed()
    {
        List<object> found = Find(Make("A", "E", true, "pump"), Make("B", "E", true, "pump"),
            Make("C", "E", false, "other:C"));
        Assert.That(found, Has.Count.EqualTo(1));
        Assert.That(((System.Collections.ICollection)Conflict.GetProperty("Owners", Any).GetValue(found[0])).Count,
            Is.EqualTo(2));
    }

    [TestCase("F6", null)]
    [TestCase("Alt+F9", null)]
    [TestCase("Insert", null)]
    [TestCase("Alt+E", "other:M")]
    [TestCase("E", "other:M")]
    [TestCase("Alpha1", "other:M")]
    [TestCase("F", "other:M")]
    public void ContextForUnknown_FunctionAndEditKeysAreGlobal(string text, string expected)
    {
        Assert.That(ContextForUnknown(text), Is.EqualTo(expected));
    }

    [Test]
    public void Find_TwoOtherModsOnly_IsNotOurConflict()
    {
        Assert.That(Find(Make("A/x", "F6", false), Make("B/y", "F6", false)), Is.Empty);
    }

    [Test]
    public void Find_DifferentKeysOrNoKey_IsNoConflict()
    {
        Assert.That(Find(Make("A/x", "F6", true), Make("B/y", "F7", true), Make("C/z", null, true),
            Make("D/w", string.Empty, true)), Is.Empty);
    }

    [Test]
    public void Find_ThreeOwnersOfOneKey_IsOneConflictWithThreeOwners()
    {
        List<object> found = Find(Make("A", "E", true), Make("B", "E", false), Make("C", "E", true));
        var owners = (IReadOnlyList<object>)Conflict.GetProperty("Owners", Any).GetValue(found[0]);
        Assert.That(owners, Has.Count.EqualTo(3));
    }

    [Test]
    public void Signature_IsTheSameForTheSameConflictsInAnyOrder()
    {
        string one = Signature(Find(Make("A", "E", true), Make("B", "E", false), Make("C", "F", true),
            Make("D", "F", false)));
        string two = Signature(Find(Make("D", "F", false), Make("C", "F", true), Make("B", "E", false),
            Make("A", "E", true)));
        Assert.That(one, Is.EqualTo(two).And.Not.Empty);
    }

    [Test]
    public void Signature_NoConflict_IsEmpty()
    {
        Assert.That(Signature(new List<object>()), Is.Empty);
    }

    [Test]
    public void HubKeyFor_F6TakenAndF8Free_MovesToF8()
    {
        Assert.That(HubKeyFor("F6", false, "F6", "F7"), Is.EqualTo("F8"));
    }

    [Test]
    public void HubKeyFor_F6TakenAndF8TakenToo_StaysF6()
    {
        Assert.That(HubKeyFor("F6", false, "F6", "F8"), Is.EqualTo("F6"));
    }

    [Test]
    public void HubKeyFor_F6Free_StaysF6()
    {
        Assert.That(HubKeyFor("F6", false, "F7"), Is.EqualTo("F6"));
    }

    [Test]
    public void HubKeyFor_AlreadyMovedOnce_NeverMovesAgain()
    {
        Assert.That(HubKeyFor("F6", true, "F6"), Is.EqualTo("F6"));
    }

    [Test]
    public void HubKeyFor_PlayerChoseAnotherKey_KeepsIt()
    {
        Assert.That(HubKeyFor("F10", false, "F6", "F10"), Is.EqualTo("F10"));
    }

    [TestCase(false, true, "x", "", true)]
    [TestCase(true, true, "x", "", false)]
    [TestCase(false, false, "x", "", false)]
    [TestCase(false, true, "", "", false)]
    [TestCase(false, true, null, "", false)]
    [TestCase(false, true, "x", "x", false)]
    [TestCase(false, true, "x", "y", true)]
    public void ShouldShow_OnlyOnWorldEntryWithAnUndismissedConflict(bool had, bool has, string sig, string dismissed,
        bool expected)
    {
        Assert.That(ShouldShow(had, has, sig, dismissed), Is.EqualTo(expected));
    }
}
