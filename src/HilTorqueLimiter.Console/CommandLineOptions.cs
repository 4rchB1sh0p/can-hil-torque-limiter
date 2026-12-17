using System.Globalization;
using HilTorqueLimiter.Core.Simulation;

namespace HilTorqueLimiter.ConsoleApp;

internal sealed record CommandLineOptions
{
    public string Source { get; init; } = "mock";
    public SimulationScenario Scenario { get; init; } = SimulationScenario.FullDemonstration;
    public int Samples { get; init; } = 170;
    public int PeriodMilliseconds { get; init; } = 50;
    public bool? RealTime { get; init; }
    public string View { get; init; } = "table";
    public int ListenPort { get; init; } = 15001;
    public string ListenAddress { get; init; } = "127.0.0.1";
    public string? Gateway { get; init; }
    public double EnterSlip { get; init; } = 0.12;
    public double ExitSlip { get; init; } = 0.08;
    public bool Help { get; init; }

    public bool Animate => View == "animation";

    /// <summary>Mock samples are paced in wall-clock time when requested, and by default in animation view.</summary>
    public bool EffectiveRealTime => RealTime ?? Animate;

    public static CommandLineOptions Parse(string[] args)
    {
        CommandLineOptions options = new();
        for (int index = 0; index < args.Length; index++)
        {
            string argument = args[index];
            if (argument is "--help" or "-h")
            {
                options = options with { Help = true };
                continue;
            }

            if (argument == "--animate")
            {
                options = options with { View = "animation" };
                continue;
            }

            string value = RequireValue(args, ref index, argument);
            options = argument switch
            {
                "--source" => options with { Source = value.ToLowerInvariant() },
                "--scenario" => options with { Scenario = ParseScenario(value) },
                "--samples" => options with { Samples = ParseInt(value, argument, 1, 1_000_000) },
                "--period-ms" => options with { PeriodMilliseconds = ParseInt(value, argument, 1, 60_000) },
                "--realtime" => options with { RealTime = ParseBool(value, argument) },
                "--listen-port" => options with { ListenPort = ParseInt(value, argument, 1, 65_535) },
                "--listen-address" => options with { ListenAddress = value },
                "--gateway" => options with { Gateway = value },
                "--view" => options with { View = ParseView(value) },
                "--enter-slip" => options with { EnterSlip = ParseRatio(value, argument) },
                "--exit-slip" => options with { ExitSlip = ParseRatio(value, argument) },
                _ => throw new ArgumentException($"Unknown argument: {argument}"),
            };
        }

        if (options.Source is not ("mock" or "udp"))
        {
            throw new ArgumentException("--source must be mock or udp.");
        }

        if (options.ExitSlip >= options.EnterSlip)
        {
            throw new ArgumentException("--exit-slip must be lower than --enter-slip.");
        }

        return options;
    }

    private static string RequireValue(string[] args, ref int index, string argument)
    {
        if (index + 1 >= args.Length)
        {
            throw new ArgumentException($"Missing value for {argument}.");
        }

        index++;
        return args[index];
    }

    private static int ParseInt(string value, string argument, int minimum, int maximum)
    {
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) ||
            parsed < minimum || parsed > maximum)
        {
            throw new ArgumentException($"{argument} must be an integer in [{minimum}, {maximum}].");
        }

        return parsed;
    }

    private static double ParseRatio(string value, string argument)
    {
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ||
            parsed < 0 || parsed > 3)
        {
            throw new ArgumentException($"{argument} must be a ratio in [0, 3].");
        }

        return parsed;
    }

    private static bool ParseBool(string value, string argument)
    {
        if (!bool.TryParse(value, out bool parsed))
        {
            throw new ArgumentException($"{argument} must be true or false.");
        }

        return parsed;
    }

    private static string ParseView(string value) => value.ToLowerInvariant() switch
    {
        "table" or "text" => "table",
        "animation" or "ascii" or "animate" => "animation",
        _ => throw new ArgumentException("--view must be table or animation."),
    };

    private static SimulationScenario ParseScenario(string value) => value.ToLowerInvariant() switch
    {
        "dry" or "drylaunch" => SimulationScenario.DryLaunch,
        "low-grip" or "lowgrip" or "ice" => SimulationScenario.LowGripPatch,
        "fault" or "sensorfault" => SimulationScenario.SensorFault,
        "full" or "all" => SimulationScenario.FullDemonstration,
        _ => throw new ArgumentException("--scenario must be dry, low-grip, fault, or full."),
    };
}
