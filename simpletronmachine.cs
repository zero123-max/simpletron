using System.Globalization;
using System.Text.RegularExpressions;

namespace TROYJAN;

public enum StepResult { Ok, NeedInput, Halted, Error }

/// <summary>The Simpletron "CPU + memory". No UI code lives here.</summary>
public class SimpletronMachine
{
    public const int MemorySize = 100;
    public const int MaxWord = 9999;
    public const int MinWord = -9999;

    // Operation codes
    public const int READ = 10, WRITE = 11;
    public const int LOAD = 20, STORE = 21;
    public const int ADD = 30, SUBTRACT = 31, DIVIDE = 32, MULTIPLY = 33;
    public const int BRANCH = 40, BRANCHNEG = 41, BRANCHZERO = 42, HALT = 43;

    public int[] Memory { get; } = new int[MemorySize];

    public int Accumulator { get; private set; }
    public int ProgramCounter { get; private set; }
    public int InstructionRegister { get; private set; }
    public int OperationCode { get; private set; }
    public int Operand { get; private set; }

    public bool IsHalted { get; private set; }
    public bool HasError { get; private set; }
    public string ErrorMessage { get; private set; } = "";
    public bool IsWaitingForInput { get; private set; }
    public int PendingReadAddress { get; private set; }

    /// <summary>Raised when a WRITE (11) instruction runs. Argument is the formatted word.</summary>
    public event Action<string> OutputWritten;

    // ---------- formatting ----------
    public static string FormatWord(int w) => (w < 0 ? "-" : "+") + Math.Abs(w).ToString("D4");
    public static string FormatByte(int v) => v.ToString("D2");

    public static string GetMnemonic(int opcode) => opcode switch
    {
        READ => "READ",
        WRITE => "WRITE",
        LOAD => "LOAD",
        STORE => "STORE",
        ADD => "ADD",
        SUBTRACT => "SUBTRACT",
        DIVIDE => "DIVIDE",
        MULTIPLY => "MULTIPLY",
        BRANCH => "BRANCH",
        BRANCHNEG => "BRANCHNEG",
        BRANCHZERO => "BRANCHZERO",
        HALT => "HALT",
        _ => "???"
    };

    // ---------- state management ----------
    public void ClearAll()
    {
        Array.Clear(Memory);
        ResetRegisters();
    }

    public void ResetRegisters()
    {
        Accumulator = ProgramCounter = InstructionRegister = OperationCode = Operand = 0;
        IsHalted = HasError = IsWaitingForInput = false;
        ErrorMessage = "";
        PendingReadAddress = 0;
    }

    public void LoadWords(int[] words) => Array.Copy(words, Memory, MemorySize);

    private static bool IsValidAddress(int a) => a >= 0 && a < MemorySize;

    // ---------- execution ----------
    public StepResult Step()
    {
        if (IsHalted) return HasError ? StepResult.Error : StepResult.Halted;
        if (IsWaitingForInput) return StepResult.NeedInput;

        if (!IsValidAddress(ProgramCounter))
            return Fail($"The program counter ({ProgramCounter}) is outside memory (00-99). " +
                        "The program probably ran past its last word without a HALT (43) instruction.");

        // Fetch + decode
        InstructionRegister = Memory[ProgramCounter];
        int magnitude = Math.Abs(InstructionRegister);
        OperationCode = magnitude / 100;
        Operand = magnitude % 100;

        if (InstructionRegister < 0)
            return Fail($"Invalid instruction {FormatWord(InstructionRegister)} at address {ProgramCounter:D2}: " +
                        "negative words are data and can't be executed.");

        // Execute
        switch (OperationCode)
        {
            case READ:
                IsWaitingForInput = true;
                PendingReadAddress = Operand;
                return StepResult.NeedInput;

            case WRITE:
                OutputWritten?.Invoke(FormatWord(Memory[Operand]));
                ProgramCounter++;
                return StepResult.Ok;

            case LOAD:
                Accumulator = Memory[Operand];
                ProgramCounter++;
                return StepResult.Ok;

            case STORE:
                Memory[Operand] = Accumulator;
                ProgramCounter++;
                return StepResult.Ok;

            case ADD:
                return SetAccumulator((long)Accumulator + Memory[Operand], "addition");

            case SUBTRACT:
                return SetAccumulator((long)Accumulator - Memory[Operand], "subtraction");

            case MULTIPLY:
                return SetAccumulator((long)Accumulator * Memory[Operand], "multiplication");

            case DIVIDE:
                if (Memory[Operand] == 0)
                    return Fail($"Division by zero: memory location {Operand:D2} holds +0000, " +
                                $"so the accumulator can't be divided by it (instruction at {ProgramCounter:D2}).");
                return SetAccumulator(Accumulator / Memory[Operand], "division");

            case BRANCH:
                ProgramCounter = Operand;
                return StepResult.Ok;

            case BRANCHNEG:
                ProgramCounter = Accumulator < 0 ? Operand : ProgramCounter + 1;
                return StepResult.Ok;

            case BRANCHZERO:
                ProgramCounter = Accumulator == 0 ? Operand : ProgramCounter + 1;
                return StepResult.Ok;

            case HALT:
                IsHalted = true;
                return StepResult.Halted;

            default:
                return Fail($"Invalid operation code {OperationCode:D2} in word {FormatWord(InstructionRegister)} " +
                            $"at address {ProgramCounter:D2}. Valid codes are 10, 11, 20, 21, 30-33 and 40-43.");
        }
    }

    /// <summary>Completes a pending READ. Returns false (and stays waiting) if the text is invalid.</summary>
    public bool ProvideInput(string text, out string error)
    {
        error = "";
        if (!IsWaitingForInput) { error = "The machine isn't waiting for input."; return false; }

        text = (text ?? "").Trim();
        if (!long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long v))
        {
            error = $"\"{text}\" isn't a whole number. Try something like +25, -7 or 0.";
            return false;
        }
        if (v < MinWord || v > MaxWord)
        {
            error = $"{v} is out of range. Words must be between -9999 and +9999.";
            return false;
        }

        Memory[PendingReadAddress] = (int)v;
        ProgramCounter++;
        IsWaitingForInput = false;
        return true;
    }

    private StepResult SetAccumulator(long value, string what)
    {
        if (value < MinWord || value > MaxWord)
            return Fail($"Accumulator overflow: the {what} gave {value}, but the accumulator only holds " +
                        $"-9999 to +9999 (instruction at {ProgramCounter:D2}).");
        Accumulator = (int)value;
        ProgramCounter++;
        return StepResult.Ok;
    }

    private StepResult Fail(string message)
    {
        IsHalted = true;
        HasError = true;
        ErrorMessage = message;
        return StepResult.Error;
    }
}

/// <summary>Parses text such as "00 = +1007" into a memory image.</summary>
public static class ProgramParser
{
    // "00 = +1007", "00: +1007", "00 +1007"
    private static readonly Regex Addressed =
        new(@"^(\d{1,2})(?:\s*[=:]\s*|\s+)([+-]?\d{1,4})$", RegexOptions.Compiled);
    // "+1007" on its own -> goes to the next address
    private static readonly Regex Bare = new(@"^[+-]?\d{1,4}$", RegexOptions.Compiled);
    private static readonly Regex Comment = new(@"(//|;|#).*$", RegexOptions.Compiled);

    /// <returns>Number of words parsed. Problems are added to <paramref name="errors"/>.</returns>
    public static int Parse(string text, int[] memory, List<string> errors)
    {
        var lines = (text ?? "").Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
        int next = 0, count = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = Comment.Replace(lines[i], "").Trim();
            if (line.Length == 0) continue;

            int address, word;
            var m = Addressed.Match(line);
            if (m.Success)
            {
                address = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                word = int.Parse(m.Groups[2].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            }
            else if (Bare.IsMatch(line))
            {
                address = next;
                word = int.Parse(line, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            }
            else
            {
                errors.Add($"Line {i + 1}: can't read \"{line}\". Use a format like 00 = +1007 (words are -9999 to +9999).");
                continue;
            }

            if (address >= SimpletronMachine.MemorySize)
            {
                errors.Add($"Line {i + 1}: address {address} is out of range. Memory only has addresses 00-99.");
                continue;
            }

            memory[address] = word;
            next = address + 1;
            count++;
        }

        if (count == 0 && errors.Count == 0)
            errors.Add("No program words found. Enter lines like 00 = +1007.");
        return count;
    }
}