using System.Collections.Generic;

namespace CS2PerformanceSystem.Vdf
{
    public class VdfNode
    {
        public string Key { get; set; } = "";
        public string? Value { get; set; } = null; // ako je leaf
        public Dictionary<string, VdfNode> Children { get; } = new();

        public bool IsLeaf => Value != null;
    }
}