using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using System.Data;
using TinyHouseReservation.Models;
using TinyHouseReservation.DataAccess;

namespace TinyHouseReservations.DataAccess
{
    public class YorumRepository
    {
        private readonly DatabaseHelper _db = new DatabaseHelper();

        // Yorum ekleme, başarılıysa true döner, hata mesajı out parametrede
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

        public List<Yorum> GetByEvId(int evId)
        {
            var liste = new List<Yorum>();

            using (var conn = _db.GetConnection())
            {
                conn.Open();
                string sql = "SELECT * FROM Yorum WHERE EvID = @EvID ORDER BY YorumTarihi DESC";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@EvID", evId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            liste.Add(new Yorum
                            {
                                YorumID = (int)reader["YorumID"],
                                EvID = (int)reader["EvID"],
                                KiraciID = (int)reader["KiraciID"],
                                Puan = (int)reader["Puan"],
                                YorumMetni = reader["YorumMetni"] as string,
                                YorumTarihi = (DateTime)reader["YorumTarihi"],
                                RezervasyonID = reader["RezervasyonID"] != DBNull.Value ? (int)reader["RezervasyonID"] : 0
                            });
                        }
                    }
                }
            }

            return liste;
        }
    }
}

