using System;
using System.Globalization;
using System.Text;

namespace SikmyVrhSimulator
{
    internal class Program
    {
        // 1D pole s nabídkou planet a jejich gravitačním zrychlením [m/s²]
        static readonly string[] NazvyPlanet = { "Země", "Měsíc", "Mars", "Jupiter" };
        static readonly double[] GravitacePlanet = { 9.81, 1.62, 3.72, 24.79 };

        static void Main()
        {
            // Nastavení UTF-8 pro správné vykreslení české diakritiky
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Fyzikální simulátor šikmého vrhu";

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
                        SpustSandbox();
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
            Console.WriteLine("  1) Volný hod (Sandbox) – vlastní parametry");
            Console.WriteLine("  2) Minihra: Trefa na cíl přes překážku [ve vývoji]");
            Console.WriteLine("  3) Historie posledních hodů [ve vývoji]");
            Console.WriteLine("  4) Konec programu");
            Console.WriteLine("------------------------------------------------------------");
        }

        /// <summary>
        /// Režim volného hodu: v 1. verzi načte a ověří všechny vstupy od uživatele.
        /// V dalším commitu se sem napojí 2D plátno a fyzikální výpočet.
        /// </summary>
        static void SpustSandbox()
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

                // Kontrolní výpis načtených parametrů (dočasně místo samotné animace)
                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("=== PARAMETRY ÚSPĚŠNĚ NAČTENY ===");
                Console.ResetColor();
                Console.WriteLine($"  Planeta:     {NazvyPlanet[indexPlanety]} (g = {GravitacePlanet[indexPlanety]:F2} m/s²)");
                Console.WriteLine($"  Rychlost v0: {v0:F1} m/s | Úhel: {uhel:F1}°");
                Console.WriteLine($"  Odrazivost:  {odrazivost:F2} | Vítr: {vitr:+0.0;-0.0;0.0} m/s²");
                if (maZed)
                {
                    Console.WriteLine($"  Překážka:    zeď ve vzdálenosti {zedX:F1} m (výška {zedVyska:F1} m)");
                }
                else
                {
                    Console.WriteLine("  Překážka:    bez zdi");
                }
                Console.WriteLine("\n(Vykreslování 2D plátna a simulace letu bude přidáno v dalším kroku.)");

                Console.WriteLine("\nDalší akce:");
                Console.WriteLine("  1) Zadat parametry znovu");
                Console.WriteLine("  2) Zpět do hlavního menu");
                if (NactiInt("Volba (1-2): ", 1, 2) == 2)
                {
                    opakovatSandbox = false;
                }
            }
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