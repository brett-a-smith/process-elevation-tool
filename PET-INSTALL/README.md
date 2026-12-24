# PET installer

Keep this directory next to the PET source directory. Build on Windows
with `..\PET\Build.ps1 -Installer`. The installer uses only the four
specified files from the corresponding PET build configuration.

The legacy directory contains the original MSI and generated WiX source
for reference only. They do not contain the updated application.

For building the installer, you need the following dependencies:

dotnet tool install --global wix
wix.exe extension add -g WixToolset.UI.wixext
wix eula accept wix7

Note: The WIX EULA acceptance command will apply to all uses of WIX. Ensure you are compliant with the EULA before running.
