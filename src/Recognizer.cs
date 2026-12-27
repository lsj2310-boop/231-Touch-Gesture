using System;
using System.Collections.Generic;

namespace TouchGesture231
{
    public enum Dir { Left, Right, Up, Down }

    public struct Contact
    {
        public int Id; public double X, Y; // mm
        public bool Tip, Confident;
    }

    /// 한 프레임이 여러 보고서로 나뉘어 와도 하나로 합친다.
    /// 접촉 수(count)는 첫 보고서에만 있고 이어지는 보고서는 0이다.
    public class FrameAssembler
    {
        int remaining;
        readonly List<Contact> buf = new List<Contact>();

        /// 완성된 프레임이 있으면 돌려주고, 아직이면 null.
        public List<Contact> Add(int count, IList<Contact> slots)
        {
            if (count > 0) { remaining = count; buf.Clear(); }
            else if (remaining == 0) return null; // 버튼만 눌린 보고서
            for (int i = 0; i < slots.Count && remaining > 0; i++) { buf.Add(slots[i]); remaining--; }
            if (remaining > 0) return null;
            var f = new List<Contact>(buf);
            buf.Clear();
            return f;
        }
        public void Reset() { remaining = 0; buf.Clear(); }
    }

    /// 손가락 움직임 → 제스처. 손가락 하나가 떨어지는 순간 판정하며,
    /// 한 번 손을 대서 뗄 때까지 최대 한 번만 실행한다.
    public class Recognizer
    {
        class Track { public double X0, Y0, X, Y; public long T0; }

        public double Sensitivity = 1.0; // 클수록 짧게 긁어도 인식
        public event Action<int, Dir> Gesture;
        public event Action Released; // 모든 손가락이 떨어졌을 때

        readonly Dictionary<int, Track> tracks = new Dictionary<int, Track>();
        readonly HashSet<int> palms = new HashSet<int>();
        int max; bool consumed; long lastTime;

        public void Frame(IList<Contact> contacts, long ms)
        {
            // 떨어짐 신호를 놓친 채 새 터치가 시작된 경우
            if (tracks.Count > 0 && ms - lastTime > 300) Finish();
            lastTime = ms;

            var down = new Dictionary<int, Contact>();
            foreach (var c in contacts)
            {
                if (!c.Tip) { palms.Remove(c.Id); continue; }
                if (!c.Confident) palms.Add(c.Id);
                if (!palms.Contains(c.Id)) down[c.Id] = c;
            }

            if (max >= 2 && !consumed && tracks.Count == max && down.Count < max) Evaluate(lastTime);

            var gone = new List<int>();
            foreach (var id in tracks.Keys) if (!down.ContainsKey(id)) gone.Add(id);
            foreach (var id in gone) tracks.Remove(id);

            foreach (var c in down.Values)
            {
                Track t;
                if (!tracks.TryGetValue(c.Id, out t))
                    tracks[c.Id] = t = new Track { X0 = c.X, Y0 = c.Y, T0 = ms };
                t.X = c.X; t.Y = c.Y;
            }
            if (tracks.Count > max) max = tracks.Count;
            if (tracks.Count == 0) End();
        }

        /// 입력이 끊겼을 때 타이머가 호출한다.
        public void Idle(long ms) { if (tracks.Count > 0 && ms - lastTime > 300) Finish(); }

        void Finish()
        {
            if (max >= 2 && !consumed && tracks.Count == max) Evaluate(lastTime);
            End();
        }

        void End()
        {
            bool touched = max > 0;
            Reset();
            if (touched && Released != null) Released();
        }

        public void Reset() { tracks.Clear(); palms.Clear(); max = 0; consumed = false; }

        void Evaluate(long now)
        {
            int n = tracks.Count;
            if (n < 2 || n > 4) return;
            double mx = 0, my = 0; long t0 = long.MaxValue;
            foreach (var t in tracks.Values) { mx += t.X - t.X0; my += t.Y - t.Y0; t0 = Math.Min(t0, t.T0); }
            mx /= n; my /= n;
            bool horiz = Math.Abs(mx) > Math.Abs(my);
            double main = horiz ? mx : my, cross = horiz ? my : mx;

            // 두 손가락은 스크롤과 구분하려고 가로로 길고 빠르게 긁을 때만 인정한다.
            double need = (n == 2 ? 22 : horiz ? 14 : 11) / Sensitivity;
            double ratio = n == 2 ? 2.5 : 1.4;
            long limit = n == 2 ? 600 : 1500;
            if (n == 2 && !horiz) return;
            if (Math.Abs(main) < need || Math.Abs(main) < ratio * Math.Abs(cross) || now - t0 > limit) return;

            // 모든 손가락이 같은 방향으로 움직였는지 (확대·축소, 얹어 둔 손가락 제외)
            foreach (var t in tracks.Values)
            {
                double d = horiz ? t.X - t.X0 : t.Y - t.Y0;
                if (d * Math.Sign(main) < 0.35 * Math.Abs(main)) return;
            }
            consumed = true;
            var h = Gesture;
            if (h != null) h(n, horiz ? (mx > 0 ? Dir.Right : Dir.Left) : (my > 0 ? Dir.Down : Dir.Up));
        }
    }
}
