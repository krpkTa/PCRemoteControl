using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace RemCtrl.Service
{
    public class NetworkService
    {
        public static string GetLocalIPAdress()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if(ip.AddressFamily == AddressFamily.InterNetwork)
                {
                    if(IsPrivateIP(ip))
                        return ip.ToString();
                }
            }
            foreach (var ip in host.AddressList)
            {
                if(ip.AddressFamily == AddressFamily.InterNetwork)
                    return ip.ToString() ;
            }
            return "127.0.0.1";
        }

        private static bool IsPrivateIP(IPAddress ip)
        {
            var bytes = ip.GetAddressBytes();
            switch (bytes[0]) 
            {
                case 10:
                    return true;
                case 172:
                    return bytes[1] >= 16 && bytes[1] <= 31;
                case 192:
                    return bytes[1] == 168;
                default:
                    return false;
            }
        }
    }
}
