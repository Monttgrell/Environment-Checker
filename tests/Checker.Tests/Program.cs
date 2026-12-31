using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using Checker.Core;
using Checker.Cli;

namespace Checker.Tests
{
    internal static class Program
    {
        private static int count;
        private static void Assert(bool condition, string message)
        {
            count++;
            if (!condition) throw new Exception("Fallo: " + message);
        }
        private static Check Good(string id = "EC-TEST01") => new Check(id, "Muestra sintética", "sample", "test",
            _ => new Observation(Status.Passed, "valor ficticio", "ninguna"));
        private static int Main()
        {
            try
            {
                var runner = new Runner();
                var report = runner.Run(new[] { Good(), new Check("EC-TEST02", "Acceso", "write_fixture", "storage",
                    _ => { throw new UnauthorizedAccessException("C:\\datos_privados\\usuario-secreto"); }), Good("EC-TEST03") }, CancellationToken.None);
                Assert(report.Checks.Count == 3, "continúa después de fallo");
                Assert(report.Checks[1].Status == Status.Blocked, "denegación");
                Assert(report.Checks[1].Diagnostic.NativeCode != null, "código");
                Assert(report.Checks[1].Diagnostic.LastCompletedStep == "EC-TEST01", "último paso");
                Assert(report.Checks[2].Status == Status.Passed, "siguiente comprobación");
                Assert(report.RunState == "partial" && report.ProcessExitCode == 2, "resultado parcial");
                string json = ReportWriter.Json(report);
                Assert(!json.Contains("usuario-secreto") && !json.Contains("datos_privados"), "mensaje crudo excluido");
                Assert(json.Contains("cause_category") && json.Contains("native_code"), "contrato diagnóstico");
                Assert(ReportWriter.Html(report).Contains("Diagnóstico de fallos"), "sección de informe");
                var w = Failure.Classify(new Win32Exception(5), "check", "fixture", "start");
                Assert(w.CodeSystem == "Win32" && w.NativeCode == "5", "código nativo preservado");
                var unknown = Failure.Classify(new InvalidOperationException("no mostrar"), "check", "fixture", "start");
                Assert(unknown.Category == "UNKNOWN" && unknown.Confidence == "undetermined", "causa desconocida");
                Assert(!unknown.Message.Contains("no mostrar"), "privacidad");
                using (var cts = new CancellationTokenSource())
                {
                    cts.Cancel();
                    var cancelled = runner.Run(new[] { Good() }, cts.Token);
                    Assert(cancelled.Checks[0].Status == Status.NotTested && cancelled.ProcessExitCode == 130, "cancelación");
                }
                var encoded = runner.Run(new[] { new Check("EC-TEST04", "HTML", "fixture", "test",
                    _ => new Observation(Status.Passed, "<script>demo</script>", "ninguna")) }, CancellationToken.None);
                Assert(!ReportWriter.Html(encoded).Contains("<script>demo</script>"), "HTML escapado");
                var explicitDiagnostic = Failure.Classify(new IOException(), "check", "file_read", "file_write");
                var explicitRun = runner.Run(new[] { new Check("EC-TEST05", "Prueba sintética", "fixture", "storage",
                    _ => new Observation(Status.Failed, explicitDiagnostic.Message, explicitDiagnostic.NextAction, explicitDiagnostic),
                    3000, "explicit_local_write") }, CancellationToken.None);
                Assert(explicitRun.Checks[0].Method == "explicit_local_write", "método explícito");
                Assert(explicitRun.Checks[0].Diagnostic.Operation == "file_read", "operación específica conservada");
                Assert(explicitRun.ProcessExitCode == 2, "fallo explícito conserva estado parcial");
                var invalidRuntime = runner.Run(new[] { ExtendedChecks.RuntimeProbe("relative\\python.exe", "python.exe") }, CancellationToken.None);
                Assert(invalidRuntime.Checks[0].Status == Status.Failed, "ruta no absoluta rechazada sin ejecutar");
                Assert(!ReportWriter.Json(invalidRuntime).Contains("relative"), "ruta privada no exportada");
                var deniedRuntime = false;
                try { ExtendedChecks.RuntimeProbe("unknown.exe", "unknown.exe"); }
                catch (ArgumentException) { deniedRuntime = true; }
                Assert(deniedRuntime, "runtime desconocido rechazado");
                string temp = Path.Combine(Path.GetTempPath(), "checker-test-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(temp);
                try
                {
                    var storage = runner.Run(new[] { ExtendedChecks.StorageProbe(temp) }, CancellationToken.None);
                    Assert(storage.Checks[0].Status == Status.Passed, "prueba sintética de almacenamiento");
                    Assert(Directory.GetFiles(temp).Length == 0, "archivo propio limpiado");
                    Assert(!ReportWriter.Json(storage).Contains(temp), "ruta de prueba no exportada");
                    ReportWriter.SaveNew(report, temp);
                    Assert(Directory.GetFiles(temp).Length == 2, "dos reportes");
                    using (var journal = new Journal(temp, report))
                    {
                        journal.Record(report, report.Checks[1]);
                        journal.MarkerLine(report, "run_finished");
                    }
                    var lines = File.ReadAllLines(Path.Combine(temp, "diagnostic-" + report.RunId + ".jsonl"));
                    Assert(lines.Length == 3, "bitácora por registro");
                    Assert(lines[1].Contains("check_result") && lines[1].Contains("cause_category"), "diagnóstico en bitácora");
                    Assert(!lines[1].Contains("usuario-secreto"), "bitácora saneada");
                    try { ReportWriter.SaveNew(report, temp); Assert(false, "no debe sobrescribir"); }
                    catch (IOException) { Assert(true, "no sobrescritura"); }
                }
                finally { foreach (string file in Directory.GetFiles(temp)) File.Delete(file); Directory.Delete(temp); }
                Console.WriteLine("Aserciones superadas: " + count);
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex.GetType().Name + ": " + ex.Message); return 1; }
        }
    }
}
