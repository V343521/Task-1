namespace LogicSimulator.Core.Models;

/// <summary>
/// Тип элемента комбинационной схемы.
/// </summary>
public enum GateType
{
    Input,
    Output,
    And,
    Or,
    Not,
    Xor,
    Nand,
    Nor
}

/// <summary>
/// Метаданные типов элементов: количество входов, подписи и т. п.
/// </summary>
public static class GateTypeInfo
{
    /// <summary>Количество входных портов у элемента данного типа.</summary>
    public static int InputCount(this GateType type) => type switch
    {
        GateType.Input => 0,
        GateType.Output => 1,
        GateType.Not => 1,
        _ => 2
    };

    /// <summary>Есть ли у элемента выходной порт.</summary>
    public static bool HasOutput(this GateType type) => type != GateType.Output;

    /// <summary>Короткая подпись для отрисовки на элементе.</summary>
    public static string ShortLabel(this GateType type) => type switch
    {
        GateType.Input => "IN",
        GateType.Output => "OUT",
        GateType.And => "AND",
        GateType.Or => "OR",
        GateType.Not => "NOT",
        GateType.Xor => "XOR",
        GateType.Nand => "NAND",
        GateType.Nor => "NOR",
        _ => "?"
    };

    /// <summary>Человекочитаемое название типа.</summary>
    public static string DisplayName(this GateType type) => type switch
    {
        GateType.Input => "Вход",
        GateType.Output => "Индикатор",
        GateType.And => "И (AND)",
        GateType.Or => "ИЛИ (OR)",
        GateType.Not => "НЕ (NOT)",
        GateType.Xor => "Исключающее ИЛИ (XOR)",
        GateType.Nand => "И-НЕ (NAND)",
        GateType.Nor => "ИЛИ-НЕ (NOR)",
        _ => "Неизвестный элемент"
    };

    /// <summary>Является ли элемент логическим вентилем (не входом/индикатором).</summary>
    public static bool IsGate(this GateType type) =>
        type is GateType.And or GateType.Or or GateType.Not or GateType.Xor or GateType.Nand or GateType.Nor;
}
