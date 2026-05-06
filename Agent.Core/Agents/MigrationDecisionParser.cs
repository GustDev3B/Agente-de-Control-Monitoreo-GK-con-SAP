using System.Text.RegularExpressions;
using Agent.Core.Models;

namespace Agent.Core.Agents;

public static class MigrationDecisionParser
{
    public static MigrationDecision Parsear(string respuesta)
    {
        if (string.IsNullOrWhiteSpace(respuesta))
            return new MigrationDecision(MigrationDecisionType.Reintentar, "Respuesta vacía del LLM.");

        var texto = respuesta.ToUpperInvariant();

        // Buscar ACCION: FINALIZAR  o solo FINALIZAR en el texto
        if (Regex.IsMatch(texto, @"ACCION\s*:\s*FINALIZAR") ||
            Regex.IsMatch(texto, @"\bFINALIZAR\b"))
        {
            return new MigrationDecision(MigrationDecisionType.Finalizar, ExtraerMensaje(respuesta));
        }

        // Buscar ACCION: REINTENTAR o solo REINTENTAR
        if (Regex.IsMatch(texto, @"ACCION\s*:\s*REINTENTAR") ||
            Regex.IsMatch(texto, @"\bREINTENTAR\b"))
        {
            return new MigrationDecision(MigrationDecisionType.Reintentar, ExtraerMensaje(respuesta));
        }

        // Default: reintentar
        return new MigrationDecision(
            MigrationDecisionType.Reintentar,
            respuesta.Length > 300 ? respuesta[..300] : respuesta);
    }

    private static string ExtraerMensaje(string respuesta)
    {
        var match = Regex.Match(respuesta, @"MENSAJE\s*:\s*(.+)",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        if (match.Success)
        {
            var msg = match.Groups[1].Value.Trim();
            return msg.Length > 600 ? msg[..600] : msg;
        }

        return respuesta.Length > 400 ? respuesta[..400] : respuesta;
    }
}
