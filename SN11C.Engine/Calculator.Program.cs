// -----------------------------------------------------------------------------
// Copyright © 2026 GigaRip LLC.
//
// Licensed under the MIT License or the Apache License, Version 2.0, at your
// option. See LICENSE-MIT and LICENSE-APACHE in the repository root.
//
// SPDX-License-Identifier: MIT OR Apache-2.0
// -----------------------------------------------------------------------------

namespace SN11C.Engine;

/// <summary>Keystroke programming: memory, editing, and execution.</summary>
public sealed partial class Calculator
{
    /// <summary>Subroutines can be nested four deep.</summary>
    public const int MaxReturns = 4;

    // ---- Memory allocation ----

    /// <summary>
    /// Storage registers given over to program lines: one for every seven lines past the
    /// first 63, taken from R.9 downward.
    /// </summary>
    public int RegistersTaken => Math.Max(0, (Program.Count - FreeLines + LinesPerRegister - 1) / LinesPerRegister);

    /// <summary>The number of the highest storage register left, or -1 when programs have them all.</summary>
    public int HighestRegister => Registers.Length - 1 - RegistersTaken;

    /// <summary>Lines that can be keyed in before another register is taken.</summary>
    public int LinesBeforeNextRegister => FreeLines + RegistersTaken * LinesPerRegister - Program.Count;

    // ---- Program mode: keying in and editing ----

    /// <summary>Records an instruction, or carries out one of the functions that edit the program.</summary>
    private bool ProgramEntry(Op op)
    {
        switch (op.Kind)
        {
            case OpKind.ProgramMode:
                ProgramMode = false;
                break;
            case OpKind.Sst:
                Pc = Pc >= Program.Count ? 0 : Pc + 1;
                break;
            case OpKind.Bst:
                Pc = Pc == 0 ? Program.Count : Pc - 1;
                break;
            case OpKind.Backspace:
                if (Pc > 0)
                {
                    Program.RemoveAt(Pc - 1);
                    Pc -= 1;
                    // A line deleted drops pending returns, as one keyed in does.
                    ReturnStack = [];
                }
                break;
            case OpKind.ClearProgram:
                Program = [];
                ResetProgramPosition();
                break;
            case OpKind.GotoLine:
                if (op.Arg <= Program.Count)
                {
                    // GTO drops pending returns in Program mode too.
                    ResetProgramPosition();
                    Pc = op.Arg!.Value;
                }
                else
                {
                    Error = 4;
                }
                break;
            case OpKind.Memory:
                Transient = TransientDisplay.Memory;
                break;
            case OpKind.User:
                UserMode = !UserMode;
                break;
            case OpKind.ClearPrefix:
                break;
            case OpKind.SetFlag or OpKind.ClearFlag or OpKind.TestFlag when op.Arg >= Flags.Length:
                Error = 6;
                break;
            default:
            {
                if (!(Program.Count < MaxLines))
                {
                    Error = 4;
                    return true;
                }
                // A program holds SCI and ENG with seven digits at most: 8 and 9 are recorded as 7.
                if (op.Kind == OpKind.Display && op.Format != DecimalFloat.Format.Fix)
                {
                    op = Op.Display(op.Format, Math.Min(op.Arg!.Value, 7));
                }
                // New lines go in after the one on display, which then becomes the new line.
                Program.Insert(Pc, op);
                Pc += 1;
                ReturnStack = [];
                // A register taken for program lines loses what it held.
                var highest = HighestRegister;
                for (var index = 0; index < Registers.Length; index++)
                {
                    if (index > highest) Registers[index] = DecimalFloat.Zero;
                }
                break;
            }
        }
        return true;
    }

    // ---- Execution ----

    /// <summary>
    /// Runs the program until it stops. The app steps the program itself so it
    /// can show progress; this is for tests and anything else that wants the result.
    /// </summary>
    public void Run(int maxSteps = 5_000_000)
    {
        var steps = 0;
        while (Running && steps < maxSteps)
        {
            if (Pausing) Pausing = false;
            Step();
            steps += 1;
        }
    }

    /// <summary>Executes the instruction on the current line and moves to the next.</summary>
    public void Step()
    {
        Pausing = false;
        if (Pc == 0) Pc = 1;
        var line = Pc;
        try
        {
            if (!(Pc <= Program.Count))
            {
                // The end of memory acts as RTN, and like RTN it ends a number being keyed in
                // and enables stack lift.
                EndEntry();
                EnableLift();
                ReturnFromSubroutine();
                return;
            }
            Pc += 1;
            Overflowed = false;
            Perform(Program[line - 1], inProgram: true);
            if (Overflowed)
            {
                // An overflow halts the program on the line that caused it.
                Running = false;
                Pc = line;
            }
        }
        catch (CalcError failure)
        {
            Error = failure.Code;
        }
        catch (EngineException)
        {
        }
        if (Error != null)
        {
            // Stop on the line that failed so it can be inspected in Program mode.
            Pc = Math.Min(line, Program.Count);
            Running = false;
            Entering = false;
        }
        // Stopped past the last line, the program is at the end of memory: line 000.
        if (!Running && Pc > Program.Count) Pc = 0;
    }

    /// <summary>
    /// RTN: back to the line after the GSB. With nothing to return to, the program stops
    /// at line 000. A GSB on the last line returns to the end of memory, which is a return
    /// again at once, whether the program is running or being stepped.
    /// </summary>
    private void ReturnFromSubroutine()
    {
        while (ReturnStack.Count > 0)
        {
            var line = ReturnStack[^1];
            ReturnStack.RemoveAt(ReturnStack.Count - 1);
            if (line <= Program.Count)
            {
                Pc = line;
                return;
            }
        }
        Pc = 0;
        Running = false;
    }

    /// <summary>
    /// The line a GTO or GSB goes to. Null takes it from the Index register: a label
    /// if the number there is positive, 10 to 14 standing for A to E, and a line number
    /// if it is negative.
    /// </summary>
    public int Target(int? label)
    {
        if (label is { } named) return FindLabel(named);
        if (IndexRegister.IntegerValue is not { } number) throw new CalcError(4);
        if (number < 0)
        {
            if (!(-number <= Program.Count)) throw new CalcError(4);
            return (int)-number;
        }
        if (!(number <= 14)) throw new CalcError(4);
        return FindLabel((int)number);
    }

    /// <summary>Searches downward from the current line, wrapping at the end of memory, for a label.</summary>
    public int FindLabel(int label)
    {
        var count = Program.Count;
        var sought = Op.Label(label);
        for (var offset = 0; offset < count; offset++)
        {
            var line = (Math.Max(Pc, 1) - 1 + offset) % count + 1;
            if (Program[line - 1] == sought) return line;
        }
        throw new CalcError(4);
    }

    // ---- Display ----

    /// <summary>A program line as shown in Program mode: <c>001-42,21,11</c>.</summary>
    public LcdCell[] LineCells(int line)
    {
        var cells = Lcd.BlankCells();
        var number = DecimalFloat.Padded((ulong)line, 3) + "-";
        for (var index = 0; index < number.Length; index++) cells[index + 1].Char = number[index];
        if (!(line > 0 && line <= Program.Count)) return cells;

        // Writes a code so that it ends at `end`. A code with a point has it in the position before its digit.
        int Place(string code, int end)
        {
            var position = end;
            for (var index = code.Length - 1; index >= 0; index--)
            {
                var character = code[index];
                if (character == '.') cells[position].Dot = true;
                else cells[position].Char = character;
                position -= 1;
            }
            return position;
        }

        var codes = Program[line - 1].Codes;
        if (codes.Length == 3)
        {
            // Three codes are packed into two positions each, with commas between.
            int[] ends = [6, 8, 10];
            for (var index = 0; index < 3; index++)
            {
                Place(codes[index], ends[index]);
                if (ends[index] != 10) cells[ends[index]].Comma = true;
            }
        }
        else
        {
            // One or two codes sit right-justified with a single blank between them.
            var position = 10;
            for (var index = codes.Length - 1; index >= 0; index--)
            {
                position = Place(codes[index], position);
                if (!codes[index].StartsWith('.')) position -= 1;
            }
        }
        return cells;
    }
}
