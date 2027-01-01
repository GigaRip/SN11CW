// -----------------------------------------------------------------------------
// Copyright © 2026 GigaRip LLC.
//
// Licensed under the MIT License or the Apache License, Version 2.0, at your
// option. See LICENSE-MIT and LICENSE-APACHE in the repository root.
//
// SPDX-License-Identifier: MIT OR Apache-2.0
// -----------------------------------------------------------------------------

namespace SN11C.Engine;

/// <summary>HP-11C calculator engine.</summary>
public sealed partial class Calculator
{
    public enum TransientKind
    {
        Text,
        /// <summary>A program line shown in Run mode while SST or BST is held.</summary>
        Line,
        /// <summary>The MEM display, shown while the key is held.</summary>
        Memory,
    }

    /// <summary>What the display shows only while a key is down.</summary>
    /// <param name="Kind">Which kind of display.</param>
    /// <param name="Text">The message of a <see cref="TransientKind.Text"/>.</param>
    /// <param name="Line">The program line of a <see cref="TransientKind.Line"/>.</param>
    public readonly record struct TransientDisplay(TransientKind Kind, string? Text = null, int Line = 0)
    {
        public static TransientDisplay OfText(string text) => new(TransientKind.Text, Text: text);
        public static TransientDisplay OfLine(int line) => new(TransientKind.Line, Line: line);
        public static readonly TransientDisplay Memory = new(TransientKind.Memory);
        public bool IsLine => Kind == TransientKind.Line;
    }

    /// <summary>What a key held in Run mode will do when it is released.</summary>
    public enum HeldKey
    {
        /// <summary>SST: execute the line on display.</summary>
        Step,
        /// <summary>R/S, GSB or a label key: start the program.</summary>
        Run,
    }

    /// <summary>An Error display raised by the calculator's own checks.</summary>
    public sealed class CalcError(int code) : EngineException($"Error {code}")
    {
        public int Code { get; } = code;
    }

    /// <summary>Program memory holds 63 lines before it starts taking storage registers, and 203 at most.</summary>
    public const int FreeLines = 63;
    public const int MaxLines = 203;
    public const int LinesPerRegister = 7;

    public DecimalFloat X = DecimalFloat.Zero;
    public DecimalFloat Y = DecimalFloat.Zero;
    public DecimalFloat Z = DecimalFloat.Zero;
    public DecimalFloat T = DecimalFloat.Zero;
    public DecimalFloat LastX = DecimalFloat.Zero;

    /// <summary>R0 to R9, then R.0 to R.9 as 10 to 19. Those above <see cref="HighestRegister"/> hold program lines.</summary>
    public DecimalFloat[] Registers = new DecimalFloat[20];
    public DecimalFloat IndexRegister = DecimalFloat.Zero;

    public bool[] Flags = new bool[2];
    public Firmware.AngleMode TrigMode = Firmware.AngleMode.Degrees;
    public DecimalFloat.Format Format = DecimalFloat.Format.Fix;
    public int Places = 4;
    public bool UserMode;
    public ulong RandomSeed;

    /// <summary>Program memory. Line 000 is the top of memory; line n holds <c>Program[n - 1]</c>.</summary>
    public List<Op> Program = [];
    /// <summary>The current line: shown in Program mode, and the next to execute in Run mode.</summary>
    public int Pc;
    /// <summary>Lines to return to.</summary>
    public List<int> ReturnStack = [];
    public bool ProgramMode;
    public bool Running;
    /// <summary>Set by PSE so the app can hold the display for a moment before continuing.</summary>
    public bool Pausing;
    /// <summary>Set when an answer was past the largest number, which halts a running program.</summary>
    public bool Overflowed;

    /// <summary>Keys pressed so far towards the instruction being keyed in.</summary>
    public List<Key> EntryKeys = [];
    /// <summary>Set when f is pressed after another prefix key.</summary>
    public bool? FAfterPrefix;
    /// <summary>The keys a prefix takes by their gold legends: A to E, (i), I and RAN#.</summary>
    public static readonly IReadOnlySet<Key> GoldOperands = new HashSet<Key>
    {
        Key.Sqrt, Key.Ex, Key.Tenx, Key.Yx, Key.Inv, Key.Cos, Key.Tan, Key.Enter,
    };
    public bool Entering;
    public NumberEntry Entry = new();
    public bool LiftEnabled = true;
    public int? Error;
    /// <summary>Continuous Memory has just been reset.</summary>
    public bool PowerError;
    /// <summary>What the display shows only while a key is down.</summary>
    public TransientDisplay? Transient;
    public HeldKey? HeldAction;
    public bool IsOn = true;
    /// <summary>Set by ON <c>.</c>: the decimal point shows as a comma and the digit separators as points.</summary>
    public bool MarksSwapped;
    /// <summary>
    /// Set while the ON press that switched the calculator on is still down: true until
    /// another key has been pressed with it, false after.
    /// </summary>
    public bool? WakingWithOn;
    /// <summary>
    /// Set by ON <c>×</c>, the self-test: every segment and annunciator shows until a key is
    /// pressed. Optional so that states saved before it existed still load.
    /// </summary>
    public bool? SelfTest;

    /// <summary>A separate calculator in the same state.</summary>
    public Calculator Clone()
    {
        var copy = new Calculator();
        copy.CopyFrom(this);
        return copy;
    }

    /// <summary>Takes on every part of another calculator's state.</summary>
    public void CopyFrom(Calculator other)
    {
        X = other.X;
        Y = other.Y;
        Z = other.Z;
        T = other.T;
        LastX = other.LastX;
        Registers = (DecimalFloat[])other.Registers.Clone();
        IndexRegister = other.IndexRegister;
        Flags = (bool[])other.Flags.Clone();
        TrigMode = other.TrigMode;
        Format = other.Format;
        Places = other.Places;
        UserMode = other.UserMode;
        RandomSeed = other.RandomSeed;
        Program = [.. other.Program];
        Pc = other.Pc;
        ReturnStack = [.. other.ReturnStack];
        ProgramMode = other.ProgramMode;
        Running = other.Running;
        Pausing = other.Pausing;
        Overflowed = other.Overflowed;
        EntryKeys = [.. other.EntryKeys];
        FAfterPrefix = other.FAfterPrefix;
        Entering = other.Entering;
        Entry = other.Entry.Clone();
        LiftEnabled = other.LiftEnabled;
        Error = other.Error;
        PowerError = other.PowerError;
        Transient = other.Transient;
        HeldAction = other.HeldAction;
        IsOn = other.IsOn;
        MarksSwapped = other.MarksSwapped;
        WakingWithOn = other.WakingWithOn;
        SelfTest = other.SelfTest;
    }

    // ---- Key handling ----

    /// <summary>
    /// A key pressed and released at once. Displays that exist only while a key is held
    /// are gone afterwards; use <see cref="KeyDown"/> and <see cref="KeyUp"/> to see them.
    /// </summary>
    public bool Press(Key key)
    {
        var handled = KeyDown(key);
        KeyUp();
        return handled;
    }

    /// <summary>The key is released: held displays go away, and SST, R/S and GSB now act.</summary>
    public void KeyUp()
    {
        WakingWithOn = null;
        Transient = null;
        switch (HeldAction)
        {
            case HeldKey.Step:
                // Passing line 000 is the whole of the step.
                if (!LeaveEndOfMemory()) Step();
                // SST takes one line and stops, and a PSE that was stepped is over with it.
                Running = false;
                Pausing = false;
                // Past the last line is the end of memory, which shows as line 000.
                if (Pc > Program.Count) Pc = 0;
                break;
            case HeldKey.Run:
                LeaveEndOfMemory();
                Running = true;
                break;
        }
        HeldAction = null;
    }

    /// <summary>
    /// SST or R/S at the end of memory, which is where line 000 is: the end is a return, so
    /// digit entry ends and a pending return is taken before anything runs. With none
    /// pending, line 001 is next.
    ///
    /// A GSB on the last line leaves a return to the end of memory itself. Taking that one
    /// goes to line 000, which is passed like a line that does nothing but enable stack
    /// lift: line 001 is next, and any other returns stay pending. Returns true when that
    /// has happened.
    /// </summary>
    private bool LeaveEndOfMemory()
    {
        if (!(Pc == 0 || Pc > Program.Count)) return false;
        EndEntry();
        if (ReturnStack.Count == 0)
        {
            Pc = 0;
            return false;
        }
        var pending = ReturnStack[^1];
        ReturnStack.RemoveAt(ReturnStack.Count - 1);
        if (pending > Program.Count)
        {
            Pc = 1;
            EnableLift();
            return true;
        }
        Pc = pending;
        return false;
    }

    /// <summary>The key goes down. Returns false if the key did nothing.</summary>
    public bool KeyDown(Key key)
    {
        Transient = null;
        HeldAction = null;
        Pausing = false;
        if (key == Key.On)
        {
            IsOn = !IsOn;
            EntryKeys = [];
            FAfterPrefix = null;
            Error = null;
            PowerError = false;
            Entering = false;
            ProgramMode = false;
            WakingWithOn = IsOn;
            SelfTest = null;
            return true;
        }
        if (!IsOn) return true;
        if (WakingWithOn != null)
        {
            if (WakingWithOn == true)
            {
                // ON `.` swaps the point and the comma, ON `×` shows the self-test's
                // display, and ON `−` resets Continuous Memory.
                if (key == Key.Dot) MarksSwapped = !MarksSwapped;
                if (key == Key.Multiply) SelfTest = true;
                if (key == Key.Subtract)
                {
                    CopyFrom(new Calculator());
                    PowerError = true;
                }
            }
            WakingWithOn = false;
            return true;
        }
        if (SelfTest == true)
        {
            // The key that ends the self-test's display does nothing else.
            SelfTest = null;
            return true;
        }
        if (PowerError)
        {
            PowerError = false;
            return true;
        }
        if (Error != null)
        {
            Error = null;
            EntryKeys = [];
            FAfterPrefix = null;
            return true;
        }
        if (Running)
        {
            // Any key halts a running program. The original does not look at the keyboard
            // while a program is keying a number in: the number is finished, by the line
            // after it, before the program stops.
            var lines = 0;
            while (Running && Entering && Error == null && lines < 100)
            {
                Step();
                lines += 1;
            }
            Running = false;
            if (Pc > Program.Count) Pc = 0;
            return true;
        }
        return Handle(key);
    }

    /// <summary>Adds a key to the sequence being keyed in, and acts once it makes a whole instruction.</summary>
    private bool Handle(Key key)
    {
        Key? lastKey = EntryKeys.Count > 0 ? EntryKeys[^1] : null;
        if (key == Key.ShiftF)
        {
            // After another prefix, f is kept to one side until the next key shows what it is for.
            if (EntryKeys.Count == 0 || lastKey == Key.ShiftF || lastKey == Key.ShiftG || FAfterPrefix == true)
            {
                // A second f, or f after g, drops whatever came before.
                EntryKeys = [Key.ShiftF];
                FAfterPrefix = null;
            }
            else
            {
                FAfterPrefix = true;
            }
            return true;
        }
        if (key == Key.ShiftG)
        {
            // g starts afresh wherever it is pressed.
            EntryKeys = [Key.ShiftG];
            FAfterPrefix = null;
            return true;
        }
        if (FAfterPrefix == true)
        {
            // The f is unnecessary before a key the prefix takes by its gold legend, as in
            // STO f A. Before any other key it starts afresh, as in STO f 5, which is f 5.
            FAfterPrefix = null;
            // That goes for HYP too, which takes COS and TAN by their own names.
            var kept = GoldOperands.Contains(key);
            if (kept && Op.Classify([.. EntryKeys, key], UserMode).Kind == ParseKind.Invalid) kept = false;
            if (!kept) EntryKeys = [Key.ShiftF];
        }
        EntryKeys.Add(key);
        var (kind, op) = Op.Classify(EntryKeys, UserMode);
        switch (kind)
        {
            case ParseKind.Incomplete:
                return true;
            case ParseKind.Invalid:
            {
                // A key that doesn't belong to the sequence ends it and acts on its own, or
                // with the shift key that came just before it.
                var hadPrefix = EntryKeys.Count > 1;
                Key? shift = EntryKeys.Count > 1 && EntryKeys[^2] is Key.ShiftF or Key.ShiftG ? EntryKeys[^2] : null;
                var hadMoreThanShift = EntryKeys.Count > 2;
                EntryKeys = [];
                if (key == Key.Bsp && hadPrefix && !ProgramMode)
                {
                    // ← after a prefix that does not take it clears X, even when a number is
                    // still being keyed in.
                    ClearX();
                    return true;
                }
                if (shift is { } shiftKey && hadMoreThanShift)
                {
                    EntryKeys = [shiftKey];
                    return Handle(key);
                }
                return hadPrefix && Handle(key);
            }
            default:
                EntryKeys = [];
                if (ProgramMode) return ProgramEntry(op);
                Keyboard(op);
                return true;
        }
    }

    /// <summary>Executes an instruction keyed in Run mode.</summary>
    public void Keyboard(Op op)
    {
        try
        {
            switch (op.Kind)
            {
                case OpKind.Backspace:
                    Backspace();
                    break;
                case OpKind.GotoLine:
                    EndEntry();
                    if (!(op.Arg <= Program.Count)) throw new CalcError(4);
                    // GTO from the keyboard drops pending returns.
                    ResetProgramPosition();
                    Pc = op.Arg!.Value;
                    break;
                case OpKind.Gto:
                {
                    Perform(op, inProgram: false);
                    var line = Pc;
                    ResetProgramPosition();
                    Pc = line;
                    break;
                }
                case OpKind.Sst:
                    // A stepped digit line carries on a number being keyed in.
                    Transient = TransientDisplay.OfLine(NextLine);
                    HeldAction = HeldKey.Step;
                    break;
                case OpKind.Bst:
                    EndEntry();
                    Pc = Pc == 0 ? Program.Count : Pc - 1;
                    Transient = TransientDisplay.OfLine(Pc);
                    break;
                case OpKind.ProgramMode:
                    EndEntry();
                    ProgramMode = true;
                    break;
                case OpKind.ClearProgram:
                    // In Run mode this only goes to line 000, and enables stack lift.
                    EndEntry();
                    EnableLift();
                    ResetProgramPosition();
                    break;
                case OpKind.ClearPrefix:
                    EndEntry();
                    Transient = TransientDisplay.OfText(DecimalFloat.Padded(X.Mantissa, 10));
                    break;
                case OpKind.Memory:
                    EndEntry();
                    Transient = TransientDisplay.Memory;
                    break;
                case OpKind.User:
                    EndEntry();
                    UserMode = !UserMode;
                    break;
                case OpKind.Fn when op.Fn == Fn.RunStop:
                    EndEntry();
                    Transient = TransientDisplay.OfLine(NextLine);
                    HeldAction = HeldKey.Run;
                    break;
                case OpKind.Gsb:
                {
                    EndEntry();
                    var line = Target(op.Arg);
                    ResetProgramPosition();
                    Pc = line;
                    Transient = TransientDisplay.OfLine(line);
                    HeldAction = HeldKey.Run;
                    EnableLift();
                    break;
                }
                default:
                    Perform(op, inProgram: false);
                    break;
            }
        }
        catch (CalcError failure)
        {
            Error = failure.Code;
            Entering = false;
        }
        catch (EngineException)
        {
            // As in the original, a failure that no check turned into an Error ends the
            // instruction without one.
        }
    }

    /// <summary>Back to line 000 with no subroutine returns pending.</summary>
    public void ResetProgramPosition()
    {
        Pc = 0;
        ReturnStack = [];
    }

    // ---- Stack ----

    /// <summary>
    /// The line that will execute next. Line 000 is the end of memory as well as its top:
    /// from there it is the line a pending return goes back to, or line 001 if there is
    /// one. A return to the end of memory is to line 000.
    /// </summary>
    public int NextLine
    {
        get
        {
            if (!(Pc == 0 || Pc > Program.Count)) return Pc;
            if (ReturnStack.Count > 0) return ReturnStack[^1] > Program.Count ? 0 : ReturnStack[^1];
            return Program.Count == 0 ? 0 : 1;
        }
    }

    public void EndEntry() => Entering = false;

    public void EnableLift() => LiftEnabled = true;

    public void Lift()
    {
        T = Z;
        Z = Y;
        Y = X;
    }

    /// <summary>A number keyed in or recalled: the stack lifts unless the last operation disabled it.</summary>
    public void Push(DecimalFloat value)
    {
        if (LiftEnabled) Lift();
        X = value;
        EnableLift();
    }

    /// <summary>The result of a one-number function replaces X.</summary>
    private void Unary(DecimalFloat result)
    {
        LastX = X;
        X = result;
    }

    /// <summary>The result of a two-number function replaces X and Y, and the stack drops.</summary>
    private void Binary(DecimalFloat result)
    {
        LastX = X;
        X = result;
        Y = Z;
        Z = T;
    }

    /// <summary>An answer past the largest number is the largest number. A running program halts on it.</summary>
    private DecimalFloat Checked((DecimalFloat Value, bool Overflow) result)
    {
        if (result.Overflow) Overflowed = true;
        return result.Value;
    }

    // ---- Digit entry ----

    private void BeginEntry()
    {
        if (Entering) return;
        Push(DecimalFloat.Zero);
        Entry = new NumberEntry();
        Entering = true;
    }

    private void UpdateEntry()
    {
        var result = Entry.Evaluated;
        // A zero has no sign, however it was arrived at.
        if (result.Value.IsZero) Entry.Negative = false;
        // A number keyed past the largest is the largest, and does not halt a program as an
        // answer that overflows does.
        X = result.Value;
        LiftEnabled = true;
        // A number keyed past either end of the range ends digit entry there, as the
        // largest number or as zero.
        var underflowed = result.Value.IsZero && Entry.Exponent != null
            && Entry.Mantissa.Any(digit => digit is > '0' and <= '9');
        if (result.Overflow || underflowed) Entering = false;
    }

    private void EnterDigit(int digit)
    {
        if (Entering && Entry.Exponent == null && Entry.DigitCount >= 10) return;
        BeginEntry();
        if (Entry.Exponent is { } exponent)
        {
            var text = exponent + digit;
            Entry.Exponent = text[^2..];
        }
        else
        {
            Entry.Mantissa += digit.ToString();
        }
        UpdateEntry();
    }

    private void EnterPoint()
    {
        BeginEntry();
        if (Entry.Exponent != null || Entry.Mantissa.Contains('.')) return;
        Entry.Mantissa += Entry.Mantissa.Length == 0 ? "0." : ".";
        UpdateEntry();
    }

    /// <summary>
    /// EEX. With no number keyed in, the mantissa is taken to be 1. It is ignored when the
    /// mantissa has more than seven digits before the point.
    /// </summary>
    private void EnterExponent()
    {
        if (Entering)
        {
            if (Entry.Exponent != null) return;
            if (Entry.Value.IsZero)
            {
                // An exponent with no mantissa, or a mantissa of zero, is taken to be of 1.
                Entry.Mantissa = "1";
            }
            else if (Entry.IntegerDigitCount > 7)
            {
                return;
            }
        }
        else
        {
            BeginEntry();
            Entry.Mantissa = "1";
        }
        Entry.Exponent = "00";
        UpdateEntry();
    }

    /// <summary>←: takes back the last digit keyed, or clears X once digit entry has ended.</summary>
    private void Backspace()
    {
        if (Entering)
        {
            if (Entry.Exponent is { } exponent)
            {
                // The exponent's digits go first, then its sign, then the exponent itself.
                if (exponent != "00") Entry.Exponent = "0" + exponent[..1];
                else if (Entry.ExponentNegative) Entry.ExponentNegative = false;
                else Entry.Exponent = null;
            }
            else
            {
                Entry.Mantissa = Entry.Mantissa[..^1];
            }
            if (Entry.Mantissa.Length != 0)
            {
                UpdateEntry();
                return;
            }
        }
        ClearX();
    }

    private void ClearX()
    {
        X = DecimalFloat.Zero;
        Entering = false;
        LiftEnabled = false;
    }

    // ---- Display ----

    /// <summary>Numbers and program lines with the point and the comma exchanged, after ON <c>.</c>.</summary>
    private LcdCell[] Marked(LcdCell[] cells)
    {
        if (!MarksSwapped) return cells;
        return cells.Select(cell => new LcdCell(cell.Char, cell.Comma, cell.Dot)).ToArray();
    }

    /// <summary>
    /// The MEM display, <c> P-nn  r- .n</c>: the lines that can still be keyed in before another
    /// register is taken, and the highest storage register left.
    /// </summary>
    private LcdCell[] MemoryCells
    {
        get
        {
            var cells = Lcd.BlankCells();
            var text = "P-" + DecimalFloat.Padded((ulong)LinesBeforeNextRegister, 2) + "  r-";
            for (var index = 0; index < text.Length; index++) cells[index + 1].Char = text[index];
            var highest = HighestRegister;
            if (highest >= 0)
            {
                cells[9].Dot = highest >= 10;
                cells[10].Char = (char)('0' + highest % 10);
            }
            return cells;
        }
    }

    /// <summary>What the LCD shows now.</summary>
    public Lcd Display
    {
        get
        {
            var display = new Lcd();
            // Switched on, the display stays blank until ON is let go.
            if (!IsOn || WakingWithOn != null) return display;
            if (SelfTest == true) return Lcd.EverythingLit();
            int? shownLine = Transient is { IsLine: true } held ? held.Line : null;
            display.User = UserMode;
            display.F = (EntryKeys.Count > 0 && EntryKeys[^1] == Key.ShiftF) || FAfterPrefix == true;
            display.G = EntryKeys.Count > 0 && EntryKeys[^1] == Key.ShiftG;
            display.Rad = TrigMode == Firmware.AngleMode.Radians;
            display.Grad = TrigMode == Firmware.AngleMode.Grads;
            // A line shown in Run mode, by SST or by a key that starts a program, does not light PRGM.
            display.Prgm = ProgramMode;

            string? text = null;
            if (PowerError)
            {
                text = " Pr Error";
            }
            else if (Error is { } code)
            {
                text = $" Error {code}";
            }
            else if (Transient is { Kind: TransientKind.Text, Text: { } message })
            {
                text = message;
            }
            // "R" is the raised r of "running", a different shape from the r in "Error".
            if (text == null && Running && shownLine == null) text = " Running";
            if (text != null)
            {
                for (var i = 0; i < text.Length && i < Lcd.CellCount - 1; i++) display.Cells[i + 1].Char = text[i];
            }
            else if (Transient is { Kind: TransientKind.Memory })
            {
                display.Cells = MemoryCells;
            }
            else if (ProgramMode || shownLine != null)
            {
                display.Cells = Marked(LineCells(shownLine ?? Pc));
            }
            else if (Entering)
            {
                display.Cells = Marked(Entry.Cells);
            }
            else
            {
                display.Cells = Marked(X.Cells(Format, Places));
            }
            return display;
        }
    }
}
