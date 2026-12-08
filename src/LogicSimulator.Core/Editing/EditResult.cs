using LogicSimulator.Core.Models;

namespace LogicSimulator.Core.Editing;

/// <summary>Результат операции редактирования с сообщением для пользователя.</summary>
public sealed record EditResult(bool Success, string Message)
{
    public static EditResult Ok(string message) => new(true, message);

    public static EditResult Fail(string message) => new(false, message);
}
