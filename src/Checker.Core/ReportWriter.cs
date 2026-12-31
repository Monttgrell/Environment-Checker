using System;
using System.IO;
using System.Net;
using System.Runtime.Serialization.Json;
using System.Text;

namespace Checker.Core
{
    public static class ReportWriter
    {
        public static string Json(RunReport report)
        {
            return Serialize(report);
        }

        public static string Serialize<T>(T value)
        {
            var serializer = new DataContractJsonSerializer(typeof(T));
            using (var ms = new MemoryStream())
            {
                serializer.WriteObject(ms, value);
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        private static string E(string s) => WebUtility.HtmlEncode(s ?? "");
        public static string Html(RunReport report)
        {
            var h = new StringBuilder("<!doctype html><html lang='es'><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'><title>Environment Checker</title><style>body{font:16px system-ui,sans-serif;max-width:1200px;margin:32px auto;padding:0 18px;color:#152033;background:#f5f6f8}table{width:100%;border-collapse:collapse;background:white}th,td{padding:12px;border-bottom:1px solid #ddd;text-align:left;vertical-align:top;overflow-wrap:anywhere}th{background:#eaf0fc}code{font-size:12px}</style><h1>Environment Checker</h1>");
            h.Append("<p>Versión ").Append(E(report.CheckerVersion)).Append(" · Estado ").Append(E(report.RunState)).Append(" · ").Append(E(report.Timestamp)).Append("</p><p>Compatibilidad técnica no equivale a autorización. Diagnóstico local, subconjunto inicial del catálogo.</p><table><thead><tr><th>Prueba</th><th>Estado</th><th>Evidencia</th><th>Duración</th><th>Acción</th></tr></thead><tbody>");
            foreach (var r in report.Checks)
                h.Append("<tr><td>").Append(E(r.Id)).Append(" ").Append(E(r.Title))
                 .Append("</td><td>").Append(E(r.Status)).Append("</td><td>").Append(E(r.Evidence))
                 .Append("</td><td>").Append(r.DurationMs).Append(" ms</td><td>").Append(E(r.NextAction)).Append("</td></tr>");
            h.Append("</tbody></table><h2>Diagnóstico de fallos</h2><table><tr><th>Prueba</th><th>Etapa / operación</th><th>Código / tipo</th><th>Causa y certeza</th><th>Evidencia faltante</th></tr>");
            foreach (var r in report.Checks)
            {
                var d = r.Diagnostic; if (d == null) continue;
                h.Append("<tr><td>").Append(E(r.Id)).Append("</td><td>").Append(E(d.Stage)).Append(" / ").Append(E(d.Operation))
                 .Append("</td><td>").Append(E(d.CodeSystem)).Append(" ").Append(E(d.NativeCode)).Append(" ").Append(E(d.ExceptionType))
                 .Append("</td><td>").Append(E(d.Category)).Append(" · ").Append(E(d.Confidence)).Append(" · ").Append(E(d.Message))
                 .Append("</td><td>").Append(E(d.MissingEvidence)).Append("</td></tr>");
            }
            return h.Append("</table><p>No contiene datos corporativos ni conexiones remotas.</p></html>").ToString();
        }

        public static void SaveNew(RunReport report, string directory)
        {
            if (!Directory.Exists(directory)) throw new DirectoryNotFoundException();
            // Explicit user-selected existing folder only; never overwrite or delete.
            if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
                throw new UnauthorizedAccessException();
            string stem = "diagnostic-" + report.RunId;
            WriteNew(Path.Combine(directory, stem + ".json"), Json(report));
            WriteNew(Path.Combine(directory, stem + ".html"), Html(report));
        }

        private static void WriteNew(string path, string text)
        {
            using (var f = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var w = new StreamWriter(f, new UTF8Encoding(false)))
                w.Write(text);
        }
    }
}
