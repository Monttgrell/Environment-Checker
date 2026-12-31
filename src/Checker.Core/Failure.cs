using System;
using System.ComponentModel;
using System.IO;

namespace Checker.Core
{
    public static class Failure
    {
        // Never persist ex.Message, stack trace, InnerException or raw OS logs.
        public static Diagnostic Classify(Exception ex, string stage, string operation, string lastStep)
        {
            var win32 = ex as Win32Exception;
            var access = ex is UnauthorizedAccessException || (win32 != null && win32.NativeErrorCode == 5)
                || ex is System.Security.SecurityException;
            string category, message;
            if (ex is OperationCanceledException) { category = "CANCELLED"; message = "Operación cancelada."; }
            else if (ex is TimeoutException) { category = "TIMEOUT"; message = "La operación superó el plazo declarado."; }
            else if (access) { category = "ACCESS_DENIED"; message = "La operación recibió una denegación de acceso; el mecanismo no fue determinado."; }
            else if (ex is BadImageFormatException) { category = "DEPENDENCY_LOAD"; message = "Formato o arquitectura de componente incompatible; requiere contraste."; }
            else if (ex is DllNotFoundException || ex is FileLoadException || ex is EntryPointNotFoundException)
            { category = "DEPENDENCY_LOAD"; message = "Fallo de carga de un componente requerido."; }
            else if (ex is FileNotFoundException || ex is DirectoryNotFoundException)
            { category = "FILE_ACCESS"; message = "Archivo o directorio de la operación no encontrado."; }
            else if (ex is IOException) { category = "STORAGE_IO"; message = "Fallo de entrada/salida en la operación."; }
            else if (ex is PlatformNotSupportedException || ex is NotSupportedException)
            { category = "UNAVAILABLE"; message = "Capacidad no soportada por el método utilizado."; }
            else { category = "UNKNOWN"; message = "La operación devolvió una excepción sin causa raíz confirmada."; }

            return new Diagnostic {
                Stage = stage, Operation = operation, LastCompletedStep = lastStep,
                NativeCode = win32 != null ? win32.NativeErrorCode.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    : "0x" + unchecked((uint)ex.HResult).ToString("X8"),
                CodeSystem = win32 != null ? "Win32" : "HRESULT",
                ExceptionType = ex.GetType().Name,
                Message = message, ObservedAt = DateTimeOffset.UtcNow.ToString("o"),
                EvidenceSource = "checker_exception", Category = category,
                Confidence = category == "UNKNOWN" ? "undetermined" : "confirmed_observed_error",
                Summary = message, MissingEvidence = "Causa raíz o política específica no confirmada.",
                NextAction = "Revisar la evidencia en equipo propio o con el responsable autorizado; no modificar controles."
            };
        }

        public static string ResultStatus(Diagnostic d)
        {
            switch (d.Category) {
                case "ACCESS_DENIED": return Status.Blocked;
                case "CANCELLED": return Status.Cancelled;
                case "TIMEOUT": return Status.Timeout;
                case "UNAVAILABLE": return Status.Unavailable;
                default: return Status.Failed;
            }
        }
    }
}
