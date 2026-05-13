using System.Net.NetworkInformation;
using System.Threading.Tasks;

namespace CS2PerformanceSystem.Services
{
    public class PingService
    {
        public async Task<int> GetPingAsync(string host)
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(host, 2000);

            if (reply.Status == IPStatus.Success)
                return (int)reply.RoundtripTime;

            return -1;
        }
    }
}