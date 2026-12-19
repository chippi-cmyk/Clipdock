CLIPDOCK 1.0   |   Windows 10 and 11, x64

Run Clipdock.exe from a folder you want to keep. This is a portable, unsigned
app. It uses .NET Framework 4.8 and opens in a Microsoft Edge app window
or your default browser. It does not need a developer account or an API key.

Your first download fetches about 187 MB of media tools from GitHub.
Allow around 1 GB of free space for setup, plus space for your media.
The app checks the pinned SHA-256 hashes before using the tools. Versions,
licenses and upstream links are listed in licenses.txt.

SAVE A VIDEO OR AUDIO FILE
1. Copy the public link for a YouTube video, Short or TikTok video that
   you own or have permission to download. Paste it in Video link.
2. Select Video for MP4, or Audio only for MP3 or M4A. Choose quality.
3. Select Download, wait for conversion, then choose Save file.
   The browser saves a copy on the device that requested the file.

Video quality is a ceiling on the shorter side of the picture. The audio
bitrate is an encoding target. Higher settings can't add missing detail.
Clipdock skips TikTok download formats and streams flagged as watermarked.
Watermarks embedded in the picture may remain. Live videos, playlists,
private or sign-in-only videos and protected streams are unsupported.
Inputs over 2 GB per source stream may fail. Platforms may limit downloads
or change compatibility over time. Jobs time out after 90 minutes per tool.

USE AN IPHONE
1. Put your iPhone on the same trusted home network as your PC.
2. In Clipdock on Windows, select Connect iPhone, then Show QR code.
   If a Windows firewall prompt appears, use private networks only.
3. Scan the QR code with your iPhone Camera. Open the link in Safari.
   To keep an icon, tap Share, Add to Home Screen, then Add. If you see
   Open as Web App, you can turn it on.
4. Paste a link on your iPhone and use Save file. Find it in Files, under
   Downloads. To copy an MP4 to Photos, use Share, then Save Video in Files.

The iPhone version is a web app. Clipdock on your PC must be running and
sharing must be enabled. It won't work over cellular away from your PC.
Sharing is off at startup. Enable it again when you want to use your saved
link. Scan again if your PC's address changes or you revoke the link.
If Safari can't connect, check that both devices are on your home network
rather than guest Wi-Fi. If you see an address selector, try another
address. Avoid public Wi-Fi. Traffic on this local link is unencrypted.
Treat the QR code as private. Anyone on the network who has the link can
submit jobs. Stop sharing and revoke this link from the pairing dialog.

CLOSE OR REMOVE
Closing the window keeps the app running. Double-click Clipdock in the
Windows notification area to reopen it. Right-click it and select Exit
Clipdock to quit. Temporary files on the PC expire after four hours or at
exit. Clear finished removes temporary copies. Files you explicitly saved
remain on your device. Settings and tools live in %LOCALAPPDATA%\Clipdock.
To uninstall, exit Clipdock and remove that folder and Clipdock.exe.

SOURCE BUILD
The separate source archive includes Build.ps1. Run it from Windows
PowerShell on Windows x64 with the .NET Framework compiler installed.
It embeds the scripts, fonts and other assets into a single Clipdock.exe.
No npm install is required. Review Engine.cs for pinned upstream versions.
