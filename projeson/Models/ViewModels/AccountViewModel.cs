using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace projeson.Models.ViewModels
{
    public class AccountViewModel
    {
        public int Id { get; set; }

        // Diğer profil alanları (UserName, Email vs.)

        [DataType(DataType.Password)]
        [Display(Name = "Mevcut Şifreniz")]
        public string OldPassword { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Yeni Şifre")]
        [StringLength(50, MinimumLength = 6,
            ErrorMessage = "Şifreniz en az 6 karakter olmalı.")]
        public string NewPassword { get; set; }
    }
}