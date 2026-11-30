# MyPC

MyPC is a Windows app that detects your computer's hardware and turns
it into a QR Code. Its companion app, MyPC Viewer (Android), scans the
QR Code and shows every spec on your phone.

Website and downloads: https://mypc-site.github.io

## What it detects

Computer name, CPU and cores, GPU, motherboard, RAM (installed size,
type and speed), storage, Windows version, BIOS and PCI Express.

## How it works

1. Open MyPC and click Detect Hardware. It reads the components using
   WMI (System.Management).
2. Click Generate QR Code. The specs are packed into a JSON text
   inside the QR Code.
3. Scan it with MyPC Viewer on Android. Nothing is sent over the
   internet: all the data travels inside the QR Code.

You can also copy the specifications as text.

## Build from source

Requirements: Windows 10 or later and the .NET 8 SDK or newer.

    dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true

The output goes to bin\Release\net8.0-windows\win-x64\publish\.
The installer script for Inno Setup is in the installer folder.

## About this project

This project was built as a learning project by someone who is not a
professional developer. It was made with the help of AI tools: Claude
(free plan) for planning and writing prompts, plus the Gemini agent in
Android Studio and GitHub Copilot in Visual Studio for editing code.
Everything was tested by hand on real hardware.

## License

MIT License. See the LICENSE file.
