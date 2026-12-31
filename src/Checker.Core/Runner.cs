using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace Checker.Core
{
    public sealed class Runner
    {
        // Cooperative cancellation. No background processes/threads and no forced termination.
        // A blocked OS call cannot be forcibly interrupted by a synchronous collector.
        public RunReport Run(IEnumerable<Check> checks, CancellationToken token, Action<string> progress = null,
            Action<CheckResult> onResult = null, RunReport report = null)
        {
            if (checks == null) throw new ArgumentNullException(nameof(checks));
            report = report ?? new RunReport();
            if (report.Checks.Count != 0 || report.RunState != "not_started")
                throw new InvalidOperationException("El informe debe iniciar vacío.");
            report.RunState = "running";
            var overall = Stopwatch.StartNew();
            var lastCompleted = "start";
            bool partial = false, cancelled = false;
            foreach (var check in checks)
            {
                var r = new CheckResult {
                    Id = check.Id, Title = check.Title, Impact = check.Impact,
                    Method = check.Method, Authorization = "pending",
                    NextAction = "Validar con el responsable autorizado."
                };
                if (token.IsCancellationRequested || overall.ElapsedMilliseconds >= 30000)
                {
                    cancelled |= token.IsCancellationRequested;
                    partial = true;
                    r.Status = Status.NotTested;
                    r.Evidence = token.IsCancellationRequested ? "Cancelación solicitada." : "Presupuesto global agotado.";
                    report.Checks.Add(r);
                    onResult?.Invoke(r);
                    continue;
                }
                progress?.Invoke(check.Id + " — inicio");
                var sw = Stopwatch.StartNew();
                try
                {
                    var observation = check.Execute(token);
                    if (observation == null) throw new InvalidOperationException("Resultado ausente.");
                    r.Status = observation.Status;
                    r.Evidence = observation.Evidence;
                    r.NextAction = observation.NextAction;
                    r.Diagnostic = observation.Diagnostic;
                    if (sw.ElapsedMilliseconds > check.BudgetMs && r.Diagnostic == null)
                    {
                        partial = true;
                        r.Diagnostic = Failure.Classify(new TimeoutException(), "check", check.Operation, lastCompleted);
                        r.Diagnostic.Message = "Presupuesto superado; la llamada terminó y se conserva su resultado observado.";
                        r.Diagnostic.NativeCode = null;
                        r.Diagnostic.CodeSystem = null;
                        r.Diagnostic.EvidenceSource = "elapsed_time";
                    }
                    lastCompleted = check.Id;
                }
                catch (Exception ex)
                {
                    r.Diagnostic = Failure.Classify(ex, "check", check.Operation, lastCompleted);
                    r.Status = Failure.ResultStatus(r.Diagnostic);
                    r.Evidence = r.Diagnostic.Message;
                    r.NextAction = r.Diagnostic.NextAction;
                    if (r.Status == Status.Cancelled) cancelled = true;
                }
                finally { sw.Stop(); r.DurationMs = sw.ElapsedMilliseconds; }
                if (r.Status != Status.Detected && r.Status != Status.Passed) partial = true;
                report.Checks.Add(r);
                onResult?.Invoke(r);
                progress?.Invoke(check.Id + " — " + r.Status);
            }
            cancelled |= token.IsCancellationRequested;
            report.RunState = cancelled ? "aborted" : partial ? "partial" : "completed";
            report.ProcessExitCode = cancelled ? 130 : partial ? 2 : 0;
            return report;
        }
    }
}
