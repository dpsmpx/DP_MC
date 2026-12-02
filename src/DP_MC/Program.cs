using System.Threading;
using System.Windows.Forms;
namespace DpMc;
internal static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, "Local\\DP_MC_Launcher", out bool first);
        if (!first) { MessageBox.Show("DP_MC уже запущен."); return; }
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
