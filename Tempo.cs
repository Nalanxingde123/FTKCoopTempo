using System;
using System.Globalization;

namespace FTKCoopTempo
{
    // 每项以 0.05 倍为一级，滑条、配置文件与网络共用一份整数刻度。
    // 6 位可容纳 0 至 40 级，八项共 48 位，联机时只需要传一个十进制整数。
    internal struct Tempo
    {
        internal const int Count = 8;
        private readonly long bits;
        private static readonly int[] Maximum = { 20, 20, 40, 30, 40, 40, 30, 20 };
        private Tempo(long packed) { bits = packed; }
        internal long Code { get { return bits + 1; } }  // 0 单独保留给插件关停。
        internal static int Max(int i) { return Maximum[i]; }
        internal int Step(int i) { return (int)((bits >> (6 * i)) & 63L); }
        internal float Speed(int i) { return 1f + Step(i) / 20f; }
        internal float Travel { get { return Speed(0); } }
        internal float Boat { get { return Speed(1); } }
        internal float Turn { get { return Speed(2); } }
        internal float Focus { get { return Speed(3); } }
        internal float Dice { get { return Speed(4); } }
        internal float Encounter { get { return Speed(5); } }
        internal float Finish { get { return Speed(6); } }
        internal float Attack { get { return Speed(7); } }

        internal Tempo Set(int i, int step)
        {
            long value = Math.Max(0, Math.Min(Max(i), step));
            int shift = 6 * i;
            return new Tempo((bits & ~(63L << shift)) | (value << shift));
        }

        internal static bool IsValid(long code)
        {
            if (code <= 0 || code > (1L << 48)) return false;
            Tempo t = new Tempo(code - 1);
            for (int i = 0; i < Count; ++i) if (t.Step(i) > Max(i)) return false;
            return true;
        }

        internal static Tempo Decode(long code)
        {
            return IsValid(code) ? new Tempo(code - 1) : new Tempo();
        }

        // 沿用旧版三档的基础倍率。倍率为 1 时对应的参数保留游戏原值。
        internal static Tempo Preset(int level)
        {
            int n = Math.Max(1, Math.Min(3, level));
            return new Tempo().Set(0, 5*n).Set(1, 5*n).Set(2, 10*n).Set(3, 5*n)
                .Set(4, 10*n).Set(5, 10*n).Set(6, 10*n).Set(7, 5+5*n);
        }

        internal string Serialize()
        {
            string[] fields = new string[Count];
            for (int i = 0; i < Count; i++)
                fields[i] = Speed(i).ToString("0.00", CultureInfo.InvariantCulture);
            return string.Join(",", fields);
        }

        internal static Tempo Parse(string text, Tempo fallback)
        {
            string[] items = (text ?? "").Split(',');
            if (items.Length != Count) return fallback;
            Tempo result = new Tempo();
            for (int i = 0; i < Count; i++)
            {
                double speed;
                if (!double.TryParse(items[i], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
                                     out speed) || double.IsNaN(speed) || speed < 1 || speed > 3)
                    return fallback;
                result = result.Set(i, (int)Math.Round((speed - 1) * 20));
            }
            return result;
        }

        // 结果保留最短阅读时间，原本为零的等待始终保留为零。
        internal static float Shorten(float seconds, float multiplier, float minimum)
        {
            if (seconds <= minimum || multiplier <= 1f) return seconds;
            return Math.Max(minimum, seconds / multiplier);
        }
    }

    // 仅借用攻击动画时钟，游戏接管快进、暂停或超过八秒时退出。
    internal sealed class AttackWindow
    {
        private bool ownsTime;
        private bool blocked;
        private float before, written, startedAt;
        private const float Timeout = 8f;
        internal float Next(float current, bool attacking, bool vanillaSkip, float target, float now)
        {
            // 游戏已经接管手动快进时，归还控制权，不能把它刚写的速度覆盖掉。
            if (vanillaSkip)
            {
                ownsTime = false;
                blocked = attacking;
                return current;
            }
            if (!attacking || target <= 1f)
            {
                blocked = false;
                return Restore(current);
            }
            // 外部暂停、慢动作或另一处主动改速时，本次攻击不再争夺控制权。
            if (current < 1f || (ownsTime && current != written))
            {
                ownsTime = false;
                blocked = true;
                return current;
            }
            // 万一角色被移除，没能走到回待机的逻辑，也只能加速有限时间。
            if (ownsTime && now - startedAt >= Timeout)
            {
                blocked = true;
                return Restore(current);
            }
            if (blocked) return current;
            if (!ownsTime)
            {
                if (current >= target) return current;
                before = current;
                startedAt = now;
                ownsTime = true;
            }
            written = Math.Max(before, target);
            return written;
        }
        private float Restore(float current)
        {
            bool canRestore = ownsTime && current == written;
            ownsTime = false;
            return canRestore ? before : current;
        }
    }
}
