using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace projeson.Models.ViewModels
{
    public class ShelterViewModel
    {
        public int Id { get; set; }
        public int Number { get; set; }
        public TimeSpan VisitT { get; set; }
        public TimeSpan VisitEndT { get; set; }
        public List<AnimalViewModel> Animals { get; set; }
    }
}