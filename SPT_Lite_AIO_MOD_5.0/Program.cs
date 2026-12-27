using System.Reflection;
using System.Text.Json;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace SPT_Lite_AIO_MOD;

public record ModMetadata : IModMetadata
{
	public string ModGuid { get; init; } = "a8c1f4e2-6d3b-4e9a-b7c5-2f1d8e0a9b64";
	public string Name { get; init; } = "SPT_Lite AIO-MOD";
	public string Author { get; init; } = "waited";
	public List<string>? Contributors { get; init; }
	public SemanticVersioning.Version Version { get; init; } = new( "1.0.0", false );
	public SemanticVersioning.Range SptVersion { get; init; } = new( "~5.0.0", false );
	public bool HasPrepatcher { get; init; } = false;
	public List<string>? Incompatibilities { get; init; }
	public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
	public string? Url { get; init; } = "";
	public string License { get; init; } = "MIT";
}

// SPT 5.0: OnLoadOrder.Preload runs after the database is loaded and before the built-in PostDbLoad handlers (GameCallbacks, 200000) / 在数据库载入之后、内置 PostDbLoad 处理之前执行
[Injectable( TypePriority = OnLoadOrder.Preload + 1 )]
public class SPT_Lite_AIO_MOD(
	ISptLogger<SPT_Lite_AIO_MOD> logger,
	TemplateTable templateTable,
	HideoutTable hideoutTable,
	GlobalTable globalTable,
	LocationTable locationTable,
	ModHelper modHelper,
	TraderConfig traderConfig,
	BotConfig botConfig,
	LocationConfig locationConfig,
	RagfairConfig ragfairConfig
) : IOnLoad
{
	// Config.json5 是带注释和尾随逗号的 JSON，System.Text.Json 需显式开启这两个选项
	private static readonly JsonSerializerOptions ConfigJsonOptions = new()
	{
		ReadCommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
		PropertyNameCaseInsensitive = true
	};

	public Task OnLoadAsync( CancellationToken cancellationToken )
	{
		Dictionary<MongoId, TemplateItem> items = templateTable.Items;
		GlobalConfig globals = globalTable.Configuration;
		Dictionary<string, Location> mapsDict = locationTable.GetDictionary();

		// ******************************************************************************
		// Load our settings / 加载设置
		var pathToMod = modHelper.GetAbsolutePathToModFolder( Assembly.GetExecutingAssembly() );

		KConfig? Config;
		try
		{
			string json = modHelper.GetRawFileData( pathToMod, "Config.json5" );
			Config = JsonSerializer.Deserialize<KConfig>( json, ConfigJsonOptions );
		}
		catch( Exception e )
		{
			logger.Error( $"[SPT_Lite AIO-MOD] Failed to load Config.json5 / 加载 Config.json5 失败: {e.Message}" );
			return Task.CompletedTask;
		}

		if( Config == null )
		{
			logger.Error( "[SPT_Lite AIO-MOD] Config.json5 is empty / 配置文件为空" );
			return Task.CompletedTask;
		}

		// Make all items lootable (Unlootable: true -> false) / 所有物品可拾取（Unlootable: true -> false）
		foreach( var baseItem in items.Values )
		{
			if( baseItem.Properties.Unlootable )
			{
				baseItem.Properties.Unlootable = false;
			}
		}

		// Item settings / 物品设置
		if( Config.Items?.Enable == true )
		{
			// Mark all items as examined (ExaminedByDefault: false -> true) / 所有物品默认识别
			if( Config.Items.ExaminedByDefault == true )
			{
				foreach( var baseItem in items.Values )
				{
					if( !baseItem.Properties.ExaminedByDefault )
					{
						baseItem.Properties.ExaminedByDefault = true;
					}
				}
			}

			foreach( var baseItem in items.Values )
			{
				// Remove key usage limit / 移除钥匙使用次数限制
				if( Config.Items.RemoveKeysUsageNumber
					&& ( baseItem.Parent == BaseClasses.KEY_MECHANICAL || baseItem.Parent == BaseClasses.KEYCARD )
					&& baseItem.Properties.MaximumNumberOfUsage != null )
				{
					// Single-use keys are still used only once / 一次性钥匙只使用一次
					if( !( Config.Items.AvoidSingleKeys && baseItem.Properties.MaximumNumberOfUsage == 1 ) )
					{
						baseItem.Properties.MaximumNumberOfUsage = 0;
					}
				}

				// How much to increase ammo stack size per cell / 每格子弹堆叠上限增加多少
				if( Config.Items.StackMaxSize > 0 && baseItem.Parent == BaseClasses.AMMO )
				{
					baseItem.Properties.StackMaxSize += Config.Items.StackMaxSize;
				}
			}

			// Hideout construction time multiplier / 藏身处建造时间倍率
			foreach( var area in hideoutTable.Areas )
			{
				if( area.Stages == null )
					continue;

				foreach( var stage in area.Stages )
				{
					if( stage.Value.ConstructionTime > 0 && Config.Items.HideoutConstMult != -1 )
					{
						stage.Value.ConstructionTime = Math.Max( 5, ( int )( stage.Value.ConstructionTime * Config.Items.HideoutConstMult ) );
					}
					else
					{
						stage.Value.ConstructionTime = 0;
					}
				}
			}

			// Production time multiplier / 生产时间倍率
			foreach( var recipe in hideoutTable.Production.Recipes )
			{
				if( !recipe.Continuous && recipe.ProductionTime >= 1 )
				{
					if( Config.Items.HideoutProdMult != -1 )
					{
						recipe.ProductionTime = Math.Max( 5, ( int )( recipe.ProductionTime * Config.Items.HideoutProdMult ) );
					}
					else
					{
						recipe.ProductionTime = 10;
					}
				}
			}

			// Allow selling Bitcoin on the flea market / 允许在跳蚤市场出售比特币
			if( Config.Items.BitcoinSellOnRagfair == true )
			{
				items[ ItemTpl.BARTER_PHYSICAL_BITCOIN ].Properties.CanSellOnRagfair = true;
			}

			// Number of CMS uses / CMS 使用次数
			if( Config.Items.CMSResource > 0 )
			{
				items[ ItemTpl.MEDICAL_CMS_SURGICAL_KIT ].Properties.MaxHpResource = Config.Items.CMSResource;
			}

			// All trader goods are "found in raid" / 所有商人的商品都带“战局中发现”标记
			if( Config.Items.TraderPurchasesFoundInRaid == true )
			{
				traderConfig.PurchasesAreFoundInRaid = true;
			}

			// Repair does not wear down armor / 维修不损耗护甲耐久上限
			if( Config.Items.OpArmorRepair == true )
			{
				foreach( var basetemplate in items.Values )
				{
					if( basetemplate.Properties.MaxRepairDegradation is not null && basetemplate.Properties.MaxRepairKitDegradation is not null )
					{
						basetemplate.Properties.MinRepairDegradation = 0;
						basetemplate.Properties.MaxRepairDegradation = 0;
						basetemplate.Properties.MinRepairKitDegradation = 0;
						basetemplate.Properties.MaxRepairKitDegradation = 0;
					}
				}
			}

			// Repair does not wear down weapons / 维修不损耗武器耐久上限
			if( Config.Items.OpGunRepair == true )
			{
				foreach( var armor in globals.ArmorMaterials )
				{
					armor.Value.MaxRepairDegradation = 0;
					armor.Value.MinRepairDegradation = 0;
					armor.Value.MaxRepairKitDegradation = 0;
					armor.Value.MinRepairKitDegradation = 0;
				}
			}
		}

		// Weapon settings / 武器设置
		if( Config.Weapons?.Enable == true )
		{
			foreach( var baseItem in items.Values )
			{
				// Disable weapon overheating / 武器不发热
				if( Config.Weapons.WeaponHeatOff == true && baseItem.Properties.AllowOverheat != null )
				{
					baseItem.Properties.AllowOverheat = false;
				}

				// Magazine load/unload time modifier / 弹匣装填时间修正
				if( Config.Weapons.LoadUnloadModifier != 0 && baseItem.Parent == BaseClasses.MAGAZINE && baseItem.Properties.LoadUnloadModifier != null )
				{
					baseItem.Properties.LoadUnloadModifier = Config.Weapons.LoadUnloadModifier;
				}
			}
		}

		// Player settings / 角色设置
		if( Config.Player?.Enable == true )
		{
			// Unlimited stamina / 无限耐力
			if( Config.Player.UnlimitedStamina == true )
			{
				globals.Stamina.Capacity = 500;
				globals.Stamina.BaseRestorationRate = 500;
				globals.Stamina.StaminaExhaustionCausesJiggle = false;
				globals.Stamina.StaminaExhaustionStartsBreathSound = false;
				globals.Stamina.StaminaExhaustionRocksCamera = false;
				globals.Stamina.SprintDrainRate = 0;
				globals.Stamina.JumpConsumption = 0;
				globals.Stamina.AimDrainRate = 0;
				globals.Stamina.SitToStandConsumption = 0;
			}

			// Skill XP multipliers / 技能经验倍率
			// SPT 5.0 vanilla rates: SkillProgressRate = 0.65, WeaponSkillProgressRate = 1.65.
			// Config values are multipliers of those vanilla rates (1 = vanilla, 10 = 10x).
			// 配置值为相对 SPT 5.0 原版倍率的倍数（1 = 原版，10 = 10 倍）
			const double VanillaSkillProgressRate = 0.65;
			const double VanillaWeaponSkillProgressRate = 1.65;
			globals.SkillsSettings.SkillProgressRate = VanillaSkillProgressRate * ( Config.Player.SkillProgMult ?? 1 );
			globals.SkillsSettings.WeaponSkillProgressRate = VanillaWeaponSkillProgressRate * ( Config.Player.WeaponSkillMult ?? 1 );

			// Skill effectiveness / 技能效率
			// SPT 5.0 client (SkillManager.GetEffectiveness) uses the points earned in this session (pe):
			//   pe < SkillFreshPoints                             -> SkillFreshEffectiveness
			//   pe < SkillFreshPoints + SkillPointsBeforeFatigue  -> 1.0
			//   otherwise -> max(SkillMinEffectiveness, SkillFatiguePerPoint^(pe - boundary + 1))
			// The same globals drive AI bot skill managers (they start at 0), so keep SkillFreshEffectiveness
			// and SkillMinEffectiveness at 1 and use SkillProgMult / WeaponSkillMult for the XP boost.
			// A SkillFatigueReset <= 0 breaks the 5.0 client's fatigue timer, so fall back to vanilla 200.
			var fatigueReset = Config.Player.Skills?.SkillFatigueReset ?? 200;
			globals.SkillFatigueReset = fatigueReset > 0 ? ( int )fatigueReset : 200;
			globals.SkillFreshPoints = ( int )( Config.Player.Skills?.SkillFreshPoints ?? 1 );
			globals.SkillFreshEffectiveness = Config.Player.Skills?.SkillFreshEffectiveness ?? 1.3;
			globals.SkillFatiguePerPoint = Config.Player.Skills?.SkillFatiguePerPoint ?? 0.6;
			globals.SkillMinEffectiveness = Config.Player.Skills?.SkillMinEffect ?? 0.0001;
			globals.SkillPointsBeforeFatigue = ( int )( Config.Player.Skills?.SkillPointsBeforeFatigue ?? 1 );
		}

		// Raid settings / 战局设置
		if( Config.Raids?.Enable == true )
		{
			// Extract from any side / 可从任意一侧撤离
			if( Config.Raids.ExtendedExtracts == true )
			{
				Dictionary<string, string> entryPointsMap = new()
				{
					{ "bigmap", "Customs,Boiler Tanks" },
					{ "interchange", "MallSE,MallNW" },
					{ "shoreline", "Village,Riverside" },
					{ "woods", "House,Old Station" },
					{ "lighthouse", "Tunnel,North" },
					{ "tarkovstreets", "E1_2,E6_1,E2_3,E3_4,E4_5,E5_6,E6_1" },
					{ "sandbox", "west,east" },
					{ "sandbox_high", "west,east" }
				};

				foreach( var key in botConfig.MaxBotCap.Keys )
				{
					if( !entryPointsMap.TryGetValue( key, out var entryPoints ) )
						continue;

					Location? map = locationTable.GetLocation( key );
					if( map?.Base?.Exits == null )
						continue;

					foreach( var exit in map.Base.Exits )
					{
						exit.EntryPoints = entryPoints;

						// Car extract / 乘车撤离
						if( exit.PassageRequirement == RequirementState.TransferItem )
						{
							exit.ExfiltrationTime = Config.Raids.CarExtractTime;
						}
					}
				}
			}

			// Chance-based extracts are always available / 概率撤离点始终可用
			if( Config.Raids.ChanceExtracts == true )
			{
				foreach( var key in botConfig.MaxBotCap.Keys )
				{
					if( !mapsDict.TryGetValue( locationTable.GetMappedKey( key ), out _ ) )
						continue;

					Location? map = locationTable.GetLocation( key );
					if( map?.Base?.Exits == null )
						continue;

					foreach( var exit in map.Base.Exits )
					{
						if( exit.Chance is not null )
						{
							exit.Chance = 100;
							exit.ChancePVE = 100;
						}
					}
				}
			}

			// Allow co-op extracts to be used solo / 允许单人使用合作撤离点
			if( Config.Raids.FreeCoop == true )
			{
				foreach( var key in botConfig.MaxBotCap.Keys )
				{
					if( !mapsDict.TryGetValue( locationTable.GetMappedKey( key ), out _ ) )
						continue;

					Location? map = locationTable.GetLocation( key );
					if( map?.Base?.Exits == null )
						continue;

					foreach( var exit in map.Base.Exits )
					{
						if( exit.PassageRequirement == RequirementState.ScavCooperation )
						{
							exit.PassageRequirement = RequirementState.None;
							exit.ExfiltrationType = ExfiltrationType.Individual;
							exit.Id = string.Empty;
							exit.Count = 0;
							exit.PlayersCount = 0;
							exit.PlayersCountPVE = 0;
							exit.RequirementTip = "Free Exit";
							exit.RequiredSlot = null;
						}
					}
				}
			}

			// Enable/disable random containers on the location / 开启/关闭地图随机物资箱
			locationConfig.ContainerRandomisationSettings.Enabled = Config.Raids.containerRandomisation;
		}

		// Flea market settings / 跳蚤市场设置
		if( Config.Ragfair?.Enable == true )
		{
			// Disable the BSG blacklist / 禁用 BSG 黑名单
			// All items can be sold on the flea market (CanSellOnRagfair: false -> true) / 所有物品可在跳蚤市场出售
			if( Config.Ragfair.DisableBSGList == true )
			{
				foreach( var baseItem in items.Values )
				{
					if( !baseItem.Properties.CanSellOnRagfair )
					{
						baseItem.Properties.CanSellOnRagfair = true;
					}
				}
			}

			// Chance to sell on the flea market / 跳蚤市场售出概率
			ragfairConfig.Sell.Chance.Base = Config.Ragfair.Sell_chance;

			// Chance to sell at a high price / 高价售出的概率
			ragfairConfig.Sell.Chance.MaxSellChancePercent = Config.Ragfair.Sell_overprice;

			// Chance to sell at a low price / 低价售出的概率
			ragfairConfig.Sell.Chance.MinSellChancePercent = Config.Ragfair.Sell_underprice;

			// Maximum listing time / 上架最大时间
			ragfairConfig.Sell.Time.Max = Config.Ragfair.Tradeoffer_max;

			// Minimum listing time / 上架最小时间
			ragfairConfig.Sell.Time.Min = Config.Ragfair.Tradeoffer_min;
		}

		return Task.CompletedTask;
	}
}

// Custom profile / 自己的专属档案
[Injectable( TypePriority = OnLoadOrder.Preload + 1 )]
public class MY_PROFILE(
	ModHelper modHelper,
	TemplateTable templateTable
) : IOnLoad
{
	public Task OnLoadAsync( CancellationToken cancellationToken )
	{
		var pathToMod = modHelper.GetAbsolutePathToModFolder( Assembly.GetExecutingAssembly() );
		var myProfile = modHelper.GetJsonDataFromFile<ProfileSides>( pathToMod, "Profile/Unheard.json" );

		templateTable.Profiles.TryAdd( "Krinkels Unheard Profile", myProfile );

		return Task.CompletedTask;
	}
}
