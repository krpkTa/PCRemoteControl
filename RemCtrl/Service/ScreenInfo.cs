using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace RemCtrl.Service
{
    public class ScreenInfo
    {
        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        private const int SM_CXSCREEN = 0;
        private const int SM_CYSCREEN = 1;

        public static int GetScreenWidth()
        {
            try
            {
                return GetSystemMetrics(SM_CXSCREEN);
            }
            catch
            {
                return 1920; 
            }
        }

        public static int GetScreenHeight()
        {
            try
            {
                return GetSystemMetrics(SM_CYSCREEN);
            }
            catch
            {
                return 1080;
            }
        }
    }
}
