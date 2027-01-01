// -----------------------------------------------------------------------------
// Copyright © 2026 GigaRip LLC.
//
// Licensed under the MIT License or the Apache License, Version 2.0, at your
// option. See LICENSE-MIT and LICENSE-APACHE in the repository root.
//
// SPDX-License-Identifier: MIT OR Apache-2.0
// -----------------------------------------------------------------------------

namespace SN11C.Engine;

/// <summary>Executing instructions: the stack, the numeric functions, storage and flags.</summary>
public sealed partial class Calculator
{
    /// <summary>Executes one instruction, from the keyboard or as a line of a running program.</summary>
    public void Perform(Op op, bool inProgram)
    {
        switch (op.Kind)
        {
            case OpKind.Digit:
                EnterDigit(op.Arg!.Value);
                return;
            case OpKind.Dot:
                EnterPoint();
                return;
            case OpKind.Eex:
                EnterExponent();
                return;
            case OpKind.Chs when Entering:
                if (Entry.Exponent != null) Entry.ExponentNegative = !Entry.ExponentNegative;
                else if (!Entry.Value.IsZero) Entry.Negative = !Entry.Negative;
                UpdateEntry();
                return;
            case OpKind.Enter:
                EndEntry();
                Lift();
                LiftEnabled = false;
                return;
            case OpKind.Clx:
                ClearX();
                return;
        }

        EndEntry();
        switch (op.Kind)
        {
            case OpKind.Chs:
                // Changing the sign of zero does nothing at all, stack lift included.
                if (X.IsZero) return;
                X = X.Negated;
                break;
            case OpKind.Fn:
                if (Function(op.Fn, inProgram)) return;
                break;
            case OpKind.Sto:
            {
                var index = Locate(op.Register);
                if (op.Arith is { } arithmetic)
                {
                    // An answer too large for the register is Error 1, and the register keeps its number.
                    var result = ArithmeticResult(arithmetic, Read(index), X);
                    if (result.Overflow) throw new CalcError(1);
                    Write(index, result.Value);
                }
                else
                {
                    Write(index, X);
                }
                break;
            }
            case OpKind.Rcl:
                Push(Read(Locate(op.Register)));
                break;
            case OpKind.RclSigma:
            {
                DecimalFloat sumX = Statistic(1), sumY = Statistic(3);
                PushPair(sumX, sumY);
                break;
            }
            case OpKind.StoRandom:
                // The seed is the number's ten digits taken as a fraction: 12.5 gives 0.125. A
                // number below one is used as it is, to ten decimal places.
                RandomSeed = X.Exponent >= 0
                    ? X.Mantissa
                    : (X.Exponent < -10 ? 0 : X.Mantissa / (ulong)DecimalFloat.Pow10(-X.Exponent - 1));
                break;
            case OpKind.ExchangeIndex:
                (X, IndexRegister) = (IndexRegister, X);
                break;
            case OpKind.ExchangeIndirect:
            {
                var index = Locate(Register.Indirect);
                var stored = Read(index);
                Write(index, X);
                X = stored;
                break;
            }
            case OpKind.Dse:
                if (Count(-1)) SkipLine(inProgram);
                break;
            case OpKind.Isg:
                if (Count(1)) SkipLine(inProgram);
                break;
            case OpKind.Display:
                Format = op.Format;
                Places = op.Arg!.Value;
                break;
            case OpKind.SetFlag:
                CheckFlag(op.Arg!.Value);
                Flags[op.Arg!.Value] = true;
                break;
            case OpKind.ClearFlag:
                CheckFlag(op.Arg!.Value);
                Flags[op.Arg!.Value] = false;
                break;
            case OpKind.TestFlag:
                CheckFlag(op.Arg!.Value);
                if (!Flags[op.Arg!.Value]) SkipLine(inProgram);
                break;
            case OpKind.Label:
                break;
            case OpKind.Gto:
                Pc = Target(op.Arg);
                break;
            case OpKind.Gsb:
            {
                var line = Target(op.Arg);
                if (!(ReturnStack.Count < MaxReturns))
                {
                    // A call one too deep has enabled stack lift by the time it fails.
                    EnableLift();
                    throw new CalcError(5);
                }
                ReturnStack.Add(Pc);
                Pc = line;
                break;
            }
            case OpKind.Hyperbolic:
                switch (op.Trig)
                {
                    case Trig.Sin:
                        Unary(Taken(Firmware.RealSinh(X)));
                        break;
                    case Trig.Cos:
                        Unary(Taken(Firmware.RealCosh(X)));
                        break;
                    default:
                        Unary(Taken(Firmware.RealTanh(X)));
                        break;
                }
                break;
            case OpKind.InverseHyperbolic:
                switch (op.Trig)
                {
                    case Trig.Sin:
                        Unary(Taken(Firmware.RealAsinh(X)));
                        break;
                    case Trig.Cos:
                        Unary(Taken(Firmware.RealAcosh(X)));
                        break;
                    default:
                        Unary(Taken(Firmware.RealAtanh(X)));
                        break;
                }
                break;
        }
        if (!op.IsNeutral) EnableLift();
    }

    /// <summary>
    /// Executes a function that takes no further keys. Returns true if it has already
    /// settled stack lift itself.
    /// </summary>
    private bool Function(Fn fn, bool inProgram)
    {
        var mode = TrigMode;
        switch (fn)
        {
            // Stack.
            case Fn.RollDown:
                (X, Y, Z, T) = (Y, Z, T, X);
                break;
            case Fn.RollUp:
                (X, Y, Z, T) = (T, X, Y, Z);
                break;
            case Fn.Swap:
                (X, Y) = (Y, X);
                break;
            case Fn.LastX:
                Push(LastX);
                break;
            case Fn.Pi:
                Push(DecimalFloat.Pi);
                break;

            // Arithmetic.
            case Fn.Add:
                Binary(Combine(Arithmetic.Add, Y, X));
                break;
            case Fn.Subtract:
                Binary(Combine(Arithmetic.Subtract, Y, X));
                break;
            case Fn.Multiply:
                Binary(Combine(Arithmetic.Multiply, Y, X));
                break;
            case Fn.Divide:
                Binary(Combine(Arithmetic.Divide, Y, X));
                break;

            // One-number functions.
            case Fn.Sqrt:
                Unary(Taken(Firmware.RealSqrt(X)));
                break;
            case Fn.Square:
                Unary(Taken(Firmware.RealSquare(X)));
                break;
            case Fn.Reciprocal:
                Unary(Taken(Firmware.RealReciprocal(X)));
                break;
            case Fn.Exp:
                Unary(Taken(Firmware.RealExp(X)));
                break;
            case Fn.Ln:
                Unary(Taken(Firmware.RealLn(X)));
                break;
            case Fn.TenX:
                Unary(Taken(Firmware.RealTenToX(X)));
                break;
            case Fn.Log:
                Unary(Taken(Firmware.RealLog(X)));
                break;
            case Fn.Abs:
                Unary(X.Magnitude);
                break;
            case Fn.Int:
                Unary(X.IntegerPart);
                break;
            case Fn.Frac:
                Unary(X.FractionalPart);
                break;
            case Fn.Round:
                Unary(RoundedToDisplay(X));
                break;
            case Fn.Factorial:
                Unary(Taken(Firmware.RealFactorial(X)));
                break;
            case Fn.Sin:
                Unary(Taken(Firmware.RealSin(X, mode)));
                break;
            case Fn.Cos:
                Unary(Taken(Firmware.RealCos(X, mode)));
                break;
            case Fn.Tan:
                Unary(Taken(Firmware.RealTan(X, mode)));
                break;
            case Fn.Asin:
                Unary(Taken(Firmware.RealAsin(X, mode)));
                break;
            case Fn.Acos:
                Unary(Taken(Firmware.RealAcos(X, mode)));
                break;
            case Fn.Atan:
                Unary(Taken(Firmware.RealAtan(X, mode)));
                break;
            case Fn.ToHMS:
                Unary(Taken(Firmware.RealToHMS(X)));
                break;
            case Fn.ToHours:
                Unary(Taken(Firmware.RealToHours(X)));
                break;
            case Fn.ToRadians:
                Unary(Taken(Firmware.RealToRadians(X)));
                break;
            case Fn.ToDegrees:
                Unary(Taken(Firmware.RealToDegrees(X)));
                break;

            // Two-number functions.
            case Fn.Power:
                Binary(Taken(Firmware.RealPower(Y, X)));
                break;
            case Fn.Percent:
                Unary(Taken(Firmware.RealPercent(Y, X)));
                break;
            case Fn.DeltaPercent:
                Unary(Taken(Firmware.RealPercentChange(Y, X)));
                break;
            case Fn.ToPolar:
            {
                var result = Firmware.RealToPolar(X, Y, mode);
                SetPair(Taken(result), result.Second ?? DecimalFloat.Zero);
                break;
            }
            case Fn.ToRectangular:
            {
                var result = Firmware.RealToRectangular(X, Y, mode);
                SetPair(Taken(result), result.Second ?? DecimalFloat.Zero);
                break;
            }
            case Fn.Permutations:
                Binary(Taken(Firmware.RealPermutations(Y, X)));
                break;
            case Fn.Combinations:
                Binary(Taken(Firmware.RealCombinations(Y, X)));
                break;

            // Modes.
            case Fn.Deg:
                TrigMode = Firmware.AngleMode.Degrees;
                break;
            case Fn.Rad:
                TrigMode = Firmware.AngleMode.Radians;
                break;
            case Fn.Grad:
                TrigMode = Firmware.AngleMode.Grads;
                break;

            // Statistics.
            case Fn.SigmaPlus:
            case Fn.SigmaMinus:
                Accumulate(removing: fn == Fn.SigmaMinus);
                return true;
            case Fn.Mean:
            {
                var n = new Extended(Statistic(0));
                if (n.IsZero) throw new CalcError(2);
                // An answer for X past the largest number halts a program; one for Y does not.
                var meanX = Checked((new Extended(Statistic(1)) / n).Result);
                var meanY = (new Extended(Statistic(3)) / n).Result.Value;
                PushPair(meanX, meanY);
                break;
            }
            case Fn.StandardDeviation:
            {
                var sums = Sums();
                var fewer = sums.N - new Extended(DecimalFloat.One);
                if (sums.N.IsZero || fewer.IsZero) throw new CalcError(2);
                // Divided by n and then by n - 1, which is not always what dividing by their
                // product gives in the last digit.
                Extended varianceX = sums.M / sums.N / fewer, varianceY = sums.NN / sums.N / fewer;
                if (varianceX.Negative || varianceY.Negative) throw new CalcError(2);
                PushPair(Checked(varianceX.SquareRoot.Result), varianceY.SquareRoot.Result.Value);
                break;
            }
            case Fn.LinearRegression:
            {
                var sums = Sums();
                if (sums.M.IsZero) throw new CalcError(2);
                var slope = (sums.P / sums.M).Result.Value;
                // The slope is in place in Y before the intercept is worked out, so an error
                // there leaves the stack lifted with the slope in it.
                var held = X;
                var lifting = LiftEnabled;
                PushPair(held, slope);
                if (sums.N.IsZero)
                {
                    LiftEnabled = lifting;
                    throw new CalcError(2);
                }
                var above = sums.M * sums.SumY;
                var below = sums.P * sums.SumX;
                // Divided by M and then by n, as the estimate is.
                var intercept = (above - below) / sums.M / sums.N;
                X = Checked(intercept.Result);
                break;
            }
            case Fn.YHat:
            {
                var value = new Extended(X);
                var sums = Sums();
                var product = sums.M * sums.NN;
                if (sums.N.IsZero || sums.M.IsZero || product.IsZero || product.Negative) throw new CalcError(2);
                var estimate = (sums.M * sums.SumY + sums.P * (sums.N * value - sums.SumX)) / sums.M / sums.N;
                var correlation = sums.P / product.SquareRoot;
                // The estimate replaces X, and the correlation coefficient goes in above it.
                LastX = X;
                T = Z;
                Z = Y;
                Y = correlation.Result.Value;
                X = Checked(estimate.Result);
                break;
            }
            case Fn.ClearSigma:
                CheckRegister(5);
                for (var index = 0; index <= 5; index++) Registers[index] = DecimalFloat.Zero;
                X = DecimalFloat.Zero;
                Y = DecimalFloat.Zero;
                Z = DecimalFloat.Zero;
                T = DecimalFloat.Zero;
                break;
            case Fn.ClearReg:
                Registers = new DecimalFloat[Registers.Length];
                IndexRegister = DecimalFloat.Zero;
                break;
            case Fn.Random:
                // The generator has the full period of 10¹⁰ whatever the seed.
                RandomSeed = (ulong)(((UInt128)RandomSeed * 1_574_352_261u + 1_017_980_433u) % 10_000_000_000ul);
                Push(DecimalFloat.Make(false, RandomSeed, -10).Value);
                break;

            // Tests. A test that fails skips the next line of a running program.
            case Fn.XLessEqualY:
                Skip(unless: DecimalFloat.Compare(X, Y) <= 0, inProgram);
                break;
            case Fn.XGreaterY:
                Skip(unless: DecimalFloat.Compare(X, Y) > 0, inProgram);
                break;
            case Fn.XNotEqualY:
                Skip(unless: X != Y, inProgram);
                break;
            case Fn.XEqualY:
                Skip(unless: X == Y, inProgram);
                break;
            case Fn.XLessZero:
                Skip(unless: X.Sign < 0, inProgram);
                break;
            case Fn.XGreaterZero:
                Skip(unless: X.Sign > 0, inProgram);
                break;
            case Fn.XNotEqualZero:
                Skip(unless: !X.IsZero, inProgram);
                break;
            case Fn.XEqualZero:
                Skip(unless: X.IsZero, inProgram);
                break;

            // Program control.
            case Fn.RunStop:
                if (inProgram) Running = false;
                break;
            case Fn.Pse:
                if (inProgram) Pausing = true;
                break;
            case Fn.Rtn:
                if (inProgram) ReturnFromSubroutine();
                else ResetProgramPosition();
                break;
        }
        return false;
    }

    private void Skip(bool unless, bool inProgram)
    {
        if (!unless) SkipLine(inProgram);
    }

    /// <summary>
    /// Passes over the next line, as a test that fails does, from the keyboard as in a
    /// program. The end of memory counts as a line: a skip from the last line stops there,
    /// and a skip of the end of memory itself carries on from line 001.
    /// </summary>
    private void SkipLine(bool inProgram)
    {
        if (Pc == 0 || Pc > Program.Count)
        {
            Pc = Program.Count == 0 ? 0 : 1;
        }
        else
        {
            Pc += 1;
            if (!inProgram && Pc > Program.Count) Pc = 0;
        }
    }

    /// <summary>Takes an answer from the firmware's arithmetic: an error stops the function.</summary>
    private DecimalFloat Taken(Firmware.RealResult result)
    {
        if (result.Error is { } code) throw new CalcError(code);
        if (result.Overflow) Overflowed = true;
        return result.Value;
    }

    /// <summary>RND: the number as the display shows it.</summary>
    private DecimalFloat RoundedToDisplay(DecimalFloat value)
    {
        switch (Format)
        {
            case DecimalFloat.Format.Fix:
                // Rounded to the decimal places of FIX even where the display has gone over to
                // scientific notation: a large number is left alone, and a small one becomes zero.
                return value.RoundedToDecimalPlaces(Places);
            default:
                return value.RoundedToSignificantDigits(Places + 1);
        }
    }

    /// <summary>One arithmetic operation in exact decimal.</summary>
    private static (DecimalFloat Value, bool Overflow) ArithmeticResult(Arithmetic operation, DecimalFloat a, DecimalFloat b)
    {
        switch (operation)
        {
            case Arithmetic.Add: return DecimalFloat.Add(a, b);
            case Arithmetic.Subtract: return DecimalFloat.Subtract(a, b);
            case Arithmetic.Multiply: return DecimalFloat.Multiply(a, b);
            default:
                if (DecimalFloat.Divide(a, b) is not { } result) throw new CalcError(0);
                return result;
        }
    }

    private DecimalFloat Combine(Arithmetic operation, DecimalFloat a, DecimalFloat b) =>
        Checked(ArithmeticResult(operation, a, b));

    /// <summary>Stores a pair of results in X and Y.</summary>
    private void SetPair(DecimalFloat first, DecimalFloat second)
    {
        LastX = X;
        X = first;
        Y = second;
    }

    // ---- Statistics ----

    private DecimalFloat Statistic(int index)
    {
        CheckRegister(5);
        return Registers[index];
    }

    /// <summary>
    /// The sums in R0 to R5 and the combinations of them the formulas use.
    /// They are worked out to thirteen digits from the ten-digit sums.
    /// </summary>
    private (Extended N, Extended SumX, Extended SumY, Extended M, Extended NN, Extended P) Sums()
    {
        Extended n = new(Statistic(0)), sumX = new(Statistic(1)), sumX2 = new(Statistic(2));
        Extended sumY = new(Statistic(3)), sumY2 = new(Statistic(4)), sumXY = new(Statistic(5));
        return (n, sumX, sumY, n * sumX2 - sumX * sumX, n * sumY2 - sumY * sumY, n * sumXY - sumX * sumY);
    }

    /// <summary>Σ+ and Σ−: adds the point in X and Y to the sums, or takes it out, and shows n.</summary>
    private void Accumulate(bool removing)
    {
        CheckRegister(5);
        // Each product goes into its sum with thirteen digits, and the sum is then rounded to ten.
        Extended ea = new(X), eb = new(Y);
        Extended[] terms = [new Extended(DecimalFloat.One), ea, ea * ea, eb, eb * eb, ea * eb];
        for (var offset = 0; offset < terms.Length; offset++)
        {
            var current = new Extended(Registers[offset]);
            var term = terms[offset];
            Registers[offset] = (removing ? current - term : current + term).Result.Value;
        }
        LastX = X;
        X = Registers[0];
        LiftEnabled = false;
    }

    /// <summary>Two results placed in X and Y, lifting the stack for each as stack lift allows.</summary>
    private void PushPair(DecimalFloat first, DecimalFloat second)
    {
        Push(second);
        LiftEnabled = true;
        Push(first);
    }

    // ---- Flags ----

    private void CheckFlag(int flag)
    {
        if (!(flag < Flags.Length)) throw new CalcError(6);
    }

    // ---- Storage registers ----

    /// <summary>Error 3 if the storage register has been taken for program lines.</summary>
    public void CheckRegister(long index)
    {
        if (!(index >= 0 && index <= HighestRegister)) throw new CalcError(3);
    }

    /// <summary>The Index register's own number among the registers it can point to.</summary>
    private const int IndexItself = 20;

    /// <summary>Where an instruction's register is: 0 to 19 for a storage register, 20 for the Index register.</summary>
    private int Locate(Register register)
    {
        switch (register.Kind)
        {
            case RegisterKind.Direct:
                CheckRegister(register.Number);
                return register.Number;
            case RegisterKind.Index:
                return IndexItself;
            default:
            {
                if (IndexRegister.IntegerMagnitude is not { } number) throw new CalcError(3);
                if (number == IndexItself) return IndexItself;
                CheckRegister(number);
                if (!(number < Registers.Length)) throw new CalcError(3);
                return (int)number;
            }
        }
    }

    private DecimalFloat Read(int index) => index == IndexItself ? IndexRegister : Registers[index];

    private void Write(int index, DecimalFloat value)
    {
        if (index == IndexItself) IndexRegister = value;
        else Registers[index] = value;
    }

    /// <summary>
    /// DSE and ISG: steps the counter nnnnn.xxxyy in the Index register by yy and reports
    /// whether the loop is over.
    /// </summary>
    private bool Count(int direction)
    {
        var control = IndexRegister;
        // The fraction keeps nine decimal places, cut off and not rounded.
        var fraction = control.Magnitude.FractionalPart;
        if (fraction.Exponent < 0)
        {
            var unit = -fraction.Exponent >= 10 ? 0 : (ulong)DecimalFloat.Pow10(-fraction.Exponent);
            var kept = unit == 0 ? 0 : fraction.Mantissa / unit * unit;
            fraction = kept == 0 ? DecimalFloat.Zero : new DecimalFloat(false, kept, fraction.Exponent);
        }
        var digits = (long)(fraction.ToDD() * new DD(100_000)).Truncated.Hi;
        var goal = digits / 100;
        var stepSize = digits % 100 == 0 ? 1 : digits % 100;
        // A number too large to count with is left as it is, and tested as it stands.
        if (control.IntegerValue is not { } counter) return direction > 0 ? !control.Negative : control.Negative;
        var next = counter + direction * stepSize;
        var whole = DecimalFloat.FromInt(next);
        IndexRegister = next < 0 ? DecimalFloat.Subtract(whole, fraction).Value : DecimalFloat.Add(whole, fraction).Value;
        return direction > 0 ? next > goal : next <= goal;
    }
}
