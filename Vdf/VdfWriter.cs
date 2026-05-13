using System.Text;

namespace CS2PerformanceSystem.Vdf
{
    public static class VdfWriter
    {
        public static string Write(VdfNode root)
        {
            var sb = new StringBuilder();
            foreach (var kv in root.Children)
            {
                WriteNode(sb, kv.Value, 0);
            }
            return sb.ToString();
        }

        private static void WriteNode(StringBuilder sb, VdfNode node, int indent)
        {
            var pad = new string('\t', indent);

            if (node.IsLeaf)
            {
                sb.Append(pad)
                  .Append('"').Append(E(node.Key)).Append('"')
                  .Append('\t')
                  .Append('"').Append(E(node.Value!)).Append('"')
                  .Append('\n');
                return;
            }

            sb.Append(pad).Append('"').Append(E(node.Key)).Append('"').Append('\n');
            sb.Append(pad).Append("{\n");
            foreach (var child in node.Children.Values)
                WriteNode(sb, child, indent + 1);
            sb.Append(pad).Append("}\n");
        }

        private static string E(string s) => (s ?? "").Replace("\"", "\\\"");
    }
}