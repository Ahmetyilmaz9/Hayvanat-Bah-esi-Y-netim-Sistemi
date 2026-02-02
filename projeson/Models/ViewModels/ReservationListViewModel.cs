using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace projeson.Models.ViewModels
{
    public class ReservationListViewModel
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string UserFullName { get; set; }
        public TimeSpan VisitStart { get; set; }
        public TimeSpan VisitEnd { get; set; }
        public DateTime CreatedAt { get; set; }
        public int ShelterId { get; set; }
        public string ShelterName { get; set; }
        public int VisitorCount { get; set; }
    }
}