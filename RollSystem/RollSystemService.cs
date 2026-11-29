using System;
using System.Collections.Generic;
using System.Linq;
using Anvil.API;
using Anvil.API.Events;
using Anvil.Services;
using NLog;

namespace RollSystem
{
  /// <summary>
  /// Usługa Anvil obsługująca komendę @roll (kości, cechy, rzuty obronne, umiejętności PL/EN).
  /// </summary>
  [ServiceBinding(typeof(RollSystemService))]
  public sealed class RollSystemService
  {
    private static readonly Logger Log = LogManager.GetCurrentClassLogger();

    private static readonly Color TagColor = new Color(153, 153, 255);
    private static readonly Color HelpColor = new Color(245, 240, 130);
    private static readonly Color SecretColor = new Color(255, 204, 102);
    private static readonly Color BaseTextColor = new Color(205, 190, 175);
    private static readonly Color SkillOrSaveColor = new Color(225, 175, 95);
    private static readonly Color AbilityOrDiceColor = new Color(235, 100, 65);
    private static readonly Color ResultColor = new Color(225, 175, 95);

    public RollSystemService()
    {
      NwModule.Instance.OnPlayerChat += OnPlayerChat;
      Log.Info("RollSystem initialized. Listening for @roll commands.");
    }

    private void OnPlayerChat(ModuleEvents.OnPlayerChat eventData)
    {
      string raw = eventData.Message;
      if (!RollParser.IsRollCommand(raw))
      {
        return;
      }

      eventData.Message = string.Empty;

      NwPlayer player = eventData.Sender;
      NwCreature? creature = player.ControlledCreature;
      if (creature == null || !creature.IsValid)
      {
        player.SendServerMessage("Nie możesz wykonać rzutu — brak aktywnej postaci.".ColorString(ColorConstants.Red));
        return;
      }

      RollRequest request = RollParser.Parse(raw);
      switch (request.Kind)
      {
        case RollRequestKind.Help:
          SendHelp(player);
          break;

        case RollRequestKind.List:
          SendSkillsList(player);
          break;

        case RollRequestKind.Error:
          player.SendServerMessage(request.ErrorMessage.ColorString(ColorConstants.Orange));
          break;

        case RollRequestKind.Dice:
          ExecuteDiceRoll(player, creature, request);
          break;

        case RollRequestKind.Save:
          ExecuteSaveRoll(player, creature, request);
          break;

        case RollRequestKind.Ability:
          ExecuteAbilityRoll(player, creature, request);
          break;

        case RollRequestKind.Skill:
          ExecuteSkillRoll(player, creature, request);
          break;
      }
    }

    private static void ExecuteDiceRoll(NwPlayer player, NwCreature creature, RollRequest request)
    {
      int[] rolls = new int[request.DiceCount];
      for (int i = 0; i < request.DiceCount; i++)
      {
        rolls[i] = Random.Shared.Next(1, request.DiceSides + 1);
      }

      string formatted = RollFormatter.FormatDiceRoll(
        request.DiceCount,
        request.DiceSides,
        rolls,
        request.BonusModifier,
        Colorize);

      BroadcastRoll(player, creature, formatted, request.IsSecret);
    }

    private static void ExecuteSaveRoll(NwPlayer player, NwCreature creature, RollRequest request)
    {
      SavingThrow save = MapSave(request.SaveType!.Value);
      int roll = Random.Shared.Next(1, 21);
      int mod = creature.GetSavingThrow(save);

      string formatted = RollFormatter.FormatCheckRoll(
        request.Label,
        RollColorRole.SkillOrSave,
        roll,
        mod,
        request.BonusModifier,
        Colorize);

      BroadcastRoll(player, creature, formatted, request.IsSecret);
    }

    private static void ExecuteAbilityRoll(NwPlayer player, NwCreature creature, RollRequest request)
    {
      Ability ability = MapAbility(request.AbilityType!.Value);
      int roll = Random.Shared.Next(1, 21);
      int mod = creature.GetAbilityModifier(ability);

      string formatted = RollFormatter.FormatCheckRoll(
        request.Label,
        RollColorRole.AbilityOrDice,
        roll,
        mod,
        request.BonusModifier,
        Colorize);

      BroadcastRoll(player, creature, formatted, request.IsSecret);
    }

    private static void ExecuteSkillRoll(NwPlayer player, NwCreature creature, RollRequest request)
    {
      IReadOnlyList<SkillInfo> availableSkills = Enumerable.Range(0, NwRuleset.Skills.Count)
        .Select(i =>
        {
          string pl = NwRuleset.Skills[i].Name.ToString();
          string en = RollParser.CanonicalEnglishSkills.TryGetValue(i, out string? enName) ? enName : string.Empty;
          return new SkillInfo(i, pl, en);
        })
        .ToList();

      SkillResolution resolution = RollParser.ResolveSkill(request.SkillQuery, request.DirectSkillId, availableSkills);
      switch (resolution.Status)
      {
        case SkillResolutionStatus.NotFound:
          player.SendServerMessage($"Nie rozpoznano rzutu '{request.SkillQuery}'. Wpisz @roll pomoc lub @roll lista.".ColorString(ColorConstants.Orange));
          return;

        case SkillResolutionStatus.Ambiguous:
        {
          string list = string.Join(", ", resolution.Candidates.Select(c => c.DisplayName));
          player.SendServerMessage($"Niejednoznaczna umiejętność '{request.SkillQuery}'. Dopasowania: {list}".ColorString(ColorConstants.Orange));
          return;
        }

        case SkillResolutionStatus.Found:
        {
          SkillInfo matched = resolution.MatchedSkill!;
          NwSkill skill = NwRuleset.Skills[matched.Id];
          int baseRank = creature.GetSkillRank(skill, true);
          if (!skill.IsUntrained && baseRank <= 0)
          {
            string untrained = RollFormatter.FormatUntrainedSkill(matched.DisplayName, Colorize);
            BroadcastRoll(player, creature, untrained, request.IsSecret);
            return;
          }

          int roll = Random.Shared.Next(1, 21);
          int mod = creature.GetSkillRank(skill);

          string formatted = RollFormatter.FormatCheckRoll(
            matched.DisplayName,
            RollColorRole.SkillOrSave,
            roll,
            mod,
            request.BonusModifier,
            Colorize);

          BroadcastRoll(player, creature, formatted, request.IsSecret);
          return;
        }
      }
    }

    private static SavingThrow MapSave(RollSaveType save) => save switch
    {
      RollSaveType.Fortitude => SavingThrow.Fortitude,
      RollSaveType.Reflex => SavingThrow.Reflex,
      RollSaveType.Will => SavingThrow.Will,
      _ => throw new ArgumentOutOfRangeException(nameof(save), save, null)
    };

    private static Ability MapAbility(RollAbilityType ability) => ability switch
    {
      RollAbilityType.Strength => Ability.Strength,
      RollAbilityType.Dexterity => Ability.Dexterity,
      RollAbilityType.Constitution => Ability.Constitution,
      RollAbilityType.Intelligence => Ability.Intelligence,
      RollAbilityType.Wisdom => Ability.Wisdom,
      RollAbilityType.Charisma => Ability.Charisma,
      _ => throw new ArgumentOutOfRangeException(nameof(ability), ability, null)
    };

    private static string Colorize(string text, RollColorRole role) => role switch
    {
      RollColorRole.BaseText => text.ColorString(BaseTextColor),
      RollColorRole.SkillOrSave => text.ColorString(SkillOrSaveColor),
      RollColorRole.AbilityOrDice => text.ColorString(AbilityOrDiceColor),
      RollColorRole.Result => text.ColorString(ResultColor),
      _ => text
    };

    private static void BroadcastRoll(NwPlayer caller, NwCreature creature, string formattedEmote, bool isSecret)
    {
      if (isSecret)
      {
        string message = "[Tajny rzut] ".ColorString(SecretColor)
          + creature.Name.ColorString(TagColor)
          + ": ".ColorString(BaseTextColor)
          + formattedEmote;

        if (!caller.IsDM)
        {
          caller.SendServerMessage(message);
        }

        NwModule.Instance.SendMessageToAllDMs(message);
      }
      else
      {
        _ = creature.SpeakString(formattedEmote);
      }
    }

    private static void SendHelp(NwPlayer player)
    {
      player.SendServerMessage(RollFormatter.FormatHelpText().ColorString(HelpColor));
    }

    private static void SendSkillsList(NwPlayer player)
    {
      IReadOnlyList<SkillInfo> skills = Enumerable.Range(0, NwRuleset.Skills.Count)
        .Select(i =>
        {
          string pl = NwRuleset.Skills[i].Name.ToString();
          string en = RollParser.CanonicalEnglishSkills.TryGetValue(i, out string? enName) ? enName : string.Empty;
          return new SkillInfo(i, pl, en);
        })
        .ToList();

      player.SendServerMessage(RollFormatter.FormatSkillsList(skills).ColorString(HelpColor));
    }
  }
}
