using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RollSystem
{
  /// <summary>
  /// Formatowanie komunikatów rzutów w jednolitym stylu BS: (k20) + wartość [+ bonus] = wynik.
  /// </summary>
  public static class RollFormatter
  {
    private static readonly Func<string, RollColorRole, string> IdentityColorizer = static (text, _) => text;

    public static string FormatSigned(int value) => value >= 0 ? $"+ {value}" : $"- {Math.Abs(value)}";

    public static string FormatCheckRoll(
      string label,
      RollColorRole labelRole,
      int dieRoll,
      int baseMod,
      int bonusMod = 0,
      Func<string, RollColorRole, string>? colorize = null)
    {
      var c = colorize ?? IdentityColorizer;
      int total = dieRoll + baseMod + bonusMod;
      string bonusPart = bonusMod != 0 ? $" {FormatSigned(bonusMod)}" : string.Empty;

      return c("*wykonuje rzut na ", RollColorRole.BaseText)
        + c(label, labelRole)
        + c($" z wynikiem: ({dieRoll}) {FormatSigned(baseMod)}{bonusPart} = ", RollColorRole.BaseText)
        + c(total.ToString(), RollColorRole.Result)
        + c("*", RollColorRole.BaseText);
    }

    public static string FormatDiceRoll(
      int count,
      int sides,
      IReadOnlyList<int> rolls,
      int bonusMod = 0,
      Func<string, RollColorRole, string>? colorize = null)
    {
      var c = colorize ?? IdentityColorizer;
      int sum = rolls.Sum();
      int total = sum + bonusMod;
      string diceLabel = c($"{count}k{sides}", RollColorRole.AbilityOrDice);

      if (count == 1 && bonusMod == 0)
      {
        return c("*rzuca kością ", RollColorRole.BaseText)
          + diceLabel
          + c(" z wynikiem: (", RollColorRole.BaseText)
          + c(total.ToString(), RollColorRole.Result)
          + c(")*", RollColorRole.BaseText);
      }

      string rollsInner = string.Join(" + ", rolls);
      string modPart = bonusMod != 0 ? $" {FormatSigned(bonusMod)}" : string.Empty;
      return c("*rzuca kością ", RollColorRole.BaseText)
        + diceLabel
        + c($" z wynikiem: ({rollsInner}){modPart} = ", RollColorRole.BaseText)
        + c(total.ToString(), RollColorRole.Result)
        + c("*", RollColorRole.BaseText);
    }

    public static string FormatUntrainedSkill(
      string label,
      Func<string, RollColorRole, string>? colorize = null)
    {
      var c = colorize ?? IdentityColorizer;
      return c("*próbuje wykonać rzut na ", RollColorRole.BaseText)
        + c(label, RollColorRole.SkillOrSave)
        + c(", ale brakuje wyszkolenia*", RollColorRole.BaseText);
    }

    public static string FormatHelpText()
    {
      return string.Join("\n",
        "Dostępne rzuty:",
        string.Empty,
        "k2, k3, k4, k6, k8, k10, k12, k20, k100 (lub d2..d100, np. 2d6) - Rzuć kością",
        "str, dex, con, int, wis, cha - Rzuć kością k20 + modyfikator cechy",
        "reflex, will, fort - Rzuć kością k20 + rzut obronny",
        "animal, appraise, bluff, conc, distrap, disc, heal, hide, intim, listen, lore, ms, lock, parry, perform, persuade, pp, search, sense, spell, spot, settrap, taunt, tumble, umd - Rzuć kością k20 + modyfikator umiejętności",
        string.Empty,
        "Dodatkowe opcje:",
        "+N / -N - Dodaj modyfikator do dowolnego rzutu (np. @roll spot + 15, @roll d20 - 2)",
        "tajny / mg / dm - Tajny rzut widoczny tylko dla Ciebie i MG (np. @roll mg spot)",
        "lista - Wyświetl pełną listę umiejętności"
      );
    }

    public static string FormatSkillsList(IReadOnlyList<SkillInfo> availableSkills)
    {
      var items = availableSkills
        .Where(s => !string.IsNullOrEmpty(s.DisplayName))
        .Select(s =>
        {
          string alias = RollParser.PrimarySkillAliases.TryGetValue(s.Id, out string? primary)
            ? primary
            : s.EnglishName.ToLowerInvariant();
          return (Alias: alias, s.DisplayName);
        })
        .OrderBy(x => x.Alias, StringComparer.OrdinalIgnoreCase)
        .ToList();

      var sb = new StringBuilder("Dostępne umiejętności:");
      foreach (var item in items)
      {
        sb.Append($"\n{item.Alias} - {item.DisplayName}");
      }

      sb.Append("\n\nDziałają też polskie i pełne angielskie nazwy.");
      return sb.ToString();
    }
  }
}
