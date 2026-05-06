using Agent.Core.Models;

namespace Agent.Core.Interfaces;

public interface IMigrationValidationService
{
    MigrationAnalisis Analizar(List<MigrationComparacion> comparaciones, decimal tolerancia);
}
