# Process Elevation Tool (PET)

PET is a Windows toolbar for opening applications as another user or requesting administrator rights. It docks at the top of your main display so you can launch tools without switching Windows sessions.

**[Download PET for Windows x64 (MSI)](https://github.com/brett-a-smith/process-elevation-tool/raw/refs/heads/master/RELEASE/PET.msi)**

## Install and open PET

1. Make sure the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) is installed.
2. Run **PET.msi** and follow the installation prompts.
3. Open **PET** from the Windows Start menu.

The toolbar starts with four shortcuts. **Command Prompt**, **PowerShell**, **PS Session** and **Edge** appear on the left. **Sign in** and **Forget** are on the right.

![PET toolbar showing the four default shortcuts and account controls](RELEASE/Images/Image-PET-Toolbar.png)

## Launch an application

Click a shortcut to use its default action. To choose how to launch it this time, click the arrow beside its name. For example, open the **Command Prompt** menu to see both options.

![Command Prompt menu with both launch options, Edit and Remove](RELEASE/Images/Image-PET-Menu-2.png)

| Choose | What happens |
| --- | --- |
| **Run as another user** | PET opens the application under the alternate Windows account. If you haven't signed in yet, PET asks for credentials. |
| **Run as administrator (UAC)** | Windows handles the elevation request and may ask for approval or administrator credentials. You can use this option without signing in to PET. |

## Sign in with another account

To reuse one account across several launches, select **Sign in**. Enter a username such as `DOMAIN\user`, `user@domain` or `.\localuser`, enter the password and select **OK**. The account name replaces **Sign in** on the toolbar.

![Windows Security prompt for the alternate account used by PET shortcuts](RELEASE/Images/Image-Sign-In.png)

PET keeps the password in memory for subsequent launches. Select the account name to switch accounts, or select **Forget** to clear the credentials. Applications you already opened keep running. Exiting PET also clears the credentials.

## Add a shortcut

Select **+ Add** on the toolbar or **PET → Add application…**.

![PET menu with Add application selected](RELEASE/Images/Image-PET-Menu.png)

1. Enter the **Name** you want to see on the toolbar.
2. Select **Browse…** beside **Application** and choose the executable.
3. Leave **Arguments** blank unless the application needs command-line options.
4. Choose the **Default action** for a single click, then select **Save**.

![Add application dialog with fields for the shortcut name, executable, arguments and default action](RELEASE/Images/Image-Add-Application.png)

> **Keep passwords out of Arguments.** PET saves shortcut arguments in plain text.

## Edit or remove a shortcut

Open the arrow beside a shortcut and select **Edit…**. For example, to make Command Prompt request administrator rights every time you click it, change **Default action** to **Run as administrator (UAC)** and select **Save**.

![Edit application dialog showing Command Prompt set to run as another user](RELEASE/Images/Image-Edit-Application.png)

Choose **Remove…** from the shortcut menu to take it off the toolbar. To replace all your shortcuts with the original four, choose **PET → Restore default shortcuts…** and confirm. To close the toolbar, choose **PET → Exit PET**.
