//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA PlayerLogic; Godot entity adaptation.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Fsm;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
	public sealed class PlayerConstantData
	{
		public float Speed = 3f;
		public float RunMultiplier = 2f;
		public float AimMoveMultiplier = 0.3f;
		public float DashSpeed = 12f;
		public float DashDuration = 0.25f;
		public float DashCooldown = 0.6f;
	}

	/// <summary>玩家实体逻辑。Godot CharacterBody3D 由实体场景提供，逻辑由 EntityManager 创建。</summary>
	public sealed class PlayerLogic : EntityLogic
	{
		private IFsm<PlayerLogic> m_Fsm;
		private PlayerActor m_Actor;
		private float m_DashCooldownRemaining;

		public PlayerConstantData ConstantData { get; } = new PlayerConstantData();
		public IPlayerInputSource InputSource { get; private set; } = new KeyboardPlayerInput();
		public PlayerInputFrame InputFrame { get; private set; }
		public Vector3 DesiredVelocity { get; set; }
		public Vector3 DesiredForward { get; set; } = Vector3.Forward;
		public bool DashRequested { get; set; }
		public bool Aiming { get; private set; }
		public bool CanDash => m_DashCooldownRemaining <= 0f;
		public string CurrentStateName => m_Fsm?.CurrentState?.GetType().Name ?? string.Empty;
		public PlayerActor Actor => m_Actor;

		public Vector3 GetMoveDirection()
		{
			Vector2 input = InputFrame.Move;
			if (input.LengthSquared() < 0.0001f)
			{
				return Vector3.Zero;
			}

			Vector3 forward = m_Actor?.CameraRig?.HorizontalForward ?? Vector3.Forward;
			Vector3 right = m_Actor?.CameraRig?.HorizontalRight ?? Vector3.Right;
			Vector3 direction = right * input.X + forward * input.Y;
			return direction.LengthSquared() > 1f ? direction.Normalized() : direction;
		}

		protected override void OnInit(object userData)
		{
			base.OnInit(userData);
			m_Actor = EntityNode as PlayerActor;
			if (m_Actor == null)
			{
				Log.Error("PlayerLogic requires a PlayerActor root node.");
				return;
			}

			if (userData is IPlayerInputSource inputSource)
			{
				InputSource = inputSource;
			}

			m_Actor.Bind(this);
			CreateStateMachine();
		}

		protected override void OnShow(object userData)
		{
			base.OnShow(userData);
			m_Actor?.Bind(this);
			if (m_Fsm == null)
			{
				CreateStateMachine();
			}
		}

		protected override void OnRecycle()
		{
			FsmComponent fsmComponent = GameEntry.GetComponent<FsmComponent>();
			if (m_Fsm != null)
			{
				fsmComponent?.DestroyFsm(m_Fsm);
				m_Fsm = null;
			}

			m_Actor?.Unbind(this);
			base.OnRecycle();
		}

		protected override void OnPhysicsProcess(double delta)
		{
			float dt = (float)delta;
			if (m_DashCooldownRemaining > 0f)
			{
				m_DashCooldownRemaining -= dt;
			}

			InputFrame = InputSource?.Read() ?? default;
			DashRequested = InputFrame.Dash && CanDash;
			Aiming = InputFrame.Aim;

			// Entity 转发这个回调，只在实体可见且逻辑启用时运行。
			m_Actor?.ApplyLogicFrame(delta);
		}

		public void OnStateChanged(string from, string to)
		{
			Log.Info("玩家状态：{0} -> {1}", from, to);
			if (to == nameof(PlayerDashState))
			{
				m_DashCooldownRemaining = ConstantData.DashCooldown;
			}

			m_Actor?.PulseVisual();
		}

		private void CreateStateMachine()
		{
			FsmComponent fsmComponent = GameEntry.GetComponent<FsmComponent>();
			if (fsmComponent == null)
			{
				Log.Error("PlayerLogic: FsmComponent missing.");
				return;
			}

			m_Fsm = fsmComponent.CreateFsm("Player", this,
				new PlayerIdleState(),
				new PlayerMoveState(),
				new PlayerRunState(),
				new PlayerDashState(),
				new PlayerAimState());
			m_Fsm.Start<PlayerIdleState>();
			Log.Info("玩家状态机已启动：{0}", CurrentStateName);
		}
	}
}
