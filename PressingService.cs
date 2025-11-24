using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace PressingAutomatique
{
    public class PressingService
    {
        public int AddCustomer(string name, string? phone, string? email)
        {
            using var con = new SqliteConnection(Program.ConnString);
            con.Open();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "INSERT INTO Customers (Name, Phone, Email) VALUES ($name, $phone, $email); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$name", name ?? "");
            cmd.Parameters.AddWithValue("$phone", (object?)phone ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$email", (object?)email ?? DBNull.Value);
            var res = cmd.ExecuteScalar();
            return (int)Convert.ToInt64(res ?? 0L);
        }

        public List<Customer> GetAllCustomers()
        {
            var list = new List<Customer>();
            using var con = new SqliteConnection(Program.ConnString);
            con.Open();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT Id, Name, Phone, Email FROM Customers ORDER BY Name;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
                list.Add(new Customer(r.GetInt32(0), r.GetString(1), r.IsDBNull(2) ? null : r.GetString(2), r.IsDBNull(3) ? null : r.GetString(3)));
            return list;
        }

        public int CreateOrder(int customerId, DateTime? pickupDate, string? notes)
        {
            using var con = new SqliteConnection(Program.ConnString);
            con.Open();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "INSERT INTO Orders (CustomerId, CreatedAt, PickupDate, Status, Notes) VALUES ($cid, $created, $pickup, $status, $notes); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$cid", customerId);
            cmd.Parameters.AddWithValue("$created", DateTime.UtcNow.ToString("o"));
            cmd.Parameters.AddWithValue("$pickup", pickupDate.HasValue ? (object)pickupDate.Value.ToString("o") : DBNull.Value);
            cmd.Parameters.AddWithValue("$status", "Pending");
            cmd.Parameters.AddWithValue("$notes", (object?)notes ?? DBNull.Value);
            var res = cmd.ExecuteScalar();
            return (int)Convert.ToInt64(res ?? 0L);
        }

        public int AddGarment(int orderId, string description, string? color, string? brand)
        {
            using var con = new SqliteConnection(Program.ConnString);
            con.Open();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "INSERT INTO Garments (OrderId, Description, Color, Brand) VALUES ($oid, $desc, $color, $brand); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$oid", orderId);
            cmd.Parameters.AddWithValue("$desc", description ?? "");
            cmd.Parameters.AddWithValue("$color", (object?)color ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$brand", (object?)brand ?? DBNull.Value);
            var res = cmd.ExecuteScalar();
            return (int)Convert.ToInt64(res ?? 0L);
        }

        public void AddOrderItem(int orderId, int garmentId, int serviceTypeId, double price)
        {
            using var con = new SqliteConnection(Program.ConnString);
            con.Open();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "INSERT INTO OrderItems (OrderId, GarmentId, ServiceTypeId, Price) VALUES ($oid, $gid, $sid, $price);";
            cmd.Parameters.AddWithValue("$oid", orderId);
            cmd.Parameters.AddWithValue("$gid", garmentId > 0 ? (object)garmentId : DBNull.Value);
            cmd.Parameters.AddWithValue("$sid", serviceTypeId);
            cmd.Parameters.AddWithValue("$price", price);
            cmd.ExecuteNonQuery();
        }

        public List<ServiceType> GetServiceTypes()
        {
            var list = new List<ServiceType>();
            using var con = new SqliteConnection(Program.ConnString);
            con.Open();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT Id, Name, Price FROM ServiceTypes ORDER BY Name;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
                list.Add(new ServiceType(r.GetInt32(0), r.GetString(1), r.GetDouble(2)));
            return list;
        }

        public double? GetServicePrice(int serviceTypeId)
        {
            using var con = new SqliteConnection(Program.ConnString);
            con.Open();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT Price FROM ServiceTypes WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", serviceTypeId);
            var v = cmd.ExecuteScalar();
            return (v == null || v == DBNull.Value) ? null : Convert.ToDouble(v);
        }

        public void UpdateOrderStatus(int orderId, string newStatus)
        {
            using var con = new SqliteConnection(Program.ConnString);
            con.Open();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "UPDATE Orders SET Status = $st WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$st", (object?)newStatus ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$id", orderId);
            cmd.ExecuteNonQuery();
        }

        public List<OrderView> GetAllOrders()
        {
            var result = new List<OrderView>();
            using var con = new SqliteConnection(Program.ConnString);
            con.Open();

            using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                SELECT o.Id, o.CustomerId, c.Name, o.CreatedAt, o.PickupDate, o.Status, o.Notes
                FROM Orders o
                JOIN Customers c ON c.Id = o.CustomerId
                ORDER BY o.CreatedAt DESC;
            ";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var createdAtStr = r.IsDBNull(3) ? DateTime.UtcNow.ToString("o") : r.GetString(3);
                var pickupStr = r.IsDBNull(4) ? null : r.GetString(4);
                result.Add(new OrderView
                {
                    Id = r.GetInt32(0),
                    CustomerId = r.GetInt32(1),
                    CustomerName = r.GetString(2),
                    CreatedAt = DateTime.Parse(createdAtStr, null, System.Globalization.DateTimeStyles.RoundtripKind),
                    PickupDate = pickupStr == null ? null : DateTime.Parse(pickupStr, null, System.Globalization.DateTimeStyles.RoundtripKind),
                    Status = r.IsDBNull(5) ? "" : r.GetString(5),
                    Notes = r.IsDBNull(6) ? null : r.GetString(6),
                    Garments = new List<GarmentView>()
                });
            }

            return result;
        }

        public List<OrderView> FindOrdersByCustomerName(string namePart)
        {
            var res = new List<OrderView>();
            using var con = new SqliteConnection(Program.ConnString);
            con.Open();
            using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                SELECT o.Id, o.CustomerId, c.Name, o.CreatedAt, o.PickupDate, o.Status, o.Notes
                FROM Orders o
                JOIN Customers c ON c.Id = o.CustomerId
                WHERE c.Name LIKE $p
                ORDER BY o.CreatedAt DESC;
            ";
            cmd.Parameters.AddWithValue("$p", "%" + (namePart ?? "") + "%");
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var createdAtStr = r.IsDBNull(3) ? DateTime.UtcNow.ToString("o") : r.GetString(3);
                var pickupStr = r.IsDBNull(4) ? null : r.GetString(4);
                res.Add(new OrderView
                {
                    Id = r.GetInt32(0),
                    CustomerId = r.GetInt32(1),
                    CustomerName = r.GetString(2),
                    CreatedAt = DateTime.Parse(createdAtStr, null, System.Globalization.DateTimeStyles.RoundtripKind),
                    PickupDate = pickupStr == null ? null : DateTime.Parse(pickupStr, null, System.Globalization.DateTimeStyles.RoundtripKind),
                    Status = r.IsDBNull(5) ? "" : r.GetString(5),
                    Notes = r.IsDBNull(6) ? null : r.GetString(6),
                    Garments = new List<GarmentView>()
                });
            }
            return res;
        }

        public void SeedDefaultServices()
        {
            var defaults = new List<(string, double)>
            {
                ("Nettoyage à sec", 8.0),
                ("Lavage simple", 5.0),
                ("Repassage", 3.0),
                ("Retouche (bouton)", 2.5),
                ("Imperméabilisation", 10.0)
            };
            using var con = new SqliteConnection(Program.ConnString);
            con.Open();
            foreach (var d in defaults)
            {
                using var cmd = con.CreateCommand();
                cmd.CommandText = "INSERT OR IGNORE INTO ServiceTypes (Name, Price) VALUES ($n, $p);";
                cmd.Parameters.AddWithValue("$n", d.Item1);
                cmd.Parameters.AddWithValue("$p", d.Item2);
                cmd.ExecuteNonQuery();
            }
        }
    }
}
