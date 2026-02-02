using projeson.Models;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Mvc;
using System;

public class ShelterController : Controller
{
    private readonly string connectionString = ConfigurationManager.ConnectionStrings["Proje2Db"].ConnectionString;

    // GET: Shelter
    public ActionResult Index(int? id)
    {
        if (Session["Statü"] == null || Convert.ToInt32(Session["Statü"]) != 1)
            return RedirectToAction("Login");

        List<Shelter> shelters = new List<Shelter>();
        Shelter editModel = new Shelter();

        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            conn.Open();

            // Barınakları çek
            string shelterQuery = "SELECT * FROM Shelter";
            using (SqlCommand cmd = new SqlCommand(shelterQuery, conn))
            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    shelters.Add(new Shelter
                    {
                        Id = (int)reader["Id"],
                        Number = (int)reader["Number"],
                        Species = reader["Species"].ToString(),
                        VisitT = (TimeSpan)reader["VisitT"],
                        VisitEndT = (TimeSpan)reader["VisitEndT"],
                        Capacity = (int)reader["Capacity"]
                    });
                }
            }

            // Her barınağın hayvan sayısını hesapla
            foreach (var shelter in shelters)
            {
                string animalCountQuery = "SELECT SUM(Number) FROM Animals WHERE ShelterId = @ShelterId";
                using (SqlCommand cmd = new SqlCommand(animalCountQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@ShelterId", shelter.Id);
                    object result = cmd.ExecuteScalar();
                    shelter.Number = result != DBNull.Value ? Convert.ToInt32(result) : 0;
                }
            }
            foreach (var shelter in shelters)
            {
                // Hayvan sayısı
                string animalCountQuery = "SELECT SUM(Number) FROM Animals WHERE ShelterId = @ShelterId";
                using (SqlCommand cmd = new SqlCommand(animalCountQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@ShelterId", shelter.Id);
                    object result = cmd.ExecuteScalar();
                    shelter.Number = result != DBNull.Value ? Convert.ToInt32(result) : 0;
                }

                // Caretaker bilgileri
                string caretakerQuery = "SELECT Name, Surname FROM Caretaker WHERE ShelterId = @ShelterId";
                using (SqlCommand cmd = new SqlCommand(caretakerQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@ShelterId", shelter.Id);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            shelter.Caretaker.Add(new Caretaker
                            {
                                Name = reader["Name"].ToString(),
                                Surname = reader["Surname"].ToString()
                            });
                        }
                    }
                }
            }
            // Düzenleme için seçilen barınağı al
            if (id.HasValue)
            {
                editModel = shelters.Find(s => s.Id == id.Value) ?? new Shelter();
            }
        }

        var vm = Tuple.Create<IEnumerable<Shelter>, Shelter>(shelters, editModel);
        return View(vm);
    }

    // POST: Shelter/Save
    [HttpPost]
    [ValidateAntiForgeryToken]
    public ActionResult Save([Bind(Prefix = "Item2")] Shelter model)
    {
        if (Session["Statü"] == null || Convert.ToInt32(Session["Statü"]) != 1)
            return RedirectToAction("Login");

        if (!ModelState.IsValid)
        {
            // Hatalı durumda yeniden listele
            return RedirectToAction("Index");
        }

        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            conn.Open();

            if (model.Id == 0)
            {
                // Yeni barınak ekle
                string insertQuery = "INSERT INTO Shelter (Number, Species, VisitT, VisitEndT, Capacity) VALUES (@Number, @Species, @VisitT, @VisitEndT, @Capacity)";
                using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@Number", 0);
                    cmd.Parameters.AddWithValue("@Species", model.Species);
                    cmd.Parameters.AddWithValue("@VisitT", model.VisitT);
                    cmd.Parameters.AddWithValue("@VisitEndT", model.VisitEndT);
                    cmd.Parameters.AddWithValue("@Capacity", model.Capacity);
                    cmd.ExecuteNonQuery();
                }
            }
            else
            {
                // Mevcut barınağı güncelle
                string updateQuery = "UPDATE Shelter SET Species = @Species, VisitT = @VisitT, VisitEndT = @VisitEndT, Capacity = @Capacity WHERE Id = @Id";
                using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@Species", model.Species);
                    cmd.Parameters.AddWithValue("@VisitT", model.VisitT);
                    cmd.Parameters.AddWithValue("@VisitEndT", model.VisitEndT);
                    cmd.Parameters.AddWithValue("@Capacity", model.Capacity);
                    cmd.Parameters.AddWithValue("@Id", model.Id);
                    cmd.ExecuteNonQuery();
                }

                // Tür değiştiyse, uygunsuz bağları kır
                string speciesQuery = "SELECT Species FROM Shelter WHERE Id = @Id";
                string currentSpecies;
                using (SqlCommand cmd = new SqlCommand(speciesQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", model.Id);
                    currentSpecies = cmd.ExecuteScalar()?.ToString();
                }

                if (currentSpecies != model.Species)
                {
                    // Caretaker bağlantılarını temizle
                    string updateCaretaker = "UPDATE Caretaker SET ShelterId = NULL, AnimalCount = 0 WHERE ShelterId = @ShelterId AND Species != @Species";
                    using (SqlCommand cmd = new SqlCommand(updateCaretaker, conn))
                    {
                        cmd.Parameters.AddWithValue("@ShelterId", model.Id);
                        cmd.Parameters.AddWithValue("@Species", model.Species);
                        cmd.ExecuteNonQuery();
                    }

                    // Animal bağlantılarını temizle
                    string updateAnimals = "UPDATE Animals SET ShelterId = NULL WHERE ShelterId = @ShelterId AND Species != @Species";
                    using (SqlCommand cmd = new SqlCommand(updateAnimals, conn))
                    {
                        cmd.Parameters.AddWithValue("@ShelterId", model.Id);
                        cmd.Parameters.AddWithValue("@Species", model.Species);
                        cmd.ExecuteNonQuery();
                    }
                }

                // Güncel hayvan sayısını hesapla
                string animalCountQuery = "SELECT SUM(Number) FROM Animals WHERE ShelterId = @ShelterId";
                using (SqlCommand cmd = new SqlCommand(animalCountQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@ShelterId", model.Id);
                    object result = cmd.ExecuteScalar();
                    int number = result != DBNull.Value ? Convert.ToInt32(result) : 0;

                    // Barınak tablosunu güncelle
                    string updateNumber = "UPDATE Shelter SET Number = @Number WHERE Id = @Id";
                    using (SqlCommand cmdUpdate = new SqlCommand(updateNumber, conn))
                    {
                        cmdUpdate.Parameters.AddWithValue("@Number", number);
                        cmdUpdate.Parameters.AddWithValue("@Id", model.Id);
                        cmdUpdate.ExecuteNonQuery();
                    }
                }
            }
        }

        return RedirectToAction("Index");
    }

    // POST: Shelter/Delete
    [HttpPost]
    [ValidateAntiForgeryToken]
    public ActionResult Delete(int id)
    {
        if (Session["Statü"] == null || Convert.ToInt32(Session["Statü"]) != 1)
            return RedirectToAction("Login");

        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            conn.Open();

            // Caretaker bağlantılarını temizle
            string updateCaretaker = "UPDATE Caretaker SET ShelterId = NULL, AnimalCount = 0 WHERE ShelterId = @ShelterId";
            using (SqlCommand cmd = new SqlCommand(updateCaretaker, conn))
            {
                cmd.Parameters.AddWithValue("@ShelterId", id);
                cmd.ExecuteNonQuery();
            }

            // Reservation kayıtlarını sil
            string deleteReservations = "DELETE FROM Reservation WHERE ShelterId = @ShelterId";
            using (SqlCommand cmd = new SqlCommand(deleteReservations, conn))
            {
                cmd.Parameters.AddWithValue("@ShelterId", id);
                cmd.ExecuteNonQuery();
            }

            // Barınağı sil
            string deleteShelter = "DELETE FROM Shelter WHERE Id = @Id";
            using (SqlCommand cmd = new SqlCommand(deleteShelter, conn))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }
        }

        return RedirectToAction("Index");
    }
}
