// KySkillRules (D-104): a mod skill's number is Valheim's GetStableHashCode of its identifier, so saved skill levels
// keep their skill.

using KydlCore.Core;

namespace KydlCore.Tests.Unit;

public class KySkillRulesTests
{
    [Test]
    public void TypeNumber_IsTheGamesStableHash()
    {
        using (Assert.EnterMultipleScope())
        {
            // values computed with the game's algorithm (StringExtensionMethods.GetStableHashCode, Valheim 1.0.21)
            Assert.That(KySkillRules.TypeNumber("Hammer"), Is.EqualTo(200814284));
            Assert.That(KySkillRules.TypeNumber("GunPowdered.Muskets"), Is.EqualTo(-2030942280));
            Assert.That(KySkillRules.TypeNumber(""), Is.EqualTo(371857150));
            Assert.That(KySkillRules.TypeNumber(null), Is.EqualTo(KySkillRules.TypeNumber("")));
            Assert.That(KySkillRules.TypeNumber("a"), Is.Not.EqualTo(KySkillRules.TypeNumber("b")));
        }
    }

    [Test]
    public void SafeSkillText_RespellsANegativeNumber()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KySkillRules.SafeSkillText("$msg_skillup $skill_-1977943704: 1"),
                Is.EqualTo("$msg_skillup $skill_n1977943704: 1"));
            Assert.That(KySkillRules.SafeSkillText("$skill_200814284"), Is.EqualTo("$skill_200814284"));
            Assert.That(KySkillRules.SafeSkillText("$skill_-5 and $skill_-6"), Is.EqualTo("$skill_n5 and $skill_n6"));
            Assert.That(KySkillRules.SafeSkillText(null), Is.Null);
            Assert.That(KySkillRules.SafeSkillText(""), Is.EqualTo(""));
        }
    }

    [Test]
    public void TokenFor_MatchesTheRespelledText()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KySkillRules.TokenFor(-1977943704), Is.EqualTo("skill_n1977943704"));
            Assert.That(KySkillRules.TokenFor(42), Is.EqualTo("skill_42"));
            Assert.That(KySkillRules.TokenFor(int.MinValue), Is.EqualTo("skill_n2147483648"));
            Assert.That(KySkillRules.SafeSkillText("$" + KySkillRules.TokenFor(-77)), Is.EqualTo("$skill_n77"));
        }
    }
}
