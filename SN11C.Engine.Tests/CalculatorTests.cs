// -----------------------------------------------------------------------------
// Copyright © 2026 GigaRip LLC.
//
// Licensed under the MIT License or the Apache License, Version 2.0, at your
// option. See LICENSE-MIT and LICENSE-APACHE in the repository root.
//
// SPDX-License-Identifier: MIT OR Apache-2.0
// -----------------------------------------------------------------------------

namespace SN11C.Engine.Tests;

/// <summary>
/// Drives the calculator by key names, as the handbook's examples are written.
///
/// A key is named by what is printed on its face, and a shifted function by the shift
/// followed by that face, so <c>g sqrt</c> is x². A run of digits, such as <c>123.4</c>, is keyed
/// one key at a time. <c>Rdn</c> is R↓, <c>x&lt;&gt;y</c> the exchange key, <c>bsp</c> is ← and <c>S+</c> is Σ+.
/// The five keys with letters can be named by them: <c>f A</c>.
/// </summary>
public sealed class Machine
{
    public Calculator Calculator = new();

    private static readonly Dictionary<string, Key> Names = new()
    {
        ["0"] = Key.D0, ["1"] = Key.D1, ["2"] = Key.D2, ["3"] = Key.D3, ["4"] = Key.D4,
        ["5"] = Key.D5, ["6"] = Key.D6, ["7"] = Key.D7, ["8"] = Key.D8, ["9"] = Key.D9,
        ["."] = Key.Dot, ["ENTER"] = Key.Enter, ["+"] = Key.Add, ["-"] = Key.Subtract,
        ["*"] = Key.Multiply, ["/"] = Key.Divide, ["f"] = Key.ShiftF, ["g"] = Key.ShiftG,
        ["STO"] = Key.Sto, ["RCL"] = Key.Rcl, ["CHS"] = Key.Chs, ["EEX"] = Key.Eex,
        ["sqrt"] = Key.Sqrt, ["ex"] = Key.Ex, ["10x"] = Key.Tenx, ["yx"] = Key.Yx, ["1/x"] = Key.Inv,
        ["SST"] = Key.Sst, ["GTO"] = Key.Gto, ["SIN"] = Key.Sin, ["COS"] = Key.Cos, ["TAN"] = Key.Tan,
        ["R/S"] = Key.Rs, ["GSB"] = Key.Gsb, ["Rdn"] = Key.RollDown, ["x<>y"] = Key.Swap,
        ["bsp"] = Key.Bsp, ["S+"] = Key.SigmaPlus, ["ON"] = Key.On,
        ["A"] = Key.Sqrt, ["B"] = Key.Ex, ["C"] = Key.Tenx, ["D"] = Key.Yx, ["E"] = Key.Inv,
    };

    public static List<Key> Keys(string text)
    {
        var keys = new List<Key>();
        foreach (var token in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Names.TryGetValue(token, out var key)) keys.Add(key);
            else keys.AddRange(token.Select(character => Names[character.ToString()]));
        }
        return keys;
    }

    /// <summary>Presses the keys, running any program they start to its end, and returns the display.</summary>
    public string Press(string text)
    {
        foreach (var key in Keys(text))
        {
            Calculator.Press(key);
            Finish();
        }
        return Display;
    }

    public void Finish()
    {
        var steps = 0;
        while ((Calculator.Running || Calculator.Pausing) && steps < 2_000_000)
        {
            if (Calculator.Pausing)
            {
                Calculator.Pausing = false;
                Calculator.Running = true;
            }
            Calculator.Step();
            steps += 1;
        }
    }

    /// <summary>What the display shows while the last of the keys is held down.</summary>
    public string Hold(string text)
    {
        var keys = Keys(text);
        if (keys.Count == 0) return Display;
        foreach (var key in keys.Take(keys.Count - 1)) Calculator.Press(key);
        Calculator.KeyDown(keys[^1]);
        var shown = Display;
        Calculator.KeyUp();
        Finish();
        return shown;
    }

    public string Display => Calculator.Display.Text;
}

public class ArithmeticTests
{
    [Fact]
    public void StackArithmetic()
    {
        var m = new Machine();
        Assert.Equal("3.0000", m.Press("1 ENTER 2 +"));
        Assert.Equal("5.5000", m.Press("9 ENTER 17 + 4 - 4 /"));
        Assert.Equal("1.4142", m.Press("2 sqrt"));
        Assert.Equal("2.0000", m.Press("g ENTER"));
        Assert.Equal("3.0000", m.Press("1 ENTER 2 ENTER 3 ENTER 4 Rdn"));
        Assert.Equal("3.0000", m.Press("g Rdn x<>y"));
    }

    [Fact]
    public void NumberFunctions()
    {
        var m = new Machine();
        Assert.Equal("40,320.0000", m.Press("8 f 0"));
        Assert.Equal("52.3428", m.Press("4.5 f 0"));
        Assert.Equal("50.0000", m.Press("200 ENTER 25 g yx"));
        Assert.Equal("-10.4061", m.Press("15.76 ENTER 14.12 g 1/x"));
        Assert.Equal("270,725.0000", m.Press("52 ENTER 4 g 1"));
        Assert.Equal("6,497,400.000", m.Press("52 ENTER 4 f 1"));
        Assert.Equal("123.0000", m.Press("123.4567 g STO"));
        Assert.Equal("0.4567", m.Press("123.4567 f STO"));
        Assert.Equal("12.3000", m.Press("12.3 CHS g CHS"));
        Assert.Equal("1.2400", m.Press("f 7 2 1.2351 g x<>y f 7 4"));
    }

    [Fact]
    public void TimeAndAngleConversions()
    {
        var m = new Machine();
        Assert.Equal("1.5000", m.Press("1.3 g 2"));
        Assert.Equal("1.3000", m.Press("f 2"));
        Assert.Equal("29.8858", m.Press("5 ENTER 30 f EEX"));
        Assert.Equal("30.0000", m.Press("g EEX"));
        Assert.Equal("3.1416", m.Press("180 f 3"));
        Assert.Equal("180.0000", m.Press("g 3"));
    }

    [Fact]
    public void Trigonometry()
    {
        var m = new Machine();
        Assert.Equal("0.7071", m.Press("45 SIN"));
        Assert.Equal("0.5000", m.Press("30 SIN"));
        Assert.Equal("30.0000", m.Press("g SIN"));
        Assert.Equal("0.0000", m.Press("90 COS"));
        Assert.Equal("0.0000", m.Press("180 SIN"));
        // Radians reduce by the calculator's own 13-digit π.
        m.Press("g 8");
        Assert.True(m.Calculator.Display.Rad);
        Assert.Equal("-4.1000  -10", m.Press("f CHS SIN"));
        m.Press("g 9");
        Assert.True(m.Calculator.Display.Grad);
        Assert.Equal("1.0000", m.Press("100 SIN"));
        m.Press("g 7");
        Assert.Equal("1.1752", m.Press("1 f GTO SIN"));
        Assert.Equal("1.0000", m.Press("g GTO SIN"));
    }

    [Fact]
    public void LogarithmsAndPowers()
    {
        var m = new Machine();
        Assert.Equal("2.7183", m.Press("1 ex"));
        Assert.Equal("1.0000", m.Press("g ex"));
        Assert.Equal("1,000.0000", m.Press("3 10x"));
        Assert.Equal("3.0000", m.Press("g 10x"));
        Assert.Equal("1,024.0000", m.Press("2 ENTER 10 yx"));
        Assert.Equal("-8.0000", m.Press("2 CHS ENTER 3 yx"));
        Assert.Equal("0.2500", m.Press("4 1/x"));
        Assert.Equal("144.0000", m.Press("12 g sqrt"));
    }

    [Fact]
    public void Errors()
    {
        var m = new Machine();
        Assert.Equal("Error 0", m.Press("1 ENTER 0 /"));
        // Any key clears the message and leaves the stack as it was.
        Assert.Equal("0.0000", m.Press("bsp"));
        Assert.Equal("Error 0", m.Press("1 CHS sqrt"));
        m.Press("bsp");
        Assert.Equal("5", m.Press("STO 2 5"));
        // CHS does nothing to a zero being keyed in.
        Assert.Equal("0", m.Press("RCL 7 0 CHS"));
    }

    [Fact]
    public void OverflowShowsTheLargestNumber()
    {
        var m = new Machine();
        Assert.Equal("9.999999 99", m.Press("1 EEX 99 ENTER 10 *"));
        Assert.Equal("-9.999999 99", m.Press("CHS 10 *"));
        // The next key acts as usual: nothing blinks and nothing needs clearing.
        Assert.Equal("-5.0000   99", m.Press("2 /"));
    }

    [Fact]
    public void ANumberKeyedInTooSmallIsZero()
    {
        var m = new Machine();
        Assert.Equal("0.0000", m.Press(".017 EEX 99 CHS"));
        Assert.Equal("5.0000", m.Press("5 ENTER"));
    }

    [Fact]
    public void FunctionsGiveTheFirmwaresLastDigits()
    {
        var m = new Machine();
        // The real machine works to thirteen digits, and is now and then one out in the tenth.
        Assert.Equal("0.781298118", m.Press("f 7 9 g 8 .71 g COS"));
        m.Press("f bsp");
        Assert.Equal(new DecimalFloat(false, 7_812_981_175, -1), m.Calculator.X);
        Assert.Equal("4.946420426", m.Press("g 7 78.570766 TAN"));
        // A third of an hour is twenty minutes, not nineteen minutes and sixty seconds.
        Assert.Equal("0.2000", m.Press("f 7 4 3 1/x f 2"));
    }
}

public class DisplayTests
{
    [Fact]
    public void Formats()
    {
        var m = new Machine();
        Assert.Equal("123.4568", m.Press("123.4567895 f 7 4"));
        Assert.Equal("1.23     02", m.Press("f 8 2"));
        Assert.Equal("123.     00", m.Press("f 9 2"));
        Assert.Equal("1.234567 02", m.Press("f 8 8"));
        Assert.Equal("123.4567895", m.Press("f 7 9"));
        Assert.Equal("0.3333", m.Press("f 7 4 1 ENTER 3 /"));
        Assert.Equal("12.35    03", m.Press("12345 f 9 3"));
    }

    [Fact]
    public void DigitEntry()
    {
        var m = new Machine();
        Assert.Equal("1,234,567", m.Press("1234567"));
        Assert.Equal("12,345", m.Press("bsp bsp"));
        Assert.Equal("-12,345", m.Press("CHS"));
        Assert.Equal("-12,345.5", m.Press(". 5"));
        Assert.Equal("-12,345.5000", m.Press("ENTER"));
        Assert.Equal("1      -05", m.Press("EEX 5 CHS"));
        Assert.Equal("1.0000  -05", m.Press("ENTER"));
    }

    [Fact]
    public void MantissaAndMemory()
    {
        var m = new Machine();
        Assert.Equal("3141592654", m.Hold("f CHS f bsp"));
        Assert.Equal("3.1416", m.Display);
        Assert.Equal("P-63  r- .9", m.Hold("g RCL"));
    }

    [Fact]
    public void PrefixAnnunciators()
    {
        var m = new Machine();
        m.Press("f");
        Assert.True(m.Calculator.Display.F);
        m.Press("g");
        Assert.True(m.Calculator.Display.G && !m.Calculator.Display.F);
        m.Press("f RCL");
        Assert.True(m.Calculator.Display.User);
    }

    [Fact]
    public void PointAndCommaExchange()
    {
        var m = new Machine();
        m.Press("1234.5 ENTER");
        m.Calculator.KeyDown(Key.On);
        m.Calculator.KeyUp();
        m.Calculator.KeyDown(Key.On);
        m.Calculator.KeyDown(Key.Dot);
        m.Calculator.KeyUp();
        Assert.Equal("1.234,5000", m.Display);
    }

    [Fact]
    public void ResettingContinuousMemory()
    {
        var m = new Machine();
        m.Press("5 STO 1 ON");
        m.Calculator.KeyDown(Key.On);
        m.Calculator.KeyDown(Key.Subtract);
        m.Calculator.KeyUp();
        Assert.Equal("Pr Error", m.Display);
        Assert.Equal("0.0000", m.Press("bsp"));
        Assert.Equal("0.0000", m.Press("RCL 1"));
    }
}

public class StorageTests
{
    [Fact]
    public void RegistersAndArithmetic()
    {
        var m = new Machine();
        Assert.Equal("8.0000", m.Press("5 STO 1 3 STO + 1 RCL 1"));
        Assert.Equal("7.0000", m.Press("7 STO . 5 RCL . 5"));
        Assert.Equal("4.0000", m.Press("2 STO / 1 RCL 1"));
        Assert.Equal("11.0000", m.Press("3 STO * 1 1 STO - 1 RCL 1"));
    }

    [Fact]
    public void ArithmeticThatOverflowsARegisterIsAnError()
    {
        var m = new Machine();
        Assert.Equal("Error 1", m.Press("9 EEX 99 STO 1 STO + 1"));
        // The register keeps the number it had.
        Assert.Equal("9.0000   99", m.Press("bsp RCL 1"));
    }

    [Fact]
    public void IndexRegister()
    {
        var m = new Machine();
        m.Press("7 STO TAN 42 STO COS");
        Assert.Equal("42.0000", m.Press("RCL 7"));
        Assert.Equal("7.0000", m.Press("RCL TAN"));
        Assert.Equal("43.0000", m.Press("1 STO + COS RCL COS"));
        // x≷I and x≷(i).
        Assert.Equal("7.0000", m.Press("99 f 4"));
        Assert.Equal("99.0000", m.Press("RCL TAN"));
        Assert.Equal("Error 3", m.Press("RCL COS"));
        Assert.Equal("43.0000", m.Press("bsp 7 STO TAN 5 f SIN"));
        Assert.Equal("5.0000", m.Press("RCL 7"));
        // R.0 to R.9 are 10 to 19, and 20 is the Index register itself.
        Assert.Equal("8.0000", m.Press("15 STO TAN 8 STO COS RCL . 5"));
        Assert.Equal("6.0000", m.Press("20 STO TAN 6 STO COS RCL TAN"));
    }

    [Fact]
    public void ProgramsTakeRegistersFromTheTop()
    {
        var m = new Machine();
        m.Press("9 STO . 9 8 STO . 8 g R/S");
        for (var count = 0; count < 63; count++) m.Press("1");
        Assert.Equal("P-00  r- .9", m.Hold("g RCL"));
        m.Press("1");
        Assert.Equal("P-06  r- .8", m.Hold("g RCL"));
        m.Press("g R/S");
        Assert.Equal("8.0000", m.Press("RCL . 8"));
        Assert.Equal("Error 3", m.Press("RCL . 9"));
    }

    [Fact]
    public void Statistics()
    {
        var m = new Machine();
        m.Press("f GSB");
        Assert.Equal("5.0000", m.Press("4.63 ENTER 0 S+ 4.78 ENTER 20 S+ 6.61 ENTER 40 S+ 7.21 ENTER 60 S+ 7.78 ENTER 80 S+"));
        Assert.Equal("40.0000", m.Press("g 0"));
        Assert.Equal("6.2020", m.Press("x<>y"));
        Assert.Equal("31.6228", m.Press("g ."));
        Assert.Equal("4.4560", m.Press("f S+"));
        Assert.Equal("0.0437", m.Press("x<>y"));
        Assert.Equal("7.5115", m.Press("70 f ."));
        Assert.Equal("0.9661", m.Press("x<>y"));
        Assert.Equal("200.0000", m.Press("RCL S+"));
        // The sums are in R0 to R5.
        Assert.Equal("5.0000", m.Press("RCL 0"));
        Assert.Equal("12,000.0000", m.Press("RCL 2"));
        Assert.Equal("4.0000", m.Press("7.78 ENTER 80 g S+"));
        Assert.Equal("Error 2", m.Press("f GSB g 0"));
    }

    [Fact]
    public void StatisticsUseThirteenDigits()
    {
        var m = new Machine();
        // One point gives a regression line only because of rounding in the sums.
        m.Press("f GSB 2 ENTER 745.5256 S+");
        Assert.Equal("2.0000", m.Press("f S+"));
    }

    [Fact]
    public void AFailedRegressionLeavesTheSlopeInTheStack()
    {
        var m = new Machine();
        // Taking a second point out leaves n at zero with sums that are not.
        m.Press("f GSB 3 ENTER 7 S+ 1 ENTER 9 g S+");
        Assert.Equal("Error 2", m.Press("f S+"));
        Assert.Equal("-1.0000", m.Press("bsp x<>y"));
    }

    [Fact]
    public void TheStatisticsDivideInTheOriginalsOrder()
    {
        var m = new Machine();
        // Sums on which dividing by n and n - 1 in turn, and not by their product, shows in
        // the last digit of the standard deviation of y.
        m.Press("4 STO 0 35801.00607 CHS STO 1 1.283216425 EEX 9 STO 2");
        m.Press("7617.49838 CHS STO 3 1.041954917 EEX 10 STO 4 2.720196419 EEX 9 STO 5");
        m.Press("g . x<>y");
        Assert.Equal("5889267809", m.Hold("f bsp"));
        // And on which the intercept is divided by M and then by n.
        m.Press("4 STO 0 16139.35952 STO 1 1.319401614 EEX 8 STO 2");
        m.Press("4.560048367 EEX 8 STO 3 2.079386318 EEX 17 STO 4 3.239649079 EEX 12 STO 5");
        m.Press("f S+");
        Assert.Equal("2948009520", m.Hold("f bsp"));
    }

    [Fact]
    public void TheCorrelationCoefficientUsesTheOriginalsSquareRoot()
    {
        var m = new Machine();
        // The original's root of M times N is one off the true root in its last digit here,
        // which shows in the last digit of r.
        m.Press("4 STO 0 6.975844011 EEX 8 STO 1 4.865232708 EEX 17 STO 2");
        m.Press("8518707.386 STO 3 7.256717634 EEX 13 STO 4 5.941853214 EEX 15 STO 5");
        m.Press("7 f . x<>y");
        Assert.Equal("9999999951", m.Hold("f bsp"));
    }

    [Fact]
    public void TheRootOfAVeryLargeProductComesOutSmall()
    {
        var m = new Machine();
        // Two points near the top of the range. The product under the correlation
        // coefficient's square root passes 10 to the 250th, where the original's root comes
        // out two hundred powers of ten too small, so r overflows where it should be -1.
        m.Press("f GSB 1 EEX 60 ENTER 1 EEX 65 S+ 2 EEX 60 ENTER 3 EEX 65 S+ 1 f .");
        Assert.Equal("-9.999999 99", m.Press("x<>y"));
    }

    [Fact]
    public void RandomNumbers()
    {
        var m = new Machine();
        m.Press(".5 STO f ENTER");
        Assert.Equal("0.6018", m.Press("f ENTER"));
        Assert.Equal("0.2365", m.Press("f ENTER"));
        m.Press(".5 STO ENTER");
        Assert.Equal("0.6018", m.Press("f ENTER"));
    }

    [Fact]
    public void FlagsZeroAndOneOnly()
    {
        var m = new Machine();
        Assert.Equal("Error 6", m.Press("g 4 2"));
        Assert.Equal("0.0000", m.Press("bsp g 4 1 g 6 1"));
    }

    [Fact]
    public void PrefixKeys()
    {
        var m = new Machine();
        // STO f 4 is f 4, the exchange with the Index register, and not STO 4.
        m.Press("7 STO TAN 9");
        Assert.Equal("7.0000", m.Press("STO f 4"));
        Assert.Equal("0.0000", m.Press("RCL 4"));
    }

    [Fact]
    public void ContinuousMemorySurvivesEncoding()
    {
        var m = new Machine();
        m.Press("g R/S f SST A 2 * g GSB g R/S 5 STO 3 2 ENTER 2 STO TAN g 8 f 8 3 g 4 1 f RCL");
        var data = CalculatorStore.Save(m.Calculator);
        var restored = CalculatorStore.Load(data);
        Assert.NotNull(restored);
        Assert.Equal(data, CalculatorStore.Save(restored));
    }
}

public class ProgramTests
{
    [Fact]
    public void HornerExample()
    {
        var m = new Machine();
        m.Press("g R/S f Rdn f SST A STO 0 5 * 2 + RCL 0 * RCL 0 * RCL 0 * g GSB g R/S");
        Assert.Equal("12,691.0000", m.Press("7 f A"));
        Assert.Equal("96.0000", m.Press("2 GSB A"));
    }

    [Fact]
    public void LineDisplay()
    {
        var m = new Machine();
        m.Press("g R/S f Rdn");
        Assert.True(m.Calculator.Display.Prgm);
        Assert.Equal("000-", m.Display);
        Assert.Equal("001-42,21,11", m.Press("f SST A"));
        Assert.Equal("002-  44 0", m.Press("STO 0"));
        Assert.Equal("003-     5", m.Press("5"));
        Assert.Equal("004-44,40, 1", m.Press("STO + 1"));
        Assert.Equal("005- 43 32", m.Press("g GSB"));
        Assert.Equal("006-  44 .3", m.Press("STO . 3"));
        Assert.Equal("007- 22 25", m.Press("GTO TAN"));
        Assert.Equal("008- 42 10", m.Press("f /"));
        Assert.Equal("009-42, 8, 7", m.Press("f 8 9"));
        // ← deletes the line on display.
        Assert.Equal("008- 42 10", m.Press("bsp"));
        Assert.Equal("007- 22 25", m.Press("g SST"));
        Assert.Equal("002-  44 0", m.Press("GTO . 002"));
        Assert.Equal("Error 4", m.Press("GTO . 009"));
        Assert.Equal("0.0000", m.Press("bsp g R/S"));
    }

    [Fact]
    public void MemoryUse()
    {
        var m = new Machine();
        m.Press("g R/S f SST A 1 2 3 4 5 6 g R/S");
        Assert.Equal("P-56  r- .9", m.Hold("g RCL"));
        m.Press("g R/S f Rdn g R/S");
        Assert.Equal("P-63  r- .9", m.Hold("g RCL"));
    }

    [Fact]
    public void MemoryHolds203Lines()
    {
        var m = new Machine();
        m.Press("g R/S");
        for (var count = 0; count < 203; count++) m.Press("1");
        Assert.Equal("203-     1", m.Display);
        Assert.Equal("Error 4", m.Press("1"));
        Assert.Equal("203-     1", m.Press("bsp"));
    }

    [Fact]
    public void LoopWithDSE()
    {
        var m = new Machine();
        m.Press("g R/S f SST A STO TAN 0 f SST 1 RCL TAN g STO + f 5 GTO 1 g GSB g R/S");
        Assert.Equal("15.0000", m.Press("5 f A"));
        Assert.Equal("5,050.0000", m.Press("100 f A"));
    }

    [Fact]
    public void LoopWithISG()
    {
        var m = new Machine();
        // Counts from 1 to 9 in steps of 2 and adds the counter values: 1 + 3 + 5 + 7 + 9.
        m.Press("g R/S f SST B 1.00902 STO TAN 0 f SST 2 RCL TAN g STO + f 6 GTO 2 g GSB g R/S");
        Assert.Equal("25.0000", m.Press("f B"));
    }

    [Fact]
    public void FlagsAndConditionals()
    {
        var m = new Machine();
        m.Press("g R/S f SST C g 6 1 9 8 g GSB f SST D g + 1 2 g GSB f SST E f / 1 2 g GSB g R/S");
        Assert.Equal("8.0000", m.Press("f C"));
        Assert.Equal("98.0000", m.Press("g 4 1 f C"));
        Assert.Equal("8.0000", m.Press("g 5 1 f C"));
        Assert.Equal("12.0000", m.Press("0 f D"));
        Assert.Equal("2.0000", m.Press("5 f D"));
        // x≤y: 3 is not more than 4.
        Assert.Equal("12.0000", m.Press("4 ENTER 3 f E"));
        Assert.Equal("2.0000", m.Press("3 ENTER 4 f E"));
    }

    [Fact]
    public void SubroutinesNestFourDeep()
    {
        var m = new Machine();
        m.Press("g R/S f SST 0 1 + GSB 0 g GSB g R/S");
        Assert.Equal("Error 5", m.Press("0 GSB 0"));
        // Four returns were pending when the fifth GSB failed.
        Assert.Equal("5.0000", m.Press("bsp"));
    }

    [Fact]
    public void IndirectBranching()
    {
        var m = new Machine();
        m.Press("g R/S f SST 2 7 7 g GSB f SST B 8 8 g GSB g R/S");
        Assert.Equal("77.0000", m.Press("2 STO TAN GSB TAN"));
        // 10 to 14 stand for A to E.
        Assert.Equal("88.0000", m.Press("11 STO TAN GSB TAN"));
        Assert.Equal("Error 4", m.Press("3 STO TAN GSB TAN"));
        // A negative number is a line number.
        Assert.Equal("88.0000", m.Press("bsp 6 CHS STO TAN GSB TAN"));
    }

    [Fact]
    public void MissingLabel()
    {
        var m = new Machine();
        Assert.Equal("Error 4", m.Press("GSB 5"));
        Assert.Equal("Error 4", m.Press("bsp f A"));
    }

    [Fact]
    public void SingleStepping()
    {
        var m = new Machine();
        m.Press("g R/S f SST A 2 * g GSB g R/S 4 GTO A");
        Assert.Equal("001-42,21,11", m.Hold("SST"));
        Assert.Equal("002-     2", m.Hold("SST"));
        Assert.Equal("2", m.Display);
        Assert.Equal("003-    20", m.Hold("SST"));
        Assert.Equal("8.0000", m.Display);
    }

    [Fact]
    public void UserModeSwapsTheLetterKeys()
    {
        var m = new Machine();
        m.Press("g R/S f SST A 2 * g GSB g R/S f RCL");
        Assert.Equal("42.0000", m.Press("21 A"));
        Assert.Equal("4.0000", m.Press("16 f A"));
        m.Press("f RCL");
        Assert.Equal("4.0000", m.Press("16 A"));
    }

    [Fact]
    public void PauseShowsXAndCarriesOn()
    {
        var m = new Machine();
        m.Press("g R/S f SST A 1 f R/S 2 g GSB g R/S");
        Assert.Equal("2.0000", m.Press("f A"));
        Assert.Equal("1.0000", m.Press("x<>y"));
    }

    [Fact]
    public void OverflowHaltsAProgram()
    {
        var m = new Machine();
        m.Press("g R/S f SST A 1 EEX 9 9 ENTER * 5 g GSB g R/S");
        Assert.Equal("9.999999 99", m.Press("f A"));
        // It stopped on the line that overflowed.
        Assert.Equal("007-    20", m.Press("g R/S"));
    }

    [Fact]
    public void AKeyPressedInTheMiddleOfANumberLetsItFinish()
    {
        var m = new Machine();
        // LBL A, 1, 2, ENTER, 3, RTN.
        m.Press("g R/S f SST A 1 2 ENTER 3 g GSB g R/S");
        m.Calculator.Press(Key.Gsb);
        m.Calculator.Press(Key.Sqrt);
        while (!m.Calculator.Entering) m.Calculator.Step();
        // The program has keyed in the 1. The 2 and the ENTER that ends the number run
        // before it stops, so it stops on line 005.
        m.Calculator.Press(Key.Rs);
        Assert.False(m.Calculator.Running);
        Assert.Equal("12.0000", m.Display);
        Assert.Equal(5, m.Calculator.Pc);
        Assert.Equal("3.0000", m.Press("R/S"));
        Assert.Equal("12.0000", m.Press("x<>y"));
    }

    [Fact]
    public void AFailedTestAtTheKeyboardSkipsALine()
    {
        var m = new Machine();
        m.Press("g R/S 1 2 3 4 5 g R/S GTO . 003");
        // x = y is false, so the program moves on a line, as it would in a program.
        m.Press("1 ENTER 2 f +");
        Assert.Equal("004-     4", m.Press("g R/S"));
        // From the last line it stops at the end of memory, and from there goes to line 001.
        m.Press("g R/S GTO . 005 1 ENTER 2 f +");
        Assert.Equal("000-", m.Press("g R/S"));
        m.Press("g R/S 1 ENTER 2 f +");
        Assert.Equal("001-     1", m.Press("g R/S"));
        // A test that holds moves nothing, and neither does DSE while the loop goes on.
        m.Press("g R/S GTO . 002 2 ENTER f + 5 STO TAN f 5");
        Assert.Equal("002-     2", m.Press("g R/S"));
    }

    [Fact]
    public void ASkipOnTheLastLineCarriesOnFromTheTop()
    {
        var m = new Machine();
        // 1, +, R/S, and x = 0 on the last line.
        m.Press("g R/S 1 + R/S g + g R/S GTO . 000");
        Assert.Equal("1.0000", m.Press("0 R/S"));
        // The test fails, so the end of memory is passed over and line 001 is next.
        Assert.Equal("2.0000", m.Press("R/S"));
    }

    [Fact]
    public void LoopCountersKeepNineDecimalPlaces()
    {
        var m = new Machine();
        // The fraction is cut off after nine places, not rounded, when the count goes back.
        m.Press("6.7829692 EEX 5 CHS STO TAN f 6 RCL TAN");
        Assert.Equal("6000067829", m.Hold("f bsp"));
    }

    [Fact]
    public void EditingAProgramDropsPendingReturns()
    {
        var m = new Machine();
        m.Press("g R/S f SST A GSB B 5 g GSB f SST B R/S 7 g GSB g R/S");
        m.Press("f A");
        Assert.Single(m.Calculator.ReturnStack);
        m.Press("g R/S 9 g R/S");
        Assert.Empty(m.Calculator.ReturnStack);
        // The 9 went in after the 7 and is the line run next. The subroutine's RTN then ends
        // the program where it would have gone back to the 5.
        Assert.Equal("9.0000", m.Press("R/S"));
    }

    [Fact]
    public void ANumberKeyedInTooLargeDoesNotHaltAProgram()
    {
        var m = new Machine();
        m.Press("g R/S f SST A 8 9 2 EEX 9 9 ENTER 5 + 7 g GSB g R/S");
        Assert.Equal("7.0000", m.Press("f A"));
        Assert.Equal("9.999999 99", m.Press("x<>y"));
    }

    [Fact]
    public void SteppedDigitLinesMakeOneNumber()
    {
        var m = new Machine();
        m.Press("g R/S 1 2 ENTER 3 4 g R/S GTO . 000");
        Assert.Equal("12", m.Press("SST SST"));
        Assert.Equal("34", m.Press("SST SST SST"));
        // A number keyed in by hand is carried on by a stepped digit line too.
        Assert.Equal("734", m.Press("GTO . 004 7 SST SST"));
    }

    [Fact]
    public void SteppingPastTheLastLineGoesToLineZero()
    {
        var m = new Machine();
        m.Press("g R/S 1 2 ENTER 3 4 g R/S GTO . 000");
        m.Press("SST SST SST SST SST");
        Assert.Equal(0, m.Calculator.Pc);
        // The next step starts a new number on line 001.
        Assert.Equal("1", m.Press("SST"));
        Assert.Equal("34.0000", m.Press("x<>y"));
    }

    [Fact]
    public void RunningFromTheLastSteppedLineStartsAtTheTop()
    {
        var m = new Machine();
        // Leaving Program mode, the calculator is on the last line, 005.
        m.Press("g R/S 1 2 ENTER 3 4 g R/S");
        Assert.Equal("34.0000", m.Press("SST R/S"));
        Assert.Equal("4.0000", m.Press("Rdn Rdn"));
    }

    [Fact]
    public void SteppingOffTheEndOfASubroutineReturns()
    {
        var m = new Machine();
        m.Press("g R/S f SST A GSB B 5 g GSB f SST B 7 8 g R/S");
        Assert.Equal("78", m.Press("GTO A SST SST SST SST SST"));
        // The end of memory is the subroutine's RTN: the number ends and line 003 is next.
        Assert.Equal("5", m.Press("SST"));
        Assert.Empty(m.Calculator.ReturnStack);
        Assert.Equal("78.0000", m.Press("x<>y"));
    }

    [Fact]
    public void RunStopAtLineZeroTakesAPendingReturn()
    {
        var m = new Machine();
        m.Press("g R/S f SST A GSB B 5 g GSB f SST B R/S 7 g GSB g R/S");
        m.Press("f A");
        // Stopped on line 007 inside B. BST in Program mode walks back to line 000,
        // which keeps the return to line 003.
        m.Press("g R/S g SST g SST g SST g SST g SST g SST g SST g R/S");
        Assert.Equal(0, m.Calculator.Pc);
        Assert.Equal("5.0000", m.Press("R/S"));
        Assert.Empty(m.Calculator.ReturnStack);
    }

    [Fact]
    public void ProgramModeGTODropsPendingReturns()
    {
        var m = new Machine();
        m.Press("g R/S f SST A GSB B 5 g GSB f SST B R/S 7 g GSB g R/S");
        m.Press("f A g R/S GTO . 000 g R/S");
        Assert.Empty(m.Calculator.ReturnStack);
    }

    [Fact]
    public void ARunThatStopsPastTheLastLineIsAtLineZero()
    {
        var m = new Machine();
        m.Press("g R/S 7 g R/S");
        Assert.Equal("7.0000", m.Press("R/S"));
        Assert.Equal(0, m.Calculator.Pc);
    }

    [Fact]
    public void TheEndOfMemoryEnablesStackLift()
    {
        var m = new Machine();
        m.Press("g R/S ENTER g R/S");
        // ENTER leaves lift disabled, and the end of memory, like RTN, enables it again.
        Assert.Equal("5.0000", m.Press("5 R/S 7 Rdn Rdn"));
    }

    [Fact]
    public void ClearProgramInRunModeEnablesStackLift()
    {
        var m = new Machine();
        Assert.Equal("5.0000", m.Press("5 ENTER f Rdn 7 Rdn Rdn"));
    }

    [Fact]
    public void KeyboardGTODropsPendingReturns()
    {
        var m = new Machine();
        m.Press("g R/S f SST A GSB B 5 g GSB f SST B R/S 7 g GSB f SST C 9 g GSB g R/S");
        m.Press("f A");
        // Stopped inside B with a return to A pending, which GTO throws away.
        Assert.Equal("9.0000", m.Press("GTO C R/S"));
        Assert.Empty(m.Calculator.ReturnStack);
    }

    [Fact]
    public void ASteppedPauseDoesNotRunOn()
    {
        var m = new Machine();
        // 001 PSE, 002 1, 003 +. Stepping the pause leaves the program stopped on line 002.
        m.Press("g R/S f R/S 1 + g R/S f Rdn");
        Assert.Equal("5.0000", m.Press("5 SST"));
        Assert.Equal(2, m.Calculator.Pc);
        Assert.False(m.Calculator.Pausing);
    }

    [Fact]
    public void ACallTooDeepEnablesStackLift()
    {
        var m = new Machine();
        // A calls itself after CLx, which disables stack lift, until the fifth call fails.
        m.Press("g R/S f SST A g bsp GSB A g R/S");
        Assert.Equal("Error 5", m.Press("9 ENTER f A"));
        // The call that failed has enabled lift: the 7 pushes the cleared X up.
        Assert.Equal("0.0000", m.Press("bsp 7 x<>y"));
    }

    [Fact]
    public void AnOverflowingMeanHaltsAProgram()
    {
        var m = new Machine();
        m.Press("g R/S f SST A g 0 8 g R/S");
        // With n of 0.1, the mean of x is past the largest number.
        m.Press(". 1 STO 0 5 EEX 99 STO 1");
        Assert.Equal("9.999999 99", m.Press("f A"));
        Assert.Equal(2, m.Calculator.Pc);
    }

    [Fact]
    public void AnOverflowInYDoesNotHaltAProgram()
    {
        var m = new Machine();
        m.Press("g R/S f SST A g 0 8 g R/S");
        // Only the mean of y overflows, and that goes to Y.
        m.Press(". 1 STO 0 1 STO 1 5 EEX 99 STO 3");
        Assert.Equal("8.0000", m.Press("f A"));
        Assert.Equal("9.999999 99", m.Press("Rdn Rdn"));
    }

    [Fact]
    public void SteppingPassesLineZeroOnAReturnToTheEndOfMemory()
    {
        var m = new Machine();
        // 001 LBL A, 002 GSB 1, 003 5, 004 RTN, 005 LBL 2, 006 R/S, 007 LBL 1, 008 GSB 2. The
        // GSB on the last line leaves a return to the end of memory.
        m.Press("g R/S f SST A GSB 1 5 g GSB f SST 2 R/S f SST 1 GSB 2 g R/S");
        // Stopped on line 007 inside 2. Two tests that fail skip to the end of memory.
        m.Press("f A g bsp g / g /");
        Assert.Equal(new[] { 3, 9 }, m.Calculator.ReturnStack);
        // The return on top is to the end of memory: SST shows line 000 and goes no further.
        Assert.Equal("000-", m.Hold("SST"));
        Assert.Equal(1, m.Calculator.Pc);
        Assert.Equal(new[] { 3 }, m.Calculator.ReturnStack);
        // Line 001 is next, with the other return still pending.
        Assert.Equal("001-42,21,11", m.Hold("SST"));
    }

    [Fact]
    public void RunningPassesLineZeroOnAReturnToTheEndOfMemory()
    {
        var m = new Machine();
        // The same program.
        m.Press("g R/S f SST A GSB 1 5 g GSB f SST 2 R/S f SST 1 GSB 2 g R/S");
        m.Press("f A g bsp g / g /");
        // R/S carries on from line 001, and stops inside 2 again with one more return pending.
        Assert.Equal("000-", m.Hold("R/S"));
        Assert.Equal(7, m.Calculator.Pc);
        Assert.Equal(new[] { 3, 3, 9 }, m.Calculator.ReturnStack);
    }

    [Fact]
    public void PassingLineZeroEnablesStackLift()
    {
        var m = new Machine();
        // The same program.
        m.Press("g R/S f SST A GSB 1 5 g GSB f SST 2 R/S f SST 1 GSB 2 g R/S");
        m.Press("f A g bsp g / g /");
        // ENTER leaves lift disabled, and passing line 000 enables it again.
        Assert.Equal("7.0000", m.Press("7 ENTER SST 4 x<>y"));
        Assert.Equal("7.0000", m.Press("Rdn Rdn"));
    }

    [Fact]
    public void ASteppedReturnToTheEndOfMemoryReturnsAgain()
    {
        var m = new Machine();
        // 001 LBL 2, 002 GSB C, 003 5, 004 RTN, 005 LBL 9, 006 R/S, 007 RTN, 008 LBL C, 009 GSB 9.
        m.Press("g R/S f SST 2 GSB C 5 g GSB f SST 9 R/S g GSB f SST C GSB 9 g R/S");
        m.Press("GSB 2");
        Assert.Equal(new[] { 3, 10 }, m.Calculator.ReturnStack);
        // The RTN on line 007 returns to the end of memory, which returns again, to line 003.
        Assert.Equal("007- 43 32", m.Hold("SST"));
        Assert.Equal(3, m.Calculator.Pc);
        Assert.Empty(m.Calculator.ReturnStack);
        Assert.Equal("5", m.Press("SST"));
    }
}

/// <summary>Prefixes left half keyed in, and the key pressed next.</summary>
public class PrefixTests
{
    [Fact]
    public void BackspaceAfterAPrefixClearsX()
    {
        var m = new Machine();
        // ← after a prefix that does not take it clears X, even with a number being keyed in.
        Assert.Equal("0.0000", m.Press("9 ENTER 34 STO bsp"));
        // X was cleared, so the next number replaces it.
        Assert.Equal("9.0000", m.Press("5 x<>y"));
        Assert.Equal("0.0000", m.Press("34 f SST bsp"));
        Assert.Equal("0.0000", m.Press("34 f 7 bsp"));
        Assert.Equal("0.0000", m.Press("34 STO + bsp"));
        Assert.Equal("0.0000", m.Press("34 GTO . 0 bsp"));
    }

    [Fact]
    public void BackspaceWithoutAPrefixTakesBackADigit()
    {
        var m = new Machine();
        Assert.Equal("3", m.Press("34 bsp"));
        // A prefix cancelled by another key it does not take leaves the number being keyed in.
        Assert.Equal("-3", m.Press("STO CHS"));
    }

    [Fact]
    public void BackspaceAfterAPrefixDeletesALineInProgramMode()
    {
        var m = new Machine();
        Assert.Equal("002-     2", m.Press("g R/S 1 2 3 STO bsp"));
    }

    [Fact]
    public void FIsUnnecessaryAfterHYP()
    {
        var m = new Machine();
        // HYP takes COS and TAN by their own names, with or without an f before them.
        Assert.Equal("1.5431", m.Press("1 f GTO f COS"));
        Assert.Equal("0.7616", m.Press("1 f GTO f TAN"));
        Assert.Equal("0.0000", m.Press("1 g GTO f COS"));
        Assert.Equal("0.5493", m.Press(". 5 g GTO f TAN"));
    }

    [Fact]
    public void FSINAfterHYPIsTheExchangeWithTheIndirectRegister()
    {
        var m = new Machine();
        // SIN has a gold function of its own, x≷(i), which the f brings back.
        m.Press("3 STO TAN 7 STO 3");
        Assert.Equal("7.0000", m.Press("1 f GTO f SIN"));
        Assert.Equal("1.0000", m.Press("RCL 3"));
    }
}

/// <summary>ON <c>×</c>, the self-test, which ends with everything on the glass lit.</summary>
public class SelfTestTests
{
    /// <summary>Off, then ON held while <c>×</c> goes down, then both let go.</summary>
    private static void SelfTested(Calculator calc)
    {
        calc.Press(Key.On);
        calc.KeyDown(Key.On);
        calc.KeyDown(Key.Multiply);
        calc.KeyUp();
    }

    [Fact]
    public void OnWithMultiplyLightsEverything()
    {
        var calc = new Calculator();
        SelfTested(calc);
        Assert.Equal("-8,8,8,8,8,8,8,8,8,8,", calc.Display.Text);
        Assert.Equal(Lcd.EverythingLit(), calc.Display);
        Assert.True(calc.Display.Begin && calc.Display.Dmy && calc.Display.User && calc.Display.Prgm);
    }

    [Fact]
    public void TheNextKeyOnlyClearsIt()
    {
        var calc = new Calculator();
        calc.Press(Key.D7);
        calc.Press(Key.Enter);
        var before = calc.Display;
        SelfTested(calc);
        calc.Press(Key.D5);
        Assert.Equal(before, calc.Display);
        calc.Press(Key.D5);
        Assert.NotEqual(before, calc.Display);
    }

    [Fact]
    public void OnSwitchesOffFromIt()
    {
        var calc = new Calculator();
        SelfTested(calc);
        calc.Press(Key.On);
        Assert.False(calc.IsOn);
        calc.Press(Key.On);
        Assert.NotEqual(Lcd.EverythingLit(), calc.Display);
    }

    [Fact]
    public void MultiplyWithoutOnHeldIsOrdinary()
    {
        var calc = new Calculator();
        calc.Press(Key.On);
        calc.Press(Key.On);
        calc.Press(Key.Multiply);
        Assert.NotEqual(Lcd.EverythingLit(), calc.Display);
    }
}
