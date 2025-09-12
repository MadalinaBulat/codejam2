using Spectre.Console;
using System;
using System.Collections.Generic;
using System.Threading;
using SColor = Spectre.Console.Color;

class Program
{
    // Persistent balance across rounds
    static decimal Balance = 1000m;

    static void Main()
    {

        Welcome();
        Console.ReadLine();
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        while (true)
        {
            // Drain any leftover keys from last round
            while (Console.KeyAvailable) Console.ReadKey(intercept: true);

            AnsiConsole.Clear();
            AnsiConsole.Write(new FigletText("CRASH").Color(SColor.Cyan1));
            AnsiConsole.MarkupLine($"[grey]Current Balance: [bold green]{Balance:C}[/][/]");

            // Allow empty input so Enter starts immediately
            var input = AnsiConsole.Prompt(
                new TextPrompt<string>("[grey]Press [bold]Enter[/] to start, or type 'q' to quit:[/]")
                    .AllowEmpty()
            ).Trim();

            if (string.Equals(input, "q", StringComparison.OrdinalIgnoreCase))
                break;

            // Bet (validated vs balance)
            decimal bet = AnsiConsole.Prompt(
                new TextPrompt<decimal>($"Enter bet amount (Balance: [green]{Balance:C}[/]):")
                    .Validate(b => b > 0 && b <= Balance
                        ? ValidationResult.Success()
                        : ValidationResult.Error("Bet must be > 0 and ≤ current balance."))
            );

            PlayRound(bet);

            // <<< AUTO-RESTART LOGIC >>>
            if (Balance <= 0m)
            {
                AnsiConsole.MarkupLine("\n[bold red]You’re out of funds.[/] [yellow]Restarting with $1,000...[/]");
                Balance = 1000m;
                Thread.Sleep(3000);
                // Skip the “Press Enter for menu…” pause and go straight to a fresh start
                continue;
            }

            AnsiConsole.MarkupLine("\n[grey]Press Enter for menu...[/]");
            // Drain again so stray Space/Enter from the round doesn’t auto-advance
            while (Console.KeyAvailable) Console.ReadKey(true);
            Console.ReadLine();
        }

        AnsiConsole.MarkupLine("[grey]Thanks for playing![/]");
    }



    static void PlayRound(decimal bet)
    {
        // Lock the stake
        Balance -= bet;

        var rng = new Random();
        const double MinCrash = 1.20;
        const double MaxCrash = 20.00;
        double crashPoint = Math.Round(MinCrash + rng.NextDouble() * (MaxCrash - MinCrash), 2);

        double mult = 1.00;
        const double step = 0.01; // hundredths
        bool cashedOut = false;
        double? cashoutAt = null;
        bool busted = false;

        var points = new List<double>();
        var graphPanel = new Panel("").Header("Multiplier Graph").Border(BoxBorder.Rounded).Expand();
        var statusPanel = new Panel("").Border(BoxBorder.Rounded).Expand();

        double finalMult = mult;

        AnsiConsole.Live(new Rows(graphPanel, statusPanel)).Start(ctx =>
        {
            while (true)
            {
                // Non-blocking cash-out (Space)
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(intercept: true).Key;
                    if (key == ConsoleKey.Spacebar)
                    {
                        cashedOut = true;
                        cashoutAt = mult;
                    }
                }

                points.Add(mult);
                busted = mult >= crashPoint;

                // Size the graph
                int width = Math.Clamp(AnsiConsole.Profile.Width - 12, 50, 160);
                int height = Math.Clamp((int)(AnsiConsole.Profile.Height * 0.25), 10, 18); // nice tall graph

                // Y auto-scales to the current max we care about
                double yMax = Math.Max(crashPoint, Math.Max(1.0, mult));

                // Build a multi-row graph; turns red while blinking after bust
                bool blinkOn = false;
                string graphMarkup = BuildGraphGrid(points, yMax, width, height, blinkOn: false, crashed: false, cashoutAt);

                // Pulsing CASH OUT "button"
                bool pulse = (DateTime.UtcNow.Millisecond / 250) % 2 == 0;
                string button = pulse
                    ? "[black on lime]   CASH OUT 💸   [/]"
                    : "[white on green]   CASH OUT 💸   [/]";

                graphPanel = new Panel(new Markup(graphMarkup))
                    .Header($"Bal: [green]{Balance:C}[/]  |  Bet: [yellow]{bet:C}[/]  |  x{mult:F2}  (Bust ≈ [red]x{crashPoint:F2}[/])")
                    .Border(BoxBorder.Rounded).Expand();

                string state = busted
                    ? $"[bold red]💥 CRASHED at x{mult:F2}[/]"
                    : cashedOut
                        ? $"[bold lime]✅ CASHED OUT at x{mult:F2}[/]"
                        : $"Press [yellow]Space[/] to {button}";

                statusPanel = new Panel(new Markup(state + "\n[grey]Graph shows entire history (Y auto-scales).[/]"))
                    .Border(BoxBorder.Double).Expand();

                ctx.UpdateTarget(new Rows(graphPanel, statusPanel));
                ctx.Refresh();

                if (busted)
                {
                    finalMult = mult;

                    // Blink the graph red a few times on crash
                    for (int i = 0; i < 8; i++) // ~1s blink
                    {
                        bool on = (i % 2 == 0);
                        string blinkGraph = BuildGraphGrid(points, yMax, width, height, blinkOn: on, crashed: true, cashoutAt);
                        graphPanel = new Panel(new Markup(blinkGraph))
                            .Header($"Bal: [green]{Balance:C}[/]  |  Bet: [yellow]{bet:C}[/]  |  x{mult:F2}  (Bust ≈ [red]x{crashPoint:F2}[/])")
                            .Border(BoxBorder.Rounded).Expand();

                        statusPanel = new Panel(new Markup($"[bold red]💥 CRASHED at x{mult:F2}[/]"))
                            .Border(BoxBorder.Double).Expand();

                        ctx.UpdateTarget(new Rows(graphPanel, statusPanel));
                        ctx.Refresh();
                        Thread.Sleep(120);
                    }
                    break;
                }

                mult = Math.Round(mult + step, 2);
                Thread.Sleep(10); // ~100 updates/sec for smooth hundredths
            }
        });

        // Payouts + final balance
        if (cashedOut && !busted)
        {
            decimal win = Math.Round(bet * (decimal)cashoutAt.Value, 2);
            decimal profit = win - bet;
            Balance += win;
            AnsiConsole.MarkupLine($"[bold lime]✅ You cashed out at x{cashoutAt:F2}[/] for [bold]{win:C}[/] (profit [green]{profit:C}[/]).");
        }
        else
        {
            AnsiConsole.MarkupLine($"[bold red]💥 Crashed at x{finalMult:F2}[/]. You lost your bet of [red]{bet:C}[/].");
        }

        AnsiConsole.MarkupLine($"[bold]Current Balance:[/] [green]{Balance:C}[/]");
    }

    // Render entire history within available width by resampling data to columns.
    // Uses Unicode block levels U+2581..U+2588 to approximate height.
    static string BuildBarsFull(List<double> data, double max, int width)
    {
        if (data.Count == 0 || width <= 0) return "";
        var cols = new char[width];

        if (data.Count <= width)
        {
            for (int i = 0; i < data.Count; i++)
                cols[i] = LevelChar(data[i], max);
            // fill remainder with thin baseline so length matches width (optional)
            for (int i = data.Count; i < width; i++)
                cols[i] = ' ';
        }
        else
        {
            // Resample by picking representative points across the whole series
            for (int x = 0; x < width; x++)
            {
                int idx = (int)Math.Round(x * (data.Count - 1) / (double)(width - 1));
                cols[x] = LevelChar(data[idx], max);
            }
        }

        return new string(cols);
    }

    static string BuildGraphGrid(List<double> data, double maxY, int width, int height, bool blinkOn, bool crashed, double? cashoutAt = null)
    {
        int cashoutColumn = -1;
        if (cashoutAt.HasValue && data.Count > 0)
        {
            int dataIndex = data.FindIndex(v => v >= cashoutAt.Value);
            if (dataIndex != -1)
                cashoutColumn = (int)Math.Round(dataIndex * (width - 1) / (double)(data.Count - 1));
        }

        if (maxY <= 0) maxY = 1;
        if (width <= 0 || height <= 0 || data.Count == 0) return "";

        // Bucketize to width and take max per bucket (preserves spikes)
        var cols = BucketizeMax(data, width);

        // Build grid (top → bottom). Left Y-axis + bottom X-axis for “real chart” feel.
        var sb = new System.Text.StringBuilder();
        string colColor = (crashed && blinkOn) ? "red" : "deepskyblue1";

        for (int row = height; row >= 1; row--)
        {
            double threshold = maxY * row / height;
            sb.Append("[grey]│[/]"); // Y-axis
            for (int x = 0; x < width; x++)
            {
                double v = cols[x];

                if (x == cashoutColumn && v >= threshold)
                    sb.Append("[lime]↑[/]"); // or ▴, ⚑, etc.
                else if (v >= threshold)
                    sb.Append($"[{colColor}]█[/]");
                else
                    sb.Append(" ");
            }
            sb.Append('\n');
        }

        // Bottom axis
        sb.Append("[grey]└");
        sb.Append(new string('─', width));
        sb.Append("[/]");
        return sb.ToString();
    }

    static double[] BucketizeMax(List<double> data, int width)
    {
        var cols = new double[width];
        if (data.Count <= width)
        {
            for (int i = 0; i < data.Count; i++)
            {
                cols[i] = Math.Max(cols[i], data[i]);
            }
            // remaining columns stay 0 (empty space)
            return cols;
        }

        double bucket = (double)data.Count / width;
        for (int x = 0; x < width; x++)
        {
            int start = (int)Math.Floor(x * bucket);
            int end = (int)Math.Floor((x + 1) * bucket);
            if (end <= start) end = start + 1;
            double m = 0;
            for (int i = start; i < end && i < data.Count; i++)
                if (data[i] > m) m = data[i];
            cols[x] = m;
        }
        return cols;
    }

    static char LevelChar(double v, double max)
    {
        if (max <= 0) return ' ';
        double level = Math.Clamp(Math.Round(v * 8.0 / max), 1, 8);
        return (char)(0x2580 + (int)level); // U+2581..U+2588
    }

    static void Welcome()
    {
        AnsiConsole.Clear();

        // MattGoods Casino
        // Title: "MattGoods" (yellow) + "CRASH" (light blue)
        var left = new FigletText("MattGood").Color(Color.Yellow);
        var right = new FigletText(" CRASH").Color(Color.DeepSkyBlue1);

        var grid = new Grid();
        grid.AddColumn(new GridColumn());
        grid.AddColumn(new GridColumn());
        grid.AddRow(left, right);

        // Center the whole grid
        AnsiConsole.Write(Align.Center(grid));

        var rule = new Rule("[bold yellow]--[/]")
        {
            Justification = Justify.Center,
            Style = new Style(Color.Grey54)
        };
        AnsiConsole.Write(rule);

        // Intro copy (centered)
        // Intro copy (centered)
        AnsiConsole.Write(Align.Center(new Markup("Welcome to our casino, the only game we offer is [bold]CRASH[/].")));
        AnsiConsole.Write(Align.Center(new Markup("Enter your wager, watch the graph go up, and win money (fake)")));
        AnsiConsole.WriteLine();
        AnsiConsole.WriteLine();
        AnsiConsole.WriteLine();

        // Controls table (centered)
        var controls = new Table
        {
            Expand = false,                      // allows Align.Center to work nicely
            Border = TableBorder.Rounded,
            BorderStyle = new Style(Color.CadetBlue)
        };
        controls.Title = new TableTitle("[cyan]Controls[/]");   // <-- FIX: TableTitle, not string
        controls.AddColumn(new TableColumn("[bold]Key[/]").Centered());
        controls.AddColumn(new TableColumn("[bold]Action[/]").Centered());
        controls.AddRow("[yellow]Enter[/]", "Start a round");
        controls.AddRow("[yellow]C[/]", "Cash out during a round");
        controls.AddRow("[yellow]Q[/]", "Quit from the main menu");

        AnsiConsole.Write(Align.Center(controls));
        AnsiConsole.WriteLine();
        AnsiConsole.WriteLine();
        AnsiConsole.WriteLine();


        // Start panel (centered)
        var panel = new Panel("[bold cyan]Press Enter to begin[/]\n[dim]You can quit later with 'q' at the prompt[/]")
        {
            Border = BoxBorder.Double,
            BorderStyle = new Style(Color.White),
            Padding = new Padding(2, 1),
            Expand = false
        };
        panel.Header = new PanelHeader("[cyan]Let’s play![/]", Justify.Center);

        AnsiConsole.Write(Align.Center(panel));

    }
}
