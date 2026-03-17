using TinyHouseReservation.DataAccess;

using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using TinyHouseReservation.Models;
using TinyHouseReservation.Models;

namespace TinyHouseReservation.DataAccess
{
    public class EvRepository
    {
        private readonly DatabaseHelper _db = new();

        public void Ekle(Ev ev)
        {
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(
                    "INSERT INTO Ev (EvSahibiID, Baslik, Aciklama, Konum, Fiyat, Durum, GorselYolu) " +
                    "VALUES (@EvSahibiID, @Baslik, @Aciklama, @Konum, @Fiyat, @Durum, @GorselYolu)", conn);

                cmd.Parameters.AddWithValue("@EvSahibiID", ev.EvSahibiID);
                cmd.Parameters.AddWithValue("@Baslik", ev.Baslik);
                cmd.Parameters.AddWithValue("@Aciklama", ev.Aciklama);
                cmd.Parameters.AddWithValue("@Konum", ev.Konum);
                cmd.Parameters.AddWithValue("@Fiyat", ev.Fiyat);
                cmd.Parameters.AddWithValue("@Durum", ev.Durum);
                cmd.Parameters.AddWithValue("@GorselYolu", ev.GorselYolu ?? "");

                cmd.ExecuteNonQuery();
            }
        }
        public EvDashboardViewModel GetDashboard(int evSahibiID)
        {
            var result = new EvDashboardViewModel();

            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();


                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Ev WHERE EvSahibiID = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", evSahibiID);
                    result.ToplamEv = (int)cmd.ExecuteScalar();
                }


                using (var cmd = new SqlCommand(@"
            SELECT COUNT(*) FROM Rezervasyon R 
            INNER JOIN Ev E ON R.EvID = E.EvID
            WHERE E.EvSahibiID = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", evSahibiID);
                    result.ToplamRezervasyon = (int)cmd.ExecuteScalar();
                }

                using (var cmd = new SqlCommand(@"
            SELECT COUNT(*) FROM Rezervasyon R 
            INNER JOIN Ev E ON R.EvID = E.EvID
            WHERE E.EvSahibiID = @id AND R.Durum = 'Beklemede'", conn))
                {
                    cmd.Parameters.AddWithValue("@id", evSahibiID);
                    result.BekleyenRezervasyon = (int)cmd.ExecuteScalar();
                }


                using (var cmd = new SqlCommand("SELECT dbo.fn_EvSahibiGeliri(@id)", conn))
                {
                    cmd.Parameters.AddWithValue("@id", evSahibiID);
                    result.ToplamGelir = Convert.ToDecimal(cmd.ExecuteScalar());
                }


                using (var cmd = new SqlCommand(@"
           SELECT TOP 5
    Y.YorumID, Y.EvID, Y.KiraciID, Y.Puan, Y.YorumMetni, Y.YorumTarihi, 
    Y.RezervasyonID, Y.Yanit,
    E.Baslik AS EvBaslik
FROM Yorum Y
INNER JOIN Rezervasyon R ON Y.RezervasyonID = R.RezervasyonID
INNER JOIN Ev E ON R.EvID = E.EvID
WHERE E.EvSahibiID = @id
ORDER BY 
    CASE WHEN Y.Yanit IS NULL THEN 0 ELSE 1 END, -- ❗ önce yanıtsızlar
    Y.YorumTarihi DESC

", conn))
                {
                    cmd.Parameters.AddWithValue("@id", evSahibiID);
                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        result.SonYorumlar.Add(new EvSahibiYorumViewModel
                        {
                            YorumID = (int)reader["YorumID"],
                            YorumMetni = reader["YorumMetni"].ToString(),
                            Puan = (int)reader["Puan"],
                            YorumTarihi = (DateTime)reader["YorumTarihi"],
                            Yanit = reader["Yanit"] != DBNull.Value ? reader["Yanit"].ToString() : null,
                            EvBaslik = reader["EvBaslik"].ToString()
                        });


                    }
                }
            }

            return result;
        }
        public List<Ev> GetEvlerByEvSahibiID(int evSahibiID)
        {
            List<Ev> evler = new List<Ev>();

            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT * FROM Ev WHERE EvSahibiID = @id", conn);
                cmd.Parameters.AddWithValue("@id", evSahibiID);
                SqlDataReader reader = cmd.ExecuteReader();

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

            return evler;
        }

        public Ev GetById(int id)
        {
            Ev ev = null;

            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT * FROM Ev WHERE EvID = @id", conn);
                cmd.Parameters.AddWithValue("@id", id);
                SqlDataReader reader = cmd.ExecuteReader();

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

            return ev;
        }
        public void Guncelle(Ev ev)
        {
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(
                    @"UPDATE Ev SET Baslik = @Baslik, Aciklama = @Aciklama, Konum = @Konum,
              Fiyat = @Fiyat, Durum = @Durum, GorselYolu = @GorselYolu WHERE EvID = @EvID", conn);

                cmd.Parameters.AddWithValue("@Baslik", ev.Baslik);
                cmd.Parameters.AddWithValue("@Aciklama", ev.Aciklama);
                cmd.Parameters.AddWithValue("@Konum", ev.Konum);
                cmd.Parameters.AddWithValue("@Fiyat", ev.Fiyat);
                cmd.Parameters.AddWithValue("@Durum", ev.Durum);
                cmd.Parameters.AddWithValue("@GorselYolu", ev.GorselYolu ?? "");
                cmd.Parameters.AddWithValue("@EvID", ev.EvID);

                cmd.ExecuteNonQuery();
            }
        }
        public void RezervasyonDurumGuncelle(int rezervasyonId, string yeniDurum)
        {
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("UPDATE Rezervasyon SET Durum = @Durum WHERE RezervasyonID = @RezID", conn);
                cmd.Parameters.AddWithValue("@Durum", yeniDurum);
                cmd.Parameters.AddWithValue("@RezID", rezervasyonId);
                cmd.ExecuteNonQuery();
            }
        }
        public void DurumGuncelle(int evID, bool aktifMi)
        {
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("UPDATE Ev SET Durum = @Durum WHERE EvID = @EvID", conn);
                cmd.Parameters.AddWithValue("@Durum", aktifMi);
                cmd.Parameters.AddWithValue("@EvID", evID);
                cmd.ExecuteNonQuery();
            }
        }




        public bool EvSil(int id)
        {
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                // Silmek yerine Durum'u false (Pasif) yapıyoruz
                string sql = "UPDATE Ev SET Durum = 0 WHERE EvID = @id";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    int affected = cmd.ExecuteNonQuery();
                    return affected > 0;
                }
            }
        }
        public List<Ev> TumEvleriGetir()
        {
            List<Ev> evler = new List<Ev>();

            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT * FROM Ev", conn);
                SqlDataReader reader = cmd.ExecuteReader();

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

            return evler;
        }

        public void Update(Ev ev)
        {
            using (var conn = _db.GetConnection())
            {
                conn.Open();

                string sql = @"
            UPDATE Ev
            SET 
                Baslik = @Baslik,
                Aciklama = @Aciklama,
                Konum = @Konum,
                Fiyat = @Fiyat,
                Durum = @Durum
            WHERE EvID = @EvID";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Baslik", ev.Baslik);
                    cmd.Parameters.AddWithValue("@Aciklama", ev.Aciklama);
                    cmd.Parameters.AddWithValue("@Konum", ev.Konum);
                    cmd.Parameters.AddWithValue("@Fiyat", ev.Fiyat);
                    cmd.Parameters.AddWithValue("@Durum", ev.Durum);
                    cmd.Parameters.AddWithValue("@EvID", ev.EvID);

                    cmd.ExecuteNonQuery();
                }
            }
        }
        public List<Ev> GetByEvSahibiId(int evSahibiID)
        {
            var evler = new List<Ev>();

            using (var conn = _db.GetConnection())
            {
                conn.Open();
                string sql = "SELECT * FROM Ev WHERE EvSahibiID = @EvSahibiID";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@EvSahibiID", evSahibiID);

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

                            });
                        }
                    }
                }
            }

            return evler;
        }
        public List<RezervasyonDetay> GetRezervasyonlarBySahipId(int sahipId)
        {
            var liste = new List<RezervasyonDetay>();

            using (var conn = _db.GetConnection())
            {
                conn.Open();
                string sql = @"
        SELECT R.RezervasyonID, E.Baslik, K.Ad + ' ' + K.Soyad AS KiraciAdSoyad,
               R.BaslangicTarihi, R.BitisTarihi, R.Durum, R.OdemeDurumu
        FROM Rezervasyon R
        JOIN Ev E ON R.EvID = E.EvID
        JOIN Kullanici K ON R.KiraciID = K.KullaniciID
        WHERE E.EvSahibiID = @sahipId";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@sahipId", sahipId);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            liste.Add(new RezervasyonDetay
                            {
                                RezervasyonID = (int)reader["RezervasyonID"],
                                EvBaslik = reader["Baslik"].ToString(),
                                KiraciAdSoyad = reader["KiraciAdSoyad"].ToString(),
                                Baslangic = Convert.ToDateTime(reader["BaslangicTarihi"]),
                                Bitis = Convert.ToDateTime(reader["BitisTarihi"]),
                                Durum = reader["Durum"].ToString(),
                                OdemeDurumu = Convert.ToBoolean(reader["OdemeDurumu"])
                            });
                        }
                    }
                }
            }

            return liste;
        }

        public Ev GetByEvID(int id)
        {
            Ev ev = null;

            using (var conn = _db.GetConnection())
            {
                conn.Open();

                var sql = @"SELECT EvID, Baslik, Aciklama, Fiyat, Konum, EvSahibiID, ResimYolu, Durum
                        FROM Ev
                        WHERE EvID = @id";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            ev = new Ev
                            {
                                EvID = (int)reader["EvID"],
                                Baslik = reader["Baslik"].ToString(),
                                Aciklama = reader["Aciklama"].ToString(),
                                Fiyat = Convert.ToDecimal(reader["Fiyat"]),
                                Konum = reader["Konum"].ToString(),
                                EvSahibiID = Convert.ToInt32(reader["EvSahibiID"]),
                                GorselYolu = reader["ResimYolu"].ToString(),
                                Durum = reader.GetBoolean(reader.GetOrdinal("Durum")),

                            };
                        }
                    }
                }
            }

            return ev;
        }
        public List<Ev> GetPopulerEvler()
        {
            var populerEvler = new List<Ev>();
            using (var conn = _db.GetConnection())
            {
                conn.Open();
                string query = @"
            SELECT TOP 5 
                e.EvID, e.Baslik, e.Konum, e.Fiyat, e.GorselYolu, -- 1. GorselYolu buraya eklendi
                ISNULL(AVG(CAST(y.Puan AS FLOAT)), 0) AS OrtalamaPuan,
                COUNT(y.YorumID) AS YorumSayisi
            FROM Ev e
            LEFT JOIN Yorum y ON e.EvID = y.EvID
            WHERE e.Durum = 1
            GROUP BY e.EvID, e.Baslik, e.Konum, e.Fiyat, e.GorselYolu -- 2. Buraya da eklendi
            ORDER BY OrtalamaPuan DESC, YorumSayisi DESC";

                using (var cmd = new SqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        populerEvler.Add(new Ev
                        {
                            EvID = (int)reader["EvID"],
                            Baslik = reader["Baslik"].ToString(),
                            Konum = reader["Konum"].ToString(),
                            Fiyat = Convert.ToDecimal(reader["Fiyat"]),
                            // 3. Veritabanından gelen resmi modele aktarıyoruz
                            GorselYolu = reader["GorselYolu"] != DBNull.Value ? reader["GorselYolu"].ToString() : "",
                            OrtalamaPuan = Convert.ToDouble(reader["OrtalamaPuan"])
                        });
                    }
                }
            }
            return populerEvler;
        }
        public List<Ev> EvleriDurumaGoreGetir(bool durum)
        {
            List<Ev> evler = new List<Ev>();

            using (var conn = _db.GetConnection())
            {
                conn.Open();

                string sql = "SELECT * FROM Ev WHERE Durum = @durum";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@durum", durum);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            evler.Add(new Ev
                            {
                                EvID = (int)reader["EvID"],
                                Baslik = reader["Baslik"].ToString(),
                                Durum = (bool)reader["Durum"],
                                Fiyat = Convert.ToDecimal(reader["Fiyat"]),
                                Aciklama = reader["Aciklama"].ToString(),
                                Konum = reader["Konum"].ToString()
                            });
                        }
                    }
                }
            }

            return evler;
        }

    }
}