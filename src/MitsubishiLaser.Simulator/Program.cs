using System;
using System.Windows.Forms;
using MitsubishiLaser.Simulator.Forms;

namespace MitsubishiLaser.Simulator
{
    static class Program
    {
        /// <summary>
        /// 應用程式的主要進入點。
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SimulatorMainForm());
        }
    }
}