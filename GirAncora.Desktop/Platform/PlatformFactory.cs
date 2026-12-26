using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using GirAncora.Platform;

namespace GirAncora.Desktop.Platform
{
    public static class PlatformFactory
    {
        public static IPlatformServices Create()
        {
            if (OperatingSystem.IsMacOS()) return new MacOS.MacOSPlatformServices();
            if (OperatingSystem.IsLinux()) return new Linux.LinuxPlatformServices();
            throw new PlatformNotSupportedException("GirAncora.Desktop supports Linux and macOS only. Use GirAncora (Windows Forms) on Windows.");
        }

        internal static string RunProcess(string file, string args, int timeoutMs = 3000)
        {
            try
            {
                using var p = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = file,
                        Arguments = args,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };
                if (!p.Start()) return "";
                string output = p.StandardOutput.ReadToEnd();
                p.WaitForExit(timeoutMs);
                return output.Trim();
            }
            catch { return ""; }
        }

        internal static bool CommandExists(string command)
        {
            string res = RunProcess("/usr/bin/env", "which " + command, 1500);
            return !string.IsNullOrWhiteSpace(res);
        }

        internal static string FallbackProtect(string plainText, string scopeKey)
        {
            if (string.IsNullOrEmpty(plainText)) return "";
            byte[] key = SHA256.HashData(Encoding.UTF8.GetBytes(Environment.MachineName + "|" + Environment.UserName + "|" + scopeKey));
            byte[] nonce = RandomNumberGenerator.GetBytes(12);
            byte[] plain = Encoding.UTF8.GetBytes(plainText);
            byte[] cipher = new byte[plain.Length];
            byte[] tag = new byte[16];
            using var aes = new AesGcm(key, 16);
            aes.Encrypt(nonce, plain, cipher, tag);
            byte[] combined = new byte[12 + 16 + cipher.Length];
            Buffer.BlockCopy(nonce, 0, combined, 0, 12);
            Buffer.BlockCopy(tag, 0, combined, 12, 16);
            Buffer.BlockCopy(cipher, 0, combined, 28, cipher.Length);
            return "aes:" + Convert.ToBase64String(combined);
        }

        internal static string FallbackUnprotect(string protectedText, string scopeKey)
        {
            if (string.IsNullOrEmpty(protectedText) || !protectedText.StartsWith("aes:", StringComparison.Ordinal)) return "";
            try
            {
                byte[] combined = Convert.FromBase64String(protectedText[4..]);
                if (combined.Length < 28) return "";
                byte[] key = SHA256.HashData(Encoding.UTF8.GetBytes(Environment.MachineName + "|" + Environment.UserName + "|" + scopeKey));
                byte[] nonce = combined[..12];
                byte[] tag = combined[12..28];
                byte[] cipher = combined[28..];
                byte[] plain = new byte[cipher.Length];
                using var aes = new AesGcm(key, 16);
                aes.Decrypt(nonce, cipher, tag, plain);
                return Encoding.UTF8.GetString(plain);
            }
            catch { return ""; }
        }
    }
}
