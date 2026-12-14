# ZanBoost

A minimal Windows volume booster with a single slider. Push your system volume past 100%, up to 500%.

**Version 1.0**

---

## How it works

Windows has no built-in way to raise volume above 100%. ZanBoost works around that by sitting in the middle of your audio path:

```
Windows apps → CABLE Input (virtual device)
                    ↓
          ZanBoost records the cable
                    ↓
        multiplies samples by your slider value
        + soft limiter to avoid harsh clipping
                    ↓
            your real speakers / headphones
```

## Features

- One slider, 100% to 500%
- Soft limiter: loud peaks are compressed smoothly instead of hard-clipped
- Smooth gain changes, so no clicks when dragging the slider
- Remembers your last level
- Window stays on top so you can reach it during playback
- Picks your speakers automatically, with a command-line override

## Requirements

- Windows 10 or 11
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (the SDK is needed only to build from source)
- [VB-CABLE](https://vb-audio.com/Cable/) virtual audio device (free, installed separately)

> ZanBoost does not include or redistribute VB-CABLE. It is a separate product by VB-Audio. Please download it from the official site.

## Setup

1. Install **VB-CABLE** from [vb-audio.com/Cable](https://vb-audio.com/Cable/). Run the installer as administrator, then reboot.
2. In **Settings → System → Sound → Output**, choose **CABLE Input** as your output device. Leave its volume at 100%.
3. Download `ZanBoost-v1.0.zip` from the [Releases](../../releases) page and run `ZanBoost.exe`.
4. Play any audio and drag the slider above 100%.

To go back to normal, close ZanBoost and switch your output device back to your speakers.

## Usage

```
ZanBoost.exe
ZanBoost.exe --out "Headphones"
```

`--out` selects the real output device by part of its name. Without it, ZanBoost looks for a device named "Realtek", then falls back to the first output that is not HDMI, NVIDIA, Display or the virtual cable.

## Project structure

```
ZanBoost/
├── ZanBoost.csproj    project settings (.NET 8, NAudio)
├── Program.cs         entry point
├── MainForm.cs        the slider window
├── BoostEngine.cs     capture from cable, boost, play to speakers
└── BoostProvider.cs   gain and soft limiter
```

## Known limitations (v1.0)

- ZanBoost must be running whenever CABLE Input is your output. If it is closed, you hear nothing.
- You must switch the Windows output device to CABLE Input manually.
- Adds roughly 50–100 ms of latency, which is fine for video but not ideal for competitive games.
- Assumes stereo audio. Surround setups are not handled.
- Very high boosts on already-loud audio will sound distorted.

## Safety

Boosting volume can damage speakers and hearing. Start at 100% and raise the slider slowly.

## Roadmap

- Standalone installer
- Start with Windows
- System tray icon
- Automatic output switching

## Third-party software

- [NAudio](https://github.com/naudio/NAudio) by Mark Heath, MIT licensed. See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
- [VB-CABLE](https://vb-audio.com/Cable/) by VB-Audio, a separate product not affiliated with this project.

## License

Copyright (c) 2026 Faizan Shaikh. All rights reserved.

The source code is publicly visible for reference only. You may not copy, modify, redistribute, or use it in other projects without written permission.

The ZanBoost application is provided "as is", without warranty of any kind.
