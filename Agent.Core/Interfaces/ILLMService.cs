namespace Agent.Core.Interfaces;

public interface ILLMService
{
    Task<string> AnalizarAsync(string prompt);
}
