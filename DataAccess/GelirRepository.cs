using Microsoft.Data.SqlClient;
using TinyHouseReservation.Models;
using System.Collections.Generic;
using System;
using TinyHouseReservation.Models;

namespace TinyHouseReservation.DataAccess
{
    public class GelirRepository
    {
        private readonly DatabaseHelper _db = new DatabaseHelper();

        public List<GelirDetay> GetGelirlerByEvSahibiID(int evSahibiID)
        {
            List<GelirDetay> gelirler = new List<GelirDetay>();

            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(@"
            SELECT E.Baslik, SUM(O.Tutar) AS ToplamGelir
            FROM Odeme O
            INNER JOIN Rezervasyon R ON O.RezervasyonID = R.RezervasyonID
            INNER JOIN Ev E ON R.EvID = E.EvID
            WHERE E.EvSahibiID = @id
            GROUP BY E.Baslik
        ", conn);

                cmd.Parameters.AddWithValue("@id", evSahibiID);
                var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    gelirler.Add(new GelirDetay
                    {
                        EvBaslik = reader["Baslik"].ToString(),
                        ToplamGelir = Convert.ToDecimal(reader["ToplamGelir"])
                    });
                }
            }

            return gelirler;
        }
        public List<OdemeDetay> GetOdemeDetaylarByKullaniciID(int kullaniciID)
        {
            List<OdemeDetay> odemeDetaylar = new List<OdemeDetay>();

            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(@"
            SELECT E.Baslik, O.Tutar, R.ToplamFiyat, O.OdemeTarihi, O.OdemeTipi
            FROM Odeme O
            INNER JOIN Rezervasyon R ON O.RezervasyonID = R.RezervasyonID
            INNER JOIN Ev E ON R.EvID = E.EvID
            WHERE R.KiraciID = @kullaniciID", conn);

                cmd.Parameters.AddWithValue("@kullaniciID", kullaniciID);
                var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    odemeDetaylar.Add(new OdemeDetay
                    {
                        EvBaslik = reader["Baslik"].ToString(),
                        Tutar = Convert.ToDecimal(reader["Tutar"]),
                        ToplamFiyat = Convert.ToDecimal(reader["ToplamFiyat"]),
                        OdemeTarihi = Convert.ToDateTime(reader["OdemeTarihi"]),
                        OdemeTipi = reader["OdemeTipi"].ToString()
                    });
                }
            }

            return odemeDetaylar;
        }

        public void OdemeEkle(int rezervasyonId, decimal tutar, DateTime odemeTarihi)
        {
            using (var conn = _db.GetConnection())
            {
                conn.Open();

                string sql = @"
                INSERT INTO Odeme (RezervasyonID, Tutar, OdemeTarihi)
                VALUES (@rezervasyonId, @tutar, @odemeTarihi)";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@rezervasyonId", rezervasyonId);
                    cmd.Parameters.AddWithValue("@tutar", tutar);
                    cmd.Parameters.AddWithValue("@odemeTarihi", odemeTarihi);

                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
