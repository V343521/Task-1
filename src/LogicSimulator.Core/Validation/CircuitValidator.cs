using LogicSimulator.Core.Models;

namespace LogicSimulator.Core.Validation;

/// <summary>
/// Проверка комбинационной схемы: циклы, неподключённые входы,
/// конфликты источников и некорректные связи.
/// Валидатор не изменяет схему и не зависит от UI.
/// </summary>
public sealed class CircuitValidator
{
    public IReadOnlyList<ValidationIssue> Validate(Circuit circuit)
    {
        ArgumentNullException.ThrowIfNull(circuit);

        var issues = new List<ValidationIssue>();
        var byId = circuit.Elements.ToDictionary(e => e.Id);
        var connectionsByPort = new Dictionary<(int TargetId, int Port), List<CircuitConnection>>();
        var validDrivers = new Dictionary<(int TargetId, int Port), int>();

        foreach (var connection in circuit.Connections)
        {
            var hasSource = byId.TryGetValue(connection.SourceId, out var source);
            var hasTarget = byId.TryGetValue(connection.TargetId, out var target);

            if (!hasSource || !hasTarget || source is null || target is null)
            {
                issues.Add(new ValidationIssue(
                    ValidationIssueKind.InvalidConnection,
                    "Связь ссылается на отсутствующий элемент и будет проигнорирована."));
                continue;
            }

            if (!source.HasOutput)
            {
                issues.Add(new ValidationIssue(
                    ValidationIssueKind.InvalidConnection,
                    $"Элемент {Label(source)} не имеет выхода, поэтому не может быть источником."));
                continue;
            }

            if (connection.TargetPort < 0 || connection.TargetPort >= target.InputCount)
            {
                issues.Add(new ValidationIssue(
                    ValidationIssueKind.InvalidConnection,
                    $"У элемента {Label(target)} нет входа №{connection.TargetPort + 1}."));
                continue;
            }

            var port = (connection.TargetId, connection.TargetPort);
            if (!connectionsByPort.TryGetValue(port, out var list))
            {
                list = new List<CircuitConnection>();
                connectionsByPort[port] = list;
            }

            list.Add(connection);

            // Первый источник побеждает; дубликат отдельно помечается как ошибка.
            validDrivers.TryAdd(port, connection.SourceId);
        }

        foreach (var (port, list) in connectionsByPort)
        {
            if (list.Count > 1)
            {
                var target = byId[port.TargetId];
                issues.Add(new ValidationIssue(
                    ValidationIssueKind.DuplicateInput,
                    $"На вход №{port.Port + 1} элемента {Label(target)} подключено несколько источников. " +
                    "Будет использован первый; оставьте только одну связь."));
            }
        }

        foreach (var element in circuit.Elements)
        {
            for (var port = 0; port < element.InputCount; port++)
            {
                if (connectionsByPort.ContainsKey((element.Id, port)))
                {
                    continue;
                }

                var message = element.Type == GateType.Output
                    ? $"У индикатора {Label(element)} нет входного сигнала — значение не определено."
                    : $"У элемента {Label(element)} не подключён вход №{port + 1} — значение не определено.";

                issues.Add(new ValidationIssue(ValidationIssueKind.UnconnectedInput, message));
            }
        }

        issues.AddRange(FindCycles(circuit, byId, validDrivers));
        return issues;
    }

    /// <summary>
    /// Поиск циклов в графе зависимостей (приёмник зависит от источника).
    /// Реализован итеративным DFS, поэтому не переполняет стек и не зависает.
    /// </summary>
    private static IEnumerable<ValidationIssue> FindCycles(
        Circuit circuit,
        IReadOnlyDictionary<int, CircuitElement> byId,
        IReadOnlyDictionary<(int TargetId, int Port), int> validDrivers)
    {
        var result = new List<ValidationIssue>();
        var color = new Dictionary<int, int>(); // 0 — не посещён, 1 — в стеке, 2 — готово
        var reported = new HashSet<string>();

        // Зависимости элемента: какие элементы питают его входы.
        var dependencies = circuit.Elements.ToDictionary(
            e => e.Id,
            e => Enumerable.Range(0, e.InputCount)
                .Select(port => validDrivers.TryGetValue((e.Id, port), out var sourceId) ? sourceId : -1)
                .Where(id => id >= 0)
                .Distinct()
                .ToList());

        foreach (var start in circuit.Elements)
        {
            if (color.ContainsKey(start.Id))
            {
                continue;
            }

            var stack = new List<int>();
            var frames = new Stack<(int Id, int NextDependency)>();
            color[start.Id] = 1;
            stack.Add(start.Id);
            frames.Push((start.Id, 0));

            while (frames.Count > 0 && result.Count < 10)
            {
                var (id, next) = frames.Pop();
                var deps = dependencies[id];

                if (next >= deps.Count)
                {
                    color[id] = 2;
                    stack.RemoveAt(stack.Count - 1);
                    continue;
                }

                frames.Push((id, next + 1));
                var dependency = deps[next];

                if (!color.TryGetValue(dependency, out var state))
                {
                    color[dependency] = 1;
                    stack.Add(dependency);
                    frames.Push((dependency, 0));
                }
                else if (state == 1)
                {
                    var cycleStart = stack.IndexOf(dependency);
                    var cycleIds = stack.Skip(cycleStart).ToList();

                    // Один и тот же цикл может быть найден из разных точек — не дублируем.
                    var key = string.Join(",", cycleIds.OrderBy(x => x));
                    if (!reported.Add(key))
                    {
                        continue;
                    }

                    var path = string.Join(" → ", cycleIds.Append(dependency).Select(x => Label(byId[x])));
                    result.Add(new ValidationIssue(
                        ValidationIssueKind.Cycle,
                        $"Обнаружен цикл: {path}. Комбинационная схема с обратной связью не может быть рассчитана."));
                }
            }
        }

        return result;
    }

    private static string Label(CircuitElement element) =>
        string.IsNullOrWhiteSpace(element.Name) ? $"#{element.Id}" : $"«{element.Name}»";
}
