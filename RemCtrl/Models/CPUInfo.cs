using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RemCtrl.Models
{
    public class CPUInfo
    {
        public string Name { get; set; }
        public string Manufacturer { get; set; }
        public int Cores { get; set; }
        public int numerOfLogicalProcessor { get; set; }
        public double MaxClockSpeed { get; set; }
        public int Architecture { get; set; }
    }
}
