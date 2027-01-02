# GTA 6 - Ports Launcher

Launcher pessoal para abrir, configurar, atualizar e gerenciar os ports comunitários do GTA 6 no Windows, num lugar só. Tema escuro estilo Vice City, logo VI dourado.

> Projeto pessoal, sem afiliação com a Rockstar. Não contém nenhum arquivo do jogo: você precisa ter a sua própria cópia dos arquivos do GTA 6.

## Baixar

**[⬇ Baixar o launcher (versão mais nova)](https://github.com/sugyua/gta6-ports-launcher/releases/latest)**

Na página da release, baixe o **`GTA6-Ports.exe`** (ou o zip `GTA6-Ports-Launcher.zip`, que traz o exe, o ícone e um LEIA-ME). Coloque numa pasta sua, por exemplo `C:\GTA6-Ports\`, e abra. Não precisa instalar nada além disso: é um programa só, para Windows.

O Windows pode mostrar um aviso azul de "programa não reconhecido" na primeira abertura (porque o exe não tem assinatura digital paga). Clique em **Mais informações → Executar assim mesmo**.

## Primeira abertura (passo a passo)

1. Abra o `GTA6-Ports.exe`.
2. Vá na aba **Pastas** e marque onde fica a **pasta do jogo** (a que tem o `game_scarlett_master.exe`) e a pasta de cada port que você já tiver. Clique em **Verificar tudo** para conferir.
3. Na aba **Jogar**, cada port mostra um botão só: **Jogar** (instalado), **Baixar** (ainda não tem — baixa da fonte oficial e coloca na pasta marcada) ou **Atualizar** (saiu versão nova).
4. Na primeira vez que abrir um port, ele compila os shaders — demora (uma vez só por versão) e depois abre rápido. Alguns ports pedem um passo na primeira abertura: o Suspect pede instalar o motor Native em **Library → Versions** no launcher dele (o arquivo já fica na pasta) e preparar os shaders; WingVIn e mandy pedem escolher a pasta do jogo no launcher deles (o WingVIn exige ReBAR/Smart Access Memory ligado na BIOS e só roda em AMD RDNA2/3/4); o ReVive pede escolher o executável do jogo no passo a passo dele; o Coroq pede adicionar o jogo na biblioteca dele.

Sem os arquivos do jogo o launcher abre normalmente e baixa os ports, mas os ports só rodam com a sua cópia do jogo na pasta marcada.

## Atualizar o launcher

O botão **Atualizar o launcher**, na barra lateral, confere se saiu versão nova aqui no GitHub. Se houver, ele acende em roxo mostrando a versão; clicando, ele mostra o que mudou, baixa, confere a assinatura SHA-256 publicada na release, troca o programa e reabre sozinho. Suas pastas, ordem dos cards e médias de FPS ficam como estão (a configuração é um arquivo separado, `launcher-config.json`, ao lado do exe). Se não houver versão nova, o botão fica apagado escrito "Launcher atualizado" — e clicar nele reverifica na hora.

## Ports suportados

Os 10 do top 10 do PortWatch de 01/01/2027 que rodam em Windows/AMD (o #1 PengVIn é só Linux; o ReVive completa os 10):

- Bogdy (VIctory Bogdy) · vodka-continued · Suspect · Darner · WingVIn
- mandy · larp-more-better · Coroq · Clancy · ReVive

> **v1.3.3 (02/01/2027):** **atualizador de mods** na aba Mods — Real Car Logos, Local-Interactive, Exit Game e Protagonist Swap conferidos na fonte oficial do autor (GitHub), com botão atualizar por mod e **Atualizar todos os mods**, SHA-256 quando publicado, preservando ligado/desligado em cada port e sem rebaixar versão — e **catálogo de sites de mods** (gtavimods, LibertyCity, PortWatch, GitHub dos autores, ViceMods6, GTA VIKI, LeonidaMods e Nexus) com lista do gtavimods ordenável por **mais recentes × mais baixados** (downloads reais do site; clique abre a página, nada baixa sozinho).
>
> **v1.3.2 (02/01/2027):** FPS do WingVIn volta a contar (o launcher lia o log no caminho errado).
>
> **v1.3.1 (01/01/2027):** o launcher mostra o **progresso do save** (% de conclusão total + missão, lidos do cabeçalho do save; o % só da história fica na parte cifrada e o jogo não expõe) na aba Save, no subtítulo da Jogar e na barra lateral, atualizado ao sincronizar/fechar o jogo. E o **falso conflito acabou**: saves idênticos vindos de uma sincronização (mesma assinatura de conteúdo) não geram mais o diálogo de conflito — ele só aparece quando conteúdos diferentes disputam.
>
> **v1.3.0 (01/01/2027):** as 10 melhorias pedidas ao Codex e ao Antigravity: **canário de log/save** (se um port parar de gravar onde o launcher espera, ele avisa e mostra os caminhos candidatos recentes para confirmar o novo local), **catálogo remoto de fontes** (`catalogo-fontes.json` neste repo — port que mudar de casa é corrigido aqui, sem release nova do launcher; cópia local e endereços embutidos são o fallback), **proteção do save-mestre** (save vazio/muito menor não substitui sem confirmação; snapshots dos últimos 10), **health-check pós-update** (executável, versão e escrita no save conferidos antes de liberar o Jogar), **engasgos no card** (% das amostras da última sessão acima de 33,3 ms), **aviso quando cada coisa terminar** (balão do Windows por atualização/compilação + resumo do lote), **exportar/importar configuração** em 1 clique (ordem, fixados, avisos e gráficos — para passar para outro PC), **jogar com cópia do save** (sessão de teste isolada; ao fechar, você escolhe se o progresso vira o principal), **fixar versão por port** (cadeado no card; o Atualizar todos pula) e **diagnóstico copiável** (resumo limpo, sem token e sem caminho pessoal).

> **v1.2.1 (01/01/2027):** Bogdy 3.5 (deluxe) mudou log, save, settings e cache para `VIctoryBogdy\deluxe\` — o launcher agora lê os caminhos novos (com fallback para o antigo), então a média de FPS do card e o save automático voltam a funcionar no Bogdy.

> **v1.2.0 (01/01/2027):** fonte do Bogdy atualizada para a casa nova oficial (victorybogdy.xyz — a antiga saiu do ar) e do larp-more-better para o GitHub oficial (o espelho tinha parado na 0.9.0); leitura da versão do Bogdy pelo `deluxe.json`/`LEEME.md` do pacote novo.

Saíram da lista em 01/01/2027 (pastas e saves continuam no disco, só somem do launcher): DarlingLucia, LarpCity e Yotikz.

## Funções

- **Jogar**: cards dos ports com versão, data da última atualização, FPS médio medido nos logs (mundo aberto) **com a versão em que foi medido** — média de versão antiga, com a atual ainda sem medir, fica **em amarelo** e a média anterior aparece com a diferença —, **status dos shaders** (prontos / falta compilar / compila na 1ª abertura, pelo cache real de cada port), **tempo jogado** e **selo do ranking PortWatch** ao vivo (se o site cair, mostra o último dado salvo com a data). **Ao abrir, os cards começam pelo maior desempenho nos testes desde a última abertura**; arraste para reordenar na hora, clique para ver o histórico de FPS do port.
- **Atualizar todos os ports**: botão no canto superior direito. Ao abrir, o launcher verifica as fontes oficiais em paralelo, **incluindo versão de teste/prerelease** (port é tudo versão de teste). Sem update o botão fica apagado; com update, acende em roxo mostrando quantos são. Antes de baixar, confere o espaço livre em disco; preserva save, mods e configs e confere o SHA-256 quando publicado. Se uma fonte cair (ex.: bloqueio DMCA no GitHub), o aviso é claro e os outros ports seguem.
- **Compilar todos**: ao lado do Atualizar todos, mesmo padrão aceso/apagado. Compila os shaders em fila nos ports com mecanismo oficial (hoje o Bogdy); quem já está pronto ou compila na 1ª abertura é pulado, com o motivo. Durante a compilação, o card mostra a barra animada com quantos shaders já foram, quantos faltam e a porcentagem.
- **O que mudou**: na aba Atualizações, notas da versão mais nova de cada port sem sair do launcher; ao atualizar, as notas aparecem antes, com confirmação. Espaço livre dos discos visível na mesma aba.
- **Histórico de FPS e comparador**: sessões reais dos logs, com data e versão, gráfico com a linha da meta (30 de base + FG 2× = 60) e tabela lado a lado. Sem medição, mostra "sem medição" em vez de inventar número.
- **Gráficos**: ajustes por port direto nos arquivos de config dele, bloqueados com o jogo aberto, e **presets prontos** (Qualidade / Equilibrado / Desempenho 60), respeitando o que cada port suporta — FSR na maior versão que ele tiver, sem forçar trocando arquivo.
- **Save**: sincroniza o save mais novo entre todos os ports e o save-mestre. Ao fechar o jogo, se o save mudou, oferece sincronizar; nunca sobrescreve save mais novo de outro port e, em conflito, pergunta em vez de decidir sozinho.
- **Pastas**: onde fica o jogo e cada port neste PC, com **Verificar tudo**. Trocar a pasta do jogo atualiza a referência nas configs dos ports.
- **Mods**: três vistas — **Meus mods** (listar, ligar/desligar renomeando para `.off`, adicionar `.dll`/`.asi`, abrir a pasta, remover), **Atualizador** (mods conhecidos conferidos na fonte oficial do autor, atualizar por mod ou todos, preservando ligado/desligado) e **Catálogo de sites** (sites famosos de mods de GTA 6 + lista ordenável por mais recentes/mais baixados).
- **Tradutor de última sessão**: lê o log do port e explica em português, sem chute — fechamento normal vira "fechou normalmente, sem erro" com resumo; causa só com a linha de evidência do log.
- **Avisos de versão nova**: mesmo com o launcher fechado, uma tarefa do Windows avisa quando sai versão nova de port, sem repetir o mesmo aviso. Liga/desliga na aba Atualizações.
- **Port morto**: port há mais de 3 dias sem atualização **e** fora do PortWatch gera aviso ao abrir, perguntando se quer apagar (preservando o save).
- **Janela**: redimensionável e maximizável, layout responsivo (ultrawide 3440×1440, 1920×1080 e janelas menores, com rolagem quando precisa), lembra tamanho, posição e estado maximizado.

- **v1.3.0**: canário de log/save com candidatos para confirmar caminho novo; catálogo remoto de fontes; proteção do save-mestre com snapshots (últimos 10); health-check depois de atualizar/baixar; engasgos no card; aviso do Windows a cada item terminado e resumo do lote; exportar/importar configuração (aba Pastas); jogar com cópia do save para testar versão nova sem risco; cadeado para fixar a versão de um port; botão Copiar diagnóstico (aba Pastas).

## Backup: só o save

Regra do dono: **não há backup de pasta de port nem de config** — atualizar um port não cria cópia da pasta antiga. A única coisa com backup é o **save**, mantendo só o mais recente para não gastar espaço. O auto-update do launcher segue a mesma ideia: o exe antigo é apagado na abertura seguinte e a sua configuração não é tocada.

Cada port é baixado da fonte oficial dele (GitHub ou a casa oficial no git.gtahub.st, conforme o projeto), sempre na versão mais nova, incluindo prerelease/teste.

## Como compilar

Um arquivo C# só, .NET Framework 4, sem dependências:

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:GTA6-Ports.exe ^
  /reference:System.Windows.Forms.dll /reference:System.Drawing.dll ^
  /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll ^
  /win32icon:vi.ico Launcher.cs
```

A versão do launcher fica na constante `VersaoLauncher.Atual` no começo do `Launcher.cs` (e nos atributos de assembly logo abaixo). Cada release nova sobe esse número, ganha a tag `v<versão>` e publica `GTA6-Ports.exe` + `GTA6-Ports.exe.sha256` como assets — é assim que o botão "Atualizar o launcher" enxerga a versão nova.
