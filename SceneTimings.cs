using System;
using System.Collections.Generic;

namespace FTKCoopTempo
{
    // 一次绑定对应一组场景实例。只在进图、对象更换或换档时写字段，
    // 无需逐帧改参数或修改游戏程序集。场景销毁后仍能安全清理记录。
    internal sealed class SceneTimings
    {
        private readonly List<Action> undo = new List<Action>();
        private GameFlow world;
        private VisualParams effects;
        private uiMovementSlots panel;
        private Tempo active;

        internal void Apply(GameFlow flow, VisualParams fx, uiMovementSlots slots, Tempo speed)
        {
            if (ReferenceEquals(world, flow) && ReferenceEquals(effects, fx) &&
                ReferenceEquals(panel, slots) && active.Code == speed.Code) return;

            Clear();
            world = flow;
            effects = fx;
            panel = slots;
            active = speed;
            if (flow != null) Travel(flow, speed.Travel, speed.Boat);
            if (fx != null) Dice(fx, speed);
            if (slots != null && speed.Turn > 1f) TurnPanel(slots, speed.Turn);
        }

        // 捕获每个字段的原值。其他插件若后来改写过这个值，卸载时尊重它的修改。
        private void Change(UnityEngine.Object owner, Func<float> read, Action<float> write,
                            float multiplier, float floor = -1f)
        {
            float saved = read();
            float next = floor < 0f ? saved * multiplier : Tempo.Shorten(saved, multiplier, floor);
            if (saved == next || float.IsNaN(next) || float.IsInfinity(next)) return;
            undo.Add(delegate
            {
                if (owner != null && read() == next) write(saved);
            });
            write(next);
        }

        // 每格的路程不变，速度乘 k，加减速度乘 k²，使加速段的距离也保持一致。
        // 不改寻路、行动点、格子数或客户端到达确认。
        private void Travel(GameFlow f, float k, float boat)
        {
            Change(f, () => f.m_MoveSpeed, v => f.m_MoveSpeed = v, k);
            Change(f, () => f.m_MoveSpeedMin, v => f.m_MoveSpeedMin = v, k);
            Change(f, () => f.m_MoveSneakSpeed, v => f.m_MoveSneakSpeed = v, k);
            Change(f, () => f.m_MoveAcceleration, v => f.m_MoveAcceleration = v, k * k);
            Change(f, () => f.m_MoveDecceleration, v => f.m_MoveDecceleration = v, k * k);
            k = boat;
            Change(f, () => f.m_BoatMoveSpeed, v => f.m_BoatMoveSpeed = v, k);
            Change(f, () => f.m_BoatMoveSpeedMin, v => f.m_BoatMoveSpeedMin = v, k);
            Change(f, () => f.m_BoatMoveAcceleration, v => f.m_BoatMoveAcceleration = v, k * k);
            Change(f, () => f.m_BoatMoveDecceleration, v => f.m_BoatMoveDecceleration = v, k * k);
        }

        // 普通判定和野外遭遇用不同的计时参数。只缩短间隔，保留结算协程，
        // 并给结果留出阅读时间。最后一个参数是可缩短到的最少秒数。
        private void Dice(VisualParams p, Tempo t)
        {
            Change(p, () => p.FocusAnimTime, v => p.FocusAnimTime = v, t.Focus, 0.15f);
            Change(p, () => p.m_SlotDelaySpeed, v => p.m_SlotDelaySpeed = v, t.Dice, 0.085f);
            Change(p, () => p.m_EncounterSlotDelaySpeed, v => p.m_EncounterSlotDelaySpeed = v, t.Encounter, 0.10f);
            Change(p, () => p.m_SlotEachAnimTime, v => p.m_SlotEachAnimTime = v, t.Dice, 0.10f);
            Change(p, () => p.m_SlotFinishSpeed, v => p.m_SlotFinishSpeed = v, t.Finish, 0.40f);
            Change(p, () => p.m_SlotFinishSpeedCombat, v => p.m_SlotFinishSpeedCombat = v, t.Finish, 0.45f);
            Change(p, () => p.m_EncounterSlotFinishSpeed, v => p.m_EncounterSlotFinishSpeed = v, t.Finish, 0.75f);
            Change(p, () => p.m_ActionSlotDisplayTimeout, v => p.m_ActionSlotDisplayTimeout = v, t.Finish, 0.85f);
        }

        // 回合开头的移动力面板有独立的展开、等待和淡出动画。
        private void TurnPanel(uiMovementSlots p, float k)
        {
            Change(p, () => p.m_TransitionTime, v => p.m_TransitionTime = v, k, 0.15f);
            Change(p, () => p.m_SlotAppearDelay, v => p.m_SlotAppearDelay = v, k, 0.10f);
            Change(p, () => p.m_FadeOutTime, v => p.m_FadeOutTime = v, k, 0.20f);
        }

        internal void Clear()
        {
            for (int i = undo.Count - 1; i >= 0; --i) undo[i]();
            undo.Clear();
            world = null;
            effects = null;
            panel = null;
            active = new Tempo();
        }
    }
}
