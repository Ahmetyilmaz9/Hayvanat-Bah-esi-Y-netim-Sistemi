using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using projeson.Models;

namespace projeson.Controllers
{
    public class AnimalsController : Controller
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["Proje2Db"].ConnectionString;

        // GET: Animals
        public ActionResult Index(int? id)
        {
            if (Session["Statü"] == null || Convert.ToInt32(Session["Statü"]) != 1)
                return RedirectToAction("Login");

            List<Animals> animals = new List<Animals>();
            Dictionary<int, string> photosBase64 = new Dictionary<int, string>();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = @"
SELECT A.*, S.Id as Shelter_Id, S.Species as Shelter_Species, S.Capacity as Shelter_Capacity
FROM Animals A
LEFT JOIN Shelter S ON A.ShelterId = S.Id";

                SqlCommand cmd = new SqlCommand(query, conn);
                conn.Open();
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    byte[] photoData = reader["Photo"] as byte[];
                    string base64Photo = null;

                    if (photoData != null && photoData.Length > 0)
                    {
                        base64Photo = Convert.ToBase64String(photoData);
                    }

                    int animalId = (int)reader["Id"];

                    animals.Add(new Animals
                    {
                        Id = animalId,
                        Species = reader["Species"].ToString(),
                        Number = (int)reader["Number"],
                        Description = reader["Description"].ToString(),
                        ShelterId = reader["ShelterId"] as int?,
                        Shelter = new Shelter

                        {
                            Id = reader["Shelter_Id"] == DBNull.Value ? 0 : (int)reader["Shelter_Id"],
                            Species = reader["Shelter_Species"] == DBNull.Value ? null : reader["Shelter_Species"].ToString(),
                            Capacity = reader["Shelter_Capacity"] == DBNull.Value ? 0 : (int)reader["Shelter_Capacity"]
                        },
                        Photo = photoData
                    });

                    photosBase64[animalId] = base64Photo;
                }
                conn.Close();
            }

            ViewBag.PhotosBase64 = photosBase64;

            Animals editModel = new Animals();
            List<Shelter> shelters = new List<Shelter>();

            if (id.HasValue)
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    string query = "SELECT * FROM Animals WHERE Id=@id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@id", id);
                    conn.Open();
                    SqlDataReader reader = cmd.ExecuteReader();
                    if (reader.Read())
                    {
                        editModel.Id = (int)reader["Id"];
                        editModel.Species = reader["Species"].ToString();
                        editModel.Number = (int)reader["Number"];
                        editModel.Description = reader["Description"].ToString();
                        editModel.ShelterId = reader["ShelterId"] as int?;
                    }
                    conn.Close();
                }

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    string query = "SELECT * FROM Shelter WHERE Species=@species";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@species", editModel.Species);
                    conn.Open();
                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        shelters.Add(new Shelter
                        {
                            Id = (int)reader["Id"],
                            Species = reader["Species"].ToString(),
                            Capacity = (int)reader["Capacity"]
                        });
                    }
                    conn.Close();
                }
            }
            else
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    string query = "SELECT * FROM Shelter";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    conn.Open();
                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        shelters.Add(new Shelter
                        {
                            Id = (int)reader["Id"],
                            Species = reader["Species"].ToString(),
                            Capacity = (int)reader["Capacity"]
                        });
                    }
                    conn.Close();
                }
            }

            var selectData = new List<object>();
            foreach (var s in shelters)
            {
                selectData.Add(new
                {
                    s.Id,
                    Text = $"Barınak #{s.Id} - Tür: {s.Species}"
                });
            }

            ViewBag.ShelterList = new SelectList(selectData, "Id", "Text", editModel.ShelterId);

            return View(Tuple.Create<IEnumerable<Animals>, Animals>(animals, editModel));
        }

        // POST: Animals/Save
        // POST: Animals/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Save(Animals model, HttpPostedFileBase PhotoFile)
        {
            if (Session["Statü"] == null || Convert.ToInt32(Session["Statü"]) != 1)
                return RedirectToAction("Login");

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                if (model.ShelterId.HasValue)
                {
                    // Barınağın kapasitesini ve mevcut sayısını çek
                    string shelterCheckQuery = @"
                SELECT Capacity, ISNULL(Number, 0) AS CurrentCount
                FROM Shelter
                WHERE Id = @ShelterId;";

                    using (SqlCommand cmdCheck = new SqlCommand(shelterCheckQuery, conn))
                    {
                        cmdCheck.Parameters.AddWithValue("@ShelterId", model.ShelterId.Value);

                        using (SqlDataReader reader = cmdCheck.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                int capacity = Convert.ToInt32(reader["Capacity"]);
                                int currentCount = Convert.ToInt32(reader["CurrentCount"]);

                                int newTotalCount;

                                if (model.Id == 0)
                                {
                                    // Yeni ekleme
                                    newTotalCount = currentCount + model.Number;
                                }
                                else
                                {
                                    // Güncelleme: eski hayvan sayısını çekelim
                                    int eskiAdet = 0;
                                    int eskiShelterId = 0;

                                    reader.Close(); // Bu reader kapatılmalı

                                    string selectOld = "SELECT ShelterId, Number FROM Animals WHERE Id = @Id;";
                                    using (SqlCommand cmdSel = new SqlCommand(selectOld, conn))
                                    {
                                        cmdSel.Parameters.AddWithValue("@Id", model.Id);
                                        using (SqlDataReader reader2 = cmdSel.ExecuteReader())
                                        {
                                            if (reader2.Read())
                                            {
                                                eskiShelterId = reader2["ShelterId"] != DBNull.Value
                                                    ? Convert.ToInt32(reader2["ShelterId"])
                                                    : 0;
                                                eskiAdet = Convert.ToInt32(reader2["Number"]);
                                            }
                                        }
                                    }

                                    if (eskiShelterId == model.ShelterId.Value)
                                    {
                                        // Aynı barınakta güncelleme yapılıyorsa
                                        newTotalCount = currentCount - eskiAdet + model.Number;
                                    }
                                    else
                                    {
                                        // Farklı barınak seçildiyse
                                        newTotalCount = currentCount + model.Number;
                                    }
                                }

                                if (newTotalCount > capacity)
                                {
                                    TempData["ErrorMessage"] = "Seçilen barınakta yeterli kapasite yok! İşlem iptal edildi.";
                                    return RedirectToAction("Index");
                                }
                            }
                            else
                            {
                                TempData["ErrorMessage"] = "Barınak bulunamadı! İşlem iptal edildi.";
                                return RedirectToAction("Index");
                            }
                        }
                    }
                }

                if (model.Id == 0)
                {
                    // 1️⃣ Yeni hayvan ekleme
                    string insertQuery = @"
                INSERT INTO Animals (Species, Number, Description, Photo, ShelterId)
                VALUES (@Species, @Number, @Description, @Photo, @ShelterId);
                SELECT SCOPE_IDENTITY();";

                    using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@Species", model.Species);
                        cmd.Parameters.AddWithValue("@Number", model.Number);
                        cmd.Parameters.AddWithValue("@Description", model.Description ?? "");

                        if (PhotoFile != null && PhotoFile.ContentLength > 0)
                        {
                            using (var ms = new System.IO.MemoryStream())
                            {
                                PhotoFile.InputStream.CopyTo(ms);
                                cmd.Parameters.AddWithValue("@Photo", ms.ToArray());
                            }
                        }
                        else
                        {
                            cmd.Parameters.Add("@Photo", SqlDbType.VarBinary).Value = DBNull.Value;
                        }

                        cmd.Parameters.AddWithValue("@ShelterId", (object)model.ShelterId ?? DBNull.Value);

                        int newAnimalId = Convert.ToInt32(cmd.ExecuteScalar());
                        model.Id = newAnimalId;
                    }

                    // Barınak sayısını artır
                    if (model.ShelterId.HasValue)
                    {
                        string updateShelterCount = @"
                    UPDATE Shelter
                    SET Number = ISNULL(Number, 0) + @AddedCount
                    WHERE Id = @ShelterId;";

                        using (SqlCommand cmdInc = new SqlCommand(updateShelterCount, conn))
                        {
                            cmdInc.Parameters.AddWithValue("@AddedCount", model.Number);
                            cmdInc.Parameters.AddWithValue("@ShelterId", model.ShelterId.Value);
                            cmdInc.ExecuteNonQuery();
                        }
                    }
                }
                else
                {
                    // 3️⃣ Hayvan güncelleme
                    int eskiShelterId = 0;
                    int eskiAdet = 0;
                    string selectOld = "SELECT ShelterId, Number FROM Animals WHERE Id = @Id;";
                    using (SqlCommand cmdSel = new SqlCommand(selectOld, conn))
                    {
                        cmdSel.Parameters.AddWithValue("@Id", model.Id);
                        using (SqlDataReader reader = cmdSel.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                if (reader["ShelterId"] != DBNull.Value)
                                    eskiShelterId = Convert.ToInt32(reader["ShelterId"]);
                                eskiAdet = Convert.ToInt32(reader["Number"]);
                            }
                        }
                    }

                    // Güncelle
                    string updateQuery = @"
                UPDATE Animals
                SET Species = @Species,
                    Number = @Number,
                    Description = @Description,
                    ShelterId = @ShelterId{0}
                WHERE Id = @Id;";

                    string photoPart = "";
                    if (PhotoFile != null && PhotoFile.ContentLength > 0)
                    {
                        photoPart = ", Photo = @Photo";
                    }

                    updateQuery = string.Format(updateQuery, photoPart);

                    using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", model.Id);
                        cmd.Parameters.AddWithValue("@Species", model.Species);
                        cmd.Parameters.AddWithValue("@Number", model.Number);
                        cmd.Parameters.AddWithValue("@Description", model.Description ?? "");
                        cmd.Parameters.AddWithValue("@ShelterId", (object)model.ShelterId ?? DBNull.Value);

                        if (photoPart != "")
                        {
                            using (var ms = new System.IO.MemoryStream())
                            {
                                PhotoFile.InputStream.CopyTo(ms);
                                cmd.Parameters.AddWithValue("@Photo", ms.ToArray());
                            }
                        }

                        cmd.ExecuteNonQuery();
                    }

                    // Eski barınaktan düş
                    if (eskiShelterId != 0)
                    {
                        string decrementOld = @"
                    UPDATE Shelter
                    SET Number = CASE WHEN Number - @OldCount < 0 THEN 0 ELSE Number - @OldCount END
                    WHERE Id = @EskiShelterId;";

                        using (SqlCommand cmdDec = new SqlCommand(decrementOld, conn))
                        {
                            cmdDec.Parameters.AddWithValue("@OldCount", eskiAdet);
                            cmdDec.Parameters.AddWithValue("@EskiShelterId", eskiShelterId);
                            cmdDec.ExecuteNonQuery();
                        }
                    }

                    // Yeni barınağa ekle
                    if (model.ShelterId.HasValue)
                    {
                        string incrementNew = @"
                    UPDATE Shelter
                    SET Number = ISNULL(Number, 0) + @NewCount
                    WHERE Id = @YeniShelterId;";

                        using (SqlCommand cmdInc = new SqlCommand(incrementNew, conn))
                        {
                            cmdInc.Parameters.AddWithValue("@NewCount", model.Number);
                            cmdInc.Parameters.AddWithValue("@YeniShelterId", model.ShelterId.Value);
                            cmdInc.ExecuteNonQuery();
                        }
                    }
                }

                conn.Close();
            }

            return RedirectToAction("Index");
        }



        // POST: Animals/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            if (Session["Statü"] == null || Convert.ToInt32(Session["Statü"]) != 1)
                return RedirectToAction("Login");

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string deleteQuery = "DELETE FROM Animals WHERE Id=@Id";
                SqlCommand cmd = new SqlCommand(deleteQuery, conn);
                cmd.Parameters.AddWithValue("@Id", id);
                conn.Open();
                cmd.ExecuteNonQuery();
                conn.Close();
            }

            return RedirectToAction("Index");
        }
    }
}
