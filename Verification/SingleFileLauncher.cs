using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

// The complete Unity distribution is embedded as a resource at build time.
internal static class SingleFileLauncher {
    const string Version = "PAYLOAD_VERSION";
    [STAThread]
    static void Main(string[] args) {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var form = new Form {
            Text = "КубГУ — запуск игры", ClientSize = new Size(440,110),
            StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false
        };
        var label = new Label {
            Text = "Подготовка игры. Первый запуск займёт немного времени…",
            AutoSize = false, Location = new Point(20,18), Size = new Size(400,40)
        };
        form.Controls.Add(label);
        form.Controls.Add(new ProgressBar { Location=new Point(20,70),Size=new Size(400,18),Style=ProgressBarStyle.Marquee });
        form.Shown += async delegate {
            try {
                string executable = await Task.Run(() => Prepare());
                var command = new StringBuilder();
                foreach (string arg in args) { command.Append(Quote(arg)); command.Append(' '); }
                Process.Start(new ProcessStartInfo(executable,command.ToString()) {
                    WorkingDirectory=Path.GetDirectoryName(executable), UseShellExecute=false
                });
            } catch (Exception error) {
                MessageBox.Show("Не удалось запустить игру.\n" + error.Message,
                    "КубГУ",MessageBoxButtons.OK,MessageBoxIcon.Error);
            } finally { form.Close(); }
        };
        Application.Run(form);
    }

    static string Prepare() {
        string cache=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "KubGUCampus","Versions");
        Directory.CreateDirectory(cache);
        string target=Path.Combine(cache,Version);
        string executable=Path.Combine(target,"KubGU_Campus3D.exe");
        using (var mutex=new Mutex(false,"Local\\KubGUCampus-"+Version)) {
            bool owns=false;
            try {
                try { owns=mutex.WaitOne(TimeSpan.FromMinutes(5)); }
                catch (AbandonedMutexException) { owns=true; }
                if (!owns) throw new IOException("Другой запуск ещё подготавливает игру. Повторите запуск через минуту.");
                if (File.Exists(Path.Combine(target,".complete")) && File.Exists(executable) &&
                    File.Exists(Path.Combine(target,"UnityPlayer.dll"))) return executable;
                Directory.CreateDirectory(target);
                string prefix=Path.GetFullPath(target)+Path.DirectorySeparatorChar;
                using (var payload=Assembly.GetExecutingAssembly().GetManifestResourceStream("KubGU.Payload")) {
                    if (payload==null) throw new IOException("В программе отсутствуют игровые данные.");
                    using (var archive=new ZipArchive(payload,ZipArchiveMode.Read)) {
                        foreach (var entry in archive.Entries) {
                            string destination=Path.GetFullPath(Path.Combine(target,entry.FullName));
                            if (!destination.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))
                                throw new IOException("Недопустимый путь в игровых данных.");
                            if (String.IsNullOrEmpty(entry.Name)) { Directory.CreateDirectory(destination); continue; }
                            Directory.CreateDirectory(Path.GetDirectoryName(destination));
                            using (var input=entry.Open())
                            using (var output=File.Create(destination)) input.CopyTo(output);
                        }
                    }
                }
                if (!File.Exists(executable) || !File.Exists(Path.Combine(target,"UnityPlayer.dll")) ||
                    !Directory.Exists(Path.Combine(target,"KubGU_Campus3D_Data")))
                    throw new IOException("Игровые данные распакованы не полностью.");
                File.WriteAllText(Path.Combine(target,".complete"),Version);
                return executable;
            } finally { if (owns) mutex.ReleaseMutex(); }
        }
    }

    // Quote exactly according to Windows command-line rules, including trailing backslashes.
    static string Quote(string value) {
        var result=new StringBuilder("\"");
        int slashes=0;
        foreach(char character in value) {
            if(character=='\\') { slashes++; continue; }
            result.Append('\\',character=='\"'?slashes*2+1:slashes);
            result.Append(character); slashes=0;
        }
        result.Append('\\',slashes*2); result.Append('\"');
        return result.ToString();
    }
}
