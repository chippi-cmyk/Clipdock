# Clipdock privacy policy

This policy covers the Windows app and its local iPhone interface. Clipdock requires no account. It has no built-in advertising or analytics service.

## Network access

- When you request a download, the Windows PC contacts the selected platform and its media servers to obtain the video or audio. These services receive the requested media identifier, the PC's public IP address and normal request information.
- When media tools are missing or fail their local integrity check, the PC downloads the specified releases of yt-dlp, Deno and FFmpeg from GitHub during setup. Clipdock verifies their SHA-256 digests before using them.
- Clipdock does not send your video link or downloaded media to the Clipdock distribution website for processing. Visiting the website and downloading the Windows app are separate requests to the hosting providers.

The providers' own policies apply to requests they handle. See [GitHub](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement), [Google and YouTube](https://policies.google.com/privacy), [TikTok](https://www.tiktok.com/legal/privacy-policy) and [OpenAI](https://openai.com/policies/privacy-policy/).

## Local files and sharing

The PC temporarily holds the requested link, title and job details in memory. Temporary media files are stored under `%LOCALAPPDATA%\Clipdock\sessions`. Completed jobs are cleaned up after four hours from their start time, at normal exit or during the next launch. Use **Clear finished** to remove finished jobs. Your browser controls the files you explicitly save, its download history and its local storage. A random browser identifier separates job lists.

Phone sharing is off at startup. When enabled, the local HTTP connection is unencrypted. Requests, media and the pairing URL may be visible on the local network. Use a trusted network and keep the link private. The PC stores a Windows-protected copy of the pairing secret so that a saved shortcut can reconnect after sharing is enabled again. **Stop sharing and revoke this link** disables the listener and removes the saved secret.

To remove the app and cached tools, exit it from the Windows notification area and remove the executable and `%LOCALAPPDATA%\Clipdock`. Remove saved media and browser data separately. Do not post private media links, pairing codes or personal data in public issue reports.
