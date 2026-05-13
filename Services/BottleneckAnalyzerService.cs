using System;
using System.Collections.Generic;
using System.Linq;
using CS2PerformanceSystem.Models;

namespace CS2PerformanceSystem.Services
{
    public class BottleneckAnalyzerService
    {

        // Snapshot (quick scan) – base (no settings bonus)
        public BottleneckReport AnalyzeSnapshot(SystemStats stats, bool isCs2Running)
        {
            if (stats == null) return NoStats();
            return BuildQuickScan(stats, isCs2Running);
        }

        // Snapshot (quick scan) – with setup bonus
        public BottleneckReport AnalyzeSnapshot(SystemStats stats, bool isCs2Running, AppSettings settings)
        {
            var rep = AnalyzeSnapshot(stats, isCs2Running);

            int bonus = 0;
            if (settings?.ApplyHighPerformancePowerPlan == true) bonus += 5;
            if (settings?.ApplyTcpTweaks == true) bonus += 3;
            if (settings?.AutoApplyOnCS2Start == true) bonus += 2;

            if (bonus > 0)
            {
                rep.Score = Math.Min(100, rep.Score + bonus);
                rep.Findings.Insert(0, new AnalyzerFinding
                {
                    Severity = "Info",
                    Title = "Setup bonus applied",
                    Details = $"+{bonus} from enabled optimizations (Power Plan/TCP/Auto-Apply)."
                });
            }

            return rep;
        }

        public BottleneckReport AnalyzeSamples(System.Collections.Generic.List<SystemStats> samples, bool isCs2Running, AppSettings settings)
        {
            var rep = AnalyzeSamples((IReadOnlyList<SystemStats>)samples, isCs2Running);

            int bonus = 0;
            if (settings?.ApplyHighPerformancePowerPlan == true) bonus += 5;
            if (settings?.ApplyTcpTweaks == true) bonus += 3;
            if (settings?.AutoApplyOnCS2Start == true) bonus += 2;

            if (bonus > 0)
            {
                rep.Score = Math.Min(100, rep.Score + bonus);
                rep.Findings.Insert(0, new AnalyzerFinding
                {
                    Severity = "Info",
                    Title = "Setup bonus applied",
                    Details = $"+{bonus} from enabled optimizations (Power Plan/TCP/Auto-Apply)."
                });
            }

            return rep;
        }

        // Live scan – daš mu listu uzoraka (npr. zadnjih 10–15 sekundi)
        public BottleneckReport AnalyzeSamples(IReadOnlyList<SystemStats> samples, bool isCs2Running)
        {
            if (samples == null || samples.Count == 0)
                return NoStats();

            // filtriraj null i uzmi validne
            var s = samples.Where(x => x != null).ToList();
            if (s.Count == 0) return NoStats();

            var fpsSamples = s.Where(x => x.CurrentFps > 0).Select(x => (double)x.CurrentFps).ToList();
            var fpsKnown = fpsSamples.Count > 0;

            // Ako nema CS2 ili nema FPS -> Quick Scan (na osnovu zadnjeg uzorka)
            if (!isCs2Running || !fpsKnown)
                return BuildQuickScan(s[^1], isCs2Running);

            var cpuAvg = s.Average(x => x.CpuUsage);
            var gpuAvg = s.Average(x => x.GpuUsage);
            var ramAvg = s.Average(x => x.RamUsage);
            var ramPeak = s.Max(x => x.RamUsage);

            var pingAvg = (int)Math.Round(s.Average(x => x.Ping));
            var pingPeak = s.Max(x => x.Ping);

            var fpsAvg = (int)Math.Round(fpsSamples.Average());
            var fpsLow = (int)Math.Round(Percentile(fpsSamples, 0.10)); // “low 10%” kao low FPS

            return BuildLiveScanFromAggregate(
                cpuAvg: cpuAvg,
                gpuAvg: gpuAvg,
                ramAvg: ramAvg,
                ramPeak: ramPeak,
                pingAvg: pingAvg,
                pingPeak: pingPeak,
                fpsAvg: fpsAvg,
                fpsLow: fpsLow,
                sampleCount: s.Count
            );
        }

        // ===== Core builders =====

        private BottleneckReport BuildQuickScan(SystemStats stats, bool isCs2Running)
        {
            var r = new BottleneckReport();

            int score = 88;

            bool ramPressure = stats.RamUsage >= 85;
            bool pingBad = stats.Ping >= 80;
            bool pingSpike = stats.Ping >= 120;

            // Quick scan disclaimers
            r.Findings.Add(new AnalyzerFinding
            {
                Severity = "Info",
                Title = "Quick Scan mode",
                Details = isCs2Running
                    ? "CS2 is running, but FPS data is not available yet. Live scan will be more accurate."
                    : "Start CS2 and play 2–3 minutes, then run Live Scan for accurate bottleneck detection."
            });

            if (ramPressure)
            {
                score -= 10;
                r.Findings.Add(new AnalyzerFinding
                {
                    Severity = "Warning",
                    Title = "Memory pressure",
                    Details = $"RAM usage is {stats.RamUsage:0}% — close background apps or consider more RAM."
                });
            }
            else
            {
                r.Findings.Add(new AnalyzerFinding
                {
                    Severity = "Info",
                    Title = "Memory headroom",
                    Details = $"RAM usage {stats.RamUsage:0}% looks OK."
                });
            }

            if (pingSpike)
            {
                score -= 12;
                r.Findings.Add(new AnalyzerFinding
                {
                    Severity = "Critical",
                    Title = "High latency detected",
                    Details = $"Ping peak is {stats.Ping} ms — expect hit-reg / peek disadvantage."
                });
            }
            else if (pingBad)
            {
                score -= 6;
                r.Findings.Add(new AnalyzerFinding
                {
                    Severity = "Warning",
                    Title = "Latency may impact duels",
                    Details = $"Ping is {stats.Ping} ms."
                });
            }
            else
            {
                r.Findings.Add(new AnalyzerFinding
                {
                    Severity = "Info",
                    Title = "Latency looks good",
                    Details = $"Ping {stats.Ping} ms."
                });
            }

            // Clamp
            score = Clamp(score, 5, 100);

            r.Score = score;
            r.Summary = score >= 85 ? "✅ System looks healthy (Quick Scan)."
                      : score >= 70 ? "🟡 Some optimization potential (Quick Scan)."
                      : "⚠ Issues likely affecting experience (Quick Scan).";

            return r;
        }

        private BottleneckReport BuildLiveScanFromAggregate(
            double cpuAvg, double gpuAvg, double ramAvg, double ramPeak,
            int pingAvg, int pingPeak,
            int fpsAvg, int fpsLow,
            int sampleCount)
        {
            var r = new BottleneckReport();

            // Heuristics (live)
            bool cpuBottleneck = cpuAvg >= 88 && gpuAvg <= 70; // CPU high, GPU not busy
            bool gpuBottleneck = gpuAvg >= 95 && cpuAvg <= 75; // GPU maxed
            bool ramPressure = ramPeak >= 88;
            bool pingSpike = pingPeak >= 120;
            bool pingBad = pingAvg >= 80;

            // FPS health
            bool fpsUnstable = fpsAvg > 0 && fpsLow > 0 && (fpsLow < fpsAvg * 0.70);
            bool fpsLowOverall = fpsAvg > 0 && fpsAvg < 140; // prag možeš kasnije fino podesiti

            int score = 92;

            r.Findings.Add(new AnalyzerFinding
            {
                Severity = "Info",
                Title = "Live Scan mode",
                Details = $"Samples: {sampleCount} sec | FPS avg {fpsAvg} | FPS low {fpsLow} | CPU avg {cpuAvg:0}% | GPU avg {gpuAvg:0}%."
            });

            if (cpuBottleneck)
            {
                score -= 18;
                r.Findings.Add(new AnalyzerFinding
                {
                    Severity = "Warning",
                    Title = "CPU bottleneck pattern",
                    Details = $"CPU avg {cpuAvg:0}% while GPU avg {gpuAvg:0}%. Consider lowering CPU-heavy settings or enabling performance tweaks."
                });
            }

            if (gpuBottleneck)
            {
                score -= 12;
                r.Findings.Add(new AnalyzerFinding
                {
                    Severity = "Warning",
                    Title = "GPU-limited scenario",
                    Details = $"GPU avg {gpuAvg:0}% while CPU avg {cpuAvg:0}%. Consider reducing resolution/shadows or GPU-heavy settings."
                });
            }

            if (ramPressure)
            {
                score -= 10;
                r.Findings.Add(new AnalyzerFinding
                {
                    Severity = "Warning",
                    Title = "RAM pressure / background load",
                    Details = $"RAM peak {ramPeak:0}%. Close browsers/overlays or consider more RAM."
                });
            }

            if (fpsUnstable)
            {
                score -= 10;
                r.Findings.Add(new AnalyzerFinding
                {
                    Severity = "Warning",
                    Title = "Frame-time instability",
                    Details = $"Low FPS ({fpsLow}) is far below average ({fpsAvg}). Background apps, drivers, or power plan may be impacting stability."
                });
            }

            if (fpsLowOverall)
            {
                score -= 8;
                r.Findings.Add(new AnalyzerFinding
                {
                    Severity = "Info",
                    Title = "FPS could be higher",
                    Details = $"Average FPS is {fpsAvg}. Optimize settings and ensure power plan/tweaks are enabled."
                });
            }

            if (pingSpike)
            {
                score -= 12;
                r.Findings.Add(new AnalyzerFinding
                {
                    Severity = "Critical",
                    Title = "Ping spikes detected",
                    Details = $"Ping peak {pingPeak} ms (avg {pingAvg} ms). Expect inconsistent hit-reg."
                });
            }
            else if (pingBad)
            {
                score -= 6;
                r.Findings.Add(new AnalyzerFinding
                {
                    Severity = "Warning",
                    Title = "Latency may impact duels",
                    Details = $"Ping avg {pingAvg} ms."
                });
            }

            // Positive confirmations
            if (!cpuBottleneck && !gpuBottleneck)
            {
                r.Findings.Add(new AnalyzerFinding
                {
                    Severity = "Success",
                    Title = "CPU/GPU balance looks OK",
                    Details = "No obvious bottleneck signature detected in this sample window."
                });
            }

            // Clamp
            score = Clamp(score, 5, 100);

            r.Score = score;
            r.Summary =
                score >= 88 ? "✅ Strong competitive stability (Live Scan)."
              : score >= 72 ? "🟡 Optimization potential detected (Live Scan)."
              : "⚠ Performance issues likely affecting FPS/latency (Live Scan).";

            return r;
        }

        private static BottleneckReport NoStats()
        {
            var r = new BottleneckReport
            {
                Score = 0,
                Summary = "No stats available."
            };
            r.Findings.Add(new AnalyzerFinding
            {
                Severity = "Critical",
                Title = "Stats not available",
                Details = "Live stats are not initialized."
            });
            return r;
        }

        private static int Clamp(int v, int min, int max) => v < min ? min : (v > max ? max : v);

        // Simple percentile helper (no dependencies)
        private static double Percentile(List<double> values, double p)
        {
            if (values == null || values.Count == 0) return 0;
            values.Sort();
            var idx = (values.Count - 1) * p;
            var lo = (int)Math.Floor(idx);
            var hi = (int)Math.Ceiling(idx);
            if (lo == hi) return values[lo];
            var w = idx - lo;
            return values[lo] * (1 - w) + values[hi] * w;
        }
    }
}