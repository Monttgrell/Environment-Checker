using Checker.Core;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;

namespace Checker.Cli
{
    internal static class ExtendedChecks
    {
        private static Observation Detected(string evidence) => new Observation(Status.Detected, evidence,
            "Confirmar autorización y realizar una prueba independiente si procede.");
        private static Observation Manual(string evidence) => new Observation(Status.Manual, evidence,
            "Solicitar confirmación al responsable competente; no inferir ausencia de controles.");
        private static string YesNo(bool value) => value ? "sí" : "no";

        internal static IEnumerable<Check> Create()
        {
            foreach (var check in LocalChecks.Create()) yield return check;
            yield return new Check("EC-S08", "Sesión interactiva", "read_session", "desktop_runtime", _ =>
                Detected("Sesión interactiva: " + YesNo(Environment.UserInteractive)));
            yield return new Check("EC-R02", ".NET moderno", "detect_dotnet", "desktop_runtime", _ =>
                DetectRuntime("dotnet.exe", new[] { CombineProgramFiles("dotnet", "dotnet.exe") }));
            yield return new Check("EC-R05", "PowerShell de Windows", "detect_powershell", "desktop_runtime", _ =>
                DetectRuntime("powershell.exe", new[] { Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe") }));
            yield return new Check("EC-R06", "Python", "detect_python", "desktop_runtime", _ =>
                DetectRuntime("python.exe", new string[0]));
            yield return new Check("EC-R07", "Node.js", "detect_node", "desktop_runtime", _ =>
                DetectRuntime("node.exe", new[] { CombineProgramFiles("nodejs", "node.exe") }));
            yield return new Check("EC-R13", "Java", "detect_java", "desktop_runtime", _ =>
                DetectRuntime("java.exe", new string[0]));
            yield return new Check("EC-R14", "CMD", "detect_cmd", "desktop_runtime", _ =>
                DetectRuntime("cmd.exe", new[] { Path.Combine(Environment.SystemDirectory, "cmd.exe") }));
            yield return new Check("EC-R15", "PowerShell moderno", "detect_pwsh", "desktop_runtime", _ =>
                DetectRuntime("pwsh.exe", new[] { CombineProgramFiles("PowerShell", "7", "pwsh.exe") }));
            yield return new Check("EC-R09", "Excel registrado", "read_excel_registration", "import", _ =>
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\excel.exe"))
                    return key != null ? Detected("Registro de aplicación presente; no se inició Excel.") :
                        Manual("No localizado en el registro consultado; podría estar disponible por otro método.");
            });
            yield return new Check("EC-N04", "Configuración general", "read_network_presence", "publication", token =>
            {
                bool dns = false, gateway = false;
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    token.ThrowIfCancellationRequested();
                    if (!Active(nic)) continue;
                    var ip = nic.GetIPProperties();
                    dns |= ip.DnsAddresses.Count > 0;
                    gateway |= ip.GatewayAddresses.Count > 0;
                }
                return Detected("Configuración DNS presente: " + YesNo(dns) + " · puerta de enlace configurada: " + YesNo(gateway) +
                    ". No se guardan direcciones ni se comprueba acceso.");
            });
            yield return new Check("EC-N06", "Indicio de túnel/VPN", "read_tunnel_type", "publication", token =>
            {
                bool hint = false;
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    token.ThrowIfCancellationRequested();
                    if (Active(nic) && (nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Ppp)) hint = true;
                }
                return Manual(hint ? "Interfaz de tipo túnel/PPP activa; no confirma una VPN." :
                    "No se observó túnel/PPP por este método; no descarta VPN.");
            });
            yield return new Check("EC-N07", "Proxy local", "read_proxy_presence", "publication", _ =>
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings"))
                {
                    if (key == null) return Manual("Configuración de usuario no disponible.");
                    bool enabled = key.GetValue("ProxyEnable") is int && (int)key.GetValue("ProxyEnable") != 0;
                    bool automatic = key.GetValue("AutoConfigURL") != null;
                    return Manual("Indicadores de usuario: configuración manual " + YesNo(enabled) +
                        " · automática " + YesNo(automatic) + ". No confirma política efectiva, credenciales ni destino.");
                }
            });
            yield return new Check("EC-R12", "Controles de ejecución", "manual_security_review", "desktop_runtime", _ =>
                Manual("Consultar Seguridad de Windows y el responsable autorizado. Registrar solo protección general y evidencia del incidente propio."));
        }

        private static bool Active(NetworkInterface nic) =>
            nic.OperationalStatus == OperationalStatus.Up && nic.NetworkInterfaceType != NetworkInterfaceType.Loopback;

        // A standalone screen action, never passed to a report, journal, log or check evidence.
        internal static void ShowLocalAddresses()
        {
            if (Console.IsOutputRedirected || Console.IsInputRedirected)
            {
                Console.WriteLine("Vista local no disponible con consola redirigida.");
                return;
            }
            Console.WriteLine("Vista local temporal: no guardar, fotografiar ni compartir sin autorización.");
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (!Active(nic)) continue;
                foreach (var address in nic.GetIPProperties().UnicastAddresses)
                {
                    var value = address.Address;
                    if (value.AddressFamily == AddressFamily.InterNetwork || value.AddressFamily == AddressFamily.InterNetworkV6)
                        Console.WriteLine(value.AddressFamily + ": " + value);
                }
            }
        }

        private static string CombineProgramFiles(params string[] parts)
        {
            var root = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            return string.IsNullOrEmpty(root) ? null : Path.Combine(new[] { root }.Concat(parts).ToArray());
        }

        private static bool LocalFixedPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path) || path.StartsWith(@"\\")) return false;
            var root = Path.GetPathRoot(Path.GetFullPath(path));
            return root != null && root.Length == 3 && root[1] == ':' &&
                new DriveInfo(root).DriveType == DriveType.Fixed;
        }

        private static bool DirectLocalDirectory(string path)
        {
            if (!LocalFixedPath(path)) return false;
            var chain = new Stack<DirectoryInfo>();
            for (var current = new DirectoryInfo(Path.GetFullPath(path)); current != null; current = current.Parent)
                chain.Push(current);
            while (chain.Count != 0)
            {
                var attributes = File.GetAttributes(chain.Pop().FullName);
                if ((attributes & FileAttributes.ReparsePoint) != 0 || (attributes & FileAttributes.Directory) == 0) return false;
            }
            return true;
        }

        private static Observation DetectRuntime(string name, IEnumerable<string> knownPaths)
        {
            // Detect a candidate in conventional or local PATH locations, never launch it.
            var candidates = new List<string>(knownPaths);
            string search = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string entry in search.Split(Path.PathSeparator).Take(128))
            {
                string dir = entry.Trim().Trim('"');
                if (LocalFixedPath(dir)) candidates.Add(Path.Combine(dir, name));
            }
            foreach (string path in candidates.Where(x => x != null).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!LocalFixedPath(path)) continue;
                // File attributes distinguish missing files from explicit access-denied errors.
                try
                {
                    if (!DirectLocalDirectory(Path.GetDirectoryName(path))) continue;
                    var attr = File.GetAttributes(path);
                    if ((attr & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0) continue;
                    var metadata = FileVersionInfo.GetVersionInfo(path);
                    string version = string.Format(CultureInfo.InvariantCulture, "{0}.{1}.{2}.{3}",
                        metadata.FileMajorPart, metadata.FileMinorPart, metadata.FileBuildPart, metadata.FilePrivatePart);
                    return Detected("Candidato encontrado; versión de archivo " + version + ". No demuestra permiso de ejecución.");
                }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
            }
            return Manual("No encontrado en ubicaciones consultadas; no se afirma que no esté instalado.");
        }

        // Executes only one explicitly selected executable using a fixed version command.
        // No interpreter payload, no shell search, no retries, no raw output.
        internal static Check RuntimeProbe(string path, string name)
        {
            string args;
            switch (name.ToLowerInvariant())
            {
                case "dotnet.exe": args = "--list-runtimes"; break;
                case "python.exe": case "node.exe": args = "--version"; break;
                case "java.exe": args = "-version"; break;
                case "cmd.exe": args = "/d /c ver"; break;
                case "powershell.exe": case "pwsh.exe": args = "-NoLogo -NoProfile -NonInteractive -Command \"$PSVersionTable.PSVersion.ToString()\""; break;
                default: throw new ArgumentException("Runtime no contemplado.");
            }
            return new Check("EC-R16", "Prueba de arranque de runtime seleccionado", "runtime_start", "desktop_runtime", token =>
            {
                if (!LocalFixedPath(path) || !DirectLocalDirectory(Path.GetDirectoryName(path)) || !string.Equals(Path.GetFileName(path), name, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Se requiere ruta local exacta autorizada.");
                if ((File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                    throw new UnauthorizedAccessException();
                var info = new ProcessStartInfo(path, args) {
                    UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Environment.SystemDirectory,
                    RedirectStandardOutput = true, RedirectStandardError = true
                };
                using (var process = new Process { StartInfo = info })
                {
                    token.ThrowIfCancellationRequested();
                    if (!process.Start()) throw new InvalidOperationException();
                    process.OutputDataReceived += (sender, e) => { };
                    process.ErrorDataReceived += (sender, e) => { };
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();
                    var clock = Stopwatch.StartNew();
                    while (!process.WaitForExit(100))
                    {
                        if (token.IsCancellationRequested || clock.ElapsedMilliseconds >= 5000)
                        {
                            // Stop only this child started by the explicit probe, not other processes.
                            if (!process.HasExited) process.Kill();
                            if (token.IsCancellationRequested) token.ThrowIfCancellationRequested();
                            throw new TimeoutException();
                        }
                    }
                    if (process.ExitCode == 0)
                        return new Observation(Status.Passed, "Comando de versión finalizó con código 0.", "No implica autorización para ejecutar otros programas.");
                    var diag = Failure.Classify(new InvalidOperationException(), "check", "runtime_version", "runtime_start");
                    diag.NativeCode = process.ExitCode.ToString(CultureInfo.InvariantCulture);
                    diag.CodeSystem = "process_exit_code";
                    diag.Category = "RUNTIME_EXIT_NONZERO";
                    diag.Message = "El runtime propio terminó con código distinto de cero; causa no determinada.";
                    diag.Summary = diag.Message;
                    diag.EvidenceSource = "probe_exit_code";
                    diag.Confidence = "confirmed_observed_error";
                    return new Observation(Status.Failed, diag.Message, diag.NextAction, diag);
                }
            }, 6500, "explicit_runtime_probe");
        }

        internal static Check StorageProbe(string folder)
        {
            return new Check("EC-F03", "Lectura/escritura sintética", "file_probe", "storage", token =>
            {
                string file = null, operation = "validate_folder";
                bool created = false;
                try
                {
                    if (!LocalFixedPath(folder)) throw new ArgumentException("Ubicación no local.");
                    var dir = new DirectoryInfo(Path.GetFullPath(folder));
                    if (!DirectLocalDirectory(dir.FullName)) throw new UnauthorizedAccessException();
                    token.ThrowIfCancellationRequested();
                    file = Path.Combine(dir.FullName, "checker-fixture-" + Guid.NewGuid().ToString("N") + ".tmp");
                    operation = "file_create";
                    using (var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        created = true;
                        operation = "file_write";
                        stream.WriteByte(0x42);
                        stream.Flush(true);
                    }
                    operation = "file_read";
                    if (File.ReadAllBytes(file).SequenceEqual(new byte[] { 0x42 }) == false)
                        throw new IOException();
                    operation = "file_cleanup";
                    File.Delete(file);
                    created = false;
                    return new Observation(Status.Passed, "Archivo sintético propio creado, escrito, leído y eliminado.", "Validar persistencia con datos ficticios si procede.");
                }
                catch (Exception ex)
                {
                    var diagnostic = Failure.Classify(ex, "check", operation, "file_probe");
                    if (created)
                    {
                        try { File.Delete(file); }
                        catch { diagnostic.MissingEvidence += " No se confirmó la limpieza del archivo propio; revisar la carpeta elegida."; }
                    }
                    return new Observation(Failure.ResultStatus(diagnostic), diagnostic.Message, diagnostic.NextAction, diagnostic);
                }
            }, 3000, "explicit_local_write");
        }
    }
}
