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

- **Jogar**: cards dos 6 ports com versão, data da última atualização, FPS médio da última sessão medido nos logs (mundo aberto), **status dos shaders** (prontos / falta compilar / compila na 1ª abertura, detectado pelo cache real de cada port), **tempo jogado** por port e **selo do ranking PortWatch** (posição e nota de portwatch-vi.xyz; se o site cair, mostra o último dado salvo com a data). Um botão só por card: **Jogar**, **Baixar** ou **Atualizar**. **Arraste os cards** para reordenar (a ordem fica salva); clique num card para abrir o detalhe dele.
- **Histórico de FPS**: clique num card e veja as últimas sessões daquele port (data, FPS médio e versão medida) em gráfico de barras com a linha da meta (30 de base + FG 2x = 60) e em lista. Sessões antigas entram só se os logs ainda tiverem; sem medição, mostra "sem medição" em vez de inventar.
- **Comparador de ports**: botão na tela Jogar; tabela lado a lado com a última média de cada port, data e versão de cada medição, sessões, tempo jogado e PortWatch, para comparar na mesma rota com honestidade.
- **Atualizar todos os ports**: botão no canto superior direito; verifica as fontes oficiais e só baixa quem tem versão nova de verdade, **incluindo versão de teste/prerelease**. Antes de baixar, confere o **espaço livre em disco** e bloqueia com aviso claro se não couber (download + extração, com folga). Preserva save, mods e configs e confere o hash SHA-256 quando publicado.
- **O que mudou**: na aba Atualizações, botão por port com as notas da versão mais nova da fonte oficial, sem sair do launcher; ao clicar em Atualizar, as notas aparecem antes, com confirmação.
- **Espaço livre** dos discos (C: e D:) visível na aba Atualizações.
- **Preparar shaders**: botão por port na aba Atualizações, com progresso em janela própria (%, tempo, log salvo, cancelar), usando o mecanismo oficial de cada port e o cache certo dele. **Compilar shaders de todos** faz a fila dos que faltam, um por vez, pulando os prontos; Clancy e larp-more-better compilam na primeira abertura. Se o **driver da GPU mudar**, o launcher avisa e oferece abrir a fila.
- **Avisos de versão nova**: mesmo com o launcher fechado, uma tarefa do Windows (`GTA6-Ports-AvisoVersao`, a cada 6h, rodando o próprio exe com `--checar-versoes`) avisa por notificação quando sai versão nova de verdade (incluindo prerelease), sem repetir o mesmo aviso. Liga/desliga na aba Atualizações.
- **Tradutor de última sessão/erro**: botão na tela Jogar (e automático só quando o jogo fecha com erro de verdade): lê o log do port e explica em português, **sem chute** — fechamento normal vira "fechou normalmente, sem erro" com resumo da sessão (duração, quadros exibidos, pico de VRAM); uma causa só é listada com a **linha de evidência** do log; avisos reais (ex.: memória do Windows acima de 90% do limite) aparecem separados, sem serem apontados como causa do fechamento.
- **Gráficos**: ajustes por port direto nos arquivos de config dele, com bloqueio com o jogo aberto, e **presets prontos** — **Qualidade**, **Equilibrado** e **Desempenho 60** (perfil único de 23/12/2026: 3440x1440 ultrawide (exceto VODKA-RDNA: ultrawide quebrado no port desde a 1.4.2, 16:9 com barras pretas mesmo com o toggle ligado — issues #366/#418 do vodka-rdna), Series S/medium, FSR balanced no máximo, frame generation 2x, multidão/trânsito 40%, distância de desenho 50%, textura 1 nível abaixo, RT desligado onde o port permite; mira 60 FPS exibidos) — ajustando FSR, frame generation, RT e densidade de uma vez, respeitando o que cada port suporta. Inclui a versão do FSR onde o port tem seletor (Clancy `newest`, Bogdy e VODKA-RDNA até FSR 4, larp-amd FSR FG até 4.0).
- **Save**: sincroniza o save mais novo entre todos os ports e o save-mestre. **Ao fechar o jogo**, se o save mudou, o launcher oferece sincronizar para os outros ports; nunca sobrescreve um save mais novo de outro port e, se dois saves mudaram (conflito), pergunta em vez de decidir sozinho.
- **Pastas**: marque onde fica a pasta do jogo e a pasta de cada port em qualquer PC (config própria `launcher-config.json` ao lado do exe). Botão **Verificar tudo** confere os arquivos essenciais. Trocar a pasta do jogo atualiza a referência nas configs dos ports.
- **Mods**: listar, ligar/desligar (renomeando para `.off`), adicionar `.dll`/`.asi`, abrir a pasta e remover com confirmação. Ports sem loader de mods mostram aviso.
- **Janela**: redimensionável e maximizável, layout responsivo (ultrawide 3440×1440, 1920×1080 e janelas menores, com rolagem quando precisa), sidebar proporcional, DPI awareness; lembra tamanho, posição e estado maximizado.

## Backup: só o save

Regra do dono: **não há backup de pasta de port nem de config** — atualizar um port não cria cópia da pasta antiga (e backups antigos são apagados). A única coisa com backup é o **save**, mantendo só o mais recente para não gastar espaço.

O larp-amd não tem fonte oficial ativa (saiu do GitHub por DMCA), então o launcher não baixa nem atualiza ele automaticamente. Os VODKAs usam a casa reserva oficial no git.gtahub.st, com o GitHub de reserva.

## Como compilar

Um arquivo C# só, .NET Framework 4, sem dependências:

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:GTA6-Ports.exe ^
  /reference:System.Windows.Forms.dll /reference:System.Drawing.dll ^
  /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll ^
  /win32icon:vi.ico Launcher.cs
```

Na primeira abertura, confira a aba **Pastas** e ajuste os caminhos do seu PC.
