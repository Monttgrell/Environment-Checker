using System;
using System.Linq;
using System.Threading;
using Checker.Core;

namespace Checker.Cli
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            Console.WriteLine("Environment Checker 0.1.0");
            Console.WriteLine("Solo ejecutar con autorización. No modifica políticas ni conecta con servidores.");
            if (args.Length == 0 || args.Contains("--help"))
            {
                Help(); return 0;
            }
            bool run = false, consent = false, json = false;
            string output = null, journalDirectory = null;
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--run": run = true; break;
                    case "--consent": consent = true; break;
                    case "--json": json = true; break;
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

            using (var cts = new CancellationTokenSource())
            {
                ConsoleCancelEventHandler handler = (_, e) => { e.Cancel = true; cts.Cancel(); };
                Console.CancelKeyPress += handler;
                try
                {
                    var report = new RunReport();
                    Journal journal = null;
                    Diagnostic journalFailure = null;
                    if (journalDirectory != null)
                    {
                        try { journal = new Journal(journalDirectory, report); }
                        catch (Exception ex) { journalFailure = Failure.Classify(ex, "initialization", "journal_create", "start"); }
                    }
                    try
                    {
                        new Runner().Run(LocalChecks.Create(), cts.Token, Console.WriteLine, result =>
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
        private static void Help()
        {
            Console.WriteLine("Uso: Checker.Cli.exe --run --consent [--json] [--output CARPETA_EXISTENTE] [--journal CARPETA_EXISTENTE]");
            Console.WriteLine("Lectura local básica. --output guarda JSON/HTML nuevos; --journal escribe resultados parciales consentidos.");
            Console.WriteLine("Si el programa no inicia, use la ficha manual independiente autorizada.");
        }
    }
}
