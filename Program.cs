using JYCCDLib;
using Microsoft.Owin.Hosting;
using System;
using System.Configuration;
using System.Windows.Forms;

namespace RemanSpectrometer.Api
{
    class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            StartOptions options = new StartOptions();
            var serverIP = ConfigurationManager.AppSettings["ServerIP"];
            var serverPort = ConfigurationManager.AppSettings["ServerPort"];
            String url = string.Format("http://{0}:{1}", serverIP, serverPort);
            options.Urls.Add(url);
            using (WebApp.Start<Startup>(options))
            {
                Console.WriteLine("server started...");
                Console.WriteLine("Server start:  {0}", url);
                Console.WriteLine("Server PID:  {0}", System.Diagnostics.Process.GetCurrentProcess().Id);
                //Console.WriteLine("Press any key to stop...");
                //Console.ReadLine();

                //Console.WriteLine("Starting GUI...");

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run();
                Console.WriteLine("GUI closed, stopping server...");
            }
        }
    }
}
