namespace Agent.Core.Models;

public enum MigrationDecisionType { Reintentar, Finalizar }

public record MigrationDecision(MigrationDecisionType Tipo, string Mensaje);
