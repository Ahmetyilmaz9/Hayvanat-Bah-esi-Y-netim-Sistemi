using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using projeson.Models;
using projeson.Models.Helpers;

namespace YourApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["Proje2Db"].ConnectionString;

        // GET: /Account/Index/5
        [HttpGet]
        public ActionResult Index(int id)
        {
            User user = null;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = "SELECT * FROM [User] WHERE Id = @Id";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            user = new User
                            {
                                Id = (int)reader["Id"],
                                UserName = reader["UserName"].ToString(),
                                Surname = reader["Surname"].ToString(),
                                Email = reader["Email"].ToString(),
                                Password = reader["Password"].ToString(),
                                Status = Convert.ToInt16(reader["Status"]),
                                ProfileImage = reader["ProfileImage"] == DBNull.Value ? null : (byte[])reader["ProfileImage"]
                            };
                        }
                    }
                }
            }

            if (user == null)
                return HttpNotFound();

            return View(user);
        }

        // POST: /Account/Index
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(User model, string submitButton, string OldPassword)
        {
            Debug.WriteLine("POST Index çağrıldı. submitButton = " + submitButton);
            foreach (string key in Request.Form.Keys)
            {
                Debug.WriteLine($"FormKey: {key} = {Request.Form[key]}");
            }

            if (submitButton == "Save")
            {
                if (!ModelState.IsValid)
                {
                    Debug.WriteLine("ModelState geçerli değil:");
                    foreach (var k in ModelState.Keys)
                    {
                        if (ModelState[k].Errors.Any())
                        {
                            Debug.WriteLine($" - {k}: {ModelState[k].Errors[0].ErrorMessage}");
                        }
                    }
                    return View(model);
                }

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // 1️⃣ Kullanıcıyı kontrol et
                    User userInDb = null;
                    using (SqlCommand cmd = new SqlCommand("SELECT * FROM [User] WHERE Id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", model.Id);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                userInDb = new User
                                {
                                    Id = (int)reader["Id"],
                                    UserName = reader["UserName"].ToString(),
                                    Surname = reader["Surname"].ToString(),
                                    Email = reader["Email"].ToString(),
                                    Password = reader["Password"].ToString(),
                                    Status = Convert.ToInt16(reader["Status"]),
                                    ProfileImage = reader["ProfileImage"] == DBNull.Value ? null : (byte[])reader["ProfileImage"]
                                };
                            }
                        }
                    }

                    if (userInDb == null)
                        return HttpNotFound();

                    // 2️⃣ Şifre kontrolü ve hash
                    string newPasswordHash = userInDb.Password;
                    if (!string.IsNullOrEmpty(model.Password))
                    {
                        Debug.WriteLine("Yeni şifre girilmiş: " + model.Password);

                        if (!string.IsNullOrEmpty(OldPassword))
                        {
                            Debug.WriteLine("Eski Şifre girilmiş: " + OldPassword);
                            bool isOldValid = SecurityHelper.VerifySha256Hash(OldPassword, userInDb.Password);
                            Debug.WriteLine("Eski şifre doğrulama sonucu: " + isOldValid);
                            if (!isOldValid)
                            {
                                ModelState.AddModelError("", "Eski şifreniz yanlış.");
                                return View(model);
                            }
                        }

                        newPasswordHash = SecurityHelper.ComputeSha256Hash(model.Password);
                        Debug.WriteLine("Yeni şifre hash’lenmiş: " + newPasswordHash);
                    }

                    // 3️⃣ Profil fotoğrafı
                    byte[] profileImageBytes = userInDb.ProfileImage;
                    var file = Request.Files["profileImageUpload"];
                    if (file != null && file.ContentLength > 0)
                    {
                        using (var binary = new System.IO.BinaryReader(file.InputStream))
                        {
                            profileImageBytes = binary.ReadBytes(file.ContentLength);
                        }
                        Debug.WriteLine("Profil resmi yüklendi, byte length = " + profileImageBytes.Length);
                    }

                    // 4️⃣ Güncelleme sorgusu
                    string updateQuery = @"
                        UPDATE [User]
                        SET UserName = @UserName,
                            Surname = @Surname,
                            Email = @Email,
                            Password = @Password,
                            Status = @Status,
                            ProfileImage = @ProfileImage
                        WHERE Id = @Id";

                    using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
                    {
                        updateCmd.Parameters.AddWithValue("@UserName", model.UserName);
                        updateCmd.Parameters.AddWithValue("@Surname", model.Surname);
                        updateCmd.Parameters.AddWithValue("@Email", model.Email);
                        updateCmd.Parameters.AddWithValue("@Password", newPasswordHash);
                        updateCmd.Parameters.AddWithValue("@Status", model.Status);
                        updateCmd.Parameters.AddWithValue("@ProfileImage", (object)profileImageBytes ?? DBNull.Value);
                        updateCmd.Parameters.AddWithValue("@Id", model.Id);

                        int rowsAffected = updateCmd.ExecuteNonQuery();
                        Debug.WriteLine($"Güncelleme sonucu: {rowsAffected} satır etkilendi.");
                    }
                }

                ViewBag.Message = "Bilgileriniz başarıyla güncellendi.";
                return View(model);
            }
            else if (submitButton == "Delete")
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string deleteQuery = "DELETE FROM [User] WHERE Id = @Id";
                    using (SqlCommand cmd = new SqlCommand(deleteQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", model.Id);
                        int rowsDeleted = cmd.ExecuteNonQuery();
                        Debug.WriteLine($"Silinen satır sayısı: {rowsDeleted}");
                    }
                }

                return RedirectToAction("Login", "Home");
            }

            return View(model);
        }

        public ActionResult Deleted()
        {
            return View();
        }
    }
}
