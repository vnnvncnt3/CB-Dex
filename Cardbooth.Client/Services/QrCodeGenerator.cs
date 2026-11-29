using System.Text;

namespace Cardbooth.Client.Services;

/// <summary>
/// Pure C# ISO/IEC 18004 QR Code encoder (Byte mode, ECC Level L, Versions 1–5).
/// Produces a boolean module matrix ready for inline SVG rendering with zero external dependencies.
/// </summary>
public static class QrCodeGenerator
{
    private static readonly int[] DataCodewordsByVersion = [0, 19, 34, 55, 80, 108];
    private static readonly int[] EcCodewordsByVersion = [0, 7, 10, 15, 20, 26];
    private static readonly byte[] GfExp = BuildExpTable();
    private static readonly byte[] GfLog = BuildLogTable(GfExp);

    public static bool[,] Encode(string text)
    {
        var payload = Encoding.UTF8.GetBytes(string.IsNullOrEmpty(text) ? "CB-DEX" : text);
        if (payload.Length > 106)
        {
            payload = payload[..106];
        }

        var version = SelectVersion(payload.Length);
        var dataCodewords = DataCodewordsByVersion[version];
        var ecCodewords = EcCodewordsByVersion[version];

        var data = EncodeDataCodewords(payload, dataCodewords);
        var ecc = ComputeReedSolomon(data, ecCodewords);
        var allCodewords = new byte[data.Length + ecc.Length];
        Array.Copy(data, 0, allCodewords, 0, data.Length);
        Array.Copy(ecc, 0, allCodewords, data.Length, ecc.Length);

        var size = 17 + (4 * version);
        var modules = new bool[size, size];
        var isFunction = new bool[size, size];

        DrawFunctionPatterns(modules, isFunction, version, size);
        PlaceCodewords(modules, isFunction, allCodewords, size);

        var bestMask = 0;
        var bestPenalty = int.MaxValue;
        bool[,]? bestGrid = null;

        for (var mask = 0; mask < 8; mask++)
        {
            var candidate = (bool[,])modules.Clone();
            ApplyMask(candidate, isFunction, mask, size);
            DrawFormatInfo(candidate, mask, size);
            var penalty = ComputePenalty(candidate, size);
            if (penalty < bestPenalty)
            {
                bestPenalty = penalty;
                bestMask = mask;
                bestGrid = candidate;
            }
        }

        return bestGrid ?? modules;
    }

    private static int SelectVersion(int byteLength)
    {
        // Header (4 mode bits + 8 count bits = 12 bits) + 8 * byteLength + 4 terminator bits <= dataCodewords * 8
        for (var v = 1; v <= 5; v++)
        {
            if (byteLength + 2 <= DataCodewordsByVersion[v])
            {
                return v;
            }
        }
        return 5;
    }

    private static byte[] EncodeDataCodewords(byte[] payload, int dataCodewords)
    {
        var totalBits = dataCodewords * 8;
        var bits = new List<bool>(totalBits);

        AppendBits(bits, 0b0100, 4); // Byte mode
        AppendBits(bits, payload.Length, 8);
        foreach (var b in payload)
        {
            AppendBits(bits, b, 8);
        }

        var terminatorBits = Math.Min(4, totalBits - bits.Count);
        for (var i = 0; i < terminatorBits; i++) bits.Add(false);

        while (bits.Count % 8 != 0) bits.Add(false);

        var result = new byte[dataCodewords];
        var byteCount = bits.Count / 8;
        for (var i = 0; i < byteCount; i++)
        {
            byte val = 0;
            for (var b = 0; b < 8; b++)
            {
                if (bits[(i * 8) + b]) val |= (byte)(1 << (7 - b));
            }
            result[i] = val;
        }

        var padIndex = 0;
        for (var i = byteCount; i < dataCodewords; i++)
        {
            result[i] = (padIndex++ % 2 == 0) ? (byte)0xEC : (byte)0x11;
        }

        return result;
    }

    private static void AppendBits(List<bool> bits, int value, int length)
    {
        for (var i = length - 1; i >= 0; i--)
        {
            bits.Add(((value >> i) & 1) != 0);
        }
    }

    private static byte[] ComputeReedSolomon(byte[] data, int ecCount)
    {
        var generator = BuildGeneratorPolynomial(ecCount);
        var remainder = new byte[ecCount];

        foreach (var b in data)
        {
            var factor = (byte)(b ^ remainder[0]);
            Array.Copy(remainder, 1, remainder, 0, ecCount - 1);
            remainder[ecCount - 1] = 0;

            if (factor == 0) continue;
            for (var i = 0; i < ecCount; i++)
            {
                remainder[i] ^= GfMultiply(generator[i], factor);
            }
        }

        return remainder;
    }

    private static byte[] BuildGeneratorPolynomial(int degree)
    {
        var poly = new byte[degree];
        poly[degree - 1] = 1;
        byte root = 1;

        for (var i = 0; i < degree; i++)
        {
            for (var j = 0; j < degree; j++)
            {
                poly[j] = GfMultiply(poly[j], root);
                if (j + 1 < degree)
                {
                    poly[j] ^= poly[j + 1];
                }
            }
            root = GfMultiply(root, 0x02);
        }

        return poly;
    }

    private static byte GfMultiply(byte x, byte y)
    {
        if (x == 0 || y == 0) return 0;
        return GfExp[(GfLog[x] + GfLog[y]) % 255];
    }

    private static byte[] BuildExpTable()
    {
        var exp = new byte[512];
        var v = 1;
        for (var i = 0; i < 255; i++)
        {
            exp[i] = (byte)v;
            exp[i + 255] = (byte)v;
            v <<= 1;
            if ((v & 0x100) != 0) v ^= 0x11D;
        }
        return exp;
    }

    private static byte[] BuildLogTable(byte[] exp)
    {
        var log = new byte[256];
        for (var i = 0; i < 255; i++)
        {
            log[exp[i]] = (byte)i;
        }
        return log;
    }

    private static void DrawFunctionPatterns(bool[,] modules, bool[,] isFunction, int version, int size)
    {
        DrawFinder(modules, isFunction, 0, 0, size);
        DrawFinder(modules, isFunction, 0, size - 7, size);
        DrawFinder(modules, isFunction, size - 7, 0, size);

        // Alignment pattern (Versions 2-5 have 1 non-overlapping alignment center at size - 7, size - 7)
        if (version >= 2)
        {
            DrawAlignment(modules, isFunction, size - 7, size - 7);
        }

        // Timing patterns
        for (var i = 8; i < size - 8; i++)
        {
            var dark = i % 2 == 0;
            SetFunctionModule(modules, isFunction, 6, i, dark);
            SetFunctionModule(modules, isFunction, i, 6, dark);
        }

        // Dark module
        SetFunctionModule(modules, isFunction, size - 8, 8, true);

        // Reserve format info strips
        for (var i = 0; i < 9; i++)
        {
            if (i != 6)
            {
                isFunction[8, i] = true;
                isFunction[i, 8] = true;
            }
        }
        for (var i = 0; i < 8; i++)
        {
            isFunction[8, size - 1 - i] = true;
            if (i < 7)
            {
                isFunction[size - 1 - i, 8] = true;
            }
        }
    }

    private static void DrawFinder(bool[,] modules, bool[,] isFunction, int top, int left, int size)
    {
        for (var r = -1; r <= 7; r++)
        {
            for (var c = -1; c <= 7; c++)
            {
                var rr = top + r;
                var cc = left + c;
                if (rr < 0 || rr >= size || cc < 0 || cc >= size) continue;

                var dist = Math.Max(Math.Abs(r - 3), Math.Abs(c - 3));
                var dark = dist is 0 or 1 or 3;
                SetFunctionModule(modules, isFunction, rr, cc, dark);
            }
        }
    }

    private static void DrawAlignment(bool[,] modules, bool[,] isFunction, int centerRow, int centerCol)
    {
        for (var r = -2; r <= 2; r++)
        {
            for (var c = -2; c <= 2; c++)
            {
                var dist = Math.Max(Math.Abs(r), Math.Abs(c));
                SetFunctionModule(modules, isFunction, centerRow + r, centerCol + c, dist is 0 or 2);
            }
        }
    }

    private static void SetFunctionModule(bool[,] modules, bool[,] isFunction, int r, int c, bool dark)
    {
        modules[r, c] = dark;
        isFunction[r, c] = true;
    }

    private static void PlaceCodewords(bool[,] modules, bool[,] isFunction, byte[] data, int size)
    {
        var bitIndex = 0;
        var totalBits = data.Length * 8;
        var upward = true;

        for (var right = size - 1; right >= 1; right -= 2)
        {
            if (right == 6) right = 5;

            for (var step = 0; step < size; step++)
            {
                var row = upward ? (size - 1 - step) : step;
                for (var dx = 0; dx < 2; dx++)
                {
                    var col = right - dx;
                    if (isFunction[row, col]) continue;

                    var bit = false;
                    if (bitIndex < totalBits)
                    {
                        bit = ((data[bitIndex >> 3] >> (7 - (bitIndex & 7))) & 1) != 0;
                        bitIndex++;
                    }
                    modules[row, col] = bit;
                }
            }
            upward = !upward;
        }
    }

    private static void ApplyMask(bool[,] modules, bool[,] isFunction, int mask, int size)
    {
        for (var r = 0; r < size; r++)
        {
            for (var c = 0; c < size; c++)
            {
                if (isFunction[r, c]) continue;

                var invert = mask switch
                {
                    0 => (r + c) % 2 == 0,
                    1 => r % 2 == 0,
                    2 => c % 3 == 0,
                    3 => (r + c) % 3 == 0,
                    4 => ((r / 2) + (c / 3)) % 2 == 0,
                    5 => ((r * c) % 2) + ((r * c) % 3) == 0,
                    6 => (((r * c) % 2) + ((r * c) % 3)) % 2 == 0,
                    7 => (((r + c) % 2) + ((r * c) % 3)) % 2 == 0,
                    _ => false
                };

                if (invert) modules[r, c] = !modules[r, c];
            }
        }
    }

    private static void DrawFormatInfo(bool[,] modules, int mask, int size)
    {
        // ECC Level L = 01
        var data = (0b01 << 3) | mask;
        var rem = data << 10;
        for (var i = 4; i >= 0; i--)
        {
            if (((rem >> (i + 10)) & 1) != 0)
            {
                rem ^= 0x537 << i;
            }
        }
        var bits = ((data << 10) | rem) ^ 0x5412;

        // Top-left horizontal & vertical
        for (var i = 0; i <= 5; i++) modules[8, i] = ((bits >> (14 - i)) & 1) != 0;
        modules[8, 7] = ((bits >> 8) & 1) != 0;
        modules[8, 8] = ((bits >> 7) & 1) != 0;
        modules[7, 8] = ((bits >> 6) & 1) != 0;
        for (var i = 0; i <= 5; i++) modules[5 - i, 8] = ((bits >> (5 - i)) & 1) != 0;

        // Bottom-left & top-right
        for (var i = 0; i < 7; i++) modules[size - 1 - i, 8] = ((bits >> (14 - i)) & 1) != 0;
        for (var i = 0; i < 8; i++) modules[8, size - 8 + i] = ((bits >> (7 - i)) & 1) != 0;
    }

    private static int ComputePenalty(bool[,] m, int size)
    {
        var penalty = 0;

        // Rule 1: 5+ consecutive same-color modules
        for (var r = 0; r < size; r++)
        {
            penalty += LinePenalty(m, size, r, isRow: true);
            penalty += LinePenalty(m, size, r, isRow: false);
        }

        // Rule 2: 2x2 blocks
        for (var r = 0; r < size - 1; r++)
        {
            for (var c = 0; c < size - 1; c++)
            {
                var color = m[r, c];
                if (m[r, c + 1] == color && m[r + 1, c] == color && m[r + 1, c + 1] == color)
                {
                    penalty += 3;
                }
            }
        }

        // Rule 4: dark proportion
        var darkCount = 0;
        for (var r = 0; r < size; r++)
        {
            for (var c = 0; c < size; c++)
            {
                if (m[r, c]) darkCount++;
            }
        }
        var total = size * size;
        var k = Math.Abs((darkCount * 20) - (total * 10)) / total;
        penalty += k * 10;

        return penalty;
    }

    private static int LinePenalty(bool[,] m, int size, int index, bool isRow)
    {
        var score = 0;
        var runColor = false;
        var runLen = 0;

        for (var i = 0; i < size; i++)
        {
            var val = isRow ? m[index, i] : m[i, index];
            if (i == 0 || val != runColor)
            {
                if (runLen >= 5) score += 3 + (runLen - 5);
                runColor = val;
                runLen = 1;
            }
            else
            {
                runLen++;
            }
        }
        if (runLen >= 5) score += 3 + (runLen - 5);
        return score;
    }
}
