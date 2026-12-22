using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;

static class Setup
{
    [STAThread]
    static int Main(string[] args)
    {
        string self = Assembly.GetExecutingAssembly().Location;

        bool silent = false;
        foreach (string a in args)
        {
            if (a == "/S" || a == "/s" || a == "-s" || a == "/silent")
            {
                silent = true;
                break;
            }
        }

        if (!silent)
        {
            DialogResult dr = MessageBox.Show(
                "This will install Arabic Compiler G11 for the current user.\nNo admin rights needed.\n\nسيتم تثبيت المترجم العربي (المجموعة G11) للمستخدم الحالي بدون صلاحيات المدير.\nمتابعة؟",
                "Arabic Compiler G11 - Setup",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button1);

            if (dr != DialogResult.Yes)
                return 0;
        }

        try
        {
            Log("start silent=" + silent);
            // قراءة إزاحة بداية الـ ZIP الملحق بنهاية هذا الملف (آخر 8 بايت)
            long zipOffset;
            using (FileStream fs = new FileStream(self, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (fs.Length < 8)
                    throw new InvalidDataException("Setup package is corrupted (too small).");
                fs.Seek(-8, SeekOrigin.End);
                byte[] footer = new byte[8];
                int read = fs.Read(footer, 0, 8);
                if (read != 8)
                    throw new InvalidDataException("Setup package is corrupted (bad footer).");
                zipOffset = BitConverter.ToInt64(footer, 0);
                if (zipOffset <= 0 || zipOffset >= fs.Length - 8)
                    throw new InvalidDataException("Setup package is corrupted (bad offset).");
            }

            string tmp = Path.Combine(Path.GetTempPath(),
                "ArabCompSetup_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(tmp);

            string zipPath = Path.Combine(tmp, "payload.zip");
            using (FileStream fs = new FileStream(self, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (FileStream outFs = new FileStream(zipPath, FileMode.Create, FileAccess.Write))
            {
                fs.Seek(zipOffset, SeekOrigin.Begin);
                fs.CopyTo(outFs);
            }

            string dir = Path.Combine(tmp, "payload");
            Log("extracting to " + dir);
            ZipFile.ExtractToDirectory(zipPath, dir);
            try { File.Delete(zipPath); } catch { }
            Log("extracted");

            string installer = Path.Combine(dir, "Install.bat");
            if (!File.Exists(installer))
                throw new FileNotFoundException("Install.bat not found in package.");

            ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/d /c Install.bat");
            psi.WorkingDirectory = dir;
            psi.UseShellExecute = false;
            psi.RedirectStandardInput = true;
            if (silent)
                psi.EnvironmentVariables["ARBCOMP_SILENT"] = "1";
            Process p = Process.Start(psi);
            Log("install.bat started");
            p.StandardInput.Close();
            p.WaitForExit();
            int code = p.ExitCode;
            Log("install.bat exit=" + code);

            try { Directory.Delete(tmp, true); } catch { }

            string installTarget = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Programs\ArabicCompilerG11");
            if (!silent)
            {
                if (code == 0)
                {
                    MessageBox.Show(
                        "Installed successfully to:\n" + installTarget + "\n\nتم التثبيت بنجاح!",
                        "Arabic Compiler G11 - Setup",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(
                        "Installation reported an error (code " + code + ").\nفشل التثبيت.",
                        "Arabic Compiler G11 - Setup",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            return code;
        }
        catch (Exception ex)
        {
            Log("FATAL: " + ex);
            if (!silent)
            {
                MessageBox.Show("Setup failed:\n" + ex.Message,
                    "Arabic Compiler G11 - Setup",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return 1;
        }
    }

    static void Log(string msg)
    {
        try
        {
            File.AppendAllText(
                Path.Combine(Path.GetTempPath(), "ArabSetup.log"),
                DateTime.Now.ToString("HH:mm:ss") + " " + msg + "\r\n");
        }
        catch { }
    }
}
