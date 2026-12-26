using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class Installer
{
    private const string AppName = "DictNewWords";
    private const string ExeName = "DictNewWords.exe";
    private const string UninstallName = "Uninstall DictNewWords.exe";
    private const string RegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\DictNewWords";
    private const int MOVEFILE_DELAY_UNTIL_REBOOT = 4;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool MoveFileEx(string existingFileName, string newFileName, int flags);

    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        if (args.Length > 0 && args[0] == "/uninstall")
        {
            Uninstall();
            return;
        }

        Application.Run(new InstallForm());
    }

    private static string StartMenuShortcut
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk"); }
    }

    private static string DesktopShortcut
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk"); }
    }


    private static void CreateShortcut(string shortcutPath, string targetPath)
    {
        Type shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType == null) throw new InvalidOperationException("Не удалось создать ярлык Windows.");
        object shell = Activator.CreateInstance(shellType);
        object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
        Type shortcutType = shortcut.GetType();
        shortcutType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
        shortcutType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { Path.GetDirectoryName(targetPath) });
        shortcutType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "Консольный словарь новых слов" });
        shortcutType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        Marshal.FinalReleaseComObject(shortcut);
        Marshal.FinalReleaseComObject(shell);
    }

    private static bool ShortcutPointsTo(string shortcutPath, string targetPath)
    {
        if (!File.Exists(shortcutPath)) return false;
        try
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
            string actual = (string)shortcut.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, shortcut, null);
            Marshal.FinalReleaseComObject(shortcut);
            Marshal.FinalReleaseComObject(shell);
            return string.Equals(Path.GetFullPath(actual), Path.GetFullPath(targetPath), StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    internal static void Install(string folder, bool desktopShortcut)
    {
        string destination = Path.GetFullPath(folder);
        string application = Path.Combine(destination, ExeName);
        string uninstaller = Path.Combine(destination, UninstallName);
        if (string.Equals(destination.TrimEnd(Path.DirectorySeparatorChar), Path.GetPathRoot(destination).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Выберите папку, а не корень диска.");

        Directory.CreateDirectory(destination);
        using (Stream payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("DictNewWordsPayload"))
        {
            if (payload == null) throw new InvalidOperationException("В установщике отсутствует файл программы.");
            using (FileStream output = new FileStream(application, FileMode.Create, FileAccess.Write))
                payload.CopyTo(output);
        }

        string currentInstaller = Assembly.GetExecutingAssembly().Location;
        if (!string.Equals(Path.GetFullPath(currentInstaller), Path.GetFullPath(uninstaller), StringComparison.OrdinalIgnoreCase))
            File.Copy(currentInstaller, uninstaller, true);

        CreateShortcut(StartMenuShortcut, application);
        if (desktopShortcut) CreateShortcut(DesktopShortcut, application);
        else if (ShortcutPointsTo(DesktopShortcut, application)) File.Delete(DesktopShortcut);

        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath))
        {
            key.SetValue("DisplayName", AppName);
            key.SetValue("DisplayIcon", application);
            key.SetValue("InstallLocation", destination);
            key.SetValue("Publisher", "DictNewWords");
            key.SetValue("UninstallString", "\"" + uninstaller + "\" /uninstall");
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
    }

    private static void Uninstall()
    {
        string folder = AppDomain.CurrentDomain.BaseDirectory;
        string application = Path.Combine(folder, ExeName);
        string uninstaller = Path.Combine(folder, UninstallName);
        if (!File.Exists(uninstaller)) return;
        if (MessageBox.Show("Удалить DictNewWords с этого компьютера?", AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        try
        {
            if (ShortcutPointsTo(StartMenuShortcut, application)) File.Delete(StartMenuShortcut);
            if (ShortcutPointsTo(DesktopShortcut, application)) File.Delete(DesktopShortcut);
            if (File.Exists(application)) File.Delete(application);
            Registry.CurrentUser.DeleteSubKey(RegistryPath, false);
            MoveFileEx(uninstaller, null, MOVEFILE_DELAY_UNTIL_REBOOT);
            MessageBox.Show("DictNewWords удалён. Файл удаления исчезнет после перезагрузки Windows.", AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception error)
        {
            MessageBox.Show("Не удалось удалить программу: " + error.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private sealed class InstallForm : Form
    {
        private readonly TextBox folderBox;
        private readonly CheckBox desktopBox;
        private readonly Button installButton;

        internal InstallForm()
        {
            Text = "DNWInstaler1.1";
            Width = 520;
            Height = 270;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new System.Drawing.Font("Segoe UI", 10);

            Label title = new Label { Text = "DNWInstaler1.1", Left = 24, Top = 20, Width = 450, Height = 33, Font = new System.Drawing.Font("Segoe UI", 18, System.Drawing.FontStyle.Bold) };
            Label description = new Label { Text = "Консольный словарь новых слов. Всё нужное уже включено.", Left = 24, Top = 60, Width = 460, Height = 25 };
            Label folderLabel = new Label { Text = "Папка установки", Left = 24, Top = 96, Width = 450, Height = 24 };
            folderBox = new TextBox { Left = 24, Top = 121, Width = 378, Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName) };
            Button browse = new Button { Text = "Обзор...", Left = 408, Top = 119, Width = 80, Height = 28 };
            browse.Click += delegate
            {
                using (FolderBrowserDialog dialog = new FolderBrowserDialog { Description = "Выберите папку установки", SelectedPath = folderBox.Text })
                    if (dialog.ShowDialog(this) == DialogResult.OK) folderBox.Text = dialog.SelectedPath;
            };
            desktopBox = new CheckBox { Text = "Создать ярлык на рабочем столе", Left = 24, Top = 160, Width = 350, Height = 27, Checked = true };
            installButton = new Button { Text = "Установить", Left = 368, Top = 191, Width = 120, Height = 31 };
            installButton.Click += InstallClick;
            AcceptButton = installButton;
            Controls.AddRange(new Control[] { title, description, folderLabel, folderBox, browse, desktopBox, installButton });
        }

        private void InstallClick(object sender, EventArgs args)
        {
            installButton.Enabled = false;
            try
            {
                Install(folderBox.Text, desktopBox.Checked);
                MessageBox.Show(this, "DictNewWords установлен. Запустите его через меню Пуск или ярлык на рабочем столе.", AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "Установка не завершена: " + error.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                installButton.Enabled = true;
            }
        }
    }
}

