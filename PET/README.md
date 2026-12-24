# PET

PET is a .NET 10 Windows desktop toolbar for launching applications under
another account or requesting administrator rights. It docks at the top
of the primary display. The PET menu restores defaults or closes the bar.

## Using PET

* Select **Sign in** to validate an account without opening an application.
  Enter `DOMAIN\user`, `user@domain` or `.\user` for a local account.
  A bare username uses the supplied domain or your current Windows domain.
  PET displays the account name after success. Selecting the name starts
  a new sign-in and forgets the previous account, even if you cancel.
* Click an application to use its default action. The arrow beside it
  offers both launch modes, Edit and Remove. **+ Add** lets you choose
  an executable, label, optional arguments and default action.
* **Run as another user** uses the alternate account. PET asks for an
  account if needed. Windows checks interactive sign-in rights on this
  PC with [LogonUserW](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-logonuserw).
  Sign-in does not guarantee that an application can run or that an
  account has administrator rights. Domain policy and cached sign-in
  can affect the result. A failed sign-in can count toward account lockout.
* **Run as administrator** uses the Windows [runas verb](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shellexecutew).
  Windows handles any UAC prompt independently of the PET account.
* **Forget** releases the saved account for future launches. Launched
  applications keep running. PET retains the password in memory until
  you forget it, switch accounts, exit, or Windows rejects the account.
  Prefer a dedicated admin workstation for privileged activities.

Shortcut settings live in `%LOCALAPPDATA%\PET\shortcuts.json`. Arguments
are stored in plain text. Never put credentials in a shortcut. The four
defaults are Command Prompt, Windows PowerShell, a PowerShell remote
session and Edge. Edit any path that differs on your machine.

## Windows build

Use a Windows x64 machine with the .NET 8 SDK. From this folder run
`./Build.ps1` in PowerShell. It builds `bin\Release\net10.0-windows\PET.exe`
and runs the package-free tests in `tests` with simulated logon and launch
results. The application needs the .NET 10 Windows Desktop Runtime.

For packaging, keep the PET and PET-INSTALL folders side by side. Install
the .NET Framework 4.7.2 targeting pack and WiX 4 tooling for WixSharp.
Run `./Build.ps1 -Installer` to produce `..\PET-INSTALL\PET.msi`.