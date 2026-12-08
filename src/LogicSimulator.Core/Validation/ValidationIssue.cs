namespace LogicSimulator.Core.Validation;

/// <summary>Категория проблемы, найденной валидатором схемы.</summary>
public enum ValidationIssueKind
{
    /// <summary>В схеме есть обратная связь (цикл). Комбинационная схема так рассчитываться не может.</summary>
    Cycle,

    /// <summary>У элемента не подключён один или несколько обязательных входов.</summary>
    UnconnectedInput,

    /// <summary>На один входной порт подключено несколько источников.</summary>
    DuplicateInput,

    /// <summary>Связь ссылается на отсутствующий элемент или на недопустимый порт.</summary>
    InvalidConnection
}

/// <summary>
/// Обнаруженная проблема. Сообщение предназначено для показа пользователю.
/// </summary>
public sealed record ValidationIssue(ValidationIssueKind Kind, string Message)
{
    /// <summary>Мешает ли проблема полному расчёту схемы.</summary>
    public bool BlocksCalculation => Kind == ValidationIssueKind.Cycle;

    public override string ToString() => Message;
}
