# GTA 6 - Ports Launcher

Launcher pessoal para abrir, configurar, atualizar e gerenciar os ports comunitários do GTA 6 no Windows, num lugar só. Tema escuro estilo Vice City, logo VI dourado.

> Projeto pessoal, sem afiliação com a Rockstar. Não contém nenhum arquivo do jogo: você precisa ter a sua própria cópia.

## Ports suportados

- Clancy
- VIctory Bogdy
- VODKA-RDNA (AMD)
- larp-amd
- VODKA (OG)
- larp-more-better

## Funções

- **Jogar**: cards dos 6 ports com versão, data e horário da última atualização de cada port (da fonte oficial, salvo na config), selo de ranking e FPS médio medido nos logs de cada port (mundo aberto), salvo na config do launcher e recalculado ao abrir e quando o jogo fecha. Um botão só por card, três estados: **Jogar** (instalado e atualizado), **Baixar** (não instalado: baixa da fonte oficial e instala na pasta certa) e **Atualizar** (instalado mas desatualizado).
- **Atualizar todos os ports**: botão no canto superior direito da tela principal; verifica as fontes oficiais e só baixa quem tem versão nova de verdade (quem já está na última é pulado; se todos estiverem atualizados, só avisa). Atualiza em sequência, com backup, conferência de hash quando publicado e preservação de save, mods e configs. **Só o backup mais recente de cada port fica**: ao atualizar, os backups anteriores daquele port (e a pasta temporária do download) são apagados automaticamente para não gastar espaço no computador — save, mods e config atual nunca são tocados.
- **Preparar shaders**: na aba Atualizações, botão por port que dispara o mecanismo oficial do próprio port (Bogdy `PREPARAR.cmd`; VODKA-RDNA, VODKA (OG) e larp-amd `prepare-shaders --pipelines`). O progresso aparece numa janela do próprio launcher, trazida para a frente, com porcentagem, tempo decorrido, últimas linhas, log salvo (`prepare-shaders.log`) e botão para cancelar — nada roda escondido, e erro aparece na janela em vez de fechar sozinho. O cache vai para o lugar que o jogo realmente usa (larp-amd: `<port>\cache`; VODKAs: o `cacheDir` da config deles), via `LARP_CACHE_DIR`. Clancy e larp-more-better não têm esse modo: compilam na primeira abertura.
- **Janela**: redimensionável e maximizável, com layout responsivo de verdade: o conteúdo ocupa a largura útil da janela (sem faixa vazia centralizada), a grade de cards muda de colunas conforme o tamanho (ultrawide 3440×1440, 1920×1080 e janelas menores, com rolagem quando precisa), sidebar proporcional e DPI awareness. Lembra tamanho, posição e estado maximizado.
- **Gráficos**: ajustes por port direto nos arquivos de config dele, com backup antes de salvar (só o backup mais recente de cada config fica) e bloqueio com o jogo aberto. Inclui a versão do FSR onde o port tem seletor (Clancy `newest`, Bogdy e VODKA-RDNA até FSR 4, larp-amd FSR FG até 4.0); VODKA (OG) e larp-more-better usam a versão do runtime deles, sem seletor.
- **Atualizações**: versão instalada x mais nova nas fontes oficiais (GitHub/Forgejo dos próprios ports), sem abrir o navegador. **Versão de teste/prerelease conta como a mais nova** (rc, pre, beta, hotfix): como é port, é tudo versão de teste — o launcher sempre mira a release mais recente publicada, não só a estável.
- **Save**: sincroniza o save mais novo entre todos os ports e o save-mestre, com backup (só o backup de save mais recente de cada pasta fica).
- **Pastas**: marque onde fica a pasta do jogo e a pasta de cada port em qualquer PC (config própria `launcher-config.json` ao lado do exe). Botão **Verificar tudo** confere os arquivos essenciais e mostra OK/faltando. Trocar a pasta do jogo atualiza a referência nas configs dos ports, com backup.
- **Mods**: listar, ligar/desligar (renomeando para `.off`), adicionar `.dll`/`.asi`, abrir a pasta e remover com confirmação. Ports sem loader de mods mostram aviso.

O larp-amd não tem fonte oficial ativa, então o launcher não baixa nem atualiza ele automaticamente.

## Como compilar

Um arquivo C# só, .NET Framework 4, sem dependências:

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:GTA6-Ports.exe ^
  /reference:System.Windows.Forms.dll /reference:System.Drawing.dll ^
  /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll ^
  /win32icon:vi.ico Launcher.cs
```

Na primeira abertura, confira a aba **Pastas** e ajuste os caminhos do seu PC.

> Nota (22/12/2026): os repositórios dos dois VODKAs no GitHub foram bloqueados por DMCA (erro 451). O launcher agora busca as releases deles na casa reserva oficial no git.gtahub.st (`skuza/vodka` e `VGLALALA/vodka-rdna`), com o GitHub como reserva. Se uma fonte cair, o aviso é claro ("fonte oficial indisponível no momento") e os outros ports seguem normalmente.
