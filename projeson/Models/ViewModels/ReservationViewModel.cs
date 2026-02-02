using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace projeson.Models.ViewModels
{
    public class ReservationViewModel
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string ShelterName { get; set; }
        public string UserName { get; set; }
        public int ShelterId { get; set; }
        public TimeSpan? VisitStart { get; set; }
        public TimeSpan? VisitEnd { get; set; }
        public int VisitorCount { get; set; }
        public TimeSpan? ShelterVisitStart { get; set; } // barınağın açılış saati
        public TimeSpan? ShelterVisitEnd { get; set; }

        public DateTime CreatedAt { get; set; }
        
        public TimeSpan? UserVisitStart { get; set; }
        public TimeSpan? UserVisitEnd { get; set; }
    }
}