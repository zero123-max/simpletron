/*
 * Simpletron Simulator (SML)
 * ------------------------------------------------------------
 * Owner : Zerubbabel Mercado and Ronn Harvy Cabili
 * File  : Program.cs - Entry point: shows the start page, then the simulator window.
 * ------------------------------------------------------------
 */

namespace TROYJAN;

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {           
            ApplicationConfiguration.Initialize();
            while (true)
            {
                using var login = new LoginForm();
                if (login.ShowDialog() != DialogResult.OK) return;   // Exit / closed

                var main = new MainForm(login.LoggedInUser);
                Application.Run(main);
                if (!main.LogoutRequested) return;                   // window closed normally
            }
        }
    }