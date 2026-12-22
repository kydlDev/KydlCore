// ValueStructTests.cs - the small value types: every part counts in Equals and in the hash code, and the texts are
// exact

using System;
using System.Collections.Generic;
using KydlCore.Core;
using KydlCore.Features.Diagnostics.Domain;
using KydlCore.Features.Hub.Domain;
using KydlCore.Features.Items.Domain;

namespace KydlCore.Tests.Unit;

/// <summary>
///     Value equality of KydlCore's structs (per-file limit 85 %, user 2026-12-22): two values that differ in one part
///     only are different, and the hash code mixes every part.
/// </summary>
[TestFixture]
[SetCulture("en-US")]
public class ValueStructTests
{
    private const int Mix = 397;

    private static void OnlyEqualToItself<T>(T value, T same, params T[] others)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(value.Equals(same), Is.True);
            Assert.That(value.GetHashCode(), Is.EqualTo(same.GetHashCode()));
            Assert.That(value.Equals("another type"), Is.False);
            for (int i = 0; i < others.Length; i++)
            {
                Assert.That(value.Equals(others[i]), Is.False, "differs in part " + i);
            }
        }
    }

    [Test]
    public void FlightNote_EveryPartCounts()
    {
        var note = new FlightNote(1.5, "mod", "text");
        OnlyEqualToItself(note, new FlightNote(1.5, "mod", "text"), new FlightNote(2, "mod", "text"),
            new FlightNote(1.5, "other", "text"), new FlightNote(1.5, "mod", "other"));
        int expected = unchecked((1.5.GetHashCode() * Mix) ^ ("mod".GetHashCode() * Mix) ^ "text".GetHashCode());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(note.GetHashCode(), Is.EqualTo(expected));
            Assert.That(new FlightNote(0, null, null).Source, Is.Empty);
            Assert.That(new FlightNote(0, null, null).Text, Is.Empty);
        }
    }

    [Test]
    public void FlightSample_EveryPartCounts()
    {
        var sample = new FlightSample(1, 2, 3, 4, 5, "facts");
        OnlyEqualToItself(sample, new FlightSample(1, 2, 3, 4, 5, "facts"), new FlightSample(9, 2, 3, 4, 5, "facts"),
            new FlightSample(1, 9, 3, 4, 5, "facts"), new FlightSample(1, 2, 9, 4, 5, "facts"),
            new FlightSample(1, 2, 3, 9, 5, "facts"), new FlightSample(1, 2, 3, 4, 9, "facts"),
            new FlightSample(1, 2, 3, 4, 5, "other"));
        int expected = unchecked((1d.GetHashCode() * Mix) ^ (2d.GetHashCode() * Mix) ^ (3d.GetHashCode() * Mix) ^
                                 (4d.GetHashCode() * Mix) ^ (5d.GetHashCode() * Mix) ^ "facts".GetHashCode());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sample.GetHashCode(), Is.EqualTo(expected));
            Assert.That(new FlightSample(0, 0, 0, 0, 0, null).Facts, Is.Empty);
        }
    }

    [Test]
    public void PadBox_EveryPartCounts_AndTheCentreIsInTheMiddle()
    {
        var box = new PadBox(10, 20, 30, 40);
        OnlyEqualToItself(box, new PadBox(10, 20, 30, 40), new PadBox(9, 20, 30, 40), new PadBox(10, 9, 30, 40),
            new PadBox(10, 20, 9, 40), new PadBox(10, 20, 30, 9));
        int expected = unchecked((10f.GetHashCode() * Mix) ^ (20f.GetHashCode() * Mix) ^ (30f.GetHashCode() * Mix) ^
                                 40f.GetHashCode());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(box.GetHashCode(), Is.EqualTo(expected));
            Assert.That(box.CenterX, Is.EqualTo(25f));
            Assert.That(box.CenterY, Is.EqualTo(40f));
            Assert.That(box.ToString(), Is.EqualTo("(10,20 30x40)"));
        }
    }

    [Test]
    public void RecipeIngredient_EveryPartCounts()
    {
        var wood = new RecipeIngredient("Wood", 10, 2);
        OnlyEqualToItself(wood, new RecipeIngredient("Wood", 10, 2), new RecipeIngredient("Stone", 10, 2),
            new RecipeIngredient("Wood", 11, 2), new RecipeIngredient("Wood", 10, 3));

        Assert.That(wood.GetHashCode(), Is.EqualTo(unchecked(("Wood".GetHashCode() * Mix) ^ (10 * Mix) ^ 2)));
    }

    [Test]
    public void PlayerId_NobodyAndSomebody()
    {
        var anna = new PlayerId(7, "Anna");
        OnlyEqualToItself(anna, new PlayerId(7, "Anna"), new PlayerId(8, "Anna"), new PlayerId(7, "Bert"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(anna.IsNobody, Is.False);
            Assert.That(PlayerId.Nobody.IsNobody, Is.True);
            Assert.That(PlayerId.Nobody.Name, Is.Empty);
            Assert.That(new PlayerId(1, null).Name, Is.Empty);
            Assert.That(anna.ToString(), Is.EqualTo("Anna (7)"));
            Assert.That(PlayerId.Nobody.ToString(), Is.EqualTo("nobody"));
            Assert.That(anna.GetHashCode(), Is.EqualTo((7L, "Anna").GetHashCode()));
        }
    }

    [Test]
    public void OperationResponse_TextReasonAndHash()
    {
        var three = OperationResponse<int>.Success(3);
        var no = OperationResponse<int>.Rejected("too far");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(three.Reason, Is.Empty);
            Assert.That(three.ToString(), Is.EqualTo("Success"));
            Assert.That(no.ToString(), Is.EqualTo("Rejected: too far"));
            Assert.That(no.GetHashCode(), Is.EqualTo((ResponseStatus.Rejected, 0, "too far").GetHashCode()));
        }
    }

    [Test]
    public void ValidationResult_TextReasonAndHash()
    {
        var no = ValidationResult.Reject("too far");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ValidationResult.Valid.Reason, Is.Empty);
            Assert.That(ValidationResult.Valid.ToString(), Is.EqualTo("Valid"));
            Assert.That(ValidationResult.Reject(null).Reason, Is.Empty);
            Assert.That(no.ToString(), Is.EqualTo("Rejected: too far"));
            Assert.That(no.GetHashCode(), Is.EqualTo((ResponseStatus.Rejected, "too far").GetHashCode()));
        }
    }

    [Test]
    public void ManualClock_WithoutAStart_SaysThatItStartsAtZero()
    {
        var lines = new List<string>();
        Action<string> old = CoreLog.Sink;
        CoreLog.Sink = lines.Add;
        try
        {
            _ = new ManualClock();
        }
        finally
        {
            CoreLog.Sink = old;
        }

        Assert.That(lines, Has.Member("ManualClock.ManualClock(): start=0s"));
    }

    [Test]
    public void ManualClock_OnlyMovesForward()
    {
        var clock = new ManualClock();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(clock.Now, Is.EqualTo(0f));
            Assert.That(clock.Advance(0f), Is.True);
            Assert.That(clock.Advance(2f), Is.True);
            Assert.That(clock.Advance(-1f), Is.True);
            Assert.That(clock.Now, Is.EqualTo(2f));
        }
    }
}
