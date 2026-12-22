using System;

namespace Wick.Core
{
    /// The village seen from above: the height of whatever stands in each square metre. The horde reads its way from here,
    /// and going up a wall is just a more expensive step, so they climb when walking around costs more.
    public sealed class Field
    {
        public const int N = 108;
        public const float World = 47f, Half = N * 0.5f, Step = 1.05f, TooHigh = 40f;
        static readonly int[] dx = { 1, 1, 0, -1, -1, -1, 0, 1 }, dz = { 0, 1, 1, 1, 0, -1, -1, -1 };

        public readonly float[] Height = new float[N * N];

        public static int Cell(float x, float z)
        {
            int i = Math.Min(N - 1, Math.Max(0, (int)Math.Floor(x + Half))), j = Math.Min(N - 1, Math.Max(0, (int)Math.Floor(z + Half)));
            return j * N + i;
        }

        public static float X(int cell) => cell % N - Half + 0.5f;
        public static float Z(int cell) => cell / N - Half + 0.5f;
        public float At(float x, float z) => Height[Cell(x, z)];

        /// Moving from a to b: walking, dropping down, or climbing.
        public int Cost(int a, int b, bool diagonal)
        {
            float up = Height[b] - Height[a];
            if (Height[b] >= TooHigh) return -1;
            int c = diagonal ? 14 : 10;
            if (up > Step) return diagonal ? -1 : c + 20 + (int)(up * 24f);
            return up < -Step ? diagonal ? -1 : c + 8 : c + (int)(Math.Abs(up) * 4f);
        }

        public sealed class Flow
        {
            public readonly int[] Cost = new int[N * N];
            public readonly sbyte[] Way = new sbyte[N * N];
            readonly int[] heap = new int[N * N * 8], key = new int[N * N * 8];
            int size;

            void Push(int k, int v)
            {
                if (size >= heap.Length) return;
                int i = size++;
                while (i > 0)
                {
                    int p = (i - 1) >> 1;
                    if (key[p] <= k) break;
                    key[i] = key[p];
                    heap[i] = heap[p];
                    i = p;
                }
                key[i] = k;
                heap[i] = v;
            }

            int Pop(out int k)
            {
                int v = heap[0];
                k = key[0];
                int lk = key[--size], lv = heap[size], i = 0;
                while (true)
                {
                    int c = i * 2 + 1;
                    if (c >= size) break;
                    if (c + 1 < size && key[c + 1] < key[c]) c++;
                    if (key[c] >= lk) break;
                    key[i] = key[c];
                    heap[i] = heap[c];
                    i = c;
                }
                key[i] = lk;
                heap[i] = lv;
                return v;
            }

            /// Fills the whole map with the way to one point.
            public void Aim(Field f, float x, float z, float radius = 0f)
            {
                for (int i = 0; i < Cost.Length; i++) { Cost[i] = int.MaxValue; Way[i] = -1; }
                size = 0;
                int r = (int)Math.Ceiling(radius);
                for (int j = -r; j <= r; j++)
                    for (int i = -r; i <= r; i++)
                    {
                        if (i * i + j * j > radius * radius + 0.1f) continue;
                        int c = Cell(x + i, z + j);
                        Cost[c] = 0;
                        Push(0, c);
                    }
                while (size > 0)
                {
                    int c = Pop(out int k);
                    if (k > Cost[c]) continue;
                    int cx = c % N, cz = c / N;
                    for (int d = 0; d < 8; d++)
                    {
                        int nx = cx + dx[d], nz = cz + dz[d];
                        if (nx < 0 || nz < 0 || nx >= N || nz >= N) continue;
                        int n = nz * N + nx;
                        bool diagonal = (d & 1) == 1;
                        if (diagonal && (f.Height[cz * N + nx] > f.Height[n] + Step || f.Height[nz * N + cx] > f.Height[n] + Step)) continue;
                        int cost = f.Cost(n, c, diagonal);
                        if (cost < 0 || k + cost >= Cost[n]) continue;
                        Cost[n] = k + cost;
                        Way[n] = (sbyte)((d + 4) & 7);
                        Push(k + cost, n);
                    }
                }
            }

            /// The next square to step on, or the same one when there is nowhere to go.
            public int Next(int cell)
            {
                int d = Way[cell];
                return d < 0 ? cell : cell + dz[d] * N + dx[d];
            }
        }
    }
}
