# Dependencies and assets

| Component | Version | Terms and origin |
| --- | --- | --- |
| .NET runtime and Windows Desktop runtime | 10.0.16 win-x64 | MIT and incorporated notices in Dotnet.txt, Desktop.txt and DotnetNotices.txt. Source https://github.com/dotnet/runtime and https://github.com/dotnet/wpf |
| NAudio.Wasapi and NAudio.Core | 2.2.1 | MIT, Mark Heath. See NAudio.txt and https://github.com/naudio/NAudio |
| Microsoft.Windows.SDK.NET.Ref | 10.0.19041.57 | Microsoft Windows SDK terms at https://aka.ms/WinSDKLicenseURL. Microsoft.Windows.SDK.NET.dll and WinRT.Runtime.dll are listed in https://go.microsoft.com/fwlink/?LinkId=524842 for Windows distribution. Copyright Microsoft Corporation. See also CsWinRT.txt. |
| .NET SDK and ILLink.Tasks | 10.0.405 and 10.0.16 | Development tools only, SDK license in the official SDK distribution. |
| Windows fonts and icons | Installed system versions | Segoe UI, Segoe UI Variable and Segoe MDL2 Assets are referenced through Windows. No font files distributed. |

Notices above are in docs in the source tree and notices in the portable archive. The application mark, custom playback paths, lyric study text and perimeter shader are original. Georgia and Cambria fallbacks refer to installed fonts. D3DCompiler is called from Windows during shader development. The precompiled resource is built from project HLSL. Album art belongs to its rights holders and is supplied by the user's media app. Lyrics are user-provided or fetched on demand from LRCLIB. No music, lyrics collection, media screenshots or paid service credentials are packaged. MIT covers original application code. Microsoft redistributables retain their applicable terms.


LRCLIB is an optional external data service. See https://lrclib.net/docs and https://lrclib.net/terms. Lyric and artwork rights remain with their respective owners. The application license does not extend to that content. Developer-only captures use Python, Pillow and a local FFmpeg executable with libx264. Those programs and third-party media are excluded from the portable app and source distribution.
