using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using projeson.Models;
using System.Data.Entity;
using projeson.Models.ViewModels;
using projeson.Models.Helpers;
using System.IO;
using System.Data.SqlClient;
using System.Configuration;
using System.Data;
using System.Collections.Generic;

namespace projeson.Controllers
{
    public class HomeController : Controller
    {
        private proje2Entities5 db = new proje2Entities5();
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["Proje2Db"].ConnectionString;


        // GET: Home/Login
        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string hashedPassword = SecurityHelper.ComputeSha256Hash(model.Password);

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = @"SELECT TOP 1 Id, UserName, Surname, Email, Password, Status, ProfileImage
                         FROM [User]
                         WHERE Email = @Email AND Password = @Password";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Email", model.Email);
                    cmd.Parameters.AddWithValue("@Password", hashedPassword);

                    conn.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            // Kullanıcı bilgilerini oku
                            var kullanıcı = new User
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                UserName = reader.GetString(reader.GetOrdinal("UserName")),
                                Surname = reader.GetString(reader.GetOrdinal("Surname")),
                                Email = reader.GetString(reader.GetOrdinal("Email")),
                                Password = reader.GetString(reader.GetOrdinal("Password")),
                                Status = reader.GetInt16(reader.GetOrdinal("Status")),
                                ProfileImage = reader.IsDBNull(reader.GetOrdinal("ProfileImage"))
            ? null
            : (byte[])reader["ProfileImage"]
                               
                            };

                            // Session’a kaydet
                            Session["CurrentUser"] = kullanıcı;
                            Session["Statü"] = kullanıcı.Status;

                            // Rol bazlı yönlendirme
                            if (kullanıcı.Status == 1)
                            {
                                return RedirectToAction("ManagerMain", new { id = kullanıcı.Id });
                            }
                            else
                            {
                                return RedirectToAction("UserMain", new { id = kullanıcı.Id });
                            }
                        }
                        else
                        {
                            ModelState.AddModelError("", "E-posta veya şifre hatalı.");
                            return View(model);
                        }
                    }
                }
            }
        }

        // GET: Home/Register
        [HttpGet]
        public ActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 1) E-postanın benzersizliğini kontrol et
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string checkEmailQuery = "SELECT COUNT(*) FROM [User] WHERE Email = @Email";
                using (SqlCommand checkCmd = new SqlCommand(checkEmailQuery, conn))
                {
                    checkCmd.Parameters.AddWithValue("@Email", model.Email);

                    conn.Open();
                    int existingUserCount = (int)checkCmd.ExecuteScalar();
                    conn.Close();

                    if (existingUserCount > 0)
                    {
                        ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi zaten kayıtlı.");
                        return View(model);
                    }
                }

                // 2) Profil resmini byte[] olarak oku
                byte[] imgBytes = null;
                if (model.ProfileImage != null && model.ProfileImage.ContentLength > 0)
                {
                    using (var reader = new BinaryReader(model.ProfileImage.InputStream))
                    {
                        imgBytes = reader.ReadBytes(model.ProfileImage.ContentLength);
                    }
                }

                // 3) Şifreyi hash’le
                string hashedPwd = SecurityHelper.ComputeSha256Hash(model.Password);

                // 4) Kullanıcıyı ekle
                string insertQuery = @"INSERT INTO [User] 
                               (UserName, Surname, Email, Password, Status, ProfileImage)
                               VALUES
                               (@UserName, @Surname, @Email, @Password, @Status, @ProfileImage)";

                using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                {
                    insertCmd.Parameters.AddWithValue("@UserName", model.Name);
                    insertCmd.Parameters.AddWithValue("@Surname", model.Surname);
                    insertCmd.Parameters.AddWithValue("@Email", model.Email);
                    insertCmd.Parameters.AddWithValue("@Password", hashedPwd);
                    insertCmd.Parameters.AddWithValue("@Status", 0); // Varsayılan "üye"
                    if (imgBytes != null)
                    {
                        insertCmd.Parameters.Add("@ProfileImage", SqlDbType.VarBinary).Value = imgBytes;
                    }
                    else
                    {
                        insertCmd.Parameters.Add("@ProfileImage", SqlDbType.VarBinary).Value = DBNull.Value;
                    }

                    conn.Open();
                    insertCmd.ExecuteNonQuery();
                    conn.Close();
                }
            }

            // 5) Kayıt başarılıysa login sayfasına yönlendir
            return RedirectToAction("Login");
        }

        public ActionResult ManagerMain(int id)
        {
            // Yalnızca yönetici
            if (!(Session["Statü"] is short statü && statü == 1))
                return RedirectToAction("Login");


            return View();
        }

        public ActionResult UserMain(int id)
        {
            // 1) Session kontrolü
            if (!(Session["Statü"] is short statü2 && statü2 == 0))
                return RedirectToAction("Login", "Home");

            User user = null;
            var shelters = new List<ShelterViewModel>();

            using (var conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // 2) User bilgilerini çek
                using (var cmd = new SqlCommand("SELECT Id, UserName, Surname, ProfileImage, Status FROM [User] WHERE Id = @Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            if (reader.GetInt16(reader.GetOrdinal("Status")) != 0)
                            {
                                return RedirectToAction("Login", "Home");
                            }

                            user = new User
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                UserName = reader.GetString(reader.GetOrdinal("UserName")),
                                Surname = reader.GetString(reader.GetOrdinal("Surname")),
                                ProfileImage = reader.IsDBNull(reader.GetOrdinal("ProfileImage"))
                                    ? null
                                    : (byte[])reader["ProfileImage"]
                            };
                        }
                        else
                        {
                            return RedirectToAction("Login", "Home");
                        }
                    }
                }

                // 3) Shelter ve Animals verilerini çek
           
                string query = @"
            SELECT s.Id AS ShelterId, s.Number, s.VisitT, s.VisitEndT,
                   a.Id AS AnimalId, a.Species AS AnimalSpecies, a.Number AS AnimalNumber, 
                   a.Description, a.Photo
            FROM Shelter s
            LEFT JOIN Animals a ON s.Id = a.ShelterId
            WHERE s.Number > 0";

                using (var cmd = new SqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    var shelterDict = new Dictionary<int, ShelterViewModel>();

                    while (reader.Read())
                    {
                        int shelterId = reader.GetInt32(reader.GetOrdinal("ShelterId"));

                        if (!shelterDict.ContainsKey(shelterId))
                        {
                            shelterDict[shelterId] = new ShelterViewModel
                            {
                                Id = shelterId,
                                Number = reader.GetInt32(reader.GetOrdinal("Number")),
                                VisitT = reader.GetTimeSpan(reader.GetOrdinal("VisitT")),
                                VisitEndT = reader.GetTimeSpan(reader.GetOrdinal("VisitEndT")),
                                Animals = new List<AnimalViewModel>()
                            };
                        }

                        // Eğer AnimalId NULL değilse ekle
                        if (!reader.IsDBNull(reader.GetOrdinal("AnimalId")))
                        {
                            var animal = new AnimalViewModel
                            {
                                Species = reader.GetString(reader.GetOrdinal("AnimalSpecies")),
                                Number = reader.GetInt32(reader.GetOrdinal("AnimalNumber")),
                                Description = reader.IsDBNull(reader.GetOrdinal("Description"))
                                    ? null
                                    : reader.GetString(reader.GetOrdinal("Description")),
                                PhotoBase64 = !reader.IsDBNull(reader.GetOrdinal("Photo"))
                                    ? $"data:image/png;base64,{Convert.ToBase64String((byte[])reader["Photo"])}"
                                    : Url.Content("~/images/default-animal.png")
                            };

                            shelterDict[shelterId].Animals.Add(animal);
                        }
                    }

                    foreach (var shelter in shelterDict.Values)
                    {
                        shelters.Add(shelter);
                    }
                }
            }

            var vm = new UserMainViewModel
            {
                UserId = user.Id,
                UserName = user.UserName,
                Surname = user.Surname,
                ProfileImageBase64 = user.ProfileImage != null
                    ? $"data:image/png;base64,{Convert.ToBase64String(user.ProfileImage)}"
                    : Url.Content("~/images/default-avatar.png"),
                Shelters = shelters
            };

            return View(vm);
        }


        public ActionResult UserShelters(int id)
        {
            // Sadece üye (statü 0) olanlar girebilsin
            if (!(Session["Statü"] is short statü2 && statü2 == 0))
                return RedirectToAction("Login", "Home");

            UserMainViewModel vm = new UserMainViewModel();
            List<ShelterViewModel> shelterVMs = new List<ShelterViewModel>();

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();

                // 1️⃣ Kullanıcı kontrolü
                string userQuery = @"
            SELECT Id, UserName, Surname, Status, ProfileImage
            FROM [User]
            WHERE Id = @UserId";

                using (SqlCommand cmdUser = new SqlCommand(userQuery, connection))
                {
                    cmdUser.Parameters.AddWithValue("@UserId", id);

                    using (SqlDataReader reader = cmdUser.ExecuteReader())
                    {
                        if (!reader.Read() || Convert.ToInt16(reader["Status"]) != 0)
                        {
                            // Kullanıcı yok veya statüsü 0 değil
                            return RedirectToAction("Login", "Home");
                        }

                        vm.UserId = (int)reader["Id"];
                        vm.UserName = reader["UserName"].ToString();
                        vm.Surname = reader["Surname"].ToString();

                        if (reader["ProfileImage"] != DBNull.Value)
                        {
                            byte[] profileImage = (byte[])reader["ProfileImage"];
                            vm.ProfileImageBase64 = "data:image/png;base64," + Convert.ToBase64String(profileImage);
                        }
                        else
                        {
                            vm.ProfileImageBase64 = Url.Content("~/images/default-avatar.png");
                        }
                    }
                }

                // 2️⃣ Shelterları çek
                string shelterQuery = @"
            SELECT Id, Number, VisitT, VisitEndT
            FROM Shelter
            WHERE Number > 0 AND Id IN (
                SELECT DISTINCT ShelterId
                FROM Animals
            )";

                using (SqlCommand cmdShelter = new SqlCommand(shelterQuery, connection))
                {
                    using (SqlDataReader shelterReader = cmdShelter.ExecuteReader())
                    {
                        while (shelterReader.Read())
                        {
                            var shelter = new ShelterViewModel
                            {
                                Id = (int)shelterReader["Id"],
                                Number = (int)shelterReader["Number"],
                                VisitT = (TimeSpan)shelterReader["VisitT"],
                                VisitEndT = (TimeSpan)shelterReader["VisitEndT"],
                                Animals = new List<AnimalViewModel>()
                            };

                            shelterVMs.Add(shelter);
                        }
                    }
                }

                // 3️⃣ Hayvanları her shelter için çek
                foreach (var shelter in shelterVMs)
                {
                    string animalQuery = @"
                SELECT Species, Number, Description, Photo
                FROM Animals
                WHERE ShelterId = @ShelterId";

                    using (SqlCommand cmdAnimal = new SqlCommand(animalQuery, connection))
                    {
                        cmdAnimal.Parameters.AddWithValue("@ShelterId", shelter.Id);

                        using (SqlDataReader animalReader = cmdAnimal.ExecuteReader())
                        {
                            while (animalReader.Read())
                            {
                                var animal = new AnimalViewModel
                                {
                                    Species = animalReader["Species"].ToString(),
                                    Number = (int)animalReader["Number"],
                                    Description = animalReader["Description"] != DBNull.Value
                                        ? animalReader["Description"].ToString()
                                        : string.Empty,
                                    PhotoBase64 = animalReader["Photo"] != DBNull.Value
                                        ? "data:image/png;base64," + Convert.ToBase64String((byte[])animalReader["Photo"])
                                        : Url.Content("~/images/default-animal.png")
                                };

                                shelter.Animals.Add(animal);
                            }
                        }
                    }
                }
            }

            vm.Shelters = shelterVMs;
            return View(vm);
        }

        public ActionResult ListAllReservations(int? id)
        {
            if (!(Session["Statü"] is short statü2 && statü2 == 1))
                return RedirectToAction("Login", "Home");

            var list = new List<ReservationListViewModel>();

            using (var conn = new SqlConnection(connectionString))
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
    SELECT r.Id,
           r.UserId,
           u.UserName, 
           u.Surname, 
           r.VisitStart, 
           r.VisitEnd, 
           r.CreatedAt,
           r.ShelterId,
           s.Species AS ShelterName,
            r.VisitorCount
    FROM Reservation r
    INNER JOIN [User] u ON r.UserId = u.Id
    INNER JOIN Shelter s ON r.ShelterId = s.Id
    ORDER BY r.CreatedAt DESC;";

                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    int totalVisitorCount = 0;
                    while (reader.Read())
                    {
                        int visitorCount = reader.GetInt32(reader.GetOrdinal("VisitorCount"));
                        totalVisitorCount += visitorCount;

                        list.Add(new ReservationListViewModel
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("Id")),
                            UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                            UserFullName = reader.GetString(reader.GetOrdinal("UserName"))
                                           + " "
                                           + reader.GetString(reader.GetOrdinal("Surname")),
                            VisitStart = reader.GetTimeSpan(reader.GetOrdinal("VisitStart")),
                            VisitEnd = reader.GetTimeSpan(reader.GetOrdinal("VisitEnd")),
                            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
                            ShelterId = reader.GetInt32(reader.GetOrdinal("ShelterId")),
                            ShelterName = reader.GetString(reader.GetOrdinal("ShelterName")),
                            VisitorCount = visitorCount
                        });
                    }
                    ViewBag.TotalVisitorCount = totalVisitorCount;
                }
            }

            return View(list);
        }

        [HttpPost]
        public ActionResult DeleteReservation(int id)
        {
            if (!(Session["Statü"] is short statü2 && statü2 == 1))
                return RedirectToAction("Login", "Home");

            using (var conn = new SqlConnection(connectionString))
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "DELETE FROM Reservation WHERE Id = @id";
                cmd.Parameters.AddWithValue("@id", id);

                conn.Open();
                cmd.ExecuteNonQuery();
            }

            return RedirectToAction("ListAllReservations");
        }

        public ActionResult Rules() {
        return View();
        }


    }
}

