using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace projeson.Models.ViewModels
{
        public class AnimalViewModel
        {
        public string Species { get; set; }
        public int Number { get; set; }
        public string PhotoBase64 { get; set; }
        public string Description { get; set; }
        }
    }
