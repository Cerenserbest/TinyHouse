using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using System.Data;
using TinyHouseReservation.Models;
using TinyHouseReservation.DataAccess;

namespace TinyHouseReservation.DataAccess
{
    public class YorumRepository
    {

        private readonly DatabaseHelper _db = new DatabaseHelper();

        public bool Ekle(Yorum yorum, out string hataMesaji)
        {
            hataMesaji = null;
            try
            {
                using (var conn = _db.GetConnection())
                {
                    conn.Open();

                    string sql = @"
                        INSERT INTO Yorum (EvID, KiraciID, Puan, YorumMetni, YorumTarihi, RezervasyonID)
                        VALUES (@EvID, @KiraciID, @Puan, @YorumMetni, @YorumTarihi, @RezervasyonID)";

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.Add("@EvID", SqlDbType.Int).Value = yorum.EvID;
                        cmd.Parameters.Add("@KiraciID", SqlDbType.Int).Value = yorum.KiraciID;
                        cmd.Parameters.Add("@Puan", SqlDbType.Int).Value = yorum.Puan;

                        if (string.IsNullOrEmpty(yorum.YorumMetni))
                            cmd.Parameters.Add("@YorumMetni", SqlDbType.Text).Value = DBNull.Value;
                        else
                            cmd.Parameters.Add("@YorumMetni", SqlDbType.Text).Value = yorum.YorumMetni;

                        cmd.Parameters.Add("@YorumTarihi", SqlDbType.DateTime).Value = yorum.YorumTarihi;

                        cmd.Parameters.Add("@RezervasyonID", SqlDbType.Int).Value = yorum.RezervasyonID;

                        cmd.ExecuteNonQuery();
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                hataMesaji = "Yorum eklenirken hata oluştu: " + ex.Message;
                return false;
            }
        }
        public Yorum GetById(int yorumId)
        {
            using (var conn = _db.GetConnection())
            {
                conn.Open();
                string sql = "SELECT * FROM Yorum WHERE YorumID = @YorumID";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@YorumID", yorumId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Yorum
                            {
                                YorumID = (int)reader["YorumID"],
                                EvID = (int)reader["EvID"],
                                KiraciID = (int)reader["KiraciID"],
                                Puan = (int)reader["Puan"],
                                YorumMetni = reader["YorumMetni"]?.ToString(),
                                YorumTarihi = (DateTime)reader["YorumTarihi"],
                                RezervasyonID = reader["RezervasyonID"] != DBNull.Value ? (int)reader["RezervasyonID"] : 0,
                                Yanit = reader["Yanit"] != DBNull.Value ? reader["Yanit"].ToString() : null
                            };
                        }
                    }
                }
            }

            return null; 
        }


        public List<Yorum> GetByEvId(int evId)
        {
            var liste = new List<Yorum>();

            using (var conn = _db.GetConnection())
            {
                conn.Open();
                // SQL Sorgusunu JOIN ile güncelledik
                string sql = @"
            SELECT y.*, e.Baslik, e.GorselYolu 
            FROM Yorum y 
            INNER JOIN Ev e ON y.EvID = e.EvID 
            WHERE y.EvID = @EvID 
            ORDER BY y.YorumTarihi DESC";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@EvID", evId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var yorum = new Yorum
                            {
                                YorumID = (int)reader["YorumID"],
                                EvID = (int)reader["EvID"],
                                KiraciID = (int)reader["KiraciID"],
                                Puan = (int)reader["Puan"],
                                YorumMetni = reader["YorumMetni"] as string,
                                YorumTarihi = (DateTime)reader["YorumTarihi"],
                                RezervasyonID = reader["RezervasyonID"] != DBNull.Value ? (int)reader["RezervasyonID"] : 0,
                                Yanit = reader["Yanit"] != DBNull.Value ? reader["Yanit"].ToString() : null,

                                // İŞTE BURASI KRİTİK: Ev nesnesini burada dolduruyoruz
                                Ev = new Ev
                                {
                                    EvID = (int)reader["EvID"],
                                    Baslik = reader["Baslik"].ToString(),
                                    GorselYolu = reader["GorselYolu"].ToString()
                                }
                            };
                            liste.Add(yorum);
                        }
                    }
                }
            }
            return liste;
        }
        public void Update(Yorum yorum)
        {
            using (var conn = _db.GetConnection())
            {
                conn.Open();

                string sql = "UPDATE Yorum SET Yanit = @Yanit WHERE YorumID = @YorumID";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Yanit", yorum.Yanit ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@YorumID", yorum.YorumID);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public List<EvSahibiYorumViewModel> GetYorumlarByEvSahibiID(int evSahibiID)
        {
            var yorumlar = new List<EvSahibiYorumViewModel>();

            using (var conn = _db.GetConnection())
            {
                conn.Open();
                string sql = @"
            SELECT y.YorumID, y.YorumMetni, y.Puan, y.YorumTarihi, y.Yanit, e.Baslik AS EvBaslik
            FROM Yorum y
            INNER JOIN Ev e ON y.EvID = e.EvID
            WHERE e.EvSahibiID = @EvSahibiID
            ORDER BY 
                CASE WHEN y.Yanit IS NULL THEN 0 ELSE 1 END DESC,
                y.YorumTarihi DESC";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@EvSahibiID", evSahibiID);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            yorumlar.Add(new EvSahibiYorumViewModel
                            {
                                YorumID = (int)reader["YorumID"],
                                YorumMetni = reader["YorumMetni"].ToString(),
                                Puan = (int)reader["Puan"],
                                YorumTarihi = (DateTime)reader["YorumTarihi"],
                                Yanit = reader["Yanit"] == DBNull.Value ? null : reader["Yanit"].ToString(),
                                EvBaslik = reader["EvBaslik"].ToString()
                            });
                        }
                    }
                }
            }

            return yorumlar;
        }
    }
}

