using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using projeson.Models;

namespace projeson.Controllers
{
    public class CaretakerController : Controller
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["Proje2Db"].ConnectionString;

        public ActionResult Index(int? id)
        {
            if (Session["Statü"] == null || Convert.ToInt32(Session["Statü"]) != 1)
                return RedirectToAction("Login");

            var caretakers = new List<Caretaker>();
            using (var conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = @"
            SELECT 
                c.CaretakerId,
                c.Name,
                c.Surname,
                c.Sex,
                c.Age,
                c.TelNumber,
                c.Address,
                c.Species,
                c.ShelterId,
                c.AnimalCount,
                s.Id AS Shelter_Id,
                s.Species AS Shelter_Species
            FROM Caretaker c
            LEFT JOIN Shelter s ON c.ShelterId = s.Id
            ORDER BY c.Species";  

                using (var cmd = new SqlCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var ct = new Caretaker
                        {
                            CaretakerId = reader.GetInt32(reader.GetOrdinal("CaretakerId")),
                            Name = reader.GetString(reader.GetOrdinal("Name")),
                            Surname = reader.GetString(reader.GetOrdinal("Surname")),
                            Sex = reader.GetString(reader.GetOrdinal("Sex")),
                            Age = reader.GetInt32(reader.GetOrdinal("Age")),
                            TelNumber = reader.GetString(reader.GetOrdinal("TelNumber")),
                            Address = reader.GetString(reader.GetOrdinal("Address")),
                            Species = reader.GetString(reader.GetOrdinal("Species")),
                            ShelterId = reader.IsDBNull(reader.GetOrdinal("ShelterId"))
                                        ? (int?)null
                                        : reader.GetInt32(reader.GetOrdinal("ShelterId")),
                            AnimalCount = reader.GetInt32(reader.GetOrdinal("AnimalCount"))
                        };

                        if (!reader.IsDBNull(reader.GetOrdinal("Shelter_Id")))
                        {
                            ct.Shelter = new Shelter
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("Shelter_Id")),
                                Species = reader.GetString(reader.GetOrdinal("Shelter_Species"))
                            };
                        }

                        caretakers.Add(ct);
                    }
                }
            }

            // Barınak Listesi
            var shelterItems = new List<SelectListItem>();
            using (var conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sqlShelter = "SELECT Id, Species FROM Shelter";
                using (var cmd = new SqlCommand(sqlShelter, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int sid = reader.GetInt32(reader.GetOrdinal("Id"));
                        string spec = reader.GetString(reader.GetOrdinal("Species"));
                        shelterItems.Add(new SelectListItem
                        {
                            Value = sid.ToString(),
                            Text = $"# {sid} - Tür: {spec}"
                        });
                    }
                }
            }
            ViewBag.ShelterList = new SelectList(shelterItems, "Value", "Text");

            ViewBag.SexList = new SelectList(
                new[]
                {
            new { Value = "M", Text = "Erkek" },
            new { Value = "F", Text = "Kadın" }
                },
                "Value", "Text"
            );

            // Edit Mode
            var editModel = new Caretaker();
            if (id.HasValue)
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sqlFind = @"
                SELECT 
                    CaretakerId,
                    Name,
                    Surname,
                    Sex,
                    Age,
                    TelNumber,
                    Address,
                    Species,
                    ShelterId,
                    AnimalCount
                FROM Caretaker
                WHERE CaretakerId = @id";
                    using (var cmd = new SqlCommand(sqlFind, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id.Value);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                editModel.CaretakerId = reader.GetInt32(reader.GetOrdinal("CaretakerId"));
                                editModel.Name = reader.GetString(reader.GetOrdinal("Name"));
                                editModel.Surname = reader.GetString(reader.GetOrdinal("Surname"));
                                editModel.Sex = reader.GetString(reader.GetOrdinal("Sex"));
                                editModel.Age = reader.GetInt32(reader.GetOrdinal("Age"));
                                editModel.TelNumber = reader.GetString(reader.GetOrdinal("TelNumber"));
                                editModel.Address = reader.GetString(reader.GetOrdinal("Address"));
                                editModel.Species = reader.GetString(reader.GetOrdinal("Species"));
                                editModel.ShelterId = reader.IsDBNull(reader.GetOrdinal("ShelterId"))
                                                      ? (int?)null
                                                      : reader.GetInt32(reader.GetOrdinal("ShelterId"));
                                editModel.AnimalCount = reader.GetInt32(reader.GetOrdinal("AnimalCount"));
                            }
                        }
                    }
                }
                ViewBag.ShelterList = new SelectList(shelterItems, "Value", "Text", editModel.ShelterId);
            }

            var vm = Tuple.Create<IEnumerable<Caretaker>, Caretaker>(caretakers, editModel);
            return View(vm);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Save([Bind(Prefix = "Item2")] Caretaker model)
        {
            if (Session["Statü"] == null || Convert.ToInt32(Session["Statü"]) != 1)
                return RedirectToAction("Login");

            if (model.ShelterId.HasValue)
            {
                string shelterSpecies = null;
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "SELECT Species FROM Shelter WHERE Id = @sid";
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@sid", model.ShelterId.Value);
                        var result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                            shelterSpecies = result.ToString();
                    }
                }

                if (!string.IsNullOrEmpty(shelterSpecies)
                    && !string.Equals(shelterSpecies, model.Species, StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError("ShelterId",
                        "Caretaker yalnızca uzmanlık türüne uygun barınağa atanabilir.");
                }
            }

            if (!ModelState.IsValid)
            {
                var shelterItems = new List<SelectListItem>();
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sqlShelter = "SELECT Id, Species FROM Shelter";
                    using (var cmd = new SqlCommand(sqlShelter, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int sid = reader.GetInt32(reader.GetOrdinal("Id"));
                            string spec = reader.GetString(reader.GetOrdinal("Species"));
                            shelterItems.Add(new SelectListItem
                            {
                                Value = sid.ToString(),
                                Text = $"# {sid} - Tür: {spec}"
                            });
                        }
                    }
                }
                ViewBag.ShelterList = new SelectList(shelterItems, "Value", "Text", model.ShelterId);

                ViewBag.SexList = new SelectList(
                    new[]
                    {
                        new { Value = "M", Text = "Erkek" },
                        new { Value = "F", Text = "Kadın" }
                    },
                    "Value", "Text", model.Sex
                );

                var caretakers = new List<Caretaker>();
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            c.CaretakerId,
                            c.Name,
                            c.Surname,
                            c.Sex,
                            c.Age,
                            c.TelNumber,
                            c.Address,
                            c.Species,
                            c.ShelterId,
                            c.AnimalCount,
                            s.Id AS Shelter_Id,
                            s.Species AS Shelter_Species
                        FROM Caretaker c
                        LEFT JOIN Shelter s ON c.ShelterId = s.Id
                    ";
                    using (var cmd = new SqlCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var ct = new Caretaker
                            {
                                CaretakerId = reader.GetInt32(reader.GetOrdinal("CaretakerId")),
                                Name = reader.GetString(reader.GetOrdinal("Name")),
                                Surname = reader.GetString(reader.GetOrdinal("Surname")),
                                Sex = reader.GetString(reader.GetOrdinal("Sex")),
                                Age = reader.GetInt32(reader.GetOrdinal("Age")),
                                TelNumber = reader.GetString(reader.GetOrdinal("TelNumber")),
                                Address = reader.GetString(reader.GetOrdinal("Address")),
                                Species = reader.GetString(reader.GetOrdinal("Species")),
                                ShelterId = reader.IsDBNull(reader.GetOrdinal("ShelterId"))
                                            ? (int?)null
                                            : reader.GetInt32(reader.GetOrdinal("ShelterId")),
                                AnimalCount = reader.GetInt32(reader.GetOrdinal("AnimalCount"))
                            };
                            if (!reader.IsDBNull(reader.GetOrdinal("Shelter_Id")))
                            {
                                ct.Shelter = new Shelter
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Shelter_Id")),
                                    Species = reader.GetString(reader.GetOrdinal("Shelter_Species"))
                                };
                            }
                            caretakers.Add(ct);
                        }
                    }
                }

                var vmInvalid = Tuple.Create<IEnumerable<Caretaker>, Caretaker>(caretakers, model);
                return View("Index", vmInvalid);
            }

            if (model.ShelterId.HasValue)
            {
                int totalAnimals = 0;
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sqlSum = "SELECT SUM(Number) FROM Animals WHERE ShelterId = @sid";
                    using (var cmd = new SqlCommand(sqlSum, conn))
                    {
                        cmd.Parameters.AddWithValue("@sid", model.ShelterId.Value);
                        var result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                            totalAnimals = Convert.ToInt32(result);
                    }
                }
                model.AnimalCount = totalAnimals;
            }
            else
            {
                model.AnimalCount = 0;
            }

            if (model.CaretakerId == 0)
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sqlInsert = @"
                        INSERT INTO Caretaker
                            (Name, Surname, Sex, Age, TelNumber, Address, Species, ShelterId, AnimalCount)
                        VALUES
                            (@Name, @Surname, @Sex, @Age, @TelNumber, @Address, @Species, @ShelterId, @AnimalCount)";
                    using (var cmd = new SqlCommand(sqlInsert, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", model.Name);
                        cmd.Parameters.AddWithValue("@Surname", model.Surname);
                        cmd.Parameters.AddWithValue("@Sex", model.Sex);
                        cmd.Parameters.AddWithValue("@Age", model.Age);
                        cmd.Parameters.AddWithValue("@TelNumber", model.TelNumber);
                        cmd.Parameters.AddWithValue("@Address", model.Address);
                        cmd.Parameters.AddWithValue("@Species", model.Species);
                        cmd.Parameters.Add("@ShelterId", SqlDbType.Int).Value =
                            model.ShelterId.HasValue ? (object)model.ShelterId.Value : DBNull.Value;
                        cmd.Parameters.AddWithValue("@AnimalCount", model.AnimalCount);

                        cmd.ExecuteNonQuery();
                    }
                }
            }
            else
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sqlUpdate = @"
                        UPDATE Caretaker
                        SET
                            Name        = @Name,
                            Surname     = @Surname,
                            Sex         = @Sex,
                            Age         = @Age,
                            TelNumber   = @TelNumber,
                            Address     = @Address,
                            Species     = @Species,
                            ShelterId   = @ShelterId,
                            AnimalCount = @AnimalCount
                        WHERE CaretakerId = @CaretakerId";
                    using (var cmd = new SqlCommand(sqlUpdate, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", model.Name);
                        cmd.Parameters.AddWithValue("@Surname", model.Surname);
                        cmd.Parameters.AddWithValue("@Sex", model.Sex);
                        cmd.Parameters.AddWithValue("@Age", model.Age);
                        cmd.Parameters.AddWithValue("@TelNumber", model.TelNumber);
                        cmd.Parameters.AddWithValue("@Address", model.Address);
                        cmd.Parameters.AddWithValue("@Species", model.Species);
                        cmd.Parameters.Add("@ShelterId", SqlDbType.Int).Value =
                            model.ShelterId.HasValue ? (object)model.ShelterId.Value : DBNull.Value;
                        cmd.Parameters.AddWithValue("@AnimalCount", model.AnimalCount);
                        cmd.Parameters.AddWithValue("@CaretakerId", model.CaretakerId);

                        cmd.ExecuteNonQuery();
                    }
                }
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            if (Session["Statü"] == null || Convert.ToInt32(Session["Statü"]) != 1)
                return RedirectToAction("Login");

            using (var conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sqlDelete = "DELETE FROM Caretaker WHERE CaretakerId = @id";
                using (var cmd = new SqlCommand(sqlDelete, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }

            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }
}
