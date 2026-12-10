/*
 * Simpletron Simulator (SML)
 * ------------------------------------------------------------
 * Owner : Zerubbabel Mercado and Ronn Harvy Cabili
 * File  : LoginForm.cs - Animated start page with the ENTER button.
 * ------------------------------------------------------------
 */

using System.Text;

namespace TROYJAN;

public class MainForm : Form
{
    private static readonly Color Accent = Color.FromArgb(224, 78, 18);        // fire orange (buttons)
    private static readonly Color Gold = Color.FromArgb(255, 200, 110);
    private static readonly Color PcHighlight = Color.FromArgb(255, 214, 102);
    private static readonly Color PcError = Color.FromArgb(250, 120, 110);
    private static readonly Color ChangedColor = Color.FromArgb(46, 125, 80);    // memory cell that just changed
    private static readonly Color LightText = Color.FromArgb(255, 238, 215);
    private static readonly Color DimText = Color.FromArgb(105, 90, 84);
    private static readonly Color Muted = Color.FromArgb(175, 155, 145);
    private static readonly Color PanelDark = Color.FromArgb(34, 26, 24);

    private static readonly string SampleProgram = string.Join("\r\n",
        "// Read two numbers, add them, and print the sum",
        "00 = +1007",
        "01 = +1008",
        "02 = +2007",
        "03 = +3008",
        "04 = +2109",
        "05 = +1109",
        "06 = +4300");

    // Console style: mimics running "simpletron sample1.sml" in a command prompt.
    private const string ProgramFileName = "sample1.sml";   // change this name if you like
    private static readonly bool ShowDumpOnHalt = false;     // true = also print registers + memory text on HALT

    private readonly SimpletronMachine machine = new();
    private readonly int[] loadedProgram = new int[SimpletronMachine.MemorySize];
    private bool programLoaded;
    private bool resumeRunAfterInput;   // true when "Run All" paused for a READ

    private TextBox txtProgram, txtInput;
    private Button btnLoad, btnClearAll, btnRun, btnStep, btnReset, btnSubmit;
    private Label lblStatus, lblInputPrompt, lblDecoded;
    private readonly int[] shownMemory = new int[SimpletronMachine.MemorySize];
    private Label valAcc, valPc, valIr, valOp, valOperand;
    private DataGridView grid;
    private RichTextBox console;
    private readonly Font gridFont = new("Consolas", 11f);
    private readonly Font gridBoldFont = new("Consolas", 11f, FontStyle.Bold);

    private readonly string currentUser;
    public bool LogoutRequested { get; private set; }

    public MainForm(string username = "")
    {
        currentUser = username;
        BuildUi();
        machine.OutputWritten += word => AppendLog("> " + int.Parse(word), Color.LightGreen);
        AppendLog("Paste or type a program on the left, then click Load Program.", Color.Gainsboro);
        RefreshDisplay();
    }

    // =====================================================================
    //  UI construction
    // =====================================================================
    private void BuildUi()
    {
        Text = string.IsNullOrEmpty(currentUser) ? "Simpletron Simulator (SML)" : $"Simpletron Simulator (SML) - {currentUser}";
        Font = new Font("Segoe UI", 9.5f);
        ClientSize = new Size(1180, 740);
        MinimumSize = new Size(1040, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(20, 14, 13);
        ForeColor = LightText;

        var main = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(10)
        };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 340));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        main.Controls.Add(BuildLeftPanel(), 0, 0);
        main.Controls.Add(BuildRightPanel(), 1, 0);
        Controls.Add(main);
    }

    private Control BuildLeftPanel()
    {
        var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        left.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // ---- 1. Program input ----
        var grpProgram = new GroupBox { Text = "1. Program Input / Load", Dock = DockStyle.Fill, Padding = new Padding(10) };
        var inner = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var hint = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(290, 0),
            ForeColor = Muted,
            Margin = new Padding(0, 0, 0, 6)
        };
        txtProgram = new TextBox
        {
            Multiline = true,
            Dock = DockStyle.Fill,
            ScrollBars = ScrollBars.Vertical,
            WordWrap = true,
            AcceptsReturn = true,
            Font = new Font("Consolas", 11f),
            Text = SampleProgram,
            BackColor = PanelDark,
            ForeColor = LightText,
            BorderStyle = BorderStyle.FixedSingle
        };
        txtProgram.Select(0, 0);

        btnLoad = MakeButton("Load Program", true, 130);
        btnClearAll = MakeButton("Clear All", false, 100);
        btnLoad.Click += (s, e) => LoadProgram();
        btnClearAll.Click += (s, e) => ClearAll();
        var loadButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, 6, 0, 0) };
        loadButtons.Controls.AddRange(new Control[] { btnLoad, btnClearAll });

        inner.Controls.Add(hint, 0, 0);
        inner.Controls.Add(txtProgram, 0, 1);
        inner.Controls.Add(loadButtons, 0, 2);
        grpProgram.Controls.Add(inner);

        // ---- 2. Execution controls ----
        var grpExec = new GroupBox
        {
            Text = "2. Execution Controls",
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(10)
        };
        var execInner = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 2 };
        btnRun = MakeButton("Run All", true, 92);
        btnStep = MakeButton("Step", false, 92);
        btnReset = MakeButton("Reset", false, 92);
        btnRun.Click += (s, e) => RunAll();
        btnStep.Click += (s, e) => { resumeRunAfterInput = false; ExecuteOne(true); RefreshDisplay(); };
        btnReset.Click += (s, e) => ResetMachine();
        var execButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        execButtons.Controls.AddRange(new Control[] { btnRun, btnStep, btnReset });
        lblStatus = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(290, 0),
            Margin = new Padding(3, 8, 3, 2),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };
        execInner.Controls.Add(execButtons, 0, 0);
        execInner.Controls.Add(lblStatus, 0, 1);
        grpExec.Controls.Add(execInner);

        left.Controls.Add(grpProgram, 0, 0);
        left.Controls.Add(grpExec, 0, 1);

        var userRow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(3, 8, 3, 0) };
        var btnLogout = MakeButton("Back to Start", false, 120);
        btnLogout.Click += (s, e) => { LogoutRequested = true; Close(); };
        userRow.Controls.Add(btnLogout);
        left.Controls.Add(userRow, 0, 2);
        return left;
    }

    private Control BuildRightPanel()
    {
        var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 250));

        // ---- 3. Registers ----
        var grpRegs = new GroupBox { Text = "3. Registers", Dock = DockStyle.Fill, Height = 152, Padding = new Padding(8) };
        var regFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        regFlow.Controls.Add(MakeRegister("Accumulator", out valAcc));
        regFlow.Controls.Add(MakeRegister("Program Counter", out valPc));
        regFlow.Controls.Add(MakeRegister("Instruction Register", out valIr));
        regFlow.Controls.Add(MakeRegister("Operation Code", out valOp));
        regFlow.Controls.Add(MakeRegister("Operand", out valOperand));
        lblDecoded = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 28,
            ForeColor = Gold,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Padding = new Padding(6, 0, 0, 0)
        };
        grpRegs.Controls.Add(regFlow);
        grpRegs.Controls.Add(lblDecoded);

        // ---- 4. Memory ----
        var grpMem = new GroupBox { Text = "4. Memory (00 - 99)", Dock = DockStyle.Fill, Padding = new Padding(8) };
        BuildGrid();
        grpMem.Controls.Add(grid);

        // ---- 5. I/O ----
        var grpIo = new GroupBox { Text = "5. User I/O and Console", Dock = DockStyle.Fill, Padding = new Padding(8) };
        var ioInner = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        ioInner.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        ioInner.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var inputRow = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, RowCount = 1, Margin = new Padding(0, 0, 0, 6) };
        inputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
        inputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        inputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        lblInputPrompt = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Text = "Input (READ):" };
        txtInput = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Consolas", 11f),
            Margin = new Padding(3, 4, 3, 3),
            BackColor = PanelDark,
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
        btnSubmit = MakeButton("Submit", true, 80);
        btnSubmit.Click += (s, e) => SubmitInput();
        txtInput.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; SubmitInput(); }
        };
        inputRow.Controls.Add(lblInputPrompt, 0, 0);
        inputRow.Controls.Add(txtInput, 1, 0);
        inputRow.Controls.Add(btnSubmit, 2, 0);

        console = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = Color.FromArgb(30, 30, 30),
            ForeColor = Color.Gainsboro,
            Font = new Font("Consolas", 10f),
            BorderStyle = BorderStyle.None,
            DetectUrls = false,
            WordWrap = false,
            ScrollBars = RichTextBoxScrollBars.Both
        };
        ioInner.Controls.Add(inputRow, 0, 0);
        ioInner.Controls.Add(console, 0, 1);
        grpIo.Controls.Add(ioInner);

        right.Controls.Add(grpRegs, 0, 0);
        right.Controls.Add(grpMem, 0, 1);
        right.Controls.Add(grpIo, 0, 2);
        return right;
    }

    private void BuildGrid()
    {
        grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AllowUserToResizeColumns = false,
            AllowUserToOrderColumns = false,
            MultiSelect = false,
            BackgroundColor = Color.FromArgb(24, 17, 16),
            BorderStyle = BorderStyle.None,
            RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            RowHeadersWidth = 56,
            ColumnHeadersHeight = 28,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            EnableHeadersVisualStyles = false,
            ScrollBars = ScrollBars.None
        };
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(58, 40, 34);
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(58, 40, 34);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Gold;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Gold;
        grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Consolas", 10f, FontStyle.Bold);
        grid.RowHeadersDefaultCellStyle.BackColor = Color.FromArgb(58, 40, 34);
        grid.RowHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(58, 40, 34);
        grid.RowHeadersDefaultCellStyle.ForeColor = Gold;
        grid.RowHeadersDefaultCellStyle.SelectionForeColor = Gold;
        grid.RowHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        grid.RowHeadersDefaultCellStyle.Font = new Font("Consolas", 10f, FontStyle.Bold);
        grid.DefaultCellStyle.Font = gridFont;
        grid.DefaultCellStyle.BackColor = Color.FromArgb(30, 22, 21);
        grid.DefaultCellStyle.ForeColor = LightText;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(30, 22, 21);
        grid.DefaultCellStyle.SelectionForeColor = LightText;
        grid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        grid.GridColor = Color.FromArgb(64, 46, 40);

        for (int c = 0; c < 10; c++)
        {
            var col = new DataGridViewTextBoxColumn { HeaderText = c.ToString(), SortMode = DataGridViewColumnSortMode.NotSortable };
            grid.Columns.Add(col);
        }
        for (int r = 0; r < 10; r++)
        {
            int idx = grid.Rows.Add();
            grid.Rows[idx].HeaderCell.Value = (r * 10).ToString("D2");
        }

        grid.SelectionChanged += (s, e) => { grid.ClearSelection(); if (grid.CurrentCell != null) grid.CurrentCell = null; };   // we use our own PC highlight
        grid.Resize += (s, e) => FitGridRows();
        FitGridRows();
    }

    private void FitGridRows()
    {
        if (grid == null || grid.Rows.Count == 0) return;
        int h = Math.Max(22, (grid.ClientSize.Height - grid.ColumnHeadersHeight) / 10);
        foreach (DataGridViewRow row in grid.Rows) row.Height = h;
    }

    private static Panel MakeRegister(string caption, out Label value)
    {
        var panel = new Panel { Size = new Size(138, 62), Margin = new Padding(4), BackColor = PanelDark, BorderStyle = BorderStyle.FixedSingle };
        var cap = new Label
        {
            Text = caption,
            Dock = DockStyle.Top,
            Height = 22,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 8.5f),
            TextAlign = ContentAlignment.MiddleCenter
        };
        value = new Label
        {
            Dock = DockStyle.Fill,
            Font = new Font("Consolas", 17f, FontStyle.Bold),
            ForeColor = Gold,
            TextAlign = ContentAlignment.MiddleCenter
        };
        panel.Controls.Add(value);   // Fill first, then Top, so Fill gets the remaining space
        panel.Controls.Add(cap);
        return panel;
    }

    internal static Button MakeButton(string text, bool primary, int width)
    {
        var b = new Button
        {
            Text = text,
            Size = new Size(width, 34),
            Margin = new Padding(3),
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        void Style()
        {
            b.BackColor = !b.Enabled ? Color.FromArgb(38, 30, 28) : primary ? Accent : Color.FromArgb(58, 44, 40);
            b.ForeColor = !b.Enabled ? Color.FromArgb(120, 105, 100) : Color.White;
            b.FlatAppearance.BorderColor = !b.Enabled ? Color.FromArgb(55, 44, 40) : primary ? Accent : Color.FromArgb(105, 82, 72);
        }
        b.EnabledChanged += (s, e) => Style();
        Style();
        return b;
    }

    // =====================================================================
    //  Actions
    // =====================================================================
    private void LoadProgram()
    {
        var words = new int[SimpletronMachine.MemorySize];
        var errors = new List<string>();
        int count = ProgramParser.Parse(txtProgram.Text, words, errors);

        if (errors.Count > 0)
        {
            AppendLog("Couldn't load the program:", Color.Tomato);
            foreach (var err in errors) AppendLog("  " + err, Color.Tomato);
            return;
        }

        machine.ClearAll();
        machine.LoadWords(words);
        Array.Copy(words, loadedProgram, words.Length);
        Array.Copy(words, shownMemory, words.Length);
        programLoaded = true;
        resumeRunAfterInput = false;
        txtInput.Clear();
        console.Clear();
        PrintStartBanner();
        RefreshDisplay();
    }

    private void ClearAll()
    {
        machine.ClearAll();
        Array.Clear(loadedProgram);
        programLoaded = false;
        resumeRunAfterInput = false;
        txtProgram.Clear();
        txtInput.Clear();
        console.Clear();
        AppendLog("Everything cleared. Enter a program and click Load Program.", Color.Gainsboro);
        RefreshDisplay();
    }

    private void ResetMachine()
    {
        if (!programLoaded) return;
        machine.ResetRegisters();
        machine.LoadWords(loadedProgram);   // restore any data the program changed
        Array.Copy(loadedProgram, shownMemory, loadedProgram.Length);
        resumeRunAfterInput = false;
        txtInput.Clear();
        console.Clear();
        PrintStartBanner();
        RefreshDisplay();
    }

    private void RunAll()
    {
        const int MaxSteps = 100_000;   // safety net for infinite loops
        resumeRunAfterInput = false;
        int steps = 0;

        while (true)
        {
            if (steps++ >= MaxSteps)
            {
                AppendLog($"Paused after {MaxSteps:N0} instructions - this may be an infinite loop. Click Run All to keep going or Reset to start over.", Color.Orange);
                break;
            }
            var result = ExecuteOne(false);
            if (result == StepResult.NeedInput) { resumeRunAfterInput = true; break; }
            if (result != StepResult.Ok) break;
        }
        RefreshDisplay();
    }

    private StepResult ExecuteOne(bool logStep)
    {
        int pcBefore = machine.ProgramCounter;
        var result = machine.Step();

        switch (result)
        {
            case StepResult.Ok:
                if (logStep)
                    AppendLog($"{pcBefore:D2}: {SimpletronMachine.FormatWord(machine.InstructionRegister)}  " +
                              $"{SimpletronMachine.GetMnemonic(machine.OperationCode)} {machine.Operand:D2}", Color.Gainsboro);
                break;

            case StepResult.NeedInput:
                break;

            case StepResult.Halted:
                if (ShowDumpOnHalt)
                {
                    AppendLog("", Color.Gainsboro);
                    AppendLog(BuildDump(), Color.Gainsboro);
                }
                PrintEnd("Program terminated normally...", Color.LightSkyBlue);
                break;

            case StepResult.Error:
                AppendLog("ERROR: " + machine.ErrorMessage, Color.Tomato);
                PrintEnd("Program terminated abnormally...", Color.Tomato);
                break;
        }
        return result;
    }

    private void SubmitInput()
    {
        if (!machine.IsWaitingForInput) return;

        int address = machine.PendingReadAddress;
        string typed = txtInput.Text.Trim();

        if (!machine.ProvideInput(typed, out string error))
        {
            AppendLog("Invalid input: " + error, Color.Tomato);
            txtInput.SelectAll();
            txtInput.Focus();
            return;
        }

        AppendLog($"? {machine.Memory[address]}", Color.Khaki);
        txtInput.Clear();

        if (resumeRunAfterInput) RunAll();
        else RefreshDisplay();
    }

    // =====================================================================
    //  Display
    // =====================================================================
    private void RefreshDisplay()
    {
        valAcc.Text = SimpletronMachine.FormatWord(machine.Accumulator);
        valPc.Text = SimpletronMachine.FormatByte(machine.ProgramCounter);
        valIr.Text = SimpletronMachine.FormatWord(machine.InstructionRegister);
        valOp.Text = SimpletronMachine.FormatByte(machine.OperationCode);
        valOperand.Text = SimpletronMachine.FormatByte(machine.Operand);

        for (int i = 0; i < SimpletronMachine.MemorySize; i++)
        {
            var cell = grid.Rows[i / 10].Cells[i % 10];
            int word = machine.Memory[i];
            cell.Value = SimpletronMachine.FormatWord(word);

            bool isPc = programLoaded && i == machine.ProgramCounter;
            if (isPc)
            {
                cell.Style.BackColor = machine.HasError ? PcError : PcHighlight;
                cell.Style.ForeColor = Color.Black;
                cell.Style.Font = gridBoldFont;
            }
            else
            {
                bool changed = programLoaded && word != shownMemory[i];
                cell.Style.BackColor = changed ? ChangedColor : Color.Empty;
                cell.Style.ForeColor = changed ? Color.White : word == 0 ? DimText : LightText;
                cell.Style.Font = changed ? gridBoldFont : null;
            }
        }
        Array.Copy(machine.Memory, shownMemory, SimpletronMachine.MemorySize);

        // Status line
        string status; Color color;
        if (!programLoaded) { status = "No program loaded."; color = Muted; }
        else if (machine.HasError) { status = "Stopped by an error. Press Reset to try again."; color = Color.FromArgb(255, 110, 90); }
        else if (machine.IsHalted) { status = "Halted. Press Reset to run again."; color = Color.FromArgb(110, 210, 140); }
        else if (machine.IsWaitingForInput) { status = $"Waiting for input (address {machine.PendingReadAddress:D2})."; color = Color.DarkOrange; }
        else { status = $"Ready. Next instruction at address {machine.ProgramCounter:D2}."; color = Gold; }
        lblStatus.Text = status;
        lblStatus.ForeColor = color;

        if (!programLoaded) lblDecoded.Text = "Load a program to see each instruction explained here.";
        else if (machine.HasError) lblDecoded.Text = "The program stopped because of an error (see the console).";
        else if (machine.IsHalted) lblDecoded.Text = "The program has halted.";
        else if (machine.ProgramCounter >= 0 && machine.ProgramCounter < SimpletronMachine.MemorySize)
        {
            int next = machine.Memory[machine.ProgramCounter];
            lblDecoded.Text = $"Next: {machine.ProgramCounter:D2}   {SimpletronMachine.FormatWord(next)}   {Describe(next)}";
        }

        // Buttons / input
        bool canRun = programLoaded && !machine.IsHalted && !machine.IsWaitingForInput;
        btnRun.Enabled = canRun;
        btnStep.Enabled = canRun;
        btnReset.Enabled = programLoaded;

        bool waiting = machine.IsWaitingForInput;
        txtInput.Enabled = waiting;
        btnSubmit.Enabled = waiting;
        txtInput.BackColor = waiting ? Color.FromArgb(110, 80, 10) : PanelDark;
        lblInputPrompt.Text = waiting ? $"READ: enter value for {machine.PendingReadAddress:D2}" : "Input (READ):";
        if (waiting) txtInput.Focus();
    }

    private void PrintStartBanner()
    {
        AppendLog(@"c:\> simpletron " + ProgramFileName, Color.Gainsboro);
        AppendLog("", Color.Gainsboro);
        AppendLog("*** Welcome to Simpletron ***", Color.LightSkyBlue);
        AppendLog("*** Program loaded successfully ***", Color.LightSkyBlue);
        AppendLog("", Color.Gainsboro);
    }

    private void PrintEnd(string message, Color color)
    {
        AppendLog("", Color.Gainsboro);
        AppendLog(message, color);
        AppendLog("", Color.Gainsboro);
        AppendLog(@"c:\>", Color.Gainsboro);
    }

    private static string Describe(int word)
    {
        if (word == 0) return "empty word (+0000)";
        if (word < 0) return "data word (not an instruction)";
        int op = word / 100, a = word % 100;
        return op switch
        {
            10 => $"READ: read a number from the keyboard into {a:D2}",
            11 => $"WRITE: print the word stored in {a:D2}",
            20 => $"LOAD: copy {a:D2} into the accumulator",
            21 => $"STORE: copy the accumulator into {a:D2}",
            30 => $"ADD: accumulator + {a:D2}",
            31 => $"SUBTRACT: accumulator - {a:D2}",
            32 => $"DIVIDE: accumulator / {a:D2}",
            33 => $"MULTIPLY: accumulator x {a:D2}",
            40 => $"BRANCH: jump to {a:D2}",
            41 => $"BRANCHNEG: jump to {a:D2} if the accumulator is negative",
            42 => $"BRANCHZERO: jump to {a:D2} if the accumulator is zero",
            43 => "HALT: stop the program",
            _ => $"unknown operation code {op:D2}"
        };
    }

    private void AppendLog(string text, Color color)
    {
        console.SelectionStart = console.TextLength;
        console.SelectionLength = 0;
        console.SelectionColor = color;
        console.AppendText(text + "\n");
        console.SelectionColor = console.ForeColor;
        console.ScrollToCaret();
    }

    private string BuildDump()
    {
        var sb = new StringBuilder();
        sb.AppendLine("REGISTERS:");
        sb.AppendLine($"  accumulator          {SimpletronMachine.FormatWord(machine.Accumulator)}");
        sb.AppendLine($"  programCounter       {SimpletronMachine.FormatByte(machine.ProgramCounter)}");
        sb.AppendLine($"  instructionRegister  {SimpletronMachine.FormatWord(machine.InstructionRegister)}");
        sb.AppendLine($"  operationCode        {SimpletronMachine.FormatByte(machine.OperationCode)}");
        sb.AppendLine($"  operand              {SimpletronMachine.FormatByte(machine.Operand)}");
        sb.AppendLine("MEMORY:");
        sb.Append("      ");
        for (int c = 0; c < 10; c++) sb.Append($"{c,-7}");
        sb.AppendLine();
        for (int r = 0; r < 10; r++)
        {
            sb.Append($"  {r * 10:D2}  ");
            for (int c = 0; c < 10; c++)
                sb.Append(SimpletronMachine.FormatWord(machine.Memory[r * 10 + c])).Append("  ");
            sb.AppendLine();
        }
        return sb.ToString().TrimEnd();
    }
}