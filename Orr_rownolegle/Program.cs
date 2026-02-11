using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Orr_rownolegle
{
    class Program
    {
        static async Task Main()
        {
            LoginFileName login_file_name = LoginFileName.None;
            PasswordFileName password_file_name = PasswordFileName.None;
            int coreCount = 1;
            bool runSim;

            do
            {
                login_file_name = ChooseLoginFile();
                password_file_name = ChoosePasswordFile();
                coreCount = ChooseCoreCount();

                runSim = ShowSummary(login_file_name, password_file_name, coreCount);

            } while (!runSim);

            await RunSimulation(login_file_name, password_file_name, coreCount);
        }

        static async Task RunSimulation(LoginFileName loginFile, PasswordFileName passwordFile, int coreCount)
        {
            Console.Clear();
            Console.WriteLine("Inicjalizacja symulacji...\n");

            var sim = await Simulation.CreateAsync(loginFile, passwordFile, coreCount);

            Console.Clear();
            
            sim.RunBruteForce(coreCount);
            sim.RunBruteForce(1);

            sim.PrintSummary();
            
            Console.WriteLine("\nNaciśnij dowolny klawisz, aby zakończyć...");
            Console.ReadKey(true);
        }

        static bool ShowSummary(LoginFileName login, PasswordFileName password, int cores)
        {
            Console.Clear();
            bool runSim = false;

            var summaryMenu = new Menu(
                "=== Podsumowanie wyboru ===" +
                $"\nPlik loginów: {login}" +
                $"\nPlik haseł: {password}" +
                $"\nLiczba rdzeni: {cores}",
                new List<MenuOption>
                {
                    new MenuOption("Rozpocznij symulację", () => runSim = true),
                    new MenuOption("Zmień parametry", () => runSim = false)
                });

            summaryMenu.Show();
            return runSim;
        }

        static LoginFileName ChooseLoginFile()
        {
            Console.Clear();
            LoginFileName choice = LoginFileName.None;

            var menu = new Menu("Wybierz plik loginów:", new List<MenuOption>
            {
                new MenuOption("Mały (ok. 30)", () => choice = LoginFileName.l_small),
                new MenuOption("Średni (ok. 1 000)", () => choice = LoginFileName.l_big),
                new MenuOption("Duży (ok. 100 000)", () => choice = LoginFileName.l_100_000),
            });

            menu.Show();
            return choice;
        }

        static PasswordFileName ChoosePasswordFile()
        {
            Console.Clear();
            PasswordFileName choice = PasswordFileName.None;

            var menu = new Menu("Wybierz plik haseł:", new List<MenuOption>
            {
                new MenuOption("Mały (ok. 1 000)", () => choice = PasswordFileName.p_1000),
                new MenuOption("Średni (ok. 10 000)", () => choice = PasswordFileName.p_10000),
                new MenuOption("Duży (ok. 100 000)", () => choice = PasswordFileName.p_100000)
            });

            menu.Show();
            return choice;
        }

        static int ChooseCoreCount()
        {
            Console.Clear();
            int maxCores = Environment.ProcessorCount / 2;
            int chosen = 1;

            var options = new List<MenuOption>();
            for (int i = 1; i <= maxCores; i++)
            {
                int coreNum = i;
                options.Add(new MenuOption($"{coreNum} {(coreNum == 1 ? "rdzeń" : "rdzenie")}", () => chosen = coreNum));
            }

            var menu = new Menu($"Wybierz liczbę rdzeni (max {maxCores}):", options);
            menu.Show();
            return chosen;
        }
    }
}
