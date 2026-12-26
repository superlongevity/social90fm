<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/logo-dark.svg">
  <img src="docs/logo-light.svg" alt="Social90FM logo" width="150">
</picture>

# Social90FM

Shareable match cards for Football Manager 27.<br>
When a match ends, a card with the result appears in the game, ready to send to your phone.

</div>

![Result card and player of the match card](docs/cards.png)

## What it does

- **Result card**: teams, score, scorers, assists, cards and competition. It uses the competition's own colour.
- **Player of the match card**: photo, name and rating.
- **Share by QR code**: scan it, pick a card, then press and hold to share it.
- **Works with instant results**, before or during the match.
- **Update notice**: a small notice in the main menu tells you when a new version is out.
- **Follows your save**: load another career and it starts from scratch. Only the last match is kept.

The card closes by itself after 15 seconds, or when you click outside it. The small **90** button in the bottom right corner opens it again.

![The page on your phone](docs/phone.png)

## Requirements

- Football Manager 27 on Windows (tested with the Steam version)
- [BepInEx 6](https://builds.bepinex.dev/projects/bepinex_be) for Unity IL2CPP, win-x64 (tested with 6.0.0-be.760)
- Optional: logo and face packs in your Football Manager `graphics` folder. Without them, cards show names only.

## Install

1. Close Football Manager.
2. Download `Social90FM.zip` from [Releases](https://github.com/superlongevity/social90fm/releases).
3. Extract the `Social90FM` folder into `Football Manager 27\BepInEx\plugins`.
4. Start the game and play a match.

**To remove it**, close the game and delete the `Social90FM` folder. It changes no game files, saves or other mods.

## Sharing and your network

Your phone must be on the same Wi-Fi as your PC. The card goes straight from the PC to the phone, and your cards are never uploaded.

- The link is random, works only on your local network and expires after 3 minutes.
- The connection is not encrypted, so avoid public Wi-Fi.
- The first time, Windows may ask for network permission for Football Manager. Allow private networks only.
- That permission covers the whole game and stays after you remove the plugin. You can revoke it in **Windows Security > Firewall & network protection > Allow an app through firewall**.

## Update check

Once per start, the plugin asks GitHub for the latest version number. It sends no data about you or your game, and it never downloads or installs anything: the button only opens the releases page in your browser.

To turn it off, create an empty file called `no-update-check.txt` in the `Social90FM` folder.

## Good to know

- Yellow cards are missing after an instant result, because the game does not list them.
- Penalty shootouts and aggregate scores are supported but not yet tested in a real cup tie.
- Logos and photos come from the graphics packs on your PC. None are included here.

## Build it yourself

Copy this repository into `BepInEx\plugins\Social90FM` and run `COMPILA.bat`. It uses the C# compiler that comes with Windows, so there is nothing to install. The code comments are in Italian.

## Licence

Code: [MIT](LICENSE) © 2026 Superlongevity.

The Social90FM name and logos are not covered by the MIT License. If you publish a modified version, use a different name and logo. See [NOTICE](NOTICE.md).

Fonts: [Barlow and Barlow Condensed](fonts/Barlow/OFL.txt) (SIL Open Font License 1.1). The rating digits are drawn with [Permanent Marker](licenses/PermanentMarker-Apache-2.0.txt) (Apache License 2.0).

This is an unofficial fan project, not affiliated with or endorsed by Sports Interactive or SEGA. Teams, players and logos in the screenshots are invented.
