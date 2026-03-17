using Microsoft.Data.SqlClient;
using TinyHouseReservation.DataAccess;
using TinyHouseReservation.Models;

namespace TinyHouseReservation.DataAccess
{
    public class OdemeRepository
    {
        private readonly DatabaseHelper _db = new DatabaseHelper();

        public List<OdemeDetay> GetOdemelerByEvSahibiID(int evSahibiID)
        {
            List<OdemeDetay> odemeler = new List<OdemeDetay>();

            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(@"
                SELECT O.OdemeID, E.Baslik, O.Tutar, R.ToplamFiyat, O.OdemeTarihi, O.OdemeTipi
FROM Odeme O
INNER JOIN Rezervasyon R ON O.RezervasyonID = R.RezervasyonID
INNER JOIN Ev E ON R.EvID = E.EvID
WHERE E.EvSahibiID = @id
ORDER BY O.OdemeTarihi DESC
", conn);

                cmd.Parameters.AddWithValue("@id", evSahibiID);
                var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    odemeler.Add(new OdemeDetay
                    {
                        OdemeID = reader["OdemeID"] != DBNull.Value ? Convert.ToInt32(reader["OdemeID"]) : 0,
                        EvBaslik = reader["Baslik"] != DBNull.Value ? reader["Baslik"].ToString() : "",
                        Tutar = reader["Tutar"] != DBNull.Value ? Convert.ToDecimal(reader["Tutar"]) : 0,
                        ToplamFiyat = reader["ToplamFiyat"] != DBNull.Value ? Convert.ToDecimal(reader["ToplamFiyat"]) : 0,
                        OdemeTarihi = reader["OdemeTarihi"] != DBNull.Value ? Convert.ToDateTime(reader["OdemeTarihi"]) : DateTime.MinValue,
                        OdemeTipi = reader["OdemeTipi"] != DBNull.Value ? reader["OdemeTipi"].ToString() : ""
                    });
                }

            }

            return odemeler;
        }

        public List<Odeme> TumOdemeleriGetir()
        {
            List<Odeme> odemeler = new List<Odeme>();

            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT * FROM Odeme", conn);
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    odemeler.Add(new Odeme
                    {
                        OdemeID = reader["OdemeID"] != DBNull.Value ? Convert.ToInt32(reader["OdemeID"]) : 0,
                        KullaniciID = reader["KullaniciID"] != DBNull.Value ? Convert.ToInt32(reader["KullaniciID"]) : 0,
                        Tutar = reader["Tutar"] != DBNull.Value ? Convert.ToDecimal(reader["Tutar"]) : 0,
                        OdemeTarihi = reader["OdemeTarihi"] != DBNull.Value ? Convert.ToDateTime(reader["OdemeTarihi"]) : DateTime.MinValue,
                        OdemeTipi = reader["OdemeTipi"] != DBNull.Value ? reader["OdemeTipi"].ToString() : ""
                    });
                }
            }

            return odemeler;
        }

        public void Ekle(Odeme odeme)
        {
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                string sql = @"
            INSERT INTO Odeme (RezervasyonID, Tutar, OdemeTarihi, OdemeTipi, KullaniciID)
            VALUES (@rezId, @tutar, @tarih, @tip, @kulId)";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@rezId", odeme.RezervasyonID);
                    cmd.Parameters.AddWithValue("@tutar", odeme.Tutar);
                    cmd.Parameters.AddWithValue("@tarih", odeme.OdemeTarihi);
                    cmd.Parameters.AddWithValue("@tip", odeme.OdemeTipi);
                    cmd.Parameters.AddWithValue("@kulId", odeme.KullaniciID);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
