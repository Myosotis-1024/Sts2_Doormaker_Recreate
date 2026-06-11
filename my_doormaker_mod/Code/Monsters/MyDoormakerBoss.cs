using System.Collections.Generic;
using System.Threading.Tasks;
// Godot node handling removed from model; visuals handled externally
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MyDoormakerBossMod.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyDoormakerBossMod.Monsters;

/// <summary>
/// 自定义 Boss：门扉缔造者（MyDoormakerBoss）。
/// 第一阶段「门扉形态」在血量归零时转入第二阶段；第二阶段行动两轮后回到门扉行动循环，但血量保持第二阶段数值。
/// </summary>
public sealed class MyDoormakerBoss : MonsterModel
{
	// ── 行动 ID（用于状态机与图鉴） ─────────────────────────────────────────────
	private const string DoorGainStrengthMoveId = "DOOR_GAIN_STRENGTH_MOVE";
	private const string DoorAttack25MoveId = "DOOR_ATTACK_25_MOVE";
	private const string DoorAttack20Block30MoveId = "DOOR_ATTACK_20_BLOCK_30_MOVE";
	private const string CreatorGainStrengthDebuffMoveId = "CREATOR_GAIN_STRENGTH_DEBUFF_MOVE";
	private const string CreatorAttack32MoveId = "CREATOR_ATTACK_32_MOVE";
	private const string FormBranchId = "FORM_BRANCH";

	// ── 血量常量 ────────────────────────────────────────────────────────────
	private const int DoorFormHp = 160;
	private const int CreatorFormHp = 450;

	// ── 行动数值 ────────────────────────────────────────────────────────────
	private const int DoorStrengthGain = 5;
	private const int DoorAttackDamage = 25;
	private const int DoorAttackBlockDamage = 20;
	private const int DoorBlockGain = 30;
	private const int CreatorStrengthGain = 2;
	private const int CreatorAttackDamage = 32;

	/// <summary>是否已触发过「门扉 → 缔造者」的形态转换（转换后再次归零即真正死亡）。</summary>
	private bool _hasEnteredCreatorForm;

	/// <summary>当前是否执行门扉形态的行动循环（缔造者两轮结束后会重新为 true）。</summary>
	private bool _isUsingDoorMoves = true;

	// 视觉状态（由视觉场景读取并响应）
	public string CurrentVisualState { get; private set; } = "door";

	public void SetVisualState(string state)
	{
		CurrentVisualState = state;
		OnVisualStateChanged?.Invoke(state);
	}

	public event System.Action<string>? OnVisualStateChanged;

	// 在阶段切换时需要强制跳转的状态引用
	private MoveState _doorGainStrengthState = null!;
	private MoveState _creatorGainStrengthDebuffState = null!;

	// 构造器：仅设置初始血量模板（不要在构造器中执行行为逻辑）
	private readonly int _initialHpTemplate;

	public MyDoormakerBoss()
	{
		_initialHpTemplate = DoorFormHp;
	}

	public override int MinInitialHp => _initialHpTemplate;

	public override int MaxInitialHp => _initialHpTemplate;

	// ═══════════════════════════════════════════════════════════════════════
	//  状态机：门扉 3 回合循环 ↔ 缔造者 2 回合循环
	// ═══════════════════════════════════════════════════════════════════════

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		List<MonsterState> states = new();

		// ── 第一阶段：门扉形态（力量 → 25 伤 → 20 伤 + 30 格挡）──
		MoveState doorGainStrength = new(
			DoorGainStrengthMoveId,
			DoorGainStrengthMove,
			new BuffIntent());
		MoveState doorAttack25 = new(
			DoorAttack25MoveId,
			DoorAttack25Move,
			new SingleAttackIntent(DoorAttackDamage));
		MoveState doorAttack20Block30 = new(
			DoorAttack20Block30MoveId,
			DoorAttack20Block30Move,
			new SingleAttackIntent(DoorAttackBlockDamage),
			new DefendIntent());

		// ── 第二阶段：门扉缔造者形态（力量 + 随机 Debuff → 32 伤）──
		MoveState creatorGainStrengthDebuff = new(
			CreatorGainStrengthDebuffMoveId,
			CreatorGainStrengthDebuffMove,
			new BuffIntent(),
			new DebuffIntent());
		MoveState creatorAttack32 = new(
			CreatorAttack32MoveId,
			CreatorAttack32Move,
			new SingleAttackIntent(CreatorAttackDamage));

		_doorGainStrengthState = doorGainStrength;
		_creatorGainStrengthDebuffState = creatorGainStrengthDebuff;

		// 门扉内部循环
		doorGainStrength.FollowUpState = doorAttack25;
		doorAttack25.FollowUpState = doorAttack20Block30;

		// 缔造者内部循环（第 2 回合结束后回到门扉行动，但血量不变）
		creatorGainStrengthDebuff.FollowUpState = creatorAttack32;
		creatorAttack32.FollowUpState = doorGainStrength;

		// 根据当前形态在门扉 / 缔造者入口之间分支
		ConditionalBranchState formBranch = new(FormBranchId);
		doorAttack20Block30.FollowUpState = formBranch;
		formBranch.AddState(doorGainStrength, () => _isUsingDoorMoves);
		formBranch.AddState(creatorGainStrengthDebuff, () => !_isUsingDoorMoves);

		states.Add(formBranch);
		states.Add(doorGainStrength);
		states.Add(doorAttack25);
		states.Add(doorAttack20Block30);
		states.Add(creatorGainStrengthDebuff);
		states.Add(creatorAttack32);

		return new MonsterMoveStateMachine(states, doorGainStrength);
	}



	// ═══════════════════════════════════════════════════════════════════════
	//  第一阶段行动
	// ═══════════════════════════════════════════════════════════════════════

	/// <summary>门扉第 1 回合：获得 5 点力量。</summary>
	private async Task DoorGainStrengthMove(IReadOnlyList<Creature> targets)
	{
		await CreatureCmd.TriggerAnim(Creature, "Cast", 0.5f);
		await PowerCmd.Apply<StrengthPower>(
			new ThrowingPlayerChoiceContext(),
			Creature,
			DoorStrengthGain,
			Creature,
			null);
	}

	/// <summary>门扉第 2 回合：对玩家造成 25 点伤害。</summary>
	private async Task DoorAttack25Move(IReadOnlyList<Creature> targets)
	{
		await DamageCmd.Attack(DoorAttackDamage)
			.FromMonster(this)
			.WithAttackerAnim("Attack", 0.6f)
			.WithAttackerFx(null, AttackSfx)
			.WithHitFx("vfx/vfx_attack_blunt")
			.Execute(null);
	}

	/// <summary>门扉第 3 回合：造成 20 点伤害，然后获得 30 点格挡。</summary>
	private async Task DoorAttack20Block30Move(IReadOnlyList<Creature> targets)
	{
		await DamageCmd.Attack(DoorAttackBlockDamage)
			.FromMonster(this)
			.WithAttackerAnim("Attack", 0.6f)
			.WithAttackerFx(null, AttackSfx)
			.WithHitFx("vfx/vfx_attack_blunt")
			.Execute(null);
		await CreatureCmd.GainBlock(Creature, DoorBlockGain, ValueProp.Move, null);
	}

	// ═══════════════════════════════════════════════════════════════════════
	//  第二阶段行动
	// ═══════════════════════════════════════════════════════════════════════

	/// <summary>缔造者第 1 回合：获得 2 点力量，并对玩家施加随机 1 回合负面效果。</summary>
	private async Task CreatorGainStrengthDebuffMove(IReadOnlyList<Creature> targets)
	{
		await CreatureCmd.TriggerAnim(Creature, "Cast", 0.6f);
		await PowerCmd.Apply<StrengthPower>(
			new ThrowingPlayerChoiceContext(),
			Creature,
			CreatorStrengthGain,
			Creature,
			null);

		string? animationName = await ApplyRandomCreatorDebuffAsync(targets);
		if (!string.IsNullOrEmpty(animationName))
		{
			SetVisualState(animationName);
		}
	}

	/// <summary>缔造者第 2 回合：对玩家造成 32 点伤害，随后切回门扉行动模式。</summary>
	private async Task CreatorAttack32Move(IReadOnlyList<Creature> targets)
	{
		await DamageCmd.Attack(CreatorAttackDamage)
			.FromMonster(this)
			.WithAttackerAnim("Attack", 0.6f)
			.WithAttackerFx(null, AttackSfx)
			.WithHitFx("vfx/vfx_attack_blunt")
			.Execute(null);

		await SwitchBackToDoorFormPatternAsync();
	}

	// ═══════════════════════════════════════════════════════════════════════
	//  形态转换与死亡判定
	// ═══════════════════════════════════════════════════════════════════════

	/// <summary>
	/// 第一次血量归零时阻止死亡并进入缔造者形态；已转换过后则允许正常死亡。
	/// </summary>
	public override bool ShouldDie(Creature creature)
	{
		if (creature != Creature)
		{
			return true;
		}

		return _hasEnteredCreatorForm;
	}

	/// <summary>第一次「假死」时不要把怪物移出战斗，以便执行变身逻辑。</summary>
	public override bool ShouldCreatureBeRemovedFromCombatAfterDeath(Creature creature)
	{
		if (creature != Creature)
		{
			return true;
		}

		return _hasEnteredCreatorForm;
	}

	/// <summary>门扉形态假死期间避免战斗被判定为胜利结束。</summary>
	public override bool ShouldStopCombatFromEnding()
	{
		return !_hasEnteredCreatorForm;
	}

	/// <summary>血量第一次降到 0 时触发，转入缔造者形态。</summary>
	public override async Task AfterPreventingDeath(Creature creature)
	{
		if (creature != Creature || _hasEnteredCreatorForm)
		{
			return;
		}

		await EnterCreatorFormAsync();
	}

	public override async Task AfterAddedToRoom()
	{
		await base.AfterAddedToRoom();

		// 尝试将模型与视觉节点关联（如果视觉场景实现了 Initialize/SetVisualState）
		var creatureNode = Creature.GetCreatureNode();
		if (creatureNode != null)
		{
			var visuals = creatureNode.Visuals;
			if (visuals != null)
			{
				// 如果该视觉节点提供 Initialize 方法，可在此处调用以建立绑定。
				// 目前无法确定具体 API 签名，因此先仅同步状态以避免编译错误。

				// 同步初始视觉状态并订阅后续变化
				try
				{
					visuals.CallDeferred("SetVisualState", CurrentVisualState);
				}
				catch
				{
				}

				OnVisualStateChanged += state =>
				{
					try
					{
						visuals.CallDeferred("SetVisualState", state);
					}
					catch
					{
					}
				};
			}
		}
	}

	// 可选：如果你确认游戏 API 中存在 BattleModel 与 OnBattleStart 回调，可以取消下面方法的注释并调整类型。
	/*
	public override void OnBattleStart(BattleModel battle)
	{
		// 尝试在 battle 中查找视觉节点并调用 Initialize(this)
		// 不同游戏版本中查找方式不同，下面是一个示例思路：
		// - 如果有 NCombatRoom / 战斗场景容器，可遍历其子节点查找 DoormakerBossVisual
		// - 或者视觉节点可以通过 Creature.GetCreatureNode() 获取（已在 AfterAddedToRoom 中处理）

		// 示例（伪代码，需根据实际类型调整并取消注释后编译）：
		// foreach (var node in battle.GetAllVisualNodes())
		// {
		//     if (node is DoormakerBossVisual visual && visual.NameMatchesCreature(this))
		//     {
		//         visual.Initialize(this);
		//         return;
		//     }
		// }

		// 若找不到，则静默失败；可手动在场景中将视觉与模型关联。
	}
	*/

	/// <summary>进入第二阶段：清状态、换视觉、将血量设为 450/450，并切换到缔造者行动。</summary>
	private async Task EnterCreatorFormAsync()
	{
		_hasEnteredCreatorForm = true;
		_isUsingDoorMoves = false;

		await ClearDoorFormStatesAsync();
		await UpdateVisualsForCreatorFormAsync();

		decimal scaledHp = Creature.ScaleHpForMultiplayer(
			CreatorFormHp,
			CombatState.Encounter,
			CombatState.Players.Count,
			CombatState.RunState.CurrentActIndex);

		await CreatureCmd.SetMaxHp(Creature, scaledHp);
		await CreatureCmd.Heal(Creature, scaledHp);

		SetMoveImmediate(_creatorGainStrengthDebuffState, forceTransition: true);
	}

	/// <summary>缔造者 2 回合结束后，回到门扉行动循环（血量保持缔造者阶段的数值）。</summary>
	private async Task SwitchBackToDoorFormPatternAsync()
	{
		_isUsingDoorMoves = true;
		await UpdateVisualsForDoorFormAsync();
		// 下一回合将从门扉第 1 招（获得力量）开始，由 creatorAttack32 → doorGainStrength 的 FollowUp 保证
	}

	/// <summary>清除门扉阶段可能残留的状态（格挡等）。</summary>
	private async Task ClearDoorFormStatesAsync()
	{
		if (Creature.Block > 0)
		{
			await CreatureCmd.LoseBlock(Creature, Creature.Block);
		}

		// 若需要移除门扉阶段获得的力量等 Power，可在此补充 PowerCmd.Remove 调用
	}

	// ═══════════════════════════════════════════════════════════════════════
	//  缔造者随机负面效果（饥饿 / 贪婪 / 狠瞪，持续 1 回合）
	// ═══════════════════════════════════════════════════════════════════════

	/// <summary>从三种 1 回合负面效果中随机选取一种施加给所有目标玩家，并返回对应视觉动画名。</summary>
	private async Task<string?> ApplyRandomCreatorDebuffAsync(IReadOnlyList<Creature> targets)
	{
		int roll = Rng.NextInt(0, 3);
		switch (roll)
		{
			case 0:
				await PowerCmd.Apply<HungerPower>(
					new ThrowingPlayerChoiceContext(), targets, 1m, Creature, null);
				return "hunger";
			case 1:
				await PowerCmd.Apply<GreedPower>(
					new ThrowingPlayerChoiceContext(), targets, 1m, Creature, null);
				return "greed";
			default:
				await PowerCmd.Apply<GlarePower>(
					new ThrowingPlayerChoiceContext(), targets, 1m, Creature, null);
				return "glare";
		}
	}

	// ════════════════════════════════════════════════════════════════
	//  视觉表现（模型仅更新状态，由场景响应）
	// ════════════════════════════════════════════════════════════════

	// 切换到缔造者形态的视觉状态通知（模型只更新状态，视觉由外部场景响应）
	private Task UpdateVisualsForCreatorFormAsync()
	{
		SetVisualState("creator");
		return Task.CompletedTask;
	}

	// 切回门扉形态的视觉状态通知（模型只更新状态，视觉由外部场景响应）
	private Task UpdateVisualsForDoorFormAsync()
	{
		SetVisualState("door");
		return Task.CompletedTask;
	}

	// ═══════════════════════════════════════════════════════════════════════
	//  动画状态机（默认攻击 / 施法 / 受击 / 死亡）
	// ═══════════════════════════════════════════════════════════════════════

	public override CreatureAnimator GenerateAnimator(MegaSprite controller)
	{
		AnimState idle = new("idle_loop", isLooping: true);
		AnimState cast = new("cast");
		AnimState attack = new("attack");
		AnimState hurt = new("hurt");
		AnimState die = new("die");

		cast.NextState = idle;
		attack.NextState = idle;
		hurt.NextState = idle;

		CreatureAnimator animator = new(idle, controller);
		animator.AddAnyState("Cast", cast);
		animator.AddAnyState("Attack", attack);
		animator.AddAnyState("Hit", hurt);
		animator.AddAnyState("Dead", die);
		return animator;
	}
}