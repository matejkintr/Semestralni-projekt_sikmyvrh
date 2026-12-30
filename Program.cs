using System;
using System.Globalization;
using System.Text;
using System.Threading;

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
        const double MAX_X = SIRKA / MERITKO_X;

        // Znaky používané v 2D poli plátna
        const char ZNAK_PRAZDNO = ' ';
        const char ZNAK_ZEM = '#';
        const char ZNAK_ZED = '█';
        const char ZNAK_CIL = 'X';
        const char ZNAK_MICEK = 'O';
        const char ZNAK_STOPA_NOVA = '*';
        const char ZNAK_STOPA_STARA = '.';

        // 1D pole s nabídkou planet a jejich gravitačním zrychlením [m/s²]
        static readonly string[] NazvyPlanet = { "Země", "Měsíc", "Mars", "Jupiter" };
        static readonly double[] GravitacePlanet = { 9.81, 1.62, 3.72, 24.79 };

        // 1D pole pro ukládání historie posledních 10 hodů
        const int MAX_HISTORIE = 10;
        static readonly string[] HistoriePlaneta = new string[MAX_HISTORIE];
        static readonly double[] HistorieDolet = new double[MAX_HISTORIE];
        static readonly double[] HistorieMaxVyska = new double[MAX_HISTORIE];
        static readonly int[] HistorieOdrazy = new int[MAX_HISTORIE];
        static int pocetZaznamu = 0;

        static readonly Random Nahoda = new Random();

        static void Main()
        {
            // Nastavení UTF-8 pro správné vykreslení češtiny a znaku zdi (█)
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Fyzikální simulátor šikmého vrhu";

            // 2D pole sloužící jako vykreslovací plátno
            char[,] platno = new char[VYSKA, SIRKA];
            bool prvniSpusteniSandboxu = true;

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
                        SpustSandbox(platno, ref prvniSpusteniSandboxu);
                        break;
                    case 2:
                        SpustMinihru(platno);
                        prvniSpusteniSandboxu = true; // Po minihře vyčistíme plátno pro sandbox
                        break;
                    case 3:
                        VypisHistoriiHodu();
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
            Console.WriteLine("  1) Volný hod (Sandbox) – vlastní parametry + srovnání stop");
            Console.WriteLine("  2) Minihra: Trefa na cíl přes překážku");
            Console.WriteLine("  3) Historie posledních hodů");
            Console.WriteLine("  4) Konec programu");
            Console.WriteLine("------------------------------------------------------------");
        }

        /// <summary>
        /// Režim volného hodu: uživatel si zvolí všechny fyzikální parametry.
        /// Stopa minulého hodu zůstane na plátně pro vizuální porovnání.
        /// </summary>
        static void SpustSandbox(char[,] platno, ref bool cistitPlatno)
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

                double zedX = 30.0;
                double zedVyska = 10.0;
                if (maZed)
                {
                    zedX = NactiDouble("  Vzdálenost zdi od startu [10 - 55 m]: ", 10.0, 55.0);
                    zedVyska = NactiDouble("  Výška zdi [4 - 24 m]: ", 4.0, 24.0);
                }

                // Příprava plátna: buď zcela nové, nebo převedeme minulou stopu '*' na tečky '.'
                if (cistitPlatno)
                {
                    InicializujPlatno(platno, maZed, zedX, zedVyska, false, 0, 0);
                    cistitPlatno = false;
                }
                else
                {
                    PrevedStopyNaStare(platno);
                    ObnovObjektyNaPlatne(platno, maZed, zedX, zedVyska, false, 0, 0);
                }

                // Spuštění fyzikální simulace
                SpustSimulaci(
                    platno,
                    NazvyPlanet[indexPlanety],
                    GravitacePlanet[indexPlanety],
                    v0, uhel, odrazivost, vitr,
                    maZed, zedX, zedVyska,
                    false, 0, 0,
                    out double dolet, out double maxVyska, out double dobaLetu, out int odrazy, out _
                );

                UlozDoHistorie(NazvyPlanet[indexPlanety], dolet, maxVyska, odrazy);
                VypisStatistiky(dolet, maxVyska, dobaLetu, odrazy, false, false);

                Console.WriteLine("\nDalší akce:");
                Console.WriteLine("  1) Další hod (ponechat minulou stopu pro porovnání)");
                Console.WriteLine("  2) Další hod (vyčistit plátno)");
                Console.WriteLine("  3) Zpět do hlavního menu");
                int dalsi = NactiInt("Volba (1-3): ", 1, 3);

                if (dalsi == 2)
                {
                    cistitPlatno = true;
                }
                else if (dalsi == 3)
                {
                    opakovatSandbox = false;
                }
            }
        }

        /// <summary>
        /// Režim minihry: vygeneruje náhodnou překážku, cíl a vítr.
        /// Hráč ladí rychlost a úhel, dokud cíl netrefí nebo kolo nevzdá.
        /// </summary>
        static void SpustMinihru(char[,] platno)
        {
            bool hratDalsiKolo = true;

            while (hratDalsiKolo)
            {
                // Náhodné vygenerování podmínek mise
                int indexPlanety = Nahoda.Next(0, 3); // Země, Měsíc nebo Mars
                double gravitace = GravitacePlanet[indexPlanety];
                string planeta = NazvyPlanet[indexPlanety];
                double vitr = Math.Round((Nahoda.NextDouble() * 4.0) - 2.0, 1); // -2.0 až +2.0 m/s²
                double odrazivost = 0.65;

                double zedX = Nahoda.Next(18, 36);
                double zedVyska = Nahoda.Next(8, 18);
                double cilOd = Nahoda.Next((int)zedX + 10, SIRKA - 8);
                double cilDo = cilOd + 5.0;

                InicializujPlatno(platno, true, zedX, zedVyska, true, cilOd, cilDo);

                int pokusy = 0;
                bool zasah = false;
                bool vzdatKolo = false;

                while (!zasah && !vzdatKolo)
                {
                    pokusy++;
                    Console.Clear();
                    Console.ForegroundColor = ConsoleColor.Magenta;
                    Console.WriteLine($"--- MINIHRA: TREFA NA CÍL (Pokus č. {pokusy}) ---");
                    Console.ResetColor();
                    Console.WriteLine($"Planeta: {planeta} (g = {gravitace:F2} m/s²) | Vítr: {vitr:+0.0;-0.0;0.0} m/s²");
                    Console.WriteLine($"Zeď ve vzdálenosti: {zedX:F0} m (výška {zedVyska:F0} m) | Cíl: {cilOd:F0} - {cilDo:F0} m\n");

                    double v0 = NactiDouble("Zadej počáteční rychlost v0 [5 - 50 m/s]: ", 5.0, 50.0);
                    double uhel = NactiDouble("Zadej úhel odhodu [5 - 85°]: ", 5.0, 85.0);

                    if (pokusy > 1)
                    {
                        PrevedStopyNaStare(platno);
                        ObnovObjektyNaPlatne(platno, true, zedX, zedVyska, true, cilOd, cilDo);
                    }

                    SpustSimulaci(
                        platno, planeta, gravitace, v0, uhel, odrazivost, vitr,
                        true, zedX, zedVyska, true, cilOd, cilDo,
                        out double dolet, out double maxVyska, out double dobaLetu, out int odrazy, out zasah
                    );

                    UlozDoHistorie(planeta, dolet, maxVyska, odrazy);
                    VypisStatistiky(dolet, maxVyska, dobaLetu, odrazy, true, zasah);

                    if (zasah)
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.WriteLine($"\n>>> SKVĚLÁ PRÁCE! Cíl jsi trefil na {pokusy}. pokus! <<<");
                        Console.ResetColor();
                    }
                    else
                    {
                        Console.WriteLine("\n  1) Zkusit další pokus   2) Vzdát kolo");
                        if (NactiInt("Volba (1-2): ", 1, 2) == 2)
                        {
                            vzdatKolo = true;
                        }
                    }
                }

                Console.WriteLine("\nChceš vygenerovat novou misi?");
                hratDalsiKolo = (NactiInt("  1) Ano, nová mise   2) Zpět do menu: ", 1, 2) == 1);
            }
        }

        /// <summary>
        /// Hlavní numerická smyčka simulace (semi-implicitní Eulerova metoda po malých krocích).
        /// </summary>
        static void SpustSimulaci(
            char[,] platno,
            string nazevPlanety,
            double gravitace,
            double v0,
            double uhelStupne,
            double odrazivost,
            double vitr,
            bool maZed,
            double zedX,
            double zedVyska,
            bool maCil,
            double cilOd,
            double cilDo,
            out double finalniDolet,
            out double maxVyska,
            out double dobaLetu,
            out int pocetOdrazu,
            out bool zasahCile)
        {
            // Převod úhlu ze stupňů na radiány a rozklad rychlosti na složky vx, vy
            double uhelRad = uhelStupne * Math.PI / 180.0;
            double vx = v0 * Math.Cos(uhelRad);
            double vy = v0 * Math.Sin(uhelRad);

            double x = 0.5;
            double y = 0.5;

            const double dt = 0.025;      // Fyzikální časový krok [s]
            const double zedSirka = 2.0;  // Šířka překážky [m]

            dobaLetu = 0.0;
            maxVyska = y;
            pocetOdrazu = 0;
            zasahCile = false;

            int posledniRadek = -1;
            int posledniSloupec = -1;

            Console.Clear();
            try
            {
                Console.CursorVisible = false;
            }
            catch { /* Některé terminály nemusí podporovat skrytí kurzoru */ }

            try
            {
                int krokSnimku = 0;
                bool letPokracuje = true;

                while (letPokracuje && dobaLetu < 60.0)
                {
                    double predX = x;
                    double predY = y;

                    // 1. Aktualizace rychlosti a polohy
                    vy -= gravitace * dt;
                    vx += vitr * dt;
                    x += vx * dt;
                    y += vy * dt;
                    dobaLetu += dt;

                    if (y > maxVyska)
                    {
                        maxVyska = y;
                    }

                    // 2. Kontrola kolize se zdí (pokud je aktivní)
                    if (maZed && x >= zedX && x <= zedX + zedSirka && y <= zedVyska)
                    {
                        if (predY > zedVyska)
                        {
                            // Náraz na horní hranu zdi
                            y = zedVyska + 0.05;
                            vy = -vy * odrazivost;
                        }
                        else
                        {
                            // Náraz z boku do zdi
                            x = (predX < zedX) ? zedX - 0.05 : zedX + zedSirka + 0.05;
                            vx = -vx * odrazivost;
                        }
                        pocetOdrazu++;
                    }

                    // 3. Kontrola dopadu na zem (y <= 0)
                    if (y <= 0.0)
                    {
                        y = 0.0;

                        // Kontrola zásahu cílové zóny v minihře
                        if (maCil && x >= cilOd && x <= cilDo)
                        {
                            zasahCile = true;
                            letPokracuje = false;
                        }
                        else if (Math.Abs(vy) > 1.2 && odrazivost > 0.05)
                        {
                            // Odraz od země s útlumem a lehkým třením ve vodorovném směru
                            vy = -vy * odrazivost;
                            vx *= 0.85;
                            pocetOdrazu++;
                        }
                        else
                        {
                            // Míček už nemá dost energie na další odraz
                            letPokracuje = false;
                        }
                    }

                    // 4. Kontrola opuštění plátna vlevo nebo vpravo
                    if (x < 0.0 || x >= MAX_X)
                    {
                        letPokracuje = false;
                    }

                    // 5. Přepočet reálných metrů na indexy 2D pole
                    int sloupec = (int)Math.Round(x * MERITKO_X);
                    // Svislá osa je v poli obrácená (řádek 0 je nahoře, VYSKA - 1 je země)
                    int radek = (VYSKA - 2) - (int)Math.Round(y * MERITKO_Y);

                    // Zanesení předchozí polohy jako stopu '*'
                    if (JeUvnitrPlochy(posledniRadek, posledniSloupec))
                    {
                        if (JePrepisovatelnePole(platno[posledniRadek, posledniSloupec]))
                        {
                            platno[posledniRadek, posledniSloupec] = ZNAK_STOPA_NOVA;
                        }
                    }

                    // Zanesení aktuální polohy míčku 'O'
                    if (JeUvnitrPlochy(radek, sloupec))
                    {
                        if (JePrepisovatelnePole(platno[radek, sloupec]))
                        {
                            platno[radek, sloupec] = ZNAK_MICEK;
                        }
                        posledniRadek = radek;
                        posledniSloupec = sloupec;
                    }
                    else
                    {
                        posledniRadek = -1;
                        posledniSloupec = -1;
                    }

                    // Vykreslujeme každý 2. fyzikální krok pro svižnou a plynulou animaci
                    krokSnimku++;
                    if (krokSnimku % 2 == 0 || !letPokracuje)
                    {
                        VykresliPlatno(platno, nazevPlanety, gravitace, vitr, dobaLetu, y, x, pocetOdrazu, radek < 0);
                        Thread.Sleep(35);
                    }
                }
            }
            finally
            {
                try { Console.CursorVisible = true; } catch { }
            }

            finalniDolet = Math.Max(0.0, x);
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
            int odrazy,
            bool nadObrazovkou)
        {
            Console.SetCursorPosition(0, 0);

            // Horní lišta
            Console.ForegroundColor = ConsoleColor.Cyan;
            string horniText = $" Planeta: {planeta} ({gravitace:F2} m/s²) | Vítr: {vitr:+0.0;-0.0;0.0} m/s²";
            if (nadObrazovkou)
            {
                horniText += " | [▲ NAD OBRAZOVKOU]";
            }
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

            // Spodní stavová lišta s živými údaji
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
                case ZNAK_STOPA_NOVA: return ConsoleColor.Cyan;
                case ZNAK_STOPA_STARA: return ConsoleColor.DarkGray;
                case ZNAK_ZEM: return ConsoleColor.Green;
                case ZNAK_ZED: return ConsoleColor.Red;
                case ZNAK_CIL: return ConsoleColor.Magenta;
                default: return ConsoleColor.Gray;
            }
        }

        /// <summary>
        /// Vyčistí celé 2D pole a vykreslí do něj zem, případnou překážku a cíl.
        /// </summary>
        static void InicializujPlatno(
            char[,] platno,
            bool maZed, double zedX, double zedVyska,
            bool maCil, double cilOd, double cilDo)
        {
            for (int r = 0; r < VYSKA; r++)
            {
                for (int s = 0; s < SIRKA; s++)
                {
                    platno[r, s] = ZNAK_PRAZDNO;
                }
            }

            ObnovObjektyNaPlatne(platno, maZed, zedX, zedVyska, maCil, cilOd, cilDo);
        }

        /// <summary>
        /// Zapíše na plátno zem, zeď a cíl (využívá se i po převedení staré stopy).
        /// </summary>
        static void ObnovObjektyNaPlatne(
            char[,] platno,
            bool maZed, double zedX, double zedVyska,
            bool maCil, double cilOd, double cilDo)
        {
            // Nejprve vymažeme případnou starou zeď (když uživatel v sandboxu změnil její polohu)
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

            // Vykreslení země na spodní řádek
            for (int s = 0; s < SIRKA; s++)
            {
                platno[VYSKA - 1, s] = ZNAK_ZEM;
            }

            // Vykreslení cílové zóny na zemi
            if (maCil)
            {
                int startS = Math.Max(0, (int)Math.Round(cilOd * MERITKO_X));
                int konecS = Math.Min(SIRKA - 1, (int)Math.Round(cilDo * MERITKO_X));
                for (int s = startS; s <= konecS; s++)
                {
                    platno[VYSKA - 1, s] = ZNAK_CIL;
                }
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

        /// <summary>
        /// Změní aktuální trajektorii ('*' a 'O') na nevýrazné tečky '.' pro srovnání s novým hodem.
        /// </summary>
        static void PrevedStopyNaStare(char[,] platno)
        {
            for (int r = 0; r < VYSKA - 1; r++)
            {
                for (int s = 0; s < SIRKA; s++)
                {
                    if (platno[r, s] == ZNAK_STOPA_NOVA || platno[r, s] == ZNAK_MICEK)
                    {
                        platno[r, s] = ZNAK_STOPA_STARA;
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
            return znak != ZNAK_ZED && znak != ZNAK_ZEM && znak != ZNAK_CIL;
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
        /// Vypíše souhrnné fyzikální statistiky po skončení simulace.
        /// </summary>
        static void VypisStatistiky(double dolet, double maxVyska, double dobaLetu, int odrazy, bool minihra, bool zasah)
        {
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("=== SOUHRN SIMULACE ===");
            Console.ResetColor();
            Console.WriteLine($"  Celkový dolet:    {dolet:F2} m");
            Console.WriteLine($"  Maximální výška:  {maxVyska:F2} m");
            Console.WriteLine($"  Doba letu:        {dobaLetu:F2} s");
            Console.WriteLine($"  Počet odrazů:     {odrazy}");

            if (minihra)
            {
                Console.ForegroundColor = zasah ? ConsoleColor.Green : ConsoleColor.Red;
                Console.WriteLine($"  Výsledek mise:    {(zasah ? "ZÁSAH CÍLE!" : "Cíl nebyl zasažen")}");
                Console.ResetColor();
            }
        }

        /// <summary>
        /// Uloží výsledky posledního hodu do 1D polí historie (posouvá nejstarší záznam).
        /// </summary>
        static void UlozDoHistorie(string planeta, double dolet, double maxVyska, int odrazy)
        {
            if (pocetZaznamu < MAX_HISTORIE)
            {
                HistoriePlaneta[pocetZaznamu] = planeta;
                HistorieDolet[pocetZaznamu] = dolet;
                HistorieMaxVyska[pocetZaznamu] = maxVyska;
                HistorieOdrazy[pocetZaznamu] = odrazy;
                pocetZaznamu++;
            }
            else
            {
                // Posun pole o 1 prvek doleva (nejstarší hod vypadne)
                for (int i = 0; i < MAX_HISTORIE - 1; i++)
                {
                    HistoriePlaneta[i] = HistoriePlaneta[i + 1];
                    HistorieDolet[i] = HistorieDolet[i + 1];
                    HistorieMaxVyska[i] = HistorieMaxVyska[i + 1];
                    HistorieOdrazy[i] = HistorieOdrazy[i + 1];
                }

                HistoriePlaneta[MAX_HISTORIE - 1] = planeta;
                HistorieDolet[MAX_HISTORIE - 1] = dolet;
                HistorieMaxVyska[MAX_HISTORIE - 1] = maxVyska;
                HistorieOdrazy[MAX_HISTORIE - 1] = odrazy;
            }
        }

        /// <summary>
        /// Zobrazí přehlednou tabulku posledních hodů uložených v 1D polích.
        /// </summary>
        static void VypisHistoriiHodu()
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("=== HISTORIE POSLEDNÍCH HODŮ ===\n");
            Console.ResetColor();

            if (pocetZaznamu == 0)
            {
                Console.WriteLine("Zatím nebyl proveden žádný hod.");
            }
            else
            {
                Console.WriteLine($"{"#",-4} {"Planeta",-10} {"Dolet [m]",12} {"Max. výška [m]",16} {"Odrazy",8}");
                Console.WriteLine(new string('-', 54));

                for (int i = 0; i < pocetZaznamu; i++)
                {
                    Console.WriteLine($"{i + 1,-4} {HistoriePlaneta[i],-10} {HistorieDolet[i],12:F2} {HistorieMaxVyska[i],16:F2} {HistorieOdrazy[i],8}");
                }
            }

            Console.WriteLine("\nStiskni libovolnou klávesu pro návrat do menu...");
            Console.ReadKey(true);
        }

        /// <summary>
        /// Bezpečně načte celé číslo v zadaném rozsahu pomocí int.TryParse.
        /// </summary>
        static int NactiInt(string vyzva, int min, int max)
        {
            while (true)
            {
                Console.Write(vyzva);
                string vstup = (Console.ReadLine() ?? "").Trim();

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