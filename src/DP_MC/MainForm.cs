using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace DpMc;

internal sealed class MainForm : Form
{
    private readonly TextBox minecraft = new() { Dock = DockStyle.Fill, Text = Pack.MinecraftDirectory };
    private readonly TextBox java = new() { Dock = DockStyle.Fill };
    private readonly TextBox launcher = new() { Dock = DockStyle.Fill };
    private readonly NumericUpDown memory = new() { Minimum = 1024, Maximum = 16384, Increment = 512, Value = 4096, Width = 100 };
    private readonly TextBox log = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, ReadOnly = true, Dock = DockStyle.Fill };
    private readonly Button install = new() { Text = "Установить / проверить моды", AutoSize = true };
    private readonly Button play = new() { Text = "Открыть Minecraft", AutoSize = true };
    private readonly Button cancel = new() { Text = "Отмена", AutoSize = true, Enabled = false };
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromMinutes(3) };
    private CancellationTokenSource? work;
    private readonly List<Control> lockDuringWork = [];

    public MainForm()
    {
        Text = "DP_MC — Cube World";
        ClientSize = new Size(800, 570);
        MinimumSize = new Size(660, 500);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 3, RowCount = 10 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 142));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
        Controls.Add(layout);
        void Full(Control control, int row)
        {
            layout.Controls.Add(control, 0, row);
            layout.SetColumnSpan(control, 3);
        }
        var header = new Label { Text = "DP_MC  |  Cube World", Font = new Font(Font.FontFamily, 23, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
        Full(header, 0);
        Full(new Label { Text = "Minecraft 1.12.2  •  Forge 14.23.5.2860  •  4 мода", AutoSize = true, Margin = new Padding(0, 0, 0, 12) }, 1);
        AddField(layout, 2, "Папка Minecraft", minecraft, () => ChooseFolder(minecraft));
        AddField(layout, 3, "Java 8 (java.exe)", java, () => ChooseFile(java, "Java|java.exe"));
        AddField(layout, 4, "Лаунчер (необяз.)", launcher, () => ChooseFile(launcher, "Программа|*.exe"));
        layout.Controls.Add(new Label { Text = "Память (МБ)", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 5);
        layout.Controls.Add(memory, 1, 5);
        var actions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true, Margin = new Padding(0, 8, 0, 8) };
        actions.Controls.AddRange([install, play, cancel]);
        Full(actions, 6);
        var links = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        var folder = new Button { Text = "Папка игры", AutoSize = true };
        var download = new Button { Text = "Скачать Minecraft", AutoSize = true };
        var javaDownload = new Button { Text = "Скачать Java 8", AutoSize = true };
        links.Controls.AddRange([folder, download, javaDownload]);
        Full(links, 7);
        Full(new Label { Text = "Первый запуск: лицензионный Minecraft и версия 1.12.2. DP_MC не запрашивает пароль или токен.", AutoSize = true, MaximumSize = new Size(700, 0) }, 8);
        Full(log, 9);
        for (int i = 0; i < 9; i++) layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        lockDuringWork.AddRange([minecraft, java, launcher, memory, install, play]);
        install.Click += async (_, _) => await Prepare();
        play.Click += (_, _) => TryAction(OpenLauncher);
        cancel.Click += (_, _) => work?.Cancel();
        folder.Click += (_, _) => TryAction(() => { Directory.CreateDirectory(Pack.GameDirectory); Open(Pack.GameDirectory); });
        download.Click += (_, _) => TryAction(() => Open("https://www.minecraft.net/download"));
        javaDownload.Click += (_, _) => TryAction(() => Open("https://adoptium.net/temurin/releases/?version=8"));
        FormClosing += (_, e) => { if (work is not null) { work.Cancel(); e.Cancel = true; Write("Отмена операции. После завершения закройте окно."); } };
        string? home = Environment.GetEnvironmentVariable("JAVA_HOME");
        if (home is not null && File.Exists(Path.Combine(home, "bin", "java.exe"))) java.Text = Path.Combine(home, "bin", "java.exe");
        Write("Моды: CubeGlider, CubeMove, Skillful, CWChar. Сборка зафиксирована на версиях 1.0.0.");
        Write("Профиль: " + Pack.GameDirectory);
    }

    private void AddField(TableLayoutPanel layout, int row, string label, TextBox text, Action browse)
    {
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        layout.Controls.Add(text, 1, row);
        var button = new Button { Text = "Обзор…", Dock = DockStyle.Fill, AutoSize = true };
        button.Click += (_, _) => browse();
        layout.Controls.Add(button, 2, row);
        lockDuringWork.Add(button);
    }
    private void ChooseFolder(TextBox target)
    {
        using var dialog = new FolderBrowserDialog();
        if (Directory.Exists(target.Text)) dialog.SelectedPath = target.Text;
        if (dialog.ShowDialog(this) == DialogResult.OK) target.Text = dialog.SelectedPath;
    }
    private void ChooseFile(TextBox target, string filter)
    {
        using var dialog = new OpenFileDialog { Filter = filter, CheckFileExists = true };
        if (dialog.ShowDialog(this) == DialogResult.OK) target.Text = dialog.FileName;
    }
    private void Write(string text) => log.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}");
    private void TryAction(Action action)
    {
        try { action(); } catch (Exception ex) { Write(ex.Message); MessageBox.Show(this, ex.Message, "DP_MC", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
    private static void Open(string value) => Process.Start(new ProcessStartInfo(value) { UseShellExecute = true });
    private static bool LauncherRunning() => Process.GetProcessesByName("MinecraftLauncher").Length > 0 ||
                                             Process.GetProcessesByName("Minecraft").Length > 0;

    private async Task Prepare()
    {
        if (work is not null) return;
        work = new CancellationTokenSource();
        var token = work.Token;
        foreach (var c in lockDuringWork) c.Enabled = false;
        cancel.Enabled = true;
        try
        {
            string mc = Path.GetFullPath(minecraft.Text.Trim());
            string javaExe = Path.GetFullPath(java.Text.Trim());
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(15));
                await Pack.CheckJavaAsync(javaExe, timeout.Token);
            }
            string profiles = Path.Combine(mc, "launcher_profiles.json");
            if (!File.Exists(profiles))
            {
                // Microsoft Store launcher can use a separate profile file.
                profiles = Path.Combine(mc, "launcher_profiles_microsoft_store.json");
            }
            if (!File.Exists(profiles)) throw new InvalidOperationException("Запустите официальный лаунчер и создайте установку Minecraft 1.12.2.");
            if (!File.Exists(Path.Combine(mc, "versions", "1.12.2", "1.12.2.jar")))
                throw new InvalidOperationException("Сначала один раз запустите обычный Minecraft 1.12.2 через официальный лаунчер.");
            if (LauncherRunning()) throw new InvalidOperationException("Закройте Minecraft Launcher перед изменением профиля.");
            string? forge = Pack.FindForge(mc);
            if (forge is null)
            {
                Write("Загрузка официального Forge Installer...");
                string jar = await Pack.DownloadForgeAsync(http, token);
                Write("В окне Forge выберите Install client и папку Minecraft: " + mc);
                var psi = new ProcessStartInfo(javaExe) { UseShellExecute = false };
                psi.ArgumentList.Add("-jar"); psi.ArgumentList.Add(jar);
                using var process = Process.Start(psi) ?? throw new InvalidOperationException("Не удалось запустить Forge Installer");
                await process.WaitForExitAsync(token);
                forge = Pack.FindForge(mc);
                if (forge is null) throw new InvalidOperationException("Forge не найден после завершения установщика. Проверьте выбранную папку.");
            }
            await Pack.InstallModsAsync(http, Pack.ModsDirectory, new Progress<string>(Write), token);
            token.ThrowIfCancellationRequested();
            if (LauncherRunning()) throw new InvalidOperationException("Закройте лаунчер и повторите проверку, чтобы сохранить профиль.");
            Pack.WriteProfile(profiles, forge, Pack.GameDirectory, javaExe, (int)memory.Value);
            Write("Готово. В Minecraft Launcher выберите DP_MC · Cube World 1.12.2 и нажмите «Играть».");
            MessageBox.Show(this, "Профиль и четыре мода готовы. Выберите установку DP_MC · Cube World 1.12.2 в Minecraft Launcher.", "DP_MC");
        }
        catch (OperationCanceledException) { Write("Операция отменена либо истекло время проверки Java."); }
        catch (Exception ex) { Write(ex.Message); MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally
        {
            work.Dispose(); work = null;
            foreach (var c in lockDuringWork) c.Enabled = true;
            cancel.Enabled = false;
        }
    }

    private void OpenLauncher()
    {
        if (!string.IsNullOrWhiteSpace(launcher.Text))
        {
            if (!File.Exists(launcher.Text)) throw new FileNotFoundException("Выбранный лаунчер не найден.");
            Open(launcher.Text);
            return;
        }
        foreach (string path in new[] {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Minecraft Launcher", "MinecraftLauncher.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Minecraft Launcher", "MinecraftLauncher.exe") })
            if (File.Exists(path)) { Open(path); return; }
        // Store installations are discoverable from the Windows Start menu.
        Write("Откройте Minecraft Launcher через меню «Пуск». Для обычной установки можно указать MinecraftLauncher.exe.");
        MessageBox.Show(this, "Откройте Minecraft Launcher из меню «Пуск» и выберите профиль DP_MC.", "DP_MC");
    }
}
