[简体中文](README.md) | [**English**](README.en.md)

# SPT_Lite AIO-MOD

An all-in-one server-side mod for SPT 5.0.

- Supported version: **SPT 5.0.0** (Tarkov 1.3.5.1.48982)
- Mod version: 1.0.0
- GUID: `a8c1f4e2-6d3b-4e9a-b7c5-2f1d8e0a9b64`

## Installation

1. Download `SPT_Lite_AIO_MOD_1.0.0.zip` from Releases and extract it.
2. Place the extracted `SPT_Lite_AIO_MOD` folder into `SPT_Runtime\user\mods\`.
3. Edit `SPT_Lite_AIO_MOD\Config.json5` as needed (it supports `//` comments and trailing commas).

## Features

- **Items**: remove key usage limits (optionally keep single-use key limits), increase ammo stack size, hideout construction/production time multipliers, allow selling Bitcoin on the flea market, CMS use count, trader goods marked as "found in raid", repairs do not reduce armor/weapon durability, all items examined by default.
- **Weapons**: disable weapon overheating, magazine load/unload time modifier.
- **Player**: unlimited stamina, skill XP multipliers (`SkillProgMult` / `WeaponSkillMult`, relative to SPT 5.0 vanilla rates, 1 = vanilla, 10 = 10x), fatigue/freshness parameters.
- **Raids**: extract from any side, chance-based extracts always available, solo co-op extracts, car extract wait time, toggle for random loot containers on maps.
- **Flea market**: disable the BSG blacklist (all items can be listed), sell chance, high/low price sell chances, listing time range.
- **Profile**: bundled preset profile `Profile/Unheard.json` (`Krinkels Unheard Profile`).

## Configuration notes

- `Config.json5` is JSON with comments and trailing commas; edit it with any text editor.
- The SPT 5.0 client computes skill effectiveness from the points earned in this session (`pe`):
  - `pe < SkillFreshPoints` → `SkillFreshEffectiveness`
  - `pe < SkillFreshPoints + SkillPointsBeforeFatigue` → `1.0`
  - otherwise → `max(SkillMinEffectiveness, SkillFatiguePerPoint ^ (pe - boundary + 1))`
- **Keep `SkillFreshEffectiveness` and `SkillMinEffect` at `1`**: these globals also apply to AI skill managers created by the client (their skills start at level 0), so values above 1 make AI level up at spawn and show fake "skill level up" notifications on the loading screen. Use `SkillProgMult` / `WeaponSkillMult` for the XP boost.
- Keep `SkillFatigueReset` at `200` (0 breaks the 5.0 client's fatigue timer); disable fatigue with `SkillFatiguePerPoint: 0`.

## Build from source

Requires the .NET 10 SDK and the SPT 5.0 server runtime:

```
dotnet build SPT_Lite_AIO_MOD.sln -p:SptRuntimeDir="E:\SPT-AK\Client.1.3.5.1.48982\SPT_Runtime"
```

`SptRuntimeDir` defaults to that directory; after a successful build the package is written to `Releases\SPT_Lite_AIO_MOD\`.

## Changelog

| Version | SPT | Notes |
|---|---|---|
| 1.0.0 | 5.0.0 | Ported to SPT 5.0 / Tarkov 1.3.5.1.48982; skill XP multipliers are now relative to vanilla rates; fixed spam of fake AI skill level-up notifications |

## License

MIT, see [LICENSE](LICENSE).
