using System;
using System.Collections.Generic;
using Npgsql;

namespace ShoeStoreWPF.Database
{
    public static class DB
    {
        private const string Conn =
            "Server=localhost;Port=5432;Database=shoe_store;" +
            "Username=app;Password=123456789;";

        public static List<T> Query<T>(string sql,
            Func<NpgsqlDataReader, T> map,
            Action<NpgsqlCommand> addParams = null)
        {
            var result = new List<T>();
            using (var conn = new NpgsqlConnection(Conn))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    addParams?.Invoke(cmd);
                    using (var rd = cmd.ExecuteReader())
                        while (rd.Read())
                            result.Add(map(rd));
                }
            }
            return result;
        }

        public static int Execute(string sql,
            Action<NpgsqlCommand> addParams = null)
        {
            using (var conn = new NpgsqlConnection(Conn))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    addParams?.Invoke(cmd);
                    return cmd.ExecuteNonQuery();
                }
            }
        }

        public static object Scalar(string sql,
            Action<NpgsqlCommand> addParams = null)
        {
            using (var conn = new NpgsqlConnection(Conn))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    addParams?.Invoke(cmd);
                    return cmd.ExecuteScalar();
                }
            }
        }
    }
}


// ════════════════════════════════════════════════════════════════════════════
// Models/User.cs
// ════════════════════════════════════════════════════════════════════════════

namespace ShoeStoreWPF.Models
{
    public class User
    {
        public int    Id         { get; set; }
        public string LastName   { get; set; }
        public string FirstName  { get; set; }
        public string MiddleName { get; set; }
        public string Login      { get; set; }
        public string RoleName   { get; set; }

        // expression-body свойство
        public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
    }
}


// ════════════════════════════════════════════════════════════════════════════
// Models/Product.cs
// ════════════════════════════════════════════════════════════════════════════

namespace ShoeStoreWPF.Models
{
    public class Product
    {
        public int     Id               { get; set; }
        public string  Name             { get; set; }
        public string  CategoryName     { get; set; }
        public string  Description      { get; set; }
        public string  ManufacturerName { get; set; }
        public string  SupplierName     { get; set; }
        public decimal Price            { get; set; }
        public string  UnitName         { get; set; }
        public int     Quantity         { get; set; }
        public decimal Discount         { get; set; }
        public string  ImagePath        { get; set; }

        // expression-body свойства
        public decimal FinalPrice    => Discount > 0 ? Price * (1 - Discount / 100m) : Price;
        public string  DiscountDisplay => Discount > 0 ? $"{Discount}%" : "—";
        public string  QuantityDisplay => Quantity == 0 ? "0 (нет)" : Quantity.ToString();
    }
}
