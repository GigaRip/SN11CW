// -----------------------------------------------------------------------------
// Copyright © 2026 GigaRip LLC.
//
// Licensed under the MIT License or the Apache License, Version 2.0, at your
// option. See LICENSE-MIT and LICENSE-APACHE in the repository root.
//
// SPDX-License-Identifier: MIT OR Apache-2.0
// -----------------------------------------------------------------------------

namespace SN11C.Engine;

/// <summary>A function that takes no further keys: one press, or a prefix and one press.</summary>
public enum Fn
{
    Sqrt, Exp, TenX, Power, Reciprocal, Sin, Cos, Tan, Add, Subtract, Multiply, Divide,
    RollDown, Swap, SigmaPlus, RunStop,
    Pi, XLessEqualY, XGreaterY, XNotEqualY, XEqualY, ToRectangular, Pse, ClearSigma, ClearReg,
    Random, Permutations, ToHMS, ToRadians, Frac, Factorial, YHat, LinearRegression,
    Square, Ln, Log, Percent, DeltaPercent, Abs, Deg, Rad, Grad, XLessZero,
    Asin, Acos, Atan, ToPolar, XGreaterZero, Rtn, RollUp, Round, LastX, Combinations,
    ToHours, ToDegrees, XNotEqualZero, Int, Mean, StandardDeviation, SigmaMinus, XEqualZero,
}

public static class Fns
{
    public static readonly IReadOnlyDictionary<Key, Fn> Plain = new Dictionary<Key, Fn>
    {
        [Key.Sqrt] = Fn.Sqrt, [Key.Ex] = Fn.Exp, [Key.Tenx] = Fn.TenX, [Key.Yx] = Fn.Power, [Key.Inv] = Fn.Reciprocal,
        [Key.Sin] = Fn.Sin, [Key.Cos] = Fn.Cos, [Key.Tan] = Fn.Tan, [Key.Add] = Fn.Add, [Key.Subtract] = Fn.Subtract,
        [Key.Multiply] = Fn.Multiply, [Key.Divide] = Fn.Divide, [Key.RollDown] = Fn.RollDown, [Key.Swap] = Fn.Swap,
        [Key.SigmaPlus] = Fn.SigmaPlus, [Key.Rs] = Fn.RunStop,
    };

    public static readonly IReadOnlyDictionary<Key, Fn> Gold = new Dictionary<Key, Fn>
    {
        [Key.Chs] = Fn.Pi, [Key.Divide] = Fn.XLessEqualY, [Key.Multiply] = Fn.XGreaterY,
        [Key.Subtract] = Fn.XNotEqualY, [Key.Add] = Fn.XEqualY,
        [Key.Eex] = Fn.ToRectangular, [Key.Rs] = Fn.Pse, [Key.Gsb] = Fn.ClearSigma, [Key.Swap] = Fn.ClearReg,
        [Key.Enter] = Fn.Random,
        [Key.D1] = Fn.Permutations, [Key.D2] = Fn.ToHMS, [Key.D3] = Fn.ToRadians, [Key.Sto] = Fn.Frac,
        [Key.D0] = Fn.Factorial,
        [Key.Dot] = Fn.YHat, [Key.SigmaPlus] = Fn.LinearRegression,
    };

    public static readonly IReadOnlyDictionary<Key, Fn> Blue = new Dictionary<Key, Fn>
    {
        [Key.Sqrt] = Fn.Square, [Key.Ex] = Fn.Ln, [Key.Tenx] = Fn.Log, [Key.Yx] = Fn.Percent,
        [Key.Inv] = Fn.DeltaPercent, [Key.Chs] = Fn.Abs,
        [Key.D7] = Fn.Deg, [Key.D8] = Fn.Rad, [Key.D9] = Fn.Grad, [Key.Divide] = Fn.XLessZero,
        [Key.Sin] = Fn.Asin, [Key.Cos] = Fn.Acos,
        [Key.Tan] = Fn.Atan, [Key.Eex] = Fn.ToPolar, [Key.Multiply] = Fn.XGreaterZero, [Key.Gsb] = Fn.Rtn,
        [Key.RollDown] = Fn.RollUp,
        [Key.Swap] = Fn.Round, [Key.Enter] = Fn.LastX, [Key.D1] = Fn.Combinations, [Key.D2] = Fn.ToHours,
        [Key.D3] = Fn.ToDegrees,
        [Key.Subtract] = Fn.XNotEqualZero, [Key.Sto] = Fn.Int, [Key.D0] = Fn.Mean, [Key.Dot] = Fn.StandardDeviation,
        [Key.SigmaPlus] = Fn.SigmaMinus, [Key.Add] = Fn.XEqualZero,
    };

    private static readonly Dictionary<Fn, string[]> AllCodes = MakeCodes();

    private static Dictionary<Fn, string[]> MakeCodes()
    {
        var codes = new Dictionary<Fn, string[]>();
        foreach (var (key, fn) in Plain) codes[fn] = [key.Keycode()];
        foreach (var (key, fn) in Gold) codes[fn] = ["42", key.Keycode()];
        foreach (var (key, fn) in Blue) codes[fn] = ["43", key.Keycode()];
        return codes;
    }

    public static string[] Codes(this Fn fn) => AllCodes.TryGetValue(fn, out var codes) ? codes : [];

    /// <summary>The functions that leave stack lift as it was.</summary>
    public static bool IsNeutral(this Fn fn) =>
        fn is Fn.Deg or Fn.Rad or Fn.Grad or Fn.RunStop or Fn.Pse or Fn.ClearReg or Fn.ClearSigma;
}

public enum RegisterKind
{
    /// <summary>R0 to R9, and R.0 to R.9 as 10 to 19.</summary>
    Direct,
    /// <summary>The Index register itself.</summary>
    Index,
    /// <summary>The register that the Index register points to.</summary>
    Indirect,
}

/// <summary>How a storage instruction names where the number is kept.</summary>
/// <param name="Kind">Which kind of place.</param>
/// <param name="Number">The register's number.</param>
public readonly record struct Register(RegisterKind Kind, int Number = 0)
{
    public static Register Direct(int number) => new(RegisterKind.Direct, number);
    public static readonly Register Index = new(RegisterKind.Index);
    public static readonly Register Indirect = new(RegisterKind.Indirect);

    public string Code => Kind switch
    {
        RegisterKind.Direct => Op.DigitCode(Number),
        RegisterKind.Index => "25",
        _ => "24",
    };
}

public enum Arithmetic
{
    Add, Subtract, Multiply, Divide,
}

public static class Arithmetics
{
    public static string Code(this Arithmetic arithmetic) => arithmetic switch
    {
        Arithmetic.Add => "40",
        Arithmetic.Subtract => "30",
        Arithmetic.Multiply => "20",
        _ => "10",
    };
}

public enum Trig
{
    Sin, Cos, Tan,
}

public static class Trigs
{
    public static string Code(this Trig trig) => trig switch
    {
        Trig.Sin => "23",
        Trig.Cos => "24",
        _ => "25",
    };
}

public enum OpKind
{
    Digit, Dot, Eex, Chs, Enter, Clx,
    Fn,
    Sto, Rcl,
    StoRandom, RclSigma,
    ExchangeIndex, ExchangeIndirect, Dse, Isg,
    Display,
    SetFlag, ClearFlag, TestFlag,
    Label, Gto, Gsb,
    Hyperbolic, InverseHyperbolic,
    // The rest cannot be recorded in a program.
    Backspace, GotoLine, Sst, Bst, ProgramMode, ClearProgram, ClearPrefix, Memory, User,
}

/// <summary>What the keys pressed so far amount to.</summary>
public enum ParseKind
{
    Incomplete, Invalid, Op,
}

/// <summary>
/// One whole instruction, decoded from the keys that make it up.
///
/// Labels are numbered 0–9, then 10–14 for A to E, the same numbering the Index register
/// uses for indirect branching. Where GTO and GSB take their label from the Index
/// register instead, <see cref="Arg"/> is null.
/// </summary>
/// <param name="Kind">Which instruction.</param>
/// <param name="Arg">The digit, flag, label, number of places or line it names.</param>
/// <param name="Arith">The storage arithmetic of a STO.</param>
/// <param name="Fn">The function of an <see cref="OpKind.Fn"/>.</param>
/// <param name="Register">The register of a STO or RCL.</param>
/// <param name="Format">The display format of an <see cref="OpKind.Display"/>.</param>
/// <param name="Trig">The function of a HYP or HYP⁻¹.</param>
public readonly record struct Op(
    OpKind Kind, int? Arg = null, Arithmetic? Arith = null, Fn Fn = default, Register Register = default,
    DecimalFloat.Format Format = default, Trig Trig = default)
{
    public static Op Digit(int digit) => new(OpKind.Digit, digit);
    public static Op OfFn(Fn fn) => new(OpKind.Fn, Fn: fn);
    public static Op Sto(Register register, Arithmetic? arithmetic = null) =>
        new(OpKind.Sto, Arith: arithmetic, Register: register);
    public static Op Rcl(Register register) => new(OpKind.Rcl, Register: register);
    public static Op Display(DecimalFloat.Format format, int places) => new(OpKind.Display, places, Format: format);
    public static Op SetFlag(int flag) => new(OpKind.SetFlag, flag);
    public static Op ClearFlag(int flag) => new(OpKind.ClearFlag, flag);
    public static Op TestFlag(int flag) => new(OpKind.TestFlag, flag);
    public static Op Label(int label) => new(OpKind.Label, label);
    public static Op Gto(int? label) => new(OpKind.Gto, label);
    public static Op Gsb(int? label) => new(OpKind.Gsb, label);
    public static Op Hyperbolic(Trig trig) => new(OpKind.Hyperbolic, Trig: trig);
    public static Op InverseHyperbolic(Trig trig) => new(OpKind.InverseHyperbolic, Trig: trig);
    public static Op GotoLine(int line) => new(OpKind.GotoLine, line);
    public static Op Of(OpKind kind) => new(kind);

    public bool IsFn(Fn fn) => Kind == OpKind.Fn && Fn == fn;

    public bool IsProgrammable => Kind switch
    {
        OpKind.Backspace or OpKind.GotoLine or OpKind.Sst or OpKind.Bst or OpKind.ProgramMode or OpKind.ClearProgram
            or OpKind.ClearPrefix or OpKind.Memory or OpKind.User => false,
        _ => true,
    };

    /// <summary>True for the instructions that leave stack lift as it was.</summary>
    public bool IsNeutral => Kind switch
    {
        OpKind.Fn => Fn.IsNeutral(),
        OpKind.Display => true,
        _ => false,
    };

    // ---- Decoding keys ----

    private static (ParseKind, Op) Incomplete => (ParseKind.Incomplete, default);
    private static (ParseKind, Op) Invalid => (ParseKind.Invalid, default);
    private static (ParseKind, Op) Parsed(Op op) => (ParseKind.Op, op);

    /// <summary>Decides whether the keys pressed so far form a whole instruction or only the start of one.</summary>
    public static (ParseKind Kind, Op Op) Classify(IReadOnlyList<Key> keys, bool user)
    {
        var all = keys.ToArray();
        var rest = all.AsSpan(1);
        switch (all[0])
        {
            case Key.ShiftF:
                if (rest.Length == 0) return Incomplete;
                return ClassifyGold(rest[0], rest[1..], user);
            case Key.ShiftG:
                if (rest.Length == 0) return Incomplete;
                return ClassifyBlue(rest[0], rest[1..]);
            default:
                return ClassifyPlain(all[0], rest, user);
        }
    }

    private static (ParseKind, Op) ClassifyPlain(Key key, ReadOnlySpan<Key> rest, bool user)
    {
        if (key.Digit() is { } digit) return Parsed(Digit(digit));
        if (key.Letter() is { } letter && user) return Parsed(Gsb(10 + letter));
        switch (key)
        {
            case Key.Dot: return Parsed(Of(OpKind.Dot));
            case Key.Eex: return Parsed(Of(OpKind.Eex));
            case Key.Chs: return Parsed(Of(OpKind.Chs));
            case Key.Enter: return Parsed(Of(OpKind.Enter));
            case Key.Bsp: return Parsed(Of(OpKind.Backspace));
            case Key.Sst: return Parsed(Of(OpKind.Sst));
            case Key.Gto:
                if (rest.Length == 0) return Incomplete;
                if (rest[0] == Key.Dot)
                {
                    // GTO . nnn goes to a line number.
                    var line = 0;
                    foreach (var digitKey in rest[1..])
                    {
                        if (digitKey.Digit() is not { } lineDigit) return Invalid;
                        line = line * 10 + lineDigit;
                    }
                    return rest.Length == 4 ? Parsed(GotoLine(line)) : Incomplete;
                }
                if (rest[0] == Key.Tan) return Parsed(Gto(null));
                return ClassifyLabel(rest, label => Gto(label));
            case Key.Gsb:
                if (rest.Length == 0) return Incomplete;
                if (rest[0] == Key.Tan) return Parsed(Gsb(null));
                return ClassifyLabel(rest, label => Gsb(label));
            case Key.Sto:
            {
                if (rest.Length == 0) return Incomplete;
                var next = rest[0];
                switch (next)
                {
                    case Key.Add:
                    case Key.Subtract:
                    case Key.Multiply:
                    case Key.Divide:
                    {
                        var arithmetic = next == Key.Add ? Arithmetic.Add
                            : next == Key.Subtract ? Arithmetic.Subtract
                            : next == Key.Multiply ? Arithmetic.Multiply : Arithmetic.Divide;
                        // Storage arithmetic reaches R0 to R9 and the register the Index register points to.
                        if (rest.Length < 2) return Incomplete;
                        var target = rest[1];
                        if (target.Digit() is { } number) return Parsed(Sto(Register.Direct(number), arithmetic));
                        if (target == Key.Cos) return Parsed(Sto(Register.Indirect, arithmetic));
                        return Invalid;
                    }
                    case Key.Enter:
                        return Parsed(Of(OpKind.StoRandom));
                    default:
                        return ClassifyRegister(rest, register => Sto(register));
                }
            }
            case Key.Rcl:
                // RCL Σ+ recalls the sums of x and of y.
                if (rest.Length > 0 && rest[0] == Key.SigmaPlus) return Parsed(Of(OpKind.RclSigma));
                return ClassifyRegister(rest, register => Rcl(register));
            default:
                return Fns.Plain.TryGetValue(key, out var fn) ? Parsed(OfFn(fn)) : Invalid;
        }
    }

    private static (ParseKind, Op) ClassifyGold(Key key, ReadOnlySpan<Key> rest, bool user)
    {
        if (key.Letter() is { } letter)
        {
            // In User mode the gold shift gives these five keys their primary functions back.
            if (user && Fns.Plain.TryGetValue(key, out var primary)) return Parsed(OfFn(primary));
            return Parsed(Gsb(10 + letter));
        }
        switch (key)
        {
            case Key.D7: return ClassifyDigit(rest, digits => Display(DecimalFloat.Format.Fix, digits));
            case Key.D8: return ClassifyDigit(rest, digits => Display(DecimalFloat.Format.Sci, digits));
            case Key.D9: return ClassifyDigit(rest, digits => Display(DecimalFloat.Format.Eng, digits));
            case Key.Sst: return ClassifyLabel(rest, label => Label(label));
            case Key.Gto: return ClassifyTrig(rest, trig => Hyperbolic(trig));
            case Key.Sin: return Parsed(Of(OpKind.ExchangeIndirect));
            case Key.Cos: return Parsed(Rcl(Register.Indirect));
            case Key.Tan: return Parsed(Rcl(Register.Index));
            case Key.D4: return Parsed(Of(OpKind.ExchangeIndex));
            case Key.D5: return Parsed(Of(OpKind.Dse));
            case Key.D6: return Parsed(Of(OpKind.Isg));
            case Key.RollDown: return Parsed(Of(OpKind.ClearProgram));
            case Key.Bsp: return Parsed(Of(OpKind.ClearPrefix));
            case Key.Rcl: return Parsed(Of(OpKind.User));
            default:
                return Fns.Gold.TryGetValue(key, out var fn) ? Parsed(OfFn(fn)) : Invalid;
        }
    }

    private static (ParseKind, Op) ClassifyBlue(Key key, ReadOnlySpan<Key> rest)
    {
        switch (key)
        {
            case Key.Gto: return ClassifyTrig(rest, trig => InverseHyperbolic(trig));
            case Key.D4: return ClassifyDigit(rest, flag => SetFlag(flag));
            case Key.D5: return ClassifyDigit(rest, flag => ClearFlag(flag));
            case Key.D6: return ClassifyDigit(rest, flag => TestFlag(flag));
            case Key.Sst: return Parsed(Of(OpKind.Bst));
            case Key.Rs: return Parsed(Of(OpKind.ProgramMode));
            case Key.Rcl: return Parsed(Of(OpKind.Memory));
            case Key.Bsp: return Parsed(Of(OpKind.Clx));
            default:
                return Fns.Blue.TryGetValue(key, out var fn) ? Parsed(OfFn(fn)) : Invalid;
        }
    }

    /// <summary>A label: a digit or a letter key.</summary>
    private static (ParseKind, Op) ClassifyLabel(ReadOnlySpan<Key> keys, Func<int, Op> make)
    {
        if (keys.Length == 0) return Incomplete;
        var key = keys[0];
        if (key.Digit() is { } digit) return Parsed(make(digit));
        if (key.Letter() is { } letter) return Parsed(make(10 + letter));
        return Invalid;
    }

    /// <summary>A storage register: a digit, a point and a digit, I or (i).</summary>
    private static (ParseKind, Op) ClassifyRegister(ReadOnlySpan<Key> keys, Func<Register, Op> make)
    {
        if (keys.Length == 0) return Incomplete;
        var key = keys[0];
        if (key.Digit() is { } digit) return Parsed(make(Register.Direct(digit)));
        if (key == Key.Tan) return Parsed(make(Register.Index));
        if (key == Key.Cos) return Parsed(make(Register.Indirect));
        if (key != Key.Dot) return Invalid;
        if (keys.Length < 2) return Incomplete;
        if (keys[1].Digit() is not { } second) return Invalid;
        return Parsed(make(Register.Direct(10 + second)));
    }

    private static (ParseKind, Op) ClassifyDigit(ReadOnlySpan<Key> keys, Func<int, Op> make)
    {
        if (keys.Length == 0) return Incomplete;
        if (keys[0].Digit() is not { } digit) return Invalid;
        return Parsed(make(digit));
    }

    private static (ParseKind, Op) ClassifyTrig(ReadOnlySpan<Key> keys, Func<Trig, Op> make)
    {
        if (keys.Length == 0) return Incomplete;
        return keys[0] switch
        {
            Key.Sin => Parsed(make(Trig.Sin)),
            Key.Cos => Parsed(make(Trig.Cos)),
            Key.Tan => Parsed(make(Trig.Tan)),
            _ => Invalid,
        };
    }

    // ---- Keycodes ----

    /// <summary>A register number as a keycode: <c>5</c>, or <c>.5</c> for 15.</summary>
    public static string DigitCode(int number) => number < 10 ? number.ToString() : "." + (number - 10);

    private static string LabelCode(int? label)
    {
        if (label is not { } number) return "25";
        return number >= 10 ? (11 + number - 10).ToString() : number.ToString();
    }

    private static string NumberCode(int? number) => number?.ToString() ?? "";

    /// <summary>
    /// The keycodes shown for the instruction in Program mode. A code that begins with
    /// a point is a digit with the point in front of it.
    /// </summary>
    public string[] Codes => Kind switch
    {
        OpKind.Digit => [NumberCode(Arg)],
        OpKind.Dot => ["48"],
        OpKind.Eex => ["26"],
        OpKind.Chs => ["16"],
        OpKind.Enter => ["36"],
        OpKind.Clx => ["43", "35"],
        OpKind.Fn => Fn.Codes(),
        OpKind.Sto => Arith is { } arithmetic ? ["44", arithmetic.Code(), Register.Code] : ["44", Register.Code],
        OpKind.Rcl => ["45", Register.Code],
        OpKind.StoRandom => ["44", "36"],
        OpKind.RclSigma => ["45", "49"],
        OpKind.ExchangeIndex => ["42", "4"],
        OpKind.ExchangeIndirect => ["42", "23"],
        OpKind.Dse => ["42", "5"],
        OpKind.Isg => ["42", "6"],
        OpKind.Display =>
        [
            "42", Format == DecimalFloat.Format.Fix ? "7" : Format == DecimalFloat.Format.Sci ? "8" : "9",
            NumberCode(Arg),
        ],
        OpKind.SetFlag => ["43", "4", NumberCode(Arg)],
        OpKind.ClearFlag => ["43", "5", NumberCode(Arg)],
        OpKind.TestFlag => ["43", "6", NumberCode(Arg)],
        OpKind.Label => ["42", "21", LabelCode(Arg)],
        OpKind.Gto => ["22", LabelCode(Arg)],
        OpKind.Gsb => ["32", LabelCode(Arg)],
        OpKind.Hyperbolic => ["42", "22", Trig.Code()],
        OpKind.InverseHyperbolic => ["43", "22", Trig.Code()],
        _ => [],
    };
}
