using System;
using System.Collections.Generic;
using System.Diagnostics.SymbolStore;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Biograf_booking_system
{
    internal class Program
    {
        //--------------------------------------
        // Konfiguration
        //--------------------------------------


        // Konstanter for biografens opbygning

        const int AntalRækker = 5;   // Antal rækker pr.sal 
        const int AntalSæder = 8;   // Antal sæder pr.række


        // Liste over film (en pr.sal)
        static readonly List<string> filmListe = new List<string>
        {
            "Inception","Interstellar","The matrix"
        };

        // Sæde-data oprettes i Init(9,så vi kan bruge filmListe.count som dimension
        // 3D-array til pladser: [salIndex,række,sæde]
        // true = optaget,false = ledig
        static bool[,,] biografPladser;

        // Simpel brugerdatabase (brugernavn -> adgangskode)
        // Login (simpelt, hardcoded)
        static readonly Dictionary<string, string> brugere = new Dictionary<string, string>
        {
            { "admin", "admin123" },
            { "elev", "kode123" }
        };

        // Filnavn til gem og indlæs data
        const string DataFil = "biograf_data.txt";
        static void Main()
        {
            // opret pladser og indlæs data,hvis fil findes
            Init();

            // Login inden adgang til programmet
            if (!Login())
            {
                Console.WriteLine("For mange forsøg. Programmet afsluttes...");
                return; // stop programmet
            }

            // Hovedmenu loop

            bool kørProgram = true; // Flag til at styre hovedmenuen

            // Program-loop - kører indtil brugeren afslutter
            while (kørProgram)
            {
                Console.Clear();
                Console.WriteLine("+--------------------------------------------+");
                Console.WriteLine("|            Biograf Booking Sytsem          |");
                Console.WriteLine("+--------------------------------------------+");
                Console.WriteLine("|   1. Se filmliste  (vælg og vis sal)       |");
                Console.WriteLine("|   2. Se filmbookinger                      |");
                Console.WriteLine("|   3. Book EN plads                         |");
                Console.WriteLine("|   4. Book FLERE pladser                    |");
                Console.WriteLine("|   5. Statistisk                            |");
                Console.WriteLine("|   6. Nulstil bookinger                     |");
                Console.WriteLine("|   7. Gem data                              |");
                Console.WriteLine("|   8. Indlæs data                           |");
                Console.WriteLine("|   9. Afslut                                |");
                Console.WriteLine("+--------------------------------------------+");
                Console.Write("Vælg et menu punkt: ");

                string valg = Console.ReadLine(); // Læser brugerens menuvalg og udfør den tilsvarende funktion

                switch (valg)
                {

                    case "1":
                        SeFilmListeOgVis();
                        break;
                    case "2":
                        SeFilmBookinger();
                        break;
                    case "3":
                        BookPlads();
                        break;
                    case "4":
                        BookFlerePladser();
                        break;
                    case "5":
                        VisStatistisk();
                        break;
                    case "6":
                        NulstilBookinger();
                        break;
                    case "7":
                        GemData();
                        Pause("Data gemt. Tryk på en tast for at fortsætte...");
                        break;
                    case "8":
                        IndlæsData();
                        Pause("Data indlæst. Tryk på en tast for at fortsætte...");
                        break;
                    case "9":
                        kørProgram = false; // Afslut program 
                        break;
                    default:
                        Pause("Ugyldigt valg.Tryk på en tast for at fortsætte...");
                        Console.ReadKey();
                        break;
                }
            }
        }

        //----------------------------------
        // Init og Login
        //----------------------------------

        static void Init()
        {
            // Opret sæde-array: [sal, række, sæde]
            biografPladser = new bool[filmListe.Count, AntalRækker, AntalSæder];

            // Hvis datafil findes, så indlæs automatisk
            if (File.Exists(DataFil))
            {
                IndlæsData();
            }

        }

        static bool Login()
        {
            int forsøg = 0;  // Antal Loginforsøg
            while (forsøg < 3) // Tillad maks 3 forsøg
            {
                Console.Clear();
                Console.WriteLine("=== Login ===");
                Console.Write("Brugernavn: ");
                string brugernavn = Console.ReadLine();

                Console.Write("Adgangskode: ");
                string adgangskode = LæsSkjult(); // Læs password uden at vise det

                // Tjek om brugernavn findes og password matcher
                if (brugere.ContainsKey(brugernavn) && brugere[brugernavn] == adgangskode)
                {
                    Console.WriteLine("\nLogin OK.");
                    Console.ReadKey();
                    return true;
                }

                // Hvis forkert login
                Console.WriteLine("\nForkert brugernavn eller adgangskode.");
                Console.ReadKey();
                forsøg++;
            }
            return false; // Login mislykkedes
        }

        // Skjult password-indtastning (viser stjerner i stedet for bogstaver)
        static string LæsSkjult()
        {
            string pwd = "";
            ConsoleKeyInfo key;
            do
            {
                key = Console.ReadKey(true); // true = vis ikke tast
                if (key.Key == ConsoleKey.Backspace && pwd.Length > 0)
                {
                    // Fjern sidste tegn
                    pwd = pwd.Substring(0, pwd.Length - 1);
                    Console.Write("\b \b"); // slet en stjerne på skærmen
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    // Tilføj tegn og vis en stjerne
                    pwd += key.KeyChar;
                    Console.Write("*");
                }
            } while (key.Key != ConsoleKey.Enter);
            return pwd;
        }

        //--------------------------
        // Menu funktioner
        //--------------------------

        // Viser alle film/sale
        static void SeFilmListeOgVis()
        {
            Console.Clear();
            Console.WriteLine("Tilgængelige film:");
            for (int i = 0; i < filmListe.Count; i++)
            {
                Console.WriteLine("{0}. {1}", i + 1, filmListe[i]);
            }
            Console.WriteLine("0. Tilbage");

            int valg = ValiderValg(0, filmListe.Count);
            if (valg != 0)
            {
                VisSal(valg - 1); // Vis sal for valgt film
                Pause("Tryk på en tast for at gå tilbage...");

            }
        }

        // Viser pladser for valgt film
        static void SeFilmBookinger()
        {
            int salIndex = VælgFilm();
            if (salIndex == -1) return;

            VisSal(salIndex);
            Pause("Tryk på en tast for at gå tilbage...");

        }

        // Booking af en plads
        static void BookPlads()
        {
            int salIndex = VælgFilm();
            if (salIndex == -1) return;

            // Rækkevalg
            Console.Write($"Indtast række (1-{AntalRækker}): ");
            int række = ValiderValg(1, AntalRækker) - 1;

            // Sædevalg
            Console.Write($"Indtast sæde (1-{AntalSæder}): ");
            int sæde = ValiderValg(1, AntalSæder) - 1;

            // Tjek og book plads
            if (!biografPladser[salIndex, række, sæde])
            {
                biografPladser[salIndex, række, sæde] = true;
                Console.WriteLine("Pladsen er nu booket!");
            }
            else
            {
                Console.WriteLine("Pladsen er allerede optaget!");
            }
            Pause("Tryk på en tast for at fortsætte...");

        }

        // Udvidet booking: flere pladser i en omgang
        static void BookFlerePladser()
        {
            int salIndex = VælgFilm();
            if (salIndex == -1) return;

            Console.Write("Hvor mange pladser vil du booke? (1-10): ");
            int antal = ValiderValg(1, 10);

            for (int i = 1; i <= antal; i++)
            {
                Console.Clear();
                Console.WriteLine("Booking {0} af {1}", i, antal);
                VisSalKort(salIndex);

                Console.Write($"Række (1-{AntalRækker}): ");
                int række = ValiderValg(1, AntalRækker) - 1;

                Console.Write($"Sæde (1-{AntalSæder}): ");
                int sæde = ValiderValg(1, AntalSæder) - 1;

                if (!biografPladser[salIndex, række, sæde])
                {
                    biografPladser[salIndex, række, sæde] = true;
                    Console.WriteLine("✔ Booket ({0},{1})", række + 1, sæde + 1);
                }
                else
                {
                    Console.WriteLine("✖ Pladsen ({0},{1}) er optaget.Springer over.", række + 1, sæde + 1);
                    i--; // prøv igen for samme tælling, så man faktisk får 'antal' booket hvis muligt
                }
                Pause("Fortsæt...");
            }
        }

        // Statistisk: pr.film og samlet
        static void VisStatistisk()
        {
            Console.Clear();
            Console.WriteLine("===Statistisk pr. film===");
            int totalBooket = 0;
            int totalLedig = 0;

            for (int f = 0; f < filmListe.Count; f++)
            {
                int booket, ledig;
                TælPladser(f, out booket, out ledig);
                totalBooket += booket;
                totalLedig += ledig;

                Console.WriteLine("- {0}: Booket={1},Ledig={2}", filmListe[f], booket, ledig);
            }

            Console.WriteLine("\n=== Samlet statistisk ===");
            Console.WriteLine("Samlet booket: {0}", totalBooket);
            Console.WriteLine("Samlet ledig : {0}", totalLedig);
            Pause("\nTryk en tast for at gå tilbage...");
        }
        static void NulstilBookinger()
        {
            Console.WriteLine("Er du sikker på at du vil slette alle bookinger? (J/N): ");
            string svar = Console.ReadLine() ?? string.Empty.Trim().ToUpperInvariant();
            if (svar == "J" || svar == "JA")
            {
                for (int f = 0; f < filmListe.Count; f++)

                    for (int r = 0; r < AntalRækker; r++)

                        for (int s = 0; s < AntalSæder; s++)

                            biografPladser[f, r, s] = false;

                GemData(); // save immediately after reset
                Console.WriteLine("Alle bookinger er nulstillet.");
            }
            else
            {
                Console.WriteLine("Annullert.");
            }
            Pause("Tryk på en tast for at fortsætte...");
        }

        // Lader brugeren vælge en film/sal
        static int VælgFilm()
        {
            Console.Clear();
            Console.WriteLine("Vælg en film:");
            for (int i = 0; i < filmListe.Count; i++)
            {
                Console.WriteLine("{0}.{1}", i + 1, filmListe[i]);
            }
            Console.WriteLine("0. Tilbage");

            int valg = ValiderValg(0, filmListe.Count);
            return valg == 0 ? -1 : valg - 1;
        }

        // Sikrer at input er et tal mellem min og max
        static int ValiderValg(int min, int max)
        {
            int input;
            // Bliv ved indtil brugeren indtaster et gyldigt tal
            while (!int.TryParse(Console.ReadLine(), out input) || input < min || input > max)
            {
                Console.WriteLine($"Indtast et tal mellem {min} og {max}: ");
            }
            return input;
        }

        // Tegner salen i konsollen
        static void VisSal(int salIndex)
        {
            Console.Clear();
            Console.WriteLine("Salsoversigt for {0}:", filmListe[salIndex]);
            // Console.WriteLine("[ ] = Ledig, [X] = Optaget\n");

            for (int r = 0; r < AntalRækker; r++)
            {
                for (int s = 0; s < AntalSæder; s++)
                {

                    if (biografPladser[salIndex, r, s])
                    {
                        Console.ForegroundColor = ConsoleColor.Red;

                    }
                    else

                        Console.ForegroundColor = ConsoleColor.Green;
                    Console.Write(" ■ ");

                    Console.ResetColor();
                }
                Console.WriteLine();
            }
        }

        //lidt mindre visning til multi-booking
        static void VisSalKort(int salIndex)
        {
            // kort version af saloversigt
            for (int r = 0; r < AntalRækker; r++)
            {
                Console.Write("", r + 1);
                for (int s = 0; s < AntalSæder; s++)
                {
                    Console.ForegroundColor = biografPladser[salIndex, r, s] ? ConsoleColor.Red : ConsoleColor.Green;
                    Console.Write("■");
                    Console.ResetColor();
                    Console.Write(" ");
                }
                Console.WriteLine();
            }
        }
        static void TælPladser(int salIndex, out int booket, out int ledig)
        {
            booket = 0;
            ledig = 0;
            for (int r = 0; r < AntalRækker; r++)
                for (int s = 0; s < AntalSæder; s++)
                    if (biografPladser[salIndex, r, s]) booket++; else ledig++;
        }
        static void Pause(string besked)
        {
            Console.WriteLine(besked);
            Console.ReadKey();
        }

        static void GemData()
        {
            using (StreamWriter sw = new StreamWriter(DataFil))
            {
                //sw.WriteLine("FILMS={0};ROWS={1};SEATS={2}", filmListe.Count, AntalRækker, AntalSæder);
                for (int f = 0; f < filmListe.Count; f++)
                {
                    for (int r = 0; r < AntalRækker; r++)
                    {
                        for (int s = 0; s < AntalSæder; s++)
                        {
                            sw.WriteLine(biografPladser[f, r, s] ? "1" : "0");
                        }
                        sw.WriteLine(); // Ny linje for næste række
                    }
                    sw.WriteLine("---"); // Adskil sale
                }
            }
        }
        // Indlæser data fra tekstfil
        static void IndlæsData()
        {
            if (!File.Exists(DataFil))

                return; // Ingen fil at indlæse

            try
            {

                string[] lines = File.ReadAllLines(DataFil);

                int index = 0;
                // Nulstil alt
                for (int f = 0; f < filmListe.Count; f++)
                {
                    for (int r = 0; r < AntalRækker; r++)
                    {


                        if (index >= lines.Length)
                            return; // File ended early

                        string line = lines[index++];
                        for (int s = 0; s < AntalSæder; s++)
                        {
                            if (s < line.Length)
                            {

                                biografPladser[f, r, s] = line[s] == '1';
                            }
                            else
                                biografPladser[f, r, s] = false;
                        }
                    }
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Fejl under indlæsning: {ex.Message}");
                Console.WriteLine("Nulstiller alle bookinger...");

                // Reset all bookings on error
                for (int f = 0;f < filmListe.Count;f++)
                    for (int r = 0;r < AntalRækker;r++)
                        for (int s = 0;s < AntalSæder ;s++)
                            biografPladser[f,r,s] = false;  

            }
        }
    }
}

    



                    
        

    
    

    


    


    

        



















        




    




