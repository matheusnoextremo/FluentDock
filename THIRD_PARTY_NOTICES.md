# Referências de terceiros

## ManagedShell

O formato de transporte de registros de ícones em `TrayBridge.cs` foi consultado e adaptado a partir das definições de interoperabilidade do [ManagedShell](https://github.com/cairoshell/ManagedShell).

O ManagedShell usa a licença Apache 2.0. Uma cópia está em [docs/licenses/ManagedShell-LICENSE.txt](docs/licenses/ManagedShell-LICENSE.txt). Se presente no material de referência, o arquivo NOTICE também acompanha essa pasta. O BifrostBar não distribui uma DLL do ManagedShell nem exige sua instalação.

## APIs e recursos do Windows

O aplicativo usa APIs do Windows, WPF, .NET Framework e WinRT disponíveis no sistema. Os ícones dos aplicativos instalados são carregados em tempo de execução; não são redistribuídos neste repositório. A fonte Segoe MDL2 Assets é fornecida pelo Windows.

- [DWM thumbnails](https://learn.microsoft.com/en-us/windows/win32/dwm/thumbnail-ovw)
- [Shell notification icons](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shell_notifyiconw)
- [Windows Core Audio](https://learn.microsoft.com/en-us/windows/win32/coreaudio/core-audio-apis-in-windows-vista)
- [Native Wi-Fi](https://learn.microsoft.com/en-us/windows/win32/nativewifi/native-wifi-api-reference)

## Ícone do BifrostBar

A imagem em `assets/app-icon.png` foi fornecida pelo responsável pelo projeto. O arquivo ICO é gerado por `Create-AppIcon.ps1`.
