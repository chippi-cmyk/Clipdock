# Clipdock

Save public YouTube videos, Shorts and TikToks as MP4 video or MP3 and M4A audio. Clipdock runs on Windows 10 and 11 (x64). Its iPhone web app connects to your Windows PC over home Wi-Fi.

**[Download Clipdock.exe for Windows](https://github.com/chippi-cmyk/Clipdock/releases/download/v1.0.0/Clipdock.exe)** · [Read the tutorial](https://clipdock-saves-73.alivelotus2048.chatgpt.site/tutorial.html) · [Visit the website](https://clipdock-saves-73.alivelotus2048.chatgpt.site/)

No extraction, installer or sign-in is required. Only download videos you own or have permission to save.

## Start on Windows

1. Download **Clipdock.exe** using the link above.
2. In File Explorer, open **Downloads** and double-click **Clipdock.exe**. The app opens in an Edge window or your default browser.
3. In YouTube or TikTok, use **Share** and **Copy link** on a single video.
4. Paste the link into **Video link**. Choose **Video** or **Audio only**, then select a quality.
5. Click **Download MP4**, **Download MP3** or **Download M4A**. When the job is ready, select **Save file** in **Recent downloads** to keep a copy.

The app is unsigned. The first job fetches about 187 MB of media tools from their GitHub releases. Clipdock checks the files against pinned SHA-256 digests before using them. Allow about 1 GB of setup space plus room for your downloads.

## Pick a format

| Goal | Format | Suggested settings |
| --- | --- | --- |
| A small video | MP4 | 720p, 128 kbps audio |
| Full HD playback | MP4 | 1080p, 192 kbps audio |
| A higher-resolution source | MP4 | Up to 2160p, 256 kbps audio |
| Speech | MP3 | 96 or 128 kbps |
| Music | M4A or MP3 | 192 to 320 kbps |

The video setting caps the shorter side of the picture. The audio setting is a target bitrate. Neither setting can add detail missing from the source. Clipdock skips TikTok formats flagged as watermarked. Marks embedded in the image may remain.

## Connect an iPhone

1. Keep Clipdock running on the PC and connect both devices to the same trusted home network.
2. Select **Connect iPhone** and **Show QR code** on the PC. If Windows asks about network access, allow private networks only.
3. Scan the code with the iPhone camera and open the link in Safari. To keep a shortcut, tap **Share**, **Add to Home Screen**, then **Add**.
4. Start your download on the iPhone. Choose **Save file** and check **Downloads** in **Files**. For an MP4, open it in Files and use **Share** and **Save Video** to add it to Photos.

The iPhone version needs the PC to stay awake. Enable sharing after each restart. The link uses unencrypted local HTTP. Keep the QR code private. Anyone on the same network with the link can submit jobs. Use **Stop sharing and revoke this link** to disable access.

## Troubleshooting

- **Can’t find a file?** Select **Save file** on the same device that requested the download. Temporary files on the PC expire after four hours or at app exit.
- **The video won’t download?** Try a fresh link for one public video. Playlists, sign-in-only videos and live streams are unsupported. Some platforms can restrict downloads. Individual source streams have a 2 GB limit.
- **The phone won’t connect?** Check that sharing is on, both devices use the same home network and the PC is awake. Scan a new code if the PC’s address has changed.
- **Closed the window?** Double-click the Clipdock icon in the Windows notification area. To quit, right-click it and select **Exit Clipdock**.
- **Want to uninstall?** Exit Clipdock and remove `Clipdock.exe` and `%LOCALAPPDATA%\Clipdock`. Copies you saved elsewhere remain on your device.

The [optional ZIP](https://github.com/chippi-cmyk/Clipdock/releases/download/v1.0.0/Clipdock-Windows.zip) also includes an offline tutorial.

## Build from source

On a Windows x64 PC with .NET Framework 4.8 and the Framework C# compiler, open PowerShell in the repository folder and run

```powershell
.\src\Build.ps1
```

The resulting `src\Clipdock.exe` embeds the client interface, QR generator, icons and fonts. The app does not require npm. The Windows server and pairing logic are in [Server.cs](src/Server.cs). The download engine, format selection and pinned tool hashes are in [Engine.cs](src/Engine.cs).

## Code signing policy

The current 1.0.0 download is unsigned. See the [code signing policy](CODE_SIGNING.md) and [privacy policy](PRIVACY.md).

## License

Clipdock’s original code is available under the [MIT license](LICENSE). Third-party tools, fonts and other bundled components retain their own licenses. See [third-party notices](THIRD-PARTY-NOTICES.txt).
