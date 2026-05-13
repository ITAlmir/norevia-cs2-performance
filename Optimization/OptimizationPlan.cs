using System.Collections.Generic;

namespace CS2PerformanceSystem.Optimization
{
    public class OptimizationPlan
    {
        public List<OptimizationResult> Results { get; } = new();
        public void Add(bool success, string title, string details)
            => Results.Add(new OptimizationResult { Success = success, Title = title, Details = details });
    }
}