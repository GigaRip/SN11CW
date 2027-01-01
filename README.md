# SN-11C for Windows

A Windows recreation of the Hewlett-Packard HP-11C Advanced Programmable Scientific
calculator, written in C# and WPF. It is a port of
[SN-11C for macOS](https://github.com/GigaRip/SN11C).

![The SN-11C showing π](Screenshots/front.png)

SN-11C is an independent reimplementation, written from scratch from the HP-11C Owner's
Handbook. It contains no HP ROM, firmware or other HP code, and it is not a product of, or
affiliated with, Hewlett-Packard.

## What it does

- **Arithmetic.** RPN stack with LSTx, in true decimal arithmetic with a ten-digit mantissa
  and two-digit exponent, as on the real machine, rather than binary floating point. FIX,
  SCI and ENG display.
- **Functions.** Logarithms, powers, trigonometry in degrees, radians and grads,
  hyperbolics, polar and rectangular conversion, hours and degrees conversions,
  percentages, factorial and gamma, permutations and combinations, and random numbers.
- **Statistics.** Accumulation in R0 to R5, mean, standard deviation, linear regression,
  the linear estimate and the correlation coefficient.
- **Programming.** Keystroke programs with the 15 labels, GTO and GSB (direct and through
  the Index register), subroutines four deep, the eight conditional tests, two flags, DSE
  and ISG loops on the Index register, PSE and User mode. Programs can be edited,
  single-stepped and back-stepped.
- **Memory.** The real machine's automatic allocation: 63 program lines of its own, then
  one storage register given over for every seven lines more, from R.9 down to R0, to 203
  lines, with the MEM display.
- **Display.** A seven-segment LCD with annunciators and the `running` flash.
- **Continuous memory.** The calculator's state is saved between launches.

## Using it

Click the keys as you would press them. The gold `f` and blue `g` keys select the gold
legend above a key and the blue legend on its front face. Keys can be held down, and
holding matters as it does on the real machine:

- MEM and the mantissa display (CLEAR PREFIX) stay up for as long as the key is held.
- In Run mode, SST, R/S, GSB and the label keys show their display while held and act when
  released.
- In Program mode, SST and BST keep stepping through the program while held.

The window has no title bar:

- **Move it** by dragging anywhere on the case.
- **Right-click** for the menu: About, Check for Updates, Minimize, Key Click and Quit
  (Ctrl+W).
- **Type on the keyboard.** Digits, `.`, `+`, `-`, `*` and `/` are their own keys; Enter is
  `ENTER`, Backspace or Delete is `←`, and Space is `R/S`. `f` and `g` are the shift keys,
  `s` is `STO`, `r` is `RCL`, `e` is `EEX` and `n` is `CHS`. Holding a key holds the
  calculator's key.

To show numbers as `1.234,50` rather than `1,234.50`, switch the calculator off, then hold
ON down with the mouse, press `.` on the keyboard and keep it down, let go of ON, and let
go of `.`. To reset Continuous Memory, do the same with `-` in place of `.`: the display
shows `Pr Error`. To light every segment and annunciator, as the self-test does, do the
same with `*`; any key clears it.

![The SN-11C showing its self-test display, with every segment and annunciator lit](Screenshots/self-test.png)

## Turn it over

Click the badge and the calculator flips to show the quick-reference label from the back
of the real one: four unit conversions, the ISG and DSE loop counter, the error numbers,
where the statistics are kept, and what each two-number function takes and gives. Click the back to turn it face up again.

![The back of the SN-11C, with its quick-reference label](Screenshots/back.png)

## How it is checked

The engine in `SN11C.Engine` is a file-for-file port of the Swift one, and it is tested
against the same recordings. Those were made by running the HP-11C's own firmware on a
processor simulator and noting the display after every key; they hold only keys and the
displays that resulted. `SN11C.Engine.Tests` replays all 6,628 sequences and compares
every display, and works every example in the HP-11C Owner's Handbook, in the handbook's
order.

The Mac project's README lists what is left out or unchecked. It applies here too.

`SN11C.App.Tests` works the window itself: clicking keys, the PC keyboard, held keys,
the flip and running a program.

## Not done yet

- No screen-reader support.
- Arial stands in for the Mac version's Helvetica, so the legends are close to the Mac's
  but not identical.

## Requirements

- Windows 10 or later
- The .NET 10 SDK to build

## Building

```powershell
dotnet build
```

```powershell
dotnet test
```

```powershell
dotnet run --project SN11C.App
```

The screenshots above are drawn by the app itself; the names after the folder are keys
to press first:

```powershell
dotnet run --project SN11C.App -- --render Screenshots shiftF chs shiftF d7 d9
```

## Updates

An installed copy looks for a newer version a few seconds after it starts and once a day
after that. It downloads what it finds and installs it when the calculator is next
closed. **Check for Updates** in the menu looks at once and offers to restart. A copy run
from a build folder has no updater, and its menu has no such command.

The calculator's memory and settings are kept in `%APPDATA%\SN11C`, apart from the
installed app, so they survive updates and reinstalling.

## Release builds

Releases are packaged with [Velopack](https://velopack.io) and signed with Azure Artifact
Signing. Each script lists its one-time prerequisites at the top.

`build-release.ps1` runs the tests and builds a signed installer into `artifacts\releases`
without publishing anything. The installed app carries its own .NET.

```powershell
.\build-release.ps1
```

```powershell
.\build-release.ps1 -NoSign
```

`release.ps1` publishes a release: it needs a clean, pushed checkout and release notes in
`ReleaseNotes\<version>.md`, builds as above, uploads the installer, the update packages
and the feed to Cloudflare R2, tags the commit and creates the GitHub release. With no
version it takes the next patch after the published one.

```powershell
.\release.ps1 0.1.1
```

To try an update before publishing it, point an installed copy at a folder of packages
with the `SN11C_UPDATE_FEED` environment variable.

## License

MIT or Apache 2.0, at your option. See `LICENSE-MIT` and `LICENSE-APACHE`.
