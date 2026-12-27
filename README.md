# BifrostBar

Uma barra compacta para Windows 11, com aplicativos fixados, prévias das janelas e controles de música, rede e volume.

O projeto começou com a ideia de criar uma barra personalizável para usar em dois monitores. Este repositório reúne o código e a evolução da interface. O aplicativo ainda está em desenvolvimento e não foi publicado na Microsoft Store.

![Configurações do BifrostBar](docs/images/settings.png)

## Recursos

- Fixar e ordenar aplicativos por arraste ou pelo menu, com o ícone no cursor e indicação do destino.
- Ampliar ícones ao passar o mouse, com vidro nas cores dos aplicativos e renovação da imagem no hover.
- Exibir a barra em um monitor ou em todos.
- Ver prévias ao vivo e abrir duas janelas lado a lado.
- Fechar, minimizar e maximizar/restaurar pelas prévias, com botões azul (minimizar), amarelo (maximizar/restaurar) e vermelho (fechar), nessa ordem à direita. As bolinhas não exibem símbolos; o hover muda a cor suavemente.
- Controlar música, volume geral e volume de cada aplicativo.
- Consultar a rede e conectar a perfis Wi-Fi já salvos quando o serviço está disponível.
- Abrir os aplicativos em segundo plano em uma grade de ícones, com nomes no hover e menus no botão direito. O painel fecha ao clicar fora.
- Configurar avisos de Caps Lock, Num Lock e Scroll Lock.
- Personalizar as configurações e a barra de título de janelas compatíveis visíveis, com botões vermelho, amarelo e azul.
- Acessar relógio, data, lixeira e configurações.

![Controles das prévias](docs/images/window-previews.png)

A imagem das prévias usa conteúdo ilustrativo. Não contém capturas de janelas pessoais.

## Compilar

Requisitos: Windows 11 x64, .NET Framework 4.8 e PowerShell. O script usa o compilador C# e os metadados WinRT instalados no Windows.

```powershell
git clone https://github.com/matheusnoextremo/FluentDock.git BifrostBar
cd BifrostBar
.\build.ps1
.\BifrostBar.exe
```

Mantenha `BifrostBar.exe.config` junto do executável: ele configura o desenho na escala de cada monitor. Os ícones estão incorporados no executável. O programa não configura inicialização automática com o Windows.

## Usar

- Passe o mouse em um aplicativo aberto para ver suas janelas; clique na imagem para escolher uma.
- Arraste um arquivo sobre um aplicativo aberto e aguarde cerca de 0,65 s para trazer a janela à frente. Se houver várias janelas, mantenha o arquivo sobre a prévia desejada; depois leve-o até a janela para soltar.
- Clicar no aplicativo em primeiro plano minimiza a janela.
- Use o botão direito para fixar, desafixar ou mover aplicativos. Os fixados também podem ser arrastados.
- Arraste os ícones de segundo plano para os lados para ordenar. Leve um ícone para a setinha/painel para escondê-lo; arraste do painel para os ícones pequenos da barra para deixá-lo visível. A organização fica salva e é compartilhada entre os monitores.
- Escolha as telas em **Configurações → Monitores**.
- Pause em **Configurações → Sistema → Usar a barra do Windows**.
- Executar o programa novamente abre as configurações e reativa a barra se ela estiver pausada.

Os botões de fechar pedem o encerramento normal da janela. O aplicativo pode mostrar sua confirmação para salvar arquivos.

## Estilo de janelas — versão 0.2.0

Em **Configurações → Janelas**, ative **Estilo de Mac**. Os botões ficam à direita, na ordem do Windows: azul minimiza, amarelo maximiza/restaura e vermelho fecha normalmente. O título fica centralizado. Há acabamento claro para barras externas, exclusão por aplicativo e uma janela de teste para experimentar os controles.

![Configurações do estilo de janelas](docs/images/window-style.png)

O frame das configurações do BifrostBar é substituído com WindowChrome, preservando redimensionamento, arraste e duplo clique. A personalização de outras janelas é **experimental e usa barras auxiliares**, não uma substituição interna dos controles de cada programa. Essas barras permanecem nas janelas compatíveis visíveis ao trocar o foco; eventos de localização e movimento sincronizam o posicionamento, com verificação física de DPI e limites. No Explorador, apenas a área de controles é usada, mantendo as abas livres. Navegadores foram excluídos após o ensaio visual mostrar interferência na interface. Diálogos, aplicativos elevados e jogos em tela cheia não são adaptados.

A barra externa é uma janela auxiliar sem ativação, vinculada ao aplicativo compatível, sem aparecer na barra de tarefas ou no Alt+Tab. Não altera estilos, conteúdo ou arquivos das janelas de outros programas. Desativar o módulo, pausar ou sair remove a personalização. O Windows reaparece com os controles originais. O módulo começa desativado em configurações novas; `--mac-windows` o ativa explicitamente.

Para conferir a implementação:

```powershell
.\BifrostBar.exe --window-style-check
```

A verificação abre apenas uma janela de teste própria. Confere compatibilidade, controles reais/cancelamento de fechamento, posicionamento em todos os monitores disponíveis, restauração do frame próprio, acessibilidade e persistência das preferências. Não fecha janelas de outros aplicativos.

## Restaurar o Windows

O BifrostBar oculta a barra original enquanto está ativo e a restaura ao sair. Um processo auxiliar cuida da restauração se o processo principal terminar inesperadamente.

Também é possível executar:

```powershell
.\BifrostBar.exe --restore
```

Ou usar `Restaurar barra do Windows.cmd` junto do executável.

## Verificar

Depois de compilar:

```powershell
.\BifrostBar.exe --self-test
.\BifrostBar.exe --branding-check
.\BifrostBar.exe --thumbnail-check
.\BifrostBar.exe --window-close-check
.\BifrostBar.exe --drag-hover-check
.\BifrostBar.exe --tray-grid-check
.\BifrostBar.exe --tray-layout-check
```

As verificações de miniaturas e fechamento usam um destino oculto e janelas de teste próprias. A de arraste confere a espera, o cancelamento, a troca de destino e a separação entre arquivos e ícones fixados. Nenhuma delas fecha janelas do usuário ou move arquivos. Elas não substituem a conferência visual em diferentes telas, jogos e versões do Windows.

## Código

| Arquivo | Responsabilidade |
|---|---|
| `Dock.cs`, `DockEffects.cs` | Barra e efeitos dos ícones |
| `MultiMonitor.cs`, `WindowTracker.cs` | Monitores e atualização compartilhada das janelas |
| `WindowPreviews.cs` | Prévias DWM e ações das janelas |
| `WindowAppearance.cs` | Estilo de janelas compatíveis, controles e restauração |
| `SettingsDashboard.cs` | Configurações |
| `PinnedApps.cs`, `DragHover.cs`, `TrayLayout.cs` | Fixação, ordenação, ícones ocultos e ativação de janelas durante arrastes |
| `AudioMixer.cs`, `MediaBridge.cs` | Áudio e reprodução |
| `NetworkPanel.cs`, `SystemPanels.cs` | Painéis de rede e volume |
| `TrayBridge.cs`, `ShellBridge.cs` | Integração com o Windows e restauração |
| `LockKeyFeedback.cs` | Avisos das teclas de bloqueio |
| `Branding.cs`, `assets/` | Identidade visual |

Preferências e diagnósticos locais ficam em `%LOCALAPPDATA%\BifrostBar`. Esses arquivos, backups, executáveis e capturas pessoais não fazem parte do repositório. O observador das teclas de bloqueio não grava texto digitado.

## Estado do projeto

A integração da bandeja é experimental. A compatibilidade com outras configurações de Windows, programas e jogos continua em teste. Durante operações de arquivos, a ativação exige uma pausa sobre o ícone ou a prévia; passar rapidamente não abre a janela. A barra apenas traz o destino à frente: o aplicativo de destino recebe o arquivo quando ele é solto em sua janela. Janelas temporárias de arraste e transferência são filtradas da barra.

O BifrostBar é independente do FluentFlyout, da Microsoft e da Apple. O FluentFlyout é opcional e mantém suas próprias configurações.

## Referências e licença

Veja [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) para as referências de interoperabilidade. A licença do código original do BifrostBar ainda será definida.
