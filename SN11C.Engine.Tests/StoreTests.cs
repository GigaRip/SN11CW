// -----------------------------------------------------------------------------
// Copyright © 2026 GigaRip LLC.
//
// Licensed under the MIT License or the Apache License, Version 2.0, at your
// option. See LICENSE-MIT and LICENSE-APACHE in the repository root.
//
// SPDX-License-Identifier: MIT OR Apache-2.0
// -----------------------------------------------------------------------------

namespace SN11C.Engine.Tests;

/// <summary>Continuous memory: what is kept between launches.</summary>
public class StoreTests
{
    private static Calculator Relaunch(Machine machine) =>
        CalculatorStore.Load(CalculatorStore.Save(machine.Calculator)) ?? new Calculator();

    private static string State(Calculator calculator) => CalculatorStore.Save(calculator);

    [Fact]
    public void NothingSavedIsNoCalculator()
    {
        Assert.Null(CalculatorStore.Load(null));
        Assert.Null(CalculatorStore.Load(""));
    }

    [Fact]
    public void AFreshCalculatorComesBackFresh()
    {
        var second = CalculatorStore.Load(State(new Calculator()));
        Assert.NotNull(second);
        Assert.Equal(State(new Calculator()), State(second));
        Assert.Equal(new Calculator().Display, second.Display);
    }

    [Fact]
    public void EverythingIsKeptBetweenLaunches()
    {
        var first = new Machine();
        // A stack, LAST X, a register, the index register, a flag, the format, the
        // angle mode, User mode, a statistic and a program.
        // Keys are named by their faces: g R/S is P/R, f SST is LBL, g GSB is RTN, f 8 is
        // SCI, g 8 is RAD, f RCL is USER, STO TAN is STO I and g 4 is SF.
        first.Press("g R/S f SST A 2 * g GSB g R/S");
        first.Press("f 8 3 g 8 f RCL 7 STO . 1 9 STO TAN g 4 1");
        first.Press("1 ENTER 2 S+ 6 ENTER 5 +");

        var second = Relaunch(first);
        Assert.Equal(State(first.Calculator), State(second));
        Assert.Equal(first.Calculator.Display, second.Display);
        Assert.Equal(4, second.Program.Count);
        Assert.Equal(DecimalFloat.FromInt(7), second.Registers[11]);
        Assert.Equal(DecimalFloat.FromInt(9), second.IndexRegister);
        Assert.True(second.Flags[1]);
        Assert.Equal(DecimalFloat.Format.Sci, second.Format);
        Assert.Equal(3, second.Places);
        Assert.Equal(Firmware.AngleMode.Radians, second.TrigMode);
        Assert.True(second.UserMode);
        Assert.Equal(DecimalFloat.FromInt(1), second.Registers[0]);
        Assert.Equal(DecimalFloat.FromInt(5), second.LastX);
        // The program still runs, once User mode is off.
        var machine = new Machine { Calculator = second };
        machine.Press("f RCL 8 f A");
        Assert.Equal(DecimalFloat.FromInt(16), machine.Calculator.X);
    }

    [Fact]
    public void EveryPartOfTheStateIsKept()
    {
        // What the keys of the other tests do not reach: each part is given a value it
        // does not start with, and all of them come back.
        var first = new Calculator
        {
            X = new DecimalFloat(true, 1_234_567_890, -12),
            Y = DecimalFloat.Largest,
            Z = new DecimalFloat(false, 1_000_000_000, -99),
            T = DecimalFloat.Pi,
            LastX = DecimalFloat.FromInt(-3),
            IndexRegister = new DecimalFloat(true, 2_000_020_000, 0),
            TrigMode = Firmware.AngleMode.Grads,
            Format = DecimalFloat.Format.Eng,
            Places = 7,
            UserMode = true,
            RandomSeed = 9_876_543_210,
            Pc = 2,
            ReturnStack = [3, 4],
            Overflowed = true,
            Entering = true,
            Entry = new NumberEntry { Mantissa = "12.5", Negative = true, Exponent = "07", ExponentNegative = true },
            LiftEnabled = false,
            Error = 2,
            PowerError = true,
            MarksSwapped = true,
        };
        for (var index = 0; index < first.Registers.Length; index++)
        {
            first.Registers[index] = new DecimalFloat(index % 2 == 1, 1_000_000_000 + (ulong)index, index - 10);
        }
        first.Flags[0] = true;
        first.Program =
        [
            Op.Label(14), Op.Digit(7), Op.Of(OpKind.Dot), Op.Of(OpKind.Eex), Op.Of(OpKind.Chs), Op.Of(OpKind.Enter),
            Op.Of(OpKind.Clx), Op.OfFn(Fn.LinearRegression), Op.Sto(Register.Direct(19)),
            Op.Sto(Register.Indirect, Arithmetic.Divide), Op.Rcl(Register.Index), Op.Of(OpKind.StoRandom),
            Op.Of(OpKind.RclSigma), Op.Of(OpKind.ExchangeIndex), Op.Of(OpKind.ExchangeIndirect), Op.Of(OpKind.Dse),
            Op.Of(OpKind.Isg), Op.Display(DecimalFloat.Format.Sci, 7), Op.SetFlag(1), Op.ClearFlag(0), Op.TestFlag(1),
            Op.Gto(null), Op.Gsb(3), Op.Hyperbolic(Trig.Tan), Op.InverseHyperbolic(Trig.Cos),
        ];

        var second = CalculatorStore.Load(State(first));
        Assert.NotNull(second);
        Assert.Equal(State(first), State(second));
        Assert.Equal(first.X, second.X);
        Assert.Equal(first.Y, second.Y);
        Assert.Equal(first.Z, second.Z);
        Assert.Equal(first.T, second.T);
        Assert.Equal(first.LastX, second.LastX);
        Assert.Equal(first.Registers, second.Registers);
        Assert.Equal(first.IndexRegister, second.IndexRegister);
        Assert.Equal(first.Flags, second.Flags);
        Assert.Equal(first.TrigMode, second.TrigMode);
        Assert.Equal(first.Format, second.Format);
        Assert.Equal(first.Places, second.Places);
        Assert.Equal(first.UserMode, second.UserMode);
        Assert.Equal(first.RandomSeed, second.RandomSeed);
        Assert.Equal(first.Program, second.Program);
        Assert.Equal(first.Pc, second.Pc);
        Assert.Equal(first.ReturnStack, second.ReturnStack);
        Assert.Equal(first.Overflowed, second.Overflowed);
        Assert.Equal(first.Entering, second.Entering);
        Assert.Equal(first.Entry.Mantissa, second.Entry.Mantissa);
        Assert.Equal(first.Entry.Negative, second.Entry.Negative);
        Assert.Equal(first.Entry.Exponent, second.Entry.Exponent);
        Assert.Equal(first.Entry.ExponentNegative, second.Entry.ExponentNegative);
        Assert.Equal(first.LiftEnabled, second.LiftEnabled);
        Assert.Equal(first.Error, second.Error);
        Assert.Equal(first.PowerError, second.PowerError);
        Assert.Equal(first.IsOn, second.IsOn);
        Assert.Equal(first.MarksSwapped, second.MarksSwapped);
        Assert.Equal(first.Display, second.Display);
    }

    [Fact]
    public void PendingReturnsAndTheCurrentLineAreKept()
    {
        var first = new Machine();
        // LBL A, GSB 1, RTN, LBL 1, R/S, RTN: stopped inside the subroutine.
        first.Press("g R/S f SST A GSB 1 g GSB f SST 1 R/S g GSB g R/S 4 f A");
        Assert.Equal(new[] { 3 }, first.Calculator.ReturnStack);

        var second = new Machine { Calculator = Relaunch(first) };
        Assert.Equal(State(first.Calculator), State(second.Calculator));
        Assert.Equal(first.Calculator.Pc, second.Calculator.Pc);
        Assert.Equal(new[] { 3 }, second.Calculator.ReturnStack);
        // R/S carries on from there, and the return is taken.
        second.Press("R/S");
        Assert.Empty(second.Calculator.ReturnStack);
        Assert.Equal(0, second.Calculator.Pc);
    }

    [Fact]
    public void ItWakesInRunModeWithNothingRunning()
    {
        var first = new Machine();
        first.Press("g R/S f SST B 1 +");
        Assert.True(first.Calculator.ProgramMode);

        var second = Relaunch(first);
        Assert.False(second.ProgramMode);
        Assert.False(second.Running);
        Assert.Equal(first.Calculator.Program, second.Program);
    }

    [Fact]
    public void WhatOnlyLastsWhileAKeyIsDownIsForgotten()
    {
        var first = new Calculator();
        // A program running, paused, with MEM held and ON half-way through the self-test.
        first.Program = [Op.Label(10), Op.OfFn(Fn.Pse), Op.Gto(10)];
        first.Running = true;
        first.Pausing = true;
        first.ProgramMode = true;
        first.Transient = Calculator.TransientDisplay.Memory;
        first.HeldAction = Calculator.HeldKey.Run;
        first.WakingWithOn = true;
        first.SelfTest = true;
        first.EntryKeys = [Key.Sto];
        first.FAfterPrefix = true;

        var second = CalculatorStore.Load(State(first));
        Assert.NotNull(second);
        Assert.False(second.Running);
        Assert.False(second.Pausing);
        Assert.False(second.ProgramMode);
        Assert.Null(second.Transient);
        Assert.Null(second.HeldAction);
        Assert.Null(second.WakingWithOn);
        Assert.Null(second.SelfTest);
        Assert.Empty(second.EntryKeys);
        Assert.Null(second.FAfterPrefix);
        Assert.Equal(first.Program, second.Program);
        Assert.Equal("0.0000", second.Display.Text);
    }

    [Fact]
    public void APrefixHalfKeyedIsForgotten()
    {
        var first = new Machine();
        first.Press("5 STO");

        // The next key is another digit of the number being keyed, not the register to
        // store it in.
        var second = new Machine { Calculator = Relaunch(first) };
        second.Press("3");
        Assert.Equal(DecimalFloat.FromInt(53), second.Calculator.X);
        Assert.Equal(DecimalFloat.Zero, second.Calculator.Registers[3]);
    }

    [Fact]
    public void SavedStateThatCannotBeReadIsNoCalculator()
    {
        Assert.Null(CalculatorStore.Load("not a calculator"));
        Assert.Null(CalculatorStore.Load("{\"Registers\":[]}"));
        Assert.Null(CalculatorStore.Load("{\"X\":\"12e400\"}"));
    }

    [Fact]
    public void DamagedStateIsNoCalculator()
    {
        var machine = new Machine();
        machine.Press("g R/S f SST A 2 * g GSB g R/S 7 STO 1");
        var sound = State(machine.Calculator);
        Assert.NotNull(CalculatorStore.Load(sound));

        // Cut short, as a save interrupted half-way would be.
        Assert.Null(CalculatorStore.Load(sound[..(sound.Length / 2)]));
        Assert.Null(CalculatorStore.Load(sound[..^1]));

        // Each of these is sound but for one part.
        string Damaged(Action<Calculator> damage)
        {
            var calculator = machine.Calculator.Clone();
            damage(calculator);
            return State(calculator);
        }
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Registers = new DecimalFloat[19])));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Registers = new DecimalFloat[66])));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Registers = null!)));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Flags = new bool[10])));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Program = null!)));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.ReturnStack = null!)));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.ReturnStack = [-1])));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Entry = null!)));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Entry.Mantissa = "1x")));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Entry.Exponent = "123")));
        Assert.Null(CalculatorStore.Load(Damaged(c =>
        {
            // A number being keyed in that has no digits.
            c.Entry = new NumberEntry();
            c.Entering = true;
        })));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.EntryKeys = null!)));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Pc = 6)));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Pc = -1)));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Places = 10)));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.TrigMode = (Firmware.AngleMode)7)));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Format = (DecimalFloat.Format)7)));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.X = new DecimalFloat(false, 12, 0))));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Registers[4] = new DecimalFloat(false, 1_000_000_000, 100))));
        // A program line that no key could have made.
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Program.Add(Op.Of(OpKind.Sst)))));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Program.Add(Op.Label(15)))));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Program.Add(Op.Gsb(-1)))));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Program.Add(Op.Digit(10)))));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Program.Add(new Op(OpKind.SetFlag)))));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Program.Add(Op.Sto(Register.Direct(20))))));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Program.Add(Op.OfFn((Fn)200)))));
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Program.Add(new Op((OpKind)200)))));
        // More lines than memory holds.
        Assert.Null(CalculatorStore.Load(Damaged(c => c.Program = [.. Enumerable.Repeat(Op.Digit(1), 204)])));
        Assert.NotNull(CalculatorStore.Load(Damaged(c => c.Program = [.. Enumerable.Repeat(Op.Digit(1), 203)])));
        // Names that are not part of the state at all.
        Assert.Null(CalculatorStore.Load(sound.Replace("\"Degrees\"", "\"Turns\"")));
    }

    [Fact]
    public void OffIsKeptToo()
    {
        var first = new Machine();
        first.Press("4 ENTER ON");
        Assert.False(first.Calculator.IsOn);

        var second = new Machine { Calculator = Relaunch(first) };
        Assert.False(second.Calculator.IsOn);
        second.Press("ON");
        Assert.True(second.Calculator.IsOn);
        Assert.Equal(DecimalFloat.FromInt(4), second.Calculator.X);
    }

    [Fact]
    public void AMemoryFullOfProgramIsKept()
    {
        var first = new Machine();
        // Lines until memory has taken every storage register and holds no more.
        first.Press("1.5 EEX 20 CHS STO TAN g R/S");
        for (var line = 0; line < 204; line++) first.Press("STO + 1");
        Assert.Equal(4, first.Calculator.Error);
        first.Press("bsp g R/S");
        Assert.Equal(Calculator.MaxLines, first.Calculator.Program.Count);
        Assert.Equal(-1, first.Calculator.HighestRegister);

        var second = Relaunch(first);
        Assert.Equal(first.Calculator.Program, second.Program);
        Assert.Equal(first.Calculator.Registers, second.Registers);
        Assert.Equal(first.Calculator.IndexRegister, second.IndexRegister);
        Assert.Equal(first.Calculator.X, second.X);
        Assert.Equal(-1, second.HighestRegister);
    }
}
