using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;

namespace PET;

internal sealed class Account(string user, string domain, SecureString secret) : IDisposable
{
    public string User { get; private set; } = user;
    public string Domain { get; private set; } = domain;
    public SecureString Secret { get; } = secret;
    public string Display => Domain.Length == 0 ? User : $@"{Domain}\{User}";
    public void Dispose() => Secret.Dispose();

    internal static (string User, string Domain) Parse(string name, string domain)
    {
        name = name.Trim();
        int separator = name.IndexOf('\\');
        if (separator >= 0)
        {
            domain = name[..separator];
            name = name[(separator + 1)..];
        }
        else if (name.Contains('@')) domain = "";
        else if (string.IsNullOrEmpty(domain)) domain = Environment.UserDomainName;
        if (string.IsNullOrWhiteSpace(name) || name.Contains('\\') || separator == 0)
            throw new ArgumentException("Enter a valid Windows username.");
        return (name, domain == "." ? Environment.MachineName : domain);
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
    private static extern bool LogonUserW(string name, string? domain, IntPtr password,
        int logonType, int provider, out SafeAccessTokenHandle token);

    public void Validate()
    {
        const int interactive = 2, defaultProvider = 0;
        IntPtr password = Marshal.SecureStringToGlobalAllocUnicode(Secret);
        try
        {
            bool ok = LogonUserW(User, Domain.Length == 0 ? null : Domain, password,
                interactive, defaultProvider, out var token);
            int error = Marshal.GetLastWin32Error();
            using (token)
            {
                if (!ok) throw new Win32Exception(error);
                // ProcessStartInfo expects separate account and domain fields.
                using var identity = new WindowsIdentity(token.DangerousGetHandle());
                (User, Domain) = Parse(identity.Name, "");
            }
        }
        finally { Marshal.ZeroFreeGlobalAllocUnicode(password); }
    }
}

internal sealed class Launcher : IDisposable
{
    private Account? current;
    public string? Identity => current?.Display;
    public void Forget()
    {
        current?.Dispose();
        current = null;
    }
    public void Dispose() => Forget();

    internal static bool IsAccountError(int code) =>
        code is 86 or 1317 or 1326 or 1327 or 1328 or 1329 or 1330 or 1331 or 1385 or 1793 or 1907 or 1909;

    public bool SignIn(Func<Account?> prompt, Action<Account> validate, Func<Win32Exception, bool> retry)
    {
        Forget();
        while (true)
        {
            var candidate = prompt();
            if (candidate == null) return false;
            try
            {
                validate(candidate);
                current = candidate;
                return true;
            }
            catch (Win32Exception ex)
            {
                candidate.Dispose();
                if (!retry(ex)) return false;
            }
            catch
            {
                candidate.Dispose();
                throw;
            }
        }
    }

    public void Launch(Shortcut app, bool administrator, IntPtr owner, Action<ProcessStartInfo> start)
    {
        var info = new ProcessStartInfo(app.Path, app.Arguments)
        {
            WorkingDirectory = Path.GetDirectoryName(app.Path)!,
            UseShellExecute = administrator
        };
        if (administrator)
        {
            info.Verb = "runas";
            info.ErrorDialogParentHandle = owner;
            start(info);
            return;
        }
        if (current == null) throw new InvalidOperationException("Sign in to use another account.");
        info.UserName = current.User;
        info.Domain = current.Domain;
        info.Password = current.Secret;
        info.LoadUserProfile = true;
        try { start(info); }
        catch (Win32Exception ex) when (IsAccountError(ex.NativeErrorCode))
        {
            Forget();
            throw;
        }
    }
}
