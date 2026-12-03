using LogicSimulator.Models;
using LogicSimulator.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;

namespace LogicSimulator.Services
{
    public class SimulationEngine
    {
        public string ErrorMessage { get; private set; } = "";

        public void RunSimulation(List<ElementViewModel> elements, List<ConnectionViewModel> connections)
        {
            ErrorMessage = "";
            var elementsDict = elements.ToDictionary(e => e.Id);


            foreach (var el in elements)
            {
                el.OutputValue = null;
            }

            foreach (var el in elements)
            {
                var visited = new HashSet<int>();
                try
                {
                    Evaluate(el, elementsDict, connections, visited);
                }
                catch (Exception ex)
                {
                    ErrorMessage = $"Ошибка: {ex.Message}";
                    el.OutputValue = null; 
                }
            }
        }

        private bool? Evaluate(ElementViewModel element, Dictionary<int, ElementViewModel> allElements, List<ConnectionViewModel> connections, HashSet<int> visiting)
        {
            if (visiting.Contains(element.Id))
            {
                throw new Exception("Обнаружен цикл! Схема не может быть рассчитана.");
            }

            if (element.OutputValue.HasValue || element.Type == GateType.Input)
                return element.OutputValue;

            visiting.Add(element.Id);

            var inputs = connections.Where(c => c.TargetId == element.Id).ToList();
            var inputValues = new List<bool?>();

            foreach (var conn in inputs)
            {
                var source = allElements[conn.SourceId];
                inputValues.Add(Evaluate(source, allElements, connections, visiting));
            }

            bool? result = element.Type switch
            {
                GateType.Input => element.State,
                GateType.Output => inputValues.Count > 0 ? inputValues[0] : null,
                GateType.Not => inputValues.Count > 0 && inputValues[0].HasValue ? !inputValues[0].Value : null,
                GateType.And => inputValues.Count >= 2 && inputValues.All(v => v.HasValue) ? (inputValues[0].Value && inputValues[1].Value) : null,
                GateType.Or => inputValues.Count >= 2 && inputValues.All(v => v.HasValue) ? (inputValues[0].Value || inputValues[1].Value) : null,
                GateType.Xor => inputValues.Count >= 2 && inputValues.All(v => v.HasValue) ? (inputValues[0].Value ^ inputValues[1].Value) : null,
                GateType.Nand => inputValues.Count >= 2 && inputValues.All(v => v.HasValue) ? !(inputValues[0].Value && inputValues[1].Value) : null,
                GateType.Nor => inputValues.Count >= 2 && inputValues.All(v => v.HasValue) ? !(inputValues[0].Value || inputValues[1].Value) : null,
                _ => null
            };

            if (element.Type != GateType.Input && element.Type != GateType.Output && inputValues.Count < 2 && element.Type != GateType.Not)
            {
                result = null;
            }

            visiting.Remove(element.Id);
            element.OutputValue = result;
            return result;
        }
    }
}


