using Microsoft.Data.SqlClient;
using TinyHouseReservation.Models;

namespace TinyHouseReservation.DataAccess
{
    public class BildirimRepository
    {
        private readonly DatabaseHelper _db = new();

        public List<Bildirim> GetBildirimlerByKullanici(int kullaniciId)
        {
            var bildirimler = new List<Bildirim>();

            using (var conn = _db.GetConnection())
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT * FROM Bildirim WHERE AliciID = @id ORDER BY Tarih DESC", conn);
                cmd.Parameters.AddWithValue("@id", kullaniciId);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        bildirimler.Add(new Bildirim
                        {
                            BildirimID = (int)reader["BildirimID"],
                            AliciID = (int)reader["AliciID"],
                            Mesaj = reader["Mesaj"].ToString() ?? "",
                            Tarih = (DateTime)reader["Tarih"],
                            Okundu = (bool)reader["Okundu"]
                        });
                    }
                }
            }

            return bildirimler;
        }
    }
}
