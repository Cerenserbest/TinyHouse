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
            SELECT E.Baslik, O.Tutar, O.OdemeTarihi, O.OdemeTipi
            FROM Odeme O
            INNER JOIN Rezervasyon R ON O.RezervasyonID = R.RezervasyonID
            INNER JOIN Ev E ON R.EvID = E.EvID
            WHERE E.EvSahibiID = @id
            ORDER BY O.OdemeTarihi DESC", conn);

                cmd.Parameters.AddWithValue("@id", evSahibiID);
                var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    odemeler.Add(new OdemeDetay
                    {
                        EvBaslik = reader["Baslik"].ToString(),
                        Tutar = Convert.ToDecimal(reader["Tutar"]),
                        OdemeTarihi = Convert.ToDateTime(reader["OdemeTarihi"]),
                        OdemeTipi = reader["OdemeTipi"].ToString()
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
                        OdemeID = (int)reader["OdemeID"],
                        KullaniciID = (int)reader["KullaniciID"],
                        Tutar = Convert.ToDecimal(reader["Tutar"]),
                        OdemeTarihi = Convert.ToDateTime(reader["OdemeTarihi"]), // 👈 burası dikkat
                        OdemeTipi = reader["OdemeTipi"].ToString()
                    });
                }
            }

            return odemeler;
        }


    }
}
