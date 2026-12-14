using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;

namespace PinnedWindowTranslator.Desktop;

public sealed class CredentialStore
{
    private const string TargetName = "PinnedWindowTranslator/ApiKey";
    private const uint GenericCredentialType = 1;
    private const uint LocalMachinePersistence = 2;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NativeCredential
    {
        public uint Flags;
        public uint Type;
        public IntPtr TargetName;
        public IntPtr Comment;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist;
        public uint AttributeCount;
        public IntPtr Attributes;
        public IntPtr TargetAlias;
        public IntPtr UserName;
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredWrite(ref NativeCredential userCredential, uint flags);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredRead(string target, uint type, uint flags, out IntPtr credential);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredDelete(string target, uint type, uint flags);

    [DllImport("advapi32.dll")]
    private static extern bool CredFree(IntPtr credential);

    public string? Read()
    {
        if (!CredRead(TargetName, GenericCredentialType, 0, out var credentialPtr))
        {
            return null;
        }

        try
        {
            var native = Marshal.PtrToStructure<NativeCredential>(credentialPtr);
            if (native.CredentialBlob == IntPtr.Zero || native.CredentialBlobSize == 0)
            {
                return null;
            }

            var bytes = new byte[native.CredentialBlobSize];
            Marshal.Copy(native.CredentialBlob, bytes, 0, bytes.Length);
            return Encoding.Unicode.GetString(bytes).TrimEnd('\0');
        }
        finally
        {
            CredFree(credentialPtr);
        }
    }

    public void Save(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            Delete();
            return;
        }

        var target = Marshal.StringToCoTaskMemUni(TargetName);
        var userName = Marshal.StringToCoTaskMemUni(Environment.UserName);
        var bytes = Encoding.Unicode.GetBytes(value + "\0");
        var blob = Marshal.AllocCoTaskMem(bytes.Length);

        try
        {
            Marshal.Copy(bytes, 0, blob, bytes.Length);
            var native = new NativeCredential
            {
                Type = GenericCredentialType,
                TargetName = target,
                CredentialBlob = blob,
                CredentialBlobSize = (uint)bytes.Length,
                Persist = LocalMachinePersistence,
                UserName = userName
            };

            if (!CredWrite(ref native, 0))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "无法保存 API Key 到 Windows Credential Manager。");
            }
        }
        finally
        {
            Marshal.FreeCoTaskMem(target);
            Marshal.FreeCoTaskMem(userName);
            Marshal.FreeCoTaskMem(blob);
        }
    }

    public void Delete() => CredDelete(TargetName, GenericCredentialType, 0);
}
