# Feather Friends Open

Feather Friends Open is an unofficial, open-source Windows launcher for players who already use Feather Friends v26. It checks the files on your PC before starting the client, uses Rust to speed up repeat checks, and lets you create a desktop shortcut from the launcher. The repository includes the launcher source, build scripts, and a GitHub Actions workflow that turns version tags into downloadable Windows releases. The Feather client and Minecraft are separate requirements.

## Download and run

1. Open **Releases** on the right side of the GitHub repository.
2. Download **Feather-Friends-Windows-x64.zip** and extract it. Keep the launcher and verifier together.
3. Run **Feather-Friends.exe**. The launcher verifies a compatible installed runtime first. You can also download the EXE alone for built-in .NET verification.

Requires 64-bit Windows 10 or 11, .NET Framework 4.8, and a matching Feather Friends v26 runtime. These builds are unsigned. If a security tool blocks a file, leave it blocked and report the version and detection name to the maintainer.

### Existing installation

The launcher looks in `%LOCALAPPDATA%\FeatherClassicUpdates\2141F14C27E31593`. It checks all 83 expected files against `runtime/prepared.txt` and launches the existing client in place. This mode uses the installed runtime. Keep that runtime current through its original distributor.

### Separate runtime package

If you have an authorized copy of the original `client26.zip`, put it beside the EXE. The launcher can prepare a private copy in `%LOCALAPPDATA%\FeatherFriendsOpen` if the installed version is missing or incompatible. Each file must match `runtime/base.txt`. Do not rename another installer or a GitHub source ZIP to this filename.

A standard Feather installation alone does not supply the matching Friends runtime. This repository contains no client binaries, paid cosmetics, owner tools, Microsoft credentials, or private signing keys. It cannot provision a new Minecraft account or grant entitlements.

## Build locally

Install Git, the stable Rust MSVC toolchain, Visual Studio C++ Build Tools with the Windows SDK, and Node.js for the JavaScript checks. Use PowerShell on Windows.

```powershell
./build.ps1
./tests/test.ps1
./package.ps1
```

Find the EXE, ZIP and SHA-256 checksums in `release/`. The build and basic tests need no game files, sign-in, or service keys. Verify an existing runtime without opening the game with the following command.

```powershell
(Start-Process ./dist/Feather-Friends.exe -ArgumentList '--verify' -Wait -PassThru).ExitCode
```

Exit code 0 means all files matched. Code 3 means the matching runtime was missing or incomplete. For the optional ZIP, use `--verify-package` instead. This test prepares a temporary copy, verifies it and removes the temporary copy.

## Publish downloads on GitHub

Create an empty repository on GitHub. Extract the source ZIP, then open PowerShell in the folder containing this README. Replace OWNER with your GitHub name. Keep the hidden `.github` directory.

```powershell
git init -b main
git add .
git commit -m "Initial Feather Friends Open release"
git remote add origin https://github.com/OWNER/feather-friends.git
git push -u origin main
git tag v1.0.0
git push origin v1.0.0
```

The workflow runs tests on pushes to main and pull requests. A pushed version tag such as `v1.0.0` builds and publishes a GitHub Release. Only the publishing job requests write access. Your repository must allow GitHub Actions. Use a new version tag for each release.

Share `https://github.com/OWNER/feather-friends/releases/latest` once the workflow succeeds. GitHub's green **Code** button downloads source code. The **Releases** page hosts the Windows app.

## Code and trust boundaries

- `src/Launcher.cs` handles startup, package preparation and updates. `Runtime.cs` verifies the installed files using the matching Rust helper or .NET.
- `src/verify.rs` reads the manifest and checks SHA-256 hashes using Windows cryptography. It starts no game processes.
- `src/Community.cs` applies the Friends update and shortcut interface to the local package copy. The JavaScript files contain that interface.
- `src/FriendsFeed.cs` verifies community runtime updates against an embedded public key. In package mode this is the existing community service at `feather-access-f38d6a1.kingcrazyladyt.chatgpt.site`. GitHub Releases distributes the open launcher separately. Forks should review this trust relationship before shipping.
- The separate Friends runtime requires player registration before play. Its owner and authorized admins can see the Minecraft username, launcher ID and first registration date. Its account sign-in, game features and service policies remain outside this repository.

## License

MIT applies to the original launcher code in this repository. Third-party software, trademarks, services and game assets remain under their respective terms. This is an independent community project unaffiliated with Feather, Mojang or Microsoft.
