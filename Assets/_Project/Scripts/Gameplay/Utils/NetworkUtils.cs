using System.Net;
using System.Net.Sockets;

namespace KeepAlive.Gameplay.Utils
{
    public static class NetworkUtils
    {
        public static string GetLocalIPv4()
        {
            string localIP = "127.0.0.1";
            try
            {
                var host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == AddressFamily.InterNetwork)
                    {
                        localIP = ip.ToString();
                        break;
                    }
                }
            }
            catch { /* ∫ˆ¬‘“Ï≥££¨ªÿÕÀµΩ 127.0.0.1 */ }
            return localIP;
        }
    }
}