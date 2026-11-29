// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using System;
using System.Diagnostics;
using System.Threading;

namespace SatorImaging.DotnetTool.StaticImport.Core;

internal static class Logger
{
    public static bool IsSilentMode { get; set; }

    public static void Info(object? message = null)
    {
        if (IsSilentMode)
        {
            return;
        }

        Console.WriteLine(message);
    }

    public static void Important(object message)
    {
        Console.WriteLine(message);
    }

    public static void Warning(object message)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;

        Console.WriteLine(message);
        Console.ResetColor();
    }

    public static void Error(object message)
    {
        Console.ForegroundColor = ConsoleColor.Red;

        Console.Error.WriteLine(message);
        Console.ResetColor();
    }

    [Conditional("DEBUG")]
    public static void Debug(object message) => Info(message);

    // for GitHub actions.
    public static bool CanReadKey => !Console.IsInputRedirected;

    // must be finished without user interaction.
    public static ConsoleKeyInfo ReadKey(
        string message,
        int timeoutMilliseconds = 10_000,
        ConsoleKeyInfo timeoutKey = default
    )
    {
        if (!CanReadKey)
        {
            throw new NotSupportedException(
                $"try use {nameof(CanReadKey)} to check feature availability"
            );
        }

        // ensure key is not available.
        while (Console.KeyAvailable)
        {
            _ = Console.ReadKey();
        }

        Console.Write($"{message.TrimEnd()} ");

        long startAt = Stopwatch.GetTimestamp();

        while (!Console.KeyAvailable)
        {
            Thread.Sleep(250);

            var elapsed = Stopwatch.GetElapsedTime(startAt);
            if (elapsed.TotalMilliseconds > timeoutMilliseconds)
            {
                Warning("timed out");

                return timeoutKey;
            }
        }

        var result = Console.ReadKey();

        Console.WriteLine();

        return result;
    }
}
