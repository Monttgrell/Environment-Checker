using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Checker.Core;

namespace Checker.Cli
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            Console.WriteLine("Environment Checker 0.2.0");
            Console.WriteLine("Solo ejecutar con autorización. No modifica políticas ni conecta con servidores.");
            if (args.Length == 0)
            {
                if (!Console.IsInputRedirected && !Console.IsOutputRedirected) return Menu();
                Help(); return 0;
            }
            if (args.Contains("--help")) { Help(); return 0; }
            bool run = false, consent = false, json = false, extended = false;
            string output = null, journalDirectory = null;
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--run": run = true; break;
                    case "--consent": consent = true; break;
                    case "--json": json = true; break;
                    case "--extended": extended = true; break;
                    case "--output":
                        if (output != null || i + 1 >= args.Length || args[i+1].StartsWith("--")) { Help(); return 3; }
                        output = args[++i]; break;
                    case "--journal":
                        if (journalDirectory != null || i + 1 >= args.Length || args[i+1].StartsWith("--")) { Help(); return 3; }
                        journalDirectory = args[++i]; break;
                    default: Help(); return 3;
                }
            }

            if (!run || !consent)
            {
                Console.Error.WriteLine("No se ejecutó ninguna comprobación: faltan --run y --consent.");
                return 3;
            }

            return RunChecks(extended ? ExtendedChecks.Create() : LocalChecks.Create(), json, output, journalDirectory, extended ? "extended_local_read" : "local_read");
        }

        private static int RunChecks(IEnumerable<Check> checks, bool json, string output, string journalDirectory, string mode = "local_read")
        {
            using (var cts = new CancellationTokenSource())
            {
                ConsoleCancelEventHandler handler = (_, e) => { e.Cancel = true; cts.Cancel(); };
                Console.CancelKeyPress += handler;
                try
                {
                    var report = new RunReport { Mode = mode };
                    Journal journal = null;
                    Diagnostic journalFailure = null;
                    if (journalDirectory != null)
                    {
                        try { journal = new Journal(journalDirectory, report); }
                        catch (Exception ex) { journalFailure = Failure.Classify(ex, "initialization", "journal_create", "start"); }
                    }
                    try
                    {
                        new Runner().Run(checks, cts.Token, Console.WriteLine, result =>
                        {
                            if (journal == null || journalFailure != null) return;
                            try { journal.Record(report, result); }
                            catch (Exception ex) { journalFailure = Failure.Classify(ex, "check", "journal_append", result.Id); }
                        }, report);
                        if (journal != null && journalFailure == null)
                        {
                            try { journal.MarkerLine(report, "run_finished"); }
                            catch (Exception ex) { journalFailure = Failure.Classify(ex, "export", "journal_finish", "checks_completed"); }
                        }
                    }
                    finally
                    {
                        if (journal != null)
                        {
                            try { journal.Dispose(); }
                            catch (Exception ex) { if (journalFailure == null) journalFailure = Failure.Classify(ex, "export", "journal_close", "checks_completed"); }
                        }
                    }
                    if (journalFailure != null)
                    {
                        report.Checks.Add(new CheckResult {
                            Id = "EC-V04", Title = "Bitácora parcial", Method = "explicit_local_write",
                            Status = Failure.ResultStatus(journalFailure), Evidence = journalFailure.Message,
                            Impact = "report", Diagnostic = journalFailure, NextAction = journalFailure.NextAction
                        });
                        if (report.ProcessExitCode != 130) { report.ProcessExitCode = 4; report.RunState = "partial"; }
                        Console.Error.WriteLine("Bitácora incompleta; se conservarán los resultados visibles. Código: " + journalFailure.NativeCode);
                    }
                    Console.WriteLine("Estado: " + report.RunState + ". Resultados: " + report.Checks.Count);
                    foreach (var r in report.Checks)
                    {
                        Console.WriteLine(r.Id + " | " + r.Status + " | " + r.Evidence);
                        if (r.Diagnostic != null)
                        {
                            var d = r.Diagnostic;
                            Console.WriteLine("  Etapa: " + d.Stage + " / " + d.Operation + " | Código: " +
                                (d.NativeCode ?? "no disponible") + " | Categoría: " + d.Category + " | " + d.Confidence);
                            Console.WriteLine("  " + d.Summary + " " + d.MissingEvidence);
                        }
                    }
                    if (output != null)
                    {
                        try
                        {
                            ReportWriter.SaveNew(report, output);
                            Console.WriteLine("Informes nuevos guardados en la carpeta seleccionada.");
                        }
                        catch (Exception ex)
                        {
                            var d = Failure.Classify(ex, "export", "report_save", "checks_completed");
                            report.ProcessExitCode = 4;
                            report.RunState = "partial";
                            report.Checks.Add(new CheckResult {
                                Id = "EC-V04", Title = "Exportación de informe", Status = Failure.ResultStatus(d),
                                Method = "explicit_local_write", Evidence = d.Message, Impact = "report",
                                NextAction = d.NextAction, Diagnostic = d
                            });
                            Console.Error.WriteLine("No se completó el guardado. Código: " + d.NativeCode + " | " + d.Message);
                            Console.WriteLine("Informe parcial visible en consola:");
                            Console.WriteLine(ReportWriter.Json(report));
                            return 4;
                        }
                    }
                    if (json) Console.WriteLine(ReportWriter.Json(report));
                    return report.ProcessExitCode;
                }
                catch (Exception ex)
                {
                    var d = Failure.Classify(ex, "initialization", "run", "start");
                    Console.Error.WriteLine("Fallo de inicialización: " + d.NativeCode + " | " + d.Message);
                    Console.Error.WriteLine(d.NextAction);
                    return 3;
                }
                finally { Console.CancelKeyPress -= handler; }
            }
        }
        private static bool Confirm(string prompt)
        {
            Console.WriteLine(prompt);
            Console.Write("Escribe SI para confirmar: ");
            return string.Equals(Console.ReadLine(), "SI", StringComparison.OrdinalIgnoreCase);
        }

        private static string OptionalDestination()
        {
            if (!Confirm("¿Guardar informe saneado en una carpeta existente autorizada?")) return null;
            Console.Write("Carpeta: ");
            var folder = Console.ReadLine();
            return string.IsNullOrWhiteSpace(folder) ? null : folder.Trim().Trim('"');
        }

        private static int Menu()
        {
            while (true)
            {
                Console.WriteLine("\n=== Environment Checker 0.2.0 ===");
                Console.WriteLine("1  Diagnóstico básico (solo lectura)");
                Console.WriteLine("2  Diagnóstico ampliado (solo lectura)");
                Console.WriteLine("3  Visualizar IP local (no se agrega al informe)");
                Console.WriteLine("4  Probar arranque de un runtime autorizado");
                Console.WriteLine("5  Probar almacenamiento con archivo sintético");
                Console.WriteLine("6  Ficha guiada de seguridad empresarial");
                Console.WriteLine("7  Ayuda");
                Console.WriteLine("0  Salir");
                Console.Write("Opción: ");
                string option = Console.ReadLine();
                if (option == null || option == "0") return 0;
                try
                {
                    switch (option)
                    {
                        case "1": case "2":
                            if (Confirm("¿El responsable permite este diagnóstico local?"))
                                RunChecks(option == "1" ? LocalChecks.Create() : ExtendedChecks.Create(), false, OptionalDestination(), null, option == "1" ? "local_read" : "extended_local_read");
                            break;
                        case "3":
                            if (Confirm("¿La visualización local de direcciones IP está expresamente autorizada?"))
                            {
                                ExtendedChecks.ShowLocalAddresses();
                                Console.WriteLine("Presiona Enter para cerrar esta vista; la terminal podría conservar scrollback.");
                                Console.ReadLine();
                                try { Console.Clear(); } catch (IOException) { }
                            }
                            break;
                        case "4":
                            Console.WriteLine("No es un método alternativo para eludir un bloqueo. Prueba un único runtime autorizado de forma independiente.");
                            Console.WriteLine("Nombres admitidos: dotnet.exe, python.exe, node.exe, java.exe, cmd.exe, powershell.exe, pwsh.exe.");
                            Console.Write("Ruta absoluta local del ejecutable aprobada por TI: ");
                            var path = (Console.ReadLine() ?? "").Trim().Trim('"');
                            if (!string.IsNullOrWhiteSpace(path) && Confirm("¿El ejecutable concreto y su comando de versión están expresamente autorizados?"))
                                RunChecks(new[] { ExtendedChecks.RuntimeProbe(path, Path.GetFileName(path)) }, false, OptionalDestination(), null, "explicit_runtime_probe");
                            break;
                        case "5":
                            Console.Write("Carpeta local existente autorizada para una prueba sintética: ");
                            var folder = (Console.ReadLine() ?? "").Trim().Trim('"');
                            if (!string.IsNullOrWhiteSpace(folder) && Confirm("¿Se permite crear, leer y eliminar un archivo de prueba propio?"))
                                RunChecks(new[] { ExtendedChecks.StorageProbe(folder) }, false, OptionalDestination(), null, "explicit_storage_probe");
                            break;
                        case "6":
                            if (Confirm("¿Está autorizada la revisión manual de estado general de seguridad?"))
                            {
                                Console.WriteLine("Consulta Seguridad de Windows > Protección contra virus y amenazas > Administrar proveedores, o al responsable de TI. No busques políticas, reglas, agentes ni registros generales.");
                                Console.WriteLine("Registra únicamente el estado observable de protección y la evidencia de bloqueo de nuestro artefacto.");
                                var answers = new List<Check>();
                                Console.WriteLine("Antivirus/protección general");
                                answers.Add(ManualCheck("EC-M01", "Antivirus/protección general", ReadState()));
                                Console.WriteLine("Firewall/protección general");
                                answers.Add(ManualCheck("EC-M02", "Firewall/protección general", ReadState()));
                                Console.WriteLine("VPN confirmada por responsable");
                                answers.Add(ManualCheck("EC-M03", "VPN confirmada por responsable", ReadState()));
                                Console.WriteLine("Gestión de protección del endpoint confirmada por TI");
                                answers.Add(ManualCheck("EC-M04", "Gestión de protección del endpoint", ReadState()));
                                Console.WriteLine("Control de aplicaciones confirmado para el artefacto propio por TI");
                                answers.Add(ManualCheck("EC-M05", "Control de aplicaciones", ReadState()));
                                Console.WriteLine("Para errores con detalle del incidente, usar fallback/checker.html sin datos identificables.");
                                RunChecks(answers, false, OptionalDestination(), null, "manual");
                            }
                            break;
                        case "7": Help(); break;
                        default: Console.WriteLine("Opción no válida."); break;
                    }
                }
                catch (Exception ex)
                {
                    var d = Failure.Classify(ex, "menu", "selected_operation", "start");
                    Console.WriteLine(d.Message + " Código: " + d.NativeCode);
                }
                Console.WriteLine("Presiona Enter para volver al menú.");
                if (Console.ReadLine() == null) return 0;
            }
        }

        private static string ReadState()
        {
            Console.Write("1 confirmado activo; 2 confirmado no activo; cualquier otra entrada indeterminado: ");
            var choice = Console.ReadLine();
            return choice == "1" ? "Confirmado activo (observación manual)" :
                choice == "2" ? "Confirmado no activo (observación manual)" : "Indeterminado";
        }

        private static Check ManualCheck(string id, string title, string evidence) =>
            new Check(id, title, "manual_review", "authorization", _ =>
                new Observation(Status.Manual, evidence, "Confirmar alcance y autorización con TI."), 3000, "manual_observation");

        private static void Help()
        {
            Console.WriteLine("Uso: Checker.Cli.exe --run --consent [--extended] [--json] [--output CARPETA_EXISTENTE] [--journal CARPETA_EXISTENTE]");
            Console.WriteLine("Lectura local básica; --extended amplía lecturas generales. --output guarda JSON/HTML nuevos; --journal escribe resultados parciales consentidos.");
            Console.WriteLine("Si el programa no inicia, use la ficha manual independiente autorizada.");
        }
    }
}
