using System.Collections.Generic;

namespace CS2PerformanceSystem.Models
{
    public class BottleneckReport
    {
        public int Score { get; set; } = 75; // 0-100
        public string Summary { get; set; } = "Ready.";
        public List<AnalyzerFinding> Findings { get; set; } = new();

        public override string ToString()
        {
            var lines = new List<string>
            {
                $"System Score: {Score}/100",
                Summary,
                ""
            };

            foreach (var f in Findings)
                lines.Add($"{f.Icon} {f.Title} — {f.Details}");

            return string.Join("\n", lines);
        }
    }

    public class AnalyzerFinding
    {
        public string Severity { get; set; } = "Info"; // Info/Warning/Critical
        public string Title { get; set; } = "";
        public string Details { get; set; } = "";

        public string Icon => Severity switch
        {
            "Critical" => "⛔",
            "Warning" => "⚠",
            _ => "✅"
        };
    }
}