// KyMaterialAndEffectRulesTests.cs - the ky material and effect rules tests

using KydlCore.Core;

namespace KydlCore.Tests.Unit;

public class KyMaterialRulesTests
{
    [Test]
    public void IsPlaceholder_NeedsThePrefixOfTheKind()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KyMaterialRules.IsPlaceholder("_REPLACE_Bronze", false), Is.True);
            Assert.That(KyMaterialRules.IsPlaceholder("Bronze", false), Is.False);
            Assert.That(KyMaterialRules.IsPlaceholder("_REPLACE_Bronze", true), Is.False);
            Assert.That(KyMaterialRules.IsPlaceholder("JVLmock_Bronze", true), Is.True);
            Assert.That(KyMaterialRules.IsPlaceholder(null, false), Is.False);
        }
    }

    [Test]
    public void GameMaterialName_DropsThePrefixAndTheInstanceSuffix()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KyMaterialRules.GameMaterialName("_REPLACE_Bronze (Instance)", false), Is.EqualTo("Bronze"));
            Assert.That(KyMaterialRules.GameMaterialName("JVLmock_Wood", true), Is.EqualTo("Wood"));
            Assert.That(KyMaterialRules.GameMaterialName("Wood", false), Is.EqualTo("Wood"));
            Assert.That(KyMaterialRules.GameMaterialName(null, false), Is.EqualTo(""));
        }
    }

    [TestCase(true, true, true, true, KyMaskTarget.PieceTexture)]
    [TestCase(true, true, false, true, KyMaskTarget.StandardTexture)]
    [TestCase(true, true, false, false, KyMaskTarget.Scalars)]
    [TestCase(false, true, true, true, KyMaskTarget.Scalars)]
    [TestCase(true, false, true, true, KyMaskTarget.Scalars)]
    public void MaskTargetFor_UsesTheFirstSlotTheShaderHas(bool use, bool mask, bool piece, bool standard,
        KyMaskTarget expected)
    {
        Assert.That(KyMaterialRules.MaskTargetFor(use, mask, piece, standard), Is.EqualTo(expected));
    }

    [TestCase(KyShaderKind.Piece, "Custom/Piece")]
    [TestCase(KyShaderKind.Vegetation, "Custom/Vegetation")]
    [TestCase(KyShaderKind.StaticRock, "Custom/StaticRock")]
    [TestCase(KyShaderKind.Rug, "Custom/Rug")]
    [TestCase(KyShaderKind.Grass, "Custom/Grass")]
    [TestCase(KyShaderKind.Creature, "Custom/Creature")]
    [TestCase(KyShaderKind.Standard, "Standard")]
    public void ShaderName_IsTheGamesShader(KyShaderKind kind, string expected)
    {
        Assert.That(KyMaterialRules.ShaderName(kind), Is.EqualTo(expected));
    }
}

public class KyOutlineRulesTests
{
    [TestCase(true, false, "Body", true)]
    [TestCase(false, false, "Body", false)]
    [TestCase(true, true, "Body", false)]
    [TestCase(true, false, "Ky_OutlineHull", false)]
    [TestCase(true, false, null, true)]
    public void IsBodyRenderer_SkipsShadowOnlyAndTheOutlinesOwnClones(bool mesh, bool shadowsOnly, string name,
        bool expected)
    {
        Assert.That(KyOutlineRules.IsBodyRenderer(mesh, shadowsOnly, name), Is.EqualTo(expected));
    }

    [Test]
    public void SameItems_ComparesOrderAndNulls()
    {
        int[] one = new[] { 1, 2, 3 };
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KyOutlineRules.SameItems(one, one), Is.True);
            Assert.That(KyOutlineRules.SameItems(one, new[] { 1, 2, 3 }), Is.True);
            Assert.That(KyOutlineRules.SameItems(one, new[] { 1, 3, 2 }), Is.False);
            Assert.That(KyOutlineRules.SameItems(one, new[] { 1, 2 }), Is.False);
            Assert.That(KyOutlineRules.SameItems(one, null), Is.False);
            Assert.That(KyOutlineRules.SameItems<int>(null, null), Is.True);
        }
    }

    [TestCase(2f, 4f)]
    [TestCase(0f, 2f)]
    [TestCase(-3f, 2f)]
    public void ClearWidth_IsTheRingPlusTwoPixels(float width, float expected)
    {
        Assert.That(KyOutlineRules.ClearWidth(width), Is.EqualTo(expected));
    }
}

public class KyStatusEffectRulesTests
{
    [TestCase("SE_Drunk", "name", "kyse_se_drunk_name")]
    [TestCase("Toxic Cloud!", "Tool tip", "kyse_toxic_cloud__tool_tip")]
    [TestCase(null, null, "kyse__")]
    public void TextKey_IsOneValheimWord(string effect, string part, string expected)
    {
        Assert.That(KyStatusEffectRules.TextKey(effect, part), Is.EqualTo(expected));
    }

    [Test]
    public void TextKey_HasOnlyWordCharacters()
    {
        Assert.That(KyStatusEffectRules.TextKey("Ünï-code é", "x y"), Does.Match("^[a-z0-9_]+$"));
    }
}

public class KySkillLossTests
{
    [TestCase(50f, 10, 45f)]
    [TestCase(50f, 0, 50f)]
    [TestCase(50f, 100, 0f)]
    [TestCase(50f, 250, 0f)]
    [TestCase(50f, -5, 50f)]
    [TestCase(0f, 5, 0f)]
    public void LevelAfterLoss_TakesThePercentageWithinZeroToHundred(float level, int loss, float expected)
    {
        Assert.That(KySkillRules.LevelAfterLoss(level, loss), Is.EqualTo(expected).Within(0.0001f));
    }
}
