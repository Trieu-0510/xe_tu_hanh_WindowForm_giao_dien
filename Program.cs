/*===========================
  Khởi chạy giao diện Windows Forms trên luồng STA
=============================*/
using System;
using System.Windows.Forms;
using XeTuHanh4WD_Nhom12;

namespace XETUHANHNHOM12
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }
    }
}