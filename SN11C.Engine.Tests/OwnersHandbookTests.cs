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
/// Worked examples from the HP-11C Owner's Handbook and Problem-Solving Guide, in the order
/// the handbook gives them, keyed in as printed, with every display the handbook shows
/// checked. Page numbers are the handbook's own.
///
/// Keys are written as <c>Machine</c> takes them: a shifted function is the shift followed by the
/// key it is printed on, so <c>f SST</c> is LBL, <c>g GSB</c> is RTN, <c>g R/S</c> is P/R and <c>f Rdn</c> is
/// CLEAR PRGM. Each example starts from a calculator whose memory has just been reset.
/// </summary>
public class OwnersHandbookTests
{
    /// <summary>
    /// Plays each step and compares the display with the handbook's. A step with no display
    /// is only keyed. <c>held</c> marks a display that shows while the last key is down.
    /// </summary>
    private static void Check((string Keys, string? Shows)[] steps)
    {
        var machine = new Machine();
        // Like the Swift test, a step that shows something else is recorded and the rest still play.
        var failures = new List<string>();
        for (var number = 0; number < steps.Length; number++)
        {
            var step = steps[number];
            if (step.Shows is not { } shows)
            {
                machine.Press(step.Keys);
                continue;
            }
            var held = shows.StartsWith("held ", StringComparison.Ordinal);
            string shown;
            if (held)
            {
                // Everything before the shifted key that is held is pressed and left to finish.
                var keys = step.Keys.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (keys.Length > 2) machine.Press(string.Join(" ", keys[..^2]));
                shown = machine.Hold(string.Join(" ", keys.TakeLast(2)));
            }
            else
            {
                shown = machine.Press(step.Keys);
            }
            // The handbook's spacing inside a display is not the LCD's, so runs of blanks count as one.
            var tidy = string.Join(" ", shown.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            var expected = held ? shows[5..] : shows;
            if (tidy != expected) failures.Add($"step {number + 1}, {step.Keys}: expected \"{expected}\", actual \"{tidy}\"");
        }
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    /// <summary>The same keys with no display checked, for an example that only sets up the next.</summary>
    private static (string Keys, string? Shows)[] KeysOnly((string Keys, string? Shows)[] steps) =>
        steps.Select(step => (step.Keys, (string?)null)).ToArray();

    // ---- Your HP-11C: A Problem Solver ----

    /// <summary>Page 10: the four arithmetic functions.</summary>
    [Fact]
    public void ManualSolutions()
    {
        Check(
        [
            ("9 ENTER 6 +", "15.0000"),
            ("9 ENTER 6 -", "3.0000"),
            ("9 ENTER 6 *", "54.0000"),
            ("9 ENTER 6 /", "1.5000"),
        ]);
    }

    /// <summary>Page 11: the heat lost by a water heater, worked from the keyboard.</summary>
    [Fact]
    public void HeatLossByHand()
    {
        Check(
        [
            ("15 ENTER", "15.0000"),
            ("30", "30"),
            ("*", "450.0000"),
            (".47", "0.47"),
            ("*", "211.5000"),
            ("bsp", "0.0000"),
        ]);
    }

    /// <summary>
    /// Pages 12 and 13: the same calculation as a program, run for several temperature
    /// differences.
    /// </summary>
    [Fact]
    public void HeatLossProgram()
    {
        Check(
        [
            .. HeatLoss,
            ("15", "15"),
            ("f A", "211.5000"),
            ("18 f A", "253.8000"),
            ("10 f A", "141.0000"),
            ("12 f A", "169.2000"),
            ("14 f A", "197.4000"),
            ("16 f A", "225.6000"),
            ("18 f A", "253.8000"),
            ("20 f A", "282.0000"),
        ]);
    }

    /// <summary>The program on page 12, as it is keyed in.</summary>
    private static readonly (string Keys, string? Shows)[] HeatLoss =
    [
        ("g R/S", "000-"),
        ("f Rdn", "000-"),
        ("f SST A", "001-42,21,11"),
        ("3", "002- 3"),
        ("0", "003- 0"),
        ("*", "004- 20"),
        (".", "005- 48"),
        ("4", "006- 4"),
        ("7", "007- 7"),
        ("*", "008- 20"),
        ("g GSB", "009- 43 32"),
        ("g R/S", "0.0000"),
    ];

    // ---- Section 1: Getting Started ----

    /// <summary>Pages 17 and 18: what the back arrow clears after a function and during digit entry.</summary>
    [Fact]
    public void ClearingTheDisplay()
    {
        Check(
        [
            ("12345", "12,345"),
            ("sqrt", "111.1081"),
            ("bsp", "0.0000"),
            ("12345", "12,345"),
            ("bsp", "1,234"),
            ("bsp", "123"),
            ("9", "1,239"),
        ]);
    }

    /// <summary>Page 19: an error message, and clearing it.</summary>
    [Fact]
    public void ErrorMessage()
    {
        Check(
        [
            ("4 CHS", "-4"),
            ("sqrt", "Error 0"),
            ("bsp", "-4.0000"),
        ]);
    }

    /// <summary>Pages 21 to 23: one-number and two-number functions, and the order of entry.</summary>
    [Fact]
    public void OneAndTwoNumberFunctions()
    {
        Check(
        [
            ("45", "45"),
            ("g 10x", "1.6532"),
            ("2", "2"),
            ("ENTER", "2.0000"),
            ("3", "3"),
            ("/", "0.6667"),
            ("10 ENTER 3 -", "7.0000"),
            ("3 ENTER 10 -", "-7.0000"),
            ("10 ENTER 3 /", "3.3333"),
            ("3 ENTER 10 /", "0.3000"),
            ("2 ENTER", "2.0000"),
            ("3", "3"),
            ("yx", "8.0000"),
        ]);
    }

    /// <summary>Page 23: chain calculations, with intermediate results kept automatically.</summary>
    [Fact]
    public void ChainCalculations()
    {
        Check(
        [
            ("2 ENTER", "2.0000"),
            ("4", "4"),
            ("+", "6.0000"),
            ("8", "8"),
            ("/", "0.7500"),
            ("9 ENTER", "9.0000"),
            ("17 +", "26.0000"),
            ("4 -", "22.0000"),
            ("23 +", "45.0000"),
            ("4 /", "11.2500"),
        ]);
    }

    /// <summary>Page 24: (6 + 7) × (9 - 3), with the intermediate results kept in the stack.</summary>
    [Fact]
    public void IntermediateResults()
    {
        Check(
        [
            ("6", "6"),
            ("ENTER", "6.0000"),
            ("7", "7"),
            ("+", "13.0000"),
            ("9", "9"),
            ("ENTER", "9.0000"),
            ("3", "3"),
            ("-", "6.0000"),
            ("*", "78.0000"),
        ]);
    }

    /// <summary>Page 25: four problems the handbook gives only the answers to.</summary>
    [Fact]
    public void ChainCalculationProblems()
    {
        Check(
        [
            ("16 ENTER 38 * 13 ENTER 11 * -", "465.0000"),
            ("27 ENTER 63 + 33 ENTER 9 * /", "0.3030"),
            ("16.38 ENTER .55 * sqrt .05 /", "60.0300"),
            ("4 ENTER 17 ENTER 12 - * 10 ENTER 5 - /", "4.0000"),
        ]);
    }

    // ---- Section 2: The Automatic Memory Stack, LAST X, and Data Storage ----

    /// <summary>Page 33: two lengths multiplied by the same number, brought back from LAST X.</summary>
    [Fact]
    public void LastXAsAConstant()
    {
        Check(
        [
            ("45.575", "45.575"),
            ("ENTER", "45.5750"),
            (".175", "0.175"),
            ("*", "7.9756"),
            ("25.331", "25.331"),
            ("g ENTER", "0.1750"),
            ("*", "4.4329"),
        ]);
    }

    /// <summary>Page 34: recovering from dividing by the wrong number.</summary>
    [Fact]
    public void RecoveringWithLastX()
    {
        Check(
        [
            ("287 ENTER", "287.0000"),
            ("12.9 /", "22.2481"),
            ("g ENTER", "12.9000"),
            ("*", "287.0000"),
            ("13.9 /", "20.6475"),
        ]);
    }

    /// <summary>
    /// Pages 35 and 36: a bacteria population growing by 15% a day, with the growth factor
    /// filling the stack, and then by the other method, with LAST X.
    /// </summary>
    [Fact]
    public void ConstantArithmetic()
    {
        Check(
        [
            ("f 7 2", null),
            ("1.15", "1.15"),
            ("ENTER", "1.15"),
            ("ENTER", "1.15"),
            ("ENTER", "1.15"),
            ("1000", "1,000"),
            ("*", "1,150.00"),
            ("*", "1,322.50"),
            ("*", "1,520.88"),
            ("*", "1,749.01"),
            ("*", "2,011.36"),
            ("1000 ENTER 1.15 *", "1,150.00"),
            ("g ENTER *", "1,322.50"),
            ("g ENTER *", "1,520.88"),
            ("g ENTER *", "1,749.01"),
            ("g ENTER *", "2,011.36"),
            ("f 7 4", "2,011.3572"),
        ]);
    }

    /// <summary>Page 38: storing and recalling.</summary>
    [Fact]
    public void StorageAndRecall()
    {
        Check(
        [
            ("123", "123"),
            ("STO 4", "123.0000"),
            ("678", "678"),
            ("STO . 7", "678.0000"),
            ("RCL 4", "123.0000"),
            ("RCL . 7", "678.0000"),
        ]);
    }

    /// <summary>Page 40: storage register arithmetic.</summary>
    [Fact]
    public void StorageRegisterArithmetic()
    {
        Check(
        [
            ("18 STO 0", "18.0000"),
            ("3 STO / 0", "3.0000"),
            ("RCL 0", "6.0000"),
            ("4 STO * 0", "4.0000"),
            ("RCL 0", "24.0000"),
            ("STO + 0", "24.0000"),
            ("RCL 0", "48.0000"),
            ("40 STO - 0", "40.0000"),
            ("RCL 0", "8.0000"),
        ]);
    }

    /// <summary>
    /// Pages 40 and 41: the section's three problems. The first is keyed as the handbook
    /// suggests; the other two it gives only the answers to.
    /// </summary>
    [Fact]
    public void StackAndStorageProblems()
    {
        Check(
        [
            ("4 ENTER 5.2 - 8.33 * g ENTER 7.46 - .32 * /", null),
            ("3.15 ENTER 2.75 - 4.3 * 1.71 ENTER 2.01 * - / sqrt", "4.5728"),
            ("1.01 ENTER ENTER ENTER 1000", "1,000"),
            ("* 100 - * 100 - * 100 - * 100 - * 100 - * 100 -", "446.3186"),
            ("100 STO 5 25 STO / 5 2 STO - 5 .75 STO * 5 1.75 STO + 5 RCL 5", "3.2500"),
        ]);
    }

    // ---- Section 3: Numeric Functions ----

    /// <summary>Pages 42 and 43: absolute value, integer and fractional portions, and rounding.</summary>
    [Fact]
    public void NumberAlteration()
    {
        Check(
        [
            ("12345 CHS", "-12,345"),
            ("g CHS", "12,345.0000"),
            ("123.4567", "123.4567"),
            ("g STO", "123.0000"),
            ("123.4567", "123.4567"),
            ("f STO", "0.4567"),
            ("1.23456789", "1.23456789"),
            ("g x<>y", "1.2346"),
            ("f 7 8", "1.23460000"),
            ("f 7 4", "1.2346"),
        ]);
    }

    /// <summary>Page 44: reciprocal, factorial, Gamma, square root and square.</summary>
    [Fact]
    public void GeneralFunctions()
    {
        Check(
        [
            ("25", "25"),
            ("1/x", "0.0400"),
            ("8", "8"),
            ("f 0", "40,320.0000"),
            ("2.7", "2.7"),
            ("ENTER 1 -", "1.7000"),
            ("f 0", "1.5447"),
            ("3.9", "3.9"),
            ("sqrt", "1.9748"),
            ("12.3", "12.3"),
            ("g sqrt", "151.2900"),
        ]);
    }

    /// <summary>Page 46: sine and arc sine in Degrees mode.</summary>
    [Fact]
    public void TrigonometricFunctions()
    {
        Check(
        [
            ("33.5", "33.5"),
            ("SIN", "0.5519"),
            (".7982", "0.7982"),
            ("g SIN", "52.9586"),
        ]);
    }

    /// <summary>Page 47: time and angle conversions, with the mantissa display to see the decimal seconds.</summary>
    [Fact]
    public void TimeAndAngleConversions()
    {
        Check(
        [
            ("17.553", "17.553"),
            ("f 2", "17.3311"),
            ("f bsp", "held 1733108000"),
            ("", "17.3311"),
            ("12.3045", "12.3045"),
            ("g 2", "12.5125"),
            ("40.5", "40.5"),
            ("f 3", "0.7069"),
            ("1.1746", "1.1746"),
            ("g 3", "67.2996"),
        ]);
    }

    /// <summary>Page 48: natural and common logarithms and antilogarithms.</summary>
    [Fact]
    public void LogarithmicFunctions()
    {
        Check(
        [
            ("45", "45"),
            ("g ex", "3.8067"),
            ("3.4012", "3.4012"),
            ("ex", "30.0001"),
            ("12.4578", "12.4578"),
            ("g 10x", "1.0954"),
            ("3.1354", "3.1354"),
            ("10x", "1,365.8405"),
        ]);
    }

    /// <summary>Page 49: hyperbolic sine and its inverse, and a power.</summary>
    [Fact]
    public void HyperbolicFunctionsAndPower()
    {
        Check(
        [
            ("2.53", "2.53"),
            ("f GTO SIN", "6.2369"),
            ("1.95", "1.95"),
            ("g GTO SIN", "1.4210"),
            ("2 ENTER", "2.0000"),
            ("3", "3"),
            ("yx", "8.0000"),
        ]);
    }

    /// <summary>Page 51: percent and percent difference.</summary>
    [Fact]
    public void Percentages()
    {
        Check(
        [
            ("200 ENTER", "200.0000"),
            ("75", "75"),
            ("g yx", "150.0000"),
            ("40 ENTER", "40.0000"),
            ("160", "160"),
            ("g 1/x", "300.0000"),
        ]);
    }

    /// <summary>Page 52: rectangular to polar coordinates and back.</summary>
    [Fact]
    public void CoordinateConversions()
    {
        Check(
        [
            ("5 ENTER", "5.0000"),
            ("10", "10"),
            ("g EEX", "11.1803"),
            ("x<>y", "26.5651"),
            ("30 ENTER", "30.0000"),
            ("12", "12"),
            ("f EEX", "10.3923"),
            ("x<>y", "6.0000"),
        ]);
    }

    /// <summary>Page 54: permutations and combinations of ten items three at a time.</summary>
    [Fact]
    public void PermutationsAndCombinations()
    {
        Check(
        [
            ("10 ENTER", "10.0000"),
            ("3 f 1", "720.0000"),
            ("10 ENTER", "10.0000"),
            ("3 g 1", "120.0000"),
        ]);
    }

    /// <summary>Page 55: a random number seed and the two numbers that follow from it.</summary>
    [Fact]
    public void RandomNumbers()
    {
        Check(
        [
            (".5764", "0.5764"),
            ("STO f ENTER", "0.5764"),
            ("f ENTER", "0.3422"),
            ("f ENTER", "0.2809"),
        ]);
    }

    /// <summary>
    /// Pages 57 and 58: coal production and electricity output for 1972 to 1976 accumulated,
    /// and the sums recalled.
    /// </summary>
    [Fact]
    public void AccumulatingStatistics()
    {
        Check(
        [
            .. CoalAndElectricity,
            ("RCL 1", "30.6760"),
            ("RCL 2", "188.9386"),
            ("RCL 3", "9.1550"),
            ("RCL 4", "16.7877"),
            ("RCL 5", "56.2924"),
        ]);
    }

    /// <summary>The data of the example on page 58, which the examples after it go on from.</summary>
    private static readonly (string Keys, string? Shows)[] CoalAndElectricity =
    [
        ("f GSB", "0.0000"),
        ("1.761 ENTER", "1.7610"),
        ("5.552 S+", "1.0000"),
        ("1.775 ENTER", "1.7750"),
        ("5.963 S+", "2.0000"),
        ("1.792 ENTER", "1.7920"),
        ("6.135 S+", "3.0000"),
        ("1.884 ENTER", "1.8840"),
        ("6.313 S+", "4.0000"),
        ("1.943 ENTER", "1.9430"),
        ("6.713 S+", "5.0000"),
    ];

    /// <summary>Page 59: a data pair entered wrongly, taken out with Σ- and put in again.</summary>
    [Fact]
    public void CorrectingStatistics()
    {
        Check([.. KeysOnly(CoalAndElectricity), .. CoalCorrection]);
    }

    /// <summary>The correction on page 59. The examples up to page 66 use the corrected data.</summary>
    private static readonly (string Keys, string? Shows)[] CoalCorrection =
    [
        ("1.943 ENTER", "1.9430"),
        ("6.713 g S+", "4.0000"),
        ("1.946 ENTER", "1.9460"),
        ("6.713 S+", "5.0000"),
    ];

    /// <summary>
    /// Pages 60 to 66: the mean, standard deviation, line of best fit, estimate and
    /// correlation coefficient of the corrected data.
    /// </summary>
    [Fact]
    public void StatisticsOfTheCorrectedData()
    {
        Check(
        [
            .. KeysOnly(CoalAndElectricity),
            .. KeysOnly(CoalCorrection),
            ("g 0", "6.1352"),
            ("x<>y", "1.8316"),
            ("g .", "0.4287"),
            ("x<>y", "0.0800"),
            ("f S+", "0.7773"),
            ("x<>y", "0.1718"),
            ("7.1417", "7.1417"),
            ("f .", "2.0046"),
            ("x<>y", "0.9211"),
        ]);
    }

    // ---- Section 4: Display Control ----

    /// <summary>Page 68: fixed decimal display.</summary>
    [Fact]
    public void FixedDecimalDisplay()
    {
        Check(
        [
            ("123.45678 ENTER", "123.4568"),
            ("f 7 6", "123.456780"),
            ("f 7 0", "123."),
            ("f 7 4", "123.4568"),
        ]);
    }

    /// <summary>Pages 68 and 69: scientific notation display, and rounding past the digits it can show.</summary>
    [Fact]
    public void ScientificNotationDisplay()
    {
        Check(
        [
            ("123.4567895 ENTER", "123.4568"),
            ("f 8 2", "1.23 02"),
            ("f 8 4", "1.2346 02"),
            ("f 8 6", "1.234568 02"),
            ("f 8 7", "1.234567 02"),
            ("f 8 8", "1.234567 02"),
            ("f 8 9", "1.234567 02"),
        ]);
    }

    /// <summary>Pages 70 and 71: engineering notation display.</summary>
    [Fact]
    public void EngineeringNotationDisplay()
    {
        Check(
        [
            (".012345", "0.012345"),
            ("f 9 1", "12. -03"),
            ("f 9 3", "12.35 -03"),
            ("f 9 6", "12.34500-03"),
            ("f 9 0", "10. -03"),
            ("f 9 2", "12.3 -03"),
            ("10 *", "123. -03"),
        ]);
    }

    /// <summary>Page 71: keying in exponents, with Avogadro's number and Planck's constant.</summary>
    [Fact]
    public void KeyingInExponents()
    {
        Check(
        [
            ("95600 ENTER", "95,600.0000"),
            ("6.0222", "6.0222"),
            ("EEX", "6.0222 00"),
            ("26", "6.0222 26"),
            ("/", "1.5875 -22"),
            ("6.6262 EEX", "6.6262 00"),
            ("CHS", "6.6262 -00"),
            ("3", "6.6262 -03"),
            ("4", "6.6262 -34"),
            ("ENTER", "6.6262 -34"),
            ("50 *", "3.3131 -32"),
        ]);
    }

    /// <summary>Page 72: the mantissa of π, shown while PREFIX is held.</summary>
    [Fact]
    public void MantissaDisplay()
    {
        Check(
        [
            ("f CHS", "3.1416"),
            ("f bsp", "held 3141592654"),
        ]);
    }

    // ---- Section 5: Programming Basics ----

    /// <summary>Page 77: the MEM display with program memory cleared.</summary>
    [Fact]
    public void MemoryDisplay()
    {
        Check(
        [
            ("g RCL", "held P-63 r- .9"),
        ]);
    }

    /// <summary>
    /// Pages 80 to 83: the heat loss program keyed in again, stepping back and forward to
    /// read the keycodes.
    /// </summary>
    [Fact]
    public void KeycodesAndLineNumbers()
    {
        Check(
        [
            ("GTO . 000 g R/S", "000-"),
            ("f Rdn f SST A", "001-42,21,11"),
            ("3", "002- 3"),
            ("g SST", "001-42,21,11"),
            ("SST", "002- 3"),
            ("0", "003- 0"),
            ("*", "004- 20"),
            (".", "005- 48"),
            ("4", "006- 4"),
            ("7", "007- 7"),
            ("*", "008- 20"),
            ("g GSB", "009- 43 32"),
            ("g R/S", null),
        ]);
    }

    /// <summary>Pages 85 to 87: the area of a circle. Nothing is recorded until an instruction is complete.</summary>
    [Fact]
    public void AreaOfACircle()
    {
        Check(
        [
            .. CircleArea,
            ("7.5 f A", "176.7146"),
            ("9 f A", "254.4690"),
            ("15.3 f A", "735.4154"),
        ]);
    }

    /// <summary>The program on page 86, as it is keyed in.</summary>
    private static readonly (string Keys, string? Shows)[] CircleArea =
    [
        ("g R/S f Rdn", "000-"),
        ("f", "000-"),
        ("SST", "000-"),
        ("A", "001-42,21,11"),
        ("g sqrt", "002- 43 11"),
        ("f CHS", "003- 42 16"),
        ("*", "004- 20"),
        ("g GSB", "005- 43 32"),
        ("g R/S", null),
    ];

    /// <summary>Page 88: User mode, in which A to E need no shift and the top row's functions do.</summary>
    [Fact]
    public void UserMode()
    {
        Check(
        [
            .. KeysOnly(CircleArea),
            ("f RCL", null),
            ("7.5 A", "176.7146"),
            ("9 A", "254.4690"),
            ("15.3 A", "735.4154"),
            ("4 f sqrt", "2.0000"),
            ("1 f ex", "2.7183"),
            ("1 f 10x", "10.0000"),
            ("2 ENTER", "2.0000"),
            ("8 f yx", "256.0000"),
            (".5 f 1/x", "2.0000"),
            ("f RCL", "2.0000"),
        ]);
    }

    /// <summary>Pages 89 to 91: the volume of a can, stopping with R/S to show the area of its base.</summary>
    [Fact]
    public void PlannedStops()
    {
        Check(
        [
            ("g R/S f Rdn", "000-"),
            ("f SST A", "001-42,21,11"),
            ("g sqrt", "002- 43 11"),
            ("f CHS", "003- 42 16"),
            ("*", "004- 20"),
            ("R/S", "005- 31"),
            ("*", "006- 20"),
            ("g GSB", "007- 43 32"),
            ("g R/S", null),
            ("25 ENTER", "25.0000"),
            ("10 f A", "314.1593"),
            ("R/S", "7,853.9816"),
            ("8 ENTER", "8.0000"),
            ("4.5 f A", "63.6173"),
            ("R/S", "508.9380"),
        ]);
    }

    /// <summary>
    /// Pages 91 and 92: the same with a pause in place of the stop. The area shows for a
    /// second, and only the volume it ends on is checked.
    /// </summary>
    [Fact]
    public void Pauses()
    {
        Check(
        [
            ("g R/S f Rdn", "000-"),
            ("f SST A", "001-42,21,11"),
            ("g sqrt", "002- 43 11"),
            ("f CHS", "003- 42 16"),
            ("*", "004- 20"),
            ("f R/S", "005- 42 31"),
            ("*", "006- 20"),
            ("g GSB", "007- 43 32"),
            ("g R/S", null),
            ("20 ENTER", "20.0000"),
            ("15 f A", "14,137.1669"),
            ("10 ENTER", "10.0000"),
            ("5 f A", "785.3982"),
        ]);
    }

    /// <summary>
    /// Page 93: a storage register that would overflow gives Error 1 and is left as it was,
    /// and the number in the display comes back when the message is cleared. In a program
    /// the line that caused it is the one shown in Program mode. An underflow gives zero.
    /// </summary>
    [Fact]
    public void ErrorStops()
    {
        Check(
        [
            ("EEX 99 STO 1", "1.0000 99"),
            ("10 STO * 1", "Error 1"),
            ("bsp", "10.0000"),
            ("RCL 1", "1.0000 99"),
            ("EEX 99 CHS ENTER EEX 10 /", "0.0000"),
            ("g R/S f Rdn f SST A 1 0 STO * 1 5 g R/S", null),
            ("f A", "Error 1"),
            ("bsp g R/S", "004-44,20, 1"),
        ]);
    }

    /// <summary>
    /// Pages 94 and 95: the section's problems. The programs for the first two are not
    /// printed; the keycodes and line counts of the last two are read off the display.
    /// </summary>
    [Fact]
    public void ProgrammingBasicsProblems()
    {
        Check(
        [
            ("g R/S f Rdn f SST A 1.8 * 32 + g GSB", "009- 43 32"),
            ("f SST B 2 / SIN * 2 * g GSB g R/S", null),
            ("40 CHS f A", "-40.0000"),
            ("0 f A", "32.0000"),
            ("72 f A", "161.6000"),
            ("25 ENTER 30 f B", "12.9410"),
            ("50 ENTER 45 f B", "38.2683"),
            ("100 ENTER 90 f B", "141.4214"),
            ("g R/S f Rdn g yx", "001- 43 14"),
            ("f 3", "002- 42 3"),
            ("STO + 1", "003-44,40, 1"),
            ("SIN", "004- 23"),
            ("f SST D", "005-42,21,14"),
            ("STO ENTER", "006- 44 36"),
            ("f Rdn 2 ENTER 3 +", "004- 40"),
            ("f Rdn 10 STO 6 RCL 5 *", "005- 20"),
            ("f Rdn 100 STO 1 50 STO * 1 RCL 2 f CHS /", "010- 10"),
        ]);
    }

    // ---- Section 6: Program Editing ----

    /// <summary>Page 99: the Pythagorean theorem program, and a test case.</summary>
    [Fact]
    public void EditingExample()
    {
        Check(
        [
            .. Pythagoras,
            ("22 ENTER", "22.0000"),
            ("9", "9"),
            ("f E", "23.7697"),
        ]);
    }

    /// <summary>The program on page 99, as it is keyed in, ending in Run mode.</summary>
    private static readonly (string Keys, string? Shows)[] Pythagoras =
    [
        ("g R/S f Rdn", "000-"),
        ("f SST E", "001-42,21,15"),
        ("g sqrt", "002- 43 11"),
        ("x<>y", "003- 34"),
        ("g sqrt", "004- 43 11"),
        ("+", "005- 40"),
        ("sqrt", "006- 11"),
        ("g GSB", "007- 43 32"),
        ("g R/S", null),
    ];

    /// <summary>
    /// Page 100: the program run a step at a time. Each line shows while SST is held and is
    /// executed when it is let go.
    /// </summary>
    [Fact]
    public void SingleStepExecution()
    {
        // The run before it leaves the program at line 000, where stepping starts.
        Check(
        [
            .. KeysOnly(Pythagoras),
            ("22 ENTER 9 f E", null),
            ("22 ENTER", "22.0000"),
            ("9", "9"),
            ("SST", "held 001-42,21,15"),
            ("", "9.0000"),
            ("SST", "held 002- 43 11"),
            ("", "81.0000"),
            ("SST", "held 003- 34"),
            ("", "22.0000"),
            ("SST", "held 004- 43 11"),
            ("", "484.0000"),
            ("SST", "held 005- 40"),
            ("", "565.0000"),
            ("SST", "held 006- 11"),
            ("", "23.7697"),
            ("SST", "held 007- 43 32"),
            ("", "23.7697"),
        ]);
    }

    /// <summary>Page 101: stepping through the program in Program mode.</summary>
    [Fact]
    public void SteppingInProgramMode()
    {
        Check(
        [
            .. KeysOnly(Pythagoras),
            ("GTO . 000 g R/S", "000-"),
            ("SST", "001-42,21,15"),
            ("SST", "002- 43 11"),
            ("SST", "003- 34"),
            ("SST", "004- 43 11"),
            ("SST", "005- 40"),
            ("SST", "006- 11"),
            ("SST", "007- 43 32"),
            ("g R/S", null),
        ]);
    }

    /// <summary>
    /// Pages 102 to 105: three pauses inserted, working back from the end, and the program
    /// run again. Only the result it ends on is checked.
    /// </summary>
    [Fact]
    public void InsertingInstructions()
    {
        Check(
        [
            .. KeysOnly(Pythagoras),
            .. ThreePauses,
            ("GTO . 000 SST", "001-42,21,15"),
            ("SST", "002- 43 11"),
            ("SST", "003- 42 31"),
            ("SST", "004- 34"),
            ("SST", "005- 43 11"),
            ("SST", "006- 42 31"),
            ("SST", "007- 40"),
            ("SST", "008- 42 31"),
            ("SST", "009- 11"),
            ("SST", "010- 43 32"),
            ("g R/S", null),
            ("22 ENTER", "22.0000"),
            ("9", "9"),
            ("f E", "23.7697"),
        ]);
    }

    /// <summary>The insertions on pages 102 to 104, starting in Run mode and ending in Program mode.</summary>
    private static readonly (string Keys, string? Shows)[] ThreePauses =
    [
        ("GTO . 000", null),
        ("g R/S", "000-"),
        ("SST", "001-42,21,15"),
        ("SST", "002- 43 11"),
        ("SST", "003- 34"),
        ("SST", "004- 43 11"),
        ("SST", "005- 40"),
        ("f R/S", "006- 42 31"),
        ("GTO . 004", "004- 43 11"),
        ("f R/S", "005- 42 31"),
        ("g SST", "004- 43 11"),
        ("g SST", "003- 34"),
        ("g SST", "002- 43 11"),
        ("f R/S", "003- 42 31"),
    ];

    /// <summary>Pages 105 to 107: two of the pauses deleted, and the program run for another triangle.</summary>
    [Fact]
    public void DeletingInstructions()
    {
        Check(
        [
            .. KeysOnly(Pythagoras),
            .. KeysOnly(ThreePauses),
            ("g R/S GTO . 000 g R/S", "000-"),
            ("GTO . 006", "006- 42 31"),
            ("bsp", "005- 43 11"),
            ("GTO . 003", "003- 42 31"),
            ("bsp", "002- 43 11"),
            ("g R/S", null),
            ("17 ENTER 34", "34"),
            ("f E", "38.0132"),
        ]);
    }

    /// <summary>Pages 107 and 108: the first problem, a savings program at 7.5%, then altered to 8%.</summary>
    [Fact]
    public void FutureValueProblem()
    {
        Check(
        [
            ("g R/S f Rdn f SST A", "001-42,21,11"),
            ("f 7 2", "002-42, 7, 2"),
            ("1", "003- 1"),
            (".", "004- 48"),
            ("0", "005- 0"),
            ("7", "006- 7"),
            ("5", "007- 5"),
            ("x<>y", "008- 34"),
            ("yx", "009- 14"),
            ("*", "010- 20"),
            ("g GSB", "011- 43 32"),
            ("g R/S", null),
            ("1000 ENTER 5 f A", "1,435.63"),
            ("2300 ENTER 4 f A", "3,071.58"),
            ("g R/S GTO . 007 bsp", "006- 7"),
            ("bsp", "005- 0"),
            ("8", "006- 8"),
            ("g R/S", null),
            ("500 ENTER 4 f A", "680.24"),
            ("2000 ENTER 10 f A", "4,317.85"),
        ]);
    }

    /// <summary>
    /// Pages 108 and 109: the second problem, the time an object takes to fall, in meters and
    /// then altered for feet.
    /// </summary>
    [Fact]
    public void TimeOfFallProblem()
    {
        Check(
        [
            ("g R/S f Rdn f SST B", "001-42,21,12"),
            ("2", "002- 2"),
            ("*", "003- 20"),
            ("9", "004- 9"),
            (".", "005- 48"),
            ("8", "006- 8"),
            ("/", "007- 10"),
            ("sqrt", "008- 11"),
            ("g GSB", "009- 43 32"),
            ("g R/S", null),
            ("300.51 f B", "7.8313"),
            ("1000 f B", "14.2857"),
            ("g R/S GTO . 006 bsp bsp bsp", "003- 20"),
            ("32.174", "009- 4"),
            ("g R/S", null),
            ("550 f B", "5.8471"),
            ("1350 f B", "9.1607"),
        ]);
    }

    // ---- Section 7: Program Decisions and Control ----

    /// <summary>
    /// Pages 114 and 115: the square roots of 1 to 10, each shown in a pause, in a loop a
    /// conditional test ends. The counter left in R1 shows how far it went.
    /// </summary>
    [Fact]
    public void ConditionalLoopControl()
    {
        Check(
        [
            ("g R/S", "000-"),
            ("f Rdn", "000-"),
            ("f SST C", "001-42,21,13"),
            ("0", "002- 0"),
            ("STO 1", "003- 44 1"),
            ("f SST 0", "004-42,21, 0"),
            ("1", "005- 1"),
            ("STO + 1", "006-44,40, 1"),
            ("RCL 1", "007- 45 1"),
            ("f R/S", "008- 42 31"),
            ("sqrt", "009- 11"),
            ("f R/S", "010- 42 31"),
            ("g ENTER", "011- 43 36"),
            ("1", "012- 1"),
            ("0", "013- 0"),
            ("f *", "014- 42 20"),
            ("GTO 0", "015- 22 0"),
            ("g bsp", "016- 43 35"),
            ("g GSB", "017- 43 32"),
            ("g R/S", null),
            ("f C", "0.0000"),
            ("RCL 1", "10.0000"),
        ]);
    }

    /// <summary>Pages 116 to 118: miles to kilometers or back, with a flag remembering which was asked for.</summary>
    [Fact]
    public void UsingFlags()
    {
        Check(
        [
            ("g R/S", "000-"),
            ("f Rdn", "000-"),
            ("f SST A", "001-42,21,11"),
            ("g 5 0", "002-43, 5, 0"),
            ("GTO 1", "003- 22 1"),
            ("f SST B", "004-42,21,12"),
            ("g 4 0", "005-43, 4, 0"),
            ("f SST 1", "006-42,21, 1"),
            ("1", "007- 1"),
            (".", "008- 48"),
            ("6", "009- 6"),
            ("0", "010- 0"),
            ("9", "011- 9"),
            ("3", "012- 3"),
            ("g 6 0", "013-43, 6, 0"),
            ("GTO 2", "014- 22 2"),
            ("*", "015- 20"),
            ("g GSB", "016- 43 32"),
            ("f SST 2", "017-42,21, 2"),
            ("/", "018- 10"),
            ("g GSB", "019- 43 32"),
            ("g R/S", null),
            ("26", "26"),
            ("f A", "41.8418"),
            ("1.5", "1.5"),
            ("f B", "0.9321"),
        ]);
    }

    // ---- Section 8: Subroutines ----

    /// <summary>
    /// Pages 120 and 121: subroutines nested four deep return, and a fifth level gives
    /// Error 5. The handbook draws this; the program is ours.
    /// </summary>
    [Fact]
    public void SubroutineLimits()
    {
        Check(
        [
            ("g R/S f Rdn f SST A 1 GSB 1 g GSB f SST 1 1 + GSB 2 g GSB f SST 2 1 + GSB 3 g GSB", "014- 43 32"),
            ("f SST 3 1 + GSB 4 g GSB f SST 4 1 + g GSB f SST B GSB A g GSB", "026- 43 32"),
            ("g R/S", null),
            ("f A", "5.0000"),
            ("f B", "Error 5"),
        ]);
    }

    /// <summary>
    /// Pages 121 to 124: the average slope of y = x² - sin x between two points, with the
    /// expression in a subroutine. The handbook follows it through for 2 and 3.
    /// </summary>
    [Fact]
    public void SubroutineUsage()
    {
        Check(
        [
            ("g R/S f Rdn f SST C STO 0 x<>y STO - 0 GSB 0 CHS x<>y GSB 0 + RCL 0 / g GSB", "012- 43 32"),
            ("f SST 0 g sqrt g ENTER SIN - g GSB", "018- 43 32"),
            ("g R/S", null),
            ("2 ENTER 3 f C", "4.9826"),
            (".5 ENTER 1.25 f C", "1.7325"),
            ("2.52 ENTER 3.72 f C", "6.2226"),
            ("5 ENTER 7 f C", "11.9826"),
        ]);
    }

    /// <summary>Pages 125 and 126: one label used for both a program and a subroutine below it.</summary>
    [Fact]
    public void OneLabelUsedTwice()
    {
        Check(
        [
            ("g R/S", "000-"),
            ("f Rdn", "000-"),
            ("f SST A", "001-42,21,11"),
            ("g sqrt", "002- 43 11"),
            ("GSB A", "003- 32 11"),
            ("GSB A", "004- 32 11"),
            ("GSB A", "005- 32 11"),
            ("sqrt", "006- 11"),
            ("g GSB", "007- 43 32"),
            ("f SST A", "008-42,21,11"),
            ("x<>y", "009- 34"),
            ("g sqrt", "010- 43 11"),
            ("+", "011- 40"),
            ("g GSB", "012- 43 32"),
            ("g R/S", null),
            ("8 ENTER", "8.0000"),
            ("1.3 ENTER", "1.3000"),
            ("7.9 ENTER 4.3 f A", "12.1074"),
        ]);
    }

    // ---- Section 9: The Index Register ----

    /// <summary>Page 129: the table of what ISG and DSE do to the number in the Index register.</summary>
    [Fact]
    public void IncrementAndDecrementTable()
    {
        Check(
        [
            ("f 7 5 .00602 STO TAN f 6 RCL TAN", "2.00602"),
            ("f 6 RCL TAN", "4.00602"),
            ("f 6 RCL TAN", "6.00602"),
            ("f 6 RCL TAN", "8.00602"),
            ("6.00002 STO TAN f 5 RCL TAN", "4.00002"),
            ("f 5 RCL TAN", "2.00002"),
            ("f 5 RCL TAN", "0.00002"),
            ("f 5 RCL TAN", "-2.00002"),
        ]);
    }

    /// <summary>Page 130: with 5.01202 in the Index register, (i) stands for register 5.</summary>
    [Fact]
    public void IndirectAddressingExamples()
    {
        Check(
        [
            ("5.01202 STO TAN 3 STO COS RCL 5", "3.0000"),
            ("4 f SIN", "3.0000"),
            ("RCL 5", "4.0000"),
            ("STO + COS RCL 5", "8.0000"),
        ]);
    }

    /// <summary>
    /// Pages 130 and 131: GTO I goes to the label the Index register names, or to a line
    /// number when the register is negative. The handbook draws this; the program is ours.
    /// </summary>
    [Fact]
    public void IndirectBranching()
    {
        Check(
        [
            ("g R/S f Rdn f SST A GTO TAN 1 + 2 + f SST 5 3 +", "009- 40"),
            ("g R/S", null),
            ("5.01 STO TAN 0 ENTER f A", "3.0000"),
            ("5.01 CHS STO TAN 0 ENTER f A", "5.0000"),
            ("3 CHS STO TAN 0 ENTER f A", "6.0000"),
        ]);
    }

    /// <summary>
    /// Page 131: the indirect addressing table. 10 to 19 are registers .0 to .9 and labels
    /// A to E, and 20 is the Index register itself.
    /// </summary>
    [Fact]
    public void IndirectAddressingTable()
    {
        Check(
        [
            ("9 STO TAN 77 STO COS RCL 9", "77.0000"),
            ("10 STO TAN 88 STO COS RCL . 0", "88.0000"),
            ("19 STO TAN 99 STO COS RCL . 9", "99.0000"),
            ("20 STO TAN 55 STO COS RCL TAN", "55.0000"),
            ("g R/S f Rdn f SST B 7 g R/S", null),
            ("11 STO TAN GSB TAN", "7.0000"),
        ]);
    }

    /// <summary>
    /// Pages 132 to 134: the squares of the even numbers from 2 to 50, in a loop ISG
    /// controls. The pauses are passed over; the last square and the counter are checked.
    /// </summary>
    [Fact]
    public void LoopControlWithISG()
    {
        Check(
        [
            ("g R/S", "000-"),
            ("f Rdn", "000-"),
            ("f SST A", "001-42,21,11"),
            ("2", "002- 2"),
            (".", "003- 48"),
            ("0", "004- 0"),
            ("5", "005- 5"),
            ("0", "006- 0"),
            ("0", "007- 0"),
            ("2", "008- 2"),
            ("STO TAN", "009- 44 25"),
            ("f SST 1", "010-42,21, 1"),
            ("RCL TAN", "011- 45 25"),
            ("g STO", "012- 43 44"),
            ("f R/S", "013- 42 31"),
            ("g sqrt", "014- 43 11"),
            ("f R/S", "015- 42 31"),
            ("f 6", "016- 42 6"),
            ("GTO 1", "017- 22 1"),
            ("g GSB", "018- 43 32"),
            ("g R/S", null),
            ("f A", "2,500.0000"),
            ("f 7 5 RCL TAN", "52.05002"),
            ("f 7 4", "52.0500"),
        ]);
    }

    /// <summary>
    /// Page 134: past five digits the counter crowds out the decimal places that hold the
    /// test value and the increment, which changes what the next step counts by.
    /// </summary>
    [Fact]
    public void IncrementAndDecrementLimits()
    {
        Check(
        [
            ("99950.50055 STO TAN f 6 RCL TAN", "100,005.5006"),
            ("f 6 RCL TAN", "100,065.5006"),
            ("999945.5006 STO TAN f 6 RCL TAN", "1,000,005.501"),
            ("f 6 RCL TAN", "1,000,006.501"),
        ]);
    }

    /// <summary>Pages 134 and 135: storing in, recalling from and exchanging with the Index register.</summary>
    [Fact]
    public void DirectIndexRegisterOperations()
    {
        Check(
        [
            ("12345", "12,345"),
            ("STO TAN", "12,345.0000"),
            ("bsp", "0.0000"),
            ("RCL TAN", "12,345.0000"),
            ("bsp", "0.0000"),
            ("f 4", "12,345.0000"),
        ]);
    }

    /// <summary>
    /// Pages 135 and 136: storing, recalling, exchanging and dividing through the register
    /// the Index register names.
    /// </summary>
    [Fact]
    public void IndirectIndexRegisterOperations()
    {
        Check(
        [
            ("3 STO TAN", "3.0000"),
            ("7 sqrt", "2.6458"),
            ("STO COS", "2.6458"),
            ("bsp", "0.0000"),
            ("RCL COS", "2.6458"),
            ("bsp", "0.0000"),
            ("f SIN", "2.6458"),
            ("f SIN", "0.0000"),
            ("f CHS", "3.1416"),
            ("STO / COS", "3.1416"),
            ("RCL COS", "0.8422"),
        ]);
    }

    // ---- Section 10: Applications Programs ----

    /// <summary>The matrix algebra program on pages 142 and 143, lines 001 to 078.</summary>
    private static readonly (string Keys, string? Shows)[] MatrixMain =
    [
        ("g R/S f Rdn", "000-"),
        ("f SST 9 f 6 f R/S RCL COS * * + STO 0 g GSB", "009- 43 32"),
        ("f SST B RCL 9 RCL . 3 RCL . 2 RCL . 0 GSB 8", "015- 32 8"),
        ("RCL . 2 RCL 7 RCL 6 RCL . 3 GSB 8", "020- 32 8"),
        ("RCL 6 RCL . 0 RCL 9 RCL 7 GSB 8 GSB 2", "026- 32 2"),
        ("RCL . 1 RCL . 0 RCL 8 RCL . 3 GSB 8", "031- 32 8"),
        ("RCL 5 RCL . 3 RCL . 1 RCL 7 GSB 8", "036- 32 8"),
        ("RCL 8 RCL 7 RCL 5 RCL . 0 GSB 8 GSB 2", "042- 32 2"),
        ("RCL 8 RCL . 2 RCL . 1 RCL 9 GSB 8", "047- 32 8"),
        ("RCL . 1 RCL 6 RCL 5 RCL . 2 GSB 8", "052- 32 8"),
        ("RCL 5 RCL 9 RCL 8 RCL 6", "056- 45 6"),
        ("f SST 8 * Rdn * g Rdn - RCL 0 / g 6 0 GTO 1 R/S g GSB", "068- 43 32"),
        ("f SST 2 RCL 4 g 6 0 R/S", "072- 31"),
        ("f SST 3 1 STO TAN 0 STO 4 g GSB", "078- 43 32"),
    ];

    /// <summary>The determinant subroutine on pages 143 and 144, lines 079 to 102.</summary>
    private static readonly (string Keys, string? Shows)[] Determinant =
    [
        ("f SST A g 5 0 4 STO TAN 0 RCL . 0 RCL . 2 GSB 9", "086- 32 9"),
        ("RCL 8 RCL . 3 GSB 9 RCL 9 RCL . 1 GSB 9 CHS", "093- 16"),
        ("RCL 7 RCL . 2 GSB 9 RCL 5 RCL . 3 GSB 9 RCL 6 RCL . 1 GSB 9", "102- 32 9"),
    ];

    /// <summary>
    /// The determinant subroutine deleted and the simultaneous equations subroutine on
    /// page 144 keyed in its place, starting and ending in Run mode.
    /// </summary>
    private static readonly (string Keys, string? Shows)[] SimultaneousEquations =
    [
        ("g GSB g SST g R/S", "102- 32 9"),
        ("bsp bsp bsp bsp bsp bsp bsp bsp bsp bsp bsp bsp bsp bsp bsp bsp bsp bsp bsp bsp bsp bsp bsp bsp", "078- 43 32"),
        ("f SST 1 RCL COS * STO + 4 f 6 f R/S g GSB", "085- 43 32"),
        ("f SST C g 4 0 STO 3 Rdn STO 2 Rdn STO 1 GSB 3 GSB B g 5 0 RCL 4", "096- 45 4"),
        ("g R/S", null),
    ];

    /// <summary>Pages 146 and 147: the inverse of a 2 by 2 matrix, then the equations it stands for.</summary>
    [Fact]
    public void MatrixAlgebraInverse()
    {
        Check(
        [
            .. KeysOnly(MatrixMain),
            .. KeysOnly(Determinant),
            ("g R/S f RCL f 7 4", null),
            ("14 STO 5 8 CHS STO 6 0 STO 7 8 CHS STO 8 12 STO 9", "12.0000"),
            ("0 STO . 0 STO . 1 STO . 2 1 STO . 3", "1.0000"),
            ("A", "104.0000"),
            ("B", "0.1154"),
            ("R/S", "0.0769"),
            ("R/S", "0.0000"),
            ("R/S", "0.0769"),
            ("R/S", "0.1346"),
            ("R/S", "0.0000"),
            ("R/S", "0.0000"),
            ("R/S", "0.0000"),
            ("R/S", "1.0000"),
            .. SimultaneousEquations,
            ("20 ENTER 5 ENTER 0 C", "2.6923"),
            ("R/S", "2.2115"),
            ("R/S", "0.0000"),
        ]);
    }

    /// <summary>Pages 147 and 148: the loop currents of a circuit, from three equations.</summary>
    [Fact]
    public void MatrixAlgebraLoopCurrents()
    {
        Check(
        [
            .. KeysOnly(MatrixMain),
            .. KeysOnly(Determinant),
            ("g R/S f RCL f 7 4", null),
            ("19 STO 5 4 CHS STO 6 15 CHS STO 7", "-15.0000"),
            ("4 CHS STO 8 22 STO 9 10 CHS STO . 0", "-10.0000"),
            ("15 CHS STO . 1 10 CHS STO . 2 26 STO . 3", "26.0000"),
            ("A", "2,402.0000"),
            .. SimultaneousEquations,
            ("40 ENTER 0 ENTER 0 C", "7.8601"),
            ("R/S", "4.2298"),
            ("R/S", "6.1615"),
        ]);
    }

    /// <summary>
    /// Pages 150 to 153: three equations in three unknowns by Cramer's rule. The second
    /// example keys in only the elements that changed.
    /// </summary>
    [Fact]
    public void SystemsOfLinearEquations()
    {
        Check(
        [
            ("g R/S f Rdn", "000-"),
            ("f SST A 1 . 0 0 9 STO TAN", "007- 44 25"),
            ("f SST 2 RCL TAN g STO f R/S RCL COS R/S STO COS f 6 GTO 2 GSB 0 STO 0 R/S", "019- 31"),
            ("f SST 0 0 STO TAN RCL 6 RCL 8 GSB 9 RCL 4 RCL 9 GSB 9 RCL 5 RCL 7 GSB 9 CHS", "032- 16"),
            ("RCL 3 RCL 8 GSB 9 RCL 1 RCL 9 GSB 9 RCL 2 RCL 7", "040- 45 7"),
            ("f SST 9 f 5 f R/S RCL COS * * + g GSB", "048- 43 32"),
            ("f SST B STO . 3 Rdn STO . 2 Rdn STO . 1 1 GSB 7 R/S 4 GSB 7 R/S 7 GSB 7 R/S", "063- 31"),
            ("f SST 7 STO . 4 STO TAN GSB 8 GSB 0 RCL 0 / STO . 0 RCL . 4 STO TAN GSB 8 RCL . 0 g GSB", "076- 43 32"),
            ("f SST 8 RCL . 1 f SIN STO . 1 f 6 f R/S RCL . 2 f SIN STO . 2 f 6 f R/S", "087- 42 31"),
            ("RCL . 3 f SIN STO . 3 g GSB", "091- 43 32"),
            ("g R/S f x<>y f RCL f 7 4", null),
            ("A", "0.0000"),
            ("19 R/S", "0.0000"),
            ("4 CHS R/S", "0.0000"),
            ("15 CHS R/S", "0.0000"),
            ("4 CHS R/S", "0.0000"),
            ("22 R/S", "0.0000"),
            ("10 CHS R/S", "0.0000"),
            ("15 CHS R/S", "0.0000"),
            ("10 CHS R/S", "0.0000"),
            ("26 R/S", "2,402.0000"),
            ("40 ENTER 0 ENTER 0 B", "7.8601"),
            ("R/S", "4.2298"),
            ("R/S", "6.1615"),
            ("A", "19.0000"),
            ("R/S", "-4.0000"),
            ("5 R/S", "-15.0000"),
            ("R/S", "-4.0000"),
            ("R/S", "22.0000"),
            ("12 CHS R/S", "-10.0000"),
            ("8 R/S", "-15.0000"),
            ("4 R/S", "-10.0000"),
            ("R/S", "26.0000"),
            ("3 R/S", "-264.0000"),
            ("5 ENTER 3 CHS ENTER 4 B", "-1.6667"),
            ("R/S", "-4.4091"),
            ("R/S", "4.7576"),
        ]);
    }

    /// <summary>Pages 154 to 158: Newton's method, finding a root of x⁶ - x - 1 from a guess of 2.</summary>
    [Fact]
    public void NewtonsMethod()
    {
        Check(
        [
            ("g R/S f Rdn", "000-"),
            ("f SST A EEX CHS 5 STO 0 EEX CHS 8 STO 3 STO 4 R/S STO 3 R/S STO 4 g bsp g GSB", "016- 43 32"),
            ("f SST B STO 2 STO * 0 5 0 STO TAN GSB 1 RCL 2 g GSB", "025- 43 32"),
            ("f SST 1 RCL 2 STO 1 GSB C STO 2 RCL 0 RCL 1 + GSB C RCL 2 -", "036- 30"),
            ("g + STO . 9 RCL 2 x<>y / RCL 0 * CHS RCL 1 + STO 2", "047- 44 2"),
            ("g ENTER - STO 0 f 5 GTO 2 GSB 9", "053- 32 9"),
            ("f SST 2 RCL 2 GSB C g CHS RCL 3 x<>y f * GTO 1", "061- 22 1"),
            ("RCL 4 RCL 0 g CHS f / g GSB GTO 1 f SST C", "068-42,21,13"),
            ("g R/S GTO C g R/S", "068-42,21,13"),
            ("STO 5 6 yx RCL 5 - 1 -", "075- 30"),
            ("g R/S f 7 9 f RCL", null),
            ("A", "0.000000010"),
            ("2 B", "1.134724138"),
            ("C", "-0.000000004"),
        ]);
    }

    /// <summary>
    /// Pages 159 to 162: integrating a function known at nine points, by the trapezoidal
    /// rule and by Simpson's. Each press of B finds the next of the program's three labels B.
    /// </summary>
    [Fact]
    public void NumericalIntegrationByDiscretePoints()
    {
        Check(
        [
            ("g R/S f Rdn", "000-"),
            ("f SST A STO 4 R/S f SST B STO 0 STO 5 0 STO 3 f SST 1 R/S", "010- 31"),
            ("f SST B STO 1 GSB 2 ENTER + STO + 5 1 STO + 3 RCL 3 R/S", "020- 31"),
            ("f SST B STO 1 GSB 2 STO + 5 1 STO + 3 RCL 3 GTO 1", "028- 22 1"),
            ("f SST C 2 RCL 0 GTO 0 f SST D RCL 3 GSB 3 3 RCL 5", "037- 45 5"),
            ("f SST 0 RCL 1 - RCL 4 * x<>y / R/S", "045- 31"),
            ("f SST 2 ENTER + STO + 0 g GSB", "050- 43 32"),
            ("f SST 3 2 / f STO g + g GSB 0 / g GSB", "059- 43 32"),
            ("g R/S f 7 2 f RCL", null),
            (".25 A", "0.25"),
            ("2 B", "0.00"),
            ("2.8 B", "1.00"),
            ("3.8 B", "2.00"),
            ("5.2 B", "3.00"),
            ("7 B", "4.00"),
            ("9.2 B", "5.00"),
            ("12.1 B", "6.00"),
            ("15.6 B", "7.00"),
            ("20 B", "8.00"),
            ("C", "16.68"),
            ("D", "16.58"),
        ]);
    }

    /// <summary>The curve fitting program on pages 164 and 165, ending in Run mode with User mode set.</summary>
    private static readonly (string Keys, string? Shows)[] CurveFitting =
    [
        ("g R/S f Rdn", "000-"),
        ("f SST A f x<>y f 7 2 ENTER ENTER 6 + STO TAN Rdn g 4 0 g 4 1 GTO TAN", "012- 22 25"),
        ("f SST 7 g 5 1 GTO 9 f SST 8 g 5 0 f SST 9 R/S", "019- 31"),
        ("g 6 0 g ex x<>y g 6 1 g ex RCL 6 g - GTO 6 Rdn S+ GTO 9", "030- 22 9"),
        ("f SST 6 Rdn 0 STO 6 Rdn g S+ GTO 9", "037- 22 9"),
        ("f SST B f S+ g 6 0 ex R/S x<>y R/S f . x<>y g sqrt g GSB", "048- 43 32"),
        ("f SST D 1 STO 6 GTO 9", "052- 22 9"),
        ("f SST C g 6 1 g ex f . g 6 0 ex", "058- 12"),
        ("g R/S f RCL", null),
    ];

    /// <summary>Pages 166 and 167: an exponential curve fitted to five points.</summary>
    [Fact]
    public void ExponentialCurveFit()
    {
        Check(
        [
            .. CurveFitting,
            ("1 A", "1.00"),
            (".72 ENTER 2.16 R/S", "1.00"),
            ("1.31 ENTER 1.61 R/S", "2.00"),
            ("1.95 ENTER 1.16 R/S", "3.00"),
            ("2.58 ENTER .85 R/S", "4.00"),
            ("3.14 ENTER .5 R/S", "5.00"),
            ("B", "3.45"),
            ("R/S", "-0.58"),
            ("R/S", "0.98"),
            ("1.5 C", "1.44"),
        ]);
    }

    /// <summary>Pages 167 and 168: a logarithmic curve.</summary>
    [Fact]
    public void LogarithmicCurveFit()
    {
        Check(
        [
            .. KeysOnly(CurveFitting),
            ("2 A", "2.00"),
            ("3 ENTER 1.5 R/S", "1.00"),
            ("4 ENTER 9.3 R/S", "2.00"),
            ("6 ENTER 23.4 R/S", "3.00"),
            ("10 ENTER 45.8 R/S", "4.00"),
            ("12 ENTER 60.1 R/S", "5.00"),
            ("B", "-47.02"),
            ("R/S", "41.39"),
            ("R/S", "0.98"),
            ("8 C", "39.06"),
            ("14.5 C", "63.67"),
        ]);
    }

    /// <summary>Page 168: a power curve.</summary>
    [Fact]
    public void PowerCurveFit()
    {
        Check(
        [
            .. KeysOnly(CurveFitting),
            ("3 A", "3.00"),
            ("1.3 ENTER 3.74 R/S", "1.00"),
            ("2.6 ENTER 6.15 R/S", "2.00"),
            ("4 ENTER 7.21 R/S", "3.00"),
            ("5.4 ENTER 8.03 R/S", "4.00"),
            ("7.1 ENTER 8.84 R/S", "5.00"),
            ("B", "3.49"),
            ("R/S", "0.50"),
            ("R/S", "0.97"),
        ]);
    }

    /// <summary>
    /// Pages 169 to 176: triangle solutions. The first example gives two sides and the angle
    /// between them; the second two sides and an adjacent angle, which has two answers.
    /// </summary>
    [Fact]
    public void TriangleSolutions()
    {
        Check(
        [
            ("g R/S f Rdn", "000-"),
            ("f SST A STO 5 Rdn STO 3 Rdn STO 1 RCL 3 g EEX g sqrt RCL 5 g sqrt -", "012- 30"),
            ("RCL 1 RCL 3 * 2 * / g COS STO 2 GTO 0", "021- 22 0"),
            ("f SST B STO 2 Rdn STO 1 Rdn STO 6 SIN RCL 2 RCL 6 + SIN / RCL 1 * STO 3 GTO 0", "037- 22 0"),
            ("f SST C STO 4 Rdn STO 2 Rdn STO 1 RCL 4 RCL 2 + SIN RCL 4 SIN / RCL 1 * STO 3 GTO 0", "054- 22 0"),
            ("f SST E STO 4 Rdn STO 3 Rdn STO 1 RCL 3 RCL 4 SIN RCL 1 / * g SIN RCL 4 + GSB 9 STO 2 GSB 0", "072- 32 0"),
            ("RCL 1 RCL 3 f / GTO 8 2 R/S RCL 6 GSB 9 STO 6 RCL 4 + GSB 9 STO 2 GTO 0", "086- 22 0"),
            ("f SST D STO 3 Rdn STO 2 Rdn STO 1", "092- 44 1"),
            ("f SST 0 RCL 2 RCL 1 f EEX RCL 3 x<>y - g EEX STO 5 x<>y STO 4 RCL 2 + GSB 9 STO 6", "107- 44 6"),
            ("SIN * RCL 1 * 2 / STO 0 . 0 0 6 STO TAN", "119- 44 25"),
            ("f SST 2 RCL COS R/S f 6 GTO 2 f SST 8 g bsp g GSB f SST 9 COS CHS g COS", "131- 43 24"),
            ("g R/S f 7 2 f RCL", null),
            ("171.63 ENTER", "171.63"),
            ("98.12 g 2 ENTER", "98.20"),
            ("297.35 D", "25,256.21"),
            ("R/S", "171.63"),
            ("R/S", "98.20"),
            ("R/S", "297.35"),
            ("R/S", "27.83"),
            ("R/S", "363.91"),
            ("R/S", "53.97"),
            ("25.6 ENTER", "25.60"),
            ("32.8 ENTER", "32.80"),
            ("42.3 E", "410.85"),
            ("R/S", "25.60"),
            ("R/S", "78.12"),
            ("R/S", "32.80"),
            ("R/S", "42.30"),
            ("R/S", "37.22"),
            ("R/S", "59.58"),
            ("R/S", "2.00"),
            ("R/S", "124.68"),
            ("R/S", "25.60"),
            ("R/S", "17.28"),
            ("R/S", "32.80"),
            ("R/S", "42.30"),
            ("R/S", "11.30"),
            ("R/S", "120.42"),
        ]);
    }

    /// <summary>Pages 176 to 182: t statistics, for paired observations and then for two means.</summary>
    [Fact]
    public void TStatistics()
    {
        Check(
        [
            ("g R/S f Rdn", "000-"),
            ("f SST A - S+ R/S f SST C g 0 STO 6 R/S g . R/S RCL 6 RCL 0 sqrt * x<>y / R/S RCL 0 1 - R/S GTO C", "022- 22 13"),
            ("f SST B S+ R/S RCL 1 STO . 1 RCL 2 STO . 2 RCL 0 STO . 0 0 f GSB R/S", "034- 31"),
            ("f SST D STO 6 RCL . 1 RCL . 2 STO 4 x<>y STO 3 g 0 STO 8 x<>y RCL 0 * RCL . 0 / STO 7", "049- 44 7"),
            ("x<>y - RCL 6 - RCL 4 RCL 3 RCL 7 * - RCL 2 + RCL 1 RCL 8 * -", "064- 30"),
            ("RCL 0 RCL . 0 + 2 - STO 9 / sqrt RCL 0 1/x RCL . 0 1/x + sqrt * / R/S RCL 9 R/S RCL 6 GTO D", "085- 22 14"),
            ("g R/S f 7 4 f RCL f x<>y", null),
            ("14 ENTER 17 A", "1.0000"),
            ("17 ENTER 15 A", "2.0000"),
            ("17 ENTER 15 - g S+", "1.0000"),
            ("17.5 ENTER 20.7 A", "2.0000"),
            ("17 ENTER 21.6 A", "3.0000"),
            ("17.5 ENTER 20.9 A", "4.0000"),
            ("15.4 ENTER 17.2 A", "5.0000"),
            ("C", "-3.2000"),
            ("R/S", "1.0000"),
            ("R/S", "-7.1554"),
            ("R/S", "4.0000"),
            ("f x<>y", null),
            ("79 B 84 B 99 B 99 g S+", "2.0000"),
            ("108 B 114 B 120 B 103 B 122 B 120 B", "8.0000"),
            ("R/S", "0.0000"),
            ("91 B 103 B 90 B 113 B 108 B 87 B 100 B 80 B 99 B 54 B", "10.0000"),
            ("0 D", "1.7316"),
            ("R/S", "16.0000"),
        ]);
    }

    /// <summary>
    /// Pages 182 to 185: the chi-square statistic, with unequal and then equal expected
    /// frequencies.
    /// </summary>
    [Fact]
    public void ChiSquareEvaluation()
    {
        Check(
        [
            ("g R/S f Rdn", "000-"),
            ("f SST A g 5 0 f SST 0 ENTER Rdn - g sqrt g Rdn / g 6 0 CHS STO + 1 1 g 6 0 CHS STO + 0 RCL 0 R/S", "018- 31"),
            ("f SST C RCL 1 R/S GTO C f SST B S+ R/S", "025- 31"),
            ("f SST D RCL 0 RCL 2 * RCL 1 / RCL 1 - R/S RCL 1 RCL 0 / R/S GTO D f SST E g 4 0 GTO 0", "042- 22 0"),
            ("g R/S f x<>y f 7 4 f RCL", null),
            ("8 ENTER 9.6 A", "1.0000"),
            ("50 ENTER 46.75 A", "2.0000"),
            ("47 ENTER 51.85 A", "3.0000"),
            ("56 ENTER 54.4 A", "4.0000"),
            ("100 ENTER A", "5.0000"),
            ("100 ENTER E", "4.0000"),
            ("5 ENTER 8.25 A", "5.0000"),
            ("14 ENTER 9.15 A", "6.0000"),
            ("C", "4.8444"),
            ("f x<>y", null),
            ("25 B 17 B 19 B", "3.0000"),
            ("19 g S+", "2.0000"),
            ("15 B 23 B 24 B", "5.0000"),
            ("16 B", "6.0000"),
            ("D", "5.0000"),
            ("R/S", "20.0000"),
        ]);
    }

    /// <summary>
    /// Pages 185 to 194: annuities and compound amounts, the five examples one after the
    /// other. R/S after the interest rate switches between annuity due (0) and ordinary
    /// annuity (1), so where the mode is already the other one it is pressed twice.
    /// </summary>
    [Fact]
    public void AnnuitiesAndCompoundAmounts()
    {
        Check(
        [
            ("g R/S f Rdn", "000-"),
            ("f SST A f 7 2 STO 2 f SST 4 R/S 0 g 6 0 1 g 5 0 g + g 4 0 GTO 4", "012- 22 4"),
            ("f SST B STO 1 R/S GSB 1 RCL 5 g ENTER - RCL 3 g ENTER + / CHS g ex RCL 6 g ex / STO 1 g GSB", "030- 43 32"),
            ("f SST C STO 3 R/S GSB 1 GSB 2 CHS STO 3 g GSB", "038- 43 32"),
            ("f SST D STO 4 R/S 1 STO 4 GSB 1 1/x RCL 3 GSB 2 * CHS STO 4 g GSB", "051- 43 32"),
            ("f SST E STO 5 R/S GSB 1 RCL 3 + RCL 7 / CHS STO 5 g GSB", "062- 43 32"),
            ("f SST 1 1 RCL 2 g yx STO 8 1 STO 0 + STO 6 g 6 0 STO 0 RCL 1 CHS yx STO 7", "077- 44 7"),
            ("1 x<>y - RCL 4 RCL 8 / RCL 0 * * g GSB f SST 2 RCL 5 RCL 7 * +", "092- 40"),
            ("g R/S f RCL", null),
            // Example 1: $155 at 5.75%, compounded monthly for 9 years.
            ("f x<>y", null),
            ("5.75 ENTER 12 / A", "0.48"),
            ("R/S", "0.00"),
            ("9 ENTER 12 * B", "108.00"),
            ("155 CHS C", "-155.00"),
            ("E R/S", "259.74"),
            // Example 2: the payment on a 30 year, 13% mortgage of $30,000.
            ("f x<>y", null),
            ("13 ENTER 12 / A", "1.08"),
            ("R/S", "1.00"),
            ("30 ENTER 12 * B", "360.00"),
            ("30000 C", "30,000.00"),
            ("D R/S", "-331.86"),
            // Example 3: the balloon payment on a $3,600 loan.
            ("f x<>y", null),
            ("10 ENTER 12 / A", "0.83"),
            ("R/S", "0.00"),
            ("R/S", "1.00"),
            ("36 B", "36.00"),
            ("3600 CHS C", "-3,600.00"),
            ("100 D E R/S", "675.27"),
            // Example 4: remaining balances and accrued interest on a $50,000 loan.
            ("f x<>y", null),
            ("360 B", "360.00"),
            ("14 ENTER 12 / A", "1.17"),
            ("R/S", "0.00"),
            ("R/S", "1.00"),
            ("50000 CHS C", "-50,000.00"),
            ("D R/S", "592.44"),
            ("24 B E R/S", "49,749.56"),
            ("STO 9", null),
            ("12 B E R/S", "49,883.48"),
            ("RCL 9 -", "133.92"),
            ("RCL 4 12 *", "7,109.23"),
            ("x<>y -", "6,975.31"),
            // Example 5: the payment on a lease, an annuity due.
            ("f x<>y", null),
            ("13 ENTER 12 / A", "1.08"),
            ("R/S", "0.00"),
            ("5 ENTER 12 * B", "60.00"),
            ("63000 CHS C", "-63,000.00"),
            ("10000 E D R/S", "1,300.16"),
            ("70000 CHS C", "-70,000.00"),
            ("D R/S", "1,457.73"),
        ]);
    }

    /// <summary>
    /// Pages 194 to 205: Submarine Hunt. The submarine's position comes from the random
    /// number generator, so both games play out as printed only if the generator matches.
    /// A hit blinks through four pauses and ends on 0.111111111.
    /// </summary>
    [Fact]
    public void SubmarineHunt()
    {
        Check(
        [
            ("g R/S f Rdn", "000-"),
            ("f SST C 1 STO 0 g 4 0 g GSB", "005- 43 32"),
            ("f SST E f x<>y g 5 0 STO ENTER GSB 9 STO 1 GSB 9 STO 2 f 7 0 g bsp g GSB", "016- 43 32"),
            ("f SST A 1 STO + 7 Rdn g 4 1 GSB 6 g - GTO 0 1 STO 5 GSB 5 g GSB", "028- 43 32"),
            ("f SST 0 9 1/x f 7 3 f R/S f 7 5 f R/S f 7 7 f R/S f 7 9 f R/S g GSB", "040- 43 32"),
            ("f SST B 1 STO + 8 Rdn f 7 0 g 5 1 GSB 6 RCL 0 STO 5 g 6 0 GSB 5 RCL 3 g GSB", "053- 43 32"),
            ("f SST 5 GSB 9 4 x<>y f * GTO 0 RCL 5 CHS GTO 1 f SST 0 RCL 5", "064- 45 5"),
            ("f SST 1 STO 6 GSB 9 5 f * GTO 0 RCL 1 GSB 1 STO 1 GTO 2", "074- 22 2"),
            ("f SST 0 RCL 2 GSB 1 STO 2 GTO 2", "079- 22 2"),
            ("f SST 1 RCL 6 + g / GTO 0 9 x<>y f / g GSB f SST 0 RCL 6 2 * - g GSB", "094- 43 32"),
            ("f SST 2 RCL 3 f 7 0 g GSB", "098- 43 32"),
            ("f SST 6 RCL 2 - x<>y RCL 1 - g EEX STO 4 g 6 1 GTO 0 1 -", "110- 30"),
            ("f SST 0 . 9 - g / GTO 0 0 GTO 1 f SST 0 1 f SST 1 STO 3 g GSB", "123- 43 32"),
            ("f SST D f 7 2 RCL 7 RCL 8 EEX 2 / + g GSB", "132- 43 32"),
            ("f SST 9 f ENTER 1 0 * g STO g GSB", "139- 43 32"),
            ("g R/S f RCL", null),
            (".58 E", "0."),
            ("3 ENTER 8 B", "1."),
            ("4 ENTER 7 B", "0."),
            ("2 ENTER 9 B", "0."),
            ("4 ENTER 9 B", "1."),
            ("4 ENTER 9 A", "0.111111111"),
            (".6 E", "0."),
            ("C", "1."),
            ("7 ENTER 4 B", "1."),
            ("6 ENTER 4 B", "0."),
            ("7 ENTER 3 B", "1."),
            ("8 ENTER 3 A", "0.111111111"),
        ]);
    }

    // ---- Appendix A: Error Conditions ----

    /// <summary>Page 219: the operations that give Error 0. The key after an error only clears it.</summary>
    [Fact]
    public void ImproperMathematicalOperations()
    {
        Check(
        [
            ("5 ENTER 0 /", "Error 0"),
            ("bsp 0 ENTER 0 yx", "Error 0"),
            ("bsp 0 ENTER 1 CHS yx", "Error 0"),
            ("bsp 2 CHS ENTER .5 yx", "Error 0"),
            ("bsp 4 CHS sqrt", "Error 0"),
            ("bsp 0 1/x", "Error 0"),
            ("bsp 0 g 10x", "Error 0"),
            ("bsp 1 CHS g ex", "Error 0"),
            ("bsp 2 g SIN", "Error 0"),
            ("bsp 2 CHS g COS", "Error 0"),
            ("bsp 0 STO / 1", "Error 0"),
            ("bsp 0 ENTER 5 g 1/x", "Error 0"),
            ("bsp .5 g GTO COS", "Error 0"),
            ("bsp 2 g GTO TAN", "Error 0"),
            ("bsp 5.5 ENTER 2 g 1", "Error 0"),
            ("bsp 5 ENTER 2 CHS g 1", "Error 0"),
            ("bsp 2 ENTER 5 g 1", "Error 0"),
            ("bsp EEX 10 ENTER g 1", "Error 0"),
            ("bsp 2 ENTER 5 f 1", "Error 0"),
        ]);
    }

    /// <summary>Pages 219 and 220: the other errors.</summary>
    [Fact]
    public void OtherErrors()
    {
        Check(
        [
            ("EEX 99 STO 1 10 STO * 1", "Error 1"),
            ("bsp f GSB g 0", "Error 2"),
            ("bsp 1 S+ g .", "Error 2"),
            ("bsp 1 f .", "Error 2"),
            ("bsp f S+", "Error 2"),
            ("bsp 25 STO TAN RCL COS", "Error 3"),
            ("bsp GTO . 050", "Error 4"),
            ("bsp f A", "Error 4"),
            ("bsp g 4 2", "Error 6"),
            ("bsp g R/S f SST A GSB A g R/S f A", "Error 5"),
        ]);
    }

    // ---- Appendix B: Stack Lift and LAST X ----

    /// <summary>
    /// Page 222: ENTER, CLx and Σ+ disable the stack lift, so the number keyed in next
    /// writes over the one in the display and the angle stays in Y.
    /// </summary>
    [Fact]
    public void StackLift()
    {
        Check(
        [
            ("4", "4"),
            ("ENTER", "4.0000"),
            ("3", "3"),
            ("g EEX", "5.0000"),
            ("g bsp", "0.0000"),
            ("7", "7"),
            ("S+", "1.0000"),
            ("9", "9"),
            ("x<>y", "53.1301"),
        ]);
    }

    // ---- Appendix C: How Automatic Memory Reallocation Operates ----

    /// <summary>
    /// Pages 227 and 228: what MEM shows with 44, 173 and 198 lines of program memory
    /// occupied, and (page 105) Error 4 when a 204th line is keyed in.
    /// </summary>
    [Fact]
    public void MemoryReallocation()
    {
        Check(
        [
            ("g R/S f Rdn", "000-"),
            ("+ + + + + + + + + + + + + + + + + + + + + + + + +", "025- 40"),
            ("+ + + + + + + + + + + + + + + + + + +", "044- 40"),
            ("g RCL", "held P-19 r- .9"),
            ("+ + + + + + + + + + + + + + + + + + + + + + + + +", "069- 40"),
            ("+ + + + + + + + + + + + + + + + + + + + + + + + +", "094- 40"),
            ("+ + + + + + + + + + + + + + + + + + + + + + + + +", "119- 40"),
            ("+ + + + + + + + + + + + + + + + + + + + + + + + +", "144- 40"),
            ("+ + + + + + + + + + + + + + + + + + + + + + + + +", "169- 40"),
            ("+ + + +", "173- 40"),
            ("g RCL", "held P-02 r- 3"),
            ("+ + + + + + + + + + + + + + + + + + + + + + + + +", "198- 40"),
            ("g RCL", "held P-05 r-"),
            ("+ + + + +", "203- 40"),
            ("+", "Error 4"),
        ]);
    }

    // ---- Appendix D: Battery, Warranty, and Service Information ----

    /// <summary>
    /// Page 234: with the calculator off, ON held while × is pressed runs the self-test,
    /// which ends with every segment and status indicator lit.
    /// </summary>
    [Fact]
    public void SelfTest()
    {
        var calculator = new Calculator();
        calculator.Press(Key.On);
        calculator.KeyDown(Key.On);
        calculator.KeyDown(Key.Multiply);
        calculator.KeyUp();
        Assert.Equal("-8,8,8,8,8,8,8,8,8,8,", calculator.Display.Text);
    }
}
