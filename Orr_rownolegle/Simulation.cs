namespace Orr_rownolegle
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    public class Simulation
    {
        private readonly LoginFileName login_file_name;
        private readonly PasswordFileName password_file_name;
        private readonly int core_Count;

        private List<string> Passwords = new();
        private List<string> Logins = new();

        private string? chosenPassword;
        private string? chosenLogin;

        private volatile bool found;

        // result
        private string? foundLogin;
        private string? foundPassword;

        // progress
        private long checkedCount; // atomic counter
        
        // checked entries for sim type
        private long entriesSeq;
        private long entriesPar;
        
        // times for sim type
        private TimeSpan elapsedSeq;
        private TimeSpan elapsedPar;

        private Simulation(LoginFileName loginFile, PasswordFileName passwordFile, int coreCount)
        {
            login_file_name = loginFile;
            password_file_name = passwordFile;
            core_Count = coreCount;
        }

        public static async Task<Simulation> CreateAsync(LoginFileName loginFile, PasswordFileName passwordFile, int coreCount)
        {
            var sim = new Simulation(loginFile, passwordFile, coreCount);
            await sim.LoadDataAsync();
            return sim;
        }

        private async Task LoadDataAsync()
        {
            string BackUpPathPrefix = @"../../../TxtFiles/";

            var loginTask = FileUtill.GetLinesAsync(BackUpPathPrefix + login_file_name.ToString() + ".txt");
            var passwordTask = FileUtill.GetLinesAsync(BackUpPathPrefix + password_file_name.ToString() + ".txt");

            await Task.WhenAll(loginTask, passwordTask);

            Logins = loginTask.Result;
            Passwords = passwordTask.Result;

            ChooseLogin();
            ChoosePassword();
        }

        private void ChooseLogin()
        {
            if (Logins.Count == 0)
                throw new InvalidOperationException("No logins loaded.");

            var randIndex = new Random().Next(0, Logins.Count);
            chosenLogin = Logins[randIndex];
        }

        private void ChoosePassword()
        {
            if (Passwords.Count == 0)
                throw new InvalidOperationException("No passwords loaded.");

            var randIndex = new Random().Next(0, Passwords.Count);
            chosenPassword = Passwords[randIndex];
        }

        private bool CheckCredentials(string login, string password)
        {
            return (chosenLogin == login && chosenPassword == password);
        }
        
        public void RunBruteForce(int coresCount)
        {
            int L = Logins.Count;
            int P = Passwords.Count;
            long total = (long)L * P;

            if (L == 0 || P == 0)
                throw new InvalidOperationException("Empty login or password list.");

            // reset stanu
            found = false;
            foundLogin = null;
            foundPassword = null;
            checkedCount = 0;

            long chunk = total / coresCount;

            Thread[] threads = new Thread[coresCount];
            object sync = new object();

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            
            using var progressTimer = new Timer(_ =>
            {
                long done = Interlocked.Read(ref checkedCount);
                double pct = total == 0 ? 0 : (double)done / total * 100;
                var elapsed = stopwatch.Elapsed;
                double seconds = elapsed.TotalSeconds;
                double opsPerSec = seconds > 0 ? done / seconds : 0;

                Console.SetCursorPosition(0, 0);
                Console.WriteLine(coresCount != 1 ? "Tryb Równoległy" : "Tryb Sekwencyjny");
                Console.WriteLine($"Progres: {done}/{total} ({pct:0.00}%)");
                Console.WriteLine($"Czas: {elapsed:hh\\:mm\\:ss}");
                Console.WriteLine($"Prędkość: {opsPerSec / 1_000_000:0.00} mln operacji/s");
            },
            null, 0, 200);

            //aktualizacja
            //Zmiana na mniejszą ilość operacji IO do globalnych zmiennych
            //Zmiana na automatyczne przydzielanie wątków przez managera, zamiast pinowania do corów
            //Efekt - przyspieszenie obliczen równoległych z 20mln operacji na s do 300-400 !!
            
            const int BATCH_SIZE = 64;          // ile kombinacji obrabiamy w jednym „batchu”
            const long FLUSH_THRESHOLD = 10_000; // co ile lokalnych operacji aktualizujemy globalny licznik
            var FOUND_CHECK_MASK = 0xFFF;       // co ile sprawdzamy globalny found

            for (int t = 0; t < coresCount; t++)
            {
                int workerId = t;

                threads[t] = new Thread(() =>
                {
                    long start = chunk * workerId;
                    long end = (workerId == coresCount - 1) ? total : start + chunk;

                    long localChecked = 0;
                    bool localStop = false;

                    long i = start;

                    while (i < end && !localStop)
                    {
                        // batchujemy, żeby zmniejszyć powroty do pętli i sprawdzania warunków
                        long batchEnd = Math.Min(i + BATCH_SIZE, end);

                        for (; i < batchEnd; i++)
                        {
                            // co pewien czas sprawdzamy współdzielone found, żeby nie robić tego w każdej iteracji
                            if ((i & FOUND_CHECK_MASK) == 0 && found)
                            {
                                localStop = true;
                                break;
                            }

                            int loginIndex = (int)(i / P); 
                            int passwordIndex = (int)(i % P);

                            localChecked++;

                            if (CheckCredentials(Logins[loginIndex], Passwords[passwordIndex]))
                            {
                                lock (sync)
                                {
                                    if (!found)
                                    {
                                        found = true;
                                        foundLogin = Logins[loginIndex];
                                        foundPassword = Passwords[passwordIndex];
                                    }
                                }
                                localStop = true;
                                break;
                            }
                        }

                        // co pewien czas zrzucamy lokalny licznik do globalnego
                        if (localChecked >= FLUSH_THRESHOLD)
                        {
                            Interlocked.Add(ref checkedCount, localChecked);
                            localChecked = 0;
                        }
                    }

                    // ostatnia porcja lokalnego licznika
                    if (localChecked > 0)
                    {
                        Interlocked.Add(ref checkedCount, localChecked);
                    }
                });

                threads[t].IsBackground = true;
                threads[t].Start();
            }

            foreach (var thread in threads)
                thread.Join();

            stopwatch.Stop();

            // zapisujemy czasy i ilości w zależności od trybu
            if (coresCount != 1)
            {
                entriesPar = checkedCount;
                elapsedPar = stopwatch.Elapsed;
            }
            else
            {
                entriesSeq = checkedCount;
                elapsedSeq = stopwatch.Elapsed;
            }

            double totalSeconds = stopwatch.Elapsed.TotalSeconds;
            double totalOpsPerSec = totalSeconds > 0 ? checkedCount / totalSeconds : 0;

            Console.WriteLine();
            Console.WriteLine($"Zakończono. Czas: {stopwatch.Elapsed:hh\\:mm\\:ss}");
            Console.WriteLine($"Średnia prędkość: {totalOpsPerSec / 1_000_000:0.00} mln operacji/s");

            if (found)
                Console.WriteLine($"Znaleziono: {foundLogin} / {foundPassword}");
            else
                Console.WriteLine("Nie znaleziono.");
        }




        public void PrintSummary()
        {
            Console.Clear();
            
            Console.WriteLine($"Czas sekwencyjnie: {elapsedSeq:hh\\:mm\\:ss}");
            Console.WriteLine($"Ilość iteracji sekwencyjnie: {entriesSeq}");
            
            Console.WriteLine("\n");
            
            Console.WriteLine($"Czas równolegle: {elapsedPar:hh\\:mm\\:ss}");
            Console.WriteLine($"Ilość iteracji równolegle: {entriesPar}");
            Console.WriteLine($"Użyto {core_Count} rdzeni");

        }
    }
}
