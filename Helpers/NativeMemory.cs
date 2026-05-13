using System;
using System.Runtime.InteropServices;

namespace CS2PerformanceSystem.Helpers
{
    public static class NativeMemory
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        public static (ulong totalBytes, ulong availBytes) GetPhysicalMemoryBytes()
        {
            var mem = new MEMORYSTATUSEX();
            if (!GlobalMemoryStatusEx(mem))
                return (0, 0);

            return (mem.ullTotalPhys, mem.ullAvailPhys);
        }
    }
}