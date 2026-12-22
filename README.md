# SysAdmin Toolbox

[![Build Windows installer](https://github.com/jensuuu/sysadmin-toolbox/actions/workflows/release-installer.yml/badge.svg?branch=main)](https://github.com/jensuuu/sysadmin-toolbox/actions/workflows/release-installer.yml)

[English](#english) | [Eesti](#eesti)

## English

A Windows desktop app (WinUI 3, C#, .NET 10) that collects common system administration tools in one place.

### Features

- **Dashboard:** computer, user and Windows details, detailed PC specifications (CPU and generation, RAM, GPU, disks, motherboard, BIOS)
- **Network & DNS:** ping, DNS lookup and TCP port check
- **Identity & Domain:** users, credentials, joining and leaving a domain
- **Windows Health:** activation, updates, SFC and DISM repair
- **Repair & Maintenance:** network and Windows Update reset, restore point, temp file cleanup, reports
- **Services, Storage and Security:** shortcuts to the built-in Windows consoles
- **WinUtil:** runs [Chris Titus Tech's Windows Utility](https://christitus.com/win)
- Search across tools

### Requirements

- Windows 10 version 1809 or newer, or Windows 11
- Administrator rights
- 32-bit (x86) is supported on Windows 10 only

### Install

Run `SystemAdministratorToolbox-Setup.exe` (64-bit) or `SystemAdministratorToolbox-Setup-x86.exe` (32-bit).

### Build from source

You need the .NET 10 SDK and an internet connection for packages.

```powershell
.\Build.ps1 -Version 1.0.0.0 -Platform x64
.\Build.ps1 -Version 1.0.0.0 -Platform x86
```

The installers are created in `SystemAdministrator ToolBox\artifacts\installer`.

### Warning

Some actions change system settings, restart services or remove files. WinUtil downloads and runs the latest script from the internet as administrator. Use at your own risk and create a restore point first.

## Eesti / Estonian

Windowsi töölauarakendus (WinUI 3, C#, .NET 10), mis koondab levinud süsteemihalduse tööriistad ühte kohta.

### Võimalused

- **Töölaud (Dashboard):** arvuti, kasutaja ja Windowsi andmed ning arvuti detailne spetsifikatsioon (protsessor ja selle põlvkond, muutmälu, graafikakaart, kettad, emaplaat, BIOS)
- **Võrk ja DNS:** ping, DNS-päring ja TCP-pordi kontroll
- **Identiteet ja domeen:** kasutajad, mandaadid, domeeniga liitumine ja sealt lahkumine
- **Windowsi seisund:** aktiveerimine, uuendused, SFC ja DISM parandus
- **Parandus ja hooldus:** võrgu ja Windows Update'i lähtestamine, taastepunkt, ajutiste failide kustutamine, aruanded
- **Teenused, salvestusruum ja turvalisus:** otseteed Windowsi sisseehitatud haldustööriistadele
- **WinUtil:** käivitab [Chris Titus Techi Windows Utility](https://christitus.com/win)
- Tööriistade otsing

Rakenduse kasutajaliides on inglise keeles.

### Nõuded

- Windows 10 versioon 1809 või uuem või Windows 11
- Administraatori õigused
- 32-bitine (x86) versioon on toetatud ainult Windows 10-s

### Paigaldamine

Käivita `SystemAdministratorToolbox-Setup.exe` (64-bitine) või `SystemAdministratorToolbox-Setup-x86.exe` (32-bitine).

### Arendajate lähtekoodist ehitamine

Vajad .NET 10 SDK-d ja pakettide allalaadimiseks internetiühendust.

```powershell
.\Build.ps1 -Version 1.0.0.0 -Platform x64
.\Build.ps1 -Version 1.0.0.0 -Platform x86
```

Paigaldusfailid tekivad kausta `SystemAdministrator ToolBox\artifacts\installer`.

### Hoiatus

Mõned toimingud muudavad süsteemi seadeid, taaskäivitavad teenuseid või kustutavad faile. WinUtil laadib internetist alla uusima skripti ja käivitab selle administraatorina. Kasutad omal vastutusel; loo enne taastepunkt.
