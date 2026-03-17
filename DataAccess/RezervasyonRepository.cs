using TinyHouseReservation.DataAccess;

using Microsoft.Data.SqlClient;
using TinyHouseReservation.Models;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;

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
            (EvID, KiraciID, BaslangicTarihi, BitisTarihi, Durum, OdemeDurumu, ToplamFiyat) 
            OUTPUT INSERTED.RezervasyonID
            VALUES (@EvID, @KiraciID, @BaslangicTarihi, @BitisTarihi, @Durum, @OdemeDurumu, @ToplamFiyat)";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@EvID", model.EvID);
                    cmd.Parameters.AddWithValue("@KiraciID", model.KullaniciID);
                    cmd.Parameters.AddWithValue("@BaslangicTarihi", model.BaslangicTarihi);
                    cmd.Parameters.AddWithValue("@BitisTarihi", model.BitisTarihi);
                    cmd.Parameters.AddWithValue("@Durum", model.Durum ?? "Beklemede");
                    cmd.Parameters.AddWithValue("@OdemeDurumu", model.OdemeDurumu);


                    cmd.Parameters.AddWithValue("@ToplamFiyat", model.ToplamFiyat);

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
                // ToplamFiyat'ı da SET kısmına ekledik!
                string sql = @"
            UPDATE Rezervasyon
            SET 
                BaslangicTarihi = @BaslangicTarihi,
                BitisTarihi = @BitisTarihi,
                ToplamFiyat = @ToplamFiyat
            WHERE RezervasyonID = @RezervasyonID";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@BaslangicTarihi", model.BaslangicTarihi);
                    cmd.Parameters.AddWithValue("@BitisTarihi", model.BitisTarihi);
                    cmd.Parameters.AddWithValue("@ToplamFiyat", model.ToplamFiyat); // Bunu ekledik
                    cmd.Parameters.AddWithValue("@RezervasyonID", model.RezervasyonID);

                    int affected = cmd.ExecuteNonQuery();
                    if (affected == 0)
                        throw new Exception("Güncellenecek rezervasyon bulunamadı. ID: " + model.RezervasyonID);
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

                    int affectedRows = cmd.ExecuteNonQuery();

                    if (affectedRows == 0)
                    {
                        throw new Exception("Güncellenecek rezervasyon bulunamadı.");
                    }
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
    SELECT RezervasyonID, EvID, KiraciID, BaslangicTarihi, BitisTarihi, Durum, OdemeDurumu, ToplamFiyat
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
                                OdemeDurumu = Convert.ToBoolean(reader["OdemeDurumu"]),
                                ToplamFiyat = Convert.ToDecimal(reader["ToplamFiyat"])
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

                            };
                        }
                    }
                }
            }

            return detay;
        }

        internal bool OdemeDurumuGuncelle(int rezervasyonId, string yeniDurum)
        {
            using (var conn = _db.GetConnection())
            {
                conn.Open();

                string sql = "UPDATE Rezervasyon SET Durum = @durum WHERE RezervasyonID = @id";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@durum", yeniDurum);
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
                string query = @"
            SELECT r.RezervasyonID, r.EvID, r.KiraciID, r.BaslangicTarihi, r.BitisTarihi, 
                   r.Durum, r.OdemeDurumu, r.ToplamFiyat, -- Fiyat eklendi
                   e.Baslik AS EvBaslik,
                   e.Konum AS Konum,
                   k.Ad + ' ' + k.Soyad AS KiraciAdSoyad,
                   k.Email AS kullanici
            FROM Rezervasyon r
            JOIN Ev e ON r.EvID = e.evId
            JOIN Kullanici k ON r.KiraciID = k.KullaniciID
            WHERE r.RezervasyonID = @id";

                SqlCommand cmd = new SqlCommand(query, conn);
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
                        // .Trim() ekleyerek SQL'den gelebilecek gizli boşlukları siliyoruz
                        Durum = reader["Durum"].ToString().Trim(),
                        OdemeDurumu = Convert.ToBoolean(reader["OdemeDurumu"]),
                        // ToplamFiyat veritabanında null ise 0 atıyoruz, değilse değeri alıyoruz
                        ToplamFiyat = reader["ToplamFiyat"] != DBNull.Value ? Convert.ToDecimal(reader["ToplamFiyat"]) : 0,
                        Konum = reader["Konum"].ToString(),
                        EvBaslik = reader["EvBaslik"].ToString(),
                        KiraciAdSoyad = reader["KiraciAdSoyad"].ToString()
                    };
                }
            }
            return null;
        }
        public void IptalEt(int rezervasyonId)
        {
            using (var conn = _db.GetConnection())
            {
                conn.Open();
                var sql = "UPDATE Rezervasyon SET Durum = 'İptal' WHERE RezervasyonID = @id";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", rezervasyonId);
                    cmd.ExecuteNonQuery();
                }
            }
        }


        public List<RezervasyonDetay> GetByEvID(int evId)
        {
            List<RezervasyonDetay> liste = new();

            using (var conn = _db.GetConnection())
            {
                conn.Open();
                string sql = @"
            SELECT R.RezervasyonID, R.BaslangicTarihi, R.BitisTarihi, R.Durum, R.OdemeDurumu,
                   E.Baslik AS EvBaslik, K.Ad + ' ' + K.Soyad AS KiraciAdSoyad
            FROM Rezervasyon R
            INNER JOIN Ev E ON R.EvID = E.EvID
            INNER JOIN Kullanici K ON R.KiraciID = K.KullaniciID
            WHERE R.EvID = @evId";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@evId", evId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            liste.Add(new RezervasyonDetay
                            {
                                RezervasyonID = (int)reader["RezervasyonID"],
                                Baslangic = Convert.ToDateTime(reader["BaslangicTarihi"]),
                                Bitis = Convert.ToDateTime(reader["BitisTarihi"]),
                                Durum = reader["Durum"].ToString(),
                                OdemeDurumu = Convert.ToBoolean(reader["OdemeDurumu"]),
                                EvBaslik = reader["EvBaslik"].ToString(),
                                KiraciAdSoyad = reader["KiraciAdSoyad"].ToString()
                            });
                        }
                    }
                }
            }

            return liste;
        }
        public List<string> RezerveTarihler(int evID)
        {
            List<string> tarihListesi = new List<string>();

            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                string query = @"SELECT BaslangicTarihi, BitisTarihi FROM Rezervasyon 
                         WHERE EvID = @EvID AND Durum != 'İptal'";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@EvID", evID);

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            DateTime baslangic = dr.GetDateTime(0);
                            DateTime bitis = dr.GetDateTime(1);

                            for (DateTime dt = baslangic; dt <= bitis; dt = dt.AddDays(1))
                            {
                                tarihListesi.Add(dt.ToString("yyyy-MM-dd"));
                            }
                        }
                    }
                }
            }

            return tarihListesi;
        }

        public Rezervasyon? GetByID(int rezervasyonID)
        {
            Rezervasyon? rezervasyon = null;

            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();

                var cmd = new SqlCommand("SELECT * FROM Rezervasyon WHERE RezervasyonID = @id", conn);
                cmd.Parameters.AddWithValue("@id", rezervasyonID);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        rezervasyon = new Rezervasyon
                        {
                            RezervasyonID = (int)reader["RezervasyonID"],
                            EvID = (int)reader["EvID"],
                            KullaniciID = reader["KiraciID"] != DBNull.Value ? Convert.ToInt32(reader["KiraciID"]) : 0,

                            BaslangicTarihi = Convert.ToDateTime(reader["BaslangicTarihi"]),
                            BitisTarihi = Convert.ToDateTime(reader["BitisTarihi"]),
                            Durum = reader["Durum"].ToString()
                        };

                    }
                }
            }

            return rezervasyon;
        }
    }
}