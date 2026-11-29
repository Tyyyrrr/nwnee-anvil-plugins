using System.Collections.Generic;
using System.Linq;

namespace RollSystem.Tests;

[TestFixture]
public class RollParserTests
{
  private static readonly IReadOnlyList<SkillInfo> StandardSkills =
    new List<SkillInfo>
    {
      new(0, "Empatia wobec zwierząt", "Animal Empathy"),
      new(1, "Koncentracja", "Concentration"),
      new(2, "Unieszkodliwianie pułapek", "Disable Trap"),
      new(3, "Dyscyplina", "Discipline"),
      new(4, "Leczenie", "Heal"),
      new(5, "Ukrywanie się", "Hide"),
      new(6, "Nasłuchiwanie", "Listen"),
      new(7, "Wiedza", "Lore"),
      new(8, "Cichy chód", "Move Silently"),
      new(9, "Otwieranie zamków", "Open Lock"),
      new(10, "Parowanie", "Parry"),
      new(11, "Występy", "Perform"),
      new(12, "Perswazja", "Persuade"),
      new(13, "Kradzież kieszonkowa", "Pick Pocket"),
      new(14, "Przeszukiwanie", "Search"),
      new(15, "Zakładanie pułapek", "Set Trap"),
      new(16, "Czaroznawstwo", "Spellcraft"),
      new(17, "Spostrzegawczość", "Spot"),
      new(18, "Prowokacja", "Taunt"),
      new(19, "Używanie magicznych urządzeń", "Use Magic Device"),
      new(20, "Wycena", "Appraise"),
      new(21, "Upadanie", "Tumble"),
      new(22, "Tworzenie pułapek", "Craft Trap"),
      new(23, "Blef", "Bluff"),
      new(24, "Zastraszanie", "Intimidate"),
      new(25, "Płatnerstwo", "Craft Armor"),
      new(26, "Brusznictwo", "Craft Weapon"),
      new(27, "Jeździectwo", "Ride"),
      new(28, "Wyczucie pobudek", "Sense Motive"),
    };

  [TestCase("@roll")]
  [TestCase("@roll spot")]
  [TestCase("@ROLL d20")]
  [TestCase("  @roll   tajny bluff  ")]
  public void IsRollCommand_RecognizesValidPrefixes(string message)
  {
    Assert.That(RollParser.IsRollCommand(message), Is.True);
  }

  [TestCase("")]
  [TestCase("   ")]
  [TestCase("roll spot")]
  [TestCase("@rollplay spot")]
  [TestCase("hello @roll spot")]
  public void IsRollCommand_RejectsNonRollMessages(string message)
  {
    Assert.That(RollParser.IsRollCommand(message), Is.False);
  }

  [TestCase("@roll", RollRequestKind.Help, false)]
  [TestCase("@roll pomoc", RollRequestKind.Help, false)]
  [TestCase("@roll help", RollRequestKind.Help, false)]
  [TestCase("@roll ?", RollRequestKind.Help, false)]
  [TestCase("@roll tajny", RollRequestKind.Help, true)]
  [TestCase("@roll lista", RollRequestKind.List, false)]
  [TestCase("@roll list", RollRequestKind.List, false)]
  [TestCase("@roll skills", RollRequestKind.List, false)]
  [TestCase("@roll umiejętności", RollRequestKind.List, false)]
  public void Parse_HelpAndListCommands(string cmd, RollRequestKind expectedKind, bool expectedSecret)
  {
    RollRequest req = RollParser.Parse(cmd);
    Assert.Multiple(() =>
    {
      Assert.That(req.Kind, Is.EqualTo(expectedKind));
      Assert.That(req.IsSecret, Is.EqualTo(expectedSecret));
    });
  }

  [TestCase("@roll k2", 1, 2, 0)]
  [TestCase("@roll d2", 1, 2, 0)]
  [TestCase("@roll k20", 1, 20, 0)]
  [TestCase("@roll d20", 1, 20, 0)]
  [TestCase("@roll d100", 1, 100, 0)]
  [TestCase("@roll 1d20", 1, 20, 0)]
  [TestCase("@roll 2d6", 2, 6, 0)]
  [TestCase("@roll 2k6+3", 2, 6, 3)]
  [TestCase("@roll d20 + 15", 1, 20, 15)]
  [TestCase("@roll d20 - 2", 1, 20, -2)]
  [TestCase("@roll 20", 1, 20, 0)]
  [TestCase("@roll 20 + 5", 1, 20, 5)]
  public void Parse_DiceExpressions_PlAndEn(string cmd, int expectedCount, int expectedSides, int expectedBonus)
  {
    RollRequest req = RollParser.Parse(cmd);
    Assert.Multiple(() =>
    {
      Assert.That(req.Kind, Is.EqualTo(RollRequestKind.Dice));
      Assert.That(req.DiceCount, Is.EqualTo(expectedCount));
      Assert.That(req.DiceSides, Is.EqualTo(expectedSides));
      Assert.That(req.BonusModifier, Is.EqualTo(expectedBonus));
    });
  }

  [TestCase("@roll 0d20")]
  [TestCase("@roll 51d20")]
  [TestCase("@roll d1")]
  [TestCase("@roll d1001")]
  [TestCase("@roll 999999999999d20")]
  [TestCase("@roll d20 + 1001")]
  [TestCase("@roll d20 - 1001")]
  [TestCase("@roll d20 + 999999999999")]
  [TestCase("@roll 1")]
  [TestCase("@roll 1001")]
  public void Parse_OutOfRangeOrOverflowDice_ReturnsError(string cmd)
  {
    RollRequest req = RollParser.Parse(cmd);
    Assert.That(req.Kind, Is.EqualTo(RollRequestKind.Error));
    Assert.That(req.ErrorMessage, Is.Not.Empty);
  }

  [TestCase("@roll fort", RollSaveType.Fortitude, 0)]
  [TestCase("@roll wytrz", RollSaveType.Fortitude, 0)]
  [TestCase("@roll wytrwałość + 4", RollSaveType.Fortitude, 4)]
  [TestCase("@roll wytrzymałość + 4", RollSaveType.Fortitude, 4)]
  [TestCase("@roll reflex - 2", RollSaveType.Reflex, -2)]
  [TestCase("@roll will + 10", RollSaveType.Will, 10)]
  [TestCase("@roll wola", RollSaveType.Will, 0)]
  public void Parse_Saves_WithAndWithoutBonus(string cmd, RollSaveType expectedSave, int expectedBonus)
  {
    RollRequest req = RollParser.Parse(cmd);
    Assert.Multiple(() =>
    {
      Assert.That(req.Kind, Is.EqualTo(RollRequestKind.Save));
      Assert.That(req.SaveType, Is.EqualTo(expectedSave));
      Assert.That(req.BonusModifier, Is.EqualTo(expectedBonus));
    });
  }

  [TestCase("@roll str", RollAbilityType.Strength, 0)]
  [TestCase("@roll siła + 3", RollAbilityType.Strength, 3)]
  [TestCase("@roll dex - 1", RollAbilityType.Dexterity, -1)]
  [TestCase("@roll con + 2", RollAbilityType.Constitution, 2)]
  [TestCase("@roll int", RollAbilityType.Intelligence, 0)]
  [TestCase("@roll wis + 5", RollAbilityType.Wisdom, 5)]
  [TestCase("@roll cha - 4", RollAbilityType.Charisma, -4)]
  public void Parse_Abilities_WithAndWithoutBonus(string cmd, RollAbilityType expectedAbility, int expectedBonus)
  {
    RollRequest req = RollParser.Parse(cmd);
    Assert.Multiple(() =>
    {
      Assert.That(req.Kind, Is.EqualTo(RollRequestKind.Ability));
      Assert.That(req.AbilityType, Is.EqualTo(expectedAbility));
      Assert.That(req.BonusModifier, Is.EqualTo(expectedBonus));
    });
  }

  [TestCase("animal", 0)]
  [TestCase("appraise", 20)]
  [TestCase("bluff", 23)]
  [TestCase("conc", 1)]
  [TestCase("distrap", 2)]
  [TestCase("disc", 3)]
  [TestCase("heal", 4)]
  [TestCase("hide", 5)]
  [TestCase("intim", 24)]
  [TestCase("listen", 6)]
  [TestCase("lore", 7)]
  [TestCase("ms", 8)]
  [TestCase("lock", 9)]
  [TestCase("parry", 10)]
  [TestCase("perform", 11)]
  [TestCase("persuade", 12)]
  [TestCase("pp", 13)]
  [TestCase("search", 14)]
  [TestCase("sense", 28)]
  [TestCase("spell", 16)]
  [TestCase("spot", 17)]
  [TestCase("settrap", 15)]
  [TestCase("taunt", 18)]
  [TestCase("tumble", 21)]
  [TestCase("umd", 19)]
  public void LiveServerAliases_ResolveToExactSkillId(string alias, int expectedSkillId)
  {
    RollRequest req = RollParser.Parse($"@roll {alias}");
    Assert.Multiple(() =>
    {
      Assert.That(req.Kind, Is.EqualTo(RollRequestKind.Skill));
      Assert.That(req.DirectSkillId, Is.EqualTo(expectedSkillId));
    });

    SkillResolution res = RollParser.ResolveSkill(req.SkillQuery, req.DirectSkillId, StandardSkills);
    Assert.Multiple(() =>
    {
      Assert.That(res.Status, Is.EqualTo(SkillResolutionStatus.Found));
      Assert.That(res.MatchedSkill?.Id, Is.EqualTo(expectedSkillId));
    });
  }

  [TestCase("@roll spot + 15", 17, 15, false)]
  [TestCase("@roll spot +15", 17, 15, false)]
  [TestCase("@roll spot+15", 17, 15, false)]
  [TestCase("@roll spot - 3", 17, -3, false)]
  [TestCase("@roll move silently + 5", 8, 5, false)]
  [TestCase("@roll cichy chód - 2", 8, -2, false)]
  [TestCase("@roll tajny spot + 15", 17, 15, true)]
  [TestCase("@roll mg spot + 15", 17, 15, true)]
  [TestCase("@roll spot + 15 mg", 17, 15, true)]
  [TestCase("@roll spot + 15 dm", 17, 15, true)]
  [TestCase("@roll secret spot + 15", 17, 15, true)]
  public void Parse_SkillWithBonusAndSecretFlags(string cmd, int expectedSkillId, int expectedBonus, bool expectedSecret)
  {
    RollRequest req = RollParser.Parse(cmd);
    Assert.Multiple(() =>
    {
      Assert.That(req.Kind, Is.EqualTo(RollRequestKind.Skill));
      Assert.That(req.DirectSkillId, Is.EqualTo(expectedSkillId));
      Assert.That(req.BonusModifier, Is.EqualTo(expectedBonus));
      Assert.That(req.IsSecret, Is.EqualTo(expectedSecret));
    });
  }

  [TestCase("@roll spot +")]
  [TestCase("@roll spot + abc")]
  [TestCase("@roll +15")]
  [TestCase("@roll -1k20")]
  [TestCase("@roll k20+5+3")]
  [TestCase("@roll spot + 1001")]
  [TestCase("@roll spot - 1001")]
  public void Parse_InvalidModifiers_ReturnError(string cmd)
  {
    RollRequest req = RollParser.Parse(cmd);
    Assert.That(req.Kind, Is.EqualTo(RollRequestKind.Error));
    Assert.That(req.ErrorMessage, Is.Not.Empty);
  }

  [Test]
  public void ResolveSkill_SupportsExactPrefixContainsAmbiguousAndNotFound()
  {
    SkillResolution exactDiacritics = RollParser.ResolveSkill(RollParser.NormalizeText("Spostrzegawczość"), null, StandardSkills);
    Assert.That(exactDiacritics.Status, Is.EqualTo(SkillResolutionStatus.Found));
    Assert.That(exactDiacritics.MatchedSkill?.Id, Is.EqualTo(17));

    SkillResolution prefixUnique = RollParser.ResolveSkill("czaroz", null, StandardSkills);
    Assert.That(prefixUnique.Status, Is.EqualTo(SkillResolutionStatus.Found));
    Assert.That(prefixUnique.MatchedSkill?.Id, Is.EqualTo(16));

    SkillResolution containsUnique = RollParser.ResolveSkill("kieszonk", null, StandardSkills);
    Assert.That(containsUnique.Status, Is.EqualTo(SkillResolutionStatus.Found));
    Assert.That(containsUnique.MatchedSkill?.Id, Is.EqualTo(13));

    SkillResolution ambiguous = RollParser.ResolveSkill("craft", null, StandardSkills);
    Assert.That(ambiguous.Status, Is.EqualTo(SkillResolutionStatus.Ambiguous));
    Assert.That(ambiguous.Candidates.Select(c => c.Id), Is.EquivalentTo(new[] { 22, 25, 26 }));

    SkillResolution notFound = RollParser.ResolveSkill("nieistniejaca", null, StandardSkills);
    Assert.That(notFound.Status, Is.EqualTo(SkillResolutionStatus.NotFound));
  }
}
