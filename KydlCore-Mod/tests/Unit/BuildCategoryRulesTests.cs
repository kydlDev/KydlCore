// BuildCategoryRules (D-181): KydlCore's build-category numbers next to any other mod that adds categories, without
// knowing that mod.

using KydlCore.Features.Items.Domain;

namespace KydlCore.Tests.Unit;

public class BuildCategoryRulesTests
{
    private const int All = 100;

    // Valheim 1.0.21: Misc 0 .. Meads 8, Max 9 (end marker), All 100 (not a real category)
    private static readonly int[] Vanilla = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 100 };

    [Test]
    public void NextNumber_IsAboveEveryListedOne_AlsoAnotherModsCategories()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(BuildCategoryRules.NextNumber(Vanilla, All), Is.EqualTo(10),
                "first custom category after the vanilla Max marker");
            Assert.That(BuildCategoryRules.NextNumber(new[] { 0, 1, 9, 100, 10, 11 }, All), Is.EqualTo(12),
                "another mod already holds 10 and 11");
            Assert.That(BuildCategoryRules.NextNumber(new[] { 0, 9, 100, 15 }, All), Is.EqualTo(16),
                "a gap below is never reused: no clash with a number in use");
            Assert.That(BuildCategoryRules.NextNumber(new[] { 0, 9, 99, 100 }, All), Is.EqualTo(101),
                "'All' itself is jumped over");
            Assert.That(BuildCategoryRules.NextNumber(new[] { 100, 104 }, All), Is.EqualTo(105),
                "numbers above 'All' count too");
            Assert.That(BuildCategoryRules.NextNumber(new int[0], All), Is.EqualTo(0));
            Assert.That(BuildCategoryRules.NextNumber(null, All), Is.EqualTo(0));
        }
    }

    [Test]
    public void Slots_CoverTheHighestListedNumber_AllSkipped()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(BuildCategoryRules.Slots(Vanilla, All), Is.EqualTo(10), "vanilla: same size as before D-181");
            Assert.That(BuildCategoryRules.Slots(new[] { 0, 9, 100, 10 }, All), Is.EqualTo(11), "one custom category");
            Assert.That(BuildCategoryRules.Slots(new[] { 0, 9, 100, 10, 11, 12 }, All), Is.EqualTo(13),
                "ours and another mod's");
            Assert.That(BuildCategoryRules.Slots(new[] { 100 }, All), Is.EqualTo(0));
            Assert.That(BuildCategoryRules.Slots(null, All), Is.EqualTo(0));
        }
    }

    [Test]
    public void MissingValues_AddsOnlyWhatIsNotListed()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(BuildCategoryRules.MissingValues(Vanilla, new[] { 10 }), Is.EqualTo(new[] { 10 }));
            Assert.That(BuildCategoryRules.MissingValues(new[] { 0, 9, 100, 10 }, new[] { 10, 11 }),
                Is.EqualTo(new[] { 11 }), "10 is already listed (twice changes nothing)");
            Assert.That(BuildCategoryRules.MissingValues(Vanilla, new[] { 12, 12 }), Is.EqualTo(new[] { 12 }),
                "never twice from our own list either");
            Assert.That(BuildCategoryRules.MissingValues(Vanilla, null), Is.Empty);
            Assert.That(BuildCategoryRules.MissingValues(null, new[] { 3 }), Is.EqualTo(new[] { 3 }));
        }
    }

    [Test]
    public void MissingNames_AddsOnlyWhatIsNotListed_CaseSensitive()
    {
        string[] names = { "Misc", "Crafting", "Max", "All", "OtherModTab" };
        using (Assert.EnterMultipleScope())
        {
            Assert.That(BuildCategoryRules.MissingNames(names, new[] { "KY-Items" }), Is.EqualTo(new[] { "KY-Items" }));
            Assert.That(BuildCategoryRules.MissingNames(new[] { "Misc", "KY-Items" }, new[] { "KY-Items" }), Is.Empty,
                "another mod already lists it");
            Assert.That(BuildCategoryRules.MissingNames(names, new[] { "ky-items" }), Is.EqualTo(new[] { "ky-items" }),
                "Enum.GetNames is case-sensitive");
            Assert.That(BuildCategoryRules.MissingNames(names, new[] { "A", null, "A" }), Is.EqualTo(new[] { "A" }),
                "null and repeats skipped");
            Assert.That(BuildCategoryRules.MissingNames(null, null), Is.Empty);
        }
    }
}
