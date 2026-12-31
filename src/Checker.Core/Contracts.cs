using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Threading;

namespace Checker.Core
{
    public static class Status
    {
        public const string Detected = "detected", Passed = "passed", Failed = "failed",
            Blocked = "blocked", Unavailable = "unavailable", NotTested = "not_tested",
            Manual = "manual_review", Cancelled = "cancelled", Timeout = "timeout";
    }

    [DataContract]
    public sealed class Diagnostic
    {
        [DataMember(Name = "stage")] public string Stage { get; set; }
        [DataMember(Name = "operation")] public string Operation { get; set; }
        [DataMember(Name = "native_code")] public string NativeCode { get; set; }
        [DataMember(Name = "code_system")] public string CodeSystem { get; set; }
        [DataMember(Name = "exception_type")] public string ExceptionType { get; set; }
        [DataMember(Name = "message_sanitized")] public string Message { get; set; }
        [DataMember(Name = "observed_at")] public string ObservedAt { get; set; }
        [DataMember(Name = "evidence_source")] public string EvidenceSource { get; set; }
        [DataMember(Name = "last_completed_step")] public string LastCompletedStep { get; set; }
        [DataMember(Name = "cause_category")] public string Category { get; set; }
        [DataMember(Name = "confidence")] public string Confidence { get; set; }
        [DataMember(Name = "cause_summary")] public string Summary { get; set; }
        [DataMember(Name = "missing_evidence")] public string MissingEvidence { get; set; }
        [DataMember(Name = "next_action")] public string NextAction { get; set; }
    }

    [DataContract]
    public sealed class CheckResult
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "title")] public string Title { get; set; }
        [DataMember(Name = "status")] public string Status { get; set; }
        [DataMember(Name = "method")] public string Method { get; set; }
        [DataMember(Name = "evidence")] public string Evidence { get; set; }
        [DataMember(Name = "duration_ms")] public long DurationMs { get; set; }
        [DataMember(Name = "authorization")] public string Authorization { get; set; } = "pending";
        [DataMember(Name = "impact")] public string Impact { get; set; }
        [DataMember(Name = "next_action")] public string NextAction { get; set; }
        [DataMember(Name = "diagnostic", EmitDefaultValue = false)] public Diagnostic Diagnostic { get; set; }
    }

    [DataContract]
    public sealed class RunReport
    {
        [DataMember(Name = "schema_version")] public string SchemaVersion { get; set; } = "1.0";
        [DataMember(Name = "checker_version")] public string CheckerVersion { get; set; } = "0.2.0";
        [DataMember(Name = "run_id")] public string RunId { get; set; } = Guid.NewGuid().ToString("N");
        [DataMember(Name = "mode")] public string Mode { get; set; } = "local_read";
        [DataMember(Name = "timestamp")] public string Timestamp { get; set; } = DateTimeOffset.UtcNow.ToString("o");
        [DataMember(Name = "run_state")] public string RunState { get; set; } = "not_started";
        [DataMember(Name = "process_exit_code")] public int ProcessExitCode { get; set; }
        [DataMember(Name = "synthetic")] public bool Synthetic { get; set; }
        [DataMember(Name = "checks")] public List<CheckResult> Checks { get; set; } = new List<CheckResult>();
    }

    // Collectors must generate only fixed labels and allowlisted primitive evidence;
    // no exception Message, URL, hostname, path, interface name, IP or identifier.
    public sealed class Observation
    {
        public string Status { get; }
        public string Evidence { get; }
        public string NextAction { get; }
        public Diagnostic Diagnostic { get; }
        public Observation(string status, string evidence, string nextAction, Diagnostic diagnostic = null)
        {
            Status = status ?? throw new ArgumentNullException(nameof(status));
            Evidence = evidence ?? "";
            NextAction = nextAction ?? "";
            Diagnostic = diagnostic;
        }
    }

    public sealed class Check
    {
        public string Id { get; }
        public string Title { get; }
        public string Operation { get; }
        public string Impact { get; }
        public Func<CancellationToken, Observation> Execute { get; }
        public int BudgetMs { get; }
        public string Method { get; }
        public Check(string id, string title, string operation, string impact,
            Func<CancellationToken, Observation> execute, int budgetMs = 3000, string method = "local_read")
        {
            if (string.IsNullOrWhiteSpace(id) || budgetMs <= 0)
                throw new ArgumentException("Identificador o presupuesto inválido");
            Id = id; Title = title; Operation = operation; Impact = impact;
            Execute = execute ?? throw new ArgumentNullException(nameof(execute));
            BudgetMs = budgetMs;
            Method = method;
        }
    }
}
