namespace SPT_Lite_AIO_MOD;

//************************************************************************************
//************************Items / 物品*************************************************
public class ITEMS
{
	/// <summary>Enable/disable item settings / 物品设置开关</summary>
	public bool Enable { get; set; }

	/// <summary>Remove the key usage limit / 移除钥匙使用次数限制</summary>
	public bool RemoveKeysUsageNumber { get; set; }

	/// <summary>Single-use keys are still used only once / 一次性钥匙只使用一次</summary>
	public bool AvoidSingleKeys { get; set; }

	/// <summary>How much to increase ammo stack size per cell / 每格子弹堆叠上限增加多少</summary>
	public int StackMaxSize { get; set; }

	/// <summary>Hideout construction time multiplier. Lower is faster. -1 means instant construction / 藏身处建造时间倍率，-1 为瞬间完成</summary>
	public int HideoutConstMult { get; set; }

	/// <summary>Production time multiplier. Lower is faster. -1 means instant production / 生产时间倍率，-1 为瞬间完成</summary>
	public int HideoutProdMult { get; set; }

	/// <summary>Allow selling Bitcoin on the flea market / 允许在跳蚤市场出售比特币</summary>
	public bool BitcoinSellOnRagfair { get; set; }

	/// <summary>Number of CMS uses / CMS 使用次数（耐久）</summary>
	public int CMSResource { get; set; }

	/// <summary>All trader goods are "found in raid" / 所有商人的商品都带“战局中发现”标记</summary>
	public bool TraderPurchasesFoundInRaid { get; set; }

	/// <summary>Repair does not wear down armor / 维修不损耗护甲耐久上限</summary>
	public bool OpArmorRepair { get; set; }

	/// <summary>Mark all items as examined (ExaminedByDefault: false -> true) / 所有物品默认识别</summary>
	public bool ExaminedByDefault { get; set; }

	/// <summary>Repair does not wear down weapons / 维修不损耗武器耐久上限</summary>
	public bool OpGunRepair { get; set; }
}
//************************************************************************************

//************************************************************************************
//************************Weapons / 武器************************************************
public class WEAPON
{
	/// <summary>Enable/disable weapon settings / 武器设置开关</summary>
	public bool Enable { get; set; }

	/// <summary>Disable weapon overheating / 武器不发热</summary>
	public bool WeaponHeatOff { get; set; }

	/// <summary>Magazine load/unload time modifier. A negative number reduces the time / 弹匣装填时间修正，负数减少时间</summary>
	public int LoadUnloadModifier { get; set; }
}
//************************************************************************************

//************************************************************************************
//************************Skills / 技能**************************************************
public class SKILLS
{
	/// <summary>How long fatigue lasts in seconds. Keep &gt; 0 on SPT 5.0 (fatigue is disabled by SkillFatiguePerPoint = 0) / 疲劳持续时间（秒），5.0 建议保持 200</summary>
	public double SkillFatigueReset { get; set; }

	/// <summary>First N points of a session that use SkillFreshEffectiveness / 本次会话前 N 点使用 SkillFreshEffectiveness</summary>
	public double SkillFreshPoints { get; set; }

	/// <summary>Effectiveness during the fresh points. Keep 1 on SPT 5.0: values &gt; 1 also boost AI bot skills and cause fake level-up notifications / 精力点数期间的效率，建议保持 1</summary>
	public double SkillFreshEffectiveness { get; set; }

	/// <summary>Fatigue per point: exponential decay base after the fresh + fatigue-free points; 0 disables fatigue / 每点积累的疲劳值，0 = 不疲劳</summary>
	public double SkillFatiguePerPoint { get; set; }

	/// <summary>Effectiveness floor after the fatigue threshold. Keep 1 so it does not stack with SkillProgMult / 疲劳后的最低效率，建议保持 1</summary>
	public double SkillMinEffect { get; set; }

	/// <summary>Points at 1x effectiveness after the fresh points / 精力点数之后、疲劳前的 1 倍效率点数</summary>
	public double SkillPointsBeforeFatigue { get; set; }
}

public class PLAYER
{
	/// <summary>Enable/disable player settings / 角色设置开关</summary>
	public bool Enable { get; set; }

	/// <summary>Unlimited stamina / 无限耐力</summary>
	public bool UnlimitedStamina { get; set; }

	/// <summary>Skill XP multiplier relative to SPT 5.0 vanilla rate (1 = vanilla 1x, 10 = 10x) / 技能经验倍率（相对 SPT 5.0 原版倍率，1 = 原版，10 = 10 倍）</summary>
	public double? SkillProgMult { get; set; }

	/// <summary>Weapon skill leveling multiplier relative to SPT 5.0 vanilla rate (1 = vanilla 1x, 5 = 5x) / 武器熟练度升级倍率（相对 SPT 5.0 原版倍率，1 = 原版，5 = 5 倍）</summary>
	public double? WeaponSkillMult { get; set; }

	/// <summary>Character skill parameters / 角色技能参数</summary>
	public SKILLS? Skills { get; set; }
}
//************************************************************************************

//************************************************************************************
//************************Raid settings / 战局设置***************************************
public class RAIDS
{
	/// <summary>Enable/disable raid settings / 战局设置开关</summary>
	public bool Enable { get; set; }

	/// <summary>Extract from any side / 可从任意一侧撤离</summary>
	public bool ExtendedExtracts { get; set; }

	/// <summary>Chance-based extracts are always available / 概率撤离点始终可用</summary>
	public bool ChanceExtracts { get; set; }

	/// <summary>Allow co-op extracts to be used solo / 允许单人使用合作撤离点</summary>
	public bool FreeCoop { get; set; }

	/// <summary>Car extract waiting time in seconds / 乘车撤离等待时间（秒）</summary>
	public int CarExtractTime { get; set; }

	/// <summary>Enable/disable random containers on the location / 开启/关闭地图随机物资箱</summary>
	public bool containerRandomisation { get; set; }
}
//************************************************************************************

//************************************************************************************
//************************Flea market settings / 跳蚤市场设置*****************************
public class RAGFAIR
{
	/// <summary>Enable/disable flea market settings / 跳蚤市场设置开关</summary>
	public bool Enable { get; set; }

	/// <summary>Disable the BSG blacklist / 禁用 BSG 黑名单</summary>
	public bool DisableBSGList { get; set; }

	/// <summary>Chance to sell on the flea market / 跳蚤市场售出概率</summary>
	public int Sell_chance { get; set; }

	/// <summary>Chance to sell at a high price / 高价售出的概率</summary>
	public int Sell_overprice { get; set; }

	/// <summary>Chance to sell at a low price / 低价售出的概率</summary>
	public int Sell_underprice { get; set; }

	/// <summary>Maximum listing time in hours / 上架最大时间（小时）</summary>
	public int Tradeoffer_max { get; set; }

	/// <summary>Minimum listing time in hours / 上架最小时间（小时）</summary>
	public int Tradeoffer_min { get; set; }
}
//************************************************************************************

public class KConfig
{
	public ITEMS? Items { get; set; }
	public WEAPON? Weapons { get; set; }
	public PLAYER? Player { get; set; }
	public RAIDS? Raids { get; set; }
	public RAGFAIR? Ragfair { get; set; }
}
