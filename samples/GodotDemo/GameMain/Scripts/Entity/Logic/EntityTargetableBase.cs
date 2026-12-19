//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Entity/EntityLogic/EnitityTargetable.cs
//------------------------------------------------------------

using System;

namespace GodotDemo.GameMain
{
    /// <summary>可受击/有血量的实体基类。</summary>
    public abstract class EntityTargetableBase : EntityLogicBase
    {
        public float HP { get; protected set; }

        public abstract float MaxHP { get; }

        public bool IsDead => HP <= 0f;

        public event Action<EntityTargetableBase, float> OnDamaged;

        public event Action<EntityTargetableBase> OnDead;

        public event Action<EntityTargetableBase> OnHidden;

        protected override void OnShow(object userData)
        {
            base.OnShow(userData);
            HP = MaxHP;
        }

        protected override void OnHide(bool isShutdown, object userData)
        {
            OnHidden?.Invoke(this);
            OnHidden = null;
            OnDead = null;
            OnDamaged = null;
            base.OnHide(isShutdown, userData);
        }

        public virtual void TakeDamage(float damage)
        {
            if (IsDead || damage <= 0f)
            {
                return;
            }

            HP -= damage;
            if (HP < 0f)
            {
                HP = 0f;
            }

            OnDamaged?.Invoke(this, damage);

            if (HP <= 0f)
            {
                Dead();
            }
        }

        protected virtual void Dead()
        {
            OnDead?.Invoke(this);
        }
    }
}
