using Godot;
using System;
using MyDoormakerBossMod.Monsters;

namespace MyDoormakerBossMod
{
    // 视图脚本：附加到 doormakerboss.tscn 的根节点
    public class DoormakerBossVisual : Node2D
    {
        private AnimatedSprite2D? _sprite;
        private MyDoormakerBoss? _model;

        public override void _Ready()
        {
            // 假定子节点名为 "Sprite"
            _sprite = GetNode<AnimatedSprite2D>("Sprite");
        }

        public void Initialize(MyDoormakerBoss bossModel)
        {
            if (bossModel == null) return;
            _model = bossModel;
            // 订阅模型事件
            bossModel.OnVisualStateChanged += OnVisualStateChanged;
            // 立即同步当前状态
            try
            {
                OnVisualStateChanged(bossModel.CurrentVisualState);
            }
            catch (Exception)
            {
                // 忽略初始化阶段的错误
            }
        }

        private void OnVisualStateChanged(string state)
        {
            if (_sprite == null || !IsInstanceValid(_sprite)) return;
            try
            {
                var frames = _sprite.SpriteFrames;
                if (frames != null && frames.HasAnimation(state))
                {
                    _sprite.Play(state);
                }
            }
            catch (Exception)
            {
                // 忽略播放错误以保持稳健
            }
        }

        public override void _ExitTree()
        {
            // 取消订阅以避免泄漏
            if (_model != null)
            {
                _model.OnVisualStateChanged -= OnVisualStateChanged;
            }
        }
    }
}
