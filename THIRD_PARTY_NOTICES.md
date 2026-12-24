## Optional speech components

Downloaded separately on request. [whisper.cpp v1.8.2](https://github.com/ggml-org/whisper.cpp/tree/v1.8.2) and [Whisper multilingual Tiny](https://huggingface.co/ggerganov/whisper.cpp) use the MIT license. See [runtime license](https://github.com/ggml-org/whisper.cpp/blob/v1.8.2/LICENSE) and [model license](https://github.com/openai/whisper/blob/main/LICENSE). Optional NVIDIA CUDA components are subject to NVIDIA terms. Neither the runtime nor the weights are bundled.

# Dependencies and assets

| Component | Version | Terms and origin |
| --- | --- | --- |
| .NET runtime and Windows Desktop runtime | 10.0.16 win-x64 | MIT and incorporated notices in Dotnet.txt, Desktop.txt and DotnetNotices.txt. Source https://github.com/dotnet/runtime and https://github.com/dotnet/wpf |
| NAudio.Wasapi and NAudio.Core | 2.2.1 | MIT, Mark Heath. See NAudio.txt and https://github.com/naudio/NAudio |
| Microsoft.Windows.SDK.NET.Ref | 10.0.19041.57 | Microsoft Windows SDK terms at https://aka.ms/WinSDKLicenseURL. Microsoft.Windows.SDK.NET.dll and WinRT.Runtime.dll are listed in https://go.microsoft.com/fwlink/?LinkId=524842 for Windows distribution. Copyright Microsoft Corporation. See also CsWinRT.txt. |
| .NET SDK and ILLink.Tasks | 10.0.405 and 10.0.16 | Development tools only, SDK license in the official SDK distribution. |
| Windows fonts and icons | Installed system versions | Segoe UI, Segoe UI Variable and Segoe MDL2 Assets are referenced through Windows. No font files distributed. |

Notices above are in docs in the source tree and notices in the portable archive. The application mark, custom playback paths, lyric study text and perimeter shader are original. Georgia and Cambria fallbacks refer to installed fonts. D3DCompiler is called from Windows during shader development. Both shader resources are built from original project HLSL. The Living Canvas texture is computed locally. Bahnschrift is an additional installed typeface fallback. Album art belongs to its rights holders and comes from the media app or an optional artwork service. Lyrics are user-provided or fetched on demand from LRCLIB. No music, lyrics collection, media screenshots or paid service credentials are packaged. MIT covers original application code. Microsoft redistributables retain their applicable terms.


LRCLIB is an optional external data service. See https://lrclib.net/docs and https://lrclib.net/terms. Lyric and artwork rights remain with their respective owners. The application license does not extend to that content. Developer-only captures use Python, Pillow and a local FFmpeg executable with libx264. Those programs and third-party media are excluded from the portable app and source distribution.

MusicBrainz recording and release metadata is used for matching under [MusicBrainz data licences](https://musicbrainz.org/doc/About/Data_License). [Cover Art Archive](https://coverartarchive.org/) and Internet Archive supply images on demand. Copyright in images stays with the rights holders. No music database, cover images, third-party lyrics, fonts or review media are bundled in the release or source archive. Source documentation uses original procedural cover and audio fixtures in screenshots. No Audius recordings, artist images or downloaded lyrics are included.

Audius is an optional external service. See [API terms](https://audius.co/documents/ApiTerms.pdf) and [privacy policy](https://audius.co/documents/PrivacyPolicy.pdf). Third-party contributors retain their rights. The MIT licence covers original RESONANCE code only.
