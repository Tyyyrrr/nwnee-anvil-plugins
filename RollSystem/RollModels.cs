using System.Collections.Generic;

namespace RollSystem
{
  public enum RollSaveType
  {
    Fortitude,
    Reflex,
    Will
  }

  public enum RollAbilityType
  {
    Strength,
    Dexterity,
    Constitution,
    Intelligence,
    Wisdom,
    Charisma
  }

  public enum RollRequestKind
  {
    Help,
    List,
    Dice,
    Save,
    Ability,
    Skill,
    Error
  }

  public enum RollColorRole
  {
    BaseText,
    SkillOrSave,
    AbilityOrDice,
    Result
  }

  public sealed record SkillInfo(int Id, string DisplayName, string EnglishName);

  public enum SkillResolutionStatus
  {
    Found,
    NotFound,
    Ambiguous
  }

  public sealed record SkillResolution(
    SkillResolutionStatus Status,
    SkillInfo? MatchedSkill,
    IReadOnlyList<SkillInfo> Candidates);

  public sealed record RollRequest(
    RollRequestKind Kind,
    bool IsSecret = false,
    int DiceCount = 0,
    int DiceSides = 0,
    int BonusModifier = 0,
    RollSaveType? SaveType = null,
    RollAbilityType? AbilityType = null,
    string Label = "",
    string SkillQuery = "",
    int? DirectSkillId = null,
    string ErrorMessage = "");
}
