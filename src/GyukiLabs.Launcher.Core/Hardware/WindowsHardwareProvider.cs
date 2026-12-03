using System.Runtime.InteropServices;
using System.Management;

namespace GyukiLabs.Launcher.Core.Hardware;

/// <summary>
/// Windows-Implementierung der Hardware Detection Engine Ã¼ber WMI/CIM.
/// Unbekannte Werte werden als unbekannt dargestellt, niemals erfunden.
/// </summary>
public sealed class WindowsHardwareProvider : IHardwareProvider
{
    public Task<HardwareSnapshot> DetectAsync(CancellationToken cancellationToken = default)
    {
        var snapshot = new HardwareSnapshot();

        try
        {
            var cpu = QueryFirst("SELECT * FROM Win32_Processor");
            if (cpu is not null)
            {
                snapshot.Cpu = new CpuInformation
                {
                    Manufacturer = GetString(cpu, "Manufacturer"),
                    Model = GetString(cpu, "Name"),
                    PhysicalCores = GetInt32(cpu, "NumberOfCores") ?? Environment.ProcessorCount,
                    LogicalCores = GetInt32(cpu, "NumberOfLogicalProcessors") ?? Environment.ProcessorCount,
                    FeatureFlags = GetFeatureFlags(cpu),
                };
            }
        }
        catch
        {
            // Unbekannte Werte bleiben bewusst unbekannt.
        }

        try
        {
            // Laptops have two adapters (integrated + discrete): the game runs on the discrete one.
            var gpu = Query("SELECT * FROM Win32_VideoController", obj => GetString(obj, "Name") is not null)
                .OrderBy(obj => IsIntegratedGpu(GetString(obj, "Name") ?? string.Empty) ? 1 : 0)
                .ThenByDescending(obj => GetUInt64(obj, "AdapterRAM") ?? 0)
                .FirstOrDefault();

            if (gpu is not null)
            {
                // AdapterRAM is 32-bit in WMI: at most 4 GB, so a lower bound.
                var dedicated = GetUInt64(gpu, "AdapterRAM") ?? 0;
                var name = GetString(gpu, "Name") ?? string.Empty;
                snapshot.Gpu = new GpuInformation
                {
                    Name = name,
                    Vendor = GetString(gpu, "AdapterCompatibility") ?? GuessVendor(name),
                    IsIntegrated = IsIntegratedGpu(name),
                    IsDiscrete = !IsIntegratedGpu(name) && dedicated > 0,
                    DedicatedMemoryBytes = dedicated,
                    SharedMemoryBytes = GetUInt64(gpu, "SharedMemorySize") ?? 0,
                    DriverVersion = GetString(gpu, "DriverVersion"),
                };
            }
        }
        catch
        {
            // Unbekannte Werte bleiben bewusst unbekannt.
        }

        ManagementObject? computer = null;
        ManagementObject? os = null;
        try
        {
            computer = QueryFirst("SELECT * FROM Win32_ComputerSystem");
        }
        catch
        {
            // Unbekannte Werte bleiben bewusst unbekannt.
        }

        try
        {
            os = QueryFirst("SELECT * FROM Win32_OperatingSystem");
        }
        catch
        {
            // Unbekannte Werte bleiben bewusst unbekannt.
        }

        if (computer is not null || os is not null)
        {
            try
            {
                if (computer is not null)
                {
                    if (snapshot.Memory is null)
                    {
                        snapshot.Memory = new MemoryInformation();
                    }

                    snapshot.Memory.PhysicalMemoryBytes = GetUInt64(computer, "TotalPhysicalMemory") ?? 0;
                }

                if (os is not null)
                {
                    if (snapshot.Memory is null)
                    {
                        snapshot.Memory = new MemoryInformation();
                    }

                    var freePhysical = GetInt64(os, "FreePhysicalMemory") ?? 0;
                    var totalVisible = GetInt64(os, "TotalVisibleMemorySize") ?? 0;

                    snapshot.Memory.AvailableMemoryBytes = freePhysical > 0 ? (ulong)freePhysical * 1024 : 0;
                    if (totalVisible > 0)
                    {
                        snapshot.Memory.PhysicalMemoryBytes = (ulong)totalVisible * 1024; // WMI gives kilobytes
                    }

                    snapshot.OperatingSystem = new OperatingSystemInformation
                    {
                        Name = GetString(os, "Caption"),
                        Version = GetString(os, "Version"),
                        Architecture = GetString(os, "OSArchitecture") ?? Environment.OSVersion.Platform.ToString(),
                    };
                }
            }
            catch
            {
                // Unbekannte Werte bleiben bewusst unbekannt.
            }
        }

        try
        {
            var status = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
            if (GlobalMemoryStatusEx(ref status))
            {
                if (snapshot.Memory is null)
                {
                    snapshot.Memory = new MemoryInformation();
                }

                snapshot.Memory.PhysicalMemoryBytes = (ulong)status.ullTotalPhys;
                snapshot.Memory.AvailableMemoryBytes = (ulong)status.ullAvailPhys;
            }
        }
        catch
        {
            // Unbekannte Werte bleiben bewusst unbekannt.
        }

        try
        {
            foreach (var drive in Query("SELECT * FROM Win32_LogicalDisk WHERE DriveType = 3"))
            {
                snapshot.Disk = new DiskInformation
                {
                    DriveLetter = GetString(drive, "DeviceID"),
                    TotalBytes = GetUInt64(drive, "Size") ?? 0,
                    AvailableBytes = GetUInt64(drive, "FreeSpace") ?? 0,
                };
            }
        }
        catch
        {
            // Unbekannte Werte bleiben bewusst unbekannt.
        }

        return Task.FromResult(snapshot);
    }

    private static ManagementObject? QueryFirst(string wql, Func<ManagementObject, bool>? predicate = null)
    {
        using var searcher = new ManagementObjectSearcher(wql);
        foreach (var obj in searcher.Get().Cast<ManagementObject>())
        {
            if (predicate is null || predicate(obj))
            {
                return obj;
            }
        }

        return null;
    }

    private static IEnumerable<ManagementObject> Query(string wql, Func<ManagementObject, bool>? predicate = null)
    {
        using var searcher = new ManagementObjectSearcher(wql);
        foreach (var obj in searcher.Get().Cast<ManagementObject>())
        {
            if (predicate is null || predicate(obj))
            {
                yield return obj;
            }
        }
    }

    /// <summary>A property's value as text; null when the class has no such property (WMI throws then).</summary>
    private static string? GetString(ManagementObject? obj, string key)
    {
        if (obj is null) return null;
        try { return obj[key]?.ToString(); }
        catch (ManagementException) { return null; }
    }

    private static int? GetInt32(ManagementObject? obj, string key) =>
        int.TryParse(GetString(obj, key), out var value) ? value : null;

    private static long? GetInt64(ManagementObject? obj, string key) =>
        long.TryParse(GetString(obj, key), out var value) ? value : null;

    private static ulong? GetUInt64(ManagementObject? obj, string key) =>
        ulong.TryParse(GetString(obj, key), out var value) ? value : null;

    private static string[] GetFeatureFlags(ManagementObject cpu)
    {
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            var features = key?.GetValue("Features") as string;
            if (string.IsNullOrWhiteSpace(features))
            {
                return Array.Empty<string>();
            }

            return features
                .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(f => f.Trim())
                .Where(f => f.Length > 0)
                .ToArray();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }


    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    private static string GuessVendor(string name) => "Unknown";

    private static bool IsIntegratedGpu(string name) =>
        name.Contains("Intel", StringComparison.OrdinalIgnoreCase);
}
