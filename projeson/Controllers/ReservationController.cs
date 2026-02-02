using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using projeson.Models;
using projeson.Models.ViewModels;

namespace projeson.Controllers
{
    public class ReservationController : Controller
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["Proje2Db"].ConnectionString;
        public ActionResult Index(int? editId, int? uid, int? sid)
        {
            // 1) Yetki kontrolü
            if (Session["Statü"] == null || Convert.ToInt32(Session["Statü"]) != 0)
                return RedirectToAction("Login");

            // 2) Mevcut kullanıcıyı al
            int currentUserId = ((User)Session["CurrentUser"]).Id;

            // 3) Mevcut kullanıcının tüm rezervasyonlarını çek
            var list = new List<ReservationViewModel>();
            using (var conn = new SqlConnection(connectionString))
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT 
                        r.Id, 
                        r.UserId, 
                        u.UserName,
                        r.ShelterId, 
                        s.Species AS ShelterName, 
                        r.VisitorCount, 
                        r.VisitStart, 
                        r.VisitEnd,
                        r.CreatedAt
                    FROM Reservation AS r
                    INNER JOIN [User] AS u ON r.UserId = u.Id
                    INNER JOIN Shelter AS s ON r.ShelterId = s.Id
                    WHERE r.UserId = @UserId
                    ORDER BY r.Id DESC;";

                cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = currentUserId;

                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new ReservationViewModel
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("Id")),
                            UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                            UserName = reader.GetString(reader.GetOrdinal("UserName")),
                            ShelterId = reader.GetInt32(reader.GetOrdinal("ShelterId")),
                            ShelterName = reader.GetString(reader.GetOrdinal("ShelterName")),
                            VisitorCount = reader.GetInt32(reader.GetOrdinal("VisitorCount")),
                            VisitStart = reader.GetTimeSpan(reader.GetOrdinal("VisitStart")),
                            VisitEnd = reader.GetTimeSpan(reader.GetOrdinal("VisitEnd")),
                            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
                        });
                    }
                }
            }

            // 4) Formu dolduracak ViewModel
            var vm = new ReservationViewModel();

            if (editId.HasValue)
            {
                // Düzenleme modu: var olan rezervasyon bilgisini çek
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT 
                            r.Id,
                            r.UserId,
                            u.UserName,
                            r.ShelterId,
                            s.Species AS ShelterName,
                            r.VisitorCount,
                            r.VisitStart,
                            r.VisitEnd,
                            s.VisitT AS ShelterVisitStart,
                            s.VisitEndT AS ShelterVisitEnd
                        FROM Reservation AS r
                        INNER JOIN [User] AS u ON r.UserId = u.Id
                        INNER JOIN Shelter AS s ON r.ShelterId = s.Id
                        WHERE r.Id = @RezId;";

                    cmd.Parameters.Add("@RezId", SqlDbType.Int).Value = editId.Value;

                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            vm.Id = reader.GetInt32(reader.GetOrdinal("Id"));
                            vm.UserId = reader.GetInt32(reader.GetOrdinal("UserId"));
                            vm.UserName = reader.GetString(reader.GetOrdinal("UserName"));
                            vm.ShelterId = reader.GetInt32(reader.GetOrdinal("ShelterId"));
                            vm.ShelterName = reader.GetString(reader.GetOrdinal("ShelterName"));
                            vm.VisitorCount = reader.GetInt32(reader.GetOrdinal("VisitorCount"));
                            vm.VisitStart = reader.GetTimeSpan(reader.GetOrdinal("VisitStart"));
                            vm.VisitEnd = reader.GetTimeSpan(reader.GetOrdinal("VisitEnd"));
                            vm.UserVisitStart = reader.GetTimeSpan(reader.GetOrdinal("VisitStart"));
                            vm.UserVisitEnd = reader.GetTimeSpan(reader.GetOrdinal("VisitEnd"));
                            vm.ShelterVisitStart = reader.GetTimeSpan(reader.GetOrdinal("ShelterVisitStart"));
                            vm.ShelterVisitEnd = reader.GetTimeSpan(reader.GetOrdinal("ShelterVisitEnd"));
                        }
                    }
                }
            }
            else if (uid.HasValue && sid.HasValue)
            {
                // Yeni rezervasyon modu: linkten gelen uid/sid ile kullanıcı ve barınağı çek
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Kullanıcıyı çek
                    using (var cmdUser = conn.CreateCommand())
                    {
                        cmdUser.CommandText = "SELECT UserName FROM [User] WHERE Id = @Uid;";
                        cmdUser.Parameters.Add("@Uid", SqlDbType.Int).Value = uid.Value;

                        var uname = cmdUser.ExecuteScalar() as string;
                        if (!string.IsNullOrEmpty(uname))
                        {
                            vm.UserId = uid.Value;
                            vm.UserName = uname;
                        }
                    }

                    // Barınağı çek
                    using (var cmdShelter = conn.CreateCommand())
                    {
                        cmdShelter.CommandText = @"
                            SELECT 
                                Species AS ShelterName, 
                                VisitT AS ShelterVisitStart, 
                                VisitEndT AS ShelterVisitEnd 
                            FROM Shelter 
                            WHERE Id = @Sid;";
                        cmdShelter.Parameters.Add("@Sid", SqlDbType.Int).Value = sid.Value;

                        using (var reader = cmdShelter.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                vm.ShelterId = sid.Value;
                                vm.ShelterName = reader.GetString(reader.GetOrdinal("ShelterName"));
                                vm.ShelterVisitStart = reader.GetTimeSpan(reader.GetOrdinal("ShelterVisitStart"));
                                vm.ShelterVisitEnd = reader.GetTimeSpan(reader.GetOrdinal("ShelterVisitEnd"));
                            }
                        }
                    }
                }
            }

            // 5) ViewBag için dropdown listeleri hazırlama
            //   - Kullanıcılar
            var usersForDropdown = new List<SelectListItem>();
            using (var conn = new SqlConnection(connectionString))
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT Id, UserName FROM [User] ORDER BY UserName;";
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        usersForDropdown.Add(new SelectListItem
                        {
                            Value = reader.GetInt32(reader.GetOrdinal("Id")).ToString(),
                            Text = reader.GetString(reader.GetOrdinal("UserName")),
                            Selected = (reader.GetInt32(reader.GetOrdinal("Id")) == vm.UserId)
                        });
                    }
                }
            }
            ViewBag.Users = new SelectList(usersForDropdown, "Value", "Text", vm.UserId);

            //   - Barınaklar (Species bazlı)
            var sheltersForDropdown = new List<SelectListItem>();
            using (var conn = new SqlConnection(connectionString))
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT Id, Species FROM Shelter ORDER BY Species;";
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        sheltersForDropdown.Add(new SelectListItem
                        {
                            Value = reader.GetInt32(reader.GetOrdinal("Id")).ToString(),
                            Text = reader.GetString(reader.GetOrdinal("Species")),
                            Selected = (reader.GetInt32(reader.GetOrdinal("Id")) == vm.ShelterId)
                        });
                    }
                }
            }
            ViewBag.ShelterList = new SelectList(sheltersForDropdown, "Value", "Text", vm.ShelterId);

            // 6) View’e Tuple gönder
            return View(Tuple.Create(vm, list));
        }

        // POST: Reservation/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Save([Bind(Prefix = "Item1")] ReservationViewModel vm)
        {
            // Yetki kontrolü
            if (Session["Statü"] == null || Convert.ToInt32(Session["Statü"]) != 0)
                return RedirectToAction("Login");

            // Ziyaret saatlerinin, barınağın çalışma saatleri arasında olup olmadığını kontrol etmek için
            if (vm.UserVisitStart.HasValue && vm.UserVisitEnd.HasValue)
            {
                TimeSpan shelterOpen = TimeSpan.Zero;
                TimeSpan shelterClose = TimeSpan.Zero;

                using (var conn = new SqlConnection(connectionString))
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT VisitT, VisitEndT FROM Shelter WHERE Id = @Sid;";
                    cmd.Parameters.Add("@Sid", SqlDbType.Int).Value = vm.ShelterId;

                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            shelterOpen = reader.GetTimeSpan(reader.GetOrdinal("VisitT"));
                            shelterClose = reader.GetTimeSpan(reader.GetOrdinal("VisitEndT"));
                        }
                    }
                }

                TimeSpan userStart = vm.UserVisitStart.Value;
                TimeSpan userEnd = vm.UserVisitEnd.Value;
                bool valid = false;

                if (shelterOpen <= shelterClose)
                {
                    // Normal aralık (örn. 09:00–17:00)
                    valid = (userStart >= shelterOpen) && (userEnd <= shelterClose);
                }
                else
                {
    
                    bool inLateNight = (userStart >= shelterOpen) && (userEnd <= TimeSpan.FromHours(23).Add(TimeSpan.FromMinutes(59)));
                    // b) Yeni günün sabahında (örneğin 00:30–01:30)
                    bool bothInMorning = (userStart >= TimeSpan.Zero) && (userEnd <= shelterClose);
                    // c) Gece yarısından önce başlayıp yeni güne sarkan (örneğin 23:30–00:30)
                    bool crossesMidnight = (userStart >= shelterOpen) && (userEnd <= shelterClose) && (userEnd < userStart);

                    valid = inLateNight || bothInMorning || crossesMidnight;
                }

                if (!valid)
                {
                    ModelState.AddModelError("Item1.UserVisitStart",
                        $"Ziyaret saatleri barınağın çalışma saatleri arasında olmalıdır: {shelterOpen:hh\\:mm}–{shelterClose:hh\\:mm}");
                }
            }

            // Gerekli alanlar kontrolü
            if (!ModelState.IsValid || vm.UserId == 0 || vm.ShelterId == 0)
            {
                // Hata durumunda yeniden Index’i doldurmak gerek
                var list = new List<ReservationViewModel>();
                using (var conn2 = new SqlConnection(connectionString))
                using (var cmdUser2 = conn2.CreateCommand())
                {
                    cmdUser2.CommandText = "SELECT UserName FROM [User] WHERE Id = @Uid;";
                    cmdUser2.Parameters.Add("@Uid", SqlDbType.Int).Value = vm.UserId;
                    conn2.Open();
                    var uname = cmdUser2.ExecuteScalar() as string;
                    vm.UserName = !string.IsNullOrEmpty(uname) ? uname : vm.UserName;
                    conn2.Close();
                }

                using (var conn3 = new SqlConnection(connectionString))
                using (var cmdShelter2 = conn3.CreateCommand())
                {
                    cmdShelter2.CommandText = @"
        SELECT Species AS ShelterName, VisitT AS ShelterVisitStart, VisitEndT AS ShelterVisitEnd 
        FROM Shelter 
        WHERE Id = @Sid;";
                    cmdShelter2.Parameters.Add("@Sid", SqlDbType.Int).Value = vm.ShelterId;
                    conn3.Open();
                    using (var reader2 = cmdShelter2.ExecuteReader())
                    {
                        if (reader2.Read())
                        {
                            vm.ShelterName = reader2.GetString(reader2.GetOrdinal("ShelterName"));
                            vm.ShelterVisitStart = reader2.GetTimeSpan(reader2.GetOrdinal("ShelterVisitStart"));
                            vm.ShelterVisitEnd = reader2.GetTimeSpan(reader2.GetOrdinal("ShelterVisitEnd"));
                        }
                    }
                    conn3.Close();
                }

                // Dropdownları yeniden doldur
                var usersForDropdown = new List<SelectListItem>();
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT Id, UserName FROM [User] ORDER BY UserName;";
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            usersForDropdown.Add(new SelectListItem
                            {
                                Value = reader.GetInt32(reader.GetOrdinal("Id")).ToString(),
                                Text = reader.GetString(reader.GetOrdinal("UserName")),
                                Selected = (reader.GetInt32(reader.GetOrdinal("Id")) == vm.UserId)
                            });
                        }
                    }
                }
                ViewBag.Users = new SelectList(usersForDropdown, "Value", "Text", vm.UserId);

                var sheltersForDropdown = new List<SelectListItem>();
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT Id, Species FROM Shelter ORDER BY Species;";
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            sheltersForDropdown.Add(new SelectListItem
                            {
                                Value = reader.GetInt32(reader.GetOrdinal("Id")).ToString(),
                                Text = reader.GetString(reader.GetOrdinal("Species")),
                                Selected = (reader.GetInt32(reader.GetOrdinal("Id")) == vm.ShelterId)
                            });
                        }
                    }
                }
                ViewBag.ShelterList = new SelectList(sheltersForDropdown, "Value", "Text", vm.ShelterId);

                return View("Index", Tuple.Create(vm, list));
            }

            // 7) Kayıt ekleme veya güncelleme
            if (vm.Id > 0)
            {
                // Güncelle
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                UPDATE Reservation
                SET 
                    VisitStart   = @VisitStart,
                    VisitEnd     = @VisitEnd,
                    VisitorCount = @VisitorCount
                WHERE Id = @RezId;";

                    cmd.Parameters.Add("@VisitStart", SqlDbType.Time).Value = (object)vm.UserVisitStart.Value;
                    cmd.Parameters.Add("@VisitEnd", SqlDbType.Time).Value = (object)vm.UserVisitEnd.Value;
                    cmd.Parameters.Add("@VisitorCount", SqlDbType.Int).Value = vm.VisitorCount;
                    cmd.Parameters.Add("@RezId", SqlDbType.Int).Value = vm.Id;

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            else
            {
                // Yeni rezervasyon ekle
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                INSERT INTO Reservation 
                    (UserId, ShelterId, VisitStart, VisitEnd, VisitorCount, CreatedAt)
                VALUES 
                    (@UserId, @ShelterId, @VisitStart, @VisitEnd, @VisitorCount, @CreatedAt);";

                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = vm.UserId;
                    cmd.Parameters.Add("@ShelterId", SqlDbType.Int).Value = vm.ShelterId;
                    cmd.Parameters.Add("@VisitStart", SqlDbType.Time).Value = (object)vm.UserVisitStart.Value;
                    cmd.Parameters.Add("@VisitEnd", SqlDbType.Time).Value = (object)vm.UserVisitEnd.Value;
                    cmd.Parameters.Add("@VisitorCount", SqlDbType.Int).Value = vm.VisitorCount;
                    cmd.Parameters.Add("@CreatedAt", SqlDbType.DateTime2).Value = DateTime.Now;

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }

            // 8) Kaydettikten sonra aynı sayfaya redirect et (uid/sid parametreleri ile)
            return RedirectToAction("Index", new { sid = vm.ShelterId, uid = vm.UserId });
        }


        // GET: Reservation/Delete/5
        public ActionResult Delete(int id)
        {
            // Yetki kontrolü
            if (Session["Statü"] == null || Convert.ToInt32(Session["Statü"]) != 0)
                return RedirectToAction("Login");

            int? shelterId = null;
            int? userId = null;

            // Silmeden önce rezervasyonun userId ve shelterId’sini çek
            using (var conn = new SqlConnection(connectionString))
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT UserId, ShelterId FROM Reservation WHERE Id = @RezId;";
                cmd.Parameters.Add("@RezId", SqlDbType.Int).Value = id;

                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        userId = reader.GetInt32(reader.GetOrdinal("UserId"));
                        shelterId = reader.GetInt32(reader.GetOrdinal("ShelterId"));
                    }
                }
            }

            // Silme işlemi
            if (userId.HasValue && shelterId.HasValue)
            {
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "DELETE FROM Reservation WHERE Id = @RezId;";
                    cmd.Parameters.Add("@RezId", SqlDbType.Int).Value = id;

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }

            // Silme sonrası aynı barınak/user parametreleriyle Index’e dön
            return RedirectToAction("Index", new { sid = shelterId, uid = userId });
        }

        protected override void Dispose(bool disposing)
        {
            // IDisposable gerektiren bir nesne olmadığı için burada sadece base.Dispose() çağrılır
            base.Dispose(disposing);
        }
    }
}
