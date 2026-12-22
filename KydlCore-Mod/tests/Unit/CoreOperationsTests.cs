// CoreOperationsTests.cs - what the dispatcher, the pipeline and the feature registry answer and write down

using System;
using System.Collections.Generic;
using KydlCore.Core;

namespace KydlCore.Tests.Unit;

/// <summary>
///     The answers and the trace lines of KydlCore's building blocks (per-file limit 85 %, user 2026-12-22). The trace
///     is what a player's debug log shows when a feature does not start, so its texts are pinned down.
/// </summary>
[TestFixture]
public class CoreOperationsTests
{
    [SetUp]
    public void Forget()
    {
        _trace.Clear();
    }

    private readonly List<string> _trace = new();

    private sealed class Add : Command<int>
    {
        internal int By { get; set; }
    }

    private sealed class Unknown : Command<int>
    {
    }

    private sealed class AddHandler : ICommandHandler<Add, int>
    {
        internal Func<Add, OperationResponse<int>> Answer { get; set; } = c => OperationResponse<int>.Success(c.By + 1);

        public OperationResponse<int> Handle(Add command)
        {
            return Answer(command);
        }
    }

    [Test]
    public void Dispatcher_RegisterAndReplace_AreTraced()
    {
        var dispatcher = new CommandDispatcher(_trace.Add);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(dispatcher.Register(new AddHandler()), Is.True);
            Assert.That(dispatcher.Register(new AddHandler()), Is.True);
            Assert.That(dispatcher.Count, Is.EqualTo(1));
            Assert.That(dispatcher.Handles(typeof(Add)), Is.True);
            Assert.That(dispatcher.Handles(typeof(Unknown)), Is.False);
            Assert.That(dispatcher.Handles(null), Is.False);
            Assert.That(_trace, Is.EqualTo(new[]
            {
                "CommandDispatcher: registered the handler of Add (1 command types)",
                "CommandDispatcher: replaced the handler of Add (1 command types)"
            }));
        }
    }

    [Test]
    public void Dispatcher_NoHandlerGiven_Throws()
    {
        Assert.That(() => new CommandDispatcher().Register<Add, int>(null), Throws.ArgumentNullException);
    }

    [Test]
    public void Dispatcher_EveryAnswer_IsTraced()
    {
        var dispatcher = new CommandDispatcher(_trace.Add);
        var handler = new AddHandler();
        dispatcher.Register(handler);
        _trace.Clear();

        OperationResponse<int> good = dispatcher.Dispatch(new Add { By = 2 });
        OperationResponse<int> none = dispatcher.Dispatch<int>(null);
        OperationResponse<int> unknown = dispatcher.Dispatch(new Unknown());
        handler.Answer = _ => throw new InvalidCastException("wrong");
        OperationResponse<int> cast = dispatcher.Dispatch(new Add());
        handler.Answer = _ => throw new InvalidOperationException("broken");
        OperationResponse<int> thrown = dispatcher.Dispatch(new Add());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(good, Is.EqualTo(OperationResponse<int>.Success(3)));
            Assert.That(none.ToString(), Is.EqualTo("Failed: no command given"));
            Assert.That(unknown.ToString(), Is.EqualTo("Failed: no handler registered for Unknown"));
            Assert.That(cast.ToString(), Is.EqualTo("Failed: handler of Add got the wrong command type: wrong"));
            Assert.That(thrown.ToString(),
                Is.EqualTo("Failed: handler of Add threw InvalidOperationException: broken"));
            Assert.That(_trace, Is.EqualTo(new[]
            {
                "CommandDispatcher: Add -> " + good, "CommandDispatcher: null -> " + none,
                "CommandDispatcher: Unknown -> " + unknown, "CommandDispatcher: Add -> " + cast,
                "CommandDispatcher: Add -> " + thrown
            }));
        }
    }

    private sealed class Doubler : IOperationStep<int, int>
    {
        public OperationResponse<int> Run(int input)
        {
            return OperationResponse<int>.Success(input * 2);
        }
    }

    [Test]
    public void Pipeline_ChecksThenDecides_AndTracesBoth()
    {
        OperationPipeline<int, int> pipeline = new OperationPipeline<int, int>("double", new Doubler())
            .Validate("positive", i => ValidationResult.RejectUnless(i > 0, "not above zero"))
            .Validate(null, i => ValidationResult.IgnoreUnless(i < 10, "too big"));
        pipeline.Trace = _trace.Add;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pipeline.StepCount, Is.EqualTo(2));
            Assert.That(pipeline.Run(4), Is.EqualTo(OperationResponse<int>.Success(8)));
            Assert.That(pipeline.Run(0).ToString(), Is.EqualTo("Rejected: not above zero"));
            Assert.That(pipeline.Run(10).ToString(), Is.EqualTo("Ignored: too big"));
            Assert.That(_trace, Is.EqualTo(new[]
            {
                "double: 2 checks passed - Success", "double: stopped at positive - Rejected: not above zero",
                "double: stopped at check 2 - Ignored: too big"
            }));
        }
    }

    [Test]
    public void Pipeline_WithoutATrace_StillAnswers_AndHasAName()
    {
        var pipeline = new OperationPipeline<int, int>(null, i => OperationResponse<int>.Success(i));

        Assert.That(pipeline.Run(1).Value, Is.EqualTo(1));
        pipeline.Trace = _trace.Add;
        pipeline.Run(1);

        Assert.That(_trace, Is.EqualTo(new[] { "pipeline: 0 checks passed - Success" }));
    }

    [Test]
    public void Pipeline_MissingParts_Throw()
    {
        var pipeline = new OperationPipeline<int, int>("p", new Doubler());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => new OperationPipeline<int, int>("p", (IOperationStep<int, int>)null),
                Throws.ArgumentNullException);
            Assert.That(() => new OperationPipeline<int, int>("p", (Func<int, OperationResponse<int>>)null),
                Throws.ArgumentNullException);
            Assert.That(() => pipeline.Validate("c", null), Throws.ArgumentNullException);
        }
    }

    private sealed class Feature : IFeature
    {
        internal bool Enabled { get; set; } = true;
        internal Func<bool> OnStart { get; set; } = () => true;
        internal Func<bool> OnStop { get; set; } = () => true;
        public string Id { get; set; }

        public bool IsEnabled()
        {
            return Enabled;
        }

        public bool Start()
        {
            return OnStart();
        }

        public bool Stop()
        {
            return OnStop();
        }
    }

    [Test]
    public void Features_AddRefusals_SayWhy()
    {
        var registry = new FeatureRegistry(_trace.Add);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(registry.Add(null).ToString(), Is.EqualTo("Rejected: null feature"));
            Assert.That(registry.Add(new Feature { Id = "" }).ToString(),
                Is.EqualTo("Rejected: feature without an id"));
            Assert.That(registry.Add(new Feature { Id = "a" }).Value, Is.EqualTo(1));
            Assert.That(registry.Add(new Feature { Id = "A" }).ToString(),
                Is.EqualTo("Rejected: duplicate feature id 'A'"));
            Assert.That(_trace, Is.EqualTo(new[] { "FeatureRegistry: added 'a' (1 features)" }));
        }
    }

    [Test]
    public void Features_Refresh_StartsAndStops_AndSaysHowMany()
    {
        var registry = new FeatureRegistry(_trace.Add);
        var feature = new Feature { Id = "a" };
        registry.Add(feature);
        _trace.Clear();

        OperationResponse<int> started = registry.Refresh();
        OperationResponse<int> again = registry.Refresh();
        feature.Enabled = false;
        OperationResponse<int> stopped = registry.Refresh();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(started, Is.EqualTo(OperationResponse<int>.Success(1, "1 feature(s) switched")));
            Assert.That(again, Is.EqualTo(OperationResponse<int>.Success(0, "no change")));
            Assert.That(stopped, Is.EqualTo(OperationResponse<int>.Success(1, "1 feature(s) switched")));
            Assert.That(_trace,
                Is.EqualTo(new[] { "FeatureRegistry: 'a' started", "FeatureRegistry: 'a' stopped" }));
        }
    }

    [Test]
    public void Features_ThatDoNotStart_AreAllNamed()
    {
        var registry = new FeatureRegistry(_trace.Add);
        registry.Add(new Feature { Id = "slow", OnStart = () => false });
        registry.Add(new Feature { Id = "broken", OnStart = () => throw new InvalidOperationException("no") });
        _trace.Clear();

        OperationResponse<int> result = registry.Refresh();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.ToString(), Is.EqualTo("Failed: could not switch: slow, broken"));
            Assert.That(registry.IsRunning("slow"), Is.False);
            Assert.That(_trace, Is.EqualTo(new[]
            {
                "FeatureRegistry: 'slow' Start did not finish",
                "FeatureRegistry: 'broken' Start threw InvalidOperationException: no"
            }));
        }
    }

    [Test]
    public void Features_StopAll_NamesWhatDidNotStop_AndStopsTheRest()
    {
        var registry = new FeatureRegistry(_trace.Add);
        registry.Add(new Feature { Id = "slow", OnStop = () => false });
        registry.Add(new Feature { Id = "good" });
        registry.Add(new Feature { Id = "broken", OnStop = () => throw new InvalidOperationException("no") });
        registry.Add(new Feature { Id = "off", Enabled = false, OnStop = () => false });
        registry.Refresh();
        _trace.Clear();

        OperationResponse<int> result = registry.StopAll();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.ToString(), Is.EqualTo("Failed: could not stop: slow, broken"));
            Assert.That(registry.IsRunning("slow"), Is.True);
            Assert.That(registry.IsRunning("good"), Is.False);
            Assert.That(_trace, Is.EqualTo(new[]
            {
                "FeatureRegistry: 'slow' Stop did not finish",
                "FeatureRegistry: 'broken' Stop threw InvalidOperationException: no"
            }));
        }
    }

    [Test]
    public void Features_StopAll_CountsWhatItStopped()
    {
        var registry = new FeatureRegistry();
        registry.Add(new Feature { Id = "a" });
        registry.Add(new Feature { Id = "b" });
        registry.Refresh();

        Assert.That(registry.StopAll(), Is.EqualTo(OperationResponse<int>.Success(2)));
    }

    [TestCase("aZ z09", "az_z09")]
    [TestCase("A-Z", "a_z")]
    public void ConfigTextSlug_KeepsTheFirstAndLastLetterAndDigit(string text, string expected)
    {
        Assert.That(KyConfigTextRules.Slug(text), Is.EqualTo(expected));
    }

    [Test]
    public void OutlineItems_ThatDifferOnlyInTheFirst_AreNotTheSame()
    {
        Assert.That(KyOutlineRules.SameItems(new[] { "a", "b" }, new[] { "x", "b" }), Is.False);
    }

    [Test]
    public void AdminRules_AnIdThatStartsWithAnUnderscore_IsKept()
    {
        Assert.That(KyAdminRules.FullId("_7"), Is.EqualTo("_7"));
    }

    [Test]
    public void NetworkRules_NoLevel_DoesNotRequireTheMod()
    {
        Assert.That(KyNetworkRules.ModRequired(null), Is.False);
    }

    [TestCase(0, "skill_0")]
    [TestCase(-1, "skill_n1")]
    public void SkillToken_ZeroIsNotNegative(int number, string expected)
    {
        Assert.That(KySkillRules.TokenFor(number), Is.EqualTo(expected));
    }

    [Test]
    public void SkillLevel_NeverGoesBelowZero()
    {
        Assert.That(KySkillRules.LevelAfterLoss(-5f, 0), Is.EqualTo(0f));
    }
}
