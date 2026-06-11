using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MyDoormakerBossMod.Monsters;
using MyDoormakerBossMod.Encounters;
using MyDoormakerBossMod.Powers;

namespace MyDoormakerBossMod;

/// <summary>
/// 模组入口：由游戏在加载 DLL 时调用，注册 Harmony 补丁。
/// </summary>
[ModInitializer("Initialize")]
public static class ModEntry
{
	private const string HarmonyId = "com.mods.MyDoormakerBossMod";

	public static void Initialize()
	{
		new Harmony(HarmonyId).PatchAll(typeof(ModEntry).Assembly);

		// 模型类型由游戏在 ModelDb.Init() 时自动扫描并注册，
		// 这里不再手动注入，以避免重复 canonical model 创建。
	}
}