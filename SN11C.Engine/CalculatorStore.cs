// -----------------------------------------------------------------------------
// Copyright © 2026 GigaRip LLC.
//
// Licensed under the MIT License or the Apache License, Version 2.0, at your
// option. See LICENSE-MIT and LICENSE-APACHE in the repository root.
//
// SPDX-License-Identifier: MIT OR Apache-2.0
// -----------------------------------------------------------------------------

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SN11C.Engine;

/// <summary>Continuous memory: the calculator's state as text, to keep between launches.</summary>
public static class CalculatorStore
{
    /// <summary>A number as its sign, ten digits and exponent, such as <c>-1234567890e-12</c>.</summary>
    private sealed class DecimalFloatConverter : JsonConverter<DecimalFloat>
    {
        public override DecimalFloat Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            var text = reader.GetString() ?? throw new JsonException();
            var negative = text.StartsWith('-');
            var parts = (negative ? text[1..] : text).Split('e');
            if (parts.Length != 2) throw new JsonException();
            var mantissa = ulong.Parse(parts[0], CultureInfo.InvariantCulture);
            var exponent = int.Parse(parts[1], CultureInfo.InvariantCulture);
            var inRange = mantissa == 0 || (mantissa is >= 1_000_000_000 and <= 9_999_999_999 && exponent is >= -99 and <= 99);
            if (!inRange) throw new JsonException();
            return mantissa == 0 ? DecimalFloat.Zero : new DecimalFloat(negative, mantissa, exponent);
        }

        public override void Write(Utf8JsonWriter writer, DecimalFloat value, JsonSerializerOptions options) =>
            writer.WriteStringValue(
                (value.Negative ? "-" : "") + value.Mantissa.ToString(CultureInfo.InvariantCulture) + "e"
                + value.Exponent.ToString(CultureInfo.InvariantCulture));
    }

    private static readonly JsonSerializerOptions Options = new()
    {
        IncludeFields = true,
        IgnoreReadOnlyProperties = true,
        Converters = { new DecimalFloatConverter(), new JsonStringEnumConverter() },
    };

    public static string Save(Calculator calculator) => JsonSerializer.Serialize(calculator, Options);

    /// <summary>
    /// The calculator as it was saved, woken up as the real machine wakes: in Run mode,
    /// with nothing running and no key half pressed. Null if the text can't be read.
    /// </summary>
    public static Calculator? Load(string? saved)
    {
        if (string.IsNullOrWhiteSpace(saved)) return null;
        Calculator? calculator;
        try
        {
            calculator = JsonSerializer.Deserialize<Calculator>(saved, Options);
        }
        catch (Exception failure) when (failure is JsonException or FormatException or OverflowException
            or NotSupportedException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
        if (calculator == null || !IsSound(calculator)) return null;
        calculator.Transient = null;
        calculator.HeldAction = null;
        calculator.ProgramMode = false;
        calculator.Running = false;
        calculator.Pausing = false;
        calculator.WakingWithOn = null;
        calculator.SelfTest = null;
        calculator.EntryKeys = [];
        calculator.FAfterPrefix = null;
        return calculator;
    }

    /// <summary>Whether saved state has the shape the engine relies on.</summary>
    private static bool IsSound(Calculator calculator)
    {
        if (calculator.Registers is not { Length: 20 } || calculator.Flags is not { Length: 2 }
            || calculator.Program == null || calculator.ReturnStack == null || calculator.Entry?.Mantissa == null
            || calculator.EntryKeys == null)
        {
            return false;
        }
        var lines = calculator.Program.Count;
        if (lines > Calculator.MaxLines) return false;
        if (calculator.Pc < 0 || calculator.Pc > lines + 1 || calculator.Places is < 0 or > 9) return false;
        if (calculator.ReturnStack.Any(line => line < 0)) return false;
        if (!Enum.IsDefined(calculator.TrigMode) || !Enum.IsDefined(calculator.Format)) return false;
        if (calculator.Entry.Mantissa.Any(c => !char.IsAsciiDigit(c) && c != '.')) return false;
        if (calculator.Entry.Exponent is { } exponent && (exponent.Length != 2 || !exponent.All(char.IsAsciiDigit)))
        {
            return false;
        }
        if (calculator.Entering && calculator.Entry.Mantissa.Length == 0) return false;
        return calculator.Program.All(IsSound);
    }

    private static bool IsSound(Op op)
    {
        if (!Enum.IsDefined(op.Kind) || !Enum.IsDefined(op.Fn) || !Enum.IsDefined(op.Format) || !Enum.IsDefined(op.Trig)
            || !Enum.IsDefined(op.Register.Kind) || (op.Arith != null && !Enum.IsDefined(op.Arith.Value))
            || !op.IsProgrammable)
        {
            return false;
        }
        if (op.Register.Number is < 0 or > 19) return false;
        return op.Kind switch
        {
            OpKind.Digit or OpKind.Display or OpKind.SetFlag or OpKind.ClearFlag or OpKind.TestFlag => op.Arg is >= 0 and <= 9,
            OpKind.Label => op.Arg is >= 0 and <= 14,
            OpKind.Gto or OpKind.Gsb => op.Arg is null or (>= 0 and <= 14),
            _ => true,
        };
    }
}
