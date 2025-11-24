#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace PressingAutomatique
{
    internal class Program
    {
        public const string DbFile = "pressing.db";
        public static readonly string ConnString = $"Data Source={DbFile};Pooling=True;Mode=ReadWriteCreate";

        private static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Batteries_V2.Init();
            Database.Initialize();
            var service = new PressingService();

            bool exit = false;

            while (!exit)
            {
                UI.ClearScreen();
                UI.ShowHeader("Gestion Automatique du Pressing");

                // Menu interactif avec flèches
                var menuItems = new Dictionary<string, Action>
                {
                    {"Ajouter un client", () => AddCustomer(service)},
                    {"Lister tous les clients", () => ListCustomers(service)},
                    {"Créer une commande", () => CreateOrder(service)},
                    {"Ajouter un vêtement à une commande", () => AddGarmentToOrder(service)},
                    {"Lister toutes les commandes", () => ListOrders(service)},
                    {"Changer le statut d'une commande", () => ChangeOrderStatus(service)},
                    {"Lister les services disponibles", () => ListServices(service)},
                    {"Seed services par défaut", () => { service.SeedDefaultServices(); UI.ShowMessageWithLoading("Services ajoutés...", ConsoleColor.Green); }},
                    {"Rechercher commandes par client", () => SearchOrdersByCustomer(service)},
                    {"Quitter", () => exit = true}
                };

                UI.AnimatedMenu(menuItems);

                if (!exit)
                    UI.WaitForKey("\nAppuyez sur une touche pour revenir au menu...");
            }

            UI.ShowHeader("Merci d'avoir utilisé le système automatisé du pressing !");
        }

        #region Menu Actions (inchangées, prix FCFA inclus)

        private static void AddCustomer(PressingService service)
        {
            UI.ShowHeader("Ajouter un Client");
            string name = UI.AskInput("Nom du client : ");
            string? phone = UI.AskInput("Téléphone : ", true);
            string? email = UI.AskInput("Email : ", true);
            var id = service.AddCustomer(name, phone, email);
            UI.ShowMessageWithLoading($"Client ajouté avec Id = {id}", ConsoleColor.Green);
        }

        private static void ListCustomers(PressingService service)
        {
            UI.ShowHeader("Liste des Clients");
            var list = service.GetAllCustomers();
            if (list.Count == 0)
                UI.ShowMessage("Aucun client trouvé.", ConsoleColor.Yellow);
            else
                UI.AnimateList(list, c => $"{c.Id}\t{c.Name}\t{c.Phone}\t{c.Email}");
        }

        private static void CreateOrder(PressingService service)
        {
            UI.ShowHeader("Créer une Commande");
            if (!int.TryParse(UI.AskInput("Id client : "), out int custId))
            {
                UI.ShowMessage("Id client invalide.", ConsoleColor.Red);
                return;
            }

            var pickupDate = UI.AskDate("Date de retrait (yyyy-MM-dd) ou vide : ");
            var notes = UI.AskInput("Notes : ", true);
            var orderId = service.CreateOrder(custId, pickupDate, notes);
            UI.ShowMessageWithLoading($"Commande créée avec Id = {orderId}", ConsoleColor.Green);
        }

        private static void AddGarmentToOrder(PressingService service)
        {
            UI.ShowHeader("Ajouter un Vêtement à une Commande");

            if (!int.TryParse(UI.AskInput("Id commande : "), out int orderId))
            {
                UI.ShowMessage("Id invalide.", ConsoleColor.Red);
                return;
            }

            string desc = UI.AskInput("Description : ");
            string? color = UI.AskInput("Couleur : ", true);
            string? brand = UI.AskInput("Marque (optionnelle) : ", true);

            var garmentId = service.AddGarment(orderId, desc, color, brand);
            UI.ShowMessageWithLoading($"Vêtement ajouté Id = {garmentId}", ConsoleColor.Green);

            UI.ShowHeader("Sélectionner un service pour ce vêtement");
            var services = service.GetServiceTypes();
            foreach (var s in services)
            {
                decimal priceFCFA = Convert.ToDecimal(s.Price);
                Console.WriteLine($"{s.Id}) {s.Name} - {priceFCFA:0.00} FCFA");
            }

            if (!int.TryParse(UI.AskInput("ServiceId : "), out int serviceId))
            {
                UI.ShowMessage("Service invalide.", ConsoleColor.Red);
                return;
            }

            double? priceDouble = service.GetServicePrice(serviceId);
            if (priceDouble == null)
            {
                UI.ShowMessage("Service introuvable.", ConsoleColor.Red);
                return;
            }

            decimal priceDecimal = Convert.ToDecimal(priceDouble.Value);
            service.AddOrderItem(orderId, garmentId, serviceId, priceDouble.Value);

            UI.ShowMessageWithLoading($"Service ajouté à la commande. Prix : {priceDecimal:0.00} FCFA", ConsoleColor.Green);
        }

        private static void ListOrders(PressingService service)
        {
            UI.ShowHeader("Liste des Commandes");
            var orders = service.GetAllOrders();
            if (orders.Count == 0)
            {
                UI.ShowMessage("Aucune commande trouvée.", ConsoleColor.Yellow);
                return;
            }

            foreach (var o in orders)
            {
                decimal totalFCFA = Convert.ToDecimal(o.Total());
                Console.WriteLine($"Id:{o.Id}\tClient:{o.CustomerName}\tCréée:{o.CreatedAt:yyyy-MM-dd}\tStatut:{o.Status}\tTotal:{totalFCFA:0.00} FCFA");
                if (!string.IsNullOrEmpty(o.Notes)) Console.WriteLine($"\tNotes: {o.Notes}");
                foreach (var g in o.Garments)
                {
                    Console.WriteLine($"\tVêtement {g.Id}: {g.Description} ({g.Color})");
                    foreach (var it in g.Items)
                    {
                        decimal priceItemFCFA = Convert.ToDecimal(it.Price);
                        Console.WriteLine($"\t\t- {it.ServiceName} : {priceItemFCFA:0.00} FCFA");
                    }
                }
                UI.AnimateDivider();
            }
        }

        private static void ChangeOrderStatus(PressingService service)
        {
            UI.ShowHeader("Changer Statut Commande");
            if (!int.TryParse(UI.AskInput("Id commande : "), out int orderId))
            {
                UI.ShowMessage("Id invalide.", ConsoleColor.Red);
                return;
            }

            UI.ShowMessage("Statuts possibles : Pending, InProgress, Ready, Delivered, Cancelled", ConsoleColor.Cyan);
            string status = UI.AskInput("Nouveau statut : ");
            service.UpdateOrderStatus(orderId, status);
            UI.ShowMessageWithLoading("Statut mis à jour.", ConsoleColor.Green);
        }

        private static void ListServices(PressingService service)
        {
            UI.ShowHeader("Services Disponibles");
            var list = service.GetServiceTypes();
            foreach (var s in list)
            {
                decimal priceFCFA = Convert.ToDecimal(s.Price);
                Console.WriteLine($"{s.Id}\t{s.Name}\t{priceFCFA:0.00} FCFA");
            }
        }

        private static void SearchOrdersByCustomer(PressingService service)
        {
            UI.ShowHeader("Rechercher Commandes par Client");
            string name = UI.AskInput("Nom (ou partie du nom) : ");
            var orders = service.FindOrdersByCustomerName(name);
            if (orders.Count == 0)
            {
                UI.ShowMessage("Aucune commande trouvée.", ConsoleColor.Yellow);
                return;
            }

            foreach (var o in orders)
            {
                decimal totalFCFA = Convert.ToDecimal(o.Total());
                Console.WriteLine($"Id:{o.Id}\tClient:{o.CustomerName}\tStatut:{o.Status}\tTotal:{totalFCFA:0.00} FCFA");
                UI.AnimateDivider();
            }
        }

        #endregion

        #region Database Helper

        private static class Database
        {
            public static void Initialize()
            {
                using var con = new SqliteConnection(ConnString);
                con.Open();
                using var cmd = con.CreateCommand();
                cmd.CommandText = @"
PRAGMA foreign_keys = ON;
CREATE TABLE IF NOT EXISTS Customers (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, Phone TEXT, Email TEXT);
CREATE TABLE IF NOT EXISTS ServiceTypes (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL UNIQUE, Price REAL NOT NULL);
CREATE TABLE IF NOT EXISTS Orders (Id INTEGER PRIMARY KEY AUTOINCREMENT, CustomerId INTEGER NOT NULL, CreatedAt TEXT NOT NULL, PickupDate TEXT, DeliveryDate TEXT, Status TEXT NOT NULL, Notes TEXT, FOREIGN KEY (CustomerId) REFERENCES Customers(Id) ON DELETE CASCADE);
CREATE TABLE IF NOT EXISTS Garments (Id INTEGER PRIMARY KEY AUTOINCREMENT, OrderId INTEGER NOT NULL, Description TEXT, Color TEXT, Brand TEXT, FOREIGN KEY (OrderId) REFERENCES Orders(Id) ON DELETE CASCADE);
CREATE TABLE IF NOT EXISTS OrderItems (Id INTEGER PRIMARY KEY AUTOINCREMENT, OrderId INTEGER NOT NULL, GarmentId INTEGER, ServiceTypeId INTEGER NOT NULL, Price REAL NOT NULL, FOREIGN KEY (OrderId) REFERENCES Orders(Id) ON DELETE CASCADE, FOREIGN KEY (GarmentId) REFERENCES Garments(Id) ON DELETE SET NULL, FOREIGN KEY (ServiceTypeId) REFERENCES ServiceTypes(Id) ON DELETE RESTRICT);
";
                cmd.ExecuteNonQuery();
            }
        }

        #endregion
    }

    #region UI Helper Class

    internal static class UI
    {
        public static void ClearScreen() => Console.Clear();

        public static void ShowHeader(string text)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine(text);
            Console.WriteLine(new string('-', text.Length));
            Console.ResetColor();
        }

        public static void ShowMessage(string message, ConsoleColor color = ConsoleColor.White)
        {
            Console.ForegroundColor = color;
            Console.WriteLine($"\n{message}");
            Console.ResetColor();
        }

        public static void ShowMessageWithLoading(string message, ConsoleColor color = ConsoleColor.White)
        {
            Console.ForegroundColor = color;
            Console.Write(message);
            for (int i = 0; i < 3; i++)
            {
                Thread.Sleep(250);
                Console.Write(".");
            }
            Console.WriteLine();
            Console.ResetColor();
        }

        public static string AskInput(string prompt, bool optional = false)
        {
            Console.Write(prompt);
            var input = Console.ReadLine();
            if (!optional && string.IsNullOrWhiteSpace(input))
            {
                ShowMessage("Champ obligatoire.", ConsoleColor.Red);
                return AskInput(prompt, optional);
            }
            return input?.Trim() ?? "";
        }

        public static DateTime? AskDate(string prompt)
        {
            Console.Write(prompt);
            var input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input)) return null;

            if (DateTime.TryParseExact(input.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                return date;

            ShowMessage("Format de date invalide.", ConsoleColor.Yellow);
            return AskDate(prompt);
        }

        public static void WaitForKey(string message)
        {
            Console.WriteLine(message);
            Console.ReadKey(true);
        }

        public static void AnimateList<T>(List<T> list, Func<T, string> selector)
        {
            foreach (var item in list)
            {
                Console.WriteLine(selector(item));
                Thread.Sleep(100);
            }
        }

        public static void AnimateDivider()
        {
            for (int i = 0; i < 30; i++)
            {
                Console.Write("-");
                Thread.Sleep(10);
            }
            Console.WriteLine();
        }

        // ---------------- Menu Interactif ----------------
        public static void AnimatedMenu(Dictionary<string, Action> items)
        {
            int selected = 0;
            ConsoleKey key;
            var itemList = new List<string>(items.Keys);

            do
            {
                Console.SetCursorPosition(0, 3);
                for (int i = 0; i < itemList.Count; i++)
                {
                    if (i == selected)
                    {
                        Console.BackgroundColor = ConsoleColor.DarkCyan;
                        Console.ForegroundColor = ConsoleColor.White;
                    }
                    else
                    {
                        Console.ResetColor();
                    }
                    Console.WriteLine(itemList[i].PadRight(Console.WindowWidth - 1));
                }
                Console.ResetColor();

                key = Console.ReadKey(true).Key;
                if (key == ConsoleKey.UpArrow)
                    selected = (selected == 0) ? itemList.Count - 1 : selected - 1;
                else if (key == ConsoleKey.DownArrow)
                    selected = (selected == itemList.Count - 1) ? 0 : selected + 1;

            } while (key != ConsoleKey.Enter);

            Console.Clear();
            items[itemList[selected]]();
        }
    }

    #endregion
}
