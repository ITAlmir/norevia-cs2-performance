using System;
using System.Linq;

namespace CS2PerformanceSystem.Licensing
{
    public static class LicenseValidator
    {
        // Format: NOREVIA-PRIME-XXXX-XXXX
        // gdje je zadnji blok checksum nad prva 3 bloka (jednostavan, offline)

        public static bool IsValid(string key)
        {
            key = key.Trim().ToUpperInvariant();

            var parts = key.Split('-', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 4) return false;

            if (parts[0] != "NOREVIA") return false;
            if (parts[1] != "PRIME") return false;

            var p2 = parts[2];
            var p3 = parts[3];

            if (!IsBlock(p2) || !IsBlock(p3)) return false;

            // checksum: last block must equal Checksum(first3 parts)
            var expected = MakeChecksum($"{parts[0]}-{parts[1]}-{parts[2]}");
            return p3 == expected;
        }

        private static bool IsBlock(string s)
            => s.Length == 4 && s.All(ch => char.IsLetterOrDigit(ch));

        // simple checksum -> 4 chars base36
        private static string MakeChecksum(string input)
        {
            int sum = 0;
            foreach (var ch in input)
                sum = (sum * 31 + ch) & 0x7FFFFFFF;

            return ToBase36(sum).PadLeft(4, '0')[..4];
        }

        private static string ToBase36(int value)
        {
            const string chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            if (value == 0) return "0";

            var v = value;
            var result = "";
            while (v > 0)
            {
                result = chars[v % 36] + result;
                v /= 36;
            }
            return result;
        }

        public static string GenerateKey(string block)
        {
            block = (block.Trim().ToUpperInvariant() + "0000")[..4];
            var prefix = $"NOREVIA-PRIME-{block}";
            var checksum = MakeChecksum(prefix);
            return $"{prefix}-{checksum}";
        }
    }
}