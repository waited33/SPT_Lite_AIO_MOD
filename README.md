[**简体中文**](README.md) | [English](README.en.md)

# SPT_Lite AIO-MOD

SPT 5.0 服务端多功能整合模组（All-In-One）。

- 适用版本：**SPT 5.0.0**（Tarkov 1.3.5.1.48982）
- 模组版本：1.0.0
- GUID：`a8c1f4e2-6d3b-4e9a-b7c5-2f1d8e0a9b64`

## 安装

1. 从 Releases 下载 `SPT_Lite_AIO_MOD_1.0.0.zip` 并解压。
2. 把解压出的 `SPT_Lite_AIO_MOD` 文件夹放到 `SPT_Runtime\user\mods\`。
3. 按需编辑 `SPT_Lite_AIO_MOD\Config.json5`（支持 `//` 注释和尾随逗号）。

## 功能

- **物品**：移除钥匙使用次数限制（可保留一次性钥匙限制）、提高子弹堆叠上限、藏身处建造/生产时间倍率、允许在跳蚤市场出售比特币、CMS 使用次数、商人商品带“战局中发现”标记、维修不损耗护甲/武器耐久上限、所有物品默认识别。
- **武器**：关闭武器过热、弹匣装填时间修正。
- **角色**：无限耐力、技能经验倍率（`SkillProgMult` / `WeaponSkillMult`，相对 SPT 5.0 原版倍率，1 = 原版，10 = 10 倍）、疲劳/精力参数。
- **战局**：可从任意一侧撤离、概率撤离点始终可用、允许单人使用合作撤离点、乘车撤离等待时间、地图随机物资箱开关。
- **跳蚤市场**：禁用 BSG 黑名单（所有物品可上架）、售出概率、高价/低价售出概率、上架时间范围。
- **档案**：附带预设档案 `Profile/Unheard.json`（`Krinkels Unheard Profile`）。

## 配置说明

- `Config.json5` 为带注释和尾随逗号的 JSON，用任意文本编辑器修改即可。
- SPT 5.0 客户端的技能效率按本次会话已获得点数 `pe` 计算：
  - `pe < SkillFreshPoints` → `SkillFreshEffectiveness`
  - `pe < SkillFreshPoints + SkillPointsBeforeFatigue` → `1.0`
  - 之后 → `max(SkillMinEffectiveness, SkillFatiguePerPoint ^ (pe - 边界 + 1))`
- **`SkillFreshEffectiveness` 和 `SkillMinEffect` 建议保持 `1`**：这些全局值同样作用于客户端创建的 AI 技能管理器（技能从 0 级开始），大于 1 会让 AI 出生时升级并在加载界面弹出假的“技能升级”提示。技能加速请使用 `SkillProgMult` / `WeaponSkillMult`。
- `SkillFatigueReset` 建议保持 `200`（填 0 会破坏 5.0 客户端的疲劳计时）；禁用疲劳使用 `SkillFatiguePerPoint: 0`。

## 从源码构建

需要 .NET 10 SDK 和 SPT 5.0 服务端运行时：

```
dotnet build SPT_Lite_AIO_MOD.sln -p:SptRuntimeDir="E:\SPT-AK\Client.1.3.5.1.48982\SPT_Runtime"
```

`SptRuntimeDir` 默认已指向该目录，构建完成后会自动把打包内容输出到 `Releases\SPT_Lite_AIO_MOD\`。

## 更新记录

| 版本 | SPT | 说明 |
|---|---|---|
| 1.0.0 | 5.0.0 | 适配 SPT 5.0 / Tarkov 1.3.5.1.48982；技能经验倍率按原版相对计算，修复 AI 技能升级提示刷屏问题 |

## 许可

MIT，见 [LICENSE](LICENSE)。
