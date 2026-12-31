using Checker.Core;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;

namespace Checker.Cli
{
    internal static class LocalChecks
    {
        // These collectors only return explicitly selected primitives and fixed labels.
        // No interface names, addresses, routing tables, identity or full registry inventory.
        internal static IEnumerable<Check> Create()
        {
            yield return new Check("EC-S01", "Windows y versión", "read_os", "desktop_runtime", _ =>
            {
                RequireWindows();
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key == null) return Unavailable("No se encontró la información general de Windows.");
                    string build = DigitsOnly(key.GetValue("CurrentBuildNumber") as string);
                    string version = SafeVersion(key.GetValue("DisplayVersion") as string);
                    string edition = SafeEdition(key.GetValue("EditionID") as string);
                    return Detected("Windows · edición " + edition + " · versión " + version + " · build " + build,
                        "Contrastar versión y soporte del runtime en equipo autorizado.");
                }
            });
            yield return new Check("EC-S02", "Arquitectura del SO y proceso", "read_architecture", "desktop_runtime", _ =>
            {
                RequireWindows();
                SYSTEM_INFO native;
                GetNativeSystemInfo(out native);
                string arch = native.ProcessorArchitecture == 9 ? "x64" : native.ProcessorArchitecture == 0 ? "x86" :
                    native.ProcessorArchitecture == 12 ? "ARM64" : "otra/desconocida";
                return Detected("SO " + arch + " · proceso " + (Environment.Is64BitProcess ? "64 bits" : "32 bits"),
                    "Verificar arquitectura del proveedor SQLite y del paquete.");
            });
            yield return new Check("EC-S03", "CPU lógica", "read_cpu", "performance", _ =>
                Detected(Environment.ProcessorCount.ToString(CultureInfo.InvariantCulture) + " procesadores lógicos",
                    "Medir rendimiento con una muestra sintética pequeña."));
            yield return new Check("EC-S04", "Memoria aproximada", "read_memory", "performance", _ =>
            {
                RequireWindows();
                var mem = new MEMORYSTATUSEX { Length = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)) };
                if (!GlobalMemoryStatusEx(ref mem)) throw new Win32Exception(Marshal.GetLastWin32Error());
                return Detected("RAM total " + Gib(mem.TotalPhys) + " GiB · disponible " + Gib(mem.AvailPhys) + " GiB",
                    "Contrastar presupuesto de memoria con pruebas reales.");
            });
            yield return new Check("EC-S07", "Zona horaria", "read_clock", "history", _ =>
            {
                var offset = DateTimeOffset.Now.Offset;
                return Detected("Desfase UTC " + (offset.TotalMinutes >= 0 ? "+" : "-") +
                    offset.Duration().ToString(@"hh\:mm", CultureInfo.InvariantCulture),
                    "Confirmar zona horaria operativa y fechas de origen del reporte.");
            });
            yield return new Check("EC-R01", ".NET Framework", "read_framework_release", "desktop_runtime", _ =>
            {
                RequireWindows();
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full"))
                {
                    if (key == null || !(key.GetValue("Release") is int))
                        return Unavailable("No se detectó Release de .NET Framework por este método.");
                    int release = (int)key.GetValue("Release");
                    return Detected("Release de .NET Framework: " + release.ToString(CultureInfo.InvariantCulture),
                        "Contrastar Release con requisitos del paquete y ejecutar WPF autorizado.");
                }
            });
            yield return new Check("EC-N01", "Conectividad local", "read_network_status", "publication", _ =>
                Detected(NetworkInterface.GetIsNetworkAvailable() ? "Red disponible según el SO (no prueba Internet)."
                    : "No se detectó red operativa según el SO.",
                    "No implica acceso a un servicio ni autorización."));
            yield return new Check("EC-N02", "Tipos de interfaces locales", "read_interface_types", "publication", token =>
            {
                int wifi = 0, ethernet = 0, other = 0;
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    token.ThrowIfCancellationRequested();
                    if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) wifi++;
                    else if (nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet) ethernet++;
                    else other++;
                }
                return Detected("Activas: Ethernet " + ethernet + " · Wi-Fi " + wifi + " · otras " + other,
                    "Confirmar contexto de red con el responsable; no evaluar otros dispositivos.");
            });
            yield return new Check("EC-N03", "Asignación IPv4/IPv6 local", "read_address_families", "publication", token =>
            {
                bool v4 = false, v6 = false;
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    token.ThrowIfCancellationRequested();
                    if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var address in nic.GetIPProperties().UnicastAddresses)
                    {
                        // Only inspect address family; never emit or store addresses.
                        if (address.Address.AddressFamily == AddressFamily.InterNetwork) v4 = true;
                        if (address.Address.AddressFamily == AddressFamily.InterNetworkV6) v6 = true;
                    }
                }
                return Detected("IPv4 asignada: " + YesNo(v4) + " · IPv6 asignada: " + YesNo(v6),
                    "No demuestra acceso fuera del equipo; validar canal aprobado manualmente.");
            });
        }
        private static Observation Detected(string e, string n) => new Observation(Status.Detected, e, n);
        private static Observation Unavailable(string e) => new Observation(Status.Unavailable, e, "Validar por método documentado y autorizado.");
        private static string YesNo(bool value) => value ? "sí" : "no";
        private static string Gib(ulong value) => (value / 1073741824d).ToString("0.0", CultureInfo.InvariantCulture);
        private static void RequireWindows()
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) throw new PlatformNotSupportedException();
        }
        private static string DigitsOnly(string s)
        {
            int n;
            return int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n > 0 ? n.ToString(CultureInfo.InvariantCulture) : "desconocido";
        }
        private static string SafeVersion(string s)
        {
            if (s != null && System.Text.RegularExpressions.Regex.IsMatch(s, @"\A[0-9]{2}H[12]\z")) return s;
            return "desconocida";
        }
        private static string SafeEdition(string s)
        {
            switch (s) {
                case "Enterprise": case "EnterpriseS": case "Professional": case "ProfessionalWorkstation":
                case "Education": case "Core": case "ServerStandard": case "ServerDatacenter": return s;
                default: return "otra/desconocida";
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_INFO
        {
            public ushort ProcessorArchitecture, Reserved;
            public uint PageSize;
            public IntPtr MinimumApplicationAddress, MaximumApplicationAddress;
            public UIntPtr ActiveProcessorMask;
            public uint NumberOfProcessors, ProcessorType, AllocationGranularity;
            public ushort ProcessorLevel, ProcessorRevision;
        }
        [DllImport("kernel32.dll")] private static extern void GetNativeSystemInfo(out SYSTEM_INFO info);

        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORYSTATUSEX
        {
            public uint Length, MemoryLoad;
            public ulong TotalPhys, AvailPhys, TotalPageFile, AvailPageFile, TotalVirtual, AvailVirtual, AvailExtendedVirtual;
        }
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX mem);
    }
}
