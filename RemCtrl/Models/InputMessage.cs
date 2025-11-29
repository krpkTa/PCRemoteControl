using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RemCtrl.Models
{
    public class InputMessage
    {
        public string Type { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }
}
