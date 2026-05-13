using System;

namespace CS2PerformanceSystem.Models
{
    public class AnalyzerSession
    {
        public DateTime WhenLocal { get; set; } = DateTime.Now;
        public bool IsLive { get; set; }
        public int Score { get; set; }
        public string Summary { get; set; } = "";
        public int Ping { get; set; }
        public int FpsAvg { get; set; }
    }
}