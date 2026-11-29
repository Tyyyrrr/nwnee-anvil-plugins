# RollSystem

Standalone Anvil plugin replacing legacy NWScript `@roll` commands with unified C# dice, ability, saving throw, and skill checks.

## Dependencies

None — `RollSystem` has zero dependencies on `MySQLClient`, `ServerData`, or other plugins.

## Commands (`@roll`)

* **Help & skill list:** `@roll` / `@roll pomoc` / `@roll lista`
* **Dice rolls (PL & EN):** `@roll k20`, `@roll d20`, `@roll 2d6 + 3`, `@roll d20 - 2`, `@roll 20`
* **Ability checks:** `@roll str` / `dex` / `con` / `int` / `wis` / `cha` (and Polish names)
* **Saving throws:** `@roll fort` / `reflex` / `will` (and Polish names `wytrwałość` / `refleks` / `wola`)
* **Skills (all 29 skills, BS aliases + PL/EN names):** `@roll spot`, `@roll ms`, `@roll bluff`, `@roll umd`, `@roll sense`, `@roll spostrzegawczość`, etc.
* **Custom bonus (`+N` / `-N`):** works on every roll type, e.g. `@roll spot + 15`, `@roll fort - 2`, `@roll d20 + 5`
* **Secret rolls (player + DMs only):** prefix or suffix with `tajny`, `mg`, `dm`, `ukryty`, or `secret`, e.g. `@roll mg spot + 15` or `@roll spot dm`

## Environment config

If the server uses Polish diacritics in chat messages, set:

```
ANVIL_ENCODING=windows-1250
```

## Tests

```bash
dotnet test RollSystem.Tests/RollSystem.Tests.csproj -c All
```
