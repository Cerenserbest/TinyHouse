using TinyHouseReservation.DataAccess;

using Microsoft.Data.SqlClient;
using TinyHouseReservation.Models;
using System;
using System.Collections.Generic;

namespace TinyHouseReservation.DataAccess
{
    public class RezervasyonRepository
    {
        private readonly DatabaseHelper _db = new DatabaseHelper();

        public int Ekle(Rezervasyon model)
        {
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();

                string sql = @"
                    INSERT INTO Rezervasyon 
                    (EvID, KiraciID, BaslangicTarihi, BitisTarihi, Durum, OdemeDurumu) 
                    OUTPUT INSERTED.RezervasyonID
                    VALUES (@EvID, @KiraciID, @BaslangicTarihi, @BitisTarihi, @Durum, @OdemeDurumu)";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@EvID", model.EvID);
                    cmd.Parameters.AddWithValue("@KiraciID", model.KullaniciID);
                    cmd.Parameters.AddWithValue("@BaslangicTarihi", model.BaslangicTarihi);
                    cmd.Parameters.AddWithValue("@BitisTarihi", model.BitisTarihi);
                    cmd.Parameters.AddWithValue("@Durum", model.Durum);
                    cmd.Parameters.AddWithValue("@OdemeDurumu", model.OdemeDurumu);

                    int yeniId = (int)cmd.ExecuteScalar();

                    if (yeniId <= 0)
                        throw new Exception("Veritabanına kayıt eklenemedi.");

                    return yeniId;
                }
            }
        }

        public void Update(Rezervasyon model)
        {
            using (var conn = _db.GetConnection())
            {
                conn.Open();

                string sql = @"
                    UPDATE Rezervasyon
                    SET 
                        EvID = @EvID,
                        KiraciID = @KiraciID,
                        BaslangicTarihi = @BaslangicTarihi,
                        BitisTarihi = @BitisTarihi,
                        Durum = @Durum,
                        OdemeDurumu = @OdemeDurumu
                    WHERE RezervasyonID = @RezervasyonID";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@EvID", model.EvID);
                    cmd.Parameters.AddWithValue("@KiraciID", model.KullaniciID);
                    cmd.Parameters.AddWithValue("@BaslangicTarihi", model.BaslangicTarihi);
                    cmd.Parameters.AddWithValue("@BitisTarihi", model.BitisTarihi);
                    cmd.Parameters.AddWithValue("@Durum", model.Durum);
                    cmd.Parameters.AddWithValue("@OdemeDurumu", model.OdemeDurumu);
                    cmd.Parameters.AddWithValue("@RezervasyonID", model.RezervasyonID);

                    int affected = cmd.ExecuteNonQuery();
                    if (affected == 0)
                        throw new Exception("Güncellenecek rezervasyon bulunamadı.");
                }
            }
        }

        public void DurumGuncelle(int rezervasyonID, string yeniDurum)
        {
            using (var conn = _db.GetConnection())
            {
                conn.Open();

                string sql = "UPDATE Rezervasyon SET Durum = @durum WHERE RezervasyonID = @id";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@durum", yeniDurum);
                    cmd.Parameters.AddWithValue("@id", rezervasyonID);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public Rezervasyon GetById(int rezervasyonID)
        {
            Rezervasyon rezervasyon = null;

            using (var conn = _db.GetConnection())
            {
                conn.Open();

                string sql = @"
                    SELECT RezervasyonID, EvID, KiraciID, BaslangicTarihi, BitisTarihi, Durum, OdemeDurumu
                    FROM Rezervasyon
                    WHERE RezervasyonID = @id";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", rezervasyonID);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            rezervasyon = new Rezervasyon
                            {
                                RezervasyonID = (int)reader["RezervasyonID"],
                                EvID = (int)reader["EvID"],
                                KullaniciID = (int)reader["KiraciID"],
                                BaslangicTarihi = Convert.ToDateTime(reader["BaslangicTarihi"]),
                                BitisTarihi = Convert.ToDateTime(reader["BitisTarihi"]),
                                Durum = reader["Durum"].ToString(),
                                OdemeDurumu = Convert.ToBoolean(reader["OdemeDurumu"])
                            };
                        }
                    }
                }
            }

            return rezervasyon;
        }

        public List<RezervasyonDetay> GetByKullaniciID(int kullaniciID)
        {
            var rezervasyonlar = new List<RezervasyonDetay>();

            using (var conn = _db.GetConnection())
            {
                conn.Open();

                string sql = @"
                    SELECT R.RezervasyonID, R.EvID, E.Baslik, K.Ad + ' ' + K.Soyad AS KiraciAdSoyad,
                           R.BaslangicTarihi, R.BitisTarihi, R.Durum, R.OdemeDurumu,
                           ISNULL(AVG_YorumPuan.OrtalamaPuan, 0) AS OrtalamaPuan
                    FROM Rezervasyon R
                    INNER JOIN Ev E ON R.EvID = E.EvID
                    INNER JOIN Kullanici K ON R.KiraciID = K.KullaniciID
                    LEFT JOIN (
                        SELECT RezervasyonID, AVG(CAST(Puan AS FLOAT)) AS OrtalamaPuan
                        FROM Yorum
                        GROUP BY RezervasyonID
                    ) AS AVG_YorumPuan ON R.RezervasyonID = AVG_YorumPuan.RezervasyonID
                    WHERE R.KiraciID = @id
                    ORDER BY R.BaslangicTarihi DESC";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", kullaniciID);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            rezervasyonlar.Add(new RezervasyonDetay
                            {
                                RezervasyonID = (int)reader["RezervasyonID"],
                                EvID = (int)reader["EvID"],
                                EvBaslik = reader["Baslik"].ToString(),
                                KiraciAdSoyad = reader["KiraciAdSoyad"].ToString(),
                                Baslangic = Convert.ToDateTime(reader["BaslangicTarihi"]),
                                Bitis = Convert.ToDateTime(reader["BitisTarihi"]),
                                Durum = reader["Durum"].ToString(),
                                OdemeDurumu = Convert.ToBoolean(reader["OdemeDurumu"]),
                                OrtalamaPuan = reader["OrtalamaPuan"] != DBNull.Value ? Convert.ToDouble(reader["OrtalamaPuan"]) : 0
                            });
                        }
                    }
                }
            }

            return rezervasyonlar;
        }

        public List<RezervasyonDetay> GetByEvSahibiID(int evSahibiID)
        {
            var rezervasyonlar = new List<RezervasyonDetay>();

            using (var conn = _db.GetConnection())
            {
                conn.Open();

                string sql = @"
                    SELECT R.RezervasyonID, R.EvID, E.Baslik, K.Ad + ' ' + K.Soyad AS KiraciAdSoyad,
                           R.BaslangicTarihi, R.BitisTarihi, R.Durum, R.OdemeDurumu,
                           ISNULL(AVG_YorumPuan.OrtalamaPuan, 0) AS OrtalamaPuan
                    FROM Rezervasyon R
                    INNER JOIN Ev E ON R.EvID = E.EvID
                    INNER JOIN Kullanici K ON R.KiraciID = K.KullaniciID
                    LEFT JOIN (
                        SELECT RezervasyonID, AVG(CAST(Puan AS FLOAT)) AS OrtalamaPuan
                        FROM Yorum
                        GROUP BY RezervasyonID
                    ) AS AVG_YorumPuan ON R.RezervasyonID = AVG_YorumPuan.RezervasyonID
                    WHERE E.EvSahibiID = @id
                    ORDER BY R.BaslangicTarihi DESC";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", evSahibiID);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            rezervasyonlar.Add(new RezervasyonDetay
                            {
                                RezervasyonID = (int)reader["RezervasyonID"],
                                EvID = (int)reader["EvID"],
                                EvBaslik = reader["Baslik"].ToString(),
                                KiraciAdSoyad = reader["KiraciAdSoyad"].ToString(),
                                Baslangic = Convert.ToDateTime(reader["BaslangicTarihi"]),
                                Bitis = Convert.ToDateTime(reader["BitisTarihi"]),
                                Durum = reader["Durum"].ToString(),
                                OdemeDurumu = Convert.ToBoolean(reader["OdemeDurumu"]),
                                OrtalamaPuan = reader["OrtalamaPuan"] != DBNull.Value ? Convert.ToDouble(reader["OrtalamaPuan"]) : 0
                            });
                        }
                    }
                }
            }

            return rezervasyonlar;
        }

        public RezervasyonDetay GetDetayByID(int rezervasyonID, SqlCommand dışCmd)
        {
            RezervasyonDetay detay = null;

            using (var conn = _db.GetConnection())
            {
                conn.Open();

                string sql = @"
                    SELECT R.RezervasyonID, E.Baslik, K.Ad + ' ' + K.Soyad AS KiraciAdSoyad,
                           R.BaslangicTarihi, R.BitisTarihi, R.Durum, R.OdemeDurumu
                    FROM Rezervasyon R
                    INNER JOIN Ev E ON R.EvID = E.EvID
                    INNER JOIN Kullanici K ON R.KiraciID = K.KullaniciID
                    WHERE R.RezervasyonID = @id";

                using (var cmdLocal = new SqlCommand(sql, conn))
                {
                    cmdLocal.Parameters.AddWithValue("@id", rezervasyonID);

                    using (var reader = cmdLocal.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            detay = new RezervasyonDetay
                            {
                                RezervasyonID = (int)reader["RezervasyonID"],
                                EvBaslik = reader["Baslik"].ToString(),
                                KiraciAdSoyad = reader["KiraciAdSoyad"].ToString(),
                                Baslangic = Convert.ToDateTime(reader["BaslangicTarihi"]),
                                Bitis = Convert.ToDateTime(reader["BitisTarihi"]),
                                Durum = reader["Durum"].ToString(),
                                OdemeDurumu = Convert.ToBoolean(reader["OdemeDurumu"])
                                // OrtalamaPuan burada yok, istersen ekleyebiliriz
                            };
                        }
                    }
                }
            }

            return detay;
        }

        internal bool OdemeDurumuGuncelle(int rezervasyonId, bool odemeDurumu)
        {
            using (var conn = _db.GetConnection())
            {
                conn.Open();

                string sql = "UPDATE Rezervasyon SET OdemeDurumu = @odemeDurumu WHERE RezervasyonID = @id";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@odemeDurumu", odemeDurumu);
                    cmd.Parameters.AddWithValue("@id", rezervasyonId);

                    int affected = cmd.ExecuteNonQuery();
                    return affected > 0;
                }
            }
        }
        public List<Rezervasyon> TumRezervasyonlariGetir()
        {
            var liste = new List<Rezervasyon>();
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(@"
            SELECT R.*, K.Ad + ' ' + K.Soyad AS KullaniciAd, E.Baslik AS EvBaslik
            FROM Rezervasyon R
            INNER JOIN Kullanici K ON R.KiraciID = K.KullaniciID
            INNER JOIN Ev E ON R.EvID = E.EvID", conn);
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    liste.Add(new Rezervasyon
                    {
                        RezervasyonID = (int)reader["RezervasyonID"],
                        EvID = (int)reader["EvID"],
                        KullaniciID = (int)reader["KiraciID"],
                        BaslangicTarihi = Convert.ToDateTime(reader["BaslangicTarihi"]),
                        BitisTarihi = Convert.ToDateTime(reader["BitisTarihi"]),
                        Durum = reader["Durum"].ToString(),
                        OdemeDurumu = Convert.ToBoolean(reader["OdemeDurumu"]),
                        EvBaslik = reader["EvBaslik"].ToString(),
                        KullaniciAd = reader["KullaniciAd"].ToString()
                    });
                }
            }
            return liste;
        }
        public void RezervasyonIptal(int id)
        {
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("UPDATE Rezervasyon SET Durum = 'İptal' WHERE RezervasyonID = @id", conn);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }
        public Rezervasyon RezervasyonGetirById(int id)
        {
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT * FROM Rezervasyon WHERE RezervasyonID = @id", conn);
                cmd.Parameters.AddWithValue("@id", id);
                SqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    return new Rezervasyon
                    {
                        RezervasyonID = (int)reader["RezervasyonID"],
                        EvID = (int)reader["EvID"],
                        KullaniciID = (int)reader["KiraciID"],
                        BaslangicTarihi = Convert.ToDateTime(reader["BaslangicTarihi"]),
                        BitisTarihi = Convert.ToDateTime(reader["BitisTarihi"]),
                        Durum = reader["Durum"].ToString(),
                        OdemeDurumu = Convert.ToBoolean(reader["OdemeDurumu"])
                    };
                }
            }
            return null;
        }

    }
}
