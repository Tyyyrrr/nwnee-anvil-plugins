using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace RollSystem
{
  /// <summary>
  /// Parsowanie komend @roll oraz mapowanie polskich, angielskich i serwerowych aliasów rzutów.
  /// </summary>
  public static class RollParser
  {
    public const int MinDiceCount = 1;
    public const int MaxDiceCount = 50;
    public const int MinDiceSides = 2;
    public const int MaxDiceSides = 1000;
    public const int MinModifier = -1000;
    public const int MaxModifier = 1000;

    private static readonly Regex TrailingModifierRegex =
      new(@"^(?<core>.+?)\s*(?<sign>[+-])\s*(?<num>\d+)$", RegexOptions.Compiled);

    private static readonly Regex DiceCoreRegex =
      new(@"^(\d*)[kd](\d+)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex PureIntRegex =
      new(@"^(\d+)$", RegexOptions.Compiled);

    public static readonly IReadOnlyDictionary<string, (RollSaveType Save, string Label)> SaveAliases =
      new Dictionary<string, (RollSaveType Save, string Label)>
      {
        ["wytrwalosc"] = (RollSaveType.Fortitude, "Wytrwałość"),
        ["wytrzymalosc"] = (RollSaveType.Fortitude, "Wytrwałość"),
        ["wytrz"] = (RollSaveType.Fortitude, "Wytrwałość"),
        ["wyt"] = (RollSaveType.Fortitude, "Wytrwałość"),
        ["fort"] = (RollSaveType.Fortitude, "Wytrwałość"),
        ["fortitude"] = (RollSaveType.Fortitude, "Wytrwałość"),

        ["refleks"] = (RollSaveType.Reflex, "Refleks"),
        ["ref"] = (RollSaveType.Reflex, "Refleks"),
        ["reflex"] = (RollSaveType.Reflex, "Refleks"),

        ["wola"] = (RollSaveType.Will, "Wola"),
        ["wole"] = (RollSaveType.Will, "Wola"),
        ["wol"] = (RollSaveType.Will, "Wola"),
        ["wil"] = (RollSaveType.Will, "Wola"),
        ["will"] = (RollSaveType.Will, "Wola"),
      };

    public static readonly IReadOnlyDictionary<string, (RollAbilityType Ability, string Label)> AbilityAliases =
      new Dictionary<string, (RollAbilityType Ability, string Label)>
      {
        ["sila"] = (RollAbilityType.Strength, "Siła"),
        ["sil"] = (RollAbilityType.Strength, "Siła"),
        ["str"] = (RollAbilityType.Strength, "Siła"),
        ["strength"] = (RollAbilityType.Strength, "Siła"),

        ["zrecznosc"] = (RollAbilityType.Dexterity, "Zręczność"),
        ["zrecz"] = (RollAbilityType.Dexterity, "Zręczność"),
        ["zr"] = (RollAbilityType.Dexterity, "Zręczność"),
        ["dex"] = (RollAbilityType.Dexterity, "Zręczność"),
        ["dexterity"] = (RollAbilityType.Dexterity, "Zręczność"),

        ["kondycja"] = (RollAbilityType.Constitution, "Kondycja"),
        ["kond"] = (RollAbilityType.Constitution, "Kondycja"),
        ["kon"] = (RollAbilityType.Constitution, "Kondycja"),
        ["budowa"] = (RollAbilityType.Constitution, "Kondycja"),
        ["con"] = (RollAbilityType.Constitution, "Kondycja"),
        ["constitution"] = (RollAbilityType.Constitution, "Kondycja"),

        ["inteligencja"] = (RollAbilityType.Intelligence, "Inteligencja"),
        ["intel"] = (RollAbilityType.Intelligence, "Inteligencja"),
        ["int"] = (RollAbilityType.Intelligence, "Inteligencja"),
        ["intelligence"] = (RollAbilityType.Intelligence, "Inteligencja"),

        ["madrosc"] = (RollAbilityType.Wisdom, "Mądrość"),
        ["madr"] = (RollAbilityType.Wisdom, "Mądrość"),
        ["mdr"] = (RollAbilityType.Wisdom, "Mądrość"),
        ["md"] = (RollAbilityType.Wisdom, "Mądrość"),
        ["wis"] = (RollAbilityType.Wisdom, "Mądrość"),
        ["wisdom"] = (RollAbilityType.Wisdom, "Mądrość"),

        ["charyzma"] = (RollAbilityType.Charisma, "Charyzma"),
        ["char"] = (RollAbilityType.Charisma, "Charyzma"),
        ["cha"] = (RollAbilityType.Charisma, "Charyzma"),
        ["ch"] = (RollAbilityType.Charisma, "Charyzma"),
        ["charisma"] = (RollAbilityType.Charisma, "Charyzma"),
      };

    public static readonly IReadOnlyDictionary<int, string> CanonicalEnglishSkills =
      new Dictionary<int, string>
      {
        [0] = "Animal Empathy",
        [1] = "Concentration",
        [2] = "Disable Trap",
        [3] = "Discipline",
        [4] = "Heal",
        [5] = "Hide",
        [6] = "Listen",
        [7] = "Lore",
        [8] = "Move Silently",
        [9] = "Open Lock",
        [10] = "Parry",
        [11] = "Perform",
        [12] = "Persuade",
        [13] = "Pick Pocket",
        [14] = "Search",
        [15] = "Set Trap",
        [16] = "Spellcraft",
        [17] = "Spot",
        [18] = "Taunt",
        [19] = "Use Magic Device",
        [20] = "Appraise",
        [21] = "Tumble",
        [22] = "Craft Trap",
        [23] = "Bluff",
        [24] = "Intimidate",
        [25] = "Craft Armor",
        [26] = "Craft Weapon",
        [27] = "Ride",
        [28] = "Sense Motive",
      };

    public static readonly IReadOnlyDictionary<int, string> PrimarySkillAliases =
      new Dictionary<int, string>
      {
        [0] = "animal",
        [1] = "conc",
        [2] = "distrap",
        [3] = "disc",
        [4] = "heal",
        [5] = "hide",
        [6] = "listen",
        [7] = "lore",
        [8] = "ms",
        [9] = "lock",
        [10] = "parry",
        [11] = "perform",
        [12] = "persuade",
        [13] = "pp",
        [14] = "search",
        [15] = "settrap",
        [16] = "spell",
        [17] = "spot",
        [18] = "taunt",
        [19] = "umd",
        [20] = "appraise",
        [21] = "tumble",
        [22] = "craft trap",
        [23] = "bluff",
        [24] = "intim",
        [25] = "craft armor",
        [26] = "craft weapon",
        [27] = "ride",
        [28] = "sense",
      };

    public static readonly IReadOnlyDictionary<string, int> SkillIdAliases =
      new Dictionary<string, int>
      {
        ["animal empathy"] = 0, ["animalempathy"] = 0, ["animal"] = 0, ["ae"] = 0, ["empathy"] = 0, ["empatia"] = 0, ["zwierzeta"] = 0,
        ["concentration"] = 1, ["conc"] = 1, ["konc"] = 1,
        ["disable trap"] = 2, ["disabletrap"] = 2, ["distrap"] = 2, ["dt"] = 2, ["disable"] = 2, ["rozbrajanie"] = 2, ["unieszkodliwianie"] = 2,
        ["discipline"] = 3, ["disc"] = 3, ["athletics"] = 3, ["ath"] = 3, ["dyscyplina"] = 3, ["dys"] = 3, ["atletyka"] = 3, ["atl"] = 3,
        ["heal"] = 4, ["leczenie"] = 4, ["lecz"] = 4,
        ["hide"] = 5, ["ukrywanie"] = 5, ["ukry"] = 5,
        ["listen"] = 6, ["list"] = 6, ["nasluchiwanie"] = 6, ["nasl"] = 6,
        ["lore"] = 7, ["wiedza"] = 7, ["wiedz"] = 7,
        ["move silently"] = 8, ["move silent"] = 8, ["movesilently"] = 8, ["movesilent"] = 8, ["ms"] = 8, ["cichy"] = 8, ["cichy chod"] = 8,
        ["open lock"] = 9, ["openlock"] = 9, ["lock"] = 9, ["ol"] = 9, ["lockpick"] = 9, ["otw"] = 9, ["zamki"] = 9,
        ["parry"] = 10, ["parowanie"] = 10, ["par"] = 10,
        ["perform"] = 11, ["perf"] = 11, ["aktorstwo"] = 11, ["aktor"] = 11, ["wystepy"] = 11,
        ["persuade"] = 12, ["pers"] = 12, ["perswazja"] = 12,
        ["pick pocket"] = 13, ["pickpocket"] = 13, ["pp"] = 13, ["sleight of hand"] = 13, ["soh"] = 13, ["kradziez"] = 13, ["zreczna dlon"] = 13,
        ["search"] = 14, ["przeszukiwanie"] = 14, ["przesz"] = 14,
        ["set trap"] = 15, ["settrap"] = 15, ["st"] = 15, ["pulapki"] = 15,
        ["spellcraft"] = 16, ["spell"] = 16, ["sc"] = 16, ["czaroznawstwo"] = 16, ["czar"] = 16,
        ["spot"] = 17, ["spostrzegawczosc"] = 17, ["spost"] = 17,
        ["taunt"] = 18, ["prowokacja"] = 18, ["prow"] = 18,
        ["use magic device"] = 19, ["usemagicdevice"] = 19, ["umd"] = 19, ["umu"] = 19,
        ["appraise"] = 20, ["app"] = 20, ["wycena"] = 20, ["wyc"] = 20,
        ["tumble"] = 21, ["tumb"] = 21, ["acrobatics"] = 21, ["akrobatyka"] = 21, ["akro"] = 21, ["upadanie"] = 21,
        ["craft trap"] = 22, ["crafttrap"] = 22, ["ct"] = 22,
        ["bluff"] = 23, ["blef"] = 23,
        ["intimidate"] = 24, ["intim"] = 24, ["zastraszanie"] = 24, ["zastr"] = 24,
        ["craft armor"] = 25, ["craftarmor"] = 25, ["ca"] = 25,
        ["craft weapon"] = 26, ["craftweapon"] = 26, ["cw"] = 26,
        ["ride"] = 27, ["jezdziectwo"] = 27, ["jazda"] = 27,
        ["sense motive"] = 28, ["sensemotive"] = 28, ["sense"] = 28, ["sm"] = 28, ["motive"] = 28, ["wyczucie"] = 28, ["pobudki"] = 28,
      };

    public static bool IsRollCommand(string message)
    {
      if (string.IsNullOrWhiteSpace(message))
      {
        return false;
      }

      string raw = message.Trim();
      return raw.Equals("@roll", StringComparison.OrdinalIgnoreCase) ||
             raw.StartsWith("@roll ", StringComparison.OrdinalIgnoreCase);
    }

    public static RollRequest Parse(string rawMessage)
    {
      string raw = (rawMessage ?? string.Empty).Trim();
      string argsText = raw.Length > 5 ? raw[5..].Trim() : string.Empty;
      if (string.IsNullOrEmpty(argsText))
      {
        return new RollRequest(RollRequestKind.Help);
      }

      var tokens = argsText.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
      bool isSecret = false;

      if (tokens.Count > 0 && IsSecretToken(tokens[0]))
      {
        isSecret = true;
        tokens.RemoveAt(0);
      }
      else if (tokens.Count > 0 && IsSecretToken(tokens[^1]))
      {
        isSecret = true;
        tokens.RemoveAt(tokens.Count - 1);
      }

      if (tokens.Count == 0)
      {
        return new RollRequest(RollRequestKind.Help, IsSecret: isSecret);
      }

      string query = string.Join(' ', tokens).Trim();
      string normFull = NormalizeText(query);

      if (normFull is "pomoc" or "help" or "?")
      {
        return new RollRequest(RollRequestKind.Help, IsSecret: isSecret);
      }

      if (normFull is "lista" or "list" or "skills" or "umiejetnosci")
      {
        return new RollRequest(RollRequestKind.List, IsSecret: isSecret);
      }

      string core = query;
      int bonusMod = 0;

      Match modMatch = TrailingModifierRegex.Match(query);
      if (modMatch.Success)
      {
        core = modMatch.Groups["core"].Value.Trim();
        string sign = modMatch.Groups["sign"].Value;
        string numText = modMatch.Groups["num"].Value;

        if (!int.TryParse(numText, out int parsedAbs))
        {
          return new RollRequest(
            RollRequestKind.Error,
            IsSecret: isSecret,
            ErrorMessage: $"Dozwolony modyfikator to od {MinModifier} do +{MaxModifier}.");
        }

        bonusMod = sign == "-" ? -parsedAbs : parsedAbs;
        if (bonusMod < MinModifier || bonusMod > MaxModifier)
        {
          return new RollRequest(
            RollRequestKind.Error,
            IsSecret: isSecret,
            ErrorMessage: $"Dozwolony modyfikator to od {MinModifier} do +{MaxModifier}.");
        }

        if (core.IndexOfAny(['+', '-']) >= 0)
        {
          return new RollRequest(
            RollRequestKind.Error,
            IsSecret: isSecret,
            ErrorMessage: $"Niepoprawny modyfikator w '{query}'. Użyj np. @roll spot + 15 lub @roll d20 - 2.");
        }
      }
      else if (query.IndexOfAny(['+', '-']) >= 0)
      {
        return new RollRequest(
          RollRequestKind.Error,
          IsSecret: isSecret,
          ErrorMessage: $"Niepoprawny modyfikator w '{query}'. Użyj np. @roll spot + 15 lub @roll d20 - 2.");
      }

      string compactCore = core.Replace(" ", string.Empty);
      Match diceMatch = DiceCoreRegex.Match(compactCore);
      if (diceMatch.Success)
      {
        string countText = diceMatch.Groups[1].Value;
        string sidesText = diceMatch.Groups[2].Value;

        int count = 1;
        if (!string.IsNullOrEmpty(countText) && !int.TryParse(countText, out count))
        {
          return new RollRequest(
            RollRequestKind.Error,
            IsSecret: isSecret,
            ErrorMessage: $"Dozwolone kości: {MinDiceCount}–{MaxDiceCount} kości, {MinDiceSides}–{MaxDiceSides} ścianek, modyfikator od {MinModifier} do +{MaxModifier}.");
        }

        if (!int.TryParse(sidesText, out int sides) ||
            count < MinDiceCount || count > MaxDiceCount ||
            sides < MinDiceSides || sides > MaxDiceSides)
        {
          return new RollRequest(
            RollRequestKind.Error,
            IsSecret: isSecret,
            ErrorMessage: $"Dozwolone kości: {MinDiceCount}–{MaxDiceCount} kości, {MinDiceSides}–{MaxDiceSides} ścianek, modyfikator od {MinModifier} do +{MaxModifier}.");
        }

        return new RollRequest(
          RollRequestKind.Dice,
          IsSecret: isSecret,
          DiceCount: count,
          DiceSides: sides,
          BonusModifier: bonusMod);
      }

      Match intMatch = PureIntRegex.Match(compactCore);
      if (intMatch.Success)
      {
        if (!int.TryParse(intMatch.Groups[1].Value, out int sides) ||
            sides < MinDiceSides || sides > MaxDiceSides)
        {
          return new RollRequest(
            RollRequestKind.Error,
            IsSecret: isSecret,
            ErrorMessage: $"Dozwolone kości: {MinDiceCount}–{MaxDiceCount} kości, {MinDiceSides}–{MaxDiceSides} ścianek, modyfikator od {MinModifier} do +{MaxModifier}.");
        }

        return new RollRequest(
          RollRequestKind.Dice,
          IsSecret: isSecret,
          DiceCount: 1,
          DiceSides: sides,
          BonusModifier: bonusMod);
      }

      string normCore = NormalizeText(core);
      if (string.IsNullOrEmpty(normCore))
      {
        return new RollRequest(
          RollRequestKind.Error,
          IsSecret: isSecret,
          ErrorMessage: $"Nie rozpoznano rzutu '{query}'. Wpisz @roll pomoc lub @roll lista.");
      }

      if (SaveAliases.TryGetValue(normCore, out var saveEntry))
      {
        return new RollRequest(
          RollRequestKind.Save,
          IsSecret: isSecret,
          BonusModifier: bonusMod,
          SaveType: saveEntry.Save,
          Label: saveEntry.Label);
      }

      if (AbilityAliases.TryGetValue(normCore, out var abilityEntry))
      {
        return new RollRequest(
          RollRequestKind.Ability,
          IsSecret: isSecret,
          BonusModifier: bonusMod,
          AbilityType: abilityEntry.Ability,
          Label: abilityEntry.Label);
      }

      int? directSkillId = SkillIdAliases.TryGetValue(normCore, out int id) ? id : null;
      return new RollRequest(
        RollRequestKind.Skill,
        IsSecret: isSecret,
        BonusModifier: bonusMod,
        SkillQuery: normCore,
        DirectSkillId: directSkillId);
    }

    public static SkillResolution ResolveSkill(string normQuery, int? directSkillId, IReadOnlyList<SkillInfo> availableSkills)
    {
      if (directSkillId.HasValue)
      {
        SkillInfo? direct = availableSkills.FirstOrDefault(s =>
          s.Id == directSkillId.Value && !string.IsNullOrEmpty(s.DisplayName));
        if (direct != null)
        {
          return new SkillResolution(SkillResolutionStatus.Found, direct, new[] { direct });
        }
      }

      if (string.IsNullOrWhiteSpace(normQuery))
      {
        return new SkillResolution(SkillResolutionStatus.NotFound, null, Array.Empty<SkillInfo>());
      }

      var normalized = availableSkills
        .Where(s => !string.IsNullOrEmpty(s.DisplayName))
        .Select(s => (
          Skill: s,
          NormPl: NormalizeText(s.DisplayName),
          NormEn: NormalizeText(s.EnglishName)))
        .ToList();

      var exactMatches = normalized
        .Where(x => x.NormPl == normQuery || (!string.IsNullOrEmpty(x.NormEn) && x.NormEn == normQuery))
        .Select(x => x.Skill)
        .ToList();
      if (exactMatches.Count > 0)
      {
        return ToResolution(exactMatches);
      }

      var prefixMatches = normalized
        .Where(x =>
          x.NormPl.StartsWith(normQuery, StringComparison.Ordinal) ||
          (!string.IsNullOrEmpty(x.NormEn) && x.NormEn.StartsWith(normQuery, StringComparison.Ordinal)))
        .Select(x => x.Skill)
        .ToList();
      if (prefixMatches.Count > 0)
      {
        return ToResolution(prefixMatches);
      }

      var containsMatches = normalized
        .Where(x =>
          x.NormPl.Contains(normQuery, StringComparison.Ordinal) ||
          (!string.IsNullOrEmpty(x.NormEn) && x.NormEn.Contains(normQuery, StringComparison.Ordinal)))
        .Select(x => x.Skill)
        .ToList();
      if (containsMatches.Count > 0)
      {
        return ToResolution(containsMatches);
      }

      return new SkillResolution(SkillResolutionStatus.NotFound, null, Array.Empty<SkillInfo>());
    }

    private static SkillResolution ToResolution(List<SkillInfo> matches)
    {
      if (matches.Count == 1)
      {
        return new SkillResolution(SkillResolutionStatus.Found, matches[0], matches);
      }

      return new SkillResolution(SkillResolutionStatus.Ambiguous, null, matches);
    }

    private static bool IsSecretToken(string token)
    {
      string norm = NormalizeText(token);
      return norm is "tajny" or "dm" or "mg" or "ukryty" or "secret";
    }

    public static string NormalizeText(string input)
    {
      if (string.IsNullOrWhiteSpace(input))
      {
        return string.Empty;
      }

      var sb = new StringBuilder(input.Length);
      bool lastSpace = false;
      foreach (char ch in input.Trim().ToLowerInvariant())
      {
        char mapped = ch switch
        {
          'ą' => 'a',
          'ć' => 'c',
          'ę' => 'e',
          'ł' => 'l',
          'ń' => 'n',
          'ó' => 'o',
          'ś' => 's',
          'ź' => 'z',
          'ż' => 'z',
          _ => ch
        };

        if (char.IsWhiteSpace(mapped))
        {
          if (!lastSpace)
          {
            sb.Append(' ');
            lastSpace = true;
          }
        }
        else
        {
          sb.Append(mapped);
          lastSpace = false;
        }
      }

      return sb.ToString();
    }
  }
}
