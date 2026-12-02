# ADOFAI Equalizer

A [Unity Mod Manager](https://www.nexusmods.com/site/mods/21) mod for **A Dance of Fire and Ice** that adds a 10-band equalizer to the game's song audio (It does not touch SFX, UI sounds, planet audio, etc.)

## Bands

| # | Label | Center Frequency |
|---|-------|-----------------|
| 1 | Sub Bass | 60 Hz |
| 2 | Bass | 170 Hz |
| 3 | Low Mid | 310 Hz |
| 4 | Mid | 600 Hz |
| 5 | High Mid | 1 kHz |
| 6 | Presence | 3 kHz |
| 7 | Treble | 6 kHz |
| 8 | Brilliance | 10 kHz |
| 9 | Air | 14 kHz |
| 10 | Hiss | 16 kHz |

Each band has a range of **±12 dB**. Settings are saved automatically and persist between sessions.

## Installation

1. Install [Unity Mod Manager](https://www.nexusmods.com/site/mods/21) for A Dance of Fire and Ice
2. Download the latest `ADOFAIEqualizer.zip` from [Releases](https://github.com/Ali-Hammond/ADOFAIEqualizer/releases)
3. Drag and drop the zip onto the UMM installer window, or extract it into your game's `Mods/` folder
4. Launch the game and open the UMM overlay (default: `Ctrl+F10`)

## Usage

Open the UMM overlay in-game, find **ADOFAI Equalizer**, and adjust the sliders. The changes apply immediately. Use **Reset All Bands** to return to default settings.

## How it works

The mod attaches an audio filter to the conductor's song GameObject and the custom-level preview player. It clears Unity's effect bypass on song sources that need it and restores the original setting when the mod is disabled. Both players share the same ten-band EQ settings. Unity's `OnAudioFilterRead` callback applies the biquad filters to the audio samples in real time.
