using System.Numerics;

namespace RegForge.Core.Ecc;

/// <summary>
/// Mathematical Hsiao minimum odd-weight-column SECDED code generator and reference codec.
/// Guarantees distance >= 4 for ANY data width k >= 4:
/// - Every single-bit error (data or check bit) produces a unique odd-weight syndrome -> exact correction.
/// - Every double-bit error (any 2 bits in codeword) produces a non-zero even-weight syndrome -> guaranteed detection.
/// - Balanced row weights minimize Verilog XOR-tree depth.
/// </summary>
public sealed class HsiaoCode
{
    public int DataBits { get; }
    public int CheckBits { get; }
    public int TotalBits => DataBits + CheckBits;

    /// <summary>Column vector (m-bit mask) for each data bit i in [0..DataBits-1].</summary>
    public uint[] DataColumns { get; }

    /// <summary>Row mask (k-bit mask) for each check bit r in [0..CheckBits-1].</summary>
    public ulong[] RowMasks { get; }

    private HsiaoCode(int dataBits, int checkBits, uint[] dataColumns, ulong[] rowMasks)
    {
        DataBits = dataBits;
        CheckBits = checkBits;
        DataColumns = dataColumns;
        RowMasks = rowMasks;
    }

    public static int MinCheckBits(int dataBits)
    {
        if (dataBits < 1 || dataBits > 64)
            throw new ArgumentOutOfRangeException(nameof(dataBits), "SECDED data width must be in [1..64].");

        for (int m = 3; m <= 12; m++)
        {
            long capacity = 0;
            for (int w = 3; w <= m; w += 2)
                capacity += Choose(m, w);
            if (capacity >= dataBits)
                return m;
        }
        throw new InvalidOperationException($"Unable to find SECDED check bit count for k={dataBits}.");
    }

    public static HsiaoCode Create(int dataBits)
    {
        int m = MinCheckBits(dataBits);
        var candidatesByWeight = new List<List<uint>>();
        for (int w = 3; w <= m; w += 2)
        {
            var list = new List<uint>();
            GenerateCombinations(m, w, 0, 0u, list);
            candidatesByWeight.Add(list);
        }

        // Greedy row-weight balancing: pick odd-weight columns minimizing max row fan-in
        var rowWeights = new int[m];
        var chosen = new uint[dataBits];
        int idx = 0;

        foreach (var pool in candidatesByWeight)
        {
            var remaining = new List<uint>(pool);
            while (idx < dataBits && remaining.Count > 0)
            {
                int bestPos = 0;
                int bestScore = int.MaxValue;
                int bestMaxRow = int.MaxValue;

                for (int c = 0; c < remaining.Count; c++)
                {
                    uint col = remaining[c];
                    int maxRow = 0;
                    int sumSq = 0;
                    for (int r = 0; r < m; r++)
                    {
                        int rw = rowWeights[r] + (((col >> r) & 1u) != 0 ? 1 : 0);
                        if (rw > maxRow) maxRow = rw;
                        sumSq += rw * rw;
                    }
                    if (maxRow < bestMaxRow || (maxRow == bestMaxRow && sumSq < bestScore))
                    {
                        bestMaxRow = maxRow;
                        bestScore = sumSq;
                        bestPos = c;
                    }
                }

                uint picked = remaining[bestPos];
                remaining.RemoveAt(bestPos);
                chosen[idx++] = picked;
                for (int r = 0; r < m; r++)
                {
                    if (((picked >> r) & 1u) != 0)
                        rowWeights[r]++;
                }
            }
        }

        var rowMasks = new ulong[m];
        for (int r = 0; r < m; r++)
        {
            ulong mask = 0;
            for (int d = 0; d < dataBits; d++)
            {
                if (((chosen[d] >> r) & 1u) != 0)
                    mask |= 1UL << d;
            }
            rowMasks[r] = mask;
        }

        return new HsiaoCode(dataBits, m, chosen, rowMasks);
    }

    public uint EncodeCheckBits(ulong data)
    {
        uint cb = 0;
        for (int r = 0; r < CheckBits; r++)
        {
            ulong masked = data & RowMasks[r];
            if ((BitOperations.PopCount(masked) & 1) != 0)
                cb |= 1u << r;
        }
        return cb;
    }

    public (ulong CorrectedData, uint CorrectedCheckBits, uint Syndrome, bool SingleBitError, bool DoubleBitError) Decode(
        ulong storedData, uint storedCheckBits)
    {
        uint recomputed = EncodeCheckBits(storedData);
        uint maskCheck = (1u << CheckBits) - 1u;
        uint syn = (recomputed ^ storedCheckBits) & maskCheck;

        if (syn == 0)
            return (storedData, storedCheckBits & maskCheck, 0u, false, false);

        bool oddWeight = (BitOperations.PopCount(syn) & 1) != 0;
        if (!oddWeight)
            return (storedData, storedCheckBits & maskCheck, syn, false, true);

        // Single-bit error: locate data bit or check bit
        ulong corrData = storedData;
        uint corrCb = storedCheckBits & maskCheck;

        bool matched = false;
        for (int d = 0; d < DataBits; d++)
        {
            if (DataColumns[d] == syn)
            {
                corrData ^= 1UL << d;
                matched = true;
                break;
            }
        }

        if (!matched)
        {
            for (int r = 0; r < CheckBits; r++)
            {
                if (syn == (1u << r))
                {
                    corrCb ^= 1u << r;
                    matched = true;
                    break;
                }
            }
        }

        // Unmapped odd-weight syndrome (possible 3-bit error) -> flag as DBE
        if (!matched)
            return (storedData, storedCheckBits & maskCheck, syn, false, true);

        return (corrData, corrCb, syn, true, false);
    }

    private static void GenerateCombinations(int n, int k, int start, uint current, List<uint> results)
    {
        if (k == 0)
        {
            results.Add(current);
            return;
        }
        for (int i = start; i <= n - k; i++)
        {
            GenerateCombinations(n, k - 1, i + 1, current | (1u << i), results);
        }
    }

    private static long Choose(int n, int k)
    {
        if (k < 0 || k > n) return 0;
        if (k == 0 || k == n) return 1;
        long res = 1;
        for (int i = 1; i <= k; i++)
            res = res * (n - i + 1) / i;
        return res;
    }
}
