using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Cryptography;

namespace PET;

internal static class WindowsSecurityDialog
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Prompt
    {
        public int Size;
        public IntPtr Owner;
        public string Message;
        public string Caption;
        public IntPtr Banner;
    }

    [DllImport("credui.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int CredUIPromptForWindowsCredentialsW(
        ref Prompt prompt, int error, ref uint package, IntPtr input, uint inputSize,
        out IntPtr buffer, out uint size, IntPtr save, uint flags);

    [DllImport("credui.dll", ExactSpelling = true, SetLastError = true)]
    private static extern unsafe bool CredUnPackAuthenticationBufferW(
        uint flags, IntPtr buffer, uint size, char* name, ref int nameLength,
        char* domain, ref int domainLength, char* password, ref int passwordLength);

    public static unsafe Account? Ask(IntPtr owner, string target)
    {
        var prompt = new Prompt
        {
            Size = Marshal.SizeOf<Prompt>(), Owner = owner, Caption = "PET — Run as another user",
            Message = $"Alternate account for {target}\nUse DOMAIN\\user, user@domain or .\\localuser. PET remembers the account until you forget it or exit."
        };
        uint package = 0;
        const uint generic = 1;
        int result = CredUIPromptForWindowsCredentialsW(ref prompt, 0, ref package, IntPtr.Zero, 0,
            out var packed, out uint size, IntPtr.Zero, generic);
        if (result == 1223) return null;
        if (result != 0) throw new Win32Exception(result);

        const int capacity = 1024;
        char* password = stackalloc char[capacity];
        try
        {
            char* name = stackalloc char[capacity];
            char* domain = stackalloc char[capacity];
            int n = capacity, d = capacity, p = capacity;
            name[0] = domain[0] = password[0] = '\0';
            if (!CredUnPackAuthenticationBufferW(0, packed, size, name, ref n, domain, ref d, password, ref p))
                throw new Win32Exception(Marshal.GetLastWin32Error());

            var identity = Account.Parse(new string(name), new string(domain));
            var secret = new SecureString(password, new ReadOnlySpan<char>(password, capacity).IndexOf('\0'));
            secret.MakeReadOnly();
            return new Account(identity.User, identity.Domain, secret);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(new Span<byte>(password, capacity * sizeof(char)));
            CryptographicOperations.ZeroMemory(new Span<byte>(packed.ToPointer(), checked((int)size)));
            Marshal.FreeCoTaskMem(packed);
        }
    }
}
