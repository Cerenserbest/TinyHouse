using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using TinyHouseReservation.DataAccess;
using TinyHouseReservation.Models;

namespace TinyHouseKiraci.Data
{
    public class KiraciRepository
    {
        private readonly DatabaseHelper _db = new();
        private string? connectionString;

        public KiraciRepository(string? connectionString)
        {
            this.connectionString = connectionString;
        }

        // Hata buradaydı: 4. parametre olan 'sirala' eklendi
        public List<Ev> EvleriGetir(decimal? minFiyat, decimal? maxFiyat, string konum, string sirala)
        {
            var evler = new List<Ev>();

            using (var conn = _db.GetConnection())
            {
                conn.Open();

                string sql = "SELECT EvID, EvSahibiID, Baslik, Aciklama, Konum, Fiyat, Durum, GorselYolu FROM Ev WHERE Durum = 1";

                if (minFiyat.HasValue)
                    sql += " AND Fiyat >= @minFiyat";

                if (maxFiyat.HasValue)
                    sql += " AND Fiyat <= @maxFiyat";

                if (!string.IsNullOrEmpty(konum))
                    sql += " AND Konum LIKE '%' + @konum + '%'";

                // SIRALAMA MANTIĞI:
                if (sirala == "fiyat_artan")
                {
                    sql += " ORDER BY Fiyat ASC";
                }
                else if (sirala == "fiyat_azalan")
                {
                    sql += " ORDER BY Fiyat DESC";
                }
                else
                {
                    sql += " ORDER BY EvID DESC"; // Varsayılan sıralama
                }

                using (var cmd = new SqlCommand(sql, conn))
                {
                    if (minFiyat.HasValue)
                        cmd.Parameters.AddWithValue("@minFiyat", minFiyat.Value);

                    if (maxFiyat.HasValue)
                        cmd.Parameters.AddWithValue("@maxFiyat", maxFiyat.Value);

                    if (!string.IsNullOrEmpty(konum))
                        cmd.Parameters.AddWithValue("@konum", konum);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            evler.Add(new Ev
                            {
                                EvID = (int)reader["EvID"],
                                EvSahibiID = (int)reader["EvSahibiID"],
                                Baslik = reader["Baslik"].ToString(),
                                Aciklama = reader["Aciklama"].ToString(),
                                Konum = reader["Konum"].ToString(),
                                Fiyat = Convert.ToDecimal(reader["Fiyat"]),
                                Durum = Convert.ToBoolean(reader["Durum"]),
                                GorselYolu = reader["GorselYolu"].ToString()
                            });
                        }
                    }
                }
            }
            return evler;
        }

        public Ev GetById(int evID)
        {
            Ev ev = null;
            using (var conn = _db.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT * FROM Ev WHERE EvID = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", evID);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            ev = new Ev
                            {
                                EvID = (int)reader["EvID"],
                                EvSahibiID = (int)reader["EvSahibiID"],
                                Baslik = reader["Baslik"].ToString(),
                                Aciklama = reader["Aciklama"].ToString(),
                                Konum = reader["Konum"].ToString(),
                                Fiyat = Convert.ToDecimal(reader["Fiyat"]),
                                Durum = Convert.ToBoolean(reader["Durum"]),
                                GorselYolu = reader["GorselYolu"].ToString()
                            };
                        }
                    }
                }
            }
            return ev;
        }

        // Not: Bu metodlar Controller'da hata vermemesi için boş bırakıldı, ihtiyaca göre doldurulmalı
        internal object GetSonRezervasyonlar(string kullaniciAdi, int v) => new List<RezervasyonDetay>();

        internal object GetToplamRezervasyonSayisi(string kullaniciAdi) => 0;
    }
}