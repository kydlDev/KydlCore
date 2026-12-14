// KyRecipeTextRules (KydlCore 1.3.0): the ingredients of a recipe as text in a config file.

using KydlCore.Features.Items.Domain;

namespace KydlCore.Tests.Unit;

public class KyRecipeTextRulesTests
{
    [Test]
    public void Parse_ReadsItemAmountAndOptionalLevelAmount()
    {
        RecipeIngredient[] list = KyRecipeTextRules.Parse("Wood:10, Stone:5, Flint:2:1", out int skipped);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(skipped, Is.EqualTo(0));
            Assert.That(list.Length, Is.EqualTo(3));
            Assert.That((list[0].Item, list[0].Amount, list[0].AmountPerLevel), Is.EqualTo(("Wood", 10, 0)));
            Assert.That((list[2].Item, list[2].Amount, list[2].AmountPerLevel), Is.EqualTo(("Flint", 2, 1)));
        }
    }

    [TestCase("Wood")]
    [TestCase("Wood:x")]
    [TestCase("Wood:0")]
    [TestCase("Wood:-3")]
    [TestCase(":4")]
    [TestCase("Wood:1:2:3")]
    [TestCase("Wood:1:z")]
    public void Parse_SkipsAPartThatIsNotItemAndNumber(string text)
    {
        RecipeIngredient[] list = KyRecipeTextRules.Parse(text, out int skipped);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(list, Is.Empty);
            Assert.That(skipped, Is.EqualTo(1));
        }
    }

    [Test]
    public void Parse_KeepsTheGoodPartsAndCountsTheBadOnes()
    {
        RecipeIngredient[] list = KyRecipeTextRules.Parse("Wood:3, ,bad, Stone:2", out int skipped);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(list.Length, Is.EqualTo(2));
            Assert.That(skipped, Is.EqualTo(1), "the empty part is not counted, 'bad' is");
        }
    }

    [Test]
    public void Parse_EmptyAndNull_GiveNothing()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KyRecipeTextRules.Parse("", out int a), Is.Empty);
            Assert.That(KyRecipeTextRules.Parse(null, out int b), Is.Empty);
            Assert.That((a, b), Is.EqualTo((0, 0)));
        }
    }

    [Test]
    public void Format_WritesWhatParseReads()
    {
        var resources = new[]
        {
            new RecipeIngredient("Wood", 10, 0), new RecipeIngredient("Flint", 2, 1), new RecipeIngredient("", 5, 0)
        };
        string text = KyRecipeTextRules.Format(resources);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(text, Is.EqualTo("Wood:10, Flint:2:1"));
            Assert.That(KyRecipeTextRules.Format(KyRecipeTextRules.Parse(text, out _)), Is.EqualTo(text));
            Assert.That(KyRecipeTextRules.Format(null), Is.EqualTo(""));
        }
    }
}
