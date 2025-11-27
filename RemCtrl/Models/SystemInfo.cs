using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RemCtrl.Models
{
    public class SystemInfo
    {
        public string SystemName { get; set; }
        public string UserName { get; set; }
        public CPUInfo CPU { get; set; }
        public GPUInfo GPU { get; set; }
        public MotherboardInfo Motherboard { get; set; }
        public RAMInfo RAM { get; set; }
        public StorageInfo Storage { get; set; }
        public DateTime Timestamp { get; set; }
    }
}