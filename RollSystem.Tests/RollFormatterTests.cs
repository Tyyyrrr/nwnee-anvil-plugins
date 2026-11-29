using System.Collections.Generic;

namespace RollSystem.Tests;

[TestFixture]
public class RollFormatterTests
{
  [Test]
  public void FormatCheckRoll_SkillAndSave_AlwaysPutsDieInParenthesesFirst()
  {
    string spellcraft = RollFormatter.FormatCheckRoll("Czaroznawstwo", RollColorRole.SkillOrSave, dieRoll: 20, baseMod: 24);
    Assert.That(spellcraft, Is.EqualTo("*wykonuje rzut na Czaroznawstwo z wynikiem: (20) + 24 = 44*"));

    string fortitude = RollFormatter.FormatCheckRoll("Wytrwałość", RollColorRole.SkillOrSave, dieRoll: 8, baseMod: 5);
    Assert.That(fortitude, Is.EqualTo("*wykonuje rzut na Wytrwałość z wynikiem: (8) + 5 = 13*"));

    string strength = RollFormatter.FormatCheckRoll("Siła", RollColorRole.AbilityOrDice, dieRoll: 9, baseMod: 0);
    Assert.That(strength, Is.EqualTo("*wykonuje rzut na Siła z wynikiem: (9) + 0 = 9*"));
  }

  [Test]
  public void FormatCheckRoll_NegativeBaseModifier_UsesMinusSignCleanly()
  {
    string result = RollFormatter.FormatCheckRoll("Zręczność", RollColorRole.AbilityOrDice, dieRoll: 15, baseMod: -2);
    Assert.That(result, Is.EqualTo("*wykonuje rzut na Zręczność z wynikiem: (15) - 2 = 13*"));
  }

  [Test]
  public void FormatCheckRoll_WithPositiveAndNegativeExtraBonus_IncludesBonusAndCorrectSum()
  {
    string plusBonus = RollFormatter.FormatCheckRoll("Spostrzegawczość", RollColorRole.SkillOrSave, dieRoll: 12, baseMod: 8, bonusMod: 15);
    Assert.That(plusBonus, Is.EqualTo("*wykonuje rzut na Spostrzegawczość z wynikiem: (12) + 8 + 15 = 35*"));

    string minusBonus = RollFormatter.FormatCheckRoll("Spostrzegawczość", RollColorRole.SkillOrSave, dieRoll: 12, baseMod: 8, bonusMod: -3);
    Assert.That(minusBonus, Is.EqualTo("*wykonuje rzut na Spostrzegawczość z wynikiem: (12) + 8 - 3 = 17*"));

    string negativeBaseAndMinusBonus = RollFormatter.FormatCheckRoll("Charyzma", RollColorRole.AbilityOrDice, dieRoll: 10, baseMod: -1, bonusMod: -2);
    Assert.That(negativeBaseAndMinusBonus, Is.EqualTo("*wykonuje rzut na Charyzma z wynikiem: (10) - 1 - 2 = 7*"));
  }

  [Test]
  public void FormatDiceRoll_SingleAndMultipleDice_WithAndWithoutBonus()
  {
    string singleNoMod = RollFormatter.FormatDiceRoll(1, 20, new[] { 14 });
    Assert.That(singleNoMod, Is.EqualTo("*rzuca kością 1k20 z wynikiem: (14)*"));

    string singleWithPlus = RollFormatter.FormatDiceRoll(1, 20, new[] { 14 }, bonusMod: 15);
    Assert.That(singleWithPlus, Is.EqualTo("*rzuca kością 1k20 z wynikiem: (14) + 15 = 29*"));

    string singleWithMinus = RollFormatter.FormatDiceRoll(1, 20, new[] { 14 }, bonusMod: -2);
    Assert.That(singleWithMinus, Is.EqualTo("*rzuca kością 1k20 z wynikiem: (14) - 2 = 12*"));

    string multiNoMod = RollFormatter.FormatDiceRoll(2, 6, new[] { 4, 5 });
    Assert.That(multiNoMod, Is.EqualTo("*rzuca kością 2k6 z wynikiem: (4 + 5) = 9*"));

    string multiWithMod = RollFormatter.FormatDiceRoll(2, 6, new[] { 4, 5 }, bonusMod: 3);
    Assert.That(multiWithMod, Is.EqualTo("*rzuca kością 2k6 z wynikiem: (4 + 5) + 3 = 12*"));
  }

  [Test]
  public void FormatUntrainedSkill_MatchesExpectedStyle()
  {
    string msg = RollFormatter.FormatUntrainedSkill("Używanie magicznych urządzeń");
    Assert.That(msg, Is.EqualTo("*próbuje wykonać rzut na Używanie magicznych urządzeń, ale brakuje wyszkolenia*"));
  }

  [Test]
  public void FormatCheckRoll_AppliesColorizerToBaseLabelAndResult()
  {
    string colored = RollFormatter.FormatCheckRoll(
      "Spostrzegawczość",
      RollColorRole.SkillOrSave,
      dieRoll: 11,
      baseMod: 6,
      bonusMod: 2,
      (txt, role) => $"[{role}:{txt}]");

    Assert.That(
      colored,
      Is.EqualTo("[BaseText:*wykonuje rzut na ][SkillOrSave:Spostrzegawczość][BaseText: z wynikiem: (11) + 6 + 2 = ][Result:19][BaseText:*]"));
  }

  [Test]
  public void FormatHelpText_IsCleanWithoutAwkwardRollHeader()
  {
    string help = RollFormatter.FormatHelpText();

    Assert.Multiple(() =>
    {
      Assert.That(help, Does.StartWith("Dostępne rzuty:\n"));
      Assert.That(help, Does.Not.Contain("(@roll):"));
      Assert.That(help, Does.Contain("+N / -N"));
      Assert.That(help, Does.Contain("tajny / mg / dm"));
      Assert.That(help, Does.Contain("lista - Wyświetl pełną listę umiejętności"));
    });
  }

  [Test]
  public void FormatSkillsList_OmitsNumericIdsAndSortsAlphabeticallyByAlias()
  {
    var sampleSkills = new List<SkillInfo>
    {
      new(17, "Spostrzegawczość", "Spot"),
      new(8, "Cichy chód", "Move Silently"),
      new(0, "Znajomość dziczy", "Animal Empathy"),
      new(9, "Otwieranie zamków", "Open Lock"),
      new(2, string.Empty, "Hidden Empty Skill"),
    };

    string list = RollFormatter.FormatSkillsList(sampleSkills);

    Assert.Multiple(() =>
    {
      Assert.That(list, Does.StartWith("Dostępne umiejętności:\n"));
      Assert.That(list, Does.Not.Contain("(@roll):"));
      Assert.That(list, Does.Not.Contain("0:"));
      Assert.That(list, Does.Not.Contain("17:"));
      Assert.That(list, Does.Not.Contain("Skróty BS:"));
      Assert.That(list, Does.Not.Contain("Hidden Empty Skill"));
      Assert.That(list, Does.Contain("animal - Znajomość dziczy\nlock - Otwieranie zamków\nms - Cichy chód\nspot - Spostrzegawczość"));
      Assert.That(list, Does.EndWith("Działają też polskie i pełne angielskie nazwy."));
    });
  }
}
