using System;
using System.IO;
using System.Text;
using System.Runtime.Serialization;

namespace Checker.Core
{
    // Explicit opt-in only, in an already existing selected directory.
    // Each JSONL record is independent; a crash can leave an incomplete last line.
    public sealed class Journal : IDisposable
    {
        private readonly StreamWriter writer;
        private readonly FileStream stream;
        [DataContract]
        private sealed class Marker
        {
            [DataMember(Name="record_type")] public string RecordType { get; set; }
            [DataMember(Name="run_id")] public string RunId { get; set; }
            [DataMember(Name="checker_version")] public string Version { get; set; }
            [DataMember(Name="run_state")] public string State { get; set; }
            [DataMember(Name="timestamp")] public string Timestamp { get; set; }
            [DataMember(Name="process_exit_code", EmitDefaultValue=false)] public int? Code { get; set; }
        }
        [DataContract] private sealed class ResultLine
        {
            [DataMember(Name="record_type")] public string RecordType { get; set; } = "check_result";
            [DataMember(Name="run_id")] public string RunId { get; set; }
            [DataMember(Name="result")] public CheckResult Result { get; set; }
        }

        public Journal(string directory, RunReport report)
        {
            if (!Directory.Exists(directory)) throw new DirectoryNotFoundException();
            if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
                throw new UnauthorizedAccessException();
            stream = new FileStream(Path.Combine(directory, "diagnostic-" + report.RunId + ".jsonl"),
                FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            try
            {
                writer = new StreamWriter(stream, new UTF8Encoding(false));
                MarkerLine(report, "run_started");
            }
            catch { stream.Dispose(); throw; }
        }
        public void Record(RunReport report, CheckResult result)
        {
            Append(ReportWriter.Serialize(new ResultLine { RunId = report.RunId, Result = result }));
        }
        public void MarkerLine(RunReport report, string type)
        {
            Append(ReportWriter.Serialize(new Marker {
                RecordType = type, RunId = report.RunId, Version = report.CheckerVersion,
                State = report.RunState, Timestamp = DateTimeOffset.UtcNow.ToString("o"),
                Code = type == "run_finished" ? (int?)report.ProcessExitCode : null
            }));
        }
        private void Append(string json)
        {
            writer.WriteLine(json);
            writer.Flush();
            stream.Flush(true);
        }
        public void Dispose() { writer.Dispose(); }
    }
}
