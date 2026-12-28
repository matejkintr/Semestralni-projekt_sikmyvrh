using System;
using System.Globalization;
using System.Text;

namespace SikmyVrhSimulator
{
    internal class Program
    {
        // Rozměry 2D plátna (vejde se bezpečně do standardního okna konzole 80x25)
        const int SIRKA = 68;
        const int VYSKA = 17;

        // Měřítko: 1 znak vodorovně = 1 metr, 1 znak svisle = 2 metry
        // (znaky v konzoli jsou zhruba 2x vyšší než širší, díky tomu vypadá úhel 45° reálně)
        const double MERITKO_X = 1.0;
        const double MERITKO_Y = 0.5;

        // Znaky používané v 2D poli plátna
        const char ZNAK_PRAZDNO = ' ';
        const char ZNAK_ZEM = '#';
        const char ZNAK_ZED = '█';
        const char ZNAK_MICEK = 'O';

        // 1D pole s nabídkou planet a jejich gravitačním zrychlením [m/s²]
        static readonly string[] NazvyPlanet = { "Země", "Měsíc", "Mars", "Jupiter" };
        static readonly double[] GravitacePlanet = { 9.81, 1.62, 3.72, 24.79 };

        static void Main()
        {
            // Nastavení UTF-8 pro správné vykreslení češtiny a znaku zdi (█)
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Fyzikální simulátor šikmého vrhu";

            // 2D pole sloužící jako vykreslovací plátno
            char[,] platno = new char[VYSKA, SIRKA];

            // Hlavní smyčka programu – umožňuje opakované spouštění bez ukončení aplikace
            bool bezProgram = true;
            while (bezProgram)
            {
                Console.Clear();
                VypisHlavickuMenu();

                int volba = NactiInt("Vyber možnost (1-4): ", 1, 4);

                switch (volba)
                {
                    case 1:
                        SpustSandbox(platno);
                        break;
                    case 2:
                        ZobrazRozpracovano("Minihra: Trefa na cíl přes překážku");
                        break;
                    case 3:
                        ZobrazRozpracovano("Historie posledních hodů");
                        break;
                    case 4:
                        bezProgram = false;
                        Console.ForegroundColor = ConsoleColor.Cyan;
                        Console.WriteLine("\nDíky za vyzkoušení simulátoru. Ahoj!");
                        Console.ResetColor();
                        break;
                }
            }
        }

        /// <summary>
        /// Vypíše úvodní barevné menu aplikace.
        /// </summary>
        static void VypisHlavickuMenu()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("============================================================");
            Console.WriteLine("        FYZIKÁLNÍ SIMULÁTOR ŠIKMÉHO VRHU S ODRAZY           ");
            Console.WriteLine("============================================================");
            Console.ResetColor();
            Console.WriteLine("  1) Volný hod (Sandbox) – vlastní parametry a náhled scény");
            Console.WriteLine("  2) Minihra: Trefa na cíl přes překážku [ve vývoji]");
            Console.WriteLine("  3) Historie posledních hodů [ve vývoji]");
            Console.WriteLine("  4) Konec programu");
            Console.WriteLine("------------------------------------------------------------");
        }

        /// <summary>
        /// Režim volného hodu: načte parametry, připraví 2D plátno a vykreslí připravenou scénu.
        /// V dalším commitu se sem přidá samotná fyzikální animace letu.
        /// </summary>
        static void SpustSandbox(char[,] platno)
        {
            bool opakovatSandbox = true;

            while (opakovatSandbox)
            {
                Console.Clear();
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("--- REŽIM: VOLNÝ HOD (SANDBOX) ---\n");
                Console.ResetColor();

                int indexPlanety = VyberPlanetu();
                double v0 = NactiDouble("Počáteční rychlost v0 [5 - 50 m/s]: ", 5.0, 50.0);
                double uhel = NactiDouble("Úhel odhodu [5 - 85°]: ", 5.0, 85.0);
                double odrazivost = NactiDouble("Odrazivost míčku [0,0 - 0,95]: ", 0.0, 0.95);
                double vitr = NactiDouble("Síla větru [-5,0 (proti) až +5,0 (po větru) m/s²]: ", -5.0, 5.0);

                Console.WriteLine("\nChceš na hřiště umístit zeď (překážku)?");
                int volbaZdi = NactiInt("  1) Ano   2) Ne: ", 1, 2);
                bool maZed = (volbaZdi == 1);

                double zedX = 0.0;
                double zedVyska = 0.0;
                if (maZed)
                {
                    zedX = NactiDouble("  Vzdálenost zdi od startu [10 - 55 m]: ", 10.0, 55.0);
                    zedVyska = NactiDouble("  Výška zdi [4 - 24 m]: ", 4.0, 24.0);
                }

                // Příprava 2D plátna se zemí a případnou zdí
                InicializujPlatno(platno, maZed, zedX, zedVyska);

                // Výchozí poloha míčku (0,5 m; 0,5 m) převedená na indexy 2D pole
                double startX = 0.5;
                double startY = 0.5;
                int startSloupec = (int)Math.Round(startX * MERITKO_X);
                int startRadek = (VYSKA - 2) - (int)Math.Round(startY * MERITKO_Y);

                if (JeUvnitrPlochy(startRadek, startSloupec) && JePrepisovatelnePole(platno[startRadek, startSloupec]))
                {
                    platno[startRadek, startSloupec] = ZNAK_MICEK;
                }

                // Vyčištění vstupních dotazů a vykreslení připravené 2D scény
                Console.Clear();
                VykresliPlatno(
                    platno,
                    NazvyPlanet[indexPlanety],
                    GravitacePlanet[indexPlanety],
                    vitr,
                    0.0, startY, startX, 0
                );

                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"Plátno připraveno (v0 = {v0:F1} m/s, úhel = {uhel:F1}°, odrazivost = {odrazivost:F2}).");
                Console.ResetColor();
                Console.WriteLine("Legenda: O = míček | # = zem | █ = zeď  (animace letu přibude v dalším commitu)");

                Console.WriteLine("\nDalší akce:");
                Console.WriteLine("  1) Nastavit a vykreslit scénu znovu");
                Console.WriteLine("  2) Zpět do hlavního menu");
                if (NactiInt("Volba (1-2): ", 1, 2) == 2)
                {
                    opakovatSandbox = false;
                }
            }
        }

        /// <summary>
        /// Překreslí celé 2D pole i informační lišty bez blikání (pomocí SetCursorPosition).
        /// </summary>
        static void VykresliPlatno(
            char[,] platno,
            string planeta,
            double gravitace,
            double vitr,
            double cas,
            double aktualniY,
            double aktualniX,
            int odrazy)
        {
            Console.SetCursorPosition(0, 0);

            // Horní lišta
            Console.ForegroundColor = ConsoleColor.Cyan;
            string horniText = $" Planeta: {planeta} ({gravitace:F2} m/s²) | Vítr: {vitr:+0.0;-0.0;0.0} m/s²";
            Console.WriteLine("+" + new string('-', SIRKA) + "+");
            Console.WriteLine("|" + horniText.PadRight(SIRKA).Substring(0, SIRKA) + "|");
            Console.WriteLine("+" + new string('-', SIRKA) + "+");
            Console.ResetColor();

            // Vykreslení 2D pole s optimalizovaným přepínáním barev po úsecích
            for (int r = 0; r < VYSKA; r++)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write("|");

                ConsoleColor aktualniBarva = ConsoleColor.Gray;
                StringBuilder usek = new StringBuilder();

                for (int s = 0; s < SIRKA; s++)
                {
                    char znak = platno[r, s];
                    ConsoleColor barvaZnaku = ZiskejBarvuZnaku(znak);

                    if (barvaZnaku != aktualniBarva)
                    {
                        if (usek.Length > 0)
                        {
                            Console.ForegroundColor = aktualniBarva;
                            Console.Write(usek.ToString());
                            usek.Clear();
                        }
                        aktualniBarva = barvaZnaku;
                    }
                    usek.Append(znak);
                }

                if (usek.Length > 0)
                {
                    Console.ForegroundColor = aktualniBarva;
                    Console.Write(usek.ToString());
                }

                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine("|");
            }

            // Spodní stavová lišta
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("+" + new string('-', SIRKA) + "+");
            string dolniText = $" Čas: {cas:F2} s | Výška: {aktualniY:F1} m | Vzdálenost: {aktualniX:F1} m | Odrazy: {odrazy}";
            Console.WriteLine("|" + dolniText.PadRight(SIRKA).Substring(0, SIRKA) + "|");
            Console.WriteLine("+" + new string('-', SIRKA) + "+");
            Console.ResetColor();
        }

        /// <summary>
        /// Vrátí barvu v konzoli podle typu znaku v 2D poli.
        /// </summary>
        static ConsoleColor ZiskejBarvuZnaku(char znak)
        {
            switch (znak)
            {
                case ZNAK_MICEK: return ConsoleColor.Yellow;
                case ZNAK_ZEM: return ConsoleColor.Green;
                case ZNAK_ZED: return ConsoleColor.Red;
                default: return ConsoleColor.Gray;
            }
        }

        /// <summary>
        /// Vyčistí celé 2D pole a vykreslí do něj zem a případnou překážku.
        /// </summary>
        static void InicializujPlatno(char[,] platno, bool maZed, double zedX, double zedVyska)
        {
            for (int r = 0; r < VYSKA; r++)
            {
                for (int s = 0; s < SIRKA; s++)
                {
                    platno[r, s] = ZNAK_PRAZDNO;
                }
            }

            ObnovObjektyNaPlatne(platno, maZed, zedX, zedVyska);
        }

        /// <summary>
        /// Zapíše na plátno zem a případnou zeď.
        /// </summary>
        static void ObnovObjektyNaPlatne(char[,] platno, bool maZed, double zedX, double zedVyska)
        {
            // Smazání staré zdi (využije se později při ponechání staré stopy)
            for (int r = 0; r < VYSKA - 1; r++)
            {
                for (int s = 0; s < SIRKA; s++)
                {
                    if (platno[r, s] == ZNAK_ZED)
                    {
                        platno[r, s] = ZNAK_PRAZDNO;
                    }
                }
            }

            // Vykreslení země na poslední řádek
            for (int s = 0; s < SIRKA; s++)
            {
                platno[VYSKA - 1, s] = ZNAK_ZEM;
            }

            // Vykreslení zdi (překážky) o šířce 2 znaky
            if (maZed)
            {
                int sloupecZdi = (int)Math.Round(zedX * MERITKO_X);
                int vyskaRadku = (int)Math.Round(zedVyska * MERITKO_Y);
                int horniRadek = Math.Max(0, (VYSKA - 1) - vyskaRadku);

                for (int r = horniRadek; r < VYSKA - 1; r++)
                {
                    for (int sirka = 0; sirka < 2; sirka++)
                    {
                        int s = sloupecZdi + sirka;
                        if (s >= 0 && s < SIRKA)
                        {
                            platno[r, s] = ZNAK_ZED;
                        }
                    }
                }
            }
        }

        static bool JeUvnitrPlochy(int radek, int sloupec)
        {
            return radek >= 0 && radek < VYSKA - 1 && sloupec >= 0 && sloupec < SIRKA;
        }

        static bool JePrepisovatelnePole(char znak)
        {
            return znak != ZNAK_ZED && znak != ZNAK_ZEM;
        }

        /// <summary>
        /// Dočasná obrazovka pro části menu, které budou doplněny v dalších commitech.
        /// </summary>
        static void ZobrazRozpracovano(string nazevSekce)
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"--- {nazevSekce.ToUpper()} ---\n");
            Console.ResetColor();
            Console.WriteLine("Tato funkce bude implementována v další fázi vývoje.");
            Console.WriteLine("\nStiskni libovolnou klávesu pro návrat do menu...");
            Console.ReadKey(true);
        }

        /// <summary>
        /// Menu pro výběr planety z 1D polí.
        /// </summary>
        static int VyberPlanetu()
        {
            Console.WriteLine("Vyber planetu (gravitaci):");
            for (int i = 0; i < NazvyPlanet.Length; i++)
            {
                Console.WriteLine($"  {i + 1}) {NazvyPlanet[i],-8} (g = {GravitacePlanet[i]:F2} m/s²)");
            }
            int volba = NactiInt($"Planeta (1-{NazvyPlanet.Length}): ", 1, NazvyPlanet.Length);
            return volba - 1;
        }

        /// <summary>
        /// Bezpečně načte celé číslo v zadaném rozsahu pomocí int.TryParse.
        /// </summary>
        static int NactiInt(string vyzva, int min, int max)
        {
            while (true)
            {
                Console.Write(vyzva);
                string vstup = Console.ReadLine() ?? "";

                if (int.TryParse(vstup, out int hodnota) && hodnota >= min && hodnota <= max)
                {
                    return hodnota;
                }

                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"  Chyba: Zadej prosím celé číslo v rozsahu {min} až {max}.");
                Console.ResetColor();
            }
        }

        /// <summary>
        /// Bezpečně načte desetinné číslo v zadaném rozsahu pomocí double.TryParse.
        /// Podporuje jak desetinnou tečku, tak čárku.
        /// </summary>
        static double NactiDouble(string vyzva, double min, double max)
        {
            while (true)
            {
                Console.Write(vyzva);
                string vstup = (Console.ReadLine() ?? "").Trim().Replace(',', '.');

                if (double.TryParse(vstup, NumberStyles.Float, CultureInfo.InvariantCulture, out double hodnota)
                    && hodnota >= min && hodnota <= max)
                {
                    return hodnota;
                }

                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"  Chyba: Zadej prosím platné číslo v rozsahu {min} až {max}.");
                Console.ResetColor();
            }
        }
    }
}