using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace projeson.Models.ViewModels
{
    public class UserMainViewModel
    {
        public int UserId { get; set; }
        public string UserName { get; set; }
        public string Surname { get; set; }
        public string ProfileImageBase64 { get; set; }
        public IEnumerable<ShelterViewModel> Shelters { get; set; }
    }
}