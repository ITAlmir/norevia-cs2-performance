using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace CS2PerformanceSystem.Services
{
    public class Cs2Watcher
    {
        private bool _running;
        public event Action? OnCs2Detected;

        public void Start()
        {
            _running = true;

            Task.Run(async () =>
            {
                while (_running)
                {
                    var processes = Process.GetProcessesByName("cs2");
                    if (processes.Length > 0)
                    {
                        OnCs2Detected?.Invoke();
                        await Task.Delay(15000);
                    }

                    await Task.Delay(2000);
                }
            });
        }

        public void Stop() => _running = false;
    }
}