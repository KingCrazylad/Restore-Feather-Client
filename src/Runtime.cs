using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

// A prepared installation already contains the Friends interface.
// Treat it as read-only. Patches are applied only in our own cache.
static class Runtime {
    static string Local(string name) {
        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name);
    }
    public static string Bundle { get { return Local("client26.zip"); } }
    public static string Installed {
        get {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FeatherClassicUpdates", "2141F14C27E31593");
        }
    }
    static string Digest(Stream input) {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "");
    }
    static Stream Resource(string name) {
        return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
    }
    static bool ManagedCheck(string folder) {
        using (var reader = new StreamReader(Resource("prepared"))) {
            int count = 0;
            string line;
            while ((line = reader.ReadLine()) != null) {
                using (var input = File.OpenRead(Path.Combine(folder, line.Substring(65))))
                    if (Digest(input) != line.Substring(0, 64)) return false;
                count++;
            }
            return count == 83;
        }
    }
    public static bool Ready(string folder) {
        if (!Directory.Exists(folder)) return false;
        try {
            string verifier = Local("FeatherVerify.exe");
            if (File.Exists(verifier)) {
                using (var expected = new StreamReader(Resource("verifierHash")))
                using (var file = File.OpenRead(verifier)) {
                    if (Digest(file) == expected.ReadToEnd().Trim()) {
                        var info = new ProcessStartInfo(verifier) {
                            WorkingDirectory = folder, UseShellExecute = false, CreateNoWindow = true
                        };
                        using (var p = Process.Start(info)) {
                            p.WaitForExit();
                            return p.ExitCode == 0;
                        }
                    }
                }
            }
            return ManagedCheck(folder);
        } catch (IOException) { return false; }
          catch (UnauthorizedAccessException) { return false; }
    }
}
