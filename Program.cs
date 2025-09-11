using System;
using System.Threading;

class Program
{
    static void Main()
    {
        Random rng = new Random();

        while (true)
        {
            Console.WriteLine("=== CRASH GAME ===");
            Console.WriteLine("Press Enter to start a round, or type 'q' to quit:");
            string input = Console.ReadLine();
            if (input?.ToLower() == "q")
                break;

            PlayRound(rng);
        }

        Console.WriteLine("Thanks for playing!");
    }

    static void PlayRound(Random rng)
    {
        int crashPoint = rng.Next(1, 10); // crash between 1–100
        int multiplier = 1;
        bool cashedOut = false;

        Console.WriteLine("Round starting... (press 'c' to cash out at any time)");

        while (true)
        {
            // Check if user pressed 'c' to cash out (non-blocking)
            if (Console.KeyAvailable)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.C)
                {
                    Console.WriteLine($"✅ You cashed out at {multiplier}x!");
                    cashedOut = true;
                    break;
                }
            }

            // Print current multiplier
            Console.WriteLine($"Multiplier: {multiplier}x");

            // Check for crash
            if (multiplier == crashPoint)
            {
                Console.WriteLine($"💥 Crashed at {crashPoint}x!");
                break;
            }

            multiplier++;
            Thread.Sleep(1000); // 1 second delay
        }

        if (!cashedOut && multiplier != crashPoint)
        {
            Console.WriteLine("Round ended.\n");
        }
    }


    // TODO
    /*
        1. Add button for CASHING OUT
        2. Add nice image for game start (ASCII Art)
        3. Balance logic (start with $100)
        4. Come up with algorithm for calculating when its going to bust
        5. Spetre graph for watching multiplier
        6. Should see where the game busts if cashout
        7. ASCII art for when we busts
    */

}
