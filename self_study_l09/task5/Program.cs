using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

if (args.Length != 3 || args[0] is not ("generate-runtime" or "generate-tests" or "all"))
{
    Console.Error.WriteLine("Usage:");
    Console.Error.WriteLine("  fsmgen generate-runtime <modelPath> <outDir>");
    Console.Error.WriteLine("  fsmgen generate-tests <modelPath> <outDir>");
    Console.Error.WriteLine("  fsmgen all <modelPath> <outDir>");
    return 1;
}

var command = args[0];
var modelPath = args[1];
var outDir = args[2];

try
{
    var model = FsmModel.Load(modelPath);
    model.Validate();
    Directory.CreateDirectory(outDir);

    if (command is "generate-runtime" or "all")
    {
        var runtimePath = Path.Combine(outDir, $"{model.RuntimeClass}.cs");
        File.WriteAllText(runtimePath, CodeGenerator.GenerateRuntime(model), Encoding.UTF8);
        Console.WriteLine($"generated runtime: {runtimePath}");
    }

    if (command is "generate-tests" or "all")
    {
        var testsPath = Path.Combine(outDir, $"{model.TestsClass}.cs");
        File.WriteAllText(testsPath, CodeGenerator.GenerateTests(model), Encoding.UTF8);
        Console.WriteLine($"generated tests: {testsPath}");
    }

    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"fsmgen error: {ex.Message}");
    return 2;
}

public sealed record Transition(
    [property: JsonPropertyName("from")] string From,
    [property: JsonPropertyName("event")] string Event,
    [property: JsonPropertyName("to")] string To);

public sealed record InvalidTransition(
    [property: JsonPropertyName("from")] string From,
    [property: JsonPropertyName("event")] string Event);

public sealed class FsmModel
{
    public string Name { get; set; } = "";
    public string Namespace { get; set; } = "GeneratedFsm";
    public string RuntimeClass { get; set; } = "";
    public string TestsClass { get; set; } = "";
    public string UnknownPolicy { get; set; } = "throw";
    public string InitialState { get; set; } = "";
    public List<string> States { get; set; } = [];
    public List<string> Events { get; set; } = [];
    public List<Transition> Transitions { get; set; } = [];
    public List<InvalidTransition> InvalidTransitions { get; set; } = [];

    public static FsmModel Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Model file was not found.", path);
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<FsmModel>(File.ReadAllText(path), options)
            ?? throw new InvalidOperationException("Model JSON is empty.");
    }

    public void Validate()
    {
        if (States.Count == 0)
        {
            throw new InvalidOperationException("Semantic-check failed: states must not be empty.");
        }

        if (Transitions.Count == 0)
        {
            throw new InvalidOperationException("Semantic-check failed: transitions must not be empty.");
        }

        if (string.IsNullOrWhiteSpace(InitialState) || !States.Contains(InitialState))
        {
            throw new InvalidOperationException("Semantic-check failed: initialState must exist in states.");
        }

        if (UnknownPolicy is not ("throw" or "ignore" or "log"))
        {
            throw new InvalidOperationException("Semantic-check failed: unknownPolicy must be throw, ignore, or log.");
        }

        RuntimeClass = string.IsNullOrWhiteSpace(RuntimeClass) ? $"Generated{ToPascal(Name)}Runtime" : RuntimeClass;
        TestsClass = string.IsNullOrWhiteSpace(TestsClass) ? $"Generated{ToPascal(Name)}Tests" : TestsClass;

        var states = States.ToHashSet(StringComparer.Ordinal);
        var events = Events.ToHashSet(StringComparer.Ordinal);
        var keys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var transition in Transitions)
        {
            if (!states.Contains(transition.From) || !states.Contains(transition.To))
            {
                throw new InvalidOperationException($"Semantic-check failed: transition {transition.From}/{transition.Event}/{transition.To} references an unknown state.");
            }

            if (!events.Contains(transition.Event))
            {
                throw new InvalidOperationException($"Semantic-check failed: event '{transition.Event}' is not declared.");
            }

            if (!keys.Add($"{transition.From}\u001f{transition.Event}"))
            {
                throw new InvalidOperationException($"Semantic-check failed: duplicate transition for {transition.From} + {transition.Event}.");
            }
        }
    }

    private static string ToPascal(string value) =>
        string.Concat(value.Split(['_', '-', ' '], StringSplitOptions.RemoveEmptyEntries)
            .Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
}

public static class CodeGenerator
{
    public static string GenerateRuntime(FsmModel model)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("using System;");
        sb.AppendLine("using System.Collections.Generic;");
        sb.AppendLine();
        sb.AppendLine($"namespace {model.Namespace};");
        sb.AppendLine();
        sb.AppendLine($"public sealed class {model.RuntimeClass}");
        sb.AppendLine("{");
        sb.AppendLine($"    public const string InitialState = \"{Escape(model.InitialState)}\";");
        sb.AppendLine($"    public const string UnknownPolicy = \"{Escape(model.UnknownPolicy)}\";");
        sb.AppendLine();
        sb.AppendLine("    private static readonly IReadOnlyDictionary<(string State, string Event), string> TransitionMap =");
        sb.AppendLine("        new Dictionary<(string State, string Event), string>");
        sb.AppendLine("        {");
        foreach (var t in model.Transitions)
        {
            sb.AppendLine($"            [(\"{Escape(t.From)}\", \"{Escape(t.Event)}\")] = \"{Escape(t.To)}\",");
        }
        sb.AppendLine("        };");
        sb.AppendLine();
        sb.AppendLine("    public string Next(string state, string @event)");
        sb.AppendLine("    {");
        sb.AppendLine("        if (TransitionMap.TryGetValue((state, @event), out var nextState))");
        sb.AppendLine("        {");
        sb.AppendLine("            return nextState;");
        sb.AppendLine("        }");
        sb.AppendLine();
        sb.AppendLine("        return UnknownPolicy switch");
        sb.AppendLine("        {");
        sb.AppendLine("            \"throw\" => throw new InvalidOperationException($\"Unknown transition: {state} + {@event}\"),");
        sb.AppendLine("            \"ignore\" => state,");
        sb.AppendLine("            \"log\" => LogAndStay(state, @event),");
        sb.AppendLine("            _ => throw new InvalidOperationException($\"Unsupported unknownPolicy: {UnknownPolicy}\")");
        sb.AppendLine("        };");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    private static string LogAndStay(string state, string @event)");
        sb.AppendLine("    {");
        sb.AppendLine("        Console.WriteLine($\"Unknown transition: {state} + {@event}\");");
        sb.AppendLine("        return state;");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    public static string GenerateTests(FsmModel model)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("using System;");
        sb.AppendLine();
        sb.AppendLine($"namespace {model.Namespace};");
        sb.AppendLine();
        sb.AppendLine($"public static class {model.TestsClass}");
        sb.AppendLine("{");
        sb.AppendLine("    public static void RunAll()");
        sb.AppendLine("    {");
        sb.AppendLine("        ValidTransitionTests();");
        sb.AppendLine("        InvalidTransitionTests();");
        sb.AppendLine("        PolicyTests();");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    public static void ValidTransitionTests()");
        sb.AppendLine("    {");
        sb.AppendLine($"        var runtime = new {model.RuntimeClass}();");
        foreach (var t in model.Transitions)
        {
            sb.AppendLine($"        AssertEqual(\"{Escape(t.To)}\", runtime.Next(\"{Escape(t.From)}\", \"{Escape(t.Event)}\"), \"valid: {Escape(t.From)} + {Escape(t.Event)}\");");
        }
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    public static void InvalidTransitionTests()");
        sb.AppendLine("    {");
        sb.AppendLine($"        var runtime = new {model.RuntimeClass}();");
        foreach (var invalid in EffectiveInvalidTransitions(model))
        {
            if (model.UnknownPolicy == "throw")
            {
                sb.AppendLine($"        AssertThrows(() => runtime.Next(\"{Escape(invalid.From)}\", \"{Escape(invalid.Event)}\"), \"invalid: {Escape(invalid.From)} + {Escape(invalid.Event)}\");");
            }
            else
            {
                sb.AppendLine($"        AssertEqual(\"{Escape(invalid.From)}\", runtime.Next(\"{Escape(invalid.From)}\", \"{Escape(invalid.Event)}\"), \"invalid: {Escape(invalid.From)} + {Escape(invalid.Event)}\");");
            }
        }
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    public static void PolicyTests()");
        sb.AppendLine("    {");
        sb.AppendLine($"        var runtime = new {model.RuntimeClass}();");
        var policyProbe = EffectiveInvalidTransitions(model).First();
        if (model.UnknownPolicy == "throw")
        {
            sb.AppendLine($"        AssertThrows(() => runtime.Next(\"{Escape(policyProbe.From)}\", \"{Escape(policyProbe.Event)}\"), \"policy throw\");");
        }
        else
        {
            sb.AppendLine($"        AssertEqual(\"{Escape(policyProbe.From)}\", runtime.Next(\"{Escape(policyProbe.From)}\", \"{Escape(policyProbe.Event)}\"), \"policy {Escape(model.UnknownPolicy)}\");");
        }
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    private static void AssertEqual(string expected, string actual, string name)");
        sb.AppendLine("    {");
        sb.AppendLine("        if (!StringComparer.Ordinal.Equals(expected, actual))");
        sb.AppendLine("        {");
        sb.AppendLine("            throw new InvalidOperationException($\"{name}: expected '{expected}', got '{actual}'\");");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    private static void AssertThrows(Action action, string name)");
        sb.AppendLine("    {");
        sb.AppendLine("        try");
        sb.AppendLine("        {");
        sb.AppendLine("            action();");
        sb.AppendLine("        }");
        sb.AppendLine("        catch (InvalidOperationException)");
        sb.AppendLine("        {");
        sb.AppendLine("            return;");
        sb.AppendLine("        }");
        sb.AppendLine();
        sb.AppendLine("        throw new InvalidOperationException($\"{name}: expected InvalidOperationException\");");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static IEnumerable<InvalidTransition> EffectiveInvalidTransitions(FsmModel model)
    {
        if (model.InvalidTransitions.Count > 0)
        {
            return model.InvalidTransitions;
        }

        var known = model.Transitions.Select(t => $"{t.From}\u001f{t.Event}").ToHashSet(StringComparer.Ordinal);
        foreach (var state in model.States)
        {
            foreach (var evt in model.Events)
            {
                if (!known.Contains($"{state}\u001f{evt}"))
                {
                    return [new InvalidTransition(state, evt)];
                }
            }
        }

        return [new InvalidTransition(model.InitialState, "__unknown_event__")];
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
