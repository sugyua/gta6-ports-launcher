// GTA 6 - Ports: launcher proprio do Marcio (versao 1.3.5)
// v1.3.5 (02/01/2027, relato dele com print): catalogo de mods nao
// se adaptava a janela (vista fixa 972x520 no canto, textos e
// botoes cortados no ultrawide) - LayoutMods refeito p/ as 3 vistas
// ocuparem a largura util, cards do catalogo com capa real do
// gtavimods + titulo + descricao abaixo + downloads, grade por
// largura da janela.
// v1.3.4 (02/01/2027): correcao da v1.3.3 - verificar mods/catalogo
// so depois da janela existir (thread nao toca rotulo sem handle).
// v1.3.3 (02/01/2027, pedidos dele 15:50/15:51): atualizador de mods
// na aba Mods (Real Car Logos, Local-Interactive, Exit Game e
// Protagonist Swap da fonte oficial do autor, hash quando publicado,
// preservando ligado/desligado, sem rebaixar) + catalogo de sites
// famosos de mods com lista do gtavimods ordenavel (mais recentes x
// mais baixados, downloads reais).
// v1.3.2 (02/01/2027, relato dele): FPS do WingVIn nao contava -
// o launcher procurava logs\\play.log(.err), mas o WingVIn grava
// logs\\<sessao>.log com linhas speed_log (sem draws). Le o log
// real (fallback play.log), engasgos pelo frames ms e carimba a
// versao da sessao pelo VERSION.txt anterior a ela.
// v1.3.1 (01/01/2027, pedido dele 18:18): progresso do save no
// launcher (% de conclusao total + missao, lidos do cabecalho do
// save; o % so da historia fica na parte cifrada e nao e exposto)
// e fim do falso conflito: saves identicos (mesma assinatura)
// vindos de sincronizacao nao sao conflito.
// v1.3.0 (01/01/2027, 10 ideias do Codex+Antigravity aprovadas):
// canario de log/save, catalogo remoto de fontes, protecao do
// save-mestre, health-check pos-update, engasgos no card, aviso
// por item terminado, exportar/importar config, jogar com copia
// do save, fixar versao por port e diagnostico copiavel.
// Auto-update: o botao "Atualizar o launcher" (barra lateral) confere
// a release mais nova em github.com/sugyua/gta6-ports-launcher, baixa
// o exe, confere o SHA-256 publicado, troca o exe atual (o antigo vira
// *-antigo.exe e e apagado na proxima abertura) e reinicia. A config
// (launcher-config.json: pastas, ordem, medias) nao e tocada.
// Abre os 10 ports (top 10 do PortWatch de 01/01/2027 que rodam em
// Windows/AMD, com o ReVive completando a lista), mexe nas
// configuracoes de grafico, verifica/baixa
// atualizacoes das fontes oficiais, sincroniza o save e mostra FPS.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("GTA 6 - Ports")]
[assembly: AssemblyProduct("GTA 6 - Ports Launcher")]
[assembly: AssemblyDescription("Launcher dos ports comunitarios do GTA 6 no Windows")]
[assembly: AssemblyVersion("1.3.5.0")]
[assembly: AssemblyFileVersion("1.3.5.0")]

// Versao do proprio launcher (27/12/2026, pedido do Marcio p/ o primo
// sempre ter a mesma versao que ele): subir aqui a cada release nova
// no GitHub, com a tag v<versao> e os assets GTA6-Ports.exe +
// GTA6-Ports.exe.sha256. Sem isso o auto-update nao enxerga a nova.
static class VersaoLauncher {
  public const string Atual = "1.3.5";
  public const string Repo = "sugyua/gta6-ports-launcher";
  // so p/ teste do auto-update (--versao-simulada=0.9.0): finge ser
  // uma versao antiga p/ a verificacao achar a release nova de verdade
  public static string Simulada = null;
  public static string Efetiva { get { return Simulada ?? Atual; } }
}

// Config propria do launcher: launcher-config.json ao lado do exe.
// Guarda a pasta do jogo e de cada port; padroes = instalacao do Marcio.
static class Config {
  public static Dictionary<string, string> Pastas = new Dictionary<string, string> {
    { "jogo", @"D:\Games\GTA6" },
    { "Clancy", @"D:\Games\GTA6\clancy" },
    { "Bogdy", @"D:\Games\GTA6\Bogd" },
    { "VODKA-RDNA", @"D:\Games\GTA6\vodka" },
    { "VODKA (OG)", @"D:\Games\GTA6\vodka-og" },
    { "larp-more-better", @"D:\Games\GTA6\larp-more-better" },
    { "DarlingLucia", @"D:\Games\GTA6\darling-lucia" },
    { "Kelvaroq", @"D:\Games\GTA6\kelvaroq" },
    { "LarpCity", @"D:\Games\GTA6\larpcity" },
    { "Kestrel-Next", @"D:\Games\GTA6\kestrel-next" },
    { "Darner", @"D:\Games\GTA6\darner" },
    { "Coroq", @"D:\Games\GTA6\coroq" },
    { "Yotikz", @"D:\Games\GTA6\yotikz" },
    { "vodka-continued", @"D:\Games\GTA6\vodka-continued" },
    { "Suspect", @"D:\Games\GTA6\suspect" },
    { "WingVIn", @"D:\Games\GTA6\wingvin" },
    { "mandy", @"D:\Games\GTA6\mandy" },
    { "ReVive", @"D:\Games\GTA6\revive" }
  };
  public static string Arquivo {
    get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "launcher-config.json"); }
  }
  public static void Carregar() {
    try {
      if (!File.Exists(Arquivo)) { Salvar(); return; }
      string txt = File.ReadAllText(Arquivo);
      foreach (Match mf in Regex.Matches(txt, "\"fps:([^\"]+)\"\\s*:\\s*\"([^\"]+)\""))
        FpsSalvo[mf.Groups[1].Value] = mf.Groups[2].Value;
      foreach (Match mf in Regex.Matches(txt, "\"upd:([^\"]+)\"\\s*:\\s*\"([^\"]+)\""))
        AtualizadoSalvo[mf.Groups[1].Value] = mf.Groups[2].Value;
      foreach (Match mf in Regex.Matches(txt,
          "\"((?:hist|fpsver|tempo|pw|notif|saveperguntado|release|mortoRecusado|fixado|caminhoLog|caminhoSave|engasgo|saude|canario|modver):[^\"]+|ordem|driver|tempoLogs|avisos|ultimaAbertura|ocultos|testeSave)\"\\s*:\\s*\"([^\"]*)\""))
        Extra[mf.Groups[1].Value] = mf.Groups[2].Value;
      var mj = Regex.Match(txt, "\"janela\"\\s*:\\s*\"([^\"]+)\"");
      if (mj.Success) Janela = mj.Groups[1].Value;
      foreach (string chave in new List<string>(Pastas.Keys)) {
        var m = Regex.Match(txt, "\"" + Regex.Escape(chave) + "\"\\s*:\\s*\"([^\"]+)\"");
        if (m.Success) Pastas[chave] = m.Groups[1].Value.Replace("\\\\", "\\");
      }
    } catch { }
  }
  public static Dictionary<string, string> FpsSalvo = new Dictionary<string, string>();
  // "upd:<port>": "versao|yyyy-MM-dd HH:mm" (horario local da versao instalada)
  public static Dictionary<string, string> AtualizadoSalvo = new Dictionary<string, string>();
  public static string Janela = ""; // "x,y,largura,altura,maximizada(0/1)"
  // hist:<port> sessoes de FPS, fpsver:<port> media mais recente
  // de cada versao testada, tempo:<port> minutos jogados,
  // pw:<port> ranking PortWatch, ordem dos cards, driver da GPU,
  // notif:<port> ultima versao avisada, avisos ligado/desligado,
  // release:<port> data da ultima release na fonte oficial,
  // mortoRecusado:<port> data em que ele disse Nao p/ apagar o port,
  // ocultos: ports fora do launcher (apagados/reserva ainda nao usada)
  public static Dictionary<string, string> Extra = new Dictionary<string, string>();
  public static string ExtraDe(string chave, string padrao) {
    string v; return Extra.TryGetValue(chave, out v) ? v : padrao;
  }
  static readonly object Trava = new object();
  public static void Salvar() {
    lock (Trava) {
    var sb = new StringBuilder();
    sb.AppendLine("{");
    int i = 0;
    foreach (var kv in Pastas) {
      sb.AppendLine("  \"" + kv.Key + "\": \"" + kv.Value.Replace("\\", "\\\\") + "\"" +
        (++i < Pastas.Count ? "," : ""));
    }
    foreach (var kv in FpsSalvo)
      sb.AppendLine("  ,\"fps:" + kv.Key + "\": \"" + kv.Value + "\"");
    foreach (var kv in AtualizadoSalvo)
      sb.AppendLine("  ,\"upd:" + kv.Key + "\": \"" + kv.Value + "\"");
    if (Janela != "") sb.AppendLine("  ,\"janela\": \"" + Janela + "\"");
    foreach (var kv in Extra)
      sb.AppendLine("  ,\"" + kv.Key + "\": \"" +
        kv.Value.Replace("\\", "\\\\").Replace("\"", "'") + "\"");
    sb.AppendLine("}");
    File.WriteAllText(Arquivo, sb.ToString(), new UTF8Encoding(false));
    }
  }
}

static class Caminhos {
  public static string AppData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
  public static string LocalAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
  public static string JogoDir { get { return Config.Pastas["jogo"]; } }
  public static string ClancyDir { get { return Config.Pastas["Clancy"]; } }
  public static string BogdyDir { get { return Config.Pastas["Bogdy"]; } }
  public static string VodkaDir { get { return Config.Pastas["VODKA-RDNA"]; } }
  public static string VodkaOgDir { get { return Config.Pastas["VODKA (OG)"]; } }
  public static string LmbDir { get { return Config.Pastas["larp-more-better"]; } }
  public static string DarlingDir { get { return Config.Pastas["DarlingLucia"]; } }
  public static string KelvaroqDir { get { return Config.Pastas["Kelvaroq"]; } }
  public static string LarpCityDir { get { return Config.Pastas["LarpCity"]; } }
  public static string KestrelDir { get { return Config.Pastas["Kestrel-Next"]; } }
  public static string DarnerDir { get { return Config.Pastas["Darner"]; } }
  public static string ReviveDir { get { return Config.Pastas["ReVive"]; } }
  public static string CoroqDir { get { return Config.Pastas["Coroq"]; } }
  public static string YotikzDir { get { return Config.Pastas["Yotikz"]; } }
  public static string VodkaContDir { get { return Config.Pastas["vodka-continued"]; } }
  public static string SuspectDir { get { return Config.Pastas["Suspect"]; } }
  public static string WingVInDir { get { return Config.Pastas["WingVIn"]; } }
  public static string MandyDir { get { return Config.Pastas["mandy"]; } }
  public static string CoroqJson { get { return AppData + @"\Coroq\graphics.json"; } }
  public static string ClancyIni { get { return ClancyDir + @"\launcher.ini"; } }
  public static string ClancySettings { get { return ClancyDir + @"\data\7952987A\settings.ini"; } }
  public static string VodkaJson { get { return AppData + @"\app.vglalala.vodka-rdna\launcher-config.json"; } }
  public static string VodkaSettings { get { return JogoDir + @"\data\7952987A\settings.ini"; } }
  // Bogdy 3.5 (deluxe, 31/12/2026) mudou dados/log/cache p/
  // VIctoryBogdy\deluxe\; versoes antigas usavam VIctoryBogdy\ direto.
  // Prefere o deluxe quando existe, senao cai no caminho antigo.
  public static string BogdyRaiz {
    get {
      string deluxe = LocalAppData + @"\VIctoryBogdy\deluxe";
      return Directory.Exists(deluxe) ? deluxe
        : LocalAppData + @"\VIctoryBogdy";
    }
  }
  public static string BogdySettings { get { return BogdyRaiz + @"\data\7952987A\settings.ini"; } }
  public static string KelvaroqJson { get { return AppData + @"\Kelvaroq\graphics.json"; } }
  public static string LarpCityOptions { get { return LarpCityDir + @"\options.ini"; } }
  public static string KestrelSettings { get { return KestrelDir + @"\data\7952987A\settings.ini"; } }
  public static string VodkaOgJson { get { return AppData + @"\app.skuza.vodka\launcher-config.json"; } }
  public static string VodkaOgSettings { get { return VodkaOgDir + @"\data\7952987A\settings.ini"; } }
  public static string LmbToml { get { return LmbDir + @"\lmb.toml"; } }
  // vodka-continued em modo portatil (vodka-portable.txt ao lado do
  // launcher dele): config e settings dentro da pasta do port
  public static string VodkaContJson { get { return VodkaContDir + @"\launcher-config.json"; } }
  public static string VodkaContSettings { get { return VodkaContDir + @"\data\7952987A\settings.ini"; } }
}

static class Util {
  public static bool JogoAberto() {
    string[] nomes = { "game_scarlett_master", "clancy", "vodka", "victory-amd",
      "larp", "larp-launcher", "vodka-launcher", "darner", "kelvaroq-engine",
      "Kelvaroq", "kestrel-next", "DarlingLucia", "larpcity-launcher",
      "revive", "revive-runtime", "coroq", "coroq-desktop", "yotikz", "Yotikz",
      "vodka-continued", "vodka-continued-launcher", "Suspect-Launcher",
      "suspect-native", "WingVIn", "mandy-launcher", "leonida" };
    foreach (string n in nomes) {
      try { if (Process.GetProcessesByName(n).Length > 0) return true; } catch { }
    }
    return false;
  }
  // Regra do Marcio (22/12/2026, vale mais que a anterior): apagar todos
  // os backups de port e nao fazer mais backup de port nem de config.
  // A unica coisa que pode ter backup e o save dele (saves-backup-*,
  // mantendo so o mais recente para nao gastar espaco).
  public static void LimparBackupsAntigos(string pastaBase, string manter) {
    try {
      string pai = Path.GetDirectoryName(pastaBase);
      string nome = Path.GetFileName(pastaBase);
      if (pai == null || !Directory.Exists(pai)) return;
      var backups = new List<string>(Directory.GetDirectories(pai, nome + "-backup-*"));
      backups.Sort();
      if (manter == null && backups.Count > 0) manter = backups[backups.Count - 1];
      foreach (string d in backups) {
        if (manter != null && string.Equals(d, manter, StringComparison.OrdinalIgnoreCase)) continue;
        try { Directory.Delete(d, true); } catch { }
      }
    } catch { }
  }
  public static string LerIni(string arquivo, string chave) {
    if (!File.Exists(arquivo)) return "";
    foreach (string linha in File.ReadAllLines(arquivo)) {
      string t = linha.Trim();
      if (t.StartsWith(";") || t.StartsWith("#") || t.StartsWith("[")) continue;
      int i = t.IndexOf('=');
      if (i > 0 && t.Substring(0, i).Trim() == chave) return t.Substring(i + 1).Trim();
    }
    return "";
  }
  public static void EscreverIni(string arquivo, string chave, string valor) {
    string[] linhas = File.ReadAllLines(arquivo);
    bool achou = false;
    for (int n = 0; n < linhas.Length; n++) {
      string t = linhas[n].Trim();
      if (t.StartsWith(";") || t.StartsWith("#") || t.StartsWith("[")) continue;
      int i = t.IndexOf('=');
      if (i > 0 && t.Substring(0, i).Trim() == chave) {
        linhas[n] = chave + " = " + valor;
        achou = true;
        break;
      }
    }
    if (!achou) {
      var lista = new List<string>(linhas);
      lista.Add(chave + " = " + valor);
      linhas = lista.ToArray();
    }
    File.WriteAllLines(arquivo, linhas, new UTF8Encoding(false));
  }
  public static string LerJson(string arquivo, string chave) {
    if (!File.Exists(arquivo)) return "";
    string txt = File.ReadAllText(arquivo);
    var m = Regex.Match(txt, "\"" + chave + "\"\\s*:\\s*(\"[^\"]*\"|true|false|[0-9.]+)");
    if (!m.Success) return "";
    return m.Groups[1].Value.Trim('"');
  }
  public static void EscreverJson(string arquivo, string chave, string valor, bool numeroOuBool) {
    string txt = File.ReadAllText(arquivo);
    string novo = numeroOuBool ? valor : "\"" + valor + "\"";
    txt = Regex.Replace(txt, "(\"" + chave + "\"\\s*:\\s*)(\"[^\"]*\"|true|false|[0-9.]+)",
      delegate(Match m) { return m.Groups[1].Value + novo; }, RegexOptions.None, TimeSpan.FromSeconds(5));
    // JSON sem BOM: BOM quebra o launcher do VODKA
    File.WriteAllText(arquivo, txt, new UTF8Encoding(false));
  }
  // WebClient padrao nao tem timeout: conexao travada pendurava a
  // atualizacao pra sempre. Timeout aqui e de travamento (sem dados
  // por 60s), nao do download inteiro - pacote grande e lento segue.
  public class ClienteDownload : WebClient {
    protected override WebRequest GetWebRequest(Uri uri) {
      WebRequest pedido = base.GetWebRequest(uri);
      pedido.Timeout = 30000;
      var http = pedido as HttpWebRequest;
      if (http != null) http.ReadWriteTimeout = 60000;
      return pedido;
    }
  }
  public static string BaixarTexto(string url) {
    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
    var pedido = (HttpWebRequest)WebRequest.Create(url);
    pedido.UserAgent = "GTA6-Ports-Launcher";
    pedido.Accept = "application/vnd.github+json";
    // git.gtahub.st anda lento (10s+): timeout curto fazia a
    // verificacao falhar em ports que estavam no ar
    pedido.Timeout = 20000;
    pedido.ReadWriteTimeout = 20000;
    using (var resposta = (HttpWebResponse)pedido.GetResponse())
    using (var leitor = new StreamReader(resposta.GetResponseStream()))
      return leitor.ReadToEnd();
  }
  public static string Sha256(string arquivo) {
    using (var sha = SHA256.Create())
    using (var fs = File.OpenRead(arquivo)) {
      var sb = new StringBuilder();
      foreach (byte b in sha.ComputeHash(fs)) sb.Append(b.ToString("x2"));
      return sb.ToString();
    }
  }
  public static void CopiarPasta(string origem, string destino) {
    Directory.CreateDirectory(destino);
    foreach (string f in Directory.GetFiles(origem))
      File.Copy(f, Path.Combine(destino, Path.GetFileName(f)), true);
    foreach (string d in Directory.GetDirectories(origem))
      CopiarPasta(d, Path.Combine(destino, Path.GetFileName(d)));
  }
  public static long EspacoLivre(string pasta) {
    try {
      string raiz = Path.GetPathRoot(Path.GetFullPath(pasta));
      return new DriveInfo(raiz).AvailableFreeSpace;
    } catch { return -1; }
  }
  public static string FormatarBytes(long bytes) {
    if (bytes < 0) return "?";
    if (bytes >= 1073741824L) return (bytes / 1073741824.0).ToString("0.0",
      System.Globalization.CultureInfo.InvariantCulture).Replace(".", ",") + " GB";
    return (bytes / 1048576.0).ToString("0",
      System.Globalization.CultureInfo.InvariantCulture) + " MB";
  }
  // arquivo mais novo dentro da pasta (cache de shader tem milhares)
  public static DateTime MaisNovoEm(string pasta, out int arquivos) {
    arquivos = 0;
    DateTime maisNovo = DateTime.MinValue;
    try {
      if (!Directory.Exists(pasta)) return maisNovo;
      foreach (string f in Directory.GetFiles(pasta, "*", SearchOption.AllDirectories)) {
        arquivos++;
        DateTime t = File.GetLastWriteTime(f);
        if (t > maisNovo) maisNovo = t;
        if (arquivos > 20000) break;
      }
    } catch { }
    return maisNovo;
  }
  // sessoes de FPS de um log: { "yyyy-MM-dd HH:mm", "fps", minutos }
  // separa por marcador de sessao e por pausa longa entre amostras;
  // mediana so do mundo aberto (draws > 3000), como no card.
  public static List<string[]> FpsSessoes(string log) {
    var resultado = new List<string[]>();
    try {
      if (log == null || !File.Exists(log)) return resultado;
      var amostras = new List<KeyValuePair<DateTime, double>>();
      Action fecharSessao = () => {
        int comeco = 0;
        for (int i = 1; i <= amostras.Count; i++) {
          if (i < amostras.Count &&
              (amostras[i].Key - amostras[i - 1].Key).TotalMinutes <= 25) continue;
          if (i - comeco >= 5) {
            var valores = new List<double>();
            for (int j = comeco; j < i; j++) valores.Add(amostras[j].Value);
            valores.Sort();
            int minutos = (int)Math.Round(
              (amostras[i - 1].Key - amostras[comeco].Key).TotalMinutes);
            resultado.Add(new[] {
              amostras[comeco].Key.ToString("yyyy-MM-dd HH:mm"),
              valores[valores.Count / 2].ToString("0.0",
                System.Globalization.CultureInfo.InvariantCulture),
              minutos.ToString() });
          }
          comeco = i;
        }
        amostras.Clear();
      };
      foreach (string linhaBruta in File.ReadLines(log)) {
        if (linhaBruta.Contains("SESSION START") ||
            (linhaBruta.Contains("[launcher] Play ") &&
             linhaBruta.Contains(".exe"))) {
          fecharSessao();
          continue;
        }
        if (!linhaBruta.Contains(" fps,")) continue;
        string linha = Regex.Replace(linhaBruta, "\x1b\\[[0-9;]*m", "");
        var m = Regex.Match(linha,
          @"(\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2})[^\n]*?([\d.]+) fps,[^\n]*?(\d+) draws");
        if (!m.Success) {
          // WingVIn/PengVIn: "speed_log: speed: X fps, 1% low Y,
          // frames Z ms" a cada ~30 s, sem draws - mediana da sessao
          m = Regex.Match(linha,
            @"(\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2})[^\n]*?speed_log: speed: ([\d.]+) fps,");
          if (!m.Success) continue;
        } else if (int.Parse(m.Groups[3].Value) <= 3000) continue;
        DateTime quando;
        if (!DateTime.TryParse(m.Groups[1].Value,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AdjustToUniversal, out quando)) continue;
        amostras.Add(new KeyValuePair<DateTime, double>(quando.ToLocalTime(),
          double.Parse(m.Groups[2].Value,
            System.Globalization.CultureInfo.InvariantCulture)));
      }
      fecharSessao();
    } catch { }
    return resultado;
  }
  // tamanho total + arquivos de uma pasta (save-mestre, protecao)
  public static long TamanhoPasta(string pasta, out int arquivos) {
    arquivos = 0; long total = 0;
    try {
      if (!Directory.Exists(pasta)) return 0;
      foreach (string f in Directory.GetFiles(pasta, "*", SearchOption.AllDirectories)) {
        arquivos++;
        try { total += new FileInfo(f).Length; } catch { }
      }
    } catch { }
    return total;
  }
  // engasgos da ultima sessao do log (v1.3.0): % das amostras de
  // mundo aberto (draws > 3000) com quadro medio acima de 33,3 ms
  // (abaixo de 30 FPS de base). Amostra do log e media de ~5 s, nao
  // quadro a quadro: e o sinal honesto que o log permite.
  public static double? EngasgosUltimaSessao(string log, out int amostras) {
    amostras = 0;
    try {
      if (log == null || !File.Exists(log)) return null;
      var msPorSessao = new List<List<double>>();
      var atual = new List<double>();
      foreach (string linhaBruta in File.ReadLines(log)) {
        if (linhaBruta.Contains("SESSION START") ||
            (linhaBruta.Contains("[launcher] Play ") && linhaBruta.Contains(".exe"))) {
          if (atual.Count > 0) msPorSessao.Add(atual);
          atual = new List<double>();
          continue;
        }
        if (!linhaBruta.Contains(" fps,")) continue;
        string linha = Regex.Replace(linhaBruta, "\x1b\\[[0-9;]*m", "");
        var m = Regex.Match(linha, @"([\d.]+) fps,\s*([\d.]+) ms/frame[^\n]*?(\d+) draws");
        if (!m.Success) {
          // WingVIn: quadro medio vem em "frames Z ms"
          m = Regex.Match(linha,
            @"speed_log: speed: [\d.]+ fps,[^\n]*?frames ([\d.]+) ms");
          if (!m.Success) continue;
          double msW;
          if (double.TryParse(m.Groups[1].Value,
              System.Globalization.NumberStyles.Float,
              System.Globalization.CultureInfo.InvariantCulture, out msW))
            atual.Add(msW);
          continue;
        }
        if (int.Parse(m.Groups[3].Value) <= 3000) continue;
        double ms;
        if (double.TryParse(m.Groups[2].Value,
            System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out ms))
          atual.Add(ms);
      }
      if (atual.Count > 0) msPorSessao.Add(atual);
      for (int i = msPorSessao.Count - 1; i >= 0; i--) {
        if (msPorSessao[i].Count < 5) continue;
        int ruins = 0;
        foreach (double ms in msPorSessao[i]) if (ms > 33.3) ruins++;
        amostras = msPorSessao[i].Count;
        return 100.0 * ruins / amostras;
      }
      return null;
    } catch { return null; }
  }
  public static double? FpsMediano(string log) {
    try {
      if (!File.Exists(log)) return null;
      // log grande (ex.: Bogdy deluxe, 23 MB): a mediana do rabo de
      // 4 MB e so do trecho final; usa a ultima sessao inteira.
      if (new FileInfo(log).Length > 4 * 1024 * 1024) {
        var sessoes = FpsSessoes(log);
        if (sessoes.Count > 0)
          return double.Parse(sessoes[sessoes.Count - 1][1],
            System.Globalization.CultureInfo.InvariantCulture);
      }
      string txt;
      using (var fs = File.OpenRead(log)) {
        long inicio = Math.Max(0, fs.Length - 4 * 1024 * 1024);
        fs.Seek(inicio, SeekOrigin.Begin);
        using (var sr = new StreamReader(fs)) txt = sr.ReadToEnd();
      }
      txt = Regex.Replace(txt, "\x1b\\[[0-9;]*m", "");
      // So a ultima sessao com amostras: logs dos VODKAs acumulam sessoes
      // antigas e a mediana do historico inteiro nao e a da sessao atual.
      var inicios = new List<int> { 0 };
      foreach (Match m in Regex.Matches(txt, @"\[launcher\] Play [^\n]*\.exe|SESSION START"))
        inicios.Add(m.Index);
      for (int sIdx = inicios.Count - 1; sIdx >= 0; sIdx--) {
        int ini = inicios[sIdx];
        int fim = sIdx + 1 < inicios.Count ? inicios[sIdx + 1] : txt.Length;
        string seg = txt.Substring(ini, fim - ini);
        var valores = new List<double>();
        foreach (Match m in Regex.Matches(seg, @"([\d.]+) fps,[^\n]*?(\d+) draws")) {
          int draws = int.Parse(m.Groups[2].Value);
          if (draws > 3000) valores.Add(double.Parse(m.Groups[1].Value,
            System.Globalization.CultureInfo.InvariantCulture));
        }
        foreach (Match m in Regex.Matches(seg,
            @"speed_log: speed: ([\d.]+) fps,"))
          valores.Add(double.Parse(m.Groups[1].Value,
            System.Globalization.CultureInfo.InvariantCulture));
        if (valores.Count >= 5) {
          valores.Sort();
          return valores[valores.Count / 2];
        }
      }
      return null;
    } catch { return null; }
  }
}

class Campo {
  public string Rotulo, Arquivo, Chave;
  public string[] Opcoes;
  public bool Json, JsonBool, Toml;
  public ComboBox Combo;
  public Campo(string r, string a, string c, string[] o) { Rotulo = r; Arquivo = a; Chave = c; Opcoes = o; }
  public string Ler() {
    string v = Json ? Util.LerJson(Arquivo, Chave) : Util.LerIni(Arquivo, Chave);
    return Toml ? v.Trim('"') : v;
  }
  public void Salvar() {
    string v = Combo.Text.Trim();
    if (v == "" || v == Ler()) return;
    // config que o port so cria na 1a abertura: cria vazia p/ nao quebrar
    if (!File.Exists(Arquivo)) {
      Directory.CreateDirectory(Path.GetDirectoryName(Arquivo));
      File.WriteAllText(Arquivo, Json ? "{}" : "", new UTF8Encoding(false));
    }
    if (Json) Util.EscreverJson(Arquivo, Chave, v, JsonBool);
    else if (Toml) Util.EscreverIni(Arquivo, Chave, "\"" + v + "\"");
    else Util.EscreverIni(Arquivo, Chave, v);
  }
}


// ---------- tema visual (Vice City premium: preto, roxo, rosa, dourado) ----------
static class Tema {
  public static Color Fundo = Color.FromArgb(18, 19, 22);
  public static Color Sidebar = Color.FromArgb(18, 18, 26);
  public static Color Cartao = Color.FromArgb(27, 28, 33);
  public static Color CartaoHover = Color.FromArgb(36, 37, 44);
  public static Color Borda = Color.FromArgb(58, 59, 64);
  public static Color Texto = Color.FromArgb(242, 241, 238);
  public static Color Suave = Color.FromArgb(170, 169, 165);
  public static Color Dourado = Color.FromArgb(232, 190, 84);
  public static Color Rosa = Color.FromArgb(255, 45, 120);
  public static Color Roxo = Color.FromArgb(124, 58, 237);
  public static Font F(float tam, bool negrito) {
    return new Font("Segoe UI", tam, negrito ? FontStyle.Bold : FontStyle.Regular);
  }
  public static System.Drawing.Drawing2D.GraphicsPath Arredondado(Rectangle r, int raio) {
    var p = new System.Drawing.Drawing2D.GraphicsPath();
    int d = raio * 2;
    p.AddArc(r.X, r.Y, d, d, 180, 90);
    p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
    p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
    p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
    p.CloseFigure();
    return p;
  }
  public static void Suavizar(Graphics g) {
    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
  }
}

// botao pilula desenhado a mao
class BotaoPilula : Control {
  public Action AoClicar;
  protected override void OnClick(EventArgs e) {
    base.OnClick(e);
    if (AoClicar != null) AoClicar();
  }
  public Color CorFundo = Tema.Rosa;
  public Color CorTexto = Color.White;
  public bool Apagado = false; // cinza/apagado, mas ainda clicavel
  bool hover, pressionado;
  public BotaoPilula() {
    SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
      ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    Cursor = Cursors.Hand;
    Font = Tema.F(11, true);
  }
  protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); }
  protected override void OnMouseLeave(EventArgs e) { hover = false; pressionado = false; Invalidate(); }
  protected override void OnMouseDown(MouseEventArgs e) { pressionado = true; Invalidate(); }
  protected override void OnMouseUp(MouseEventArgs e) { pressionado = false; Invalidate(); }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics;
    Tema.Suavizar(g);
    g.Clear(Parent != null ? Parent.BackColor : Tema.Fundo);
    var r = new Rectangle(0, 0, Width - 1, Height - 1);
    Color c = !Enabled || Apagado ? Color.FromArgb(60, 60, 74)
      : pressionado ? ControlPaint.Dark(CorFundo, 0.15f)
      : hover ? ControlPaint.Light(CorFundo, 0.18f) : CorFundo;
    using (var caminho = Tema.Arredondado(r, Height / 2))
    using (var pincel = new System.Drawing.Drawing2D.LinearGradientBrush(r, c,
        ControlPaint.Dark(c, 0.25f), 90f)) {
      g.FillPath(pincel, caminho);
    }
    var cor = Enabled && !Apagado ? CorTexto : Tema.Suave;
    Font fonteUso = Font;
    var medida = TextRenderer.MeasureText(Text, Font);
    if (medida.Width > Width - 24 && medida.Width > 0)
      fonteUso = new Font(Font.FontFamily,
        Math.Max(7f, Font.Size * (Width - 24) / medida.Width), Font.Style);
    TextRenderer.DrawText(g, Text, fonteUso, r, cor,
      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
  }
}

// item de navegacao da sidebar
class NavItem : Control {
  public bool Ativo;
  bool hover;
  public NavItem(string texto) {
    Text = texto;
    SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
      ControlStyles.OptimizedDoubleBuffer, true);
    Cursor = Cursors.Hand;
    Font = Tema.F(12, true);
    Size = new Size(196, 48);
  }
  protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); }
  protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics;
    Tema.Suavizar(g);
    g.Clear(Parent != null ? Parent.BackColor : Tema.Sidebar);
    float escala = Math.Max(0.9f, Math.Min(1.25f, Height / 48f));
    var r = new Rectangle(0, 0, Width - 1, Height - 1);
    if (Ativo || hover) {
      using (var caminho = Tema.Arredondado(r, (int)(6 * escala)))
      using (var pincel = new SolidBrush(Ativo ? Color.FromArgb(44, 32, 64) : Color.FromArgb(30, 30, 42)))
        g.FillPath(pincel, caminho);
    }
    if (Ativo) {
      using (var pincel = new SolidBrush(Tema.Rosa))
        g.FillRectangle(pincel, 0, 10 * escala, 4 * escala, Height - 20 * escala);
    }
    using (var fonte = Tema.F(12 * escala, true))
    using (var pincel = new SolidBrush(Ativo ? Tema.Texto : Tema.Suave))
    using (var formato = new StringFormat()) {
      formato.LineAlignment = StringAlignment.Center;
      g.DrawString(Text, fonte, pincel,
        new RectangleF(22 * escala, 0, Width - 22 * escala, Height), formato);
    }
  }
}

// card de port sem espaco de imagem: faixa de cor fina, cabecalho
// compacto, FPS em destaque com barra da meta de 30 e botao largo.
class CardPort : Control {
  public string Nome, Sub, Versao, Selo, FpsTexto, DataFps, AtualizadoTexto;
  public string FpsAnteriorTexto = "";
  public string FpsRotulo = ""; // ex.: "Média v2.0.1"
  public double FpsValor = -1; // -1 = sem medicao
  public bool FpsAmarelo = false; // media de versao antiga, atual sem medir
  public string ShaderTexto = "", TempoTexto = "";
  public string EngasgoTexto = ""; // v1.3.0: % de amostras > 33,3 ms
  public bool Fixado = false;      // v1.3.0: versao fixada (cadeado)
  public BotaoPilula BotaoFixar;
  public int ShaderOk = -1; // 1 pronto, 0 falta compilar, -1 neutro
  // compilacao de shaders no card (pedido dele 25/12 16h40): animacao +
  // contagem real X de Y, faltando e porcentagem
  public bool Compilando = false, NaFilaShaders = false;
  // arrastar p/ reordenar (correcao 25/12): card arrastado e alvo do drop
  public bool ArrastandoVisual = false, AlvoArrasto = false, AlvoDepois = false;
  public long CompFeitos = -1, CompTotal = -1;
  public DateTime CompInicio = DateTime.MinValue;
  int faseAnimacao = 0;
  System.Windows.Forms.Timer relogioAnimacao;
  public void DefinirCompilacao(bool compilando, bool naFila, long feitos,
      long total, DateTime inicio) {
    bool mudou = Compilando != compilando || NaFilaShaders != naFila ||
      CompFeitos != feitos || CompTotal != total;
    Compilando = compilando; NaFilaShaders = naFila;
    CompFeitos = feitos; CompTotal = total; CompInicio = inicio;
    if ((compilando || naFila) && relogioAnimacao == null) {
      relogioAnimacao = new System.Windows.Forms.Timer();
      relogioAnimacao.Interval = 110;
      relogioAnimacao.Tick += (s2, e2) => { faseAnimacao++; Invalidate(); };
      relogioAnimacao.Start();
    } else if (!compilando && !naFila && relogioAnimacao != null) {
      relogioAnimacao.Stop(); relogioAnimacao.Dispose(); relogioAnimacao = null;
    }
    if (mudou) Invalidate();
  }
  public Color Cor1, Cor2;
  public BotaoPilula BotaoJogar;
  bool hover;
  public CardPort() {
    SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
      ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    Size = new Size(316, 246);
    BotaoJogar = new BotaoPilula();
    BotaoJogar.Text = "▶  JOGAR";
    BotaoJogar.Size = new Size(280, 44);
    BotaoJogar.Location = new Point(18, 188);
    Controls.Add(BotaoJogar);
    BotaoFixar = new BotaoPilula();
    BotaoFixar.Text = "🔓";
    BotaoFixar.CorFundo = Color.FromArgb(36, 37, 44);
    BotaoFixar.Size = new Size(46, 34);
    BotaoFixar.Location = new Point(252, 30);
    Controls.Add(BotaoFixar);
  }
  float Escala() {
    return Math.Max(0.92f, Math.Min(1.28f,
      Math.Min(Width / 262f, Height / 246f)));
  }
  protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); }
  protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); }
  protected override void OnResize(EventArgs e) {
    base.OnResize(e);
    if (BotaoJogar == null) return;
    float fs = Escala();
    int margem = (int)(18 * fs);
    int bh = (int)(44 * fs);
    BotaoJogar.Size = new Size(Width - margem * 2, bh);
    BotaoJogar.Location = new Point(margem, Height - bh - (int)(14 * fs));
    BotaoJogar.Font = Tema.F(11.5f * fs, true);
    if (BotaoFixar != null) {
      int bw = (int)(46 * fs), bh2 = (int)(34 * fs);
      BotaoFixar.Size = new Size(bw, bh2);
      BotaoFixar.Location = new Point(Width - margem - bw, (int)(26 * fs));
      BotaoFixar.Font = Tema.F(11f * fs, true);
      BotaoFixar.Text = Fixado ? "🔒" : "🔓";
      BotaoFixar.CorFundo = Fixado ? Tema.Roxo : Color.FromArgb(36, 37, 44);
    }
  }
  string Iniciais() {
    if (string.IsNullOrEmpty(Nome)) return "VI";
    var partes = Nome.Split(new char[] { ' ', '-', '(', ')' },
      StringSplitOptions.RemoveEmptyEntries);
    if (partes.Length >= 2)
      return ("" + partes[0][0] + partes[1][0]).ToUpper();
    return Nome.Substring(0, 1).ToUpper();
  }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics;
    Tema.Suavizar(g);
    g.Clear(Tema.Fundo);
    float fs = Escala();
    int margem = (int)(18 * fs);
    int larguraTexto = Width - margem * 2;
    var r = new Rectangle(0, 0, Width - 1, Height - 1);
    using (var caminho = Tema.Arredondado(r, (int)(10 * fs))) {
      using (var pincel = new SolidBrush(hover ? Tema.CartaoHover : Tema.Cartao))
        g.FillPath(pincel, caminho);
      // faixa fina na cor do port (identidade sem ocupar area de imagem)
      g.SetClip(caminho);
      var faixa = new Rectangle(0, 0, Width, Math.Max(4, (int)(6 * fs)));
      using (var pincel = new System.Drawing.Drawing2D.LinearGradientBrush(
          faixa, Cor1, Cor2, 0f))
        g.FillRectangle(pincel, faixa);
      g.ResetClip();
      Color corBorda = AlvoArrasto ? Tema.Roxo
        : (ArrastandoVisual || hover) ? Tema.Dourado : Tema.Borda;
      float espBorda = AlvoArrasto || ArrastandoVisual ? 3 : hover ? 2 : 1;
      using (var caneta = new Pen(corBorda, espBorda))
        g.DrawPath(caneta, caminho);
      if (AlvoArrasto) {
        // barra grossa no lado onde o card vai entrar (antes/depois)
        int xb = AlvoDepois ? Width - 7 : 3;
        using (var pincel = new SolidBrush(Tema.Roxo))
          g.FillRectangle(pincel, xb, 14, 4, Height - 28);
      }
    }
    // cabecalho: selo de cor com iniciais + nome/versao/dica
    int chip = (int)(42 * fs);
    int yTopo = (int)((string.IsNullOrEmpty(Selo) ? 16 : 30) * fs);
    if (!string.IsNullOrEmpty(Selo)) {
      string seloTopo = (Selo ?? "").Replace("% PORTWATCH", "%")
        .Replace("FORA DO RANKING PORTWATCH", "fora do ranking PortWatch")
        .Replace("PORTWATCH", "PortWatch");
      Texto(g, seloTopo.StartsWith("#") ? "PortWatch " + seloTopo : seloTopo,
        8.5f, true, Tema.Dourado, margem, 8 * fs, larguraTexto, 16 * fs,
        fs, true);
    }
    var rChip = new Rectangle(margem, yTopo + (int)(4 * fs), chip, chip);
    using (var caminho = Tema.Arredondado(rChip, (int)(10 * fs)))
    using (var pincel = new System.Drawing.Drawing2D.LinearGradientBrush(
        rChip, Cor1, Cor2, 45f))
      g.FillPath(pincel, caminho);
    Texto(g, Iniciais(), 13, true, Color.White, rChip.X, rChip.Y,
      rChip.Width, rChip.Height, fs, false, true);
    int xTexto = margem + chip + (int)(12 * fs);
    int larguraCab = Width - xTexto - margem - (int)(52 * fs);
    Texto(g, Nome, 17, true, Tema.Texto, xTexto, yTopo,
      larguraCab, 28 * fs, fs, false);
    string selo = (Selo ?? "").Replace("% PORTWATCH", "% PortWatch")
      .Replace("FORA DO RANKING PORTWATCH", "fora do ranking")
      .Replace("PORTWATCH", "PortWatch");
    string linhaVersao = string.IsNullOrEmpty(DataFps)
      ? "versão " + Versao
      : "v" + Versao + "  ·  medido " + DataFps;
    Texto(g, linhaVersao, 9.5f, true, Tema.Dourado, xTexto,
      yTopo + 28 * fs, larguraCab, 18 * fs, fs, false);
    Texto(g, Sub, 9, false, Tema.Suave, xTexto,
      yTopo + 46 * fs, larguraCab, 16 * fs, fs, false);
    // bloco de baixo ancorado no botao: status, atualizado, barra, FPS
    int yBotao = BotaoJogar != null ? BotaoJogar.Top : Height - (int)(58 * fs);
    int yAtualizado = yBotao - (int)(20 * fs);
    int yStatus = yAtualizado - (int)(18 * fs);
    int yBarra = yStatus - (int)(12 * fs);
    int yFps = yBarra - (int)(58 * fs);
    int yDivisor = yTopo + (int)(70 * fs);
    if (yDivisor < yFps - 8 * fs) {
      using (var caneta = new Pen(Color.FromArgb(46, 47, 54), 1))
        g.DrawLine(caneta, margem, yDivisor, Width - margem, yDivisor);
    }
    // FPS em destaque: numero grande a esquerda, rotulo/anterior a direita
    if (FpsValor >= 0) {
      Color corFps = FpsAmarelo ? Color.FromArgb(255, 214, 0) : Tema.Texto;
      string valor = FpsValor.ToString("0.0",
        System.Globalization.CultureInfo.InvariantCulture).Replace(".", ",");
      Texto(g, valor + " FPS", 23, true, corFps, margem, yFps,
        larguraTexto * 0.52f, 42 * fs, fs, false);
      float xDir = margem + larguraTexto * 0.52f;
      float larguraDir = larguraTexto * 0.48f;
      Texto(g, FpsRotulo, 10, true, corFps, xDir, yFps,
        larguraDir, 16 * fs, fs, true);
      if (FpsAmarelo)
        Texto(g, "⚠ medir versão nova", 8.5f, false,
          Color.FromArgb(255, 214, 0), xDir, yFps + 15 * fs,
          larguraDir, 15 * fs, fs, true);
      if (!string.IsNullOrEmpty(FpsAnteriorTexto))
        Texto(g, FpsAnteriorTexto, 8.5f, false, Tema.Suave, xDir,
          yFps + (FpsAmarelo ? 29 : 17) * fs, larguraDir, 15 * fs, fs, true);
      if (!string.IsNullOrEmpty(EngasgoTexto))
        Texto(g, EngasgoTexto, 8.5f, true,
          EngasgoTexto.Contains("⚠") ? Color.FromArgb(255, 176, 66) : Tema.Suave,
          xDir, yFps + (FpsAmarelo ? 42 : 31) * fs, larguraDir, 15 * fs, fs, true);
      // barra da meta: 30 de base (= 60 exibidos com FG 2x)
      int barraH = Math.Max(5, (int)(6 * fs));
      var rBarra = new Rectangle(margem, yBarra, larguraTexto, barraH);
      using (var caminho = Tema.Arredondado(rBarra, barraH / 2))
      using (var pincel = new SolidBrush(Color.FromArgb(46, 47, 54)))
        g.FillPath(pincel, caminho);
      double fracao = Math.Min(1.0, FpsValor / 30.0);
      int larguraFill = Math.Max(barraH, (int)(larguraTexto * fracao));
      var rFill = new Rectangle(margem, yBarra, larguraFill, barraH);
      using (var caminho = Tema.Arredondado(rFill, barraH / 2))
      using (var pincel = new System.Drawing.Drawing2D.LinearGradientBrush(
          rBarra, Cor1, Cor2, 0f))
        g.FillPath(pincel, caminho);
    } else {
      Texto(g, "sem medição ainda", 13, true, Tema.Suave, margem, yFps,
        larguraTexto, 30 * fs, fs, false);
      Texto(g, "jogue uma vez para medir o FPS", 9, false, Tema.Suave,
        margem, yFps + 30 * fs, larguraTexto, 18 * fs, fs, false);
    }
    if (Compilando || NaFilaShaders) {
      // barra animada (listras andando) + contagem real, sem inventar numero
      int barraH2 = Math.Max(7, (int)(9 * fs));
      var rBarra2 = new Rectangle(margem, yBarra - (int)(2 * fs), larguraTexto, barraH2);
      using (var caminho = Tema.Arredondado(rBarra2, barraH2 / 2))
      using (var pincel = new SolidBrush(Color.FromArgb(46, 47, 54)))
        g.FillPath(pincel, caminho);
      double fracao2 = (CompTotal > 0 && CompFeitos >= 0)
        ? Math.Min(1.0, (double)CompFeitos / CompTotal) : 0;
      int larguraFill2 = NaFilaShaders ? 0
        : Math.Max(barraH2, (int)(larguraTexto * fracao2));
      if (larguraFill2 > 0) {
        var rFill2 = new Rectangle(margem, rBarra2.Y, larguraFill2, barraH2);
        using (var caminho = Tema.Arredondado(rFill2, barraH2 / 2)) {
          g.SetClip(caminho);
          using (var pincel = new System.Drawing.Drawing2D.LinearGradientBrush(
              rBarra2, Cor1, Cor2, 0f))
            g.FillRectangle(pincel, rFill2);
          // listras claras andando = animacao visivel de que esta trabalhando
          int passo = Math.Max(10, (int)(14 * fs));
          int desloc = (faseAnimacao * 3) % (passo * 2);
          using (var pincel = new SolidBrush(Color.FromArgb(90, 255, 255, 255)))
            for (int x = margem - passo * 2 + desloc; x < margem + larguraFill2; x += passo)
              g.FillPolygon(pincel, new Point[] {
                new Point(x, rBarra2.Bottom), new Point(x + passo / 2, rBarra2.Bottom),
                new Point(x + passo, rBarra2.Top), new Point(x + passo / 2, rBarra2.Top) });
          g.ResetClip();
        }
      } else if (NaFilaShaders) {
        // na fila: ponto pulsante andando pela barra vazia
        int passo = Math.Max(10, (int)(14 * fs));
        int x = margem + (faseAnimacao * 4) % Math.Max(1, larguraTexto - passo);
        using (var pincel = new SolidBrush(Tema.Dourado))
          g.FillEllipse(pincel, x, rBarra2.Y + 1, barraH2 - 2, barraH2 - 2);
      }
      string rotuloComp;
      if (NaFilaShaders) rotuloComp = "⏳ shaders na fila para compilar";
      else if (CompTotal > 0 && CompFeitos >= 0) {
        double pct = 100.0 * CompFeitos / CompTotal;
        rotuloComp = "⚙ compilando shaders " +
          CompFeitos.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) +
          " de " + CompTotal.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) +
          " · faltam " + Math.Max(0, CompTotal - CompFeitos).ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) +
          " · " + pct.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace(".", ",") + "%";
      } else {
        string decorrido = CompInicio == DateTime.MinValue ? ""
          : " · há " + (int)(DateTime.Now - CompInicio).TotalMinutes + " min";
        rotuloComp = "⚙ compilando shaders..." + decorrido;
      }
      Texto(g, rotuloComp, 9, true, Color.FromArgb(255, 214, 0),
        margem, yStatus, larguraTexto, 20 * fs, fs, false);
    } else if (!string.IsNullOrEmpty(ShaderTexto)) {
      Color corShader = ShaderOk == 1 ? Color.FromArgb(80, 220, 140)
        : ShaderOk == 0 ? Color.FromArgb(255, 176, 66) : Tema.Suave;
      Texto(g, ShaderTexto + (string.IsNullOrEmpty(TempoTexto) ? "" : "   ·   " + TempoTexto),
        9, true, corShader, margem, yStatus, larguraTexto, 20 * fs, fs, false);
    }
    if (!string.IsNullOrEmpty(AtualizadoTexto))
      Texto(g, AtualizadoTexto, 9, false, Tema.Suave, margem, yAtualizado,
        larguraTexto, 20 * fs, fs, false);
  }
  static void Texto(Graphics g, string texto, float tamanho, bool negrito, Color cor,
      float x, float y, float largura, float altura, float escala, bool direita) {
    Texto(g, texto, tamanho, negrito, cor, x, y, largura, altura, escala,
      direita, false);
  }
  static void Texto(Graphics g, string texto, float tamanho, bool negrito, Color cor,
      float x, float y, float largura, float altura, float escala, bool direita,
      bool centro) {
    float tamanhoUso = tamanho * escala;
    using (var fonteTeste = Tema.F(tamanhoUso, negrito)) {
      float larguraTexto = g.MeasureString(texto, fonteTeste).Width;
      if (larguraTexto > largura && larguraTexto > 0)
        tamanhoUso = Math.Max(7f * escala, tamanhoUso * largura / larguraTexto);
    }
    using (var fonte = Tema.F(tamanhoUso, negrito))
    using (var pincel = new SolidBrush(cor))
    using (var formato = new StringFormat()) {
      formato.LineAlignment = StringAlignment.Center;
      if (centro) formato.Alignment = StringAlignment.Center;
      else if (direita) formato.Alignment = StringAlignment.Far;
      formato.Trimming = StringTrimming.EllipsisCharacter;
      formato.FormatFlags = StringFormatFlags.NoWrap;
      g.DrawString(texto, fonte, pincel,
        new RectangleF(x, y, largura, altura), formato);
    }
  }
}

// Janela de informacao: detalhe do port (com grafico de FPS das
// sessoes), comparador, notas da versao e tradutor de erro.
class JanelaInfo : Form {
  List<string[]> sessoesGrafico;
  public JanelaInfo(string titulo, string texto, List<string[]> sessoes)
      : this(titulo, texto, sessoes, 760) { }
  public JanelaInfo(string titulo, string texto, List<string[]> sessoes, int largura) {
    Text = titulo;
    ClientSize = new Size(largura, sessoes != null && sessoes.Count > 0 ? 620 : 520);
    MinimumSize = new Size(560, 380);
    StartPosition = FormStartPosition.CenterScreen;
    BackColor = Tema.Fundo;
    ForeColor = Tema.Texto;
    try {
      string ico = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "vi.ico");
      if (File.Exists(ico)) Icon = new Icon(ico);
    } catch { }
    var rotulo = new Label();
    rotulo.Text = titulo;
    rotulo.Font = Tema.F(16, true);
    rotulo.ForeColor = Tema.Texto;
    rotulo.Location = new Point(24, 16);
    rotulo.AutoSize = true;
    Controls.Add(rotulo);
    int topoTexto = 58;
    if (sessoes != null && sessoes.Count > 0) {
      sessoesGrafico = sessoes;
      var grafico = new Panel();
      grafico.Location = new Point(24, 58);
      grafico.Size = new Size(largura - 48, 190);
      grafico.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
      grafico.BackColor = Tema.Cartao;
      grafico.Paint += DesenharGrafico;
      Controls.Add(grafico);
      topoTexto = 262;
    }
    var caixa = new TextBox();
    caixa.Multiline = true;
    caixa.ReadOnly = true;
    caixa.ScrollBars = ScrollBars.Vertical;
    caixa.Location = new Point(24, topoTexto);
    caixa.Size = new Size(largura - 48, ClientSize.Height - topoTexto - 76);
    caixa.Anchor = AnchorStyles.Top | AnchorStyles.Bottom |
      AnchorStyles.Left | AnchorStyles.Right;
    caixa.BackColor = Color.FromArgb(10, 10, 13);
    caixa.ForeColor = Tema.Texto;
    caixa.BorderStyle = BorderStyle.None;
    caixa.Font = new Font("Consolas", 10);
    caixa.Text = texto;
    caixa.SelectionStart = 0;
    caixa.SelectionLength = 0;
    Controls.Add(caixa);
    var fechar = new Button();
    fechar.Text = "Fechar";
    fechar.Font = Tema.F(10.5f, true);
    fechar.Size = new Size(140, 42);
    fechar.Location = new Point(largura - 164, ClientSize.Height - 62);
    fechar.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
    fechar.BackColor = Tema.Roxo;
    fechar.ForeColor = Color.White;
    fechar.FlatStyle = FlatStyle.Flat;
    fechar.Click += (s2, e2) => Close();
    Controls.Add(fechar);
  }
  void DesenharGrafico(object sender, PaintEventArgs e) {
    var g = e.Graphics;
    Tema.Suavizar(g);
    var painel = (Panel)sender;
    int w = painel.Width, h = painel.Height;
    double maximo = 30;
    foreach (string[] ses in sessoesGrafico) {
      double v;
      if (double.TryParse(ses[1], System.Globalization.NumberStyles.Any,
          System.Globalization.CultureInfo.InvariantCulture, out v))
        maximo = Math.Max(maximo, v * 1.15);
    }
    // linha da meta: 30 de base + FG 2x = 60 exibidos
    int yMeta = h - 34 - (int)((h - 64) * 30.0 / maximo);
    using (var caneta = new Pen(Tema.Rosa, 1.5f)) {
      caneta.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
      g.DrawLine(caneta, 16, yMeta, w - 16, yMeta);
    }
    using (var fonte = Tema.F(8.5f, true))
    using (var pincel = new SolidBrush(Tema.Rosa))
      g.DrawString("meta 30 de base (60 com FG 2x)", fonte, pincel, 18, yMeta - 18);
    int n = sessoesGrafico.Count;
    int larguraBarra = Math.Max(18, (w - 48) / Math.Max(1, n) - 10);
    int passo = (w - 48) / Math.Max(1, n);
    for (int i = 0; i < n; i++) {
      double v = double.Parse(sessoesGrafico[i][1],
        System.Globalization.CultureInfo.InvariantCulture);
      int altura = (int)((h - 64) * v / maximo);
      int x = 24 + i * passo + (passo - larguraBarra) / 2;
      int y = h - 34 - altura;
      using (var pincel = new SolidBrush(v >= 30
          ? Color.FromArgb(80, 220, 140) : Tema.Dourado))
        g.FillRectangle(pincel, x, y, larguraBarra, altura);
      using (var fonte = Tema.F(8.5f, true))
      using (var pincel = new SolidBrush(Tema.Texto))
      using (var formato = new StringFormat()) {
        formato.Alignment = StringAlignment.Center;
        g.DrawString(v.ToString("0.0").Replace(".", ","), fonte, pincel,
          new RectangleF(x - 8, y - 20, larguraBarra + 16, 18), formato);
        string data = sessoesGrafico[i][0].Substring(8, 2) + "/" + sessoesGrafico[i][0].Substring(5, 2);
        using (var pincel2 = new SolidBrush(Tema.Suave))
          g.DrawString(data, fonte, pincel2,
            new RectangleF(x - 8, h - 30, larguraBarra + 16, 18), formato);
      }
    }
  }
}

// Janela propria de progresso da preparacao de shaders (22/12/2026).
// Antes o launcher abria um cmd solto: se ele abrisse atras de outra
// janela, em outro monitor ou fechasse com erro, o Marcio nao via nada
// compilando e o log dizia que a janela tinha aberto. Agora o progresso
// fica numa janela do proprio launcher, trazida para a frente, com
// porcentagem, tempo decorrido, ultimas linhas e botao de cancelar.
class JanelaProgresso : Form {
  public Action AoCancelar;
  public bool Rodando = true;
  Label status, detalhe;
  ProgressBar barra;
  TextBox saida;
  Button botaoCancelar, botaoFechar;
  System.Windows.Forms.Timer relogio;
  DateTime inicio = DateTime.Now;
  string detalheBase = "";
  public JanelaProgresso(string nome, string cacheDir) {
    Text = "Preparando shaders - " + nome;
    ClientSize = new Size(680, 440);
    MinimumSize = new Size(560, 360);
    StartPosition = FormStartPosition.CenterScreen;
    BackColor = Tema.Fundo;
    ForeColor = Tema.Texto;
    try {
      string ico = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "vi.ico");
      if (File.Exists(ico)) Icon = new Icon(ico);
    } catch { }
    var titulo = new Label();
    titulo.Text = "Preparando shaders do " + nome;
    titulo.Font = Tema.F(16, true);
    titulo.ForeColor = Tema.Texto;
    titulo.Location = new Point(24, 18);
    titulo.AutoSize = true;
    Controls.Add(titulo);
    status = new Label();
    status.Text = "Iniciando o mecanismo oficial do port...";
    status.Font = Tema.F(11, true);
    status.ForeColor = Tema.Dourado;
    status.Location = new Point(26, 58);
    status.AutoSize = true;
    Controls.Add(status);
    barra = new ProgressBar();
    barra.Location = new Point(24, 92);
    barra.Size = new Size(632, 26);
    barra.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
    barra.Minimum = 0;
    barra.Maximum = 100;
    barra.Style = ProgressBarStyle.Marquee;
    Controls.Add(barra);
    detalhe = new Label();
    detalhe.Font = Tema.F(10, false);
    detalhe.ForeColor = Tema.Suave;
    detalhe.Location = new Point(26, 126);
    detalhe.AutoSize = true;
    Controls.Add(detalhe);
    detalheBase = "Cache: " + cacheDir;
    AtualizarDetalhe();
    saida = new TextBox();
    saida.Multiline = true;
    saida.ReadOnly = true;
    saida.ScrollBars = ScrollBars.Vertical;
    saida.Location = new Point(24, 156);
    saida.Size = new Size(632, 206);
    saida.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
    saida.BackColor = Color.FromArgb(10, 10, 13);
    saida.ForeColor = Tema.Suave;
    saida.BorderStyle = BorderStyle.None;
    saida.Font = new Font("Consolas", 9);
    Controls.Add(saida);
    botaoCancelar = new Button();
    botaoCancelar.Text = "Cancelar compilacao";
    botaoCancelar.Font = Tema.F(10.5f, true);
    botaoCancelar.Size = new Size(210, 42);
    botaoCancelar.Location = new Point(446, 378);
    botaoCancelar.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
    botaoCancelar.BackColor = Tema.Rosa;
    botaoCancelar.ForeColor = Color.White;
    botaoCancelar.FlatStyle = FlatStyle.Flat;
    botaoCancelar.Click += (s, e) => {
      if (Rodando && AoCancelar != null) {
        botaoCancelar.Enabled = false;
        status.Text = "Cancelando...";
        AoCancelar();
      }
    };
    Controls.Add(botaoCancelar);
    botaoFechar = new Button();
    botaoFechar.Text = "Fechar";
    botaoFechar.Font = Tema.F(10.5f, true);
    botaoFechar.Size = new Size(130, 42);
    botaoFechar.Location = new Point(24, 378);
    botaoFechar.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
    botaoFechar.BackColor = Color.FromArgb(60, 60, 74);
    botaoFechar.ForeColor = Tema.Texto;
    botaoFechar.FlatStyle = FlatStyle.Flat;
    botaoFechar.Enabled = false;
    botaoFechar.Click += (s, e) => Close();
    Controls.Add(botaoFechar);
    relogio = new System.Windows.Forms.Timer();
    relogio.Interval = 1000;
    relogio.Tick += (s, e) => AtualizarDetalhe();
    relogio.Start();
    FormClosing += (s, e) => {
      if (!Rodando) return;
      e.Cancel = true;
      var r = MessageBox.Show("A compilacao ainda esta rodando. Cancelar agora?",
        Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
      if (r == DialogResult.Yes && AoCancelar != null) {
        botaoCancelar.Enabled = false;
        status.Text = "Cancelando...";
        AoCancelar();
      }
    };
  }
  void AtualizarDetalhe() {
    TimeSpan t = DateTime.Now - inicio;
    detalhe.Text = detalheBase + "   |   rodando ha " +
      ((int)t.TotalMinutes).ToString("00") + ":" + t.Seconds.ToString("00");
  }
  public void TrazerParaFrente() {
    if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
    Show();
    BringToFront();
    Activate();
    TopMost = true;
    TopMost = false;
  }
  public void Progresso(string textoStatus, int porcento) {
    if (InvokeRequired) {
      BeginInvoke(new Action<string, int>(Progresso), textoStatus, porcento);
      return;
    }
    if (!Rodando) return;
    status.Text = textoStatus;
    if (porcento >= 0) {
      barra.Style = ProgressBarStyle.Continuous;
      barra.Value = Math.Max(0, Math.Min(100, porcento));
    }
  }
  public void Linha(string linha) {
    if (InvokeRequired) { BeginInvoke(new Action<string>(Linha), linha); return; }
    if (saida.TextLength > 60000) saida.Text = saida.Text.Substring(30000);
    saida.AppendText(linha + "\r\n");
  }
  public void Terminar(bool ok, string textoStatus) {
    if (InvokeRequired) {
      BeginInvoke(new Action<bool, string>(Terminar), ok, textoStatus);
      return;
    }
    Rodando = false;
    relogio.Stop();
    TimeSpan t = DateTime.Now - inicio;
    status.Text = textoStatus;
    status.ForeColor = ok ? Color.FromArgb(80, 220, 140) : Tema.Rosa;
    barra.Style = ProgressBarStyle.Continuous;
    if (ok) barra.Value = 100;
    detalhe.Text = detalheBase + "   |   tempo total " +
      ((int)t.TotalMinutes).ToString("00") + ":" + t.Seconds.ToString("00");
    botaoCancelar.Enabled = false;
    botaoFechar.Enabled = true;
    TrazerParaFrente();
  }
}

// Janela de escolha em lista (v1.3.0): candidatos do canario de
// log/save e escolha do port p/ jogar com copia do save.
class JanelaCandidatos : Form {
  public string[] Escolhido;
  ListBox lista;
  List<string[]> itens;
  public JanelaCandidatos(string titulo, string texto, List<string[]> itens) {
    this.itens = itens;
    Text = titulo;
    ClientSize = new Size(760, 520);
    StartPosition = FormStartPosition.CenterParent;
    BackColor = Tema.Fundo;
    ForeColor = Tema.Texto;
    FormBorderStyle = FormBorderStyle.Sizable;
    var rotulo = new Label();
    rotulo.Text = texto;
    rotulo.Font = Tema.F(10.5f, false);
    rotulo.ForeColor = Tema.Texto;
    rotulo.Location = new Point(20, 16);
    rotulo.Size = new Size(720, 110);
    Controls.Add(rotulo);
    lista = new ListBox();
    lista.Location = new Point(20, 132);
    lista.Size = new Size(720, 300);
    lista.BackColor = Color.FromArgb(15, 15, 18);
    lista.ForeColor = Tema.Texto;
    lista.Font = new Font("Consolas", 9.5f);
    lista.BorderStyle = BorderStyle.None;
    foreach (string[] item in itens)
      lista.Items.Add("[" + item[0] + "] " + item[1] + "   (" + item[2] + ")");
    if (lista.Items.Count > 0) lista.SelectedIndex = 0;
    lista.DoubleClick += (s2, e2) => Confirmar();
    Controls.Add(lista);
    var confirmar = new BotaoPilula();
    confirmar.Text = "Confirmar escolha";
    confirmar.CorFundo = Tema.Roxo;
    confirmar.Size = new Size(240, 46);
    confirmar.Location = new Point(20, 448);
    confirmar.Click += (s2, e2) => Confirmar();
    Controls.Add(confirmar);
    var cancelar = new BotaoPilula();
    cancelar.Text = "Cancelar";
    cancelar.CorFundo = Color.FromArgb(36, 37, 44);
    cancelar.Size = new Size(180, 46);
    cancelar.Location = new Point(280, 448);
    cancelar.Click += (s2, e2) => { DialogResult = DialogResult.Cancel; Close(); };
    Controls.Add(cancelar);
    Resize += (s2, e2) => {
      rotulo.Width = ClientSize.Width - 40;
      lista.Size = new Size(ClientSize.Width - 40,
        Math.Max(120, ClientSize.Height - 220));
      confirmar.Top = ClientSize.Height - 66;
      cancelar.Top = ClientSize.Height - 66;
    };
  }
  void Confirmar() {
    int i = lista.SelectedIndex;
    if (i < 0 || i >= itens.Count) return;
    Escolhido = itens[i];
    DialogResult = DialogResult.OK;
    Close();
  }
}

class Launcher : Form {
  // Top 10 do PortWatch de 01/01/2027 (Windows/AMD): #2 Bogdy,
  // #3 vodka-continued, #4 Suspect, #5 Darner, #6 WingVIn, #7 mandy,
  // #8 larp-more-better, #9 Coroq, #10 Clancy + ReVive completando
  // os 10. #1 PengVIn e so Linux; tequila fora (removido do
  // PortWatch em 28-29/12, AMD experimental). Sairam DarlingLucia,
  // LarpCity e Yotikz (ocultos, pastas/saves ficam no disco), junto
  // dos ja ocultos VODKA-RDNA e Kelvaroq.
  static readonly string[] Nomes = { "Bogdy", "vodka-continued",
    "Suspect", "Darner", "WingVIn", "mandy", "larp-more-better",
    "Coroq", "Clancy", "ReVive",
    "DarlingLucia", "LarpCity", "Yotikz", "VODKA-RDNA", "Kelvaroq" };
  static readonly string[] ForaDoLauncher = { "DarlingLucia",
    "LarpCity", "Yotikz", "VODKA-RDNA", "Kelvaroq" };
  CardPort[] cards = new CardPort[Nomes.Length];
  CardPort cardArrastando = null; // card sendo arrastado (layout nao mexe nele)
  List<string> Ocultos() {
    var lista = new List<string>();
    string salvo;
    if (Config.Extra.TryGetValue("ocultos", out salvo))
      foreach (string n in salvo.Split(','))
        if (n.Trim() != "" && !lista.Contains(n.Trim())) lista.Add(n.Trim());
    // quem saiu na lista de 01/01/2027 fica oculto mesmo com config
    // antiga (pastas e saves continuam no disco, nada e apagado)
    foreach (string n in ForaDoLauncher)
      if (!lista.Contains(n)) lista.Add(n);
    lista.Remove("ReVive"); // entrou nos 10 em 01/01/2027
    return lista;
  }
  List<string> Ativos() {
    var ocultos = Ocultos();
    var lista = new List<string>();
    foreach (string n in Nomes) if (!ocultos.Contains(n)) lista.Add(n);
    return lista;
  }
  bool portWatchPronto, updatesProntos, mortosVerificados;
  string testarMorto; // --testar-morto=<port>: forca o aviso (teste)
  Panel barraLateral, faixaTopo;
  Label logoVi, rotuloGta;
  Panel[] paginas = new Panel[6];
  NavItem[] navs = new NavItem[6];
  TextBox logBox;
  Dictionary<string, List<Campo>> camposPorPort = new Dictionary<string, List<Campo>>();
  Dictionary<string, Panel> paineisGrafico = new Dictionary<string, Panel>();
  Dictionary<string, NavItem> botoesPortGrafico = new Dictionary<string, NavItem>();
  string portGraficoAtual = "Clancy";
  Dictionary<string, string[]> infoUpdate = new Dictionary<string, string[]>();
  Dictionary<string, Label> rotuloUpdate = new Dictionary<string, Label>();
  Dictionary<string, BotaoPilula> botaoUpdate = new Dictionary<string, BotaoPilula>();
  JanelaProgresso janelaShaders;
  Process processoShaders;
  // progresso da compilacao p/ animacao no card (25/12 16h40)
  string compilandoNome;
  long compilandoFeitos = -1, compilandoTotal = -1;
  DateTime compilandoInicio = DateTime.MinValue;
  System.Windows.Forms.Timer relogioCardsShaders;
  bool shadersCancelado;
  // ordem dos cards (indices em Nomes), arrastando; salva na config
  List<int> ordemCards = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14 };
  Dictionary<string, BotaoPilula> botaoNotas = new Dictionary<string, BotaoPilula>();
  Dictionary<string, BotaoPilula> botaoShader = new Dictionary<string, BotaoPilula>();
  Label rotuloDisco;
  BotaoPilula botaoAvisos;
  BotaoPilula botaoAtualizarTodos;
  BotaoPilula botaoCompilarTodos;
  // auto-update do proprio launcher (27/12/2026)
  BotaoPilula botaoAtualizarLauncher;
  string launcherNovaVersao, launcherNotas, launcherUrlExe, launcherUrlHash;
  string launcherErro;
  bool verificandoLauncher, atualizandoLauncher, launcherVerificado;
  List<Action> aoVerificarLauncher = new List<Action>();
  int shadersPendentesCompilar = -1; // -1 ainda nao conferido
  int updatesPendentes = -1; // -1 verificando, 0 nenhum, >0 quantos
  bool verificacaoIncompleta = false;
  bool verificandoAtualizacoes = false;
  bool atualizandoTodos = false;
  string portJogando;
  DateTime inicioJogo = DateTime.MinValue;
  Dictionary<string, DateTime> saveBaseline = new Dictionary<string, DateTime>();
  // travas anti-empilhamento (bug 23/12: o timer de 5s reentrava no
  // AoFecharJogo durante o MessageBox modal e abria um dialogo a cada tick)
  bool fechamentoJogoEmAndamento;
  bool dialogoSaveAberto;
  List<string> filaShaders = new List<string>();
  NotifyIcon iconeAviso; // v1.3.0: aviso por item terminado
  Dictionary<string, Action> abrirPorNome = new Dictionary<string, Action>();
  bool filaCancelada;
  Action<string> aoTerminarShaders;

    string VersaoClancy() {
    try { return File.ReadAllText(Caminhos.ClancyDir + @"\VERSION").Trim(); } catch { return "?"; }
  }
  string VersaoVodka() {
    try {
      foreach (string l in File.ReadAllLines(Caminhos.VodkaDir + @"\CHANGELOG.md")) {
        var m = Regex.Match(l, @"^##\s+([\d]+(?:\.[\d]+)*(?:-[\w.]+)?)");
        if (m.Success) return VersaoComSalvo("VODKA-RDNA", m.Groups[1].Value);
      }
    } catch { }
    return "?";
  }
  string VersaoBogdy() {
    // pacote 3.5+: versao no deluxe.json e titulo no LEEME.md
    // (o README.md velho ficou na pasta e mentia 3.1.1)
    foreach (string arq in new[] { "deluxe.json", "LEEME.md", "README.md" }) {
      try {
        string t = File.ReadAllText(Caminhos.BogdyDir + "\\" + arq);
        var m = Regex.Match(t, arq == "deluxe.json"
          ? "\"version\"\\s*:\\s*\"([\\d]+(?:\\.[\\d]+)*(?:-[\\w.]+)?)\""
          : @"Bogdy V?([\d]+(?:\.[\d]+)*(?:-[\w.]+)?)");
        if (m.Success) return m.Groups[1].Value;
      } catch { }
    }
    return "?";
  }
  string VersaoArquivo(string arquivo, string padrao) {
    try {
      var m = Regex.Match(File.ReadAllText(arquivo), padrao);
      if (m.Success) return m.Groups[1].Value.Trim();
    } catch { }
    return "?";
  }
  string VersaoDarling() {
    try {
      string v = FileVersionInfo.GetVersionInfo(
        Caminhos.DarlingDir + @"\DarlingLucia Launcher.exe").FileVersion;
      if (!string.IsNullOrEmpty(v)) return v.Trim();
    } catch { }
    return "?";
  }
  string VersaoKelvaroq() {
    return VersaoArquivo(Caminhos.KelvaroqDir + @"\RELEASE_NOTES.md",
      @"Kelvaroq\s+([\w.-]+)");
  }
  string VersaoLarpCity() {
    // BUILD.txt: "v1.4-amd-rc.3"; tag da release: "v1.4-rc.3" (mesma)
    return VersaoArquivo(Caminhos.LarpCityDir + @"\BUILD.txt",
      @"LarpCity\s+v([\w.-]+)").Replace("amd-", "");
  }
  // Kestrel/Darner/ReVive nao trazem arquivo de versao legivel: o
  // launcher grava VERSION.txt na pasta ao instalar/atualizar
  string VersaoCoroq() {
    return VersaoArquivo(Caminhos.CoroqDir + @"\RELEASE_NOTES.md",
      @"Coroq\s+([\w.-]+)");
  }
  string VersaoYotikz() {
    return VersaoArquivo(Caminhos.YotikzDir + @"\README.md",
      @"What's new in v([\w.-]+)");
  }
  string VersaoDarner() {
    return VersaoArquivo(Caminhos.DarnerDir + @"\VERSION.txt", @"(.+)");
  }
  string VersaoRevive() {
    return VersaoArquivo(Caminhos.ReviveDir + @"\VERSION.txt", @"(.+)");
  }
  // pacotes sem arquivo de versao legivel: VERSION.txt gravado na
  // instalacao/atualizacao pelo proprio launcher
  string VersaoVodkaCont() {
    string v = VersaoArquivo(Caminhos.VodkaContDir + @"\VERSION.txt", @"(.+)");
    if (v != "?") return v;
    try {
      foreach (string l in File.ReadAllLines(Caminhos.VodkaContDir + @"\CHANGELOG.md")) {
        var m = Regex.Match(l, @"^##\s+([\d]+(?:\.[\d]+)*(?:\s+Beta\s+\d+)?)");
        if (m.Success) return m.Groups[1].Value.Replace(" Beta ", "-beta.");
      }
    } catch { }
    return "?";
  }
  string VersaoSuspect() {
    return VersaoArquivo(Caminhos.SuspectDir + @"\VERSION.txt", @"(.+)");
  }
  string VersaoWingVIn() {
    string v = VersaoArquivo(Caminhos.WingVInDir + @"\VERSION.txt", @"(.+)");
    if (v != "?") return v;
    return VersaoArquivo(Caminhos.WingVInDir + @"\installed.txt",
      @"(?m)^version\s+([\w.-]+)");
  }
  string VersaoMandy() {
    return VersaoArquivo(Caminhos.MandyDir + @"\VERSION.txt", @"(.+)");
  }
  string VersaoVodkaOg() {
    try {
      foreach (string l in File.ReadAllLines(Caminhos.VodkaOgDir + @"\CHANGELOG.md")) {
        var m = Regex.Match(l, @"^##\s+([\d]+(?:\.[\d]+)*(?:-[\w.]+)?)");
        if (m.Success) return VersaoComSalvo("VODKA (OG)", m.Groups[1].Value);
      }
    } catch { }
    return "?";
  }
  string VersaoLmb() {
    string v = VersaoArquivo(Caminhos.LmbDir + @"\VERSION.txt", @"(.+)");
    if (v != "?") return v;
    try {
      string t = File.ReadAllText(Caminhos.LmbDir + @"\bin\BUILD.txt");
      var m = Regex.Match(t, @"version=([\w.-]+)");
      if (m.Success) return m.Groups[1].Value;
    } catch { }
    return "?";
  }
  // changelog as vezes traz so a base (## 0.9.0 num rc.4): usa a versao
  // registrada na atualizacao quando a base bate, p/ o card mostrar o rc/pre
  string VersaoComSalvo(string nome, string versaoArquivo) {
    string salvo;
    if (Config.AtualizadoSalvo.TryGetValue(nome, out salvo)) {
      string v = salvo.Split('|')[0];
      if (v.Split('-')[0] == versaoArquivo.Split('-')[0] && v.Contains("-")) return v;
    }
    return versaoArquivo;
  }
  string[] Versoes() {
    return new[] { VersaoBogdy(), VersaoVodkaCont(), VersaoSuspect(),
      VersaoDarner(), VersaoWingVIn(), VersaoMandy(), VersaoLmb(),
      VersaoCoroq(), VersaoClancy(), VersaoRevive(),
      VersaoDarling(), VersaoLarpCity(), VersaoYotikz(),
      VersaoVodka(), VersaoKelvaroq() };
  }
  string VersaoDe(string nome) {
    int i = Array.IndexOf(Nomes, nome);
    return i >= 0 ? Versoes()[i] : "?";
  }

  void AbrirPort(string nome, string exe, string dir, string args) {
    portJogando = nome;
    inicioJogo = DateTime.Now;
    FotografarSaves();
    Abrir(exe, dir, args);
  }
  void Abrir(string exe, string dir, string args) {
    try {
      var psi = new ProcessStartInfo(exe, args);
      psi.WorkingDirectory = dir;
      psi.UseShellExecute = true;
      Process.Start(psi);
      Log("Abrindo " + Path.GetFileName(exe) + "...");
    } catch (Exception ex) {
      MessageBox.Show("Nao consegui abrir: " + ex.Message, "GTA 6 - Ports");
    }
  }
  static readonly object travaLog = new object();
  void Log(string msg) {
    try {
      lock (travaLog) File.AppendAllText(Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory, "launcher.log"),
        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + "\r\n");
    } catch { }
    if (InvokeRequired) { if (IsHandleCreated) BeginInvoke(new Action<string>(LogUi), msg); return; }
    LogUi(msg);
  }
  void LogUi(string msg) {
    if (logBox != null) logBox.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + msg + "\r\n");
  }
  Label Rotulo(Control pai, string texto, int x, int y, float tamanho, bool negrito, Color cor) {
    var l = new Label();
    l.Text = texto;
    l.Font = Tema.F(tamanho, negrito);
    l.ForeColor = cor;
    l.BackColor = Color.Transparent;
    l.Location = new Point(x + 2, y);
    l.AutoSize = false;
    var medida = TextRenderer.MeasureText(texto, l.Font);
    l.Size = new Size(medida.Width + 8, (int)(tamanho * 2.1f) + 6);
    pai.Controls.Add(l);
    return l;
  }
  void TituloPagina(Panel p, string titulo, string sub) {
    Rotulo(p, titulo, 36, 26, 24, true, Tema.Texto).Name = "tituloPagina";
    Rotulo(p, sub, 38, 74, 10.5f, false, Tema.Suave).Name = "subtituloPagina";
  }
  static Control FilhoNome(Control pai, string nome) {
    foreach (Control c in pai.Controls) if (c.Name == nome) return c;
    return null;
  }
  static Control FilhoNomeRec(Control pai, string nome) {
    foreach (Control c in pai.Controls) {
      if (c.Name == nome) return c;
      var achado = FilhoNomeRec(c, nome);
      if (achado != null) return achado;
    }
    return null;
  }
  static List<Control> FilhosNomeRec(Control pai, string nome) {
    var lista = new List<Control>();
    foreach (Control c in pai.Controls) {
      if (c.Name == nome) lista.Add(c);
      lista.AddRange(FilhosNomeRec(c, nome));
    }
    return lista;
  }
  void MostrarPagina(int indice) {
    for (int i = 0; i < 6; i++) {
      paginas[i].Visible = i == indice;
      navs[i].Ativo = i == indice;
      navs[i].Invalidate();
    }
  }

  // data/hora da ultima atualizacao de cada port (card da tela Jogar)
  static string FormatarAtualizado(string salvo) {
    // salvo = "versao|yyyy-MM-dd HH:mm"
    string[] partes = salvo.Split('|');
    DateTime quando;
    if (partes.Length == 2 && DateTime.TryParseExact(partes[1], "yyyy-MM-dd HH:mm",
        System.Globalization.CultureInfo.InvariantCulture,
        System.Globalization.DateTimeStyles.None, out quando))
      return "Atualizado em " + quando.ToString("dd/MM/yyyy") + " às " + quando.ToString("HH:mm");
    return "data da atualização: desconhecida";
  }
  // regra do Marcio (21/12): versao de teste/prerelease conta como a mais nova.
  // "2.7" = "2.7.0"; "0.9.0-rc.4" > "0.9.0-rc.3" e > "0.8.1"; estavel > rc da mesma base.
  static int CompararVersao(string a, string b) {
    a = (a ?? "").Trim().TrimStart('v'); b = (b ?? "").Trim().TrimStart('v');
    if (a.StartsWith("dev-")) a = a.Substring(4);
    if (b.StartsWith("dev-")) b = b.Substring(4);
    string[] pa = a.Split(new[] { '-' }, 2), pb = b.Split(new[] { '-' }, 2);
    string[] ca = pa[0].Split('.'), cb = pb[0].Split('.');
    int n = Math.Max(ca.Length, cb.Length);
    for (int i = 0; i < n; i++) {
      int xi = 0, yi = 0;
      if (i < ca.Length) int.TryParse(ca[i], out xi);
      if (i < cb.Length) int.TryParse(cb[i], out yi);
      if (xi != yi) return xi > yi ? 1 : -1;
    }
    string sa = pa.Length > 1 ? pa[1] : "", sb = pb.Length > 1 ? pb[1] : "";
    if (sa == sb) return 0;
    if (sa == "") return 1;
    if (sb == "") return -1;
    string[] ta = sa.Split('.'), tb = sb.Split('.');
    int m = Math.Max(ta.Length, tb.Length);
    for (int i = 0; i < m; i++) {
      string x = i < ta.Length ? ta[i] : "", y = i < tb.Length ? tb[i] : "";
      int xi, yi;
      if (int.TryParse(x, out xi) && int.TryParse(y, out yi)) {
        if (xi != yi) return xi > yi ? 1 : -1;
      } else {
        int c = string.Compare(x, y, StringComparison.OrdinalIgnoreCase);
        if (c != 0) return c > 0 ? 1 : -1;
      }
    }
    return 0;
  }
  static bool MesmaVersao(string a, string b) { return CompararVersao(a, b) == 0; }
  static string SalvoAtualizado(string nome, string versaoInstalada) {
    string salvo;
    if (Config.AtualizadoSalvo.TryGetValue(nome, out salvo) &&
        MesmaVersao(salvo.Split('|')[0], versaoInstalada)) return salvo;
    return null;
  }
  void RegistrarAtualizado(string nome, string versao, string dataIsoFonte) {
    DateTime quando = DateTime.Now;
    DateTime daFonte;
    if (!string.IsNullOrEmpty(dataIsoFonte) && DateTime.TryParse(dataIsoFonte,
        System.Globalization.CultureInfo.InvariantCulture,
        System.Globalization.DateTimeStyles.AdjustToUniversal, out daFonte))
      quando = daFonte.ToLocalTime();
    try {
      Config.AtualizadoSalvo[nome] = versao + "|" + quando.ToString("yyyy-MM-dd HH:mm");
      Config.Salvar();
    } catch { }
  }
  void MostrarAtualizadoNoCard(string nome, string versaoInstalada) {
    int indice = Array.IndexOf(Nomes, nome);
    if (indice < 0 || cards[indice] == null) return;
    string salvo = SalvoAtualizado(nome, versaoInstalada);
    cards[indice].AtualizadoTexto = salvo != null ? FormatarAtualizado(salvo)
      : "data da atualização: desconhecida";
    cards[indice].Invalidate();
  }


  // ---------- melhorias 22/12: shaders, historico, tempo, PortWatch ----------
  string PastaPort(string nome) { return Config.Pastas[nome]; }
  string ExePort(string nome) {
    if (nome == "Clancy") return Caminhos.ClancyDir + @"\Clancy Launcher.exe";
    if (nome == "Bogdy") return Caminhos.BogdyDir + @"\victory-amd.exe";
    if (nome == "larp-more-better") return Caminhos.LmbDir + @"\larp-launcher.exe";
    if (nome == "Coroq") return Caminhos.CoroqDir + @"\Coroq.exe";
    if (nome == "DarlingLucia") return Caminhos.DarlingDir + @"\DarlingLucia Launcher.exe";
    if (nome == "Kelvaroq") return Caminhos.KelvaroqDir + @"\Kelvaroq.exe";
    if (nome == "LarpCity") return Caminhos.LarpCityDir + @"\bin\larp.exe";
    if (nome == "Yotikz") return Caminhos.YotikzDir + @"\Yotikz.exe";
    if (nome == "Darner") return Caminhos.JogoDir + @"\darner.exe";
    if (nome == "ReVive") return Caminhos.ReviveDir + @"\revive.exe";
    if (nome == "vodka-continued")
      return Caminhos.VodkaContDir + @"\vodka-continued-launcher.exe";
    if (nome == "Suspect") return Caminhos.SuspectDir + @"\Suspect-Launcher.exe";
    if (nome == "WingVIn") return Caminhos.WingVInDir + @"\WingVIn.exe";
    if (nome == "mandy") return Caminhos.MandyDir + @"\mandy-launcher.exe";
    return Caminhos.VodkaDir + @"\vodka.exe";
  }
  string CacheShaders(string nome) {
    if (nome == "Clancy") return Caminhos.ClancyDir + @"\cache";
    if (nome == "Bogdy") {
      string cacheDeluxe = Caminhos.LocalAppData + @"\VIctoryBogdy\deluxe\cache";
      return Directory.Exists(cacheDeluxe) ? cacheDeluxe
        : Caminhos.LocalAppData + @"\VIctoryBogdy\bogdy-cache";
    }
    if (nome == "DarlingLucia") return Caminhos.LocalAppData + @"\DarlingLucia\Cache";
    if (nome == "Kelvaroq") return Caminhos.KelvaroqDir + @"\cache";
    if (nome == "LarpCity") return Caminhos.LarpCityDir + @"\cache";
    if (nome == "Coroq") return Caminhos.LocalAppData + @"\Coroq\cache";
    if (nome == "Yotikz") return Caminhos.YotikzDir + @"\cache";
    if (nome == "Darner") return Caminhos.LocalAppData + @"\darner\cache-next";
    if (nome == "ReVive") return Caminhos.LocalAppData + @"\ReVIve\cache";
    if (nome == "vodka-continued") return Caminhos.VodkaContDir + @"\cache";
    if (nome == "Suspect") return Caminhos.LocalAppData + @"\Suspect\native";
    if (nome == "WingVIn") return Caminhos.WingVInDir + @"\shaders";
    if (nome == "mandy") return Caminhos.LocalAppData + @"\Leonida\cache";
    if (nome == "larp-more-better")
      return Caminhos.LocalAppData + @"\larp-more-better\cache-v080-a";
    return LerCaminhoJson(Caminhos.VodkaJson, "cacheDir",
      Caminhos.AppData + @"\app.vglalala.vodka-rdna\cache");
  }
  // 1 pronto, 0 falta compilar, -1 compila na 1a abertura (sem cache ainda)
  int StatusShaders(string nome, out string texto) {
    string faltando;
    if (!PastaOk(nome, out faltando)) { texto = "não instalado"; return -1; }
    int arquivos;
    DateTime cacheNovo = Util.MaisNovoEm(CacheShaders(nome), out arquivos);
    DateTime exeNovo = File.Exists(ExePort(nome))
      ? File.GetLastWriteTime(ExePort(nome)) : DateTime.MinValue;
    // sem mecanismo oficial de preparar antes: compila na 1a abertura
    bool semPreparo = nome != "Bogdy"; // so o Bogdy prepara antes
    bool pronto = arquivos >= 5 && (cacheNovo >= exeNovo.AddDays(-1) || semPreparo);
    if (pronto) { texto = "✓ shaders prontos"; return 1; }
    if (semPreparo) {
      texto = "shaders: compila na 1ª abertura";
      return -1;
    }
    texto = arquivos >= 5
      ? "⚠ falta compilar shaders (cache de versão antiga)"
      : "⚠ falta compilar shaders";
    return 0;
  }
  static string[] LogsDoPort(string nome) {
    // v1.3.0 canario: caminho de log confirmado por ele vem primeiro
    string confirmadoLog = Config.ExtraDe("caminhoLog:" + nome, "");
    if (confirmadoLog != "") {
      if (File.Exists(confirmadoLog)) return new[] { confirmadoLog };
      if (Directory.Exists(confirmadoLog)) {
        try {
          var logsConfirmados = Directory.GetFiles(confirmadoLog, "*.log");
          Array.Sort(logsConfirmados, (x, y) =>
            File.GetLastWriteTime(y).CompareTo(File.GetLastWriteTime(x)));
          if (logsConfirmados.Length > 0) return logsConfirmados;
        } catch { }
      }
    }
    if (nome == "Clancy") return new[] {
      Caminhos.ClancyDir + @"\logs\play.log", Caminhos.ClancyDir + @"\logs\play.log.err" };
    if (nome == "Bogdy") {
      // 3.5: deluxe\logs\bogdy-play-*-native.log (mesmo formato
      // "X fps, Y ms/frame, N draws/frame"); antigo: amd-preload-v1
      var lista = new List<string>();
      try {
        lista.AddRange(Directory.GetFiles(
          Caminhos.LocalAppData + @"\VIctoryBogdy\deluxe\logs",
          "bogdy-play-*-native.log"));
      } catch { }
      try {
        lista.AddRange(Directory.GetFiles(
          Caminhos.LocalAppData + @"\VIctoryBogdy\amd-preload-v1\logs",
          "*-runtime.log"));
      } catch { }
      var logs = lista.ToArray();
      Array.Sort(logs, (x, y) => File.GetLastWriteTime(y).CompareTo(File.GetLastWriteTime(x)));
      return logs;
    }
    if (nome == "VODKA-RDNA") return new[] {
      Caminhos.AppData + @"\app.vglalala.vodka-rdna\logs\launcher.log" };
    if (nome == "Coroq") return new[] {
      // log real do Coroq 1.5.1: engine.log (sessao atual) e
      // engine.1.log (anterior); session.log e so o rabo da sessao
      Caminhos.AppData + @"\Coroq\engine.log",
      Caminhos.AppData + @"\Coroq\engine.1.log" };
    if (nome == "DarlingLucia") return new[] {
      Caminhos.DarlingDir + @"\logs\play.log.err",
      Caminhos.DarlingDir + @"\logs\play.log",
      Caminhos.LocalAppData + @"\DarlingLucia\logs\play.log.err",
      Caminhos.LocalAppData + @"\DarlingLucia\logs\play.log" };
    if (nome == "Kelvaroq") return new[] {
      Caminhos.AppData + @"\Kelvaroq\session.log",
      Caminhos.KelvaroqDir + @"\logs\play.log.err",
      Caminhos.KelvaroqDir + @"\logs\play.log" };
    if (nome == "LarpCity") return new[] {
      Caminhos.LarpCityDir + @"\logs\play.log.err",
      Caminhos.LarpCityDir + @"\logs\play.log" };
    if (nome == "Yotikz") return new[] {
      Caminhos.YotikzDir + @"\logs\play.log.err",
      Caminhos.YotikzDir + @"\logs\play.log" };
    if (nome == "Darner") {
      var lista = new List<string>();
      try {
        var logs = Directory.GetFiles(
          Caminhos.LocalAppData + @"\darner\logs", "darner-play-*.log");
        Array.Sort(logs, (x, y) => File.GetLastWriteTime(y).CompareTo(File.GetLastWriteTime(x)));
        lista.AddRange(logs);
      } catch { }
      lista.Add(Caminhos.LocalAppData + @"\darner\logs\play.log.err");
      lista.Add(Caminhos.LocalAppData + @"\darner\logs\play.log");
      return lista.ToArray();
    }
    if (nome == "ReVive") return new[] {
      Caminhos.LocalAppData + @"\ReVIve\logs\play.log.err",
      Caminhos.LocalAppData + @"\ReVIve\logs\play.log",
      Caminhos.ReviveDir + @"\logs\play.log.err",
      Caminhos.ReviveDir + @"\logs\play.log" };
    if (nome == "vodka-continued") return new[] {
      // so o log portatil: o de %APPDATA% e do VODKA (OG), outro port
      Caminhos.VodkaContDir + @"\logs\launcher.log" };
    if (nome == "Suspect") return new[] {
      Caminhos.LocalAppData + @"\Suspect\logs\play.log.err",
      Caminhos.LocalAppData + @"\Suspect\logs\play.log" };
    if (nome == "WingVIn") {
      // real: logs\<aaaammdd-hhmmss>-<pid>.log (speed_log); o
      // play.log(.err) presumido nunca existiu - era o bug do card
      // "sem medicao ainda" mesmo depois de jogar horas (02/01)
      var listaW = new List<string>();
      try {
        var logsW = Directory.GetFiles(
          Caminhos.WingVInDir + @"\logs", "*.log");
        Array.Sort(logsW, (x, y) =>
          File.GetLastWriteTime(y).CompareTo(File.GetLastWriteTime(x)));
        listaW.AddRange(logsW);
      } catch { }
      listaW.Add(Caminhos.WingVInDir + @"\logs\play.log.err");
      listaW.Add(Caminhos.WingVInDir + @"\logs\play.log");
      return listaW.ToArray();
    }
    if (nome == "mandy") return new[] {
      Caminhos.LocalAppData + @"\Leonida\logs\play.log.err",
      Caminhos.LocalAppData + @"\Leonida\logs\play.log" };
    return new[] {
      Caminhos.LmbDir + @"\logs\play.log.err", Caminhos.LmbDir + @"\logs\play.log" };
  }
  // historico salvo: "yyyy-MM-dd HH:mm|fps|versao;..." (ultimas 12 sessoes)
  List<string[]> Historico(string nome) {
    var lista = new List<string[]>();
    string salvo = Config.ExtraDe("hist:" + nome, "");
    foreach (string parte in salvo.Split(';')) {
      string[] campos = parte.Split('|');
      if (campos.Length >= 2) lista.Add(new[] { campos[0], campos[1],
        campos.Length > 2 ? campos[2] : "?" });
    }
    return lista;
  }
  void RegistrarHistorico() {
    bool mudou = false;
    foreach (string nome in Nomes) {
      var porData = new Dictionary<string, string[]>();
      foreach (string[] ses in Historico(nome)) porData[ses[0]] = ses;
      foreach (string log in LogsDoPort(nome)) {
        foreach (string[] ses in Util.FpsSessoes(log)) {
          string[] existente;
          if (!porData.TryGetValue(ses[0], out existente) || existente[2] == "?")
            porData[ses[0]] = new[] { ses[0], ses[1],
              existente != null ? existente[2] : "?" };
        }
      }
      if (nome == "WingVIn") {
        // sessao descoberta depois (log so passou a ser lido na
        // v1.3.2): se comecou depois do VERSION.txt atual, foi
        // jogada nesta versao - carimba em vez de ficar "?"
        try {
          string arqVer = Caminhos.WingVInDir + @"\VERSION.txt";
          if (File.Exists(arqVer)) {
            DateTime desde = File.GetLastWriteTime(arqVer).AddMinutes(-2);
            string verAtual = VersaoWingVIn();
            foreach (string[] ses in porData.Values) {
              DateTime quandoSes;
              if (ses[2] == "?" && verAtual != "?" &&
                  DateTime.TryParseExact(ses[0], "yyyy-MM-dd HH:mm",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out quandoSes) &&
                  quandoSes >= desde)
                ses[2] = verAtual;
            }
          }
        } catch { }
      }
      var lista = new List<string[]>(porData.Values);
      lista.Sort((a, b) => string.Compare(a[0], b[0], StringComparison.Ordinal));
      if (lista.Count > 12) lista = lista.GetRange(lista.Count - 12, 12);
      var partes = new List<string>();
      foreach (string[] ses in lista) partes.Add(string.Join("|", ses));
      string novo = string.Join(";", partes.ToArray());
      if (Config.ExtraDe("hist:" + nome, "") != novo) {
        Config.Extra["hist:" + nome] = novo;
        mudou = true;
      }
    }
    if (mudou) { try { Config.Salvar(); } catch { } }
    RegistrarMedicoesPorVersao();
  }

  // medias por versao: fpsver:<port> = "versao|fps|yyyy-MM-dd HH:mm;..."
  // Guarda a sessao mais recente de cada versao testada, sem perder a
  // anterior quando o port atualiza (o hist so guarda 12 sessoes).
  // Retorna { data, fps, versao } da mais nova para a mais antiga.
  List<string[]> MedicoesPorVersao(string nome) {
    var lista = new List<string[]>();
    Action<string, string, string> juntar = (data, fps, versao) => {
      if (string.IsNullOrEmpty(versao)) versao = "?";
      for (int i = 0; i < lista.Count; i++) {
        bool mesma = versao == "?" || lista[i][2] == "?"
          ? versao == lista[i][2] : MesmaVersao(versao, lista[i][2]);
        if (!mesma) continue;
        if (string.Compare(data, lista[i][0], StringComparison.Ordinal) > 0)
          lista[i] = new[] { data, fps, versao };
        return;
      }
      lista.Add(new[] { data, fps, versao });
    };
    foreach (string parte in Config.ExtraDe("fpsver:" + nome, "").Split(';')) {
      string[] campos = parte.Split('|');
      if (campos.Length >= 2)
        juntar(campos.Length > 2 ? campos[2] : "", campos[1], campos[0]);
    }
    foreach (string[] ses in Historico(nome)) juntar(ses[0], ses[1], ses[2]);
    lista.Sort((a, b) => string.Compare(b[0], a[0], StringComparison.Ordinal));
    return lista;
  }
  void RegistrarMedicoesPorVersao() {
    bool mudou = false;
    foreach (string nome in Nomes) {
      var partes = new List<string>();
      foreach (string[] med in MedicoesPorVersao(nome))
        partes.Add(med[2] + "|" + med[1] + "|" + med[0]);
      string novo = string.Join(";", partes.ToArray());
      if (Config.ExtraDe("fpsver:" + nome, "") != novo) {
        Config.Extra["fpsver:" + nome] = novo;
        mudou = true;
      }
    }
    if (mudou) { try { Config.Salvar(); } catch { } }
  }
  static string FpsBr(string fps) { return fps.Replace(".", ","); }
  // texto do card: media da versao atual (cor normal) ou, se ela ainda
  // nao foi medida, a media mais recente de versao antiga em AMARELO;
  // abaixo, a media da ultima versao testada antes, com a diferenca.
  void FormatarFpsCard(int i) {
    if (cards[i] == null) return;
    string nome = Nomes[i];
    string atual = cards[i].Versao ?? "";
    var medicoes = MedicoesPorVersao(nome);
    string[] principal = null, anterior = null;
    bool atualMedida = false;
    foreach (string[] med in medicoes)
      if (med[2] != "?" && atual != "" && atual != "?" &&
          MesmaVersao(med[2], atual)) { principal = med; atualMedida = true; break; }
    if (principal == null && medicoes.Count > 0) principal = medicoes[0];
    if (principal != null)
      foreach (string[] med in medicoes) {
        if (string.Compare(med[0], principal[0], StringComparison.Ordinal) >= 0)
          continue;
        bool mesma = med[2] == "?" || principal[2] == "?"
          ? med[2] == principal[2] : MesmaVersao(med[2], principal[2]);
        if (!mesma) { anterior = med; break; }
      }
    cards[i].FpsAmarelo = principal != null && !atualMedida &&
      atual != "" && atual != "?";
    if (principal == null) {
      string salvo;
      if (Config.FpsSalvo.TryGetValue(nome, out salvo)) {
        string[] partes = salvo.Split('|');
        cards[i].FpsTexto = "Média: " + FpsBr(partes[0]) + " FPS";
        cards[i].FpsRotulo = "Média";
        double valorSalvo;
        cards[i].FpsValor = double.TryParse(partes[0],
          System.Globalization.NumberStyles.Float,
          System.Globalization.CultureInfo.InvariantCulture, out valorSalvo)
          ? valorSalvo : -1;
        cards[i].DataFps = partes.Length > 1 ? partes[1] : "";
        cards[i].FpsAnteriorTexto = "versão não registrada";
        cards[i].FpsAmarelo = atual != "" && atual != "?";
      } else {
        cards[i].FpsTexto = "sem medição ainda";
        cards[i].FpsRotulo = "";
        cards[i].FpsValor = -1;
        cards[i].DataFps = "";
        cards[i].FpsAnteriorTexto = "";
        cards[i].FpsAmarelo = false;
      }
      return;
    }
    cards[i].FpsTexto = principal[2] == "?"
      ? "Média: " + FpsBr(principal[1]) + " FPS"
      : "Média v" + principal[2] + ": " + FpsBr(principal[1]) + " FPS";
    cards[i].FpsRotulo = principal[2] == "?" ? "Média" : "Média v" + principal[2];
    double valorPrincipal;
    cards[i].FpsValor = double.TryParse(principal[1],
      System.Globalization.NumberStyles.Float,
      System.Globalization.CultureInfo.InvariantCulture, out valorPrincipal)
      ? valorPrincipal : -1;
    DateTime quando;
    cards[i].DataFps = DateTime.TryParseExact(principal[0],
        "yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture,
        System.Globalization.DateTimeStyles.None, out quando)
      ? quando.ToString("dd/MM") : "";
    if (anterior == null) {
      cards[i].FpsAnteriorTexto = "sem medição anterior";
    } else {
      double delta = double.Parse(principal[1],
          System.Globalization.CultureInfo.InvariantCulture) -
        double.Parse(anterior[1],
          System.Globalization.CultureInfo.InvariantCulture);
      string deltaTexto = delta.ToString("+0.0;-0.0;0.0",
        System.Globalization.CultureInfo.InvariantCulture).Replace(".", ",");
      cards[i].FpsAnteriorTexto = (anterior[2] == "?"
          ? "antes ?: " : "antes v" + anterior[2] + ": ") +
        FpsBr(anterior[1]) + " (" + deltaTexto + ")";
    }
  }

  // Ao abrir, os cards comecam pelo maior desempenho nos testes feitos
  // desde a ultima abertura do launcher (melhor sessao do periodo).
  // Sem teste novo, vem depois pela ultima media conhecida e, em
  // empate/sem medicao, pela ordem anterior. Arrastar continua
  // reordenando na hora, mas a proxima abertura reorganiza assim.
  void OrdenarCardsPorDesempenho() {
    DateTime corte;
    if (!DateTime.TryParseExact(Config.ExtraDe("ultimaAbertura", ""),
        "yyyy-MM-dd HH:mm:ss",
        System.Globalization.CultureInfo.InvariantCulture,
        System.Globalization.DateTimeStyles.None, out corte))
      corte = DateTime.MinValue;
    // sessoes gravam so o minuto: comparar truncando o corte ao minuto
    DateTime corteMinuto = new DateTime(corte.Year, corte.Month, corte.Day,
      corte.Hour, corte.Minute, 0);
    var recente = new Dictionary<int, double>();
    var conhecida = new Dictionary<int, double>();
    for (int i = 0; i < Nomes.Length; i++) {
      double melhor = -1;
      foreach (string[] ses in Historico(Nomes[i])) {
        DateTime quando;
        double fps;
        if (DateTime.TryParseExact(ses[0], "yyyy-MM-dd HH:mm",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out quando) &&
            quando >= corteMinuto &&
            double.TryParse(ses[1],
              System.Globalization.NumberStyles.Float,
              System.Globalization.CultureInfo.InvariantCulture, out fps) &&
            fps > melhor)
          melhor = fps;
      }
      recente[i] = melhor;
      var medicoes = MedicoesPorVersao(Nomes[i]);
      double ultima = -1;
      if (medicoes.Count > 0)
        double.TryParse(medicoes[0][1],
          System.Globalization.NumberStyles.Float,
          System.Globalization.CultureInfo.InvariantCulture, out ultima);
      conhecida[i] = ultima;
    }
    var posicaoAnterior = new Dictionary<int, int>();
    for (int pos = 0; pos < ordemCards.Count; pos++)
      posicaoAnterior[ordemCards[pos]] = pos;
    var novaOrdem = new List<int>(ordemCards);
    novaOrdem.Sort((a, b) => {
      bool aRecente = recente[a] >= 0, bRecente = recente[b] >= 0;
      if (aRecente != bRecente) return aRecente ? -1 : 1;
      double va = aRecente ? recente[a] : conhecida[a];
      double vb = bRecente ? recente[b] : conhecida[b];
      int cmp = vb.CompareTo(va);
      return cmp != 0 ? cmp : posicaoAnterior[a].CompareTo(posicaoAnterior[b]);
    });
    ordemCards = novaOrdem;
    var nomesOrdem = new List<string>();
    foreach (int idx in ordemCards) nomesOrdem.Add(Nomes[idx]);
    Config.Extra["ordem"] = string.Join(",", nomesOrdem.ToArray());
    Config.Extra["ultimaAbertura"] =
      DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    try { Config.Salvar(); } catch { }
    Log("Ordem dos cards por desempenho desde a ultima abertura: " +
      string.Join(", ", nomesOrdem.ToArray()));
  }
  int TempoMinutos(string nome) {
    int minutos;
    return int.TryParse(Config.ExtraDe("tempo:" + nome, "0"), out minutos)
      ? minutos : 0;
  }
  static string FormatarTempo(int minutos) {
    if (minutos < 60) return minutos + " min jogados";
    return (minutos / 60) + "h" + (minutos % 60).ToString("00") + " jogadas";
  }
  // tempo antigo estimado uma unica vez, dos timestamps dos logs
  void EstimarTempoDosLogs() {
    if (Config.ExtraDe("tempoLogs", "") == "1") return;
    foreach (string nome in Nomes) {
      int total = 0;
      foreach (string log in LogsDoPort(nome))
        foreach (string[] ses in Util.FpsSessoes(log)) {
          int minutos;
          if (int.TryParse(ses[2], out minutos)) total += minutos;
        }
      if (total > TempoMinutos(nome))
        Config.Extra["tempo:" + nome] = total.ToString();
    }
    Config.Extra["tempoLogs"] = "1";
    try { Config.Salvar(); } catch { }
  }
  // Le o progresso real da compilacao: do processo que o proprio launcher
  // disparou (LerSaidaShaders) ou de compilacao externa pelo log oficial
  // do port (ex.: prepare-shaders rodando fora do launcher).
  void AtualizarCardsCompilacao() {
    string nomeAtual = compilandoNome;
    long feitos = compilandoFeitos, total = compilandoTotal;
    DateTime inicio = compilandoInicio;
    if (nomeAtual == null) {
      // compilacao externa: processo do port + log de progresso recente
      try {
        bool vodkaRodando = Process.GetProcessesByName("vodka").Length > 0;
        if (vodkaRodando) {
          string[] logs = {
            Caminhos.AppData + @"\app.vglalala.vodka-rdna\logs\prepare-shaders-25dez.log",
            Caminhos.AppData + @"\app.vglalala.vodka-rdna\logs\prepare-shaders.log" };
          foreach (string arq in logs) {
            if (!File.Exists(arq)) continue;
            if ((DateTime.Now - File.GetLastWriteTime(arq)).TotalMinutes > 10) continue;
            string txt = "";
            using (var fs2 = new FileStream(arq, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite)) {
              long ini = Math.Max(0, fs2.Length - 65536);
              fs2.Seek(ini, SeekOrigin.Begin);
              txt = new StreamReader(fs2).ReadToEnd();
            }
            var ms = Regex.Matches(txt, @"PIPELINE_PROGRESS\s+(\d+)\s*/\s*(\d+)");
            if (ms.Count > 0) {
              nomeAtual = "VODKA-RDNA";
              feitos = long.Parse(ms[ms.Count - 1].Groups[1].Value);
              total = long.Parse(ms[ms.Count - 1].Groups[2].Value);
              inicio = File.GetCreationTime(arq);
              break;
            }
          }
        }
      } catch { }
    }
    for (int i = 0; i < Nomes.Length; i++) {
      if (cards[i] == null) continue;
      bool ehAtual = nomeAtual != null && Nomes[i] == nomeAtual;
      bool naFila = filaShaders != null && filaShaders.Contains(Nomes[i]);
      cards[i].DefinirCompilacao(ehAtual, naFila && !ehAtual,
        ehAtual ? feitos : -1, ehAtual ? total : -1, inicio);
    }
  }
  void AtualizarCardsInfo() {
    AtualizarProgressoSave();
    string[] versoesAtuais = Versoes();
    for (int i = 0; i < Nomes.Length; i++) {
      if (cards[i] == null) continue;
      cards[i].Versao = versoesAtuais[i];
      FormatarFpsCard(i);
      string textoShader;
      cards[i].ShaderOk = StatusShaders(Nomes[i], out textoShader);
      cards[i].ShaderTexto = textoShader;
      int minutos = TempoMinutos(Nomes[i]);
      cards[i].TempoTexto = minutos > 0 ? FormatarTempo(minutos) : "";
      // v1.3.0: engasgos da ultima sessao + cadeado + health-check
      cards[i].Fixado = Fixado(Nomes[i]);
      if (cards[i].BotaoFixar != null) {
        cards[i].BotaoFixar.Text = cards[i].Fixado ? "🔒" : "🔓";
        cards[i].BotaoFixar.CorFundo = cards[i].Fixado
          ? Tema.Roxo : Color.FromArgb(36, 37, 44);
        cards[i].BotaoFixar.Invalidate();
      }
      cards[i].EngasgoTexto = TextoEngasgos(Nomes[i]);
      string saudeCard = Config.ExtraDe("saude:" + Nomes[i], "");
      if (saudeCard.StartsWith("problema|"))
        cards[i].AtualizadoTexto = "⚠ health-check: " +
          saudeCard.Substring(9);
      string pw = Config.ExtraDe("pw:" + Nomes[i], "");
      if (pw != "") {
        string[] partes = pw.Split('|');
        if (partes.Length >= 2 && partes[0] != "fora" && partes[0] != "teste")
          cards[i].Selo = "#" + partes[0] + " · " + partes[1].Replace(".", ",") +
            "% PORTWATCH";
        else if (partes[0] == "teste")
          cards[i].Selo = "PORTWATCH · EM TESTE (SEM NOTA COMPLETA)";
        else if (partes[0] == "fora")
          cards[i].Selo = "FORA DO RANKING PORTWATCH";
      }
      // regra do Marcio (24/12): fora do PortWatch + mais de 3 dias sem
      // atualizacao = candidato a sair (o aviso ao abrir pergunta antes)
      int diasMorto = DiasSemAtualizacao(Nomes[i]);
      if (ForaDoPortWatch(Nomes[i]) && diasMorto > 3)
        cards[i].Selo = "⚠ FORA DO PORTWATCH · SEM UPDATE HÁ " + diasMorto + " DIAS";
      cards[i].Invalidate();
    }
    if (relogioCardsShaders == null) {
      relogioCardsShaders = new System.Windows.Forms.Timer();
      relogioCardsShaders.Interval = 1000;
      relogioCardsShaders.Tick += (s2, e2) => AtualizarCardsCompilacao();
      relogioCardsShaders.Start();
    }
    AtualizarCardsCompilacao();
    List<string> puladosBotao;
    shadersPendentesCompilar = FilaCompilarTodos(out puladosBotao).Count;
    AtualizarBotaoCompilarTodos();
    if (rotuloDisco != null)
      rotuloDisco.Text = "Espaço livre: C: " +
        Util.FormatarBytes(Util.EspacoLivre(@"C:\")) + "   ·   D: " +
        Util.FormatarBytes(Util.EspacoLivre(@"D:\"));
  }
  void DetalhePort(string nome) {
    RegistrarHistorico();
    var hist = Historico(nome);
    string textoShader;
    int shaderOk = StatusShaders(nome, out textoShader);
    var sb = new StringBuilder();
    sb.AppendLine(nome + "  ·  versão " + Versoes()[Array.IndexOf(Nomes, nome)]);
    string pw = Config.ExtraDe("pw:" + nome, "");
    if (pw != "") {
      string[] partes = pw.Split('|');
      sb.AppendLine(partes[0] == "fora"
        ? "PortWatch: fora do ranking atual (dado de " +
          (partes.Length > 2 ? partes[2] : "?") + ")"
        : partes[0] == "teste"
        ? "PortWatch: em teste, ainda sem nota completa (dado de " +
          (partes.Length > 2 ? partes[2] : "?") + ")"
        : "PortWatch: #" + partes[0] + " com " + partes[1].Replace(".", ",") +
          "% (dado de " + (partes.Length > 2 ? partes[2] : "?") + ")");
      int diasSem = DiasSemAtualizacao(nome);
      if (diasSem >= 0)
        sb.AppendLine("Última atualização na fonte oficial: há " + diasSem +
          " dia(s)." + (ForaDoPortWatch(nome) && diasSem > 3
            ? " Fora do PortWatch e há mais de 3 dias sem update: " +
              "pela sua regra, ele é candidato a sair do launcher."
            : ""));
    }
    sb.AppendLine("Shaders: " + textoShader + "  (cache em " + CacheShaders(nome) + ")");
    sb.AppendLine("Tempo jogado: " + FormatarTempo(TempoMinutos(nome)) +
      " (sessões antigas estimadas dos logs; daqui pra frente o launcher mede)");
    sb.AppendLine();
    sb.AppendLine("Histórico de FPS (mediana do mundo aberto, draws > 3000):");
    if (hist.Count == 0) sb.AppendLine("  sem medição ainda nos logs.");
    for (int i = hist.Count - 1; i >= 0; i--) {
      DateTime quando;
      string data = hist[i][0];
      if (DateTime.TryParseExact(hist[i][0], "yyyy-MM-dd HH:mm",
          System.Globalization.CultureInfo.InvariantCulture,
          System.Globalization.DateTimeStyles.None, out quando))
        data = quando.ToString("dd/MM/yyyy HH:mm");
      sb.AppendLine("  " + data + "   " + hist[i][1].Replace(".", ",") +
        " FPS de base   (versão " +
        (hist[i][2] == "?" ? "não registrada" : hist[i][2]) + ")");
    }
    sb.AppendLine();
    sb.AppendLine("Meta: 30 FPS de base + frame generation 2x = 60 exibidos.");
    new JanelaInfo(nome + " - histórico", sb.ToString(), hist).Show(this);
  }
  void Comparador() {
    RegistrarHistorico();
    var linhas = new List<string[]>();
    string[] versoes = Versoes();
    foreach (string nomeAtivo in Ativos()) {
      int i = Array.IndexOf(Nomes, nomeAtivo);
      var hist = Historico(Nomes[i]);
      string ultima = "sem medição", data = "-", versaoMedida = "-";
      if (hist.Count > 0) {
        ultima = hist[hist.Count - 1][1].Replace(".", ",") + " FPS";
        DateTime quando;
        data = DateTime.TryParseExact(hist[hist.Count - 1][0], "yyyy-MM-dd HH:mm",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out quando)
          ? quando.ToString("dd/MM HH:mm") : hist[hist.Count - 1][0];
        versaoMedida = hist[hist.Count - 1][2] == "?"
          ? "não registrada" : hist[hist.Count - 1][2];
      }
      string pw = Config.ExtraDe("pw:" + Nomes[i], "");
      string pwTexto = "-";
      if (pw != "") {
        string[] partes = pw.Split('|');
        pwTexto = partes[0] == "fora" ? "fora do ranking"
          : partes[0] == "teste" ? "em teste, sem nota completa"
          : "#" + partes[0] + " (" + partes[1].Replace(".", ",") + "%)";
      }
      linhas.Add(new[] { Nomes[i], versoes[i], ultima, data, versaoMedida,
        hist.Count.ToString(), FormatarTempo(TempoMinutos(Nomes[i])), pwTexto,
        hist.Count > 0 ? hist[hist.Count - 1][1] : "0" });
    }
    linhas.Sort((a, b) => double.Parse(b[8],
      System.Globalization.CultureInfo.InvariantCulture).CompareTo(
      double.Parse(a[8], System.Globalization.CultureInfo.InvariantCulture)));
    var sb = new StringBuilder();
    sb.AppendLine("Comparação honesta: FPS médio (mediana do mundo aberto) da");
    sb.AppendLine("última sessão registrada de cada port, com data e versão");
    sb.AppendLine("da medição. Rotas diferentes mudam o número; para comparar");
    sb.AppendLine("de verdade, jogue a mesma rota em cada um.");
    sb.AppendLine();
    sb.AppendLine(string.Format("{0,-18} {1,-12} {2,-12} {3,-12} {4,-15} {5,-8} {6,-16} {7}",
      "Port", "Versão", "Última média", "Medido em", "Versão medida",
      "Sessões", "Tempo jogado", "PortWatch"));
    sb.AppendLine(new string('-', 118));
    foreach (string[] l in linhas)
      sb.AppendLine(string.Format("{0,-18} {1,-12} {2,-12} {3,-12} {4,-15} {5,-8} {6,-16} {7}",
        l[0], l[1], l[2], l[3], l[4], l[5], l[6], l[7]));
    sb.AppendLine();
    sb.AppendLine("Meta: 30 FPS de base + FG 2x = 60 exibidos.");
    new JanelaInfo("Comparador de ports", sb.ToString(), null, 1040).Show(this);
  }
  // ranking do PortWatch (data/community.json): builds em teste, com
  // todas as partes medidas, nota do Lab; guarda o ultimo dado bom
  void BuscarPortWatch() {
    try {
      // cache com validade (25/12/2026): buscado ha menos de 30 min,
      // usa o dado salvo e nao chama o site de novo
      DateTime buscadoEm;
      if (DateTime.TryParseExact(Config.ExtraDe("pw:buscadoEm", ""),
            "yyyy-MM-dd HH:mm:ss",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out buscadoEm) &&
          (DateTime.Now - buscadoEm).TotalMinutes < 30 &&
          Config.ExtraDe("pw:Clancy", "") != "") {
        Log("PortWatch: usando o dado salvo de " +
          buscadoEm.ToString("HH:mm") + " (cache de 30 min).");
        portWatchPronto = true;
        BeginInvoke(new Action(() => {
          AtualizarCardsInfo(); AtualizarBotaoCompilarTodos();
        }));
        BeginInvoke(new Action(VerificarPortsMortos));
        return;
      }
      string json = Util.BaixarTexto("https://portwatch-vi.xyz/data/community.json");
      string atualizado = Regex.Match(json, "\"updated\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
      DateTime quando;
      string dataTexto = DateTime.TryParse(atualizado,
          System.Globalization.CultureInfo.InvariantCulture,
          System.Globalization.DateTimeStyles.AdjustToUniversal, out quando)
        ? quando.ToLocalTime().ToString("dd/MM HH:mm") : DateTime.Now.ToString("dd/MM HH:mm");
      var builds = new List<string[]>(); // id, score, testers
      var inicios = new List<KeyValuePair<string, int>>();
      foreach (Match m in Regex.Matches(json, "(?m)^    \"([a-z0-9-]+)\": \\{"))
        inicios.Add(new KeyValuePair<string, int>(m.Groups[1].Value, m.Index));
      var porId = new Dictionary<string, string[]>();
      for (int i = 0; i < inicios.Count; i++) {
        int ini = inicios[i].Value;
        int fim = i + 1 < inicios.Count ? inicios[i + 1].Value : json.Length;
        string trecho = json.Substring(ini, fim - ini);
        string status = Regex.Match(trecho, "\"status\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
        var mlab = Regex.Match(trecho, "\"lab\"\\s*:\\s*\\{[^}]*\"score\"\\s*:\\s*([\\d.]+)");
        var mtest = Regex.Match(trecho, "\"testers\"\\s*:\\s*(\\d+)");
        var mneed = Regex.Match(trecho, "\"need\"\\s*:\\s*\\{([^}]+)\\}");
        bool completo = mneed.Success &&
          !Regex.IsMatch(mneed.Groups[1].Value, ":\\s*[1-9]");
        int testers = mtest.Success ? int.Parse(mtest.Groups[1].Value) : 0;
        string score = mlab.Success ? mlab.Groups[1].Value : "0";
        porId[inicios[i].Key] = new[] { status, score, testers.ToString() };
        if (status == "testing" && completo && testers >= 10)
          builds.Add(new[] { inicios[i].Key, score, testers.ToString() });
      }
      builds.Sort((a, b) => {
        int c = double.Parse(b[1], System.Globalization.CultureInfo.InvariantCulture)
          .CompareTo(double.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture));
        return c != 0 ? c : int.Parse(b[2]).CompareTo(int.Parse(a[2]));
      });
      var ids = new Dictionary<string, string> {
        { "Bogdy", "victory-bogdy" }, { "vodka-continued", "vodka-continued" },
        { "Suspect", "suspect" }, { "Darner", "darner" },
        { "WingVIn", "wingvin" }, { "mandy", "mandy" },
        { "larp-more-better", "larp-more-better" }, { "Coroq", "coroq" },
        { "Clancy", "clancy-larp" }, { "ReVive", "victoryx" },
        { "DarlingLucia", "darlinglucia" }, { "LarpCity", "larpcity" },
        { "Yotikz", "yotikz" }, { "VODKA-RDNA", "vodka-rdna" },
        { "Kelvaroq", "kelvaroq" } };
      foreach (var kv in ids) {
        int posicao = builds.FindIndex(b => b[0] == kv.Value);
        string[] info;
        string status = porId.TryGetValue(kv.Value, out info) ? info[0] : "ausente";
        // pw:<port> = posicao|nota|data|status; "teste" = esta no site
        // em teste mas sem nota completa ainda (nao e "fora do site")
        if (posicao >= 0)
          Config.Extra["pw:" + kv.Key] = (posicao + 1) + "|" +
            builds[posicao][1] + "|" + dataTexto + "|" + status;
        else if (status == "testing")
          Config.Extra["pw:" + kv.Key] = "teste|" +
            (info != null ? info[1] : "0") + "|" + dataTexto + "|" + status;
        else
          Config.Extra["pw:" + kv.Key] = "fora|-|" + dataTexto + "|" + status;
      }
      Config.Extra["pw:buscadoEm"] =
        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
      try { Config.Salvar(); } catch { }
      Log("PortWatch atualizado (dado de " + dataTexto + ").");
      portWatchPronto = true;
      BeginInvoke(new Action(() => {
        AtualizarCardsInfo(); AtualizarBotaoCompilarTodos();
      }));
      BeginInvoke(new Action(VerificarPortsMortos));
    } catch (Exception ex) {
      Log("PortWatch: nao consegui buscar (" + MensagemAmigavel(ex) +
        "); mostrando o ultimo dado salvo.");
    }
  }

  // ---------- regra do Marcio (24/12/2026): port morto ----------
  // "se um port parar de ser atualizado por mais de 3 dias e nao estar
  // mais no site do portwatch... pode tirar ele do launcher e colocar
  // outro no lugar" + "quando o launcher abrir pode ter um aviso
  // 'o port X parou de receber atualizacoes! quer apagar?' ai eu clico
  // em sim e ele apaga do meu pc".
  // As DUAS condicoes juntas. Nada e apagado sem ele clicar Sim.
  // Se ele clicar Nao, so pergunta de novo depois de 7 dias.
  bool ForaDoPortWatch(string nome) {
    string pw = Config.ExtraDe("pw:" + nome, "");
    if (pw == "") return false; // sem dado: nao acusa
    string[] partes = pw.Split('|');
    if (partes.Length >= 4) return partes[3] != "testing";
    return partes[0] == "fora"; // formato antigo salvo
  }
  // dias desde a ultima release na fonte oficial; -1 = desconhecido
  int DiasSemAtualizacao(string nome) {
    DateTime quando;
    string iso = Config.ExtraDe("release:" + nome, "");
    if (iso != "" && DateTime.TryParse(iso,
        System.Globalization.CultureInfo.InvariantCulture,
        System.Globalization.DateTimeStyles.AdjustToUniversal, out quando))
      return (int)(DateTime.Now - quando.ToLocalTime()).TotalDays;
    string salvo;
    if (Config.AtualizadoSalvo.TryGetValue(nome, out salvo)) {
      string[] partes = salvo.Split('|');
      if (partes.Length == 2 && DateTime.TryParseExact(partes[1],
          "yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture,
          System.Globalization.DateTimeStyles.None, out quando))
        return (int)(DateTime.Now - quando).TotalDays;
    }
    return -1;
  }
  // roda uma vez por abertura, depois que PortWatch E a verificacao de
  // atualizacoes terminaram (precisa dos dois dados p/ nao acusar errado)
  void VerificarPortsMortos() {
    if (mortosVerificados || !portWatchPronto || !updatesProntos) return;
    if (Util.JogoAberto()) return; // nao interrompe o jogo; fica p/ proxima
    mortosVerificados = true;
    var candidatos = new List<string>();
    foreach (string nome in Ativos()) {
      string faltando;
      if (!PastaOk(nome, out faltando)) continue; // nem instalado
      bool forcado = testarMorto == nome;
      if (!forcado && !ForaDoPortWatch(nome)) continue;
      int dias = DiasSemAtualizacao(nome);
      if (!forcado && dias <= 3) continue;
      if (forcado && dias < 0) dias = 99;
      string recusado = forcado ? "" : Config.ExtraDe("mortoRecusado:" + nome, "");
      DateTime quandoRecusou;
      if (DateTime.TryParseExact(recusado, "yyyy-MM-dd",
          System.Globalization.CultureInfo.InvariantCulture,
          System.Globalization.DateTimeStyles.None, out quandoRecusou) &&
          (DateTime.Now - quandoRecusou).TotalDays < 7)
        continue; // ele disse Nao ha pouco: sem spam a cada abertura
      candidatos.Add(nome);
    }
    foreach (string nome in candidatos) {
      if (Util.JogoAberto()) break;
      int dias = DiasSemAtualizacao(nome);
      var resposta = MessageBox.Show(
        "O port " + nome + " parou de receber atualizações! Quer apagar?\r\n\r\n" +
        "Ele está fora do PortWatch e a última atualização foi há " + dias +
        " dias (sua regra: mais de 3 dias sem update e fora do site).\r\n\r\n" +
        "Sim: apaga a pasta do port do seu PC, tira ele do launcher e " +
        "coloca o próximo elegível do ranking no lugar. Se o save dele " +
        "for o mais novo, ele é preservado antes (save-mestre e backup " +
        "de save nunca são apagados).\r\n" +
        "Não: mantém tudo como está e só pergunto de novo daqui a 7 dias.",
        "Port sem atualizações - " + nome,
        MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
      if (resposta == DialogResult.Yes) {
        ApagarPort(nome);
      } else {
        Config.Extra["mortoRecusado:" + nome] =
          DateTime.Now.ToString("yyyy-MM-dd");
        try { Config.Salvar(); } catch { }
        Log(nome + ": fora do PortWatch e sem update ha " + dias +
          " dias, mas voce mandou manter. Pergunto de novo em 7 dias.");
      }
    }
  }
  // pastas de dados do port fora da pasta dele (save/config/cache).
  // NUNCA inclui a pasta do jogo nem o save-mestre.
  string[] DadosDoPort(string nome) {
    if (nome == "Bogdy") return new[] { Caminhos.LocalAppData + @"\VIctoryBogdy" };
    if (nome == "VODKA-RDNA") return new[] { Caminhos.AppData + @"\app.vglalala.vodka-rdna" };
    if (nome == "Coroq") return new[] { Caminhos.AppData + @"\Coroq", Caminhos.LocalAppData + @"\Coroq" };
    if (nome == "DarlingLucia") return new[] { Caminhos.LocalAppData + @"\DarlingLucia" };
    if (nome == "Kelvaroq") return new[] { Caminhos.AppData + @"\Kelvaroq" };
    if (nome == "Darner") return new[] { Caminhos.LocalAppData + @"\darner" };
    if (nome == "larp-more-better")
      return new[] { Caminhos.LocalAppData + @"\larp-more-better" };
    if (nome == "Suspect") return new[] { Caminhos.LocalAppData + @"\Suspect" };
    if (nome == "ReVive") return new[] { Caminhos.LocalAppData + @"\ReVIve" };
    if (nome == "mandy") return new[] { Caminhos.LocalAppData + @"\Leonida" };
    return new string[0];
  }
  void ApagarPort(string nome) {
    if (Util.JogoAberto()) {
      MessageBox.Show("O jogo está aberto. Feche o jogo antes de apagar um port.",
        "GTA 6 - Ports");
      return;
    }
    string pasta = Config.Pastas[nome];
    // travas de seguranca: nunca a pasta do jogo, raiz ou save-mestre
    string pastaCheia = Path.GetFullPath(pasta).TrimEnd('\\');
    string jogoCheia = Path.GetFullPath(Caminhos.JogoDir).TrimEnd('\\');
    if (pastaCheia.Length < 8 ||
        string.Equals(pastaCheia, jogoCheia, StringComparison.OrdinalIgnoreCase) ||
        pastaCheia.IndexOf("save-mestre", StringComparison.OrdinalIgnoreCase) >= 0) {
      MessageBox.Show("Não apaguei o " + nome + ": a pasta configurada (" +
        pasta + ") não parece ser a pasta de um port. Confira a aba Pastas.",
        "GTA 6 - Ports");
      Log(nome + ": apagamento BLOQUEADO pela trava de seguranca (" + pasta + ").");
      return;
    }
    // preserva o save antes se ele for o mais novo de todos
    try {
      var pastasSave = PastasSave();
      string saveDele;
      if (pastasSave.TryGetValue(nome, out saveDele)) {
        DateTime dele = SaveMaisNovoEm(saveDele);
        bool maisNovo = dele != DateTime.MinValue;
        foreach (var kv in pastasSave) {
          if (kv.Key == nome) continue;
          if (SaveMaisNovoEm(kv.Value) > dele) maisNovo = false;
        }
        if (maisNovo) {
          string backup = Path.Combine(Caminhos.JogoDir,
            "backup-save-" + nome + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
          Util.CopiarPasta(saveDele, backup);
          Log(nome + ": save era o mais novo; copia preservada em " + backup + ".");
          SincronizarSaveDe(nome); // e espalha p/ os outros + save-mestre
        }
      }
    } catch (Exception ex) {
      Log(nome + ": erro ao preservar o save (" + ex.Message +
        "); NAO apaguei o port.");
      MessageBox.Show("Não consegui preservar o save do " + nome +
        ", então não apaguei nada.\r\n" + ex.Message, "GTA 6 - Ports");
      return;
    }
    Cursor = Cursors.WaitCursor;
    try {
      if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
      foreach (string dados in DadosDoPort(nome))
        if (Directory.Exists(dados)) Directory.Delete(dados, true);
      // o Darner mora tambem como darner.exe dentro da pasta do jogo
      if (nome == "Darner") {
        string exeNoJogo = Path.Combine(Caminhos.JogoDir, "darner.exe");
        if (File.Exists(exeNoJogo)) File.Delete(exeNoJogo);
      }
    } catch (Exception ex) {
      Cursor = Cursors.Default;
      Log(nome + ": ERRO ao apagar - " + ex.Message);
      MessageBox.Show("Não consegui apagar tudo do " + nome + ":\r\n" +
        ex.Message + "\r\nEle continua no launcher.", "GTA 6 - Ports");
      return;
    }
    Cursor = Cursors.Default;
    // sai do launcher (sem reserva conhecida desde 01/01/2027:
    // o ReVive ja esta entre os 10)
    var ocultos = Ocultos();
    if (!ocultos.Contains(nome)) ocultos.Add(nome);
    string entrou = null;
    Config.Extra["ocultos"] = string.Join(",", ocultos.ToArray());
    Config.Extra.Remove("mortoRecusado:" + nome);
    try { Config.Salvar(); } catch { }
    Log(nome + " apagado do PC e retirado do launcher (regra dos 3 dias " +
      "fora do PortWatch, confirmado por voce)." +
      (entrou != null ? " " + entrou + " entrou no lugar (botao Baixar no card)." : ""));
    RecarregarPaginas();
    VerificarTudo();
    MessageBox.Show("O " + nome + " foi apagado do PC e saiu do launcher." +
      (entrou != null
        ? "\r\n\r\nO " + entrou + " (próximo elegível Windows/AMD do " +
          "ranking) entrou no lugar dele: é só clicar em Baixar no card."
        : "\r\n\r\nNão há outro port reserva conhecido para entrar no lugar agora."),
      "GTA 6 - Ports");
  }
  // driver da GPU: se mudar, vale recompilar os shaders
  void ConferirDriver() {
    try {
      var psi = new ProcessStartInfo("powershell.exe",
        "-NoProfile -Command \"Get-CimInstance Win32_VideoController | " +
        "Where-Object { $_.Name -like '*Radeon*' } | " +
        "Select-Object -First 1 -ExpandProperty DriverVersion\"");
      psi.UseShellExecute = false;
      psi.CreateNoWindow = true;
      psi.RedirectStandardOutput = true;
      using (var processo = Process.Start(psi)) {
        string versao = processo.StandardOutput.ReadToEnd().Trim();
        processo.WaitForExit(15000);
        if (versao == "") return;
        string anterior = Config.ExtraDe("driver", "");
        Config.Extra["driver"] = versao;
        try { Config.Salvar(); } catch { }
        if (anterior != "" && anterior != versao) {
          Log("Driver da GPU mudou: " + anterior + " -> " + versao + ".");
          BeginInvoke(new Action(() => {
            var resposta = MessageBox.Show(
              "O driver da placa de vídeo mudou (" + anterior + " -> " + versao + ").\r\n\r\n" +
              "Vale recompilar os shaders dos ports, senão a primeira abertura " +
              "de cada um pode demorar ou travar compilando.\r\n\r\n" +
              "Abrir a fila de compilação de shaders agora?",
              "Driver novo detectado", MessageBoxButtons.YesNo,
              MessageBoxIcon.Information);
            if (resposta == DialogResult.Yes) CompilarShadersTodos();
          }));
        }
      }
    } catch { }
  }
  // aviso de versao nova mesmo com o launcher fechado: tarefa agendada
  // do Windows roda o proprio exe com --checar-versoes a cada 6 horas
  void GarantirTarefaAvisos() {
    try {
      if (Config.ExtraDe("avisos", "ligado") != "ligado") return;
      string exe = Application.ExecutablePath;
      // recria sempre: garante caminho do exe atual e tarefa habilitada
      string inicio = DateTime.Now.AddMinutes(2).ToString("HH:mm");
      var psi = new ProcessStartInfo("schtasks.exe",
        "/create /tn \"GTA6-Ports-AvisoVersao\" /sc minute /mo 360 /st " +
        inicio + " /f /tr \"\\\"" + exe + "\\\" --checar-versoes\"");
      psi.UseShellExecute = false;
      psi.CreateNoWindow = true;
      psi.RedirectStandardOutput = true;
      psi.RedirectStandardError = true;
      using (var processo = Process.Start(psi)) {
        processo.StandardOutput.ReadToEnd();
        processo.WaitForExit(10000);
      }
      psi = new ProcessStartInfo("schtasks.exe",
        "/change /tn \"GTA6-Ports-AvisoVersao\" /enable");
      psi.UseShellExecute = false;
      psi.CreateNoWindow = true;
      psi.RedirectStandardOutput = true;
      psi.RedirectStandardError = true;
      using (var processo = Process.Start(psi)) {
        processo.StandardOutput.ReadToEnd();
        processo.WaitForExit(10000);
        if (processo.ExitCode == 0)
          Log("Avisos de versao nova ligados (tarefa do Windows a cada 6h, " +
            "mesmo com o launcher fechado).");
      }
    } catch { }
  }
  void AlternarAvisos() {
    bool ligado = Config.ExtraDe("avisos", "ligado") == "ligado";
    Config.Extra["avisos"] = ligado ? "desligado" : "ligado";
    try { Config.Salvar(); } catch { }
    if (ligado) {
      try {
        var psi = new ProcessStartInfo("schtasks.exe",
          "/delete /tn \"GTA6-Ports-AvisoVersao\" /f");
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        Process.Start(psi);
      } catch { }
      Log("Avisos de versao nova desligados.");
    } else {
      new Thread(GarantirTarefaAvisos).Start();
      Log("Avisos de versao nova ligados.");
    }
    AtualizarBotaoAvisos();
  }
  void AtualizarBotaoAvisos() {
    if (botaoAvisos == null) return;
    bool ligado = Config.ExtraDe("avisos", "ligado") == "ligado";
    botaoAvisos.Text = ligado ? "Avisos de versão: ligados" : "Avisos de versão: desligados";
    botaoAvisos.CorFundo = ligado ? Tema.Roxo : Color.FromArgb(60, 60, 74);
    botaoAvisos.Invalidate();
  }
  // tradutor de sessao/erro: le o log e explica em portugues, sem chute.
  // Fechamento normal vira resumo da sessao; causa so entra com linha de
  // evidencia real no log; aviso (ex. commit alto) nao vira "causa".
  void TraduzirErro(string nome, bool automatico) {
    int causas;
    string texto = MontarTraducao(nome, out causas);
    if (texto == null) {
      if (!automatico) MessageBox.Show("Nenhum log encontrado do " + nome + ".",
        "Tradutor de erro");
      return;
    }
    // automatico: so interrompe se houver causa real com evidencia;
    // fechamento normal (com ou sem aviso) nao abre janela sozinho
    if (automatico && causas == 0) return;
    try {
      File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
        "tradutor-ultima.txt"), texto);
    } catch { }
    new JanelaInfo("Tradutor de erro - " + nome, texto, null).Show(this);
  }
  static string MontarTraducao(string nome, out int causas) {
    causas = 0;
    string logArquivo = null;
    DateTime maisNovo = DateTime.MinValue;
    foreach (string log in LogsDoPort(nome)) {
      if (log != null && File.Exists(log) &&
          File.GetLastWriteTime(log) > maisNovo) {
        maisNovo = File.GetLastWriteTime(log);
        logArquivo = log;
      }
    }
    if (logArquivo == null) return null;
    string txt = "", cabeca = "";
    try {
      using (var fs = File.OpenRead(logArquivo)) {
        using (var sr = new StreamReader(fs)) {
          char[] buf = new char[8192];
          int lidos = sr.Read(buf, 0, buf.Length);
          cabeca = new string(buf, 0, lidos);
        }
      }
      using (var fs = File.OpenRead(logArquivo)) {
        long inicio = Math.Max(0, fs.Length - 512 * 1024);
        fs.Seek(inicio, SeekOrigin.Begin);
        using (var sr = new StreamReader(fs)) txt = sr.ReadToEnd();
      }
    } catch { }
    txt = Regex.Replace(txt, "\x1b\\[[0-9;]*m", "");
    cabeca = Regex.Replace(cabeca, "\x1b\\[[0-9;]*m", "");
    string baixo = txt.ToLowerInvariant();
    string[] linhas = txt.Split('\n');
    // causa so com evidencia: guarda a primeira linha que casa com o padrao
    var achados = new List<string>();
    Action<string, string, string> conferir = (padrao, titulo, oQueFazer) => {
      var m = Regex.Match(baixo, padrao);
      if (!m.Success) return;
      string evidencia = "";
      foreach (string l in linhas) {
        if (Regex.IsMatch(l.ToLowerInvariant(), padrao)) {
          evidencia = l.Trim();
          break;
        }
      }
      if (evidencia.Length > 200) evidencia = evidencia.Substring(0, 200) + "...";
      achados.Add(titulo + "\r\n  -> " + oQueFazer +
        (evidencia != "" ? "\r\n  Evidência no log: " + evidencia : ""));
    };
    conferir(@"device (removed|hung|lost)|dxgi_error_device_(removed|hung|reset)",
      "A placa de vídeo / Direct3D12 caiu (device removed/hung).",
      "Feche o jogo, prepare os shaders de novo (aba Atualizações) e tente " +
      "o preset Equilibrado. Se repetir, o driver pode ter travado: reinicie o PC.");
    conferir(@"out of memory|outofmemory|bad_alloc|allocation failed|failed to allocate|memory allocation (failed|failure)",
      "Faltou memória (RAM ou VRAM).",
      "Feche programas pesados, baixe a densidade (preset Desempenho 60) " +
      "e a distância de desenho.");
    conferir(@"shader compilation failed|failed to compile|pipeline creation failed|failed to create (a )?(graphics |compute )?pipeline|pso creation failed",
      "Erro compilando shaders/pipelines.",
      "Use Preparar shaders na aba Atualizações e espere terminar antes de jogar.");
    conferir(@"0xe06d7363|0xc0000005|unhandled exception|access violation|fatal error|thread panicked|panic:",
      "O jogo fechou com uma exceção não tratada (crash).",
      "Tente abrir de novo; se repetir no mesmo lugar, troque de port ou " +
      "volte o preset para Equilibrado. Atualizar o port também pode corrigir.");
    conferir(@"file not found|no such file|cannot find the file|missing [^\n]*\.(dll|rpf|exe)",
      "Faltou um arquivo do jogo ou do port.",
      "Confira a aba Pastas (Verificar tudo) e se a pasta do jogo está certa.");
    conferir(@"access (is )?denied|permission denied|0x80070005",
      "O Windows negou acesso a um arquivo.",
      "Feche o jogo e o launcher do port, e veja se o antivírus não " +
      "quarentenou algum arquivo do port.");
    conferir(@"(dlss|ngx|frame generation)[^\n]{0,60}(fail|error|unsupported|not supported)",
      "Problema com DLSS/geração de quadros.",
      "Na sua AMD, use FSR + FG FSR (preset Equilibrado já faz isso).");
    // fechamento normal: janela fechada / suspensao / relatorio de saida
    bool fechouNormal =
      baixo.Contains("title: suspending (window closed)") ||
      baixo.Contains("title: ending (suspended)") ||
      baixo.Contains("play finished") ||
      baixo.Contains("clean shutdown") ||
      baixo.Contains("exiting normally") ||
      (baixo.Contains("exitreport") && achados.Count == 0);
    // avisos honestos: nao sao causa do fechamento
    var avisos = new List<string>();
    var mc = Regex.Match(baixo,
      @"commit watch: session peak (\d+)% of windows' commit limit \(([\d.]+) of ([\d.]+) gb\)");
    int commitPico = 0;
    if (mc.Success) int.TryParse(mc.Groups[1].Value, out commitPico);
    if (commitPico >= 90)
      avisos.Add("A memória do Windows chegou a " + commitPico + "% do limite " +
        "(" + mc.Groups[2].Value.Replace(".", ",") + " de " +
        mc.Groups[3].Value.Replace(".", ",") + " GB) durante a sessão. " +
        "Isso não fechou o jogo, mas perto do limite pode dar travadas: " +
        "feche programas pesados antes de jogar.");
    if (baixo.Contains("truekeys") || baixo.Contains("native_keys"))
      avisos.Add("O mod de teclado/mouse (truekeys) apareceu no log. " +
        "Ele quebra o controle no Clancy; mantenha native_keys desligado.");
    causas = achados.Count;
    var sb = new StringBuilder();
    sb.AppendLine("Port: " + nome);
    sb.AppendLine("Log: " + logArquivo);
    sb.AppendLine("Última escrita: " + maisNovo.ToString("dd/MM/yyyy HH:mm"));
    sb.AppendLine();
    if (fechouNormal && achados.Count == 0) {
      sb.AppendLine("Fechou normalmente, sem erro.");
      // resumo util da sessao, so com o que o log realmente diz
      var t0 = Regex.Match(cabeca, @"(\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2})");
      var t1 = Regex.Matches(txt, @"(\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2})");
      DateTime ini, fim;
      if (t0.Success && t1.Count > 0 &&
          DateTime.TryParse(t0.Groups[1].Value, out ini) &&
          DateTime.TryParse(t1[t1.Count - 1].Groups[1].Value, out fim) &&
          fim > ini) {
        int min = (int)Math.Round((fim - ini).TotalMinutes);
        sb.AppendLine("• Sessão de ~" + min + " min.");
      }
      var fg = Regex.Matches(baixo, @"frame generation shown: ([\d.]+) pictures/s");
      if (fg.Count > 0)
        sb.AppendLine("• Quadros exibidos no fim: ~" +
          fg[fg.Count - 1].Groups[1].Value.Replace(".", ",") +
          "/s (com geração de quadros).");
      var mv = Regex.Match(baixo, @"in use \d+ mb \(peak (\d+) mb");
      if (mv.Success) {
        int picoMb;
        if (int.TryParse(mv.Groups[1].Value, out picoMb))
          sb.AppendLine("• Pico de VRAM: ~" +
            (picoMb / 1024.0).ToString("0.0").Replace(".", ",") + " GB.");
      }
    } else if (achados.Count == 0) {
      sb.AppendLine("Não achei a causa no log: nenhuma linha de erro conhecida " +
        "no fim dele, e também não há registro de fechamento normal.");
      sb.AppendLine("Se ele fechou sozinho, tente abrir de novo e me mande o log.");
    } else {
      if (fechouNormal)
        sb.AppendLine("O fechamento foi registrado, mas o log também tem erro:");
      else
        sb.AppendLine("O que deu errado (com evidência no log):");
      foreach (string a in achados) sb.AppendLine("• " + a);
    }
    if (avisos.Count > 0) {
      sb.AppendLine();
      sb.AppendLine("Avisos (não foram a causa do fechamento):");
      foreach (string a in avisos) sb.AppendLine("• " + a);
    }
    sb.AppendLine();
    sb.AppendLine("Últimas linhas do log:");
    int comeco = Math.Max(0, linhas.Length - 25);
    for (int i = comeco; i < linhas.Length; i++)
      if (linhas[i].Trim() != "") sb.AppendLine(linhas[i].Trim());
    return sb.ToString();
  }
  // presets de graficos: Qualidade / Equilibrado / Desempenho 60
  void AplicarPreset(string preset) {
    if (Util.JogoAberto()) {
      MessageBox.Show("O jogo está aberto. Feche o jogo antes de mudar as configurações.",
        "GTA 6 - Ports");
      return;
    }
    string port = portGraficoAtual;
    var valores = new Dictionary<string, string>();
    // chave = rotulo do campo na aba Graficos
    if (preset == "Qualidade") {
      valores["Console"] = "series-x";
      valores["Preset grafico"] = "ultra";
      valores["Upscaler FSR"] = "fsr quality";
      valores["Upscaler"] = "fsr";
      valores["Modo do upscaler"] = "quality";
      valores["Geracao de quadros"] = port == "Clancy" ? "fsr 2x" : "2x";
      valores["Gerador (FSR/XeSS)"] = "fsr";
      valores["Versao do FSR"] = port == "Bogdy" ? "4" : "4";
      valores["Detalhe de textura"] = "full";
      valores["Pedestres"] = "75%";
      valores["Transito"] = "75%";
      valores["Distancia de desenho"] = "75%";
      valores["Pedestres (%)"] = "75";
      valores["Transito (%)"] = "75";
      valores["Distancia de desenho (%)"] = "75";
      valores["Escala de render (%)"] = "67";
      valores["Ray tracing"] = "on";
    } else if (preset == "Equilibrado") {
      valores["Console"] = "series-s";
      valores["Preset grafico"] = "medium";
      valores["Upscaler FSR"] = "fsr balanced";
      valores["Upscaler"] = "fsr";
      valores["Modo do upscaler"] = "balanced";
      valores["Geracao de quadros"] = port == "Clancy" ? "fsr 2x" : "2x";
      valores["Gerador (FSR/XeSS)"] = "fsr";
      valores["Versao do FSR"] = "4";
      valores["Detalhe de textura"] = port == "Bogdy" ? "default" : "1 level down";
      valores["Pedestres"] = "50%";
      valores["Transito"] = "50%";
      valores["Distancia de desenho"] = "50%";
      valores["Pedestres (%)"] = "50";
      valores["Transito (%)"] = "50";
      valores["Distancia de desenho (%)"] = "50";
      valores["Escala de render (%)"] = "58";
      valores["Ray tracing"] = "off";
    } else { // Desempenho 60: perfil unico 23/12 (3440x1440 ultrawide,
      // series-s/medium, FSR balanced, FG 2x, densidade 40%, mira 60 exibidos)
      valores["Console"] = "series-s";
      valores["Preset grafico"] = "medium";
      valores["Resolucao"] = "3440x1440";
      // VODKA-RDNA: ultrawide quebrado no port desde a 1.4.2 (16:9 com
      // barras pretas mesmo com o toggle ligado; issues #366/#418).
      // O preset nao promete ultrawide nele ate a correcao sair.
      if (port != "VODKA-RDNA") valores["Ultrawide"] = "true";
      valores["VSync"] = port == "Clancy" ? "off" : "false";
      valores["Upscaler FSR"] = "fsr balanced";
      valores["Upscaler"] = "fsr";
      valores["Modo do upscaler"] = "balanced";
      valores["Geracao de quadros"] = port == "Clancy" ? "fsr 2x" : "2x";
      valores["Gerador (FSR/XeSS)"] = "fsr";
      valores["Versao do FSR"] = "4";
      valores["Detalhe de textura"] = "1 level down";
      valores["Pedestres"] = "40%";
      valores["Transito"] = "40%";
      valores["Distancia de desenho"] = "50%";
      valores["Pedestres (%)"] = "40";
      valores["Transito (%)"] = "40";
      valores["Distancia de desenho (%)"] = "50";
      valores["Escala de render (%)"] = "58";
      valores["Ray tracing"] = "off";
      valores["Limite de FPS"] = "60";
    }
    if (port == "LarpCity") {
      // upscaler/FG do LarpCity ficam no menu F10 dentro do jogo;
      // aqui so o que o options.ini expoe de verdade
      valores.Clear();
      valores["Versao do FSR FG"] = "default"; // a mais nova do driver
      valores["Limite de FPS"] = "60";
    }
    if (port == "Coroq")
      valores["Textura (0=full, 1=abaixo)"] = preset == "Qualidade" ? "0" : "1";
    int aplicados = 0;
    foreach (Campo c in camposPorPort[port]) {
      string valor;
      if (!valores.TryGetValue(c.Rotulo, out valor)) continue;
      if (Array.IndexOf(c.Opcoes, valor) < 0) continue;
      c.Combo.Text = valor;
      aplicados++;
    }
    // ray tracing onde a chave e conhecida
    try {
      if (port == "Bogdy" && File.Exists(Caminhos.BogdySettings))
        Util.EscreverIni(Caminhos.BogdySettings, "ray_tracing",
          preset == "Desempenho 60" ? "off" : "on");
      if (port == "larp-more-better" && File.Exists(Caminhos.LmbToml)) {
        Util.EscreverIni(Caminhos.LmbToml, "rt_ultra",
          preset == "Qualidade" ? "\"on\"" : "\"off\"");
        Util.EscreverIni(Caminhos.LmbToml, "fg_backend", "\"fsr\"");
        Util.EscreverIni(Caminhos.LmbToml, "fg_multiplier", "\"2x\"");
      }
    } catch { }
    SalvarGraficos();
    Log("Preset " + preset + " aplicado no " + port + " (" + aplicados +
      " ajustes). Sem backup de config (regra: so save tem backup).");
  }
  Dictionary<string, string> PastasSave() {
    // locais reais conferidos; Suspect/WingVIn/mandy/ReVive ainda
    // presumidos ate a 1a abertura confirmar (01/01/2027)
    var todas = new Dictionary<string, string> {
      { "Bogdy", Caminhos.BogdyRaiz + @"\data\7952987A\saves" },
      { "vodka-continued", Caminhos.VodkaContDir + @"\data\7952987A\saves" },
      { "Suspect", Caminhos.LocalAppData + @"\Suspect\native\home\data\7952987A\saves" },
      { "Darner", Caminhos.LocalAppData + @"\darner\data\7952987A\saves" },
      { "WingVIn", Caminhos.WingVInDir + @"\saves\7952987A\saves" },
      { "mandy", Caminhos.LocalAppData + @"\Leonida\data\7952987A\saves" },
      { "larp-more-better", Caminhos.LmbDir + @"\data\7952987A\saves" },
      { "Coroq", Caminhos.LocalAppData + @"\Coroq\data\7952987A\saves" },
      { "Clancy", Caminhos.ClancyDir + @"\data\7952987A\saves" },
      { "ReVive", Caminhos.LocalAppData + @"\ReVIve\data\7952987A\saves" },
      { "DarlingLucia", Caminhos.LocalAppData + @"\DarlingLucia\data\7952987A\saves" },
      { "LarpCity", Caminhos.LarpCityDir + @"\data\7952987A\saves" },
      { "Yotikz", Caminhos.YotikzDir + @"\data\7952987A\saves" },
      { "VODKA-RDNA", Caminhos.JogoDir + @"\data\7952987A\saves" },
      { "Kelvaroq", Caminhos.KelvaroqDir + @"\data\7952987A\saves" },
      { "save-mestre", Caminhos.JogoDir + @"\save-mestre\7952987A\saves" }
    };
    // v1.3.0 canario: caminho de save confirmado por ele tem prioridade
    foreach (string nomeSave in new List<string>(todas.Keys)) {
      string confirmadoSave = Config.ExtraDe("caminhoSave:" + nomeSave, "");
      if (confirmadoSave != "") todas[nomeSave] = confirmadoSave;
    }
    // so os ativos + save-mestre (reserva/oculto nao recebe save)
    var ativos = Ativos();
    var resultado = new Dictionary<string, string>();
    foreach (var kv in todas)
      if (kv.Key == "save-mestre" || ativos.Contains(kv.Key))
        resultado[kv.Key] = kv.Value;
    return resultado;
  }
  static DateTime SaveMaisNovoEm(string pasta) {
    DateTime maisNovo = DateTime.MinValue;
    try {
      if (!Directory.Exists(pasta)) return maisNovo;
      foreach (string f in Directory.GetFiles(pasta, "*", SearchOption.AllDirectories)) {
        DateTime t = File.GetLastWriteTime(f);
        if (t > maisNovo) maisNovo = t;
      }
    } catch { }
    return maisNovo;
  }
  // v1.3.1: progresso do save lido do cabecalho SARC (float no
  // offset 344 = % de conclusao total; titulo da missao em UTF-16).
  // O % so da historia (o ~30% da tela do jogo) fica na parte
  // cifrada do save: o jogo nao expoe, entao nao inventamos.
  // Retorna null se nenhum save legivel; senao [pct, titulo, data].
  string[] LerProgressoSave(string pasta) {
    try {
      if (pasta == null || !Directory.Exists(pasta)) return null;
      string[] melhor = null; double melhorPct = -1;
      DateTime melhorData = DateTime.MinValue;
      foreach (string f in Directory.GetFiles(pasta, "0",
          SearchOption.AllDirectories)) {
        string dirVersao = Path.GetDirectoryName(f);
        string dirSlot = Path.GetDirectoryName(dirVersao);
        if (dirSlot == null ||
            !Path.GetFileName(dirSlot).StartsWith("SARC",
              StringComparison.OrdinalIgnoreCase)) continue;
        byte[] head = new byte[512];
        int lidos;
        using (var fs = File.OpenRead(f)) lidos = fs.Read(head, 0, 512);
        if (lidos < 348) continue;
        double pct = BitConverter.ToSingle(head, 344);
        if (double.IsNaN(pct) || pct <= 0 || pct > 100) continue;
        DateTime data = File.GetLastWriteTime(f);
        if (pct < melhorPct - 0.001) continue;
        if (Math.Abs(pct - melhorPct) <= 0.001 && data <= melhorData)
          continue;
        string bruto = Encoding.Unicode.GetString(head, 0x20, 0x160);
        var m = Regex.Match(bruto, "[ -~\u00C0-\u00FF]{4,}");
        melhorPct = pct; melhorData = data;
        melhor = new string[] {
          pct.ToString("0.00", System.Globalization.CultureInfo
            .InvariantCulture).Replace(".", ","),
          m.Success ? m.Value.Trim() : "",
          data.ToString("dd/MM HH:mm") };
      }
      return melhor;
    } catch { return null; }
  }
  // texto curto do progresso principal (save-mestre; se nao der,
  // o port com save mais novo). "" se nenhum save legivel.
  string TextoProgressoSave() {
    try {
      var pastas = PastasSave();
      string[] prog = LerProgressoSave(pastas["save-mestre"]);
      if (prog == null) {
        DateTime maisNovo = DateTime.MinValue; string pastaNova = null;
        foreach (var kv in pastas) {
          if (kv.Key == "save-mestre") continue;
          DateTime t = SaveMaisNovoEm(kv.Value);
          if (t > maisNovo) { maisNovo = t; pastaNova = kv.Value; }
        }
        prog = LerProgressoSave(pastaNova);
      }
      if (prog == null) return "";
      return prog[0] + "% de conclusão total" +
        (prog[1] != "" ? " · " + prog[1] : "") +
        " · save de " + prog[2];
    } catch { return ""; }
  }
  // v1.3.1: assinatura do conteudo do save (arquivos SARC/Player/
  // Settings, caminho relativo + tamanho + SHA-256). Saves vindos
  // da mesma sincronizacao tem assinatura igual = nao e conflito.
  string AssinaturaSave(string pasta) {
    try {
      if (pasta == null || !Directory.Exists(pasta)) return "";
      var arquivos = new List<string>();
      foreach (string f in Directory.GetFiles(pasta, "*",
          SearchOption.AllDirectories)) {
        string rel = f.Substring(pasta.Length).TrimStart('\\', '/');
        if (rel.IndexOf("-backup-", StringComparison.OrdinalIgnoreCase) >= 0 ||
            rel.IndexOf("-suspeito-", StringComparison.OrdinalIgnoreCase) >= 0 ||
            rel.IndexOf("saves-teste", StringComparison.OrdinalIgnoreCase) >= 0)
          continue;
        arquivos.Add(rel);
      }
      arquivos.Sort(StringComparer.OrdinalIgnoreCase);
      using (var sha = SHA256.Create()) {
        var sb = new StringBuilder();
        foreach (string rel in arquivos) {
          string f = Path.Combine(pasta, rel);
          byte[] h;
          using (var fs = File.OpenRead(f)) h = sha.ComputeHash(fs);
          sb.Append(rel).Append('|').Append(new FileInfo(f).Length)
            .Append('|').Append(BitConverter.ToString(h)).Append('\n');
        }
        byte[] total = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
        return BitConverter.ToString(total).Replace("-", "").Substring(0, 16);
      }
    } catch { return ""; }
  }
  // agrupa nomes pela assinatura: 1 grupo = sem conflito de verdade
  static Dictionary<string, List<string>> AgruparPorAssinatura(
      List<string> nomes, Dictionary<string, string> assinaturas) {
    var grupos = new Dictionary<string, List<string>>();
    foreach (string nome in nomes) {
      string a;
      if (!assinaturas.TryGetValue(nome, out a) || a == "") a = "?" + nome;
      List<string> g;
      if (!grupos.TryGetValue(a, out g)) { g = new List<string>(); grupos[a] = g; }
      g.Add(nome);
    }
    return grupos;
  }
  // atualiza os rotulos de progresso (Jogar, Save e barra lateral)
  void AtualizarProgressoSave() {
    try {
      string texto = TextoProgressoSave();
      if (paginas[0] != null) {
        var sub = FilhoNome(paginas[0], "subtituloPagina") as Label;
        if (sub != null)
          sub.Text = Ativos().Count + " ports, um save. Escolha e entre em Leonida." +
            (texto != "" ? "  Save: " + texto.Replace(" de conclusão total", "% total")
              .Replace("%%", "%") + "." : "");
      }
      if (paginas[3] != null) {
        var rot = FilhoNome(paginas[3], "progressoSave") as Label;
        if (rot != null)
          rot.Text = texto != "" ? "Progresso atual: " + texto
            : "Progresso atual: nenhum save legível ainda.";
      }
      if (barraLateral != null) {
        var rot2 = FilhoNome(barraLateral, "progressoSidebar") as Label;
        if (rot2 != null)
          rot2.Text = texto != "" ? "save: " + texto.Split('·')[0].Trim() : "";
      }
    } catch { }
  }
  void FotografarSaves() {
    saveBaseline.Clear();
    foreach (var kv in PastasSave()) saveBaseline[kv.Key] = SaveMaisNovoEm(kv.Value);
  }
  // save automatico ao fechar o jogo, com conflito perguntado.
  // No maximo UM dialogo por vez e uma vez por carimbo de save: o carimbo
  // ja perguntado fica salvo na config (saveperguntado:<port>) antes de
  // abrir o dialogo, entao disparo repetido do timer/watcher e ignorado.
  void SaveAutomatico() {
    if (dialogoSaveAberto) return;
    try {
      var mudaram = new List<string>();
      var carimbos = new Dictionary<string, DateTime>();
      foreach (var kv in PastasSave()) {
        if (kv.Key == "save-mestre") continue;
        DateTime antes;
        if (!saveBaseline.TryGetValue(kv.Key, out antes)) antes = DateTime.MinValue;
        DateTime agora = SaveMaisNovoEm(kv.Value);
        if (agora <= antes.AddSeconds(20)) continue;
        if (Config.ExtraDe("saveperguntado:" + kv.Key, "") ==
            agora.Ticks.ToString()) continue; // ja perguntado este carimbo
        mudaram.Add(kv.Key);
        carimbos[kv.Key] = agora;
      }
      if (mudaram.Count == 0) return;
      // v1.3.1: saves identicos (mesma assinatura) vindos de uma
      // sincronizacao nao sao conflito. Se todos os que mudaram tem
      // o mesmo conteudo do save-mestre, nem pergunta: ja esta tudo
      // sincronizado, so atualiza a baseline em silencio.
      var pastasAgora = PastasSave();
      var assinaturas = new Dictionary<string, string>();
      foreach (string nome in mudaram)
        assinaturas[nome] = AssinaturaSave(pastasAgora[nome]);
      string assinaturaMestre = AssinaturaSave(pastasAgora["save-mestre"]);
      var grupos = AgruparPorAssinatura(mudaram, assinaturas);
      if (grupos.Count == 1 && assinaturaMestre != "" &&
          assinaturas[mudaram[0]] == assinaturaMestre) {
        foreach (string nome in mudaram) {
          Config.Extra["saveperguntado:" + nome] =
            carimbos[nome].Ticks.ToString();
          saveBaseline[nome] = carimbos[nome];
        }
        try { Config.Salvar(); } catch { }
        Log("Save automatico: " + mudaram.Count +
          " port(s) com o mesmo save do save-mestre (sincronizacao); " +
          "sem conflito, nada a fazer.");
        AtualizarProgressoSave();
        return;
      }
      // mesmo conteudo entre si (mas diferente do mestre): trata
      // como um save so, pergunta uma vez pela fonte mais nova
      if (grupos.Count == 1 && mudaram.Count > 1) {
        string fonteUnica = mudaram[0];
        foreach (string nome in mudaram)
          if (carimbos[nome] > carimbos[fonteUnica]) fonteUnica = nome;
        Log("Save automatico: " + mudaram.Count +
          " ports com save identico; tratando como um so (" +
          fonteUnica + ").");
        mudaram = new List<string> { fonteUnica };
      }
      // marca como perguntado e atualiza a baseline ANTES do dialogo:
      // mesmo se algo disparar de novo, nao pergunta outra vez.
      foreach (string nome in mudaram) {
        Config.Extra["saveperguntado:" + nome] = carimbos[nome].Ticks.ToString();
        saveBaseline[nome] = carimbos[nome];
      }
      try { Config.Salvar(); } catch { }
      dialogoSaveAberto = true;
      try {
        if (mudaram.Count == 1) {
          string fonte = mudaram[0];
          var resposta = MessageBox.Show(
            "O save do " + fonte + " mudou nessa sessão.\r\n\r\n" +
            "Sincronizar para os outros ports e o save-mestre agora?\r\n" +
            "(backup do save é feito antes de trocar; save mais novo de " +
            "outro port nunca é sobrescrito)",
            "Save automático", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
          if (resposta == DialogResult.Yes)
            new Thread(() => SincronizarSaveDe(fonte)).Start();
          else Log("Save automatico: sincronizacao recusada por voce.");
        } else {
          var sb = new StringBuilder();
          sb.AppendLine("Saves diferentes mudaram, então não vou decidir sozinho:");
          foreach (string nome in mudaram)
            sb.AppendLine("• " + nome + ": " +
              carimbos[nome].ToString("dd/MM HH:mm:ss"));
          sb.AppendLine();
          sb.AppendLine("Use a aba Save para sincronizar o mais novo, ou me peça.");
          MessageBox.Show(sb.ToString(), "Save automático - conflito",
            MessageBoxButtons.OK, MessageBoxIcon.Warning);
          Log("Save automatico: conflito entre " + string.Join(", ", mudaram.ToArray()) +
            "; nada sobrescrito.");
        }
      } finally { dialogoSaveAberto = false; }
    } catch (Exception ex) { Log("Save automatico: ERRO - " + ex.Message); }
  }
  // Ao abrir o launcher: se um save esta mais novo que o save-mestre e
  // ainda nao foi perguntado (ex.: launcher fechou com a pergunta aberta),
  // pergunta uma unica vez. Carimbo ja perguntado nao repete.
  void VerificarSavePendente() {
    try {
      if (Util.JogoAberto() || dialogoSaveAberto) return;
      DateTime mestre = SaveMaisNovoEm(PastasSave()["save-mestre"]);
      bool pendente = false;
      foreach (var kv in PastasSave()) {
        if (kv.Key == "save-mestre") continue;
        DateTime agora = SaveMaisNovoEm(kv.Value);
        if (agora > mestre.AddSeconds(20) &&
            Config.ExtraDe("saveperguntado:" + kv.Key, "") !=
              agora.Ticks.ToString()) {
          saveBaseline[kv.Key] = DateTime.MinValue;
          pendente = true;
        }
      }
      if (pendente) SaveAutomatico();
    } catch { }
  }
  void AoAbrirJogo() {
    FotografarSaves();
    if (inicioJogo == DateTime.MinValue) inicioJogo = DateTime.Now;
  }
  void AoFecharJogo() {
    if (fechamentoJogoEmAndamento) return;
    fechamentoJogoEmAndamento = true;
    try { AoFecharJogoInterno(); }
    finally { fechamentoJogoEmAndamento = false; }
  }
  void AoFecharJogoInterno() {
    string nomeSessao = portJogando;
    DateTime inicioSessao = inicioJogo;
    RegistrarHistorico();
    MostrarFps();
    AtualizarCardsInfo();
    Log("Jogo fechou: FPS medio recalculado dos logs.");
    if (portJogando != null && inicioJogo != DateTime.MinValue) {
      int minutos = (int)Math.Round((DateTime.Now - inicioJogo).TotalMinutes);
      if (minutos >= 1) {
        Config.Extra["tempo:" + portJogando] =
          (TempoMinutos(portJogando) + minutos).ToString();
        Log(portJogando + ": sessao de " + minutos + " min registrada (" +
          FormatarTempo(TempoMinutos(portJogando)) + " no total).");
      }
      // versao das sessoes deste periodo no historico: e o que liga a
      // media a versao instalada (card sai do amarelo ao medir a atual)
      var hist = Historico(portJogando);
      bool carimbou = false;
      foreach (string[] ses in hist) {
        DateTime quandoSes;
        if (ses[2] == "?" && DateTime.TryParseExact(ses[0],
            "yyyy-MM-dd HH:mm",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out quandoSes) &&
            quandoSes >= inicioJogo.AddMinutes(-2)) {
          ses[2] = Versoes()[Array.IndexOf(Nomes, portJogando)];
          carimbou = true;
        }
      }
      if (carimbou) {
        var partes = new List<string>();
        foreach (string[] ses in hist) partes.Add(string.Join("|", ses));
        Config.Extra["hist:" + portJogando] = string.Join(";", partes.ToArray());
      }
      try { Config.Salvar(); } catch { }
      RegistrarHistorico();
      MostrarFps();
      AtualizarCardsInfo();
      string nome = portJogando;
      portJogando = null;
      inicioJogo = DateTime.MinValue;
      TraduzirErro(nome, true);
    } else {
      inicioJogo = DateTime.MinValue;
    }
    // v1.3.0: sessao de teste com copia decide aqui; senao, save
    // automatico normal. Canario: sessao longa sem gravar log nem
    // save no lugar conhecido = caminho pode ter mudado.
    if (nomeSessao != null && inicioSessao != DateTime.MinValue &&
        (DateTime.Now - inicioSessao).TotalMinutes >= 2) {
      DateTime logSessao = DateTime.MinValue;
      foreach (string log in LogsDoPort(nomeSessao))
        if (log != null && File.Exists(log) &&
            File.GetLastWriteTime(log) > logSessao)
          logSessao = File.GetLastWriteTime(log);
      string pastaSaveSessao;
      DateTime saveSessao = PastasSave().TryGetValue(nomeSessao, out pastaSaveSessao)
        ? SaveMaisNovoEm(pastaSaveSessao) : DateTime.MinValue;
      if (logSessao < inicioSessao.AddMinutes(-2) &&
          saveSessao < inicioSessao.AddMinutes(-2)) {
        Log("Canario: sessao do " + nomeSessao +
          " nao gravou log nem save no lugar conhecido.");
        VerificarCanario(nomeSessao, true);
      }
    }
    if (Config.ExtraDe("testeSave", "") != "") ResolverTesteSave(true);
    else SaveAutomatico();
    FotografarSaves();
  }

  // ---------- auto-update do proprio launcher ----------
  // Botao na barra lateral, mesmo padrao aceso/apagado dos outros:
  // apagado verificando/atualizado, aceso em roxo quando ha versao
  // nova no GitHub. Clicar apagado reverifica e diz o resultado.
  void AtualizarBotaoLauncher() {
    if (botaoAtualizarLauncher == null) return;
    if (InvokeRequired) {
      if (IsHandleCreated) BeginInvoke(new Action(AtualizarBotaoLauncher));
      return;
    }
    if (atualizandoLauncher) {
      botaoAtualizarLauncher.Text = "⬆  Atualizando launcher...";
      botaoAtualizarLauncher.Apagado = true;
    } else if (verificandoLauncher) {
      botaoAtualizarLauncher.Text = "⟳  Verificando launcher...";
      botaoAtualizarLauncher.Apagado = true;
    } else if (launcherNovaVersao != null) {
      botaoAtualizarLauncher.Text = "⬆  Launcher novo: v" + launcherNovaVersao;
      botaoAtualizarLauncher.Apagado = false;
      botaoAtualizarLauncher.CorFundo = Tema.Roxo;
    } else if (launcherVerificado && launcherErro == null) {
      botaoAtualizarLauncher.Text = "✓  Launcher atualizado";
      botaoAtualizarLauncher.Apagado = true;
    } else {
      botaoAtualizarLauncher.Text = "⬆  Atualizar o launcher";
      botaoAtualizarLauncher.Apagado = true;
    }
    botaoAtualizarLauncher.Cursor = botaoAtualizarLauncher.Apagado
      ? Cursors.Default : Cursors.Hand;
    botaoAtualizarLauncher.Invalidate();
  }
  // le a release mais nova (estavel) do repo; devolve texto-resumo.
  // Estatico p/ o modo sem janela nao precisar criar o formulario.
  static string ConsultarReleaseLauncherEstatico(out string versaoNova,
      out string notas, out string urlExe, out string urlHash) {
    string json = Util.BaixarTexto("https://api.github.com/repos/" +
      VersaoLauncher.Repo + "/releases/latest");
    var mt = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([^\"]+)\"");
    if (!mt.Success) throw new Exception("a resposta do GitHub nao trouxe a versao");
    string versao = mt.Groups[1].Value.Trim();
    urlExe = ""; urlHash = "";
    foreach (Match m in Regex.Matches(json,
        "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"")) {
      string url = m.Groups[1].Value;
      if (url.EndsWith("/GTA6-Ports.exe")) urlExe = url;
      else if (url.EndsWith("/GTA6-Ports.exe.sha256")) urlHash = url;
    }
    notas = NotasDoTrecho(json);
    versaoNova =
      CompararVersao(versao, VersaoLauncher.Efetiva) > 0 ? versao : null;
    return "launcher: instalada v" + VersaoLauncher.Efetiva +
      ", mais nova no GitHub v" + versao +
      (versaoNova != null ? " (tem atualizacao!)" : " (atualizado)");
  }
  string ConsultarReleaseLauncher() {
    string resumo = ConsultarReleaseLauncherEstatico(
      out launcherNovaVersao, out launcherNotas,
      out launcherUrlExe, out launcherUrlHash);
    return resumo;
  }
  void VerificarLauncher(Action aoTerminar) {
    if (atualizandoLauncher) return;
    if (verificandoLauncher) {
      // ja tem uma verificacao rodando (a automatica da abertura):
      // guarda o retorno p/ chamar quando ela terminar, sem perder
      // o clique de quem apertou o botao no meio do caminho
      if (aoTerminar != null) lock (aoVerificarLauncher)
        aoVerificarLauncher.Add(aoTerminar);
      return;
    }
    verificandoLauncher = true;
    AtualizarBotaoLauncher();
    new Thread(() => {
      try {
        string resumo = ConsultarReleaseLauncher();
        launcherErro = null;
        Log(resumo + ".");
      } catch (Exception ex) {
        launcherErro = MensagemAmigavel(ex);
        launcherNovaVersao = null;
        Log("launcher: nao consegui verificar (" + launcherErro + ")");
      } finally {
        verificandoLauncher = false;
        launcherVerificado = true;
        AtualizarBotaoLauncher();
        var retornos = new List<Action>();
        if (aoTerminar != null) retornos.Add(aoTerminar);
        lock (aoVerificarLauncher) {
          retornos.AddRange(aoVerificarLauncher);
          aoVerificarLauncher.Clear();
        }
        foreach (var retorno in retornos)
          if (IsHandleCreated) BeginInvoke(retorno);
      }
    }).Start();
  }
  void ClicarAtualizarLauncher() {
    if (atualizandoLauncher) return;
    if (launcherNovaVersao != null) { ConfirmarAtualizarLauncher(); return; }
    // apagado: reverifica e conta o resultado (nunca finge atualizado)
    VerificarLauncher(() => {
      if (launcherNovaVersao != null) ConfirmarAtualizarLauncher();
      else if (launcherErro != null)
        MessageBox.Show("Não consegui verificar se há versão nova do " +
          "launcher (" + launcherErro + ").\r\nSua versão continua a v" +
          VersaoLauncher.Atual + ", nada foi mexido.",
          "Atualizar o launcher");
      else
        MessageBox.Show("O launcher já está na versão mais nova (v" +
          VersaoLauncher.Atual + ").", "Atualizar o launcher");
    });
  }
  void ConfirmarAtualizarLauncher() {
    if (launcherUrlExe == "" || launcherUrlHash == "") {
      MessageBox.Show("A versão v" + launcherNovaVersao + " existe no " +
        "GitHub, mas a release não trouxe o exe com o SHA-256 para " +
        "conferir. Por segurança, não vou instalar sem conferir.",
        "Atualizar o launcher");
      return;
    }
    string notas = launcherNotas != null && launcherNotas != ""
      ? launcherNotas : "(sem notas nesta versão)";
    if (notas.Length > 1800) notas = notas.Substring(0, 1800) + "\r\n[...]";
    var resposta = MessageBox.Show(
      "Atualizar o launcher da v" + VersaoLauncher.Atual + " para a v" +
      launcherNovaVersao + "?\r\n\r\nO que mudou:\r\n" + notas +
      "\r\n\r\nEle baixa, confere a assinatura, troca o programa e " +
      "reabre sozinho. Suas pastas, ordem dos cards e médias de FPS " +
      "ficam como estão.",
      "Atualizar o launcher", MessageBoxButtons.YesNo,
      MessageBoxIcon.Information);
    if (resposta != DialogResult.Yes) return;
    new Thread(BaixarEInstalarLauncher).Start();
  }
  void BaixarEInstalarLauncher() {
    atualizandoLauncher = true;
    AtualizarBotaoLauncher();
    string exeAtual = Application.ExecutablePath;
    string pasta = Path.GetDirectoryName(exeAtual);
    string nomeBase = Path.GetFileNameWithoutExtension(exeAtual);
    string temporario = Path.Combine(pasta, nomeBase + "-novo.exe.tmp");
    string antigo = Path.Combine(pasta, nomeBase + "-antigo.exe");
    bool trocou = false;
    try {
      Log("launcher: baixando v" + launcherNovaVersao + "...");
      ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
      using (var wc = new Util.ClienteDownload()) {
        wc.Headers.Add("User-Agent", "GTA6-Ports-Launcher");
        wc.DownloadFile(launcherUrlExe, temporario);
      }
      var info = new FileInfo(temporario);
      if (info.Length < 100000)
        throw new Exception("o arquivo baixado veio pequeno demais (" +
          info.Length + " bytes)");
      using (var fs = File.OpenRead(temporario)) {
        if (fs.ReadByte() != 'M' || fs.ReadByte() != 'Z')
          throw new Exception("o arquivo baixado nao e um programa do Windows");
      }
      string esperado = Util.BaixarTexto(launcherUrlHash).ToLower();
      string calculado = Util.Sha256(temporario);
      if (!esperado.Contains(calculado))
        throw new Exception("assinatura SHA-256 nao bate, atualizacao " +
          "cancelada por seguranca");
      Log("launcher: assinatura confere, trocando o programa...");
      // exe rodando nao pode ser sobrescrito, mas pode ser renomeado;
      // a config (launcher-config.json) nao e tocada
      if (File.Exists(antigo)) File.Delete(antigo);
      File.Move(exeAtual, antigo);
      try {
        File.Move(temporario, exeAtual);
        trocou = true;
      } catch {
        File.Move(antigo, exeAtual); // desfaz: volta o que estava
        throw;
      }
      Log("launcher: atualizado para v" + launcherNovaVersao +
        ", reabrindo...");
      var psi = new ProcessStartInfo(exeAtual, "--atualizado");
      psi.WorkingDirectory = pasta;
      psi.UseShellExecute = true;
      Process.Start(psi);
      BeginInvoke(new Action(() => { Close(); }));
    } catch (Exception ex) {
      try { if (File.Exists(temporario)) File.Delete(temporario); } catch { }
      Log("launcher: ERRO na atualizacao - " + MensagemAmigavel(ex));
      BeginInvoke(new Action(() => MessageBox.Show(
        "Não consegui atualizar o launcher: " + MensagemAmigavel(ex) +
        "\r\n\r\nNada foi quebrado: você continua na v" +
        VersaoLauncher.Atual + (trocou ? " (o programa novo ja esta no " +
        "lugar; feche e abra de novo)" : "") + ".",
        "Atualizar o launcher")));
    } finally {
      atualizandoLauncher = false;
      AtualizarBotaoLauncher();
    }
  }

  // ---------- v1.3.0: as 10 melhorias (01/01/2027) ----------
  // 6) Avisar quando cada coisa terminar: balao do Windows + log.
  // Respeita o liga/desliga de avisos que ja existia.
  void Avisar(string titulo, string texto) {
    Log("Aviso: " + titulo + " - " + texto);
    if (Config.ExtraDe("avisos", "ligado") != "ligado") return;
    try {
      if (InvokeRequired) {
        if (IsHandleCreated) BeginInvoke(new Action(() => Avisar(titulo, texto)));
        return;
      }
      if (iconeAviso == null) {
        iconeAviso = new NotifyIcon();
        iconeAviso.Icon = Icon != null ? Icon : SystemIcons.Application;
        iconeAviso.Text = "GTA 6 - Ports";
        iconeAviso.Visible = true;
      }
      iconeAviso.BalloonTipTitle = titulo;
      iconeAviso.BalloonTipText = texto.Length > 240
        ? texto.Substring(0, 240) : texto;
      iconeAviso.ShowBalloonTip(6000);
    } catch { }
  }
  bool ConfirmarNaTela(string mensagem, string titulo) {
    if (InvokeRequired && IsHandleCreated) {
      bool resposta = false;
      Invoke(new Action(() => {
        resposta = MessageBox.Show(mensagem, titulo,
          MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
      }));
      return resposta;
    }
    return MessageBox.Show(mensagem, titulo,
      MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
  }

  // 5) Engasgos no card, com cache pelo carimbo do log mais novo
  string TextoEngasgos(string nome) {
    try {
      string logNovo = null; DateTime tNovo = DateTime.MinValue;
      foreach (string log in LogsDoPort(nome))
        if (log != null && File.Exists(log) &&
            File.GetLastWriteTime(log) > tNovo) {
          tNovo = File.GetLastWriteTime(log); logNovo = log;
        }
      if (logNovo == null) return "";
      string salvo = Config.ExtraDe("engasgo:" + nome, "");
      string[] partes = salvo.Split('|');
      double pct;
      if (partes.Length == 2 && partes[1] == tNovo.Ticks.ToString() &&
          double.TryParse(partes[0],
            System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out pct))
        return FormatarEngasgos(pct);
      int amostras;
      double? engasgos = Util.EngasgosUltimaSessao(logNovo, out amostras);
      if (!engasgos.HasValue) return "";
      Config.Extra["engasgo:" + nome] = engasgos.Value.ToString("0.0",
        System.Globalization.CultureInfo.InvariantCulture) + "|" +
        tNovo.Ticks.ToString();
      try { Config.Salvar(); } catch { }
      return FormatarEngasgos(engasgos.Value);
    } catch { return ""; }
  }
  static string FormatarEngasgos(double pct) {
    return (pct >= 25 ? "⚠ engasgos " : "engasgos ") +
      pct.ToString("0", System.Globalization.CultureInfo.InvariantCulture) +
      "% das amostras";
  }

  // 9) Fixar versao por port: cadeado no card. "Atualizar todos"
  // pula o fixado; atualizar na mao continua possivel.
  bool Fixado(string nome) {
    return Config.ExtraDe("fixado:" + nome, "") != "";
  }
  void AlternarFixado(string nome) {
    if (Fixado(nome)) {
      Config.Extra.Remove("fixado:" + nome);
      Log(nome + ": versao DESfixada; volta a atualizar no lote.");
      Avisar(nome + " desfixado", "Ele volta a entrar no Atualizar todos.");
    } else {
      string versao = VersaoDe(nome);
      Config.Extra["fixado:" + nome] = versao;
      Log(nome + ": versao fixada em " + versao +
        " (Atualizar todos pula; na mao ainda da).");
      Avisar(nome + " fixado em " + versao,
        "O Atualizar todos pula ele. Clique no cadeado para soltar.");
    }
    try { Config.Salvar(); } catch { }
    AtualizarCardsInfo();
    new Thread(VerificarAtualizacoes).Start();
  }

  // 2) Catalogo remoto de fontes: catalogo-fontes.json no repo do
  // launcher. Se um port mudar de casa, corrige la e todo mundo
  // recebe sem release nova. Copia local em catalogo-cache.json;
  // sem rede/cache, valem os enderecos embutidos (fallback).
  string catalogoOrigem = "embutido";
  Dictionary<string, string[]> catalogoFontes =
    new Dictionary<string, string[]>(); // nome -> {tipo,host,repo,padrao}
  string ArquivoCatalogoCache {
    get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
      "catalogo-cache.json"); }
  }
  void CarregarCatalogoMods() {
    string json = null;
    try {
      json = Util.BaixarTexto(
        "https://raw.githubusercontent.com/" + VersaoLauncher.Repo +
        "/main/catalogo-fontes.json");
      if (json != null && json.Contains("\"ports\"")) {
        File.WriteAllText(ArquivoCatalogoCache, json, new UTF8Encoding(false));
        catalogoOrigem = "remoto (GitHub)";
      } else json = null;
    } catch { json = null; }
    if (json == null) {
      try {
        if (File.Exists(ArquivoCatalogoCache)) {
          json = File.ReadAllText(ArquivoCatalogoCache);
          catalogoOrigem = "cache local";
        }
      } catch { }
    }
    if (json == null) { catalogoOrigem = "embutido"; return; }
    var novos = new Dictionary<string, string[]>();
    foreach (string nome in Nomes) {
      var m = Regex.Match(json, "\"" + Regex.Escape(nome) +
        "\"\\s*:\\s*\\{([^}]*)\\}");
      if (!m.Success) continue;
      string bloco = m.Groups[1].Value;
      Func<string, string> campo = chave => {
        var mm = Regex.Match(bloco, "\"" + chave +
          "\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
        return mm.Success ? DesescaparJson(mm.Groups[1].Value) : "";
      };
      string tipo = campo("tipo"), host = campo("host"),
        repo = campo("repo"), padrao = campo("padrao");
      if (tipo != "" && repo != "")
        novos[nome] = new[] { tipo, host, repo, padrao };
    }
    if (novos.Count > 0) {
      catalogoFontes = novos;
      Log("Catalogo de fontes: " + catalogoOrigem + " (" + novos.Count +
        " ports). Casa nova de port entra sem release do launcher.");
    }
  }
  Func<string[]> FonteDoCatalogo(string nome, string tipoPadrao,
      string hostPadrao, string repoPadrao, string padraoPadrao) {
    string[] c;
    if (catalogoFontes.TryGetValue(nome, out c))
      return CriarFonte(c[0], c[1], c[2], c[3]);
    return CriarFonte(tipoPadrao, hostPadrao, repoPadrao, padraoPadrao);
  }
  Func<string[]> CriarFonte(string tipo, string host, string repo,
      string padrao) {
    if (tipo == "bogdy") return () => ReleaseBogdy(host, repo);
    if (tipo == "lmb") return () => ReleaseLmb(host, repo);
    if (tipo == "vodkaCont") return () => ReleaseVodkaCont(host, repo, padrao);
    if (tipo == "mandy") return () => ReleaseMandy(host, repo, padrao);
    if (tipo == "vodkaOg") return ReleaseVodkaOg;
    if (tipo == "vodkaRdna") return ReleaseVodkaRdna;
    if (tipo == "github") return () => ReleaseGithub(repo, padrao);
    return () => ReleaseForgejo(host, repo, padrao);
  }

  // 4) Health-check: executavel, essenciais, versao legivel e escrita
  // na pasta do save. Roda depois de atualizar/baixar e pelo botao.
  string VerificarSaudePort(string nome) {
    var problemas = new List<string>();
    string faltando;
    if (!PastaOk(nome, out faltando)) {
      problemas.Add("não instalado (falta " + faltando + ")");
      return string.Join("; ", problemas.ToArray());
    }
    string exe = ExePort(nome);
    try {
      if (!File.Exists(exe)) problemas.Add("executável não encontrado: " +
        Path.GetFileName(exe));
      else if (new FileInfo(exe).Length == 0)
        problemas.Add("executável vazio: " + Path.GetFileName(exe));
    } catch (Exception ex) { problemas.Add("executável: " + ex.Message); }
    if (VersaoDe(nome) == "?")
      problemas.Add("versão instalada não legível nos arquivos do port");
    try {
      string pastaSave;
      if (PastasSave().TryGetValue(nome, out pastaSave)) {
        Directory.CreateDirectory(pastaSave);
        string teste = Path.Combine(pastaSave, ".teste-escrita-launcher");
        File.WriteAllText(teste, "ok");
        File.Delete(teste);
      }
    } catch (Exception ex) {
      problemas.Add("sem escrita na pasta do save (" + ex.Message + ")");
    }
    return string.Join("; ", problemas.ToArray());
  }
  string RegistrarSaude(string nome) {
    string problemas = VerificarSaudePort(nome);
    Config.Extra["saude:" + nome] = problemas == ""
      ? "ok|" + DateTime.Now.ToString("yyyy-MM-dd HH:mm")
      : "problema|" + problemas;
    try { Config.Salvar(); } catch { }
    Log("Health-check " + nome + ": " +
      (problemas == "" ? "OK" : "PROBLEMA - " + problemas));
    return problemas;
  }
  void HealthCheckTodos() {
    var linhas = new List<string>();
    int ok = 0;
    foreach (string nome in Ativos()) {
      string problemas = RegistrarSaude(nome);
      if (problemas == "") { ok++; linhas.Add("✓ " + nome + " " + VersaoDe(nome)); }
      else linhas.Add("⚠ " + nome + " " + VersaoDe(nome) + ": " + problemas);
    }
    AtualizarCardsInfo();
    new JanelaInfo("Health-check dos ports",
      ok + " de " + Ativos().Count + " ports saudáveis.\r\n\r\n" +
      string.Join("\r\n", linhas.ToArray()) +
      "\r\n\r\nPort com problema mostra ⚠ no card e pede confirmação " +
      "antes de jogar.", null).Show(this);
  }

  // 1) Canario + reencontrar caminho de log/save. Se a sessao nao
  // gravou log nem save onde o launcher espera (caso Bogdy deluxe),
  // avisa e mostra candidatos recentes p/ ele confirmar o novo local.
  // O caminho confirmado fica salvo (caminhoLog:/caminhoSave:).
  List<string[]> CandidatosCanario(string nome) {
    var candidatos = new List<string[]>();
    var raizes = new List<string>();
    Action<string> raiz = r => {
      if (r != null && Directory.Exists(r) && !raizes.Contains(r)) raizes.Add(r);
    };
    raiz(Config.Pastas[nome]);
    // so pastas provaveis do port no AppData (varrer o AppData inteiro
    // travava: milhares de pastas de outros programas)
    var apelidos = new List<string> { nome };
    if (nome == "Bogdy") apelidos.Add("VIctoryBogdy");
    if (nome == "mandy") apelidos.Add("Leonida");
    if (nome == "ReVive") apelidos.Add("ReVIve");
    if (nome == "larp-more-better") apelidos.Add("larp");
    if (nome == "vodka-continued") apelidos.Add("vodka");
    if (nome == "VODKA-RDNA") apelidos.Add("app.vglalala.vodka-rdna");
    if (nome == "VODKA (OG)") apelidos.Add("app.skuza.vodka");
    foreach (string baseApp in new[] { Caminhos.LocalAppData, Caminhos.AppData }) {
      try {
        foreach (string d in Directory.GetDirectories(baseApp)) {
          string nomePasta = Path.GetFileName(d);
          foreach (string apelido in apelidos)
            if (nomePasta.IndexOf(apelido, StringComparison.OrdinalIgnoreCase) >= 0)
              raiz(d);
        }
      } catch { }
    }
    DateTime corte = DateTime.Now.AddDays(-14);
    var achados = new List<string[]>();
    foreach (string r in raizes) {
      // pastas "saves" recentes (save) - profundidade limitada
      try {
        foreach (string d in Directory.GetDirectories(r, "saves",
            SearchOption.AllDirectories)) {
          DateTime t = SaveMaisNovoEm(d);
          if (t > corte)
            achados.Add(new[] { "save", d,
              t.ToString("dd/MM HH:mm") + " · " +
              Util.FormatarBytes(Util.TamanhoPasta(d, out intDummy)) });
          if (achados.Count > 60) break;
        }
      } catch { }
      // logs recentes com cara de log de port
      try {
        foreach (string f in Directory.GetFiles(r, "*.log",
            SearchOption.AllDirectories)) {
          var info = new FileInfo(f);
          if (info.LastWriteTime <= corte || info.Length == 0) continue;
          string fn = Path.GetFileName(f).ToLower();
          if (!(fn.Contains("play") || fn.Contains("engine") ||
                fn.Contains("launcher") || fn.Contains("session") ||
                fn.Contains("runtime") || fn.Contains("native"))) continue;
          achados.Add(new[] { "log", f,
            info.LastWriteTime.ToString("dd/MM HH:mm") + " · " +
            Util.FormatarBytes(info.Length) });
          if (achados.Count > 120) break;
        }
      } catch { }
    }
    // mais recentes primeiro, sem duplicar caminho
    achados.Sort((a, b) => string.Compare(b[2], a[2], StringComparison.Ordinal));
    var vistos = new List<string>();
    foreach (string[] a in achados) {
      if (vistos.Contains(a[1].ToLower())) continue;
      vistos.Add(a[1].ToLower());
      candidatos.Add(a);
      if (candidatos.Count >= 25) break;
    }
    return candidatos;
  }
  int intDummy;
  void VerificarCanario(string nome, bool forcado) {
    try {
      string faltando;
      if (!PastaOk(nome, out faltando)) return;
      DateTime logNovo = DateTime.MinValue;
      foreach (string log in LogsDoPort(nome))
        if (log != null && File.Exists(log) &&
            File.GetLastWriteTime(log) > logNovo)
          logNovo = File.GetLastWriteTime(log);
      string pastaSave;
      DateTime saveNovo = PastasSave().TryGetValue(nome, out pastaSave)
        ? SaveMaisNovoEm(pastaSave) : DateTime.MinValue;
      bool temHistorico = Historico(nome).Count > 0;
      bool logVelho = logNovo == DateTime.MinValue ||
        (DateTime.Now - logNovo).TotalDays > 3;
      bool saveVelho = saveNovo == DateTime.MinValue ||
        (DateTime.Now - saveNovo).TotalDays > 3;
      string carimbo = nome + "|" + logNovo.Ticks + "|" + saveNovo.Ticks;
      if (!forcado) {
        // so alerta quem ja foi medido/jogado e parou de gravar nos
        // dois lugares; port novo sem 1a abertura nao e canario.
        if (!temHistorico || !(logVelho && saveVelho)) return;
        if (Config.ExtraDe("canario:" + nome, "") == carimbo) return;
        Config.Extra["canario:" + nome] = carimbo;
        try { Config.Salvar(); } catch { }
      }
      var candidatos = CandidatosCanario(nome);
      string texto = "O " + nome + " parou de gravar onde o launcher espera:\r\n" +
        "• log mais novo conhecido: " +
        (logNovo == DateTime.MinValue ? "nenhum" : logNovo.ToString("dd/MM HH:mm")) +
        "\r\n• save mais novo conhecido: " +
        (saveNovo == DateTime.MinValue ? "nenhum" : saveNovo.ToString("dd/MM HH:mm")) +
        "\r\n\r\nPode ser caminho novo (como o Bogdy deluxe). " +
        "Escolha um candidato recente e confirme se ele é o LOG ou o SAVE " +
        "novo do " + nome + ". Nada é apagado.";
      var janela = new JanelaCandidatos("Canário: " + nome, texto, candidatos);
      if (janela.ShowDialog(this) == DialogResult.OK &&
          janela.Escolhido != null) {
        string tipo = janela.Escolhido[0], caminho = janela.Escolhido[1];
        Config.Extra[(tipo == "save" ? "caminhoSave:" : "caminhoLog:") + nome] =
          caminho;
        try { Config.Salvar(); } catch { }
        Log("Canario " + nome + ": caminho de " + tipo +
          " confirmado por voce: " + caminho);
        Avisar("Caminho do " + nome + " atualizado",
          "Agora leio o " + tipo + " em " + caminho);
        RegistrarHistorico(); MostrarFps(); AtualizarCardsInfo();
        FotografarSaves();
      } else {
        Log("Canario " + nome + ": nenhum caminho novo confirmado.");
      }
    } catch (Exception ex) { Log("Canario " + nome + ": ERRO - " + ex.Message); }
  }
  void CanarioTodos() {
    foreach (string nome in Ativos()) VerificarCanario(nome, false);
    MessageBox.Show("Canário conferido nos " + Ativos().Count + " ports.\r\n" +
      "Se algum parou de gravar log/save onde o launcher espera, a janela " +
      "de candidatos aparece (uma por port). Sem janela = tudo gravando " +
      "no lugar conhecido, ou port ainda sem primeira abertura.",
      "Canário de log/save");
  }

  // 3) Proteger o save-mestre: fonte vazia/muito menor nao substitui
  // sem confirmacao; snapshot do mestre antes de trocar, ultimos 10.
  static bool SaveSuspeito(long bytesFonte, int arquivosFonte,
      long bytesMestre, int arquivosMestre) {
    if (arquivosFonte == 0 || bytesFonte == 0) return true;
    if (arquivosMestre > 0 && arquivosFonte < arquivosMestre / 2) return true;
    if (bytesMestre > 0 && bytesFonte < bytesMestre / 2) return true;
    return false;
  }
  void SnapshotSaveMestre(string pastaMestre) {
    try {
      int arquivos;
      if (Util.TamanhoPasta(pastaMestre, out arquivos) == 0) return;
      string pai = Path.GetDirectoryName(pastaMestre);
      string snaps = Path.Combine(pai, "save-mestre-snapshots");
      Directory.CreateDirectory(snaps);
      string destino = Path.Combine(snaps,
        "snapshot-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
      Util.CopiarPasta(pastaMestre, destino);
      var lista = new List<string>(Directory.GetDirectories(snaps, "snapshot-*"));
      lista.Sort();
      while (lista.Count > 10) {
        try { Directory.Delete(lista[0], true); } catch { }
        lista.RemoveAt(0);
      }
      Log("Save-mestre: snapshot guardado (" + lista.Count +
        " de 10 mantidos).");
    } catch (Exception ex) {
      Log("Save-mestre: ERRO no snapshot - " + ex.Message);
    }
  }

  // 7) Exportar/importar configuracao em 1 clique: ordem, fixados,
  // avisos e os graficos de cada port (presets aplicados viram os
  // valores atuais). Pastas NAO vao (cada PC tem as suas).
  string ExportarConfigTexto() {
    var sb = new StringBuilder();
    sb.AppendLine("GTA6-PORTS-CONFIG v1");
    sb.AppendLine("launcher=" + VersaoLauncher.Atual);
    sb.AppendLine("ordem=" + Config.ExtraDe("ordem", ""));
    sb.AppendLine("avisos=" + Config.ExtraDe("avisos", "ligado"));
    foreach (string nome in Ativos()) {
      if (Fixado(nome))
        sb.AppendLine("fixado:" + nome + "=" + Config.ExtraDe("fixado:" + nome, ""));
      foreach (Campo c in DefinirCampos(nome)) {
        string v = c.Ler();
        if (v != "") sb.AppendLine("grafico:" + nome + "|" + c.Rotulo + "=" + v);
      }
    }
    return sb.ToString();
  }
  void ExportarConfig() {
    using (var dialogo = new SaveFileDialog()) {
      dialogo.Title = "Exportar configuração do launcher";
      dialogo.Filter = "Configuração GTA6-Ports (*.gta6config)|*.gta6config|Texto (*.txt)|*.txt";
      dialogo.FileName = "gta6-ports-config.gta6config";
      if (dialogo.ShowDialog() != DialogResult.OK) return;
      File.WriteAllText(dialogo.FileName, ExportarConfigTexto(),
        new UTF8Encoding(false));
      Log("Config exportada para " + dialogo.FileName);
      Avisar("Configuração exportada",
        "Ordem, fixados, avisos e gráficos em " +
        Path.GetFileName(dialogo.FileName));
      MessageBox.Show("Configuração exportada:\r\n" + dialogo.FileName +
        "\r\n\r\nManda esse arquivo para o seu primo importar na aba " +
        "Pastas dele. As pastas de cada PC não vão no arquivo.",
        "Exportar configuração");
    }
  }
  string ImportarConfigTexto(string txt) {
    if (txt == null || !txt.Contains("GTA6-PORTS-CONFIG"))
      throw new Exception("arquivo não é uma configuração do GTA6-Ports");
    int graficos = 0, fixados = 0;
    foreach (string linhaBruta in txt.Split('\n')) {
      string linha = linhaBruta.Trim();
      int igual = linha.IndexOf('=');
      if (igual <= 0) continue;
      string chave = linha.Substring(0, igual).Trim();
      string valor = linha.Substring(igual + 1).Trim();
      if (chave == "ordem" && valor != "") {
        Config.Extra["ordem"] = valor;
        var novaOrdem = new List<int>();
        foreach (string nomeOrdem in valor.Split(',')) {
          int idx = Array.IndexOf(Nomes, nomeOrdem.Trim());
          if (idx >= 0 && !novaOrdem.Contains(idx)) novaOrdem.Add(idx);
        }
        for (int i = 0; i < Nomes.Length; i++)
          if (!novaOrdem.Contains(i)) novaOrdem.Add(i);
        if (novaOrdem.Count == Nomes.Length) ordemCards = novaOrdem;
      } else if (chave == "avisos") {
        Config.Extra["avisos"] = valor == "desligado" ? "desligado" : "ligado";
      } else if (chave.StartsWith("fixado:")) {
        Config.Extra[chave] = valor; fixados++;
      } else if (chave.StartsWith("grafico:")) {
        string resto = chave.Substring(8);
        int barra = resto.IndexOf('|');
        if (barra <= 0) continue;
        string port = resto.Substring(0, barra);
        string rotulo = resto.Substring(barra + 1);
        if (Util.JogoAberto()) continue;
        foreach (Campo c in DefinirCampos(port)) {
          if (c.Rotulo != rotulo) continue;
          if (Array.IndexOf(c.Opcoes, valor) < 0) continue;
          // grava direto no arquivo do port, sem depender da tela
          if (!File.Exists(c.Arquivo)) {
            Directory.CreateDirectory(Path.GetDirectoryName(c.Arquivo));
            File.WriteAllText(c.Arquivo, c.Json ? "{}" : "",
              new UTF8Encoding(false));
          }
          if (c.Json) Util.EscreverJson(c.Arquivo, c.Chave, valor, c.JsonBool);
          else if (c.Toml) Util.EscreverIni(c.Arquivo, c.Chave, "\"" + valor + "\"");
          else Util.EscreverIni(c.Arquivo, c.Chave, valor);
          graficos++;
        }
      }
    }
    try { Config.Salvar(); } catch { }
    return graficos + " ajuste(s) de gráfico, " + fixados +
      " port(s) fixado(s), ordem e avisos aplicados";
  }
  void ImportarConfig() {
    if (Util.JogoAberto()) {
      MessageBox.Show("O jogo está aberto. Feche antes de importar.",
        "Importar configuração");
      return;
    }
    using (var dialogo = new OpenFileDialog()) {
      dialogo.Title = "Importar configuração do launcher";
      dialogo.Filter = "Configuração GTA6-Ports (*.gta6config)|*.gta6config|Texto (*.txt)|*.txt|Todos (*.*)|*.*";
      if (dialogo.ShowDialog() != DialogResult.OK) return;
      try {
        string resumo = ImportarConfigTexto(File.ReadAllText(dialogo.FileName));
        RecarregarPaginas();
        AtualizarBotaoAvisos();
        AplicarEscala();
        Log("Config importada de " + dialogo.FileName + ": " + resumo);
        Avisar("Configuração importada", resumo);
        MessageBox.Show("Configuração importada.\r\n" + resumo + ".",
          "Importar configuração");
      } catch (Exception ex) {
        MessageBox.Show("Não consegui importar: " + ex.Message,
          "Importar configuração");
      }
    }
  }

  // 10) Diagnostico copiavel: resumo limpo, sem token e sem caminho
  // pessoal (perfil vira %USERPROFILE%), p/ o primo mandar quando der
  // problema no PC dele.
  string GerarDiagnostico() {
    var sb = new StringBuilder();
    sb.AppendLine("GTA 6 - Ports Launcher v" + VersaoLauncher.Atual +
      " · diagnóstico " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
    sb.AppendLine("Windows: " + Environment.OSVersion.VersionString +
      " · 64 bits: " + Environment.Is64BitOperatingSystem);
    sb.AppendLine("Driver da GPU registrado: " +
      Config.ExtraDe("driver", "(ainda não conferido)"));
    sb.AppendLine("Catálogo de fontes: " + catalogoOrigem);
    sb.AppendLine("Espaço livre: C: " + Util.FormatarBytes(Util.EspacoLivre(@"C:\")) +
      " · D: " + Util.FormatarBytes(Util.EspacoLivre(@"D:\")));
    sb.AppendLine();
    sb.AppendLine("Ports:");
    foreach (string nome in Ativos()) {
      string faltando;
      bool instalado = PastaOk(nome, out faltando);
      string saude = Config.ExtraDe("saude:" + nome, "");
      sb.AppendLine("- " + nome + " " + VersaoDe(nome) +
        (instalado ? "" : " (não instalado: falta " + faltando + ")") +
        (Fixado(nome) ? " [fixado em " + Config.ExtraDe("fixado:" + nome, "") + "]" : "") +
        (saude.StartsWith("problema|") ? " [health-check: " + saude.Substring(9) + "]" : "") +
        " · pasta: " + Config.Pastas[nome]);
      string logCaminho = Config.ExtraDe("caminhoLog:" + nome, "");
      string saveCaminho = Config.ExtraDe("caminhoSave:" + nome, "");
      if (logCaminho != "") sb.AppendLine("  log confirmado: " + logCaminho);
      if (saveCaminho != "") sb.AppendLine("  save confirmado: " + saveCaminho);
    }
    sb.AppendLine();
    sb.AppendLine("Últimos erros do launcher:");
    try {
      string arqLog = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
        "launcher.log");
      var erros = new List<string>();
      if (File.Exists(arqLog))
        foreach (string linha in File.ReadAllLines(arqLog))
          if (linha.Contains("ERRO") || linha.Contains("FALHOU") ||
              linha.Contains("nao consegui") || linha.Contains("não consegui"))
            erros.Add(linha);
      if (erros.Count == 0) sb.AppendLine("(nenhum erro registrado)");
      else for (int i = Math.Max(0, erros.Count - 8); i < erros.Count; i++)
        sb.AppendLine(erros[i]);
    } catch { sb.AppendLine("(não consegui ler o log)"); }
    string texto = sb.ToString();
    string perfil = Environment.GetFolderPath(
      Environment.SpecialFolder.UserProfile);
    if (perfil != "") texto = texto.Replace(perfil, "%USERPROFILE%");
    return texto;
  }
  void CopiarDiagnostico() {
    string texto = GerarDiagnostico();
    try { Clipboard.SetText(texto); } catch { }
    Log("Diagnostico copiado (" + texto.Length + " caracteres, sem token).");
    new JanelaInfo("Diagnóstico copiado",
      "Copiei o diagnóstico para a área de transferência.\r\n" +
      "É só colar na conversa (Ctrl+V). Sem token e sem caminho pessoal.\r\n\r\n" +
      texto, null).Show(this);
  }

  // 8) Jogar com copia do save: sessao de teste isolada. Antes de
  // abrir, guarda o save atual do port; ao fechar, ele escolhe se o
  // progresso da sessao vira o principal ou se volta o guardado.
  void JogarComCopiaDoSave() {
    if (Util.JogoAberto()) {
      MessageBox.Show("O jogo já está aberto.", "Jogar com cópia do save");
      return;
    }
    if (Config.ExtraDe("testeSave", "") != "") {
      ResolverTesteSave(true);
      return;
    }
    var janela = new JanelaCandidatos("Jogar com cópia do save",
      "Escolha o port para testar (ex.: uma versão nova) sem arriscar " +
      "o progresso principal.\r\nO save atual dele fica guardado; ao " +
      "fechar o jogo, você escolhe se o progresso da sessão vira o " +
      "principal ou se volta o guardado.",
      Ativos().ConvertAll(n => new[] { "port", n,
        "versão " + VersaoDe(n) }));
    if (janela.ShowDialog(this) != DialogResult.OK ||
        janela.Escolhido == null) return;
    IniciarTesteSave(janela.Escolhido[1]);
  }
  void IniciarTesteSave(string nome) {
    string pastaSave;
    if (!PastasSave().TryGetValue(nome, out pastaSave)) return;
    string carimbo = DateTime.Now.ToString("yyyyMMdd-HHmmss");
    string guardado = pastaSave + "-antes-teste-" + carimbo;
    try {
      if (Directory.Exists(pastaSave)) Util.CopiarPasta(pastaSave, guardado);
      else Directory.CreateDirectory(guardado);
    } catch (Exception ex) {
      MessageBox.Show("Não consegui guardar o save atual: " + ex.Message,
        "Jogar com cópia do save");
      return;
    }
    Config.Extra["testeSave"] = nome + "|" + carimbo + "|" + guardado;
    try { Config.Salvar(); } catch { }
    Log("Teste com copia do save: " + nome + " (save guardado em " +
      guardado + ").");
    Avisar("Teste isolado: " + nome,
      "Save guardado. Ao fechar, você decide se o progresso fica.");
    Action abrir;
    if (abrirPorNome.TryGetValue(nome, out abrir)) abrir();
    else MessageBox.Show("Abra o " + nome + " pelo card Jogar.",
      "Jogar com cópia do save");
  }
  void ResolverTesteSave(bool perguntar) {
    string marcador = Config.ExtraDe("testeSave", "");
    if (marcador == "") return;
    string[] partes = marcador.Split(new[] { '|' }, 3);
    if (partes.Length < 3) { Config.Extra.Remove("testeSave"); return; }
    string nome = partes[0], guardado = partes[2];
    string pastaSave;
    if (!PastasSave().TryGetValue(nome, out pastaSave)) return;
    bool manter = perguntar && ConfirmarNaTela(
      "Sessão de teste do " + nome + " terminou.\r\n\r\n" +
      "SIM: o progresso desta sessão vira o principal (sincroniza para " +
      "os outros ports e o save-mestre).\r\n" +
      "NÃO: descarta a sessão e volta o save guardado de antes do teste.",
      "Jogar com cópia do save");
    Config.Extra.Remove("testeSave");
    try { Config.Salvar(); } catch { }
    if (manter) {
      Log("Teste " + nome + ": progresso da sessao virou o principal.");
      new Thread(() => SincronizarSaveDe(nome)).Start();
      Avisar("Progresso do teste mantido",
        nome + ": sincronizando para todos os ports.");
    } else {
      try {
        if (Directory.Exists(pastaSave)) {
          string descartado = pastaSave + "-teste-descartado-" +
            DateTime.Now.ToString("yyyyMMdd-HHmmss");
          Directory.Move(pastaSave, descartado);
          Util.LimparBackupsAntigos(pastaSave, descartado);
        }
        if (Directory.Exists(guardado)) Util.CopiarPasta(guardado, pastaSave);
        Log("Teste " + nome + ": sessao descartada, save guardado restaurado.");
        Avisar("Save restaurado",
          nome + ": voltou o progresso de antes do teste.");
        FotografarSaves();
      } catch (Exception ex) {
        Log("Teste " + nome + ": ERRO ao restaurar - " + ex.Message);
        MessageBox.Show("Erro ao restaurar o save guardado: " + ex.Message +
          "\r\nEle continua em: " + guardado, "Jogar com cópia do save");
      }
    }
  }

  // ---------- pagina Jogar ----------
  Panel PaginaJogar() {
    var p = new Panel();
    p.BackColor = Tema.Fundo;
    TituloPagina(p, "Jogar", Ativos().Count + " ports, um save. Escolha e entre em Leonida.");
    var atualizarTodos = new BotaoPilula();
    atualizarTodos.Name = "atualizarTodos";
    botaoAtualizarTodos = atualizarTodos;
    atualizarTodos.CorFundo = Tema.Roxo;
    atualizarTodos.Size = new Size(300, 46);
    atualizarTodos.Location = new Point(708, 30);
    atualizarTodos.Click += (s, e) => ClicarAtualizarTodos();
    p.Controls.Add(atualizarTodos);
    AtualizarBotaoAtualizarTodos();
    // botao "Compilar todos" ao lado do "Atualizar todos" (pedido dele
    // 25/12 18h32): mesma logica aceso/apagado, fila que ja existia
    var compilarTodos = new BotaoPilula();
    compilarTodos.Name = "compilarTodos";
    botaoCompilarTodos = compilarTodos;
    compilarTodos.CorFundo = Tema.Roxo;
    compilarTodos.Size = new Size(250, 46);
    compilarTodos.Location = new Point(442, 30);
    compilarTodos.Click += (s, e) => ClicarCompilarTodos();
    p.Controls.Add(compilarTodos);
    AtualizarBotaoCompilarTodos();
    string[] subs = {
      "carregamento rápido · menu F1",
      "fork do VODKA · AMD experimental",
      "Native AMD · launcher próprio",
      "FSR 4 · menu F1 · PRELOAD SHADERS",
      "PengVIn p/ Windows · exige ReBAR",
      "launcher próprio · Win/Linux/Mac",
      "build única RX 6000+ · F10 / F9",
      "principal · FSR 4 · F10 · MCP",
      "o mais rápido medido no seu PC",
      "AMD · F10 / F9",
      "FSR 3 · perfil Auto (fora da lista)",
      "build AMD de teste (fora da lista)",
      "PCs médios · FSR (fora da lista)",
      "Prepare Shaders (fora da lista)",
      "AMD/NVIDIA/Intel (fora da lista)"
    };
    string[] selos = { "PORTWATCH", "PORTWATCH", "PORTWATCH", "PORTWATCH",
      "PORTWATCH", "PORTWATCH", "PORTWATCH", "PORTWATCH", "PORTWATCH",
      "PORTWATCH", "PORTWATCH", "PORTWATCH", "PORTWATCH", "PORTWATCH",
      "PORTWATCH" };
    Color[,] cores = {
      { Color.FromArgb(255, 122, 26), Color.FromArgb(214, 40, 57) },
      { Color.FromArgb(13, 148, 136), Color.FromArgb(45, 129, 255) },
      { Color.FromArgb(220, 38, 38), Color.FromArgb(124, 58, 237) },
      { Color.FromArgb(249, 115, 22), Color.FromArgb(234, 179, 8) },
      { Color.FromArgb(0, 200, 220), Color.FromArgb(16, 185, 129) },
      { Color.FromArgb(236, 72, 153), Color.FromArgb(255, 122, 26) },
      { Color.FromArgb(16, 185, 129), Color.FromArgb(232, 190, 84) },
      { Color.FromArgb(45, 129, 255), Color.FromArgb(0, 200, 220) },
      { Color.FromArgb(124, 58, 237), Color.FromArgb(255, 45, 120) },
      { Color.FromArgb(148, 163, 184), Color.FromArgb(99, 102, 241) },
      { Color.FromArgb(236, 72, 153), Color.FromArgb(168, 85, 247) },
      { Color.FromArgb(34, 197, 94), Color.FromArgb(13, 148, 136) },
      { Color.FromArgb(99, 102, 241), Color.FromArgb(45, 129, 255) },
      { Color.FromArgb(234, 179, 8), Color.FromArgb(220, 38, 38) },
      { Color.FromArgb(168, 85, 247), Color.FromArgb(45, 129, 255) }
    };
    EventHandler[] cliques = {
      (s, e) => AbrirPort("Bogdy", "cmd.exe", Caminhos.BogdyDir, @"/c """ + Caminhos.BogdyDir + @"\ABRIR-BOGDY.cmd"""),
      (s, e) => AbrirPort("vodka-continued", Caminhos.VodkaContDir + @"\vodka-continued-launcher.exe", Caminhos.VodkaContDir, ""),
      (s, e) => AbrirPort("Suspect", Caminhos.SuspectDir + @"\Suspect-Launcher.exe", Caminhos.SuspectDir, ""),
      (s, e) => AbrirPort("Darner", Caminhos.JogoDir + @"\darner.exe", Caminhos.JogoDir, ""),
      (s, e) => AbrirPort("WingVIn", Caminhos.WingVInDir + @"\WingVIn.exe", Caminhos.WingVInDir, ""),
      (s, e) => AbrirPort("mandy", Caminhos.MandyDir + @"\mandy-launcher.exe", Caminhos.MandyDir, ""),
      (s, e) => AbrirPort("larp-more-better", Caminhos.LmbDir + @"\larp-launcher.exe", Caminhos.LmbDir, ""),
      (s, e) => AbrirPort("Coroq", Caminhos.CoroqDir + @"\Coroq.exe", Caminhos.CoroqDir, ""),
      (s, e) => AbrirPort("Clancy", Caminhos.ClancyDir + @"\Clancy Launcher.exe", Caminhos.ClancyDir, ""),
      (s, e) => AbrirPort("ReVive", ExePort("ReVive"), Caminhos.ReviveDir, ""),
      (s, e) => AbrirPort("DarlingLucia", Caminhos.DarlingDir + @"\DarlingLucia Launcher.exe", Caminhos.DarlingDir, ""),
      (s, e) => AbrirPort("LarpCity", "cmd.exe", Caminhos.LarpCityDir, @"/c """ + Caminhos.LarpCityDir + @"\series-s.cmd"""),
      (s, e) => AbrirPort("Yotikz", Caminhos.YotikzDir + @"\Yotikz.exe", Caminhos.YotikzDir, ""),
      (s, e) => AbrirPort("VODKA-RDNA", Caminhos.VodkaDir + @"\vodka-launcher.exe", Caminhos.VodkaDir, ""),
      (s, e) => AbrirPort("Kelvaroq", Caminhos.KelvaroqDir + @"\Kelvaroq.exe", Caminhos.KelvaroqDir, "")
    };
    string[] versoes = Versoes();
    var ativosJogar = Ativos();
    for (int i = 0; i < Nomes.Length; i++) {
      var card = new CardPort();
      card.Nome = Nomes[i];
      card.Sub = subs[i];
      card.Selo = selos[i];
      card.Versao = versoes[i];
      card.Cor1 = cores[i, 0];
      card.Cor2 = cores[i, 1];
      card.Location = new Point(36 + (i % 3) * 336, 100 + (i / 3) * 276);
      string nomePort = Nomes[i];
      int indicePort = i;
      string faltandoCard;
      bool instalado = PastaOk(nomePort, out faltandoCard);
      if (!instalado) card.AtualizadoTexto = "não instalado ainda";
      else {
        string salvo = SalvoAtualizado(nomePort, versoes[i]);
        card.AtualizadoTexto = salvo != null ? FormatarAtualizado(salvo)
          : "verificando data da atualização...";
      }
      abrirPorNome[nomePort] = () => cliques[indicePort](null, EventArgs.Empty);
      card.BotaoFixar.AoClicar = () => AlternarFixado(nomePort);
      card.Fixado = Fixado(nomePort);
      if (instalado) {
        card.BotaoJogar.Text = "▶  JOGAR";
        card.BotaoJogar.AoClicar = () => {
          // v1.3.0 health-check: problema conhecido pede confirmacao
          string saude = Config.ExtraDe("saude:" + nomePort, "");
          if (saude.StartsWith("problema|") && !ConfirmarNaTela(
              "O health-check do " + nomePort + " achou problema:\r\n" +
              saude.Substring(9) + "\r\n\r\nAbrir mesmo assim?",
              "Health-check - " + nomePort))
            return;
          cliques[indicePort](null, EventArgs.Empty);
        };
      } else {
        card.BotaoJogar.Text = "⬇  BAIXAR";
        card.BotaoJogar.CorFundo = Tema.Roxo;
        card.BotaoJogar.AoClicar = () => BaixarPort(nomePort);
      }
      card.Visible = ativosJogar.Contains(nomePort);
      cards[i] = card;
      LigarArrasto(card, nomePort);
      p.Controls.Add(card);
    }
    var fps = new BotaoPilula();
    fps.Text = "Recalcular FPS dos logs";
    fps.CorFundo = Color.FromArgb(36, 37, 44);
    fps.Size = new Size(260, 42);
    fps.Location = new Point(36, 662);
    fps.Name = "recalcularFps";
    fps.Click += (s, e) => { RegistrarHistorico(); MostrarFps(); AtualizarCardsInfo(); };
    p.Controls.Add(fps);
    var comparar = new BotaoPilula();
    comparar.Name = "comparar";
    comparar.Text = "Comparar ports";
    comparar.CorFundo = Tema.Roxo;
    comparar.Size = new Size(220, 42);
    comparar.Location = new Point(316, 662);
    comparar.Click += (s, e) => Comparador();
    p.Controls.Add(comparar);
    var traduzir = new BotaoPilula();
    traduzir.Name = "traduzirErro";
    traduzir.Text = "Traduzir última sessão";
    traduzir.CorFundo = Color.FromArgb(36, 37, 44);
    traduzir.Size = new Size(260, 42);
    traduzir.Location = new Point(556, 662);
    traduzir.Click += (s, e) => {
      string nome = portJogando;
      if (nome == null) {
        DateTime maisNovo = DateTime.MinValue;
        foreach (string candidato in Nomes)
          foreach (string log in LogsDoPort(candidato))
            if (log != null && File.Exists(log) &&
                File.GetLastWriteTime(log) > maisNovo) {
              maisNovo = File.GetLastWriteTime(log);
              nome = candidato;
            }
      }
      if (nome != null) TraduzirErro(nome, false);
    };
    p.Controls.Add(traduzir);
    var testeCopia = new BotaoPilula();
    testeCopia.Name = "testeCopiaSave";
    testeCopia.Text = "🧪 Jogar com cópia do save";
    testeCopia.CorFundo = Color.FromArgb(36, 37, 44);
    testeCopia.Size = new Size(300, 42);
    testeCopia.Location = new Point(836, 662);
    testeCopia.Click += (s, e) => JogarComCopiaDoSave();
    p.Controls.Add(testeCopia);
    Rotulo(p, "Clique num card: histórico de FPS. Arraste: reordenar. 🔒 fixa a versão.",
      836, 674, 9.5f, false, Tema.Suave).Name = "dicaArrasto";
    return p;
  }
  // arrastar o card reordena (ordem salva); clique sem arrastar abre o
  // detalhe. Correcao 25/12 ("puxei e bugou tudo"): o delta vinha de
  // e.Location (relativo ao card), entao mover o card mudava a coordenada
  // e ele tremia/fugia do mouse; e o BringToFront mudava a ordem dos
  // controles, quebrando o layout que usava indice. Agora: delta pela
  // posicao do mouse na tela, captura do mouse, alvo destacado com barra
  // de insercao (antes/depois) e layout identificando controles pelo nome.
  void LigarArrasto(CardPort card, string nome) {
    Point mouseComeco = Point.Empty;   // mouse no painel pai ao apertar
    Point posicaoOriginal = Point.Empty;
    bool apertado = false, arrastando = false;
    CardPort alvo = null; bool alvoDepois = false;
    Action limparAlvo = () => {
      if (alvo != null) { alvo.AlvoArrasto = false; alvo.Invalidate(); alvo = null; }
    };
    Action encerrar = () => {
      limparAlvo();
      card.ArrastandoVisual = false; card.Invalidate();
      if (cardArrastando == card) cardArrastando = null;
      apertado = false; arrastando = false;
    };
    card.MouseDown += (s, e) => {
      if (e.Button != MouseButtons.Left) return;
      apertado = true; arrastando = false;
      mouseComeco = new Point(card.Left + e.Location.X, card.Top + e.Location.Y);
      posicaoOriginal = card.Location;
      card.Capture = true;
    };
    card.MouseMove += (s, e) => {
      if (!apertado || e.Button != MouseButtons.Left) return;
      Point agora = new Point(card.Left + e.Location.X, card.Top + e.Location.Y);
      int dx = agora.X - mouseComeco.X, dy = agora.Y - mouseComeco.Y;
      if (!arrastando) {
        if (Math.Abs(dx) + Math.Abs(dy) < 8) return;
        arrastando = true;
        cardArrastando = card;
        card.ArrastandoVisual = true;
        card.BringToFront();
        card.Invalidate();
      }
      card.Location = new Point(posicaoOriginal.X + dx, posicaoOriginal.Y + dy);
      // alvo = card visivel mais perto do centro do arrastado; a barra
      // mostra se entra antes (metade esquerda) ou depois (direita)
      Point centro = new Point(card.Left + card.Width / 2,
        card.Top + card.Height / 2);
      CardPort melhor = null; long melhorDist = long.MaxValue;
      foreach (int i in ordemCards) {
        CardPort outro = cards[i];
        if (outro == null || outro == card || !outro.Visible) continue;
        long ddx = outro.Left + outro.Width / 2 - centro.X;
        long ddy = outro.Top + outro.Height / 2 - centro.Y;
        long dist = ddx * ddx + ddy * ddy;
        if (dist < melhorDist) { melhorDist = dist; melhor = outro; }
      }
      bool depois = melhor != null && centro.X > melhor.Left + melhor.Width / 2;
      if (melhor != alvo || depois != alvoDepois) {
        limparAlvo();
        alvo = melhor; alvoDepois = depois;
        if (alvo != null) {
          alvo.AlvoArrasto = true; alvo.AlvoDepois = depois;
          alvo.Invalidate();
        }
      }
    };
    card.MouseUp += (s, e) => {
      if (e.Button != MouseButtons.Left || !apertado) return;
      bool eraArrasto = arrastando;
      CardPort destino = alvo; bool depois = alvoDepois;
      encerrar();
      card.Capture = false;
      if (!eraArrasto) { DetalhePort(nome); return; }
      if (destino != null && destino != card) {
        int indiceArrastado = Array.IndexOf(Nomes, nome);
        int indiceDestino = Array.IndexOf(Nomes, destino.Nome);
        ordemCards.Remove(indiceArrastado);
        int posDestino = ordemCards.IndexOf(indiceDestino);
        ordemCards.Insert(depois ? posDestino + 1 : posDestino, indiceArrastado);
        var nomesOrdem = new List<string>();
        foreach (int idx in ordemCards) nomesOrdem.Add(Nomes[idx]);
        Config.Extra["ordem"] = string.Join(",", nomesOrdem.ToArray());
        try { Config.Salvar(); } catch { }
        Log("Ordem dos cards: " + string.Join(", ", nomesOrdem.ToArray()));
      }
      AplicarEscala(); // encaixa todos na grade, sem sobreposicao
    };
    card.MouseCaptureChanged += (s, e) => {
      // perdeu a captura no meio (Alt+Tab etc.): cancela e volta pra grade
      if (arrastando && !card.Capture) { encerrar(); AplicarEscala(); }
    };
  }
  void MostrarFps() {
    bool mudou = false;
    for (int i = 0; i < Nomes.Length; i++) {
      string arquivoLog = null; double? fps = null;
      foreach (string cand in LogsDoPort(Nomes[i])) {
        if (cand == null) continue;
        double? f = Util.FpsMediano(cand);
        if (f.HasValue && (arquivoLog == null ||
            File.GetLastWriteTime(cand) > File.GetLastWriteTime(arquivoLog))) {
          arquivoLog = cand; fps = f;
        }
      }
      string[] arquivosLog = { arquivoLog };
      if (fps.HasValue) {
        string valor = fps.Value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        string data = File.GetLastWriteTime(arquivoLog).ToString("dd/MM");
        string salvo = valor + "|" + data;
        if (!Config.FpsSalvo.ContainsKey(Nomes[i]) || Config.FpsSalvo[Nomes[i]] != salvo) {
          Config.FpsSalvo[Nomes[i]] = salvo;
          mudou = true;
        }
      }
      FormatarFpsCard(i);
      cards[i].Invalidate();
    }
    if (mudou) { try { Config.Salvar(); } catch { } }
    AtualizarCardsInfo();
  }

  List<Campo> DefinirCampos(string port) {
    var lista = new List<Campo>();
    string[] resolucoes = { "1920x1080", "2560x1440", "3440x1440" };
    string[] densidades = { "25%", "35%", "40%", "50%", "75%", "100%" };
    if (port == "Clancy") {
      lista.Add(new Campo("Console", Caminhos.ClancyIni, "console", new[] { "series-s", "series-x" }));
      lista.Add(new Campo("Resolucao", Caminhos.ClancyIni, "resolution", resolucoes));
      lista.Add(new Campo("Limite de FPS", Caminhos.ClancyIni, "frame_rate", new[] { "30", "60", "120", "165" }));
      lista.Add(new Campo("Versao do FSR", Caminhos.ClancyIni, "fsr_version", new[] { "newest" }));
      lista.Add(new Campo("Upscaler FSR", Caminhos.ClancyIni, "upscaler",
        new[] { "fsr native", "fsr ultra quality", "fsr quality", "fsr balanced", "fsr performance", "fsr ultra performance" }));
      lista.Add(new Campo("Geracao de quadros", Caminhos.ClancyIni, "frame_generation", new[] { "off", "fsr 2x" }));
      lista.Add(new Campo("Detalhe de textura", Caminhos.ClancyIni, "texture_detail",
        new[] { "full", "1 level down", "2 levels down" }));
      lista.Add(new Campo("VSync", Caminhos.ClancyIni, "vsync", new[] { "on", "off" }));
      lista.Add(new Campo("Pedestres", Caminhos.ClancySettings, "crowd_density", densidades));
      lista.Add(new Campo("Transito", Caminhos.ClancySettings, "traffic_density", densidades));
    } else if (port == "Bogdy") {
      lista.Add(new Campo("Console", Caminhos.BogdySettings, "picture_mode", new[] { "default", "series-s", "series-x" }));
      lista.Add(new Campo("Resolucao", Caminhos.BogdySettings, "resolution",
        new[] { "1920x1080", "2560x1440", "3440x1440", "3840x2160" }));
      lista.Add(new Campo("Limite de FPS", Caminhos.BogdySettings, "frame_rate", new[] { "default", "30", "40", "60", "120" }));
      lista.Add(new Campo("Upscaler", Caminhos.BogdySettings, "upscaler", new[] { "default", "off", "fsr" }));
      lista.Add(new Campo("Versao do FSR", Caminhos.BogdySettings, "fsr_version", new[] { "default", "3.1", "4" }));
      lista.Add(new Campo("Modo do upscaler", Caminhos.BogdySettings, "upscaler_mode",
        new[] { "default", "ultra quality", "quality", "balanced", "performance", "ultra performance" }));
      lista.Add(new Campo("Geracao de quadros", Caminhos.BogdySettings, "frame_generation",
        new[] { "default", "off", "2x" }));
      lista.Add(new Campo("Gerador (FSR/XeSS)", Caminhos.BogdySettings, "frame_generator",
        new[] { "default", "fsr", "xess" }));
      lista.Add(new Campo("Detalhe de textura", Caminhos.BogdySettings, "texture_detail",
        new[] { "default", "full", "1 level down", "2 levels down" }));
      lista.Add(new Campo("Pedestres", Caminhos.BogdySettings, "crowd_density", densidades));
      lista.Add(new Campo("Transito", Caminhos.BogdySettings, "traffic_density", densidades));
    } else if (port == "VODKA-RDNA") {
      lista.Add(new Campo("Console", Caminhos.VodkaJson, "console", new[] { "series-s", "series-x" }) { Json = true });
      lista.Add(new Campo("Preset grafico", Caminhos.VodkaJson, "graphicsPreset",
        new[] { "low", "medium", "high", "ultra" }) { Json = true });
      lista.Add(new Campo("Resolucao", Caminhos.VodkaJson, "resolution", resolucoes) { Json = true });
      lista.Add(new Campo("Ultrawide (quebrado no port)", Caminhos.VodkaJson, "ultrawide", new[] { "true", "false" }) { Json = true, JsonBool = true });
      lista.Add(new Campo("VSync", Caminhos.VodkaJson, "vsync", new[] { "true", "false" }) { Json = true, JsonBool = true });
      lista.Add(new Campo("Upscaler", Caminhos.VodkaSettings, "upscaler", new[] { "fsr", "xess" }));
      lista.Add(new Campo("Versao do FSR", Caminhos.VodkaSettings, "fsr_version", new[] { "4", "3.1" }));
      lista.Add(new Campo("Gerador (FSR/XeSS)", Caminhos.VodkaSettings, "frame_generator", new[] { "fsr", "xess" }));
      lista.Add(new Campo("Geracao de quadros", Caminhos.VodkaSettings, "frame_generation", new[] { "off", "2x" }));
      lista.Add(new Campo("Pedestres", Caminhos.VodkaSettings, "crowd_density", densidades));
      lista.Add(new Campo("Transito", Caminhos.VodkaSettings, "traffic_density", densidades));
      lista.Add(new Campo("Distancia de desenho", Caminhos.VodkaSettings, "draw_scale", densidades));
    } else if (port == "vodka-continued") {
      // modo portatil: launcher-config.json + settings.ini na pasta
      lista.Add(new Campo("Console", Caminhos.VodkaContJson, "console", new[] { "series-s", "series-x" }) { Json = true });
      lista.Add(new Campo("Resolucao", Caminhos.VodkaContJson, "resolution", resolucoes) { Json = true });
      lista.Add(new Campo("Ultrawide", Caminhos.VodkaContJson, "ultrawide", new[] { "true", "false" }) { Json = true, JsonBool = true });
      lista.Add(new Campo("VSync", Caminhos.VodkaContJson, "vsync", new[] { "true", "false" }) { Json = true, JsonBool = true });
      lista.Add(new Campo("Upscaler", Caminhos.VodkaContSettings, "upscaler", new[] { "fsr", "xess" }));
      lista.Add(new Campo("Modo do upscaler", Caminhos.VodkaContSettings, "upscaler_mode",
        new[] { "quality", "balanced", "performance" }));
      lista.Add(new Campo("Gerador (FSR/XeSS)", Caminhos.VodkaContSettings, "frame_generator", new[] { "fsr", "xess" }));
      lista.Add(new Campo("Geracao de quadros", Caminhos.VodkaContSettings, "frame_generation", new[] { "off", "2x" }));
      lista.Add(new Campo("Detalhe de textura", Caminhos.VodkaContSettings, "texture_detail",
        new[] { "full", "1 level down", "2 levels down" }));
      lista.Add(new Campo("Limite de FPS", Caminhos.VodkaContSettings, "frame_rate", new[] { "30", "60", "120" }));
      lista.Add(new Campo("Pedestres", Caminhos.VodkaContSettings, "crowd_density", densidades));
      lista.Add(new Campo("Transito", Caminhos.VodkaContSettings, "traffic_density", densidades));
      lista.Add(new Campo("Distancia de desenho", Caminhos.VodkaContSettings, "draw_scale", densidades));
    } else if (port == "Coroq") {
      // graphics.json dele (%APPDATA%\Coroq\graphics.json e o ponto de
      // partida de um jogo novo; chaves documentadas em docs/settings.md)
      string[] pct = { "20", "30", "40", "50", "75", "100" };
      lista.Add(new Campo("Upscaler", Caminhos.CoroqJson, "upscaler", new[] { "fsr", "xess", "off" }) { Json = true });
      lista.Add(new Campo("Versao do FSR", Caminhos.CoroqJson, "fsr_version", new[] { "4", "4-light", "3.1" }) { Json = true });
      lista.Add(new Campo("Modo do upscaler", Caminhos.CoroqJson, "dlss_mode",
        new[] { "quality", "balanced", "performance", "ultra_performance" }) { Json = true });
      lista.Add(new Campo("Gerador (FSR/XeSS)", Caminhos.CoroqJson, "frame_generator", new[] { "fsr", "xess" }) { Json = true });
      lista.Add(new Campo("Geracao de quadros", Caminhos.CoroqJson, "frame_generation", new[] { "off", "2x", "3x", "4x" }) { Json = true });
      lista.Add(new Campo("Limite de FPS", Caminhos.CoroqJson, "frame_rate_cap", new[] { "30", "60", "120", "0" }) { Json = true, JsonBool = true });
      lista.Add(new Campo("Ray tracing", Caminhos.CoroqJson, "ray_tracing_mode", new[] { "off", "dxr" }) { Json = true });
      lista.Add(new Campo("Textura (0=full, 1=abaixo)", Caminhos.CoroqJson, "texture_detail", new[] { "0", "1", "2" }) { Json = true, JsonBool = true });
      lista.Add(new Campo("Pedestres (%)", Caminhos.CoroqJson, "crowd_density", pct) { Json = true, JsonBool = true });
      lista.Add(new Campo("Transito (%)", Caminhos.CoroqJson, "traffic_density", pct) { Json = true, JsonBool = true });
      lista.Add(new Campo("Distancia de desenho (%)", Caminhos.CoroqJson, "draw_distance", pct) { Json = true, JsonBool = true });
    } else if (port == "larp-more-better") {
      lista.Add(new Campo("Console", Caminhos.LmbToml, "console", new[] { "series-s", "series-x" }) { Toml = true });
      lista.Add(new Campo("Resolucao", Caminhos.LmbToml, "resolution",
        new[] { "match_monitor", "1920x1080", "2560x1440", "3440x1440" }) { Toml = true });
      lista.Add(new Campo("Upscaler", Caminhos.LmbToml, "upscaler", new[] { "fsr", "xess", "off" }) { Toml = true });
      lista.Add(new Campo("Modo do upscaler", Caminhos.LmbToml, "upscaler_mode",
        new[] { "ultra quality", "quality", "balanced", "performance", "ultra performance" }) { Toml = true });
      lista.Add(new Campo("Gerador (FSR/XeSS)", Caminhos.LmbToml, "fg_backend", new[] { "fsr", "xess", "off" }) { Toml = true });
      lista.Add(new Campo("Geracao de quadros", Caminhos.LmbToml, "fg_multiplier", new[] { "off", "2x" }) { Toml = true });
    } else if (port == "Kelvaroq") {
      // graphics.json dele (chaves planas; a tela 3440x1440 fica no
      // bloco display do arquivo, ja configurado)
      string[] pct = { "25", "40", "50", "75", "100" };
      lista.Add(new Campo("Console", Caminhos.KelvaroqJson, "console_request", new[] { "series-s", "series-x" }) { Json = true });
      lista.Add(new Campo("Limite de FPS", Caminhos.KelvaroqJson, "frame_rate_cap", new[] { "30", "60", "120" }) { Json = true, JsonBool = true });
      lista.Add(new Campo("Upscaler", Caminhos.KelvaroqJson, "upscaler", new[] { "fsr", "xess", "off" }) { Json = true });
      lista.Add(new Campo("Escala de render (%)", Caminhos.KelvaroqJson, "render_scale", new[] { "50", "58", "67", "75", "100" }) { Json = true, JsonBool = true });
      lista.Add(new Campo("Gerador (FSR/XeSS)", Caminhos.KelvaroqJson, "frame_generator", new[] { "fsr", "xess" }) { Json = true });
      lista.Add(new Campo("Geracao de quadros", Caminhos.KelvaroqJson, "frame_generation", new[] { "off", "2x" }) { Json = true });
      lista.Add(new Campo("Anti-Lag", Caminhos.KelvaroqJson, "anti_lag", new[] { "true", "false" }) { Json = true, JsonBool = true });
      lista.Add(new Campo("Textura (0=full, 1=abaixo)", Caminhos.KelvaroqJson, "texture_detail", new[] { "0", "1", "2" }) { Json = true, JsonBool = true });
      lista.Add(new Campo("Pedestres (%)", Caminhos.KelvaroqJson, "crowd_density", pct) { Json = true, JsonBool = true });
      lista.Add(new Campo("Transito (%)", Caminhos.KelvaroqJson, "traffic_density", pct) { Json = true, JsonBool = true });
      lista.Add(new Campo("Distancia de desenho (%)", Caminhos.KelvaroqJson, "draw_distance", pct) { Json = true, JsonBool = true });
    } else if (port == "LarpCity") {
      lista.Add(new Campo("Limite de FPS", Caminhos.LarpCityOptions, "frame_rate", new[] { "30", "40", "60" }));
      lista.Add(new Campo("Versao do FSR FG", Caminhos.LarpCityOptions, "fsr_fg_version", new[] { "default", "3.1" }));
      lista.Add(new Campo("Orcamento de stream (MB)", Caminhos.LarpCityOptions, "stream_budget", new[] { "default", "2000", "3000" }));
    }
    // Suspect, WingVIn, mandy, DarlingLucia, Yotikz, Darner e ReVive:
    // sem chave de config documentada
    // para mexer daqui; o painel explica onde fica (launcher/F1/F10),
    // sem inventar chave que o port nao expoe.
    return lista;
  }

  // ---------- pagina Graficos ----------
  Panel PaginaGraficos() {
    var p = new Panel();
    p.BackColor = Tema.Fundo;
    TituloPagina(p, "Gráficos", "Direto nos arquivos de cada port. Sem backup de config (só o save tem backup).");
    int y = 112;
    foreach (string port in Ativos()) {
      string nome = port;
      var item = new NavItem(nome);
      item.Size = new Size(210, 44);
      item.Location = new Point(36, y);
      item.BackColor = Tema.Fundo;
      item.Click += (s, e) => MostrarPainelGrafico(nome);
      p.Controls.Add(item);
      botoesPortGrafico[nome] = item;
      y += 52;
    }
    foreach (string port in Ativos()) {
      var painel = new Panel();
      painel.Location = new Point(282, 108);
      painel.Size = new Size(720, 520);
      painel.BackColor = Tema.Cartao;
      painel.Visible = false;
      p.Controls.Add(painel);
      paineisGrafico[port] = painel;
      var campos = DefinirCampos(port);
      camposPorPort[port] = campos;
      int cy = 22;
      foreach (Campo c in campos) {
        Rotulo(painel, c.Rotulo, 28, cy + 5, 11, false, Tema.Texto);
        var combo = new ComboBox();
        combo.Items.AddRange(c.Opcoes);
        combo.DropDownStyle = ComboBoxStyle.DropDown;
        combo.FlatStyle = FlatStyle.Flat;
        combo.BackColor = Color.FromArgb(15, 15, 18);
        combo.ForeColor = Tema.Texto;
        combo.Location = new Point(300, cy);
        combo.Size = new Size(380, 30);
        combo.Font = Tema.F(11, false);
        combo.Text = c.Ler();
        painel.Controls.Add(combo);
        c.Combo = combo;
        cy += 42;
      }
      if (port == "LarpCity")
        Rotulo(painel, "Upscaler, modo e geração de quadros ficam no menu F10 dentro do jogo (escolha FSR lá); o painel F9 mostra o desempenho.",
          28, cy + 8, 9.5f, false, Tema.Suave);
      if (port == "DarlingLucia")
        Rotulo(painel, "Sem config editável documentada: o perfil é Auto por hardware (FSR 3) no launcher dele.\r\nNa 1ª abertura, escolha a pasta do jogo e clique Install na aba SDKs (D3D12 Agility + FSR).",
          28, cy + 8, 9.5f, false, Tema.Suave);
      if (port == "Darner")
        Rotulo(painel, "Os gráficos ficam no menu F1 dentro do jogo (inclusive PRELOAD SHADERS).\r\nNa AMD ele escolhe FSR 4 sozinho; se a versão nova der problema, use Classic no F1.",
          28, cy + 8, 9.5f, false, Tema.Suave);
      if (port == "ReVive")
        Rotulo(painel, "Os gráficos ficam no menu F10 dentro do jogo (F9 mostra o HUD). Sem config editável documentada aqui.",
          28, cy + 8, 9.5f, false, Tema.Suave);
      if (port == "Suspect")
        Rotulo(painel, "Na 1ª abertura: escolha a pasta do jogo, instale o SUSPECT NATIVE em Library > Versions\r\n(o arquivo já está na pasta) e prepare os shaders pelo botão do launcher dele. AMD é experimental.",
          28, cy + 8, 9.5f, false, Tema.Suave);
      if (port == "WingVIn")
        Rotulo(painel, "Na 1ª abertura: escolha a pasta do jogo e aperte Play (shaders ~4 min, uma vez).\r\nExige ReBAR/Smart Access Memory ligado na BIOS. FSR/FG em Settings > Graphics do launcher dele.",
          28, cy + 8, 9.5f, false, Tema.Suave);
      if (port == "mandy")
        Rotulo(painel, "Os gráficos ficam no mandy-launcher.exe (pasta do jogo, resolução e qualidade lá).\r\nSem config editável documentada aqui.",
          28, cy + 8, 9.5f, false, Tema.Suave);
      if (port == "vodka-continued")
        Rotulo(painel, "AMD é experimental neste fork. Perfil aplicado: Series S, 3440x1440 ultrawide, FSR balanced, FG 2x,\r\ndensidade 40%. Na 1ª abertura ele pode pedir a pasta do jogo e preparar shaders.",
          28, cy + 8, 9.5f, false, Tema.Suave);
      if (port == "Kelvaroq")
        Rotulo(painel, "Tela já configurada em 3440x1440 ultrawide no graphics.json dele; menu F10 dentro do jogo também ajusta.",
          28, cy + 8, 9.5f, false, Tema.Suave);
      if (port == "Yotikz")
        Rotulo(painel, "Sem config editável documentada aqui: os ajustes ficam no launcher dele e no F10.\r\nNa 1ª abertura ele escolhe as configurações pelo seu PC (FSR e ultrawide incluídos).",
          28, cy + 8, 9.5f, false, Tema.Suave);
      if (port == "Coroq")
        Rotulo(painel, "Estes campos gravam no graphics.json inicial dele; o F10 dentro do jogo ajusta o mesmo arquivo por jogo.",
          28, cy + 8, 9.5f, false, Tema.Suave);
      if (port == "larp-more-better")
        Rotulo(painel, "FSR: este port não tem seletor de versão; usa a do runtime dele (a mais nova que ele traz).",
          28, cy + 8, 9.5f, false, Tema.Suave);
    }
    string[] presets = { "Qualidade", "Equilibrado", "Desempenho 60" };
    for (int pi = 0; pi < presets.Length; pi++) {
      string preset = presets[pi];
      var botaoPreset = new BotaoPilula();
      botaoPreset.Name = "preset" + pi;
      botaoPreset.Text = preset;
      botaoPreset.CorFundo = pi == 2 ? Tema.Rosa : Tema.Roxo;
      botaoPreset.Size = new Size(210, 48);
      botaoPreset.Location = new Point(282 + pi * 228, 596);
      botaoPreset.Click += (s, e) => AplicarPreset(preset);
      p.Controls.Add(botaoPreset);
    }
    var salvar = new BotaoPilula();
    salvar.Name = "salvarGraficos";
    salvar.Text = "Salvar configurações";
    salvar.Size = new Size(280, 48);
    salvar.Location = new Point(282, 648);
    salvar.Click += (s, e) => SalvarGraficos();
    p.Controls.Add(salvar);
    MostrarPainelGrafico(Ativos()[0]);
    return p;
  }
  void MostrarPainelGrafico(string port) {
    portGraficoAtual = port;
    foreach (var kv in paineisGrafico) kv.Value.Visible = kv.Key == port;
    foreach (var kv in botoesPortGrafico) { kv.Value.Ativo = kv.Key == port; kv.Value.Invalidate(); }
  }
  void SalvarGraficos() {
    if (Util.JogoAberto()) {
      MessageBox.Show("O jogo esta aberto. Feche o jogo antes de mudar as configuracoes.", "GTA 6 - Ports");
      return;
    }
    foreach (Campo c in camposPorPort[portGraficoAtual]) c.Salvar();
    Log("Configuracoes do " + portGraficoAtual + " salvas (sem backup de config).");
    MessageBox.Show("Configuracoes do " + portGraficoAtual + " salvas.", "GTA 6 - Ports");
  }

  // ---------- pagina Atualizacoes ----------
  Panel PaginaAtualizacoes() {
    var p = new Panel();
    p.BackColor = Tema.Fundo;
    TituloPagina(p, "Atualizações", "Fontes oficiais, sem navegador. Save, mods e configs preservados; sem backup de port (só de save).");
    string[] versoes = Versoes();
    var ativosUpd = Ativos();
    for (int linhaIdx = 0; linhaIdx < ativosUpd.Count; linhaIdx++) {
      string nome = ativosUpd[linhaIdx];
      int i = Array.IndexOf(Nomes, nome);
      var linha = new Panel();
      linha.Location = new Point(36, 108 + linhaIdx * 76);
      linha.Size = new Size(972, 64);
      linha.BackColor = Tema.Cartao;
      p.Controls.Add(linha);
      Rotulo(linha, nome, 24, 18, 13, true, Tema.Texto);
      rotuloUpdate[nome] = Rotulo(linha, "instalada: " + versoes[i], 262, 21, 11, false, Tema.Suave);
      var b = new BotaoPilula();
      b.Text = "Atualizar";
      b.Size = new Size(150, 42);
      b.Location = new Point(798, 11);
      b.Enabled = false;
      b.Click += (s, e) => AtualizarPort(nome);
      linha.Controls.Add(b);
      botaoUpdate[nome] = b;
      var bs = new BotaoPilula();
      bs.Size = new Size(210, 42);
      bs.Location = new Point(572, 11);
      bool semPreparo = nome != "Bogdy";
      if (semPreparo) {
        bs.Text = "Shaders na 1ª abertura";
        bs.CorFundo = Color.FromArgb(60, 60, 74);
        string extraShader = nome == "Darner"
          ? "\r\nNo Darner dá para adiantar pelo PRELOAD SHADERS no menu F1 dentro do jogo."
          : nome == "LarpCity"
          ? "\r\nA primeira abertura do LarpCity pode demorar bastante compilando (o README fala em até 30-60 min)."
          : "";
        bs.AoClicar = () => MessageBox.Show(
          "O " + nome + " não tem um modo oficial de preparar os shaders antes de jogar.\r\n" +
          "Ele compila na primeira abertura de cada versão (demora, uma vez só) e depois abre rápido." +
          extraShader,
          "GTA 6 - Ports");
      } else {
        bs.Text = "Preparar shaders";
        bs.CorFundo = Tema.Roxo;
        bs.AoClicar = () => PrepararShaders(nome);
      }
      linha.Controls.Add(bs);
      botaoShader[nome] = bs;
      var bn = new BotaoPilula();
      bn.Text = "O que mudou";
      bn.CorFundo = Color.FromArgb(36, 37, 44);
      bn.Size = new Size(150, 42);
      bn.Location = new Point(406, 11);
      bn.Enabled = false;
      bn.Click += (s, e) => MostrarNotas(nome, false);
      linha.Controls.Add(bn);
      botaoNotas[nome] = bn;
    }
    var verificar = new BotaoPilula();
    verificar.Text = "Verificar atualizações";
    verificar.Size = new Size(300, 50);
    verificar.Location = new Point(36, 576);
    verificar.Name = "verificar";
    verificar.Click += (s, e) => new Thread(VerificarAtualizacoes).Start();
    p.Controls.Add(verificar);
    var compilarTodos = new BotaoPilula();
    compilarTodos.Name = "compilarTodos";
    compilarTodos.Text = "Compilar shaders de todos";
    compilarTodos.CorFundo = Tema.Roxo;
    compilarTodos.Size = new Size(330, 50);
    compilarTodos.Location = new Point(356, 576);
    compilarTodos.Click += (s, e) => CompilarShadersTodos();
    p.Controls.Add(compilarTodos);
    botaoAvisos = new BotaoPilula();
    botaoAvisos.Name = "avisos";
    botaoAvisos.Size = new Size(300, 50);
    botaoAvisos.Location = new Point(706, 576);
    botaoAvisos.Click += (s, e) => AlternarAvisos();
    p.Controls.Add(botaoAvisos);
    AtualizarBotaoAvisos();
    rotuloDisco = Rotulo(p, "Espaço livre: calculando...", 36, 640, 10, true, Tema.Dourado);
    Rotulo(p, "Launcher: versão " + VersaoLauncher.Atual +
      " · o botão \"Atualizar o launcher\" na barra lateral confere o GitHub e se atualiza sozinho.",
      36, 668, 9.5f, false, Tema.Suave);
    Rotulo(p, "Regra sua: port fora do PortWatch e há mais de 3 dias sem update gera aviso ao abrir, perguntando se quer apagar.",
      420, 642, 9.5f, false, Tema.Suave);
    return p;
  }

  static string DesescaparJson(string txt) {
    if (string.IsNullOrEmpty(txt)) return "";
    txt = Regex.Replace(txt, @"\\u([0-9a-fA-F]{4})",
      m => ((char)int.Parse(m.Groups[1].Value,
        System.Globalization.NumberStyles.HexNumber)).ToString());
    return txt.Replace("\\r\\n", "\r\n").Replace("\\n", "\r\n")
      .Replace("\\\"", "\"").Replace("\\/", "/").Replace("\\\\", "\\");
  }
  static string NotasDoTrecho(string trecho) {
    var m = Regex.Match(trecho, "\"body\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
    return m.Success ? DesescaparJson(m.Groups[1].Value).Trim() : "";
  }
  static string TamanhoDoTrecho(string trecho) {
    long total = 0;
    foreach (Match m in Regex.Matches(trecho, "\"size\"\\s*:\\s*(\\d+)")) {
      long tamanho = long.Parse(m.Groups[1].Value);
      if (tamanho > 100000) total += tamanho;
    }
    return total.ToString();
  }
  void MostrarNotas(string nome, bool confirmarAtualizar) {
    string[] rel;
    if (!infoUpdate.TryGetValue(nome, out rel)) return;
    string notas = rel.Length > 4 && rel[4] != "" ? rel[4]
      : "(a fonte oficial não publicou notas para esta versão)";
    if (notas.Length > 6000) notas = notas.Substring(0, 6000) + "\r\n[...]";
    string tamanho = rel.Length > 5 && rel[5] != "0"
      ? "\r\nDownload: " + Util.FormatarBytes(long.Parse(rel[5])) : "";
    new JanelaInfo(nome + " " + rel[0] + " - o que mudou",
      "Versão nova: " + rel[0] + tamanho + "\r\n\r\n" + notas, null).Show(this);
  }
    // devolve {versao, urlZip, urlHash, publicadoEmIso, notas, tamanho}
  // INCLUINDO prerelease/teste (regra do Marcio: port e tudo versao de teste)
  string[] ReleaseDeJson(string json, string padraoZip) {
    foreach (string trecho in json.Split(new[] { "\"tag_name\"" }, StringSplitOptions.None)) {
      var mt = Regex.Match(trecho, "^\\s*:\\s*\"([^\"]+)\"");
      if (!mt.Success) continue;
      if (Regex.IsMatch(trecho, "\"draft\"\\s*:\\s*true")) continue;
      string publicado = Regex.Match(trecho, "\"published_at\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
      string zip = "";
      var urls = new List<string>();
      foreach (Match mm in Regex.Matches(trecho, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"")) {
        string url = mm.Groups[1].Value;
        urls.Add(url);
        string nome = url.Substring(url.LastIndexOf('/') + 1);
        if (Regex.IsMatch(nome, padraoZip) && !nome.Contains("linux")) zip = url;
      }
      if (zip == "") continue;
      // hash: o do proprio pacote (<pacote>.sha256) ou o SHA256SUMS;
      // nunca o .sha256 de outro arquivo da mesma release
      string nomeZip = zip.Substring(zip.LastIndexOf('/') + 1);
      string hash = "";
      foreach (string url in urls) {
        string nome = url.Substring(url.LastIndexOf('/') + 1);
        if (nome == nomeZip + ".sha256") hash = url;
        else if ((nome == "SHA256SUMS.txt" || nome.EndsWith(".SHA256SUMS.txt")) && hash == "")
          hash = url;
      }
      return new[] { mt.Groups[1].Value.TrimStart('v'), zip, hash,
        publicado, NotasDoTrecho(trecho), TamanhoDoTrecho(trecho) };
    }
    return new[] { "?", "", "", "", "", "0" };
  }
  string[] ReleaseGithub(string repo, string padraoZip) {
    return ReleaseDeJson(Util.BaixarTexto(
      "https://api.github.com/repos/" + repo + "/releases?per_page=10"), padraoZip);
  }
  // Casa reserva oficial no Forgejo: os repos dos VODKAs no GitHub
  // cairam por DMCA em 22/12/2026 (erro 451); LarpCity e Darner tambem
  // publicam no Forgejo proprio/reserva oficial.
  string[] ReleaseForgejo(string host, string repo, string padraoZip) {
    return ReleaseDeJson(Util.BaixarTexto(
      host + "/api/v1/repos/" + repo + "/releases?limit=10"), padraoZip);
  }
  string[] ReleaseVodkaOg() {
    // 24/12: o espelho skuza/vodka no gtahub saiu do ar (404); a casa
    // atual e o espelho do git.vodka.build oficial no mesmo gtahub
    try { return ReleaseForgejo("https://git.gtahub.st",
      "github/git.vodka.build--skuza--vodka", @"^vodka-win64\.zip$"); }
    catch {
      try { return ReleaseForgejo("https://git.gtahub.st", "skuza/vodka", @"^vodka-win64\.zip$"); }
      catch { return ReleaseGithub("skuza-oss/vodka", @"^vodka-win64\.zip$"); }
    }
  }
  string[] ReleaseVodkaRdna() {
    try { return ReleaseForgejo("https://git.gtahub.st", "VGLALALA/vodka-rdna", @"^vodka-rdna-win64\.zip$"); }
    catch { return ReleaseGithub("VGLALALA/vodka-rdna", @"^vodka-rdna-win64\.zip$"); }
  }
  // erro cru (ex. 451 DMCA) vira aviso claro, sem travar os outros ports
  static string MensagemAmigavel(Exception ex) {
    string m = ex.Message ?? "";
    if (m.Contains("451"))
      return "fonte oficial indisponivel no momento (bloqueio DMCA no GitHub)";
    return m;
  }
  string[] ReleaseBogdy() {
    return ReleaseBogdy("https://victorybogdy.xyz/git",
      "victory-bogdy/victory-bogdy");
  }
  string[] ReleaseBogdy(string host, string repo) {
    string json = Util.BaixarTexto(
      host + "/api/v1/repos/" + repo + "/releases?limit=15");
    // primeira release vX.Y.Z (pula as do launcher)
    foreach (Match m in Regex.Matches(json, "\"tag_name\"\\s*:\\s*\"(v[\\d]+(?:\\.[\\d]+)*(?:-[\\w.]+)?)\"")) {
      string tag = m.Groups[1].Value;
      // casa nova (01/01/2027): victorybogdy.xyz; a release NVIDIA
      // (vX.Y.Z-nvidia) nao serve p/ a RX 7800 XT - pula
      if (tag.Contains("nvidia")) continue;
      int inicio = m.Index;
      int fim = json.IndexOf("\"tag_name\"", inicio + 10);
      string trecho = fim > 0 ? json.Substring(inicio, fim - inicio) : json.Substring(inicio);
      var partes = new List<string>();
      string hash = "";
      foreach (Match u in Regex.Matches(trecho, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"")) {
        string url = u.Groups[1].Value;
        if (url.Contains(".zip.00")) partes.Add(url);
        if (url.EndsWith("SHA256SUMS.txt")) hash = url;
      }
      if (Regex.IsMatch(trecho, "\"draft\"\\s*:\\s*true") || partes.Count == 0) continue;
      partes.Sort();
      string publicado = Regex.Match(trecho, "\"published_at\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
      return new[] { tag.TrimStart('v'), string.Join("|", partes.ToArray()), hash,
        publicado, NotasDoTrecho(trecho), TamanhoDoTrecho(trecho) };
    }
    return new[] { "?", "", "", "", "", "0" };
  }
  string[] ReleaseLmb() {
    return ReleaseLmb("https://api.github.com",
      "larp-more-better/larp-more-better");
  }
  string[] ReleaseLmb(string host, string repo) {
    // 01/01/2027: o espelho gtahub parou na 0.9.0 e nao viu a 0.9.1;
    // a casa oficial e o GitHub, espelho vira reserva
    string json;
    try {
      json = Util.BaixarTexto(
        "https://api.github.com/repos/" + repo + "/releases?per_page=10");
    } catch {
      json = Util.BaixarTexto(
        "https://git.gtahub.st/api/v1/repos/" + repo + "/releases?limit=10");
    }
    foreach (string trecho in json.Split(new[] { "\"tag_name\"" }, StringSplitOptions.None)) {
      var mt = Regex.Match(trecho, "^\\s*:\\s*\"([^\"]+)\"");
      if (!mt.Success) continue;
      if (Regex.IsMatch(trecho, "\"draft\"\\s*:\\s*true")) continue;
      var partes = new List<string>();
      string hash = "";
      foreach (Match u in Regex.Matches(trecho, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"")) {
        string url = u.Groups[1].Value;
        if (url.Contains(".zip.00")) partes.Add(url);
        else if (url.EndsWith(".zip") && partes.Count == 0) partes.Add(url);
        if (url.EndsWith("SHA256SUMS.txt")) hash = url;
      }
      if (partes.Count == 0) continue;
      partes.Sort();
      string publicado = Regex.Match(trecho, "\"published_at\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
      return new[] { mt.Groups[1].Value.TrimStart('v'), string.Join("|", partes.ToArray()), hash,
        publicado, NotasDoTrecho(trecho), TamanhoDoTrecho(trecho) };
    }
    return new[] { "?", "", "", "", "", "0" };
  }


  string[] ReleaseVodkaCont() {
    return ReleaseVodkaCont("https://git.gtahub.st",
      "ClemEsBot1/vodka-continued", @"^vodka-continued-win64\.zip$");
  }
  string[] ReleaseVodkaCont(string host, string repo, string padrao) {
    // tag com prefixo (vodka-continued-1.1.6-beta.1): tira o prefixo
    string[] rel = ReleaseForgejo(host, repo, padrao);
    // o TrimStart('v') do ReleaseForgejo come o v do prefixo
    rel[0] = rel[0].Replace("vodka-continued-", "")
                   .Replace("odka-continued-", "");
    return rel;
  }
  string[] ReleaseMandy() {
    return ReleaseMandy("https://git.getmandy.ch", "Mandy/Mandy",
      @"^mandy-win64\.zip$");
  }
  string[] ReleaseMandy(string host, string repo, string padrao) {
    try {
      return ReleaseForgejo(host, repo, padrao);
    } catch {
      return ReleaseGithub("MandyFR/mandy", padrao);
    }
  }
  // fonte oficial de cada port (sempre a versao mais nova, incluindo
  // prerelease/teste - regra do Marcio de 21/12)
  Dictionary<string, Func<string[]>> Fontes() {
    // v1.3.0: enderecos vem do catalogo remoto quando ele responde;
    // os daqui sao o fallback embutido
    return new Dictionary<string, Func<string[]>> {
      { "Bogdy", FonteDoCatalogo("Bogdy", "bogdy", "https://victorybogdy.xyz/git", "victory-bogdy/victory-bogdy", "") },
      { "vodka-continued", FonteDoCatalogo("vodka-continued", "vodkaCont", "https://git.gtahub.st", "ClemEsBot1/vodka-continued", @"^vodka-continued-win64\.zip$") },
      { "Suspect", FonteDoCatalogo("Suspect", "github", "https://api.github.com", "DKSus17/Suspect", @"^Suspect-Launcher\.exe$") },
      { "Darner", FonteDoCatalogo("Darner", "forgejo", "https://git.gtahub.st", "TrustNo1/Darner", @"^darner\.exe$") },
      { "WingVIn", FonteDoCatalogo("WingVIn", "forgejo", "https://git.gtahub.st", "wingvindev/WingVIn", @"^WingVIn-[\w.-]*windows-x64\.zip$") },
      { "mandy", FonteDoCatalogo("mandy", "mandy", "https://git.getmandy.ch", "Mandy/Mandy", @"^mandy-win64\.zip$") },
      { "larp-more-better", FonteDoCatalogo("larp-more-better", "lmb", "https://api.github.com", "larp-more-better/larp-more-better", "") },
      { "Coroq", FonteDoCatalogo("Coroq", "forgejo", "https://git.gtahub.st", "InternalEXE/coroq", @"^Coroq-[\w.-]*windows-x64\.zip$") },
      { "Clancy", FonteDoCatalogo("Clancy", "github", "https://api.github.com", "ka1qux/clancy-larp", @"^Clancy-[\w.-]+\.zip$") },
      { "ReVive", FonteDoCatalogo("ReVive", "github", "https://api.github.com", "VictoryX-dev/Revive", @"^ReVIve-AMD-dev-[\w.-]+\.zip$") },
      { "DarlingLucia", FonteDoCatalogo("DarlingLucia", "github", "https://api.github.com", "Praisser/DarlingLucia", @"Setup\.exe$") },
      { "LarpCity", FonteDoCatalogo("LarpCity", "forgejo", "https://git.larpcity.xyz", "larpcity/larp", @"windows-amd-FULL\.zip$") },
      { "Yotikz", FonteDoCatalogo("Yotikz", "github", "https://api.github.com", "Kosko4578/yotikz", @"^yotikz-[\w.-]*windows-x64\.zip$") },
      { "VODKA-RDNA", FonteDoCatalogo("VODKA-RDNA", "vodkaRdna", "https://git.gtahub.st", "VGLALALA/vodka-rdna", @"^vodka-rdna-win64\.zip$") },
      { "Kelvaroq", FonteDoCatalogo("Kelvaroq", "github", "https://api.github.com", "fablinoo/kelvaroq", @"^Kelvaroq-[\w.-]*windows[\w.-]*\.zip$") }
    };
  }
  // Botao "Atualizar todos": apagado enquanto verifica e quando nao
  // tem update; acende (roxo vivo, com a quantidade) so se houver
  // atualizacao de verdade em algum port instalado.
  void AtualizarBotaoAtualizarTodos() {
    if (botaoAtualizarTodos == null) return;
    if (InvokeRequired) {
      if (IsHandleCreated)
        BeginInvoke(new Action(AtualizarBotaoAtualizarTodos));
      return;
    }
    if (atualizandoTodos) {
      botaoAtualizarTodos.Text = "⟳  Atualizando ports...";
      botaoAtualizarTodos.Apagado = true;
    } else if (updatesPendentes < 0) {
      botaoAtualizarTodos.Text = "⟳  Verificando atualizações...";
      botaoAtualizarTodos.Apagado = true;
    } else if (updatesPendentes == 0 && verificacaoIncompleta) {
      botaoAtualizarTodos.Text = "⚠  Verificação incompleta";
      botaoAtualizarTodos.Apagado = true;
    } else if (updatesPendentes == 0) {
      botaoAtualizarTodos.Text = "✓  Todos os ports atualizados";
      botaoAtualizarTodos.Apagado = true;
    } else {
      botaoAtualizarTodos.Text = updatesPendentes == 1
        ? "⟳  Atualizar todos (1 update)"
        : "⟳  Atualizar todos (" + updatesPendentes + " updates)";
      botaoAtualizarTodos.Apagado = false;
      botaoAtualizarTodos.CorFundo = Tema.Roxo;
    }
    botaoAtualizarTodos.Cursor = botaoAtualizarTodos.Apagado
      ? Cursors.Default : Cursors.Hand;
    botaoAtualizarTodos.Invalidate();
  }
  void ClicarAtualizarTodos() {
    if (atualizandoTodos) return;
    if (updatesPendentes < 0) {
      MessageBox.Show("Ainda estou verificando se tem atualização dos ports.",
        "Atualizar todos os ports");
      return;
    }
    if (updatesPendentes == 0 && verificacaoIncompleta) {
      new Thread(VerificarAtualizacoes).Start();
      return;
    }
    if (updatesPendentes == 0) {
      MessageBox.Show("Todos os ports já estão atualizados",
        "Atualizar todos os ports");
      return;
    }
    AtualizarTodos();
  }
  void VerificarAtualizacoes() {
    lock (infoUpdate) {
      if (verificandoAtualizacoes) return;
      verificandoAtualizacoes = true;
    }
    try {
      updatesPendentes = -1;
      verificacaoIncompleta = false;
      AtualizarBotaoAtualizarTodos();
      Log("Verificando atualizacoes nas fontes oficiais...");
      CarregarCatalogoMods();
      var fontes = Fontes();
      string[] nomes = Ativos().ToArray();
      string[] instaladas = new string[nomes.Length];
      for (int vi = 0; vi < nomes.Length; vi++) instaladas[vi] = VersaoDe(nomes[vi]);
      int pendentes = 0, falhas = 0;
      var fios = new List<Thread>();
      // fontes em paralelo com timeout curto: verificacao rapida ao
      // abrir, sem travar a janela nem segurar o botao aceso/apagado
      for (int i = 0; i < nomes.Length; i++) {
        int indice = i;
        var fio = new Thread(() => {
          string nome = nomes[indice];
          string instaladaLocal = instaladas[indice];
          try {
            string[] rel = fontes[nome]();
            lock (infoUpdate) infoUpdate[nome] = rel;
            string faltando;
            bool nova = CompararVersao(rel[0], instaladaLocal) > 0 &&
              rel[1] != "" && PastaOk(nome, out faltando);
            bool fixadoLocal = Fixado(nome);
            if (nova && !fixadoLocal) Interlocked.Increment(ref pendentes);
            if (rel.Length > 3 && rel[3] != "") {
              // data da ultima release: alimenta a regra dos 3 dias
              Config.Extra["release:" + nome] = rel[3];
              try { Config.Salvar(); } catch { }
            }
            if (MesmaVersao(rel[0], instaladaLocal) && rel.Length > 3 && rel[3] != "")
              RegistrarAtualizado(nome, instaladaLocal, rel[3]);
            string[] relLocal = rel;
            bool novaLocal = nova;
            BeginInvoke(new Action(() => MostrarAtualizadoNoCard(nome, instaladaLocal)));
            BeginInvoke(new Action(() => {
              if (rotuloUpdate.ContainsKey(nome)) {
                rotuloUpdate[nome].Text = "instalada: " + instaladaLocal + "   mais nova: " + relLocal[0] +
                  (novaLocal && fixadoLocal ? "  (fixado: lote pula)"
                    : novaLocal ? "  (tem atualizacao!)" : "  (atualizado)");
                rotuloUpdate[nome].Width = 440;
                rotuloUpdate[nome].ForeColor = novaLocal ? Tema.Dourado : Tema.Suave;
              }
              if (botaoUpdate.ContainsKey(nome)) {
                botaoUpdate[nome].Enabled = novaLocal; botaoUpdate[nome].Invalidate();
              }
              if (botaoNotas.ContainsKey(nome)) {
                botaoNotas[nome].Enabled = relLocal[1] != "";
                botaoNotas[nome].Invalidate();
              }
              if (novaLocal && !fixadoLocal) {
                int indiceCard = Array.IndexOf(Nomes, nome);
                if (indiceCard >= 0) {
                  cards[indiceCard].BotaoJogar.Text = "⬇  ATUALIZAR";
                  cards[indiceCard].BotaoJogar.CorFundo = Tema.Roxo;
                  cards[indiceCard].BotaoJogar.AoClicar = () => AtualizarPort(nome);
                  cards[indiceCard].BotaoJogar.Invalidate();
                }
              }
            }));
            Log(nome + ": instalada " + instaladaLocal + ", mais nova " + rel[0]);
          } catch (Exception ex) {
            Interlocked.Increment(ref falhas);
            Log(nome + ": nao consegui verificar (" + MensagemAmigavel(ex) + ")");
            BeginInvoke(new Action(() => MostrarAtualizadoNoCard(nome, instaladaLocal)));
          }
        });
        fios.Add(fio);
        fio.Start();
      }
      foreach (var fio in fios) fio.Join();
      updatesPendentes = pendentes;
      verificacaoIncompleta = falhas > 0;
      AtualizarBotaoAtualizarTodos();
      updatesProntos = true;
      BeginInvoke(new Action(VerificarPortsMortos));
      Log("Verificacao pronta: " + pendentes + " update(s) pendente(s)" +
        (falhas > 0 ? ", " + falhas + " fonte(s) nao responderam" : "") + ".");
    } catch (Exception ex) {
      Log("Erro na verificacao: " + ex.Message);
      updatesPendentes = 0;
      verificacaoIncompleta = true;
      AtualizarBotaoAtualizarTodos();
    } finally {
      lock (infoUpdate) verificandoAtualizacoes = false;
    }
  }
  // Dispara o mecanismo oficial de preparar shaders do proprio port e
  // mostra o progresso numa janela do launcher (ver JanelaProgresso).
  // Correcao de 22/12/2026 (relato do Marcio: clicou num port, o log
  // disse "janela de progresso aberta" e nada apareceu compilando):
  //  - sem LARP_CACHE_DIR o port gravava o cache em
  //    %LOCALAPPDATA%\larp\cache, lugar que o jogo dele nao usa (o
  //    launcher oficial usa <port>\cache); idem VODKAs, cujo cache e o
  //    cacheDir da config deles. Agora as variaveis vao certas.
  //  - o cmd solto podia abrir atras/em outro monitor e fechava na
  //    hora se desse erro (o "&& pause" so pausava em caso de sucesso).
  //    Agora a saida e lida pelo launcher, com progresso, erro visivel,
  //    log salvo e cancelamento; nada roda escondido.
  void PrepararShaders(string nome) { PrepararShaders(nome, true); }
  // ports com mecanismo oficial de preparar shaders antes de jogar
  // (os outros compilam na 1a abertura; Coroq/Kelvaroq tem CLI oficial,
  // mas a biblioteca esta vazia ate adicionar o jogo na 1a abertura)
  static readonly string[] PortsCompilaveis = { "Bogdy" };
  List<string> FilaCompilarTodos(out List<string> pulados) {
    var fila = new List<string>();
    pulados = new List<string>();
    foreach (string nome in Ativos()) {
      string texto, faltando;
      int status = StatusShaders(nome, out texto);
      if (!PastaOk(nome, out faltando))
        pulados.Add(nome + " (não instalado)");
      else if (status == 1) pulados.Add(nome + " (já pronto)");
      else if (Array.IndexOf(PortsCompilaveis, nome) >= 0) fila.Add(nome);
      else if (nome == "Coroq" || nome == "Kelvaroq")
        pulados.Add(nome + " (biblioteca vazia: adicionar o jogo na 1ª abertura)");
      else pulados.Add(nome + " (compila na 1ª abertura)");
    }
    return fila;
  }
  // Botao "Compilar todos": espelha o "Atualizar todos" - apagado
  // durante a compilacao e quando nao ha nada compilavel faltando;
  // aceso em roxo, com a quantidade, quando ha o que compilar.
  void AtualizarBotaoCompilarTodos() {
    if (botaoCompilarTodos == null) return;
    if (InvokeRequired) {
      if (IsHandleCreated)
        BeginInvoke(new Action(AtualizarBotaoCompilarTodos));
      return;
    }
    bool compilando = compilandoNome != null ||
      (janelaShaders != null && !janelaShaders.IsDisposed) ||
      filaShaders.Count > 0;
    if (compilando) {
      botaoCompilarTodos.Text = "⚙  Compilando shaders...";
      botaoCompilarTodos.Apagado = true;
    } else if (shadersPendentesCompilar > 0) {
      botaoCompilarTodos.Text = shadersPendentesCompilar == 1
        ? "⚙  Compilar todos (1 port)"
        : "⚙  Compilar todos (" + shadersPendentesCompilar + " ports)";
      botaoCompilarTodos.Apagado = false;
      botaoCompilarTodos.CorFundo = Tema.Roxo;
    } else {
      botaoCompilarTodos.Text = "✓  Shaders prontos";
      botaoCompilarTodos.Apagado = true;
    }
    botaoCompilarTodos.Cursor = botaoCompilarTodos.Apagado
      ? Cursors.Default : Cursors.Hand;
    botaoCompilarTodos.Invalidate();
  }
  void ClicarCompilarTodos() {
    if (janelaShaders != null && !janelaShaders.IsDisposed) {
      janelaShaders.TrazerParaFrente();
      return;
    }
    List<string> pulados;
    var fila = FilaCompilarTodos(out pulados);
    shadersPendentesCompilar = fila.Count;
    AtualizarBotaoCompilarTodos();
    if (fila.Count == 0) {
      MessageBox.Show(
        "Nada para compilar agora: os ports com mecanismo oficial já " +
        "estão com os shaders prontos.\r\n\r\nPulados: " +
        (pulados.Count == 0 ? "nenhum" : string.Join(", ", pulados.ToArray())),
        "Compilar todos");
      return;
    }
    CompilarShadersTodos();
  }
  // compila todos os que tem mecanismo oficial, em fila, um por vez;
  // quem ja esta pronto e pulado; Clancy/LMB compilam na 1a abertura
  void CompilarShadersTodos() {
    if (janelaShaders != null && !janelaShaders.IsDisposed) {
      janelaShaders.TrazerParaFrente();
      Log("Shaders: ja tem uma compilacao rodando.");
      return;
    }
    if (Util.JogoAberto()) {
      MessageBox.Show("O jogo está aberto. Feche o jogo antes de compilar shaders.",
        "GTA 6 - Ports");
      return;
    }
    List<string> pulados;
    var fila = FilaCompilarTodos(out pulados);
    var resposta = MessageBox.Show(
      "Compilar shaders em fila?\r\n\r\n" +
      "Entram na fila: " + (fila.Count == 0 ? "nenhum" : string.Join(", ", fila.ToArray())) + "\r\n" +
      "Pulados: " + (pulados.Count == 0 ? "nenhum" : string.Join(", ", pulados.ToArray())) + "\r\n" +
      "Quem compila na 1ª abertura ou está com a biblioteca vazia é pulado, sem fingir compilação.\r\n\r\n" +
      "Pode demorar vários minutos por port; dá para cancelar na janela.",
      "Compilar shaders de todos", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
    if (resposta != DialogResult.Yes) return;
    if (fila.Count == 0) {
      MessageBox.Show("Todos os ports com mecanismo oficial já estão com os shaders prontos.",
        "Compilar shaders de todos");
      return;
    }
    filaShaders = fila;
    filaCancelada = false;
    AtualizarBotaoCompilarTodos();
    Log("Shaders: fila com " + string.Join(", ", fila.ToArray()) + ".");
    ProximoDaFilaShaders();
  }
  void ProximoDaFilaShaders() {
    if (filaCancelada || filaShaders.Count == 0) {
      if (!filaCancelada) {
        Log("Shaders: fila terminada.");
        Avisar("Compilar todos terminou", "Fila de shaders concluída.");
      }
      AtualizarCardsInfo();
      AtualizarBotaoCompilarTodos();
      return;
    }
    string nome = filaShaders[0];
    filaShaders.RemoveAt(0);
    Log("Shaders: compilando " + nome + " (" + filaShaders.Count +
      " restantes na fila depois dele).");
    aoTerminarShaders = (terminado) => {
      AtualizarCardsInfo();
      if (janelaShaders != null && !janelaShaders.IsDisposed) {
        var janelaAntiga = janelaShaders;
        janelaShaders = null;
        BeginInvoke(new Action(() => { try { janelaAntiga.Close(); } catch { } }));
      }
      if (!filaCancelada) ProximoDaFilaShaders();
    };
    PrepararShaders(nome, false);
  }
  string LerCaminhoJson(string arquivo, string chave, string padrao) {
    try {
      string txt = File.ReadAllText(arquivo);
      var m = Regex.Match(txt, "\"" + chave + "\"\\s*:\\s*\"([^\"]+)\"");
      if (m.Success) return m.Groups[1].Value.Replace("\\\\", "\\");
    } catch { }
    return padrao;
  }
  void PrepararShaders(string nome, bool confirmar) {
    if (janelaShaders != null && !janelaShaders.IsDisposed) {
      janelaShaders.TrazerParaFrente();
      Log(nome + ": a preparacao de shaders ja esta rodando (janela trazida para a frente).");
      return;
    }
    if (Util.JogoAberto()) {
      MessageBox.Show("O jogo (ou uma preparacao de shaders) esta aberto. Feche antes de preparar os shaders.", "GTA 6 - Ports");
      return;
    }
    string faltando;
    if (!PastaOk(nome, out faltando)) {
      MessageBox.Show("O " + nome + " nao esta instalado (falta " + faltando + ").", "GTA 6 - Ports");
      return;
    }
    // comando oficial de cada port + cache que o jogo realmente usa
    var psi = new ProcessStartInfo();
    psi.UseShellExecute = false;
    psi.CreateNoWindow = true;
    psi.RedirectStandardOutput = true;
    psi.RedirectStandardError = true;
    string cacheDir, logArquivo;
    if (nome == "Bogdy") {
      cacheDir = Caminhos.BogdyDir;
      logArquivo = Caminhos.BogdyDir + @"\prepare-shaders.log";
      psi.FileName = "cmd.exe";
      psi.Arguments = "/c \"\"" + Caminhos.BogdyDir + "\\PREPARAR.cmd\"\"";
      psi.WorkingDirectory = Caminhos.BogdyDir;
      psi.EnvironmentVariables["PATH"] = Caminhos.BogdyDir + "\\pwsh;" +
        Environment.GetEnvironmentVariable("PATH");
    } else {
      string pasta = Caminhos.VodkaDir;
      string json = Caminhos.VodkaJson;
      string app = @"\app.vglalala.vodka-rdna";
      cacheDir = LerCaminhoJson(json, "cacheDir", Caminhos.AppData + app + @"\cache");
      logArquivo = Caminhos.AppData + app + @"\logs\prepare-shaders.log";
      psi.FileName = pasta + @"\vodka.exe";
      psi.Arguments = "prepare-shaders \"" + Caminhos.JogoDir + "\" --pipelines";
      psi.WorkingDirectory = pasta;
      psi.EnvironmentVariables["LARP_CACHE_DIR"] = cacheDir;
      psi.EnvironmentVariables["LARP_DATA_DIR"] =
        LerCaminhoJson(json, "dataDir", pasta + @"\data");
      if (Directory.Exists(pasta + @"\fsr"))
        psi.EnvironmentVariables["LARP_FSR_PATH"] = pasta + @"\fsr";
    }
    // nenhuma variavel LARP_* herdada do ambiente (o launcher oficial do
    // launcher oficial limpa todas antes de definir as dele)
    var herdadas = new List<string>();
    foreach (System.Collections.DictionaryEntry kv in psi.EnvironmentVariables)
      if (((string)kv.Key).StartsWith("LARP_")) herdadas.Add((string)kv.Key);
    foreach (string k in herdadas)
      if (k != "LARP_CACHE_DIR" && k != "LARP_DATA_DIR" &&
          k != "LARP_FSR_PATH" && k != "LARP_DLSS_PATH")
        psi.EnvironmentVariables.Remove(k);
    if (confirmar) {
      var resposta = MessageBox.Show(
        "Preparar os shaders do " + nome + " agora?\r\n\r\n" +
        "Isso usa o mecanismo oficial do proprio port, sem abrir o jogo. " +
        "Pode demorar varios minutos na primeira vez " +
        "e o PC fica bem ocupado; so precisa uma vez por versao do port e do " +
        "driver da placa.\r\n\r\nO progresso aparece numa janela do launcher, " +
        "que voce pode cancelar quando quiser.\r\nCache: " + cacheDir,
        "Preparar shaders - " + nome, MessageBoxButtons.YesNo, MessageBoxIcon.Information);
      if (resposta != DialogResult.Yes) return;
    }
    try {
      Directory.CreateDirectory(cacheDir);
      Directory.CreateDirectory(Path.GetDirectoryName(logArquivo));
    } catch { }
    var janela = new JanelaProgresso(nome, cacheDir);
    janelaShaders = janela;
    compilandoNome = nome; compilandoFeitos = -1; compilandoTotal = -1;
    compilandoInicio = DateTime.Now; AtualizarCardsCompilacao();
    AtualizarBotaoCompilarTodos();
    shadersCancelado = false;
    janela.AoCancelar = () => CancelarShaders(nome);
    janela.FormClosed += (s, e) => { if (janelaShaders == janela) janelaShaders = null; };
    janela.Show(this);
    janela.TrazerParaFrente();
    DateTime comeco = DateTime.Now;
    try {
      processoShaders = Process.Start(psi);
    } catch (Exception ex) {
      janela.Terminar(false, "Nao consegui iniciar: " + ex.Message);
      Log(nome + ": ERRO ao iniciar a preparacao de shaders - " + ex.Message);
      processoShaders = null;
      return;
    }
    Log(nome + ": preparando shaders (progresso na janela do launcher; cache em " +
      cacheDir + "; log em " + logArquivo + ").");
    janela.Linha("Comando: " + psi.FileName + " " + psi.Arguments);
    janela.Linha("Cache: " + cacheDir);
    var travaLog = new object();
    StreamWriter log = null;
    try { log = new StreamWriter(logArquivo, false, new UTF8Encoding(false)); } catch { }
    var leitores = new List<Thread>();
    foreach (StreamReader fluxo in new[] { processoShaders.StandardOutput,
                                           processoShaders.StandardError }) {
      StreamReader f = fluxo;
      var t = new Thread(() => LerSaidaShaders(f, janela, log, travaLog));
      t.IsBackground = true;
      t.Start();
      leitores.Add(t);
    }
    new Thread(() => {
      processoShaders.WaitForExit();
      foreach (Thread t in leitores) t.Join(3000);
      int codigo = processoShaders.ExitCode;
      bool cancelado = shadersCancelado;
      lock (travaLog) { if (log != null) { try { log.Flush(); log.Close(); } catch { } } }
      processoShaders = null;
      compilandoNome = null; compilandoFeitos = -1; compilandoTotal = -1;
      TimeSpan dur = DateTime.Now - comeco;
      string tempo = ((int)dur.TotalMinutes) + " min " + dur.Seconds + " s";
      if (cancelado) {
        janela.Terminar(false, "Compilacao cancelada (" + tempo + ").");
        Log(nome + ": preparacao de shaders CANCELADA apos " + tempo + ".");
      } else if (codigo == 0) {
        janela.Terminar(true, "Shaders prontos! (" + tempo + ")");
        Log(nome + ": shaders preparados com sucesso em " + tempo + ".");
        Avisar("Shaders do " + nome + " prontos", "Compilou em " + tempo + ".");
      } else {
        janela.Terminar(false, "Falhou (codigo " + codigo + ", " + tempo +
          "). Veja as ultimas linhas acima e o log.");
        Log(nome + ": preparacao de shaders FALHOU (codigo " + codigo + ") apos " +
          tempo + ". Log: " + logArquivo);
        Avisar("Shaders do " + nome + " falharam",
          "Codigo " + codigo + " apos " + tempo + ". Veja a janela de progresso.");
      }
      BeginInvoke(new Action(() => {
        AtualizarCardsInfo(); AtualizarBotaoCompilarTodos();
      }));
      if (aoTerminarShaders != null && !cancelado) {
        var callback = aoTerminarShaders;
        aoTerminarShaders = null;
        BeginInvoke(new Action(() => callback(nome)));
      } else aoTerminarShaders = null;
    }).Start();
  }
  void CancelarShaders(string nome) {
    shadersCancelado = true;
    if (filaShaders.Count > 0) {
      filaCancelada = true;
      filaShaders.Clear();
      Log("Shaders: fila cancelada.");
    }
    try {
      if (processoShaders != null && !processoShaders.HasExited) {
        var psi = new ProcessStartInfo("taskkill.exe",
          "/PID " + processoShaders.Id + " /T /F");
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        Process.Start(psi);
      }
    } catch { }
    Log(nome + ": cancelando a preparacao de shaders...");
  }
  // le a saida do port: grava tudo no log e mostra progresso/linhas uteis
  void LerSaidaShaders(StreamReader fluxo, JanelaProgresso janela,
      StreamWriter log, object travaLog) {
    DateTime ultimaLinha = DateTime.MinValue;
    try {
      string linha;
      while ((linha = fluxo.ReadLine()) != null) {
        string limpa = Regex.Replace(linha, "\x1b\\[[0-9;]*m", "").Trim();
        if (limpa == "") continue;
        lock (travaLog) {
          if (log != null) { try { log.WriteLine(limpa); log.Flush(); } catch { } }
        }
        var mp = Regex.Match(limpa,
          @"\b(READING|PIPELINE_PROGRESS|PROGRESS|COMPILING|BUILDING)\s+(\d+)\s*/\s*(\d+)",
          RegexOptions.IgnoreCase);
        if (mp.Success) {
          int feito = int.Parse(mp.Groups[2].Value);
          int total = Math.Max(1, int.Parse(mp.Groups[3].Value));
          int porcento = (int)(100L * feito / total);
          string fase = mp.Groups[1].Value.ToUpperInvariant() == "READING"
            ? "Lendo os shaders do jogo" : "Compilando shaders e pipelines";
          compilandoFeitos = feito; compilandoTotal = total;
          janela.Progresso(fase + ": " + feito + "/" + total +
            " (" + porcento + "%)", porcento);
          janela.Linha(mp.Groups[1].Value.ToUpperInvariant() + " " +
            feito + "/" + total);
          ultimaLinha = DateTime.Now;
          continue;
        }
        bool importante = limpa.IndexOf("cache_dir", StringComparison.OrdinalIgnoreCase) >= 0 ||
          limpa.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 ||
          limpa.IndexOf("erro", StringComparison.OrdinalIgnoreCase) >= 0 ||
          limpa.IndexOf("warn", StringComparison.OrdinalIgnoreCase) >= 0 ||
          limpa.IndexOf("fail", StringComparison.OrdinalIgnoreCase) >= 0;
        if (importante || (DateTime.Now - ultimaLinha).TotalMilliseconds > 1500) {
          janela.Linha(limpa.Length > 170 ? limpa.Substring(0, 170) + "..." : limpa);
          ultimaLinha = DateTime.Now;
        }
      }
    } catch { }
  }
  void AtualizarPort(string nome) {
    if (Util.JogoAberto()) {
      MessageBox.Show("O jogo esta aberto. Feche o jogo antes de atualizar.", "GTA 6 - Ports");
      return;
    }
    if (!infoUpdate.ContainsKey(nome)) return;
    string[] relNotas = infoUpdate[nome];
    string notas = relNotas.Length > 4 && relNotas[4] != "" ? relNotas[4]
      : "(a fonte oficial não publicou notas para esta versão)";
    if (notas.Length > 1800) notas = notas.Substring(0, 1800) + "\r\n[...]";
    var resposta = MessageBox.Show(
      "Atualizar o " + nome + " para " + relNotas[0] + "?\r\n\r\n" +
      "O que mudou (notas da fonte oficial):\r\n" + notas + "\r\n\r\n" +
      "Save, mods e configs são preservados. Sem backup de port " +
      "(regra sua: só o save tem backup).",
      "Atualizar " + nome, MessageBoxButtons.YesNo, MessageBoxIcon.Information);
    if (resposta != DialogResult.Yes) return;
    botaoUpdate[nome].Enabled = false; botaoUpdate[nome].Invalidate();
    new Thread(() => {
      try {
        InstalarAtualizacao(nome, infoUpdate[nome]);
        BeginInvoke(new Action(() => {
          RecarregarPaginas();
          new Thread(VerificarAtualizacoes).Start();
        }));
      } catch (Exception ex) { Log(nome + ": ERRO na atualizacao - " + MensagemAmigavel(ex)); }
    }).Start();
  }
  void InstalarAtualizacao(string nome, string[] rel) {
    string versao = rel[0];
    string pasta = Config.Pastas[nome];
    // aviso de espaco: download + extracao + folga, antes de baixar
    long tamanhoPacote = 0;
    if (rel.Length > 5) long.TryParse(rel[5], out tamanhoPacote);
    long necessario = (tamanhoPacote > 0 ? tamanhoPacote * 3 : 3L * 1073741824L) +
      512L * 1048576L;
    long livre = Util.EspacoLivre(pasta);
    Log(nome + ": espaco livre no disco " + Util.FormatarBytes(livre) +
      "; necessario estimado " + Util.FormatarBytes(necessario) + ".");
    if (livre >= 0 && livre < necessario)
      throw new Exception("sem espaco em disco para atualizar o " + nome +
        ": livre " + Util.FormatarBytes(livre) + ", necessario estimado " +
        Util.FormatarBytes(necessario) +
        " (download + extracao). Libere espaco e tente de novo.");
    string temp = pasta + "-update-temp";
    if (Directory.Exists(temp)) Directory.Delete(temp, true);
    Directory.CreateDirectory(temp);
    bool pacoteExe = rel[1].ToLower().EndsWith(".exe");
    string zip = Path.Combine(temp, pacoteExe ? "pacote.exe" : "pacote.zip");
    Log(nome + ": baixando versao " + versao + "...");
    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
    using (var wc = new Util.ClienteDownload()) {
      wc.Headers.Add("User-Agent", "GTA6-Ports-Launcher");
      if (rel[1].Contains("|")) {
        // Bogdy: ZIP em partes, junta na ordem
        using (var saida = File.Create(zip)) {
          foreach (string parte in rel[1].Split('|')) {
            Log(nome + ": baixando parte " + parte.Substring(parte.LastIndexOf('/') + 1));
            using (var entrada = wc.OpenRead(parte))
              entrada.CopyTo(saida);
          }
        }
      } else {
        wc.DownloadFile(rel[1], zip);
      }
    }
    string hashEsperado = "";
    if (rel[2] != "") hashEsperado = Util.BaixarTexto(rel[2]).ToLower();
    else if (nome == "Darner" && rel.Length > 4) {
      // o Darner publica o SHA-256 nas notas da release
      var mh = Regex.Match(rel[4].ToLower(), @"\b[a-f0-9]{64}\b");
      if (mh.Success) hashEsperado = mh.Value;
    }
    if (hashEsperado != "") {
      Log(nome + ": conferindo assinatura SHA-256...");
      string calculado = Util.Sha256(zip);
      if (!hashEsperado.Contains(calculado))
        throw new Exception("assinatura nao bate, atualizacao cancelada por seguranca");
      Log(nome + ": assinatura confere.");
    } else {
      Log(nome + ": a fonte nao publica SHA-256 desta versao; " +
        "download veio da fonte oficial, sem conferencia de hash.");
    }
    // preserva save, mods e configs
    string[] preservar = nome == "Clancy"
      ? new[] { "mods", "data", "launcher.ini", "backups" }
      : nome == "Bogdy"
      ? new[] { "mods", "data", "ABRIR-BOGDY.cmd", "pwsh", "game-folder.txt" }
      : nome == "larp-more-better"
      ? new[] { "data", "lmb.toml", "mods", "packs" }
      : nome == "vodka-continued"
      ? new[] { "mods", "data", "launcher-config.json", "vodka-portable.txt", "cache" }
      : nome == "WingVIn"
      ? new[] { "mods", "saves", "settings", "shaders" }
      : nome == "mandy" || nome == "Suspect"
      ? new[] { "mods", "data" }
      : nome == "Coroq" || nome == "Yotikz"
      ? new[] { "mods", "data" }
      : nome == "Kelvaroq"
      ? new[] { "mods", "data" }
      : nome == "LarpCity"
      ? new[] { "data", "game-dir.txt", "options.ini" }
      : nome == "DarlingLucia" || nome == "ReVive"
      ? new[] { "mods", "data" }
      : nome == "Darner"
      ? new string[0] // save/config/mods dele ficam no LOCALAPPDATA
      : new[] { "mods", "mods-src" };
    string guarda = Path.Combine(temp, "preservar");
    Directory.CreateDirectory(guarda);
    foreach (string item in preservar) {
      string origem = Path.Combine(pasta, item);
      if (Directory.Exists(origem)) Util.CopiarPasta(origem, Path.Combine(guarda, item));
      else if (File.Exists(origem)) File.Copy(origem, Path.Combine(guarda, item), true);
    }
    // sem backup de port (regra do Marcio: so o save tem backup)
    Directory.CreateDirectory(pasta);
    Log(nome + ": instalando...");
    if (nome == "Suspect") {
      // pacote e o launcher dele; o motor Native ele instala/atualiza
      // por dentro (Library > Versions), com o arquivo ao lado
      File.Copy(zip, Path.Combine(pasta, "Suspect-Launcher.exe"), true);
      File.WriteAllText(Path.Combine(pasta, "VERSION.txt"), versao);
    } else if (nome == "Darner") {
      // exe unico: fica na pasta dele e copiado p/ a pasta do jogo,
      // ao lado do game_scarlett_master.exe, como manda o projeto
      File.Copy(zip, Path.Combine(pasta, "darner.exe"), true);
      File.Copy(zip, Path.Combine(Caminhos.JogoDir, "darner.exe"), true);
      File.WriteAllText(Path.Combine(pasta, "VERSION.txt"), versao);
    } else if (nome == "DarlingLucia") {
      // pacote e um Setup NSIS: extrai com o 7-Zip se houver no PC;
      // sem 7-Zip, abre o instalador oficial p/ ele concluir na tela
      string seteZip = null;
      foreach (string cand in new[] {
          @"C:\Program Files\7-Zip\7z.exe",
          @"C:\Program Files (x86)\7-Zip\7z.exe",
          @"C:\Program Files (x86)\AOMEI Partition Assistant\7z.exe" })
        if (File.Exists(cand)) { seteZip = cand; break; }
      if (seteZip == null) {
        string instalador = Path.Combine(
          Path.GetDirectoryName(pasta), "DarlingLucia-Setup-" + versao + ".exe");
        File.Copy(zip, instalador, true);
        Log(nome + ": sem 7-Zip no PC p/ extrair o Setup; abrindo o " +
          "instalador oficial (" + instalador + ") p/ voce concluir.");
        BeginInvoke(new Action(() => {
          MessageBox.Show("Baixei o instalador oficial do DarlingLucia " +
            versao + " e vou abrir ele agora.\r\nInstale na pasta " + pasta +
            " e depois clique Jogar no card.", "Atualizar DarlingLucia");
          Abrir(instalador, Path.GetDirectoryName(instalador), "");
        }));
        try { if (Directory.Exists(temp)) Directory.Delete(temp, true); } catch { }
        return;
      }
      string extraido = Path.Combine(temp, "extraido");
      Directory.CreateDirectory(extraido);
      var psi7 = new ProcessStartInfo(seteZip,
        "x -y \"-o" + extraido + "\" \"" + zip + "\"");
      psi7.UseShellExecute = false;
      psi7.CreateNoWindow = true;
      psi7.RedirectStandardOutput = true;
      psi7.RedirectStandardError = true;
      using (var proc7 = Process.Start(psi7)) {
        proc7.StandardOutput.ReadToEnd();
        proc7.WaitForExit(120000);
        if (proc7.ExitCode != 0)
          throw new Exception("o 7-Zip nao conseguiu extrair o Setup do DarlingLucia");
      }
      foreach (string item in Directory.GetFileSystemEntries(extraido)) {
        string nomeItem = Path.GetFileName(item);
        if (nomeItem == "$PLUGINSDIR" || nomeItem == "Uninstall.exe") continue;
        if (Directory.Exists(item))
          Util.CopiarPasta(item, Path.Combine(pasta, nomeItem));
        else File.Copy(item, Path.Combine(pasta, nomeItem), true);
      }
    } else {
      using (var arquivo = ZipFile.OpenRead(zip)) {
        // zip com uma pasta raiz unica (Kelvaroq/, Larp/, larp-more-better):
        // tira a raiz p/ nao criar pasta dentro de pasta
        string raiz = null;
        foreach (var entrada in arquivo.Entries) {
          int barra = entrada.FullName.IndexOf('/');
          if (barra <= 0) { raiz = null; break; }
          string primeira = entrada.FullName.Substring(0, barra);
          if (raiz == null) raiz = primeira;
          else if (raiz != primeira) { raiz = null; break; }
        }
        foreach (var entrada in arquivo.Entries) {
          if (entrada.FullName.EndsWith("/")) continue;
          string nomeEntrada = entrada.FullName;
          if (raiz != null && nomeEntrada.StartsWith(raiz + "/"))
            nomeEntrada = nomeEntrada.Substring(raiz.Length + 1);
          if (nomeEntrada == "") continue;
          string destino = Path.Combine(pasta, nomeEntrada.Replace('/', '\\'));
          // nao sobrescreve o que foi preservado
          bool protegido = false;
          foreach (string item in preservar)
            if (nomeEntrada.StartsWith(item + "/") || nomeEntrada == item) protegido = true;
          if (protegido && nome != "Bogdy") continue;
          Directory.CreateDirectory(Path.GetDirectoryName(destino));
          entrada.ExtractToFile(destino, true);
        }
      }
      if (nome == "ReVive" || nome == "vodka-continued" ||
          nome == "WingVIn" || nome == "mandy" ||
          nome == "larp-more-better")
        File.WriteAllText(Path.Combine(pasta, "VERSION.txt"), versao);
      if (nome == "Kelvaroq")
        // fix AMD do prebuilt oficial (amd-fps-fix.bat dele)
        Environment.SetEnvironmentVariable("KELVAROQ_INDIRECT_GUARD", "0",
          EnvironmentVariableTarget.User);
    }
    // restaura preservados (mods do Bogdy: mantem os do Marcio por cima)
    foreach (string item in preservar) {
      string origem = Path.Combine(guarda, item);
      string destino = Path.Combine(pasta, item);
      if (Directory.Exists(origem)) Util.CopiarPasta(origem, destino);
      else if (File.Exists(origem)) File.Copy(origem, destino, true);
    }
    RegistrarAtualizado(nome, versao, rel.Length > 3 ? rel[3] : "");
    // apaga qualquer backup de port antigo e a pasta temporaria
    try {
      string pai = Path.GetDirectoryName(pasta);
      foreach (string antigo in Directory.GetDirectories(pai,
          Path.GetFileName(pasta) + "-backup-*"))
        try { Directory.Delete(antigo, true); } catch { }
    } catch { }
    try { if (Directory.Exists(temp)) Directory.Delete(temp, true); } catch { }
    if (rel.Length > 4 && rel[4] != "") {
      string primeiraLinha = rel[4].Split('\n')[0].Trim();
      if (primeiraLinha.Length > 140) primeiraLinha = primeiraLinha.Substring(0, 140);
      Log(nome + ": o que mudou - " + primeiraLinha);
    }
    Log(nome + ": atualizado para " + versao + "! Save, mods e configs preservados, sem backup de port.");
    string problemasSaude = RegistrarSaude(nome);
    Avisar(nome + " atualizado para " + versao,
      problemasSaude == "" ? "Health-check OK. Save, mods e configs preservados."
        : "Health-check achou problema: " + problemasSaude);
    BeginInvoke(new Action(AtualizarCardsInfo));
    BeginInvoke(new Action(() => {
      if (rotuloUpdate.ContainsKey(nome)) {
        rotuloUpdate[nome].Text = "instalada: " + versao + "  (atualizado agora)";
        rotuloUpdate[nome].ForeColor = Tema.Suave;
      }
      MostrarAtualizadoNoCard(nome, versao);
    }));
  }

  // ---------- pagina Save ----------
  Panel PaginaSave() {
    var p = new Panel();
    p.BackColor = Tema.Fundo;
    TituloPagina(p, "Save", "Um progresso só, em todos os ports.");
    var caixa = new Panel();
    caixa.Location = new Point(36, 112);
    caixa.Size = new Size(972, 240);
    caixa.BackColor = Tema.Cartao;
    p.Controls.Add(caixa);
    Rotulo(caixa, "Sincronizar save entre os ports", 32, 30, 16, true, Tema.Texto);
    Rotulo(caixa, "Pega o save mais novo de qualquer port e copia para todos os outros\r\n" +
      "e para a pasta save-mestre, sempre com backup do save antes de trocar.\r\n" +
      "Ao fechar o jogo, o launcher também oferece sincronizar sozinho.",
      32, 66, 11, false, Tema.Suave);
    var b = new BotaoPilula();
    b.Text = "Sincronizar save agora";
    b.Size = new Size(320, 52);
    b.Location = new Point(32, 148);
    b.Click += (s, e) => new Thread(SincronizarSave).Start();
    caixa.Controls.Add(b);
    var bt = new BotaoPilula();
    bt.Text = "🧪 Jogar com cópia do save";
    bt.CorFundo = Tema.Roxo;
    bt.Size = new Size(340, 52);
    bt.Location = new Point(368, 148);
    bt.Click += (s, e) => JogarComCopiaDoSave();
    caixa.Controls.Add(bt);
    var rotProg = Rotulo(p, "", 38, 104, 12, true, Tema.Dourado);
    rotProg.Name = "progressoSave";
    caixa.Location = new Point(36, 148);
    Rotulo(p, "O % só da história (o que a tela do jogo mostra) fica na parte cifrada do save, " +
      "então o launcher mostra o % de conclusão total e a missão, que o save expõe.",
      38, 132, 9.5f, false, Tema.Suave);
    Rotulo(caixa, "Proteção do save-mestre: save vazio ou muito menor não substitui sem você confirmar; " +
      "antes de trocar, um snapshot do mestre fica guardado (últimos 10). " +
      "No teste com cópia, o progresso só vira principal se você aprovar ao fechar.",
      32, 216, 10, false, Tema.Suave);
    return p;
  }

  void SincronizarSave() { SincronizarSaveDe(null); }
  void SincronizarSaveDe(string fonteForcada) {
    try {
      if (Util.JogoAberto()) { Log("Save: feche o jogo antes de sincronizar."); return; }
      var pastas = PastasSave();
      string fonteNome = null, fontePasta = null;
      DateTime maisNovo = DateTime.MinValue;
      foreach (var kv in pastas) {
        if (fonteForcada != null && kv.Key != fonteForcada) continue;
        DateTime t = SaveMaisNovoEm(kv.Value);
        if (t > maisNovo) { maisNovo = t; fonteNome = kv.Key; fontePasta = kv.Value; }
      }
      if (fontePasta == null || maisNovo == DateTime.MinValue) {
        Log("Save: nenhum save encontrado."); return;
      }
      Log("Save mais novo: " + fonteNome + " (" + maisNovo.ToString("dd/MM HH:mm") + ")");
      // v1.3.0: save vazio/muito menor nao substitui o mestre sem
      // confirmacao; copia suspeita fica guardada p/ conferencia
      string pastaMestreProt = pastas["save-mestre"];
      if (fonteNome != "save-mestre" && Directory.Exists(pastaMestreProt)) {
        int arqFonte, arqMestre;
        long bytesFonte = Util.TamanhoPasta(fontePasta, out arqFonte);
        long bytesMestre = Util.TamanhoPasta(pastaMestreProt, out arqMestre);
        if (SaveSuspeito(bytesFonte, arqFonte, bytesMestre, arqMestre)) {
          string suspeita = pastaMestreProt + "-suspeito-" +
            DateTime.Now.ToString("yyyyMMdd-HHmmss");
          try { Util.CopiarPasta(fontePasta, suspeita); } catch { }
          Log("Save: fonte " + fonteNome + " suspeita (" + arqFonte +
            " arquivos, " + Util.FormatarBytes(bytesFonte) + " contra " +
            arqMestre + " arquivos, " + Util.FormatarBytes(bytesMestre) +
            " do mestre); copia guardada em " + suspeita + ".");
          bool segue = ConfirmarNaTela(
            "O save do " + fonteNome + " parece vazio ou muito menor " +
            "que o save-mestre (" + arqFonte + " arquivos, " +
            Util.FormatarBytes(bytesFonte) + " contra " + arqMestre +
            " arquivos, " + Util.FormatarBytes(bytesMestre) + ").\r\n\r\n" +
            "Sincronizar mesmo assim e substituir o save-mestre?\r\n" +
            "A cópia suspeita ficou guardada para conferência.",
            "Proteger o save-mestre");
          if (!segue) {
            Log("Save: sincronizacao cancelada pela protecao do mestre.");
            Avisar("Save-mestre protegido",
              "Sincronização cancelada: save do " + fonteNome + " suspeito.");
            return;
          }
        }
      }
      string carimbo = DateTime.Now.ToString("yyyyMMdd-HHmmss");
      foreach (var kv in pastas) {
        if (kv.Value == fontePasta) continue;
        DateTime destinoNovo = SaveMaisNovoEm(kv.Value);
        if (destinoNovo > maisNovo) {
          Log("Save: " + kv.Key + " tem save mais novo (" +
            destinoNovo.ToString("dd/MM HH:mm") + "); nao sobrescrevi.");
          continue;
        }
        if (Directory.Exists(kv.Value)) {
          if (kv.Key == "save-mestre") SnapshotSaveMestre(kv.Value);
          Util.CopiarPasta(kv.Value, kv.Value + "-backup-" + carimbo);
          Util.LimparBackupsAntigos(kv.Value, kv.Value + "-backup-" + carimbo);
        }
        Util.CopiarPasta(fontePasta, kv.Value);
        Log("Save copiado para " + kv.Key);
      }
      Log("Save sincronizado em todos os ports (backup so do save).");
      try { BeginInvoke(new Action(() => {
        AtualizarProgressoSave(); FotografarSaves(); })); } catch { }
      Avisar("Save sincronizado",
        "Progresso do " + fonteNome + " em todos os ports e no save-mestre.");
    } catch (Exception ex) { Log("Save: ERRO - " + ex.Message); }
  }



  // verifica e atualiza todos os ports instalados, em sequencia
  void AtualizarTodos() {
    if (Util.JogoAberto()) {
      MessageBox.Show("O jogo esta aberto. Feche o jogo antes de atualizar.", "GTA 6 - Ports");
      return;
    }
    atualizandoTodos = true;
    AtualizarBotaoAtualizarTodos();
    new Thread(() => {
      var atualizados = new List<string>();
      var atuais = new List<string>();
      var falhas = new List<string>();
      Log("Atualizar todos: verificando nas fontes oficiais...");
      CarregarCatalogoMods();
      var fontes = Fontes();
      var fixadosPulados = new List<string>();
      foreach (string nome in Ativos()) {
        int i = Array.IndexOf(Nomes, nome);
        string instaladaAtual = VersaoDe(nome);
        string faltando;
        if (!PastaOk(nome, out faltando)) {
          Log("Atualizar todos: " + nome + " nao instalado, pulado (use o botao Baixar no card).");
          continue;
        }
        if (Fixado(nome)) {
          Log("Atualizar todos: " + nome + " fixado em " +
            Config.ExtraDe("fixado:" + nome, "") + ", pulado (cadeado).");
          fixadosPulados.Add(nome);
          continue;
        }
        try {
          string[] rel = fontes[nome]();
          infoUpdate[nome] = rel;
          if (CompararVersao(rel[0], instaladaAtual) <= 0 || rel[1] == "") {
            if (MesmaVersao(rel[0], instaladaAtual) && rel.Length > 3 && rel[3] != "")
              RegistrarAtualizado(nome, instaladaAtual, rel[3]);
            Log("Atualizar todos: " + nome + " ja esta na " + instaladaAtual + ".");
            atuais.Add(nome + " " + instaladaAtual);
          } else {
            Log("Atualizar todos: " + nome + " " + instaladaAtual + " -> " + rel[0] + ", baixando...");
            InstalarAtualizacao(nome, rel);
            atualizados.Add(nome + " " + rel[0]);
          }
        } catch (Exception ex) {
          Log("Atualizar todos: " + nome + " FALHOU - " + MensagemAmigavel(ex));
          falhas.Add(nome + ": " + MensagemAmigavel(ex));
        }
      }
      int prontosLote = atualizados.Count + atuais.Count;
      int totalLote = prontosLote + falhas.Count;
      string resumo = prontosLote + " de " + totalLote + " prontos" +
        "\r\nAtualizados: " + (atualizados.Count == 0 ? "nenhum" : string.Join(", ", atualizados.ToArray())) +
        "\r\nJa atuais: " + (atuais.Count == 0 ? "nenhum" : string.Join(", ", atuais.ToArray())) +
        (fixadosPulados.Count > 0
          ? "\r\nFixados (pulados): " + string.Join(", ", fixadosPulados.ToArray()) : "") +
        "\r\nFalhas: " + (falhas.Count == 0 ? "nenhuma" : string.Join("; ", falhas.ToArray()));
      Avisar("Atualizar todos: " + prontosLote + " de " + totalLote + " prontos",
        falhas.Count == 0 ? "Nenhuma falha."
          : "Falhas: " + string.Join("; ", falhas.ToArray()));
      Log("Atualizar todos pronto. " + resumo.Replace("\r\n", " | "));
      BeginInvoke(new Action(() => {
        atualizandoTodos = false;
        updatesPendentes = -1;
        RecarregarPaginas();
        AtualizarBotaoAtualizarTodos();
        if (atualizados.Count == 0 && falhas.Count == 0)
          MessageBox.Show("Todos os ports já estão atualizados", "Atualizar todos os ports");
        else
          MessageBox.Show(resumo, "Atualizar todos os ports");
        // reverifica: sem update novo, o botao volta a apagar
        new Thread(VerificarAtualizacoes).Start();
      }));
    }).Start();
  }

  // baixa e instala um port que ainda nao existe, da fonte oficial
  void BaixarPort(string nome) {
    if (Util.JogoAberto()) {
      MessageBox.Show("O jogo esta aberto. Feche o jogo antes de baixar ports.", "GTA 6 - Ports");
      return;
    }
    int indice = Array.IndexOf(Nomes, nome);
    if (indice >= 0) { cards[indice].BotaoJogar.Text = "Baixando..."; cards[indice].BotaoJogar.Enabled = false; cards[indice].BotaoJogar.Invalidate(); }
    new Thread(() => {
      try {
        Log(nome + ": procurando a versao mais nova na fonte oficial...");
        string[] rel = Fontes()[nome]();
        if (rel[1] == "") throw new Exception("nao achei o pacote na fonte oficial");
        Directory.CreateDirectory(Config.Pastas[nome]);
        InstalarAtualizacao(nome, rel);
        // aponta o port novo para a pasta do jogo configurada
        if (nome == "Bogdy") {
          string cmd = Path.Combine(Caminhos.BogdyDir, "ABRIR-BOGDY.cmd");
          if (!File.Exists(cmd))
            File.WriteAllText(cmd, "@echo off\r\ncd /d \"" + Caminhos.BogdyDir + "\"\r\n" +
              "pwsh -NoProfile -ExecutionPolicy Bypass -File \"" + Caminhos.BogdyDir +
              "\\scripts\\PLAY_AMD.ps1\" -GameDirectory \"" + Caminhos.JogoDir + "\"\r\npause\r\n");
          Log("Bogdy: precisa do PowerShell 7 (pwsh) instalado para abrir pelo ABRIR-BOGDY.cmd.");
        }
        AplicarPastaJogo(Caminhos.JogoDir);
        Log(nome + ": instalado em " + Config.Pastas[nome] + ". Botao virou Jogar.");
        BeginInvoke(new Action(() => { RecarregarPaginas(); VerificarTudo(); new Thread(VerificarAtualizacoes).Start(); }));
      } catch (Exception ex) {
        Log(nome + ": ERRO ao baixar - " + MensagemAmigavel(ex));
        BeginInvoke(new Action(() => RecarregarPaginas()));
      }
    }).Start();
  }

  // ---------- pagina Pastas ----------
  Dictionary<string, Label> rotuloPasta = new Dictionary<string, Label>();
  Dictionary<string, Label> statusPasta = new Dictionary<string, Label>();
  string[] ChavesPastas {
    get {
      var lista = new List<string> { "jogo" };
      lista.AddRange(Ativos());
      return lista.ToArray();
    }
  }

  string[] Essenciais(string chave) {
    string d = Config.Pastas[chave];
    if (chave == "jogo") return new[] {
      Path.Combine(d, "game_scarlett_master.exe"), Path.Combine(d, "pack"), Path.Combine(d, "audio.rpf") };
    if (chave == "Clancy") return new[] {
      Path.Combine(d, "Clancy Launcher.exe"), Path.Combine(d, "launcher.ini") };
    if (chave == "Bogdy") return new[] {
      Path.Combine(d, "victory-amd.exe"), Path.Combine(d, "ABRIR-BOGDY.cmd") };
    if (chave == "larp-more-better") return new[] {
      Path.Combine(d, "larp-launcher.exe") };
    if (chave == "DarlingLucia") return new[] {
      Path.Combine(d, "DarlingLucia Launcher.exe"), Path.Combine(d, @"bin\DarlingLucia.exe") };
    if (chave == "Kelvaroq") return new[] {
      Path.Combine(d, "Kelvaroq.exe"), Path.Combine(d, @"native\kelvaroq-engine.exe") };
    if (chave == "LarpCity") return new[] {
      Path.Combine(d, @"bin\larp.exe"), Path.Combine(d, "series-s.cmd") };
    if (chave == "Coroq") return new[] {
      Path.Combine(d, "Coroq.exe"), Path.Combine(d, "RELEASE_NOTES.md") };
    if (chave == "Yotikz") return new[] {
      Path.Combine(d, "Yotikz.exe"), Path.Combine(d, @"bin\yotikz.exe") };
    if (chave == "Darner") return new[] {
      Path.Combine(d, "darner.exe"), Path.Combine(Caminhos.JogoDir, "darner.exe") };
    if (chave == "ReVive") return new[] { ExePort("ReVive") };
    if (chave == "vodka-continued") return new[] {
      Path.Combine(d, "vodka-continued-launcher.exe"),
      Path.Combine(d, "vodka-continued.exe") };
    if (chave == "Suspect") return new[] {
      Path.Combine(d, "Suspect-Launcher.exe") };
    if (chave == "WingVIn") return new[] { Path.Combine(d, "WingVIn.exe") };
    if (chave == "mandy") return new[] {
      Path.Combine(d, "mandy-launcher.exe"), Path.Combine(d, "leonida.exe") };
    return new[] { Path.Combine(d, "vodka-launcher.exe"), Path.Combine(d, "vodka.exe") };
  }
  bool PastaOk(string chave, out string faltando) {
    faltando = "";
    foreach (string item in Essenciais(chave)) {
      if (!File.Exists(item) && !Directory.Exists(item)) {
        faltando = Path.GetFileName(item);
        return false;
      }
    }
    return true;
  }
  void VerificarTudo() {
    foreach (string chave in ChavesPastas) {
      if (!statusPasta.ContainsKey(chave)) continue;
      string faltando;
      bool ok = PastaOk(chave, out faltando);
      statusPasta[chave].Text = ok ? "OK" : "faltando: " + faltando;
      statusPasta[chave].ForeColor = ok ? Color.FromArgb(63, 214, 184) : Color.FromArgb(255, 98, 89);
      Log("Pastas: " + chave + " -> " + (ok ? "OK" : "FALTANDO " + faltando) + " (" + Config.Pastas[chave] + ")");
    }
  }
  void EscolherPasta(string chave) {
    if (Util.JogoAberto()) {
      MessageBox.Show("O jogo esta aberto. Feche o jogo antes de trocar pastas.", "GTA 6 - Ports");
      return;
    }
    using (var dialogo = new FolderBrowserDialog()) {
      dialogo.Description = "Escolha a pasta: " + chave;
      if (Directory.Exists(Config.Pastas[chave])) dialogo.SelectedPath = Config.Pastas[chave];
      if (dialogo.ShowDialog() != DialogResult.OK) return;
      Config.Pastas[chave] = dialogo.SelectedPath;
      Config.Salvar();
      rotuloPasta[chave].Text = dialogo.SelectedPath;
      Log("Pastas: " + chave + " agora em " + dialogo.SelectedPath);
      if (chave == "jogo") AplicarPastaJogo(dialogo.SelectedPath);
      VerificarTudo();
      RecarregarPaginas();
      MessageBox.Show("Pasta atualizada: " + chave + "\r\n" + dialogo.SelectedPath, "GTA 6 - Ports");
    }
  }
  // atualiza a referencia da pasta do jogo nas configs dos ports, com backup
  void AplicarPastaJogo(string nova) {
    try {
      string bogdyTxt = Path.Combine(Caminhos.BogdyDir, "game-folder.txt");
      if (Directory.Exists(Caminhos.BogdyDir)) File.WriteAllText(bogdyTxt, nova);
      string larpCityTxt = Path.Combine(Caminhos.LarpCityDir, "game-dir.txt");
      if (Directory.Exists(Caminhos.LarpCityDir)) File.WriteAllText(larpCityTxt, nova);
      string kestrelTxt = Path.Combine(Caminhos.KestrelDir, "game_dir.txt");
      if (Directory.Exists(Caminhos.KestrelDir)) File.WriteAllText(kestrelTxt, nova);
      string darnerExe = Path.Combine(Caminhos.DarnerDir, "darner.exe");
      if (File.Exists(darnerExe) && Directory.Exists(nova))
        File.Copy(darnerExe, Path.Combine(nova, "darner.exe"), true);
      if (File.Exists(Caminhos.ClancyIni))
        Util.EscreverIni(Caminhos.ClancyIni, "game_dir", nova);
      foreach (string json in new[] { Caminhos.VodkaJson, Caminhos.VodkaOgJson }) {
        if (File.Exists(json))
          Util.EscreverJson(json, "gameDir", nova.Replace("\\", "\\\\"), false);
      }
      if (File.Exists(Caminhos.LmbToml)) {
        string txt = File.ReadAllText(Caminhos.LmbToml);
        txt = Regex.Replace(txt, @"(?m)^game_dir\s*=.*$", "game_dir = '" + nova + "'");
        File.WriteAllText(Caminhos.LmbToml, txt, new UTF8Encoding(false));
      }
      Log("Pastas: referencia do jogo atualizada nos ports (sem backup de config).");
    } catch (Exception ex) {
      Log("Pastas: erro ao atualizar configs dos ports - " + ex.Message);
    }
  }
  void RecarregarPaginas() {
    int atual = 0;
    for (int i = 0; i < paginas.Length; i++) if (paginas[i].Visible) atual = i;
    // limpa os mapas p/ nao sobrar controle de port que saiu do launcher
    camposPorPort.Clear();
    paineisGrafico.Clear();
    botoesPortGrafico.Clear();
    rotuloUpdate.Clear();
    botaoUpdate.Clear();
    botaoNotas.Clear();
    botaoShader.Clear();
    rotuloPasta.Clear();
    statusPasta.Clear();
    botoesPortMods.Clear();
    var novas = new Panel[] { PaginaJogar(), PaginaGraficos(),
      PaginaAtualizacoes(), PaginaSave(), PaginaPastas(), PaginaMods() };
    for (int i = 0; i < paginas.Length; i++) {
      Controls.Remove(paginas[i]);
      paginas[i].Dispose();
      paginas[i] = novas[i];
      paginas[i].Location = new Point(236, 5);
      paginas[i].Size = new Size(1044, 716);
      Controls.Add(paginas[i]);
    }
    MostrarPagina(atual);
    AplicarEscala();
    RegistrarHistorico();
    MostrarFps();
    AtualizarCardsInfo();
  }
  Panel PaginaPastas() {
    var p = new Panel();
    p.BackColor = Tema.Fundo;
    TituloPagina(p, "Pastas", "Onde fica o jogo e cada port neste PC.");
    for (int i = 0; i < ChavesPastas.Length; i++) {
      string chave = ChavesPastas[i];
      var linha = new Panel();
      linha.Location = new Point(36, 104 + i * 72);
      linha.Size = new Size(972, 60);
      linha.BackColor = Tema.Cartao;
      p.Controls.Add(linha);
      Rotulo(linha, chave == "jogo" ? "Pasta do jogo (arquivos originais)" : chave,
        24, 8, 12, true, Tema.Texto);
      rotuloPasta[chave] = Rotulo(linha, Config.Pastas[chave], 24, 34, 9.5f, false, Tema.Suave);
      statusPasta[chave] = Rotulo(linha, "", 640, 20, 11, true, Tema.Suave);
      var b = new BotaoPilula();
      b.Text = "Escolher pasta";
      b.CorFundo = Color.FromArgb(36, 37, 44);
      b.Size = new Size(170, 42);
      b.Location = new Point(778, 9);
      b.Click += (s, e) => EscolherPasta(chave);
      linha.Controls.Add(b);
    }
    var verificar = new BotaoPilula();
    verificar.Text = "Verificar tudo";
    verificar.Size = new Size(240, 50);
    verificar.Location = new Point(36, 104 + ChavesPastas.Length * 72 + 16);
    verificar.Click += (s, e) => VerificarTudo();
    p.Controls.Add(verificar);
    // v1.3.0: exportar/importar, health-check, canario, diagnostico
    string[] textosPastas = { "Exportar configuração", "Importar configuração",
      "Health-check dos ports", "Canário log/save", "Copiar diagnóstico" };
    Action[] acoesPastas = { ExportarConfig, ImportarConfig,
      HealthCheckTodos, CanarioTodos, CopiarDiagnostico };
    for (int bi = 0; bi < textosPastas.Length; bi++) {
      int indiceBotao = bi;
      var bp = new BotaoPilula();
      bp.Text = textosPastas[bi];
      bp.CorFundo = bi < 2 ? Tema.Roxo : Color.FromArgb(36, 37, 44);
      bp.Size = new Size(260, 50);
      bp.Location = new Point(36, 104 + ChavesPastas.Length * 72 + 16);
      bp.Click += (s, e) => acoesPastas[indiceBotao]();
      p.Controls.Add(bp);
    }
    Rotulo(p, "Trocar a pasta do jogo atualiza a referência nas configs dos ports.",
      320, 104 + ChavesPastas.Length * 72 + 32, 9.5f, false, Tema.Suave);
    return p;
  }

  // ---------- pagina Mods ----------
  string portModsAtual = "Clancy";
  Panel painelListaMods;
  Dictionary<string, NavItem> botoesPortMods = new Dictionary<string, NavItem>();

  string PastaMods(string port) {
    if (port == "Darner") return Caminhos.LocalAppData + @"\darner\mods";
    if (port == "Coroq") return Caminhos.LocalAppData + @"\Coroq\mods";
    if (port == "Suspect") return Caminhos.LocalAppData + @"\Suspect\mods";
    if (port == "ReVive") return Caminhos.LocalAppData + @"\ReVIve\mods";
    return Path.Combine(Config.Pastas[port], "mods");
  }
  bool PortTemMods(string port) {
    // loader documentado: Clancy/Bogdy/VODKA-RDNA/Kelvaroq/Coroq e
    // Darner (so com DARNER_MODS=1). LMB/DarlingLucia/LarpCity/Yotikz/
    // ReVive: sem loader documentado, nao promete.
    return port == "Clancy" || port == "Bogdy" || port == "VODKA-RDNA" ||
      port == "Kelvaroq" || port == "Coroq" || port == "Darner" ||
      port == "vodka-continued" || port == "Suspect" ||
      port == "WingVIn" || port == "ReVive" ||
      port == "larp-more-better";
  }
  Panel PaginaMods() {
    var p = new Panel();
    p.BackColor = Tema.Fundo;
    TituloPagina(p, "Mods",
      "Seus mods, atualizador dos conhecidos e catálogo de sites.");
    // tres vistas: Meus mods | Atualizador | Catalogo de sites
    var vistaMeus = new Panel();
    var vistaAtualizador = new Panel();
    var vistaCatalogo = new Panel();
    Panel[] vistas = { vistaMeus, vistaAtualizador, vistaCatalogo };
    string[] nomesVistas = { "Meus mods", "Atualizador", "Catálogo de sites" };
    var botoesVista = new BotaoPilula[3];
    for (int i = 0; i < 3; i++) {
      int indice = i;
      var b = new BotaoPilula();
      b.Text = nomesVistas[i];
      b.CorFundo = Tema.Roxo;
      b.Apagado = i != 0;
      b.Size = new Size(i == 2 ? 250 : 210, 44);
      b.Location = new Point(36 + i * 226 + (i == 2 ? 16 : 0), 104);
      b.Name = "botaoVistaMods" + i;
      b.Click += (s, e) => {
        for (int j = 0; j < 3; j++) {
          vistas[j].Visible = j == indice;
          botoesVista[j].Apagado = j != indice;
          botoesVista[j].Invalidate();
        }
        if (indice == 1 && !modsVerificados && !modsOcupado)
          VerificarModsClique();
        if (indice == 2 && !catalogoCarregado) {
          catalogoCarregado = true;
          CarregarListaCatalogo();
        }
      };
      p.Controls.Add(b);
      botoesVista[i] = b;
      vistas[i].Name = "vistaMods" + i;
      vistas[i].Location = new Point(36, 160);
      vistas[i].Size = new Size(972, 520);
      vistas[i].BackColor = Tema.Fundo;
      vistas[i].Visible = i == 0;
      p.Controls.Add(vistas[i]);
    }
    // ----- vista Meus mods (a de sempre) -----
    int y = 4;
    foreach (string port in Ativos()) {
      string nome = port;
      var item = new NavItem(nome);
      item.Size = new Size(210, 42);
      item.Location = new Point(0, y);
      item.BackColor = Tema.Fundo;
      item.Click += (s, e) => MostrarMods(nome);
      vistaMeus.Controls.Add(item);
      botoesPortMods[nome] = item;
      y += 48;
    }
    painelListaMods = new Panel();
    painelListaMods.Location = new Point(246, 0);
    painelListaMods.Size = new Size(726, 448);
    painelListaMods.BackColor = Tema.Cartao;
    painelListaMods.AutoScroll = true;
    vistaMeus.Controls.Add(painelListaMods);
    var adicionar = new BotaoPilula();
    adicionar.Name = "adicionarMod";
    adicionar.Text = "Adicionar mod (.dll/.asi)";
    adicionar.Size = new Size(300, 48);
    adicionar.Location = new Point(246, 460);
    adicionar.Click += (s, e) => AdicionarMod();
    vistaMeus.Controls.Add(adicionar);
    var abrirPasta = new BotaoPilula();
    abrirPasta.Name = "abrirPastaMods";
    abrirPasta.Text = "Abrir pasta de mods";
    abrirPasta.CorFundo = Color.FromArgb(36, 37, 44);
    abrirPasta.Size = new Size(260, 48);
    abrirPasta.Location = new Point(562, 460);
    abrirPasta.Click += (s, e) => {
      string pasta = PastaMods(portModsAtual);
      Directory.CreateDirectory(pasta);
      Abrir("explorer.exe", pasta, "\"" + pasta + "\"");
    };
    vistaMeus.Controls.Add(abrirPasta);
    // ----- vista Atualizador -----
    var verificarMods = new BotaoPilula();
    verificarMods.Name = "verificarMods";
    verificarMods.Text = "Verificar atualizações de mods";
    verificarMods.Size = new Size(330, 48);
    verificarMods.Location = new Point(0, 0);
    verificarMods.Click += (s, e) => VerificarModsClique();
    vistaAtualizador.Controls.Add(verificarMods);
    var atualizarTodosMods = new BotaoPilula();
    atualizarTodosMods.Name = "atualizarTodosMods";
    atualizarTodosMods.Text = "Atualizar todos os mods";
    atualizarTodosMods.CorFundo = Tema.Roxo;
    atualizarTodosMods.Size = new Size(300, 48);
    atualizarTodosMods.Location = new Point(346, 0);
    atualizarTodosMods.Click += (s, e) => AtualizarTodosModsClique();
    vistaAtualizador.Controls.Add(atualizarTodosMods);
    rotuloModsResumo = Rotulo(vistaAtualizador,
      "Clique em Verificar para conferir as fontes oficiais.",
      662, 14, 10, true, Tema.Dourado);
    rotuloModsResumo.Name = "fixoResumoMods";
    int ym = 64;
    foreach (var mod in ModsConhecidos) {
      var copia = mod;
      var linha = new Panel();
      linha.Name = "linhaAtualizadorMod";
      linha.Location = new Point(0, ym);
      linha.Size = new Size(972, 88);
      linha.BackColor = Tema.Cartao;
      vistaAtualizador.Controls.Add(linha);
      Rotulo(linha, mod.Nome, 20, 8, 13, true, Tema.Texto).Name =
        "fixoNomeModConhecido";
      Rotulo(linha, mod.Descricao, 20, 36, 9.5f, false, Tema.Suave).Name =
        "fixoDescModConhecido";
      rotuloMod[mod.Id] = Rotulo(linha, TextoStatusMod(mod),
        20, 58, 9.5f, true, Tema.Dourado);
      rotuloMod[mod.Id].Name = "fixoStatusModConhecido";
      var botao = new BotaoPilula();
      botao.Text = "Atualizar";
      botao.CorFundo = Tema.Roxo;
      botao.Apagado = true;
      botao.Size = new Size(180, 46);
      botao.Location = new Point(768, 21);
      botao.Click += (s, e) => AtualizarModClique(copia);
      linha.Controls.Add(botao);
      botaoMod[mod.Id] = botao;
      ym += 98;
    }
    Rotulo(vistaAtualizador,
      "Mod fora dessa lista não tem atualização automática (sem fonte oficial verificável aqui). " +
      "Atualizar preserva ligado/desligado em cada port e nunca rebaixa versão.",
      0, ym + 6, 9.5f, false, Tema.Suave).Name = "fixoNotaAtualizador";
    // ----- vista Catalogo de sites -----
    Rotulo(vistaCatalogo, "Sites famosos de mods de GTA 6",
      0, 0, 13, true, Tema.Texto).Name = "fixoTituloSites";
    int ys = 34;
    foreach (string[] site in SitesMods) {
      string[] copia = site;
      var linha = new Panel();
      linha.Name = "linhaSiteMod";
      linha.Location = new Point(0, ys);
      linha.Size = new Size(430, 56);
      linha.BackColor = Tema.Cartao;
      vistaCatalogo.Controls.Add(linha);
      Rotulo(linha, copia[0], 14, 4, 11, true, Tema.Texto).Name =
        "fixoNomeSite";
      var descSite = Rotulo(linha, copia[1], 14, 30, 8.5f, false,
        Tema.Suave);
      descSite.Name = "fixoDescSite";
      descSite.AutoEllipsis = true;
      var abrirSite = new BotaoPilula();
      abrirSite.Text = "Abrir site";
      abrirSite.CorFundo = Color.FromArgb(36, 37, 44);
      abrirSite.Size = new Size(104, 38);
      abrirSite.Location = new Point(312, 9);
      abrirSite.Click += (s, e) => AbrirUrl(copia[2]);
      linha.Controls.Add(abrirSite);
      ys += 62;
    }
    botaoOrdemRecentes = new BotaoPilula();
    botaoOrdemRecentes.Text = "Mais recentes";
    botaoOrdemRecentes.CorFundo = Tema.Roxo;
    botaoOrdemRecentes.Apagado = true;
    botaoOrdemRecentes.Size = new Size(190, 44);
    botaoOrdemRecentes.Location = new Point(446, 0);
    botaoOrdemRecentes.Click += (s, e) => AlternarOrdemCatalogo(false);
    vistaCatalogo.Controls.Add(botaoOrdemRecentes);
    botaoOrdemBaixados = new BotaoPilula();
    botaoOrdemBaixados.Text = "Mais baixados";
    botaoOrdemBaixados.CorFundo = Tema.Roxo;
    botaoOrdemBaixados.Size = new Size(190, 44);
    botaoOrdemBaixados.Location = new Point(648, 0);
    botaoOrdemBaixados.Click += (s, e) => AlternarOrdemCatalogo(true);
    vistaCatalogo.Controls.Add(botaoOrdemBaixados);
    rotuloCatalogoStatus = Rotulo(vistaCatalogo,
      "Lista do gtavimods.org (downloads reais do site).",
      446, 50, 9.5f, true, Tema.Dourado);
    rotuloCatalogoStatus.Name = "fixoStatusCatalogo";
    rotuloCatalogoStatus.AutoEllipsis = true;
    painelCatalogoLista = new Panel();
    painelCatalogoLista.Location = new Point(446, 78);
    painelCatalogoLista.Size = new Size(526, 442);
    painelCatalogoLista.BackColor = Tema.Cartao;
    painelCatalogoLista.AutoScroll = true;
    vistaCatalogo.Controls.Add(painelCatalogoLista);
    MostrarMods(Ativos()[0]);
    AtualizarRotulosMods();
    foreach (string arg in Environment.GetCommandLineArgs()) {
      if (!arg.StartsWith("--vista-mods=")) continue;
      int vista;
      if (int.TryParse(arg.Substring(13), out vista) && vista >= 0 && vista < 3) {
        for (int j = 0; j < 3; j++) {
          vistas[j].Visible = j == vista;
          botoesVista[j].Apagado = j != vista;
        }
        int vistaInicial = vista;
        Shown += (s, e) => {
          if (vistaInicial == 1 && !modsVerificados) VerificarModsClique();
          if (vistaInicial == 2 && !catalogoCarregado) {
            catalogoCarregado = true; CarregarListaCatalogo();
          }
        };
      }
    }
    return p;
  }
  void MostrarMods(string port) {
    portModsAtual = port;
    foreach (var kv in botoesPortMods) { kv.Value.Ativo = kv.Key == port; kv.Value.Invalidate(); }
    painelListaMods.Controls.Clear();
    if (!PortTemMods(port)) {
      Rotulo(painelListaMods, "Este port não tem loader de mods documentado.", 28, 28, 13, true, Tema.Texto);
      Rotulo(painelListaMods, "Mods .dll/.asi não são carregados por ele, então não há o que ligar ou desligar aqui.",
        28, 64, 10.5f, false, Tema.Suave);
      return;
    }
    string pasta = PastaMods(port);
    var arquivos = new List<string>();
    if (Directory.Exists(pasta)) {
      foreach (string f in Directory.GetFiles(pasta)) {
        string nome = Path.GetFileName(f).ToLower();
        if (nome.EndsWith(".dll") || nome.EndsWith(".asi") ||
            nome.EndsWith(".dll.off") || nome.EndsWith(".asi.off"))
          arquivos.Add(f);
      }
    }
    arquivos.Sort();
    if (port == "Darner")
      Rotulo(painelListaMods, "Darner só carrega mods com a variável DARNER_MODS=1 (pasta no LOCALAPPDATA).",
        28, 8, 9.5f, false, Tema.Dourado);
    if (arquivos.Count == 0) {
      Rotulo(painelListaMods, "Nenhum mod instalado neste port ainda.", 28, 28, 12, true, Tema.Texto);
      Rotulo(painelListaMods, "Use o botão Adicionar mod para copiar um .dll ou .asi para cá.",
        28, 62, 10.5f, false, Tema.Suave);
      return;
    }
    int y = 18;
    foreach (string arquivo in arquivos) {
      string caminho = arquivo;
      string nomeArquivo = Path.GetFileName(arquivo);
      bool ligado = !nomeArquivo.ToLower().EndsWith(".off");
      var linha = new Panel();
      linha.Location = new Point(18, y);
      linha.Size = new Size(668, 56);
      linha.BackColor = Color.FromArgb(20, 20, 27);
      painelListaMods.Controls.Add(linha);
      Rotulo(linha, nomeArquivo, 18, 8, 11.5f, true, Tema.Texto);
      var status = Rotulo(linha, ligado ? "ligado" : "desligado", 18, 32, 9.5f, true,
        ligado ? Color.FromArgb(63, 214, 184) : Tema.Suave);
      var alternar = new BotaoPilula();
      alternar.Text = ligado ? "Desligar" : "Ligar";
      alternar.CorFundo = ligado ? Color.FromArgb(60, 60, 74) : Tema.Roxo;
      alternar.Size = new Size(120, 40);
      alternar.Location = new Point(396, 8);
      alternar.Click += (s, e) => AlternarMod(caminho);
      linha.Controls.Add(alternar);
      var remover = new BotaoPilula();
      remover.Text = "Remover";
      remover.CorFundo = Color.FromArgb(120, 32, 42);
      remover.Size = new Size(120, 40);
      remover.Location = new Point(528, 8);
      remover.Click += (s, e) => RemoverMod(caminho);
      linha.Controls.Add(remover);
      y += 66;
    }
    AplicarEscala();
  }
  bool BloqueadoJogoAberto() {
    if (!Util.JogoAberto()) return false;
    MessageBox.Show("O jogo esta aberto. Feche o jogo antes de mexer nos mods.", "GTA 6 - Ports");
    return true;
  }
  void AlternarMod(string caminho) {
    if (BloqueadoJogoAberto()) return;
    try {
      string novo = caminho.ToLower().EndsWith(".off")
        ? caminho.Substring(0, caminho.Length - 4) : caminho + ".off";
      File.Move(caminho, novo);
      Log("Mods: " + Path.GetFileName(novo) + " (" + portModsAtual + ")");
      MostrarMods(portModsAtual);
    } catch (Exception ex) {
      MessageBox.Show("Nao consegui alternar o mod: " + ex.Message, "GTA 6 - Ports");
    }
  }
  void RemoverMod(string caminho) {
    if (BloqueadoJogoAberto()) return;
    var resposta = MessageBox.Show("Remover o mod " + Path.GetFileName(caminho) +
      " do " + portModsAtual + "?\r\nEle sera apagado da pasta de mods.",
      "GTA 6 - Ports", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
    if (resposta != DialogResult.Yes) return;
    try {
      File.Delete(caminho);
      Log("Mods: removido " + Path.GetFileName(caminho) + " (" + portModsAtual + ")");
      MostrarMods(portModsAtual);
    } catch (Exception ex) {
      MessageBox.Show("Nao consegui remover: " + ex.Message, "GTA 6 - Ports");
    }
  }
  void AdicionarMod() {
    if (BloqueadoJogoAberto()) return;
    if (!PortTemMods(portModsAtual)) {
      MessageBox.Show("Este port nao tem loader de mods documentado.", "GTA 6 - Ports");
      return;
    }
    using (var dialogo = new OpenFileDialog()) {
      dialogo.Filter = "Mods (*.dll;*.asi)|*.dll;*.asi";
      dialogo.Title = "Escolha o mod para o " + portModsAtual;
      if (dialogo.ShowDialog() != DialogResult.OK) return;
      try {
        string pasta = PastaMods(portModsAtual);
        Directory.CreateDirectory(pasta);
        string destino = Path.Combine(pasta, Path.GetFileName(dialogo.FileName));
        File.Copy(dialogo.FileName, destino, true);
        Log("Mods: adicionado " + Path.GetFileName(destino) + " (" + portModsAtual + ")");
        MostrarMods(portModsAtual);
      } catch (Exception ex) {
        MessageBox.Show("Nao consegui adicionar: " + ex.Message, "GTA 6 - Ports");
      }
    }
  }

  // ---------- v1.3.3: atualizador de mods + catalogo de sites ----------
  // Pedido do Marcio (02/01/2027 15:50/15:51). Atualizador: so os mods
  // conhecidos, da fonte oficial do autor (GitHub), versao mais nova
  // incluindo prerelease, nunca rebaixa, hash quando publicado,
  // preserva ligado/desligado (.off) em cada port, nao mexe com o jogo
  // aberto e avisa quando cada um termina e quando termina tudo.
  // Catalogo: sites famosos de mods de GTA 6 com link p/ o navegador e
  // lista do gtavimods ordenavel (mais recentes x mais baixados, com
  // downloads reais da pagina publica). Nada do catalogo baixa sozinho.
  class ModConhecido {
    public string Id, Nome, Arquivo, Repo, Padrao, Tipo, Descricao;
  }
  static readonly ModConhecido[] ModsConhecidos = {
    new ModConhecido { Id = "logos", Nome = "Real Car Logos",
      Arquivo = "carswap.dll", Repo = "robin00795/gta6-real-car-logos",
      Padrao = @"^Vrais-Logos-Voitures-[\d.]+\.zip$", Tipo = "logos",
      Descricao = "Logos e nomes reais nos carros (instalador do autor, minutos por port)" },
    new ModConhecido { Id = "local", Nome = "Local-Interactive (conquistas/mapa)",
      Arquivo = "local_achievements.dll", Repo = "Kindeeer/Local-Interactive",
      Padrao = @"^local-interactive-[\d.]+\.zip$", Tipo = "zipdll",
      Descricao = "Conquistas, checklist 100% e mapa no F7" },
    new ModConhecido { Id = "exit", Nome = "Exit Game",
      Arquivo = "larp_exit_game.dll", Repo = "Geofferey/larp-exit-game",
      Padrao = @"^larp_exit_game\.dll$", Tipo = "dll",
      Descricao = "Botão Sair do jogo no menu de pausa" },
    new ModConhecido { Id = "swap", Nome = "Protagonist Swap",
      Arquivo = "protagonist-swap.dll", Repo = "Sweet-Victory/protagonist-swap-mod",
      Padrao = @"^protagonist-swap\.dll$", Tipo = "swap",
      Descricao = "Jogar como qualquer personagem (F5/Page Up)" },
  };
  Dictionary<string, string[]> infoMod = new Dictionary<string, string[]>();
  Dictionary<string, Label> rotuloMod = new Dictionary<string, Label>();
  Dictionary<string, BotaoPilula> botaoMod = new Dictionary<string, BotaoPilula>();
  bool modsOcupado = false, modsVerificados = false;
  Label rotuloModsResumo;

  // ports ativos onde o mod esta presente (ligado ou .off)
  List<string> PortsComMod(ModConhecido mod) {
    var lista = new List<string>();
    foreach (string port in Ativos()) {
      if (!PortTemMods(port)) continue;
      string pasta = PastaMods(port);
      if (File.Exists(Path.Combine(pasta, mod.Arquivo)) ||
          File.Exists(Path.Combine(pasta, mod.Arquivo + ".off")))
        lista.Add(port);
    }
    return lista;
  }
  string VersaoModRegistrada(ModConhecido mod) {
    return Config.ExtraDe("modver:" + mod.Id, "");
  }
  bool ModTemUpdate(ModConhecido mod) {
    string[] rel;
    if (!infoMod.TryGetValue(mod.Id, out rel) || rel[0] == "?") return false;
    string registrada = VersaoModRegistrada(mod);
    return registrada == "" || CompararVersao(rel[0], registrada) > 0;
  }
  string TextoStatusMod(ModConhecido mod) {
    var ports = PortsComMod(mod);
    if (ports.Count == 0) return "não instalado em nenhum port ativo";
    string registrada = VersaoModRegistrada(mod);
    string instalada = registrada == ""
      ? "versão instalada desconhecida (atualize pelo launcher p/ registrar)"
      : "instalada v" + registrada;
    string[] rel;
    string fonte = "fonte oficial: github.com/" + mod.Repo;
    if (!infoMod.TryGetValue(mod.Id, out rel))
      return instalada + " · em " + string.Join(", ", ports.ToArray()) +
        " · " + fonte;
    if (rel[0] == "?")
      return instalada + " · em " + string.Join(", ", ports.ToArray()) +
        " · fonte não respondeu agora";
    string nova = ModTemUpdate(mod)
      ? "⬆ v" + rel[0] + " disponível" : "✓ na versão mais nova (v" + rel[0] + ")";
    return instalada + " · " + nova + " · em " +
      string.Join(", ", ports.ToArray());
  }
  void AtualizarRotulosMods() {
    if (InvokeRequired) {
      if (IsHandleCreated) BeginInvoke(new Action(AtualizarRotulosMods));
      return;
    }
    if (!IsHandleCreated) return;
    int comUpdate = 0;
    foreach (var mod in ModsConhecidos) {
      Label rotulo;
      if (rotuloMod.TryGetValue(mod.Id, out rotulo))
        rotulo.Text = TextoStatusMod(mod);
      BotaoPilula botao;
      if (botaoMod.TryGetValue(mod.Id, out botao)) {
        bool presente = PortsComMod(mod).Count > 0;
        botao.Enabled = presente && !modsOcupado;
        botao.Apagado = !ModTemUpdate(mod);
        botao.Text = ModTemUpdate(mod) ? "ATUALIZAR" : "Atualizar";
        botao.Invalidate();
      }
      if (ModTemUpdate(mod) && PortsComMod(mod).Count > 0) comUpdate++;
    }
    if (rotuloModsResumo != null)
      rotuloModsResumo.Text = !modsVerificados
        ? "Clique em Verificar para conferir as fontes oficiais."
        : comUpdate == 0
          ? "✓ Todos os mods conhecidos estão na versão mais nova."
          : "⬆ " + comUpdate + " mod(s) com atualização disponível.";
  }
  // confere as 4 fontes oficiais (thread de fundo)
  void VerificarMods(bool avisar) {
    foreach (var mod in ModsConhecidos) {
      try {
        infoMod[mod.Id] = ReleaseGithub(mod.Repo, mod.Padrao);
        Log("Mods: " + mod.Nome + " mais nova na fonte oficial = v" +
          infoMod[mod.Id][0] + ".");
      } catch (Exception ex) {
        infoMod[mod.Id] = new[] { "?", "", "", "", "", "0" };
        Log("Mods: fonte do " + mod.Nome + " nao respondeu (" +
          MensagemAmigavel(ex) + ").");
      }
      AtualizarRotulosMods();
    }
    modsVerificados = true;
    AtualizarRotulosMods();
    if (avisar) {
      int n = 0;
      foreach (var mod in ModsConhecidos)
        if (ModTemUpdate(mod) && PortsComMod(mod).Count > 0) n++;
      Avisar("Verificação de mods pronta",
        n == 0 ? "Nenhum mod conhecido com atualização."
               : n + " mod(s) com atualização na aba Mods.");
    }
  }
  void VerificarModsClique() {
    if (modsOcupado) return;
    rotuloModsResumo.Text = "Verificando as fontes oficiais dos mods...";
    new Thread(() => VerificarMods(true)).Start();
  }
  static string UrlAssetRelease(string repo, string versao, string arquivo) {
    return "https://github.com/" + repo + "/releases/download/v" +
      versao + "/" + arquivo;
  }
  void BaixarArquivoMod(string url, string destino, string nome) {
    Log("Mods: baixando " + nome + " de " + url);
    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
    using (var wc = new Util.ClienteDownload()) {
      wc.Headers.Add("User-Agent", "GTA6-Ports-Launcher");
      wc.DownloadFile(url, destino);
    }
  }
  // hash: arquivo .sha256 da release ou SHA unico nas notas; sem hash
  // publicado, segue da fonte oficial avisando no log (nunca inventa)
  void ConferirHashMod(ModConhecido mod, string[] rel, string arquivo) {
    string esperado = "";
    if (rel[2] != "") {
      try { esperado = Util.BaixarTexto(rel[2]).ToLower(); } catch { }
    }
    if (esperado == "" && rel.Length > 4) {
      var achados = new List<string>();
      foreach (Match m in Regex.Matches(rel[4].ToLower(), @"\b[a-f0-9]{64}\b"))
        if (!achados.Contains(m.Value)) achados.Add(m.Value);
      if (achados.Count == 1) esperado = achados[0];
    }
    if (esperado == "") {
      Log("Mods: " + mod.Nome + " sem SHA-256 publicado conferivel; " +
        "download veio da fonte oficial, sem conferencia de hash.");
      return;
    }
    string calculado = Util.Sha256(arquivo);
    if (!esperado.Contains(calculado))
      throw new Exception("assinatura SHA-256 do " + mod.Nome +
        " nao bate; atualizacao cancelada por seguranca");
    Log("Mods: assinatura do " + mod.Nome + " confere.");
  }
  // copia a DLL nova p/ cada port preservando ligado/desligado
  int InstalarDllNosPorts(ModConhecido mod, string dllNova, List<string> ports) {
    int ok = 0;
    foreach (string port in ports) {
      string pasta = PastaMods(port);
      string ligada = Path.Combine(pasta, mod.Arquivo);
      string desligada = ligada + ".off";
      bool estavaDesligado = !File.Exists(ligada) && File.Exists(desligada);
      File.Copy(dllNova, estavaDesligado ? desligada : ligada, true);
      Log("Mods: " + mod.Nome + " atualizado no " + port +
        (estavaDesligado ? " (segue desligado)" : "") + ".");
      ok++;
    }
    return ok;
  }
  void EsvaziarDstorage(string pasta) {
    try {
      if (!Directory.Exists(pasta)) return;
      foreach (string f in Directory.GetFiles(pasta, "*",
          SearchOption.AllDirectories))
        try { File.Delete(f); } catch { }
      Log("Mods: cache dstorage esvaziado (" + pasta + ").");
    } catch { }
  }
  // Real Car Logos: o instalador oficial constroi os patches a partir
  // do jogo, port a port. Alimenta as respostas (pasta do jogo, pasta
  // mods) pela entrada padrao; se ele pedir outra coisa, o log mostra.
  bool InstalarLogosNoPort(string pastaInstalador, string port, ModConhecido mod) {
    string pastaMods = PastaMods(port);
    string ligada = Path.Combine(pastaMods, mod.Arquivo);
    bool estavaDesligado = !File.Exists(ligada) && File.Exists(ligada + ".off");
    DateTime antes = File.Exists(ligada) ? File.GetLastWriteTime(ligada)
      : DateTime.MinValue;
    string bat = null;
    foreach (string cand in Directory.GetFiles(pastaInstalador, "*.bat",
        SearchOption.AllDirectories)) {
      string nomeBat = Path.GetFileName(cand).ToLower();
      if (nomeBat.Contains("install") && !nomeBat.Contains("uninstall")) {
        bat = cand; break;
      }
    }
    if (bat == null) throw new Exception("Install.bat nao encontrado no pacote");
    Log("Mods: Real Car Logos no " + port + " pelo instalador oficial " +
      "(pode levar minutos)...");
    var psi = new ProcessStartInfo("cmd.exe", "/c \"" + bat + "\"");
    psi.WorkingDirectory = Path.GetDirectoryName(bat);
    psi.UseShellExecute = false;
    psi.CreateNoWindow = true;
    psi.RedirectStandardInput = true;
    psi.RedirectStandardOutput = true;
    psi.RedirectStandardError = true;
    using (var processo = Process.Start(psi)) {
      var saida = new StringBuilder();
      processo.OutputDataReceived += (s, e) => {
        if (e.Data != null) lock (saida) saida.AppendLine(e.Data);
      };
      processo.ErrorDataReceived += (s, e) => {
        if (e.Data != null) lock (saida) saida.AppendLine(e.Data);
      };
      processo.BeginOutputReadLine();
      processo.BeginErrorReadLine();
      processo.StandardInput.WriteLine(Caminhos.JogoDir);
      processo.StandardInput.WriteLine(pastaMods);
      processo.StandardInput.Flush();
      if (!processo.WaitForExit(20 * 60 * 1000)) {
        try { processo.Kill(); } catch { }
        throw new Exception("instalador do Real Car Logos travou no " +
          port + " (20 min) e foi encerrado");
      }
      string textoSaida;
      lock (saida) textoSaida = saida.ToString();
      string[] linhas = textoSaida.Split('\n');
      for (int i = Math.Max(0, linhas.Length - 6); i < linhas.Length; i++)
        if (linhas[i].Trim() != "") Log("Mods: [logos " + port + "] " +
          linhas[i].Trim());
    }
    bool instalou = File.Exists(ligada) &&
      File.GetLastWriteTime(ligada) > antes;
    if (instalou && estavaDesligado) {
      // preserva desligado: a DLL nova vira .off
      if (File.Exists(ligada + ".off")) File.Delete(ligada + ".off");
      File.Move(ligada, ligada + ".off");
      Log("Mods: Real Car Logos no " + port + " segue desligado (.off).");
    }
    if (port == "Suspect") {
      string cacheTxt = Path.Combine(Config.Pastas["Suspect"],
        "cache-folder.txt");
      if (File.Exists(cacheTxt))
        EsvaziarDstorage(Path.Combine(
          File.ReadAllText(cacheTxt).Trim(), "dstorage"));
    }
    if (port == "larp-more-better")
      EsvaziarDstorage(Path.Combine(Config.Pastas[port], "dstorage"));
    return instalou;
  }
  // atualiza UM mod em todos os ports onde ele esta (thread de fundo);
  // devolve resumo; lanca excecao com o motivo se falhar
  string AtualizarMod(ModConhecido mod) {
    if (Util.JogoAberto())
      throw new Exception("o jogo esta aberto; feche o jogo antes");
    string[] rel;
    if (!infoMod.TryGetValue(mod.Id, out rel) || rel[0] == "?")
      rel = infoMod[mod.Id] = ReleaseGithub(mod.Repo, mod.Padrao);
    string registrada = VersaoModRegistrada(mod);
    if (registrada != "" && CompararVersao(rel[0], registrada) <= 0)
      return mod.Nome + " já está na v" + registrada +
        " (a mais nova); nada rebaixado.";
    var ports = PortsComMod(mod);
    if (ports.Count == 0)
      return mod.Nome + " não está instalado em nenhum port ativo.";
    long tamanho = 0;
    if (rel.Length > 5) long.TryParse(rel[5], out tamanho);
    long livre = Util.EspacoLivre(Caminhos.JogoDir);
    if (tamanho > 0 && livre >= 0 && livre < tamanho * 2 + 512L * 1048576L)
      throw new Exception("sem espaço em disco para baixar o " + mod.Nome);
    string temp = Path.Combine(Path.GetTempPath(),
      "gta6-mod-" + mod.Id + "-" + rel[0]);
    if (Directory.Exists(temp)) Directory.Delete(temp, true);
    Directory.CreateDirectory(temp);
    try {
      string pacote = Path.Combine(temp, Path.GetFileName(
        new Uri(rel[1]).AbsolutePath));
      BaixarArquivoMod(rel[1], pacote, mod.Nome + " v" + rel[0]);
      ConferirHashMod(mod, rel, pacote);
      int ok = 0;
      if (mod.Tipo == "dll" || mod.Tipo == "swap") {
        ok = InstalarDllNosPorts(mod, pacote, ports);
        if (mod.Tipo == "swap") {
          // 4.0+: a voz da Vicki saiu da DLL p/ o pacote voices; se a
          // DLL antiga era a grande (voz dentro) e nao ha pack, baixa
          foreach (string port in ports) {
            string pastaVozes = Path.Combine(PastaMods(port), "voices");
            bool temPack = Directory.Exists(pastaVozes) &&
              Directory.GetFiles(pastaVozes, "*.pack").Length > 0;
            if (!temPack && new FileInfo(pacote).Length < 10L * 1048576L) {
              Directory.CreateDirectory(pastaVozes);
              BaixarArquivoMod(UrlAssetRelease(mod.Repo, rel[0],
                "vicki.pack"), Path.Combine(pastaVozes, "vicki.pack"),
                "voz da Vicki (vicki.pack) p/ " + port);
              Log("Mods: voz da Vicki instalada no " + port + ".");
            }
          }
        }
      } else if (mod.Tipo == "zipdll") {
        string dllNova = null;
        using (var zip = ZipFile.OpenRead(pacote))
          foreach (var entrada in zip.Entries)
            if (Path.GetFileName(entrada.FullName).ToLower() ==
                mod.Arquivo.ToLower()) {
              dllNova = Path.Combine(temp, mod.Arquivo);
              entrada.ExtractToFile(dllNova, true);
            }
        if (dllNova == null)
          throw new Exception(mod.Arquivo + " nao veio no pacote oficial");
        ok = InstalarDllNosPorts(mod, dllNova, ports);
        // pacote de fotos: so onde ja existe (ele nao quis o pak)
        var comPak = new List<string>();
        foreach (string port in ports)
          if (File.Exists(Path.Combine(PastaMods(port),
              "local_achievements.pak"))) comPak.Add(port);
        if (comPak.Count > 0) {
          string pak = Path.Combine(temp, "local_achievements.pak");
          BaixarArquivoMod(UrlAssetRelease(mod.Repo, rel[0],
            "local_achievements.pak"), pak, "pacote de fotos");
          foreach (string port in comPak)
            File.Copy(pak, Path.Combine(PastaMods(port),
              "local_achievements.pak"), true);
          Log("Mods: pacote de fotos atualizado em " +
            string.Join(", ", comPak.ToArray()) + ".");
        }
      } else if (mod.Tipo == "logos") {
        string extraido = Path.Combine(temp, "extraido");
        ZipFile.ExtractToDirectory(pacote, extraido);
        foreach (string port in ports) {
          if (Util.JogoAberto())
            throw new Exception("o jogo abriu no meio; parei no " + port);
          if (InstalarLogosNoPort(extraido, port, mod)) ok++;
          else Log("Mods: instalador nao confirmou o Real Car Logos no " +
            port + " (DLL nao mudou).");
          Avisar("Real Car Logos no " + port,
            ok + " de " + ports.Count + " ports prontos.");
        }
        if (ok < ports.Count)
          throw new Exception("Real Car Logos entrou em " + ok + " de " +
            ports.Count + " ports; veja o log e tente de novo");
      }
      Config.Extra["modver:" + mod.Id] = rel[0];
      try { Config.Salvar(); } catch { }
      return mod.Nome + " atualizado para v" + rel[0] + " em " + ok +
        " port(s): " + string.Join(", ", ports.ToArray()) + ".";
    } finally {
      try { Directory.Delete(temp, true); } catch { }
    }
  }
  void AtualizarModClique(ModConhecido mod) {
    if (modsOcupado) return;
    if (BloqueadoJogoAberto()) return;
    modsOcupado = true; AtualizarRotulosMods();
    new Thread(() => {
      try {
        if (!modsVerificados) VerificarMods(false);
        string resumo = AtualizarMod(mod);
        Log("Mods: " + resumo);
        Avisar(mod.Nome, resumo);
      } catch (Exception ex) {
        Log("Mods: ERRO atualizando " + mod.Nome + " - " +
          MensagemAmigavel(ex));
        Avisar(mod.Nome + " falhou", MensagemAmigavel(ex));
      } finally {
        modsOcupado = false;
        AtualizarRotulosMods();
        if (IsHandleCreated) BeginInvoke(new Action(() =>
          MostrarMods(portModsAtual)));
      }
    }).Start();
  }
  void AtualizarTodosModsClique() {
    if (modsOcupado) return;
    if (BloqueadoJogoAberto()) return;
    modsOcupado = true; AtualizarRotulosMods();
    new Thread(() => {
      var resumos = new List<string>();
      try {
        VerificarMods(false);
        var fila = new List<ModConhecido>();
        foreach (var mod in ModsConhecidos)
          if (ModTemUpdate(mod) && PortsComMod(mod).Count > 0) fila.Add(mod);
        if (fila.Count == 0) {
          Avisar("Mods", "Todos os mods conhecidos já estão na " +
            "versão mais nova.");
          return;
        }
        int prontos = 0;
        foreach (var mod in fila) {
          try {
            string resumo = AtualizarMod(mod);
            resumos.Add("✓ " + resumo);
            prontos++;
            Avisar(mod.Nome + " pronto",
              prontos + " de " + fila.Count + " mods prontos.");
          } catch (Exception ex) {
            resumos.Add("✗ " + mod.Nome + ": " + MensagemAmigavel(ex));
            Avisar(mod.Nome + " falhou", MensagemAmigavel(ex));
          }
          AtualizarRotulosMods();
        }
        Avisar("Atualizar todos os mods terminou",
          prontos + " de " + fila.Count + " prontos.");
        if (IsHandleCreated) BeginInvoke(new Action(() =>
          MessageBox.Show(string.Join("\r\n", resumos.ToArray()),
            "Atualizar todos os mods")));
      } finally {
        modsOcupado = false;
        AtualizarRotulosMods();
        if (IsHandleCreated) BeginInvoke(new Action(() =>
          MostrarMods(portModsAtual)));
      }
    }).Start();
  }

  // ----- catalogo de sites de mods -----
  static readonly string[][] SitesMods = {
    new[] { "gtavimods.org", "Catálogo grande dos ports (1.400+ mods), com downloads e ordenação",
      "https://gtavimods.org/en/mods?sort=downloads" },
    new[] { "LibertyCity", "Arquivo clássico da série, seção GTA 6 com 1.100+ arquivos",
      "https://libertycity.net/files/gta-6/" },
    new[] { "PortWatch — Mods", "Mods revisados, link direto p/ o GitHub do autor",
      "https://portwatch-vi.xyz/mods/" },
    new[] { "GitHub dos autores", "Fonte oficial da maioria dos mods (releases do autor)",
      "https://github.com/search?q=gta6+mod&type=repositories" },
    new[] { "ViceMods6", "Gerenciador e catálogo .vmod p/ os ports",
      "https://vicemods6.com" },
    new[] { "GTA VIKI", "Lista de mods com novidades da semana",
      "https://gtaviki.com/mods/latest" },
    new[] { "LeonidaMods", "Guias de instalação e catálogo",
      "https://gta6-leonidamods.com" },
    new[] { "Nexus Mods (GTA 6)", "Hub oficial aberto, mas ainda sem mods (espera o PC oficial)",
      "https://next.nexusmods.com/games/gta6" },
  };
  Panel painelCatalogoLista;
  bool catalogoBaixados = true, catalogoCarregado = false;
  // v1.3.5: cards com capa; cache de imagens por URL
  Dictionary<string, Image> cacheCapasMods =
    new Dictionary<string, Image>();
  BotaoPilula botaoOrdemRecentes, botaoOrdemBaixados;
  Label rotuloCatalogoStatus;
  void AbrirUrl(string url) {
    try { Process.Start(url); Log("Catalogo: abrindo " + url); }
    catch (Exception ex) {
      MessageBox.Show("Nao consegui abrir o navegador: " + ex.Message,
        "GTA 6 - Ports");
    }
  }
  // lista publica do gtavimods: nome, descricao, downloads reais e link.
  // Ordenacao e do proprio site (sort=new / sort=downloads).
  static List<string[]> BuscarCatalogoGtaviMods(bool baixados) {
    string url = "https://gtavimods.org/en/mods?sort=" +
      (baixados ? "downloads" : "new");
    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
    var pedido = (HttpWebRequest)WebRequest.Create(url);
    pedido.UserAgent = "Mozilla/5.0 GTA6-Ports-Launcher";
    pedido.Timeout = 25000;
    pedido.ReadWriteTimeout = 25000;
    string html;
    using (var resposta = (HttpWebResponse)pedido.GetResponse())
    using (var leitor = new StreamReader(resposta.GetResponseStream(),
        Encoding.UTF8))
      html = leitor.ReadToEnd();
    var lista = new List<string[]>();
    var vistos = new List<string>();
    // v1.3.5: leitura em blocos por data-mod (regex unica no HTML
    // inteiro travava com o grupo da capa). Cada bloco = um card.
    string[] blocos = Regex.Split(html, "data-mod=\"");
    for (int bi = 1; bi < blocos.Length && lista.Count < 30; bi++) {
      string bloco = blocos[bi];
      if (bloco.Length > 12000) bloco = bloco.Substring(0, 12000);
      var mSlug = Regex.Match(bloco, "^([^\"]+)\"");
      var mNome = Regex.Match(bloco, "<h3>(.*?)</h3>",
        RegexOptions.Singleline);
      var mDesc = Regex.Match(bloco,
        "<p class=\"card-sum\">(.*?)</p>", RegexOptions.Singleline);
      var mDownloads = Regex.Match(bloco, "Downloads:</span>([\\d,]+)");
      if (!mSlug.Success || !mNome.Success || !mDownloads.Success)
        continue;
      string slug = mSlug.Groups[1].Value;
      if (vistos.Contains(slug)) continue;
      vistos.Add(slug);
      string nome = LimparHtml(mNome.Groups[1].Value);
      string desc = mDesc.Success ? LimparHtml(mDesc.Groups[1].Value) : "";
      // capa do card: primeira imagem do bloco (img src/data-src ou
      // background-image), resolvida p/ URL absoluta
      string capa = "";
      var mi = Regex.Match(bloco,
        "<img[^>]+(?:src|data-src)=\"([^\"]+)\"", RegexOptions.IgnoreCase);
      if (!mi.Success)
        mi = Regex.Match(bloco,
          "background-image:\\s*url\\(['\"]?([^)'\"]+)",
          RegexOptions.IgnoreCase);
      if (mi.Success) {
        capa = mi.Groups[1].Value.Replace("&amp;", "&");
        if (capa.StartsWith("//")) capa = "https:" + capa;
        else if (capa.StartsWith("/")) capa = "https://gtavimods.org" + capa;
        else if (!capa.StartsWith("http"))
          capa = "https://gtavimods.org/" + capa.TrimStart('/');
      }
      lista.Add(new[] { nome, desc, mDownloads.Groups[1].Value,
        "https://gtavimods.org/en/mods/" + slug, capa });
    }
    return lista;
  }
  static string LimparHtml(string txt) {
    txt = Regex.Replace(txt ?? "", "<[^>]+>", " ");
    txt = txt.Replace("&amp;", "&").Replace("&quot;", "\"")
      .Replace("&#39;", "'").Replace("&#x27;", "'")
      .Replace("&rsquo;", "'").Replace("&lsquo;", "'")
      .Replace("&rdquo;", "\"").Replace("&ldquo;", "\"")
      .Replace("&hellip;", "…").Replace("&nbsp;", " ");
    txt = Regex.Replace(txt, "&#(\\d+);", mm => {
      int codigo;
      return int.TryParse(mm.Groups[1].Value, out codigo)
        ? ((char)codigo).ToString() : " ";
    });
    return Regex.Replace(txt, @"\s+", " ").Trim();
  }
  void CarregarListaCatalogo() {
    if (rotuloCatalogoStatus != null)
      rotuloCatalogoStatus.Text = "Buscando no gtavimods.org (" +
        (catalogoBaixados ? "mais baixados" : "mais recentes") + ")...";
    bool baixados = catalogoBaixados;
    new Thread(() => {
      try {
        var lista = BuscarCatalogoGtaviMods(baixados);
        if (IsHandleCreated) BeginInvoke(new Action(() =>
          MostrarCatalogoMods(lista, baixados)));
      } catch (Exception ex) {
        Log("Catalogo: gtavimods nao respondeu (" +
          MensagemAmigavel(ex) + ").");
        if (IsHandleCreated) BeginInvoke(new Action(() => {
          if (rotuloCatalogoStatus != null)
            rotuloCatalogoStatus.Text =
              "gtavimods.org não respondeu agora; os sites ao lado abrem no navegador.";
        }));
      }
    }).Start();
  }
  void MostrarCatalogoMods(List<string[]> lista, bool baixados) {
    if (painelCatalogoLista == null) return;
    painelCatalogoLista.Controls.Clear();
    if (rotuloCatalogoStatus != null)
      rotuloCatalogoStatus.Text = "gtavimods.org · " +
        (baixados ? "mais baixados" : "mais recentes") + " · " +
        lista.Count + " mods (downloads reais do site; clique abre a página)";
    foreach (string[] item in lista) {
      string[] copia = item;
      // card igual aos sites de mods: capa em cima, titulo, descricao
      // abaixo, downloads e botao Abrir. Clique no card abre a pagina.
      var card = new Panel();
      card.Name = "cardCatalogoMod";
      card.Tag = copia;
      card.BackColor = Color.FromArgb(20, 20, 27);
      card.Cursor = Cursors.Hand;
      card.Click += (s2, e2) => AbrirUrl(copia[3]);
      painelCatalogoLista.Controls.Add(card);
      var capa = new PictureBox();
      capa.Name = "capaCardMod";
      capa.BackColor = Color.FromArgb(38, 28, 58);
      capa.SizeMode = PictureBoxSizeMode.Zoom;
      capa.Cursor = Cursors.Hand;
      capa.Click += (s2, e2) => AbrirUrl(copia[3]);
      // sem capa no site: fundo roxo com as iniciais do mod
      capa.Paint += (s2, e2) => {
        if (capa.Image != null) return;
        string nome = copia[0] ?? "?";
        string iniciais = nome.Length > 0 ? nome.Substring(0, 1) : "?";
        int espaco = nome.IndexOf(' ');
        if (espaco > 0 && espaco + 1 < nome.Length)
          iniciais += nome.Substring(espaco + 1, 1);
        using (var fonte = new Font("Segoe UI", 34, FontStyle.Bold))
        using (var pincel = new SolidBrush(Color.FromArgb(190, 160, 255)))
          e2.Graphics.DrawString(iniciais.ToUpper(), fonte, pincel,
            new RectangleF(0, 0, capa.Width, capa.Height),
            new StringFormat {
              Alignment = StringAlignment.Center,
              LineAlignment = StringAlignment.Center });
      };
      card.Controls.Add(capa);
      var titulo = Rotulo(card, copia[0], 14, 0, 12, true, Tema.Texto);
      titulo.Name = "fixoTituloCardMod";
      titulo.AutoEllipsis = true;
      titulo.Cursor = Cursors.Hand;
      titulo.Click += (s2, e2) => AbrirUrl(copia[3]);
      var desc = Rotulo(card, copia[1], 14, 0, 9.5f, false, Tema.Suave);
      desc.Name = "fixoDescCardMod";
      desc.AutoEllipsis = true;
      desc.Cursor = Cursors.Hand;
      desc.Click += (s2, e2) => AbrirUrl(copia[3]);
      var downloads = Rotulo(card, "⬇ " + copia[2] + " downloads",
        14, 0, 9.5f, true, Tema.Dourado);
      downloads.Name = "fixoDownloadsCardMod";
      var abrir = new BotaoPilula();
      abrir.Name = "abrirCardMod";
      abrir.Text = "Abrir";
      abrir.CorFundo = Tema.Roxo;
      abrir.Size = new Size(96, 38);
      abrir.Click += (s2, e2) => AbrirUrl(copia[3]);
      card.Controls.Add(abrir);
      if (copia.Length > 4 && copia[4] != "")
        CarregarCapaMod(capa, copia[4]);
    }
    AplicarEscala();
  }
  // baixa a capa em segundo plano e guarda em cache por URL
  void CarregarCapaMod(PictureBox capa, string url) {
    Image pronta;
    lock (cacheCapasMods)
      if (cacheCapasMods.TryGetValue(url, out pronta)) {
        capa.Image = pronta;
        return;
      }
    new Thread(() => {
      try {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
        var pedido = (HttpWebRequest)WebRequest.Create(url);
        pedido.UserAgent = "Mozilla/5.0 GTA6-Ports-Launcher";
        pedido.Timeout = 20000;
        using (var resposta = (HttpWebResponse)pedido.GetResponse())
        using (var fluxo = resposta.GetResponseStream())
        using (var ms = new MemoryStream()) {
          fluxo.CopyTo(ms);
          ms.Position = 0;
          using (var img = Image.FromStream(ms)) {
            var copiaImg = new Bitmap(img);
            lock (cacheCapasMods) cacheCapasMods[url] = copiaImg;
            if (IsHandleCreated) BeginInvoke(new Action(() => {
              if (!capa.IsDisposed) { capa.Image = copiaImg; capa.Invalidate(); }
            }));
          }
        }
      } catch { /* sem capa: fica o fundo com iniciais */ }
    }).Start();
  }
  // grade de cards ocupando a largura do painel: mais colunas no
  // ultrawide maximizado, menos na janela menor, rolagem vertical.
  void LayoutCatalogoCards() {
    if (painelCatalogoLista == null) return;
    var cards = FilhosNomeRec(painelCatalogoLista, "cardCatalogoMod");
    if (cards.Count == 0) return;
    int largura = painelCatalogoLista.ClientSize.Width;
    if (largura < 200) return;
    int gap = 16;
    int cols = largura >= 2150 ? 5 : largura >= 1650 ? 4
      : largura >= 1120 ? 3 : largura >= 700 ? 2 : 1;
    int cardW = (largura - 20 - (cols - 1) * gap) / cols;
    int capaH = Limitar(cardW * 9 / 16, 130, 270);
    int cardH = capaH + 158;
    for (int i = 0; i < cards.Count; i++) {
      var card = cards[i];
      int col = i % cols, lin = i / cols;
      card.Bounds = new Rectangle(10 + col * (cardW + gap),
        10 + lin * (cardH + gap), cardW, cardH);
      var capa = FilhoNome(card, "capaCardMod");
      if (capa != null) capa.Bounds = new Rectangle(0, 0, cardW, capaH);
      var titulo = FilhoNome(card, "fixoTituloCardMod");
      if (titulo != null)
        titulo.Bounds = new Rectangle(16, capaH + 10, cardW - 28, 30);
      var desc = FilhoNome(card, "fixoDescCardMod");
      if (desc != null)
        desc.Bounds = new Rectangle(16, capaH + 44, cardW - 28, 60);
      var downloads = FilhoNome(card, "fixoDownloadsCardMod");
      if (downloads != null)
        downloads.Bounds = new Rectangle(16, cardH - 40, cardW - 140, 28);
      var abrir = FilhoNome(card, "abrirCardMod");
      if (abrir != null)
        abrir.Bounds = new Rectangle(cardW - 112, cardH - 50, 96, 38);
    }
    int linhas = (cards.Count + cols - 1) / cols;
    painelCatalogoLista.AutoScrollMinSize =
      new Size(0, 20 + linhas * cardH + (linhas - 1) * gap);
  }
  void AlternarOrdemCatalogo(bool baixados) {
    catalogoBaixados = baixados;
    if (botaoOrdemRecentes != null) {
      botaoOrdemRecentes.Apagado = baixados;
      botaoOrdemRecentes.Invalidate();
    }
    if (botaoOrdemBaixados != null) {
      botaoOrdemBaixados.Apagado = !baixados;
      botaoOrdemBaixados.Invalidate();
    }
    CarregarListaCatalogo();
  }


  // ---------- layout responsivo ----------
  // Nada de ampliar o desenho de 1280x800 e centralizar: o conteudo
  // ocupa a largura util da janela e a grade se reorganiza por tamanho.
  Dictionary<Control, float> fontesOriginais = new Dictionary<Control, float>();
  void CapturarFontes(Control pai) {
    foreach (Control c in pai.Controls) {
      if (!fontesOriginais.ContainsKey(c)) fontesOriginais[c] = c.Font.Size;
      CapturarFontes(c);
    }
  }
  static int Limitar(int v, int min, int max) { return Math.Max(min, Math.Min(max, v)); }
  static List<Control> Filhos(Control pai) {
    var lista = new List<Control>();
    foreach (Control c in pai.Controls) lista.Add(c);
    return lista;
  }
  void AplicarEscala() { LayoutResponsivo(); }
  void LayoutResponsivo() {
    if (barraLateral == null || paginas[0] == null || logBox == null) return;
    if (ClientSize.Width < 400 || ClientSize.Height < 300) return;
    CapturarFontes(this);
    int W = ClientSize.Width, H = ClientSize.Height;
    float fs = Math.Max(0.92f, Math.Min(1.18f, Math.Min(W / 1280f, H / 800f)));
    SuspendLayout();
    try {
      // fontes acompanham um pouco o tamanho, sem esticar texto
      var mortos = new List<Control>();
      foreach (var kv in fontesOriginais) {
        Control c = kv.Key;
        if (c.IsDisposed) { mortos.Add(c); continue; }
        if (c is CardPort || c == logBox) continue;
        float tam = kv.Value * fs;
        if (Math.Abs(c.Font.Size - tam) > 0.1f)
          c.Font = new Font(c.Font.FontFamily, tam, c.Font.Style);
      }
      foreach (Control c in mortos) fontesOriginais.Remove(c);

      int sidebarW = Limitar((int)(W * 0.135), 208, 320);
      int logH = Limitar((int)(H * 0.09), 58, 108);
      int conteudoW = W - sidebarW;
      int paginaH = H - 5 - logH;
      barraLateral.Bounds = new Rectangle(0, 0, sidebarW, H);
      faixaTopo.Bounds = new Rectangle(sidebarW, 0, conteudoW, 5);
      logBox.Bounds = new Rectangle(sidebarW, H - logH, conteudoW, logH);
      logBox.Font = new Font("Consolas", 9 * fs);
      foreach (var pagina in paginas)
        if (pagina != null) pagina.Bounds = new Rectangle(sidebarW, 5, conteudoW, paginaH);

      // sidebar proporcional, rodape ancorado embaixo
      var filhosBarra = Filhos(barraLateral);
      logoVi.Location = new Point(24, 16);
      logoVi.Size = new Size(sidebarW - 40, (int)(72 * fs));
      int navY = (int)(162 * fs);
      int navH = Limitar((int)(48 * fs), 44, 60);
      for (int i = 0; i < 6; i++) {
        navs[i].Bounds = new Rectangle(20, navY + i * (navH + 8), sidebarW - 40, navH);
      }
      if (rotuloGta != null) {
        rotuloGta.Location = new Point(28, (int)(96 * fs));
        rotuloGta.Size = new Size(sidebarW - 44, (int)(26 * fs));
        rotuloGta.BringToFront();
      }
      foreach (Control c in filhosBarra) {
        var l = c as Label;
        if (l == null || l == logoVi) continue;
        if (l.Name == "versaoLauncher") {
          l.Location = new Point(28, H - (int)(178 * fs));
        } else if (l.Text.StartsWith("RX 7800")) l.Location = new Point(28, H - (int)(84 * fs));
        else if (l.Text.StartsWith("meta:")) l.Location = new Point(28, H - (int)(60 * fs));
        else if (l.Name == "progressoSidebar") l.Location = new Point(28, H - (int)(36 * fs));
        else l.Location = new Point(28, l.Text.StartsWith("GTA 6") ? (int)(94 * fs) : (int)(118 * fs));
        l.Width = sidebarW - 44;
        // janela baixa: rodape some antes de sobrepor o botao do launcher
        if (l.Text.StartsWith("RX 7800") || l.Text.StartsWith("meta:") ||
            l.Name == "progressoSidebar")
          l.Visible = H - (int)(178 * fs) > navY + 6 * (navH + 8) + 8;
      }
      if (botaoAtualizarLauncher != null) {
        int alturaBotao = Limitar((int)(46 * fs), 42, 56);
        botaoAtualizarLauncher.Bounds = new Rectangle(20,
          H - (int)(150 * fs), sidebarW - 40, alturaBotao);
      }

      int m = Limitar((int)(conteudoW * 0.028), 24, 52); // margem lateral
      foreach (var pagina in paginas) if (pagina != null) {
        pagina.AutoScroll = true;
        // pelo nome, nao por indice: arrastar card usa BringToFront e
        // muda a ordem dos controles (era o bug de 25/12, "bugou tudo")
        var titulo = FilhoNome(pagina, "tituloPagina");
        var subtitulo = FilhoNome(pagina, "subtituloPagina");
        if (titulo != null) titulo.Location = new Point(m, 24);
        if (subtitulo != null) {
          subtitulo.Location = new Point(m + 2, (int)(74 * fs));
          subtitulo.Padding = new Padding(2, 0, 0, 0);
          subtitulo.Width = Math.Max(200, conteudoW - m * 2 - 320);
        }
      }
      LayoutJogar(conteudoW, paginaH, m, fs);
      LayoutGraficos(conteudoW, paginaH, m, fs);
      LayoutLinhas(paginas[2], conteudoW, paginaH, m, fs, true);
      LayoutSave(conteudoW, paginaH, m, fs);
      LayoutLinhas(paginas[4], conteudoW, paginaH, m, fs, false);
      LayoutMods(conteudoW, paginaH, m, fs);
      AjustarRotulos(this, conteudoW);
    } finally {
      ResumeLayout();
      Invalidate(true);
    }
  }
  void AjustarRotulos(Control pai, int conteudoW) {
    foreach (Control c in pai.Controls) {
      var l = c as Label;
      if (l != null && c.Parent != null && !l.Text.Contains("\n") &&
          !(l.Name ?? "").StartsWith("fixo")) {
        var medida = TextRenderer.MeasureText(l.Text, l.Font);
        int maximo = c.Parent.ClientSize.Width - l.Left - 12;
        if (maximo > 60) l.Width = Math.Min(medida.Width + 10, maximo);
        l.Height = (int)(l.Font.Size * 2.1f) + 6;
      }
      AjustarRotulos(c, conteudoW);
    }
  }
  void LayoutJogar(int conteudoW, int paginaH, int m, float fs) {
    var p = paginas[0];
    var filhos = Filhos(p);
    int disponivel = conteudoW - m * 2;
    var atualizarTodos = FilhoNome(p, "atualizarTodos");
    atualizarTodos.Size = new Size(Limitar((int)(300 * fs), 260, 360), Limitar((int)(46 * fs), 42, 56));
    atualizarTodos.Location = new Point(conteudoW - m - atualizarTodos.Width, 28);
    var compilarTodos = FilhoNome(p, "compilarTodos");
    compilarTodos.Size = new Size(Limitar((int)(250 * fs), 215, 300), atualizarTodos.Height);
    compilarTodos.Location = new Point(atualizarTodos.Left - 16 - compilarTodos.Width, 28);
    var ativosLayout = Ativos();
    int totalCards = ativosLayout.Count;
    // ultrawide maximizado: 5x2; 1920: 4 colunas; normal: 3 com rolagem
    int cols = disponivel >= 2400 ? 5 : disponivel >= 1450 ? 4
      : disponivel >= 900 ? 3 : 2;
    if (cols > totalCards) cols = Math.Max(1, totalCards);
    int gap = Limitar((int)(20 * fs), 16, 28);
    int cardW = (disponivel - (cols - 1) * gap) / cols;
    int linhas = (totalCards + cols - 1) / cols;
    int topo = (int)(104 * fs);
    int rodape = (int)(72 * fs);
    int alturaUtil = paginaH - topo - rodape;
    int cardH = (alturaUtil - (linhas - 1) * gap) / linhas;
    cardH = Limitar(cardH, 228, 360);
    int gradeH = linhas * cardH + (linhas - 1) * gap;
    int y0 = topo + Math.Max(0, (alturaUtil - gradeH - (int)(54 * fs)) / 2);
    int posVisivel = 0;
    foreach (int i in ordemCards) {
      if (cards[i] == null || !ativosLayout.Contains(Nomes[i])) continue;
      int pos = posVisivel++;
      int col = pos % cols, lin = pos / cols;
      int largura = cardW, x = m + col * (cardW + gap);
      int restoUltima = totalCards - (linhas - 1) * cols;
      if (lin == linhas - 1 && restoUltima >= 2 && restoUltima < cols && cols >= 4) {
        // ultima fileira incompleta: cards dividem a largura toda
        largura = (disponivel - (restoUltima - 1) * gap) / restoUltima;
        x = m + (pos - (linhas - 1) * cols) * (largura + gap);
      }
      if (cards[i] != cardArrastando)
        cards[i].Bounds = new Rectangle(x, y0 + lin * (cardH + gap), largura, cardH);
    }
    int rodapeY = y0 + gradeH + (int)(18 * fs);
    int rodapeX = m;
    foreach (Control c in filhos) {
      if (c is BotaoPilula && c.Name != "" &&
          c.Name != "atualizarTodos" && c.Name != "compilarTodos") {
        c.Size = new Size(c.Width, Limitar((int)(42 * fs), 40, 52));
        c.Location = new Point(rodapeX, rodapeY);
        rodapeX += c.Width + 16;
      }
    }
    int rodapeAltura = 66;
    foreach (Control c in filhos) {
      var l = c as Label;
      if (l != null && l.Name == "dicaArrasto") {
        if (rodapeX + 320 <= conteudoW - m)
          l.Location = new Point(rodapeX + 4, rodapeY + (int)(12 * fs));
        else {
          l.Location = new Point(m, rodapeY + (int)(54 * fs));
          rodapeAltura = 96;
        }
      }
    }
    p.AutoScrollMinSize = new Size(0, rodapeY + rodapeAltura);
  }
  void LayoutGraficos(int conteudoW, int paginaH, int m, float fs) {
    var p = paginas[1];
    int listaW = Limitar((int)(conteudoW * 0.17), 200, 300);
    int y = (int)(108 * fs);
    int qtdGrafico = Math.Max(1, Ativos().Count);
    int itemH = Limitar((paginaH - y - 16) / qtdGrafico - 8, 34, 56);
    foreach (string port in Ativos()) {
      if (!botoesPortGrafico.ContainsKey(port)) continue;
      botoesPortGrafico[port].Bounds = new Rectangle(m, y, listaW, itemH);
      y += itemH + 8;
    }
    int painelX = m + listaW + Limitar((int)(conteudoW * 0.025), 24, 56);
    int painelW = conteudoW - painelX - m;
    int painelH = Math.Max(300, paginaH - (int)(108 * fs) - (int)(150 * fs));
    foreach (string port in Ativos()) {
      if (!paineisGrafico.ContainsKey(port)) continue;
      var painel = paineisGrafico[port];
      painel.Bounds = new Rectangle(painelX, (int)(108 * fs), painelW, painelH);
      painel.AutoScroll = true;
      int rotuloW = Limitar((int)(painelW * 0.34), 220, 420);
      int comboX = 28 + rotuloW;
      int passoCampo = Limitar(painelH / Math.Max(1, camposPorPort[port].Count + 2), 42, 78);
      int cy = 26;
      foreach (Campo c in camposPorPort[port]) {
        if (c.Combo != null) {
          c.Combo.Bounds = new Rectangle(comboX, cy,
            Math.Min(680, Math.Max(220, painelW - comboX - 32)), Limitar((int)(30 * fs), 28, 38));
        }
        cy += passoCampo;
      }
      // rotulos dos campos alinhados com os combos
      int li = 0;
      foreach (Control c in painel.Controls) {
        var l = c as Label;
        if (l == null) continue;
        if (li < camposPorPort[port].Count) {
          l.Location = new Point(30, 26 + li * passoCampo + 5);
          l.Width = rotuloW - 8;
          li++;
        } else {
          l.Location = new Point(30, cy + 8);
          l.Width = painelW - 60;
        }
      }
      painel.AutoScrollMinSize = new Size(0, cy + 60);
    }
    var filhos = Filhos(p);
    int botoesY = paginaH - Limitar((int)(48 * fs), 44, 58) - 22;
    int presetX = painelX;
    foreach (Control c in filhos) {
      if (c.Name != null && c.Name.StartsWith("preset")) {
        c.Size = new Size(Limitar((int)(210 * fs), 180, 260),
          Limitar((int)(48 * fs), 44, 58));
        c.Location = new Point(presetX, botoesY - c.Height - 14);
        presetX += c.Width + 16;
      }
    }
    Control salvar = filhos.Find(c => c.Name == "salvarGraficos");
    if (salvar == null) salvar = filhos[filhos.Count - 1];
    salvar.Size = new Size(Limitar((int)(280 * fs), 250, 340), Limitar((int)(48 * fs), 44, 58));
    salvar.Location = new Point(painelX, botoesY);
    p.AutoScrollMinSize = new Size(0, salvar.Bottom + 20);
  }
  // Atualizacoes e Pastas: linhas ocupando a largura toda
  void LayoutLinhas(Panel p, int conteudoW, int paginaH, int m, float fs, bool atualizacoes) {
    if (p == null) return;
    var filhos = Filhos(p);
    var linhas = new List<Panel>();
    foreach (Control c in filhos) if (c is Panel) linhas.Add((Panel)c);
    int disponivel = conteudoW - m * 2;
    int topo = (int)(104 * fs);
    int rodape = (int)((atualizacoes ? 168 : 88) * fs);
    int alturaUtil = paginaH - topo - rodape;
    int gap = 12;
    int linhaH = (alturaUtil - (linhas.Count - 1) * gap) / Math.Max(1, linhas.Count);
    linhaH = Limitar(linhaH, 56, 104);
    int gradeH = linhas.Count * linhaH + (linhas.Count - 1) * gap;
    int y0 = topo + Math.Max(0, (alturaUtil - gradeH - (int)(54 * fs)) / 2);
    for (int i = 0; i < linhas.Count; i++) {
      var linha = linhas[i];
      linha.Bounds = new Rectangle(m, y0 + i * (linhaH + gap), disponivel, linhaH);
      var botoes = new List<BotaoPilula>();
      var rotulos = new List<Label>();
      foreach (Control c in linha.Controls) {
        if (c is BotaoPilula) botoes.Add((BotaoPilula)c);
        else if (c is Label) rotulos.Add((Label)c);
      }
      int direita = disponivel - 24;
      foreach (var b in botoes) {
        b.Height = Limitar((int)(42 * fs), 40, 52);
        b.Top = (linhaH - b.Height) / 2;
        b.Left = direita - b.Width;
        direita = b.Left - 16;
      }
      if (atualizacoes) {
        if (rotulos.Count > 0) rotulos[0].Location = new Point(26, (linhaH - rotulos[0].Height) / 2);
        if (rotulos.Count > 1) {
          rotulos[1].Location =
            new Point(Limitar((int)(disponivel * 0.24), 240, 520), (linhaH - rotulos[1].Height) / 2);
          rotulos[1].Width = Math.Max(160, direita - rotulos[1].Left - 10);
        }
      } else {
        if (rotulos.Count > 0) rotulos[0].Location = new Point(26, 8);
        if (rotulos.Count > 1) {
          rotulos[1].Location = new Point(26, linhaH - rotulos[1].Height - 8);
          rotulos[1].Width = Math.Max(200, direita - 40);
        }
        if (rotulos.Count > 2) {
          rotulos[2].Location = new Point(Math.Max(300, direita - 150), (linhaH - rotulos[2].Height) / 2);
        }
      }
    }
    // botoes + notas no rodape da pagina
    int rodapeY = y0 + gradeH + 20;
    int rodapeX = m;
    int alturaBotaoRodape = Limitar((int)(50 * fs), 46, 60);
    foreach (Control c in filhos) {
      if (c is BotaoPilula) {
        c.Size = new Size(Math.Min(c.Width, conteudoW - m * 2), alturaBotaoRodape);
        if (rodapeX + c.Width > conteudoW - m && rodapeX > m) {
          rodapeX = m;
          rodapeY += alturaBotaoRodape + 14;
        }
        c.Location = new Point(rodapeX, rodapeY);
        rodapeX += c.Width + 16;
      }
    }
    int notaY = rodapeY + alturaBotaoRodape + 14;
    foreach (Control c in filhos) {
      var l = c as Label;
      if (l != null && filhos.IndexOf(c) >= 2) {
        if (atualizacoes) {
          l.Location = new Point(m, notaY);
          notaY += 26;
        } else {
          var botoesPagina = filhos.FindAll(x => x is BotaoPilula);
          int bx = botoesPagina.Count > 0 ? botoesPagina[0].Right + 24 : m;
          l.Location = new Point(bx, rodapeY + 16);
        }
        l.Width = Math.Max(200, conteudoW - l.Left - m);
      }
    }
    p.AutoScrollMinSize = new Size(0, notaY + 40);
  }
  void LayoutSave(int conteudoW, int paginaH, int m, float fs) {
    var p = paginas[3];
    var filhos = Filhos(p);
    if (filhos.Count < 3) return;
    var caixa = filhos[2];
    int caixaH = Limitar((int)(paginaH * 0.42), 240, 460);
    // v1.3.1: progresso do save acima da caixa
    var rotProgSave = FilhoNome(p, "progressoSave");
    if (rotProgSave != null) {
      rotProgSave.Location = new Point(m + 2, (int)(104 * fs));
      rotProgSave.Width = conteudoW - m * 2;
    }
    foreach (Control c in filhos) {
      var l = c as Label;
      if (l != null && l.Text.StartsWith("O % só da história")) {
        l.Location = new Point(m + 2, (int)(130 * fs));
        l.Width = conteudoW - m * 2;
      }
    }
    caixa.Bounds = new Rectangle(m, (int)(162 * fs), conteudoW - m * 2, caixaH);
    int bxSave = 34;
    foreach (Control c in caixa.Controls) {
      if (c is BotaoPilula) {
        c.Size = new Size(Limitar((int)(c.Width * fs), 260, 420), Limitar((int)(52 * fs), 48, 62));
        c.Location = new Point(bxSave, caixaH - c.Height - 64);
        bxSave += c.Width + 18;
      }
    }
    p.AutoScrollMinSize = new Size(0, caixa.Bottom + 30);
  }
  void LayoutMods(int conteudoW, int paginaH, int m, float fs) {
    var p = paginas[5];
    if (p == null || painelListaMods == null) return;
    // v1.3.5: as 3 vistas ocupam a largura util de verdade (antes a
    // vista era fixa 972x520 e o layout antigo jogava os botoes de
    // vista pro rodape - print dele de 02/01 16:18).
    int vistaW = conteudoW - m * 2;
    int botoesY = (int)(104 * fs);
    int botoesH = Limitar((int)(46 * fs), 42, 56);
    int[] largurasVista = { 220, 220, 270 };
    int bx = m;
    for (int i = 0; i < 3; i++) {
      var b = FilhoNome(p, "botaoVistaMods" + i);
      if (b == null) continue;
      b.Bounds = new Rectangle(bx, botoesY,
        Limitar((int)(largurasVista[i] * fs), 180, 320), botoesH);
      bx += b.Width + 16;
    }
    int vistaY = botoesY + botoesH + 14;
    int vistaH = Math.Max(300, paginaH - vistaY - 14);
    var vistas = new Control[3];
    for (int i = 0; i < 3; i++) {
      vistas[i] = FilhoNome(p, "vistaMods" + i);
      if (vistas[i] != null)
        vistas[i].Bounds = new Rectangle(m, vistaY, vistaW, vistaH);
    }
    // ----- vista Meus mods -----
    int listaW = Limitar((int)(vistaW * 0.17), 200, 300);
    int qtdMods = Math.Max(1, Ativos().Count);
    int itemH = Limitar((vistaH - 8) / qtdMods - 8, 34, 56);
    int y = 0;
    foreach (string port in Ativos()) {
      if (!botoesPortMods.ContainsKey(port)) continue;
      botoesPortMods[port].Bounds = new Rectangle(0, y, listaW, itemH);
      y += itemH + 8;
    }
    int painelX = listaW + Limitar((int)(vistaW * 0.025), 24, 56);
    int painelW = vistaW - painelX;
    int painelH = Math.Max(240, vistaH - 66);
    painelListaMods.Bounds = new Rectangle(painelX, 0, painelW, painelH);
    foreach (Control c in painelListaMods.Controls) {
      var linha = c as Panel;
      if (linha == null) continue;
      linha.Width = Math.Max(320, painelW - 52);
      linha.Height = 64;
      var botoesLinha = new List<BotaoPilula>();
      foreach (Control filho in linha.Controls)
        if (filho is BotaoPilula) botoesLinha.Add((BotaoPilula)filho);
      int direita = linha.Width - 20;
      for (int bi = botoesLinha.Count - 1; bi >= 0; bi--) {
        var b = botoesLinha[bi];
        b.Top = 12;
        b.Left = direita - b.Width;
        direita = b.Left - 12;
      }
    }
    var adicionar = FilhoNomeRec(p, "adicionarMod");
    if (adicionar != null)
      adicionar.Bounds = new Rectangle(painelX, vistaH - 54, 300, 48);
    var abrirPasta = FilhoNomeRec(p, "abrirPastaMods");
    if (abrirPasta != null)
      abrirPasta.Bounds = new Rectangle(painelX + 316, vistaH - 54, 260, 48);
    // ----- vista Atualizador -----
    var verificar = FilhoNomeRec(p, "verificarMods");
    if (verificar != null) verificar.Bounds = new Rectangle(0, 0, 340, 48);
    var atualizarTodos = FilhoNomeRec(p, "atualizarTodosMods");
    if (atualizarTodos != null)
      atualizarTodos.Bounds = new Rectangle(356, 0, 310, 48);
    if (rotuloModsResumo != null)
      rotuloModsResumo.Bounds = new Rectangle(682, 12,
        Math.Max(200, vistaW - 682), 30);
    var linhasAtualizador = FilhosNomeRec(p, "linhaAtualizadorMod");
    int notaH = 34;
    int linhaH = linhasAtualizador.Count > 0
      ? Limitar((vistaH - 64 - notaH) / linhasAtualizador.Count - 10, 76, 118)
      : 88;
    int ym = 64;
    foreach (var linha in linhasAtualizador) {
      linha.Bounds = new Rectangle(0, ym, vistaW, linhaH);
      foreach (Control c in linha.Controls) {
        var botao = c as BotaoPilula;
        if (botao != null) {
          botao.Bounds = new Rectangle(vistaW - 204, (linhaH - 46) / 2,
            180, 46);
          continue;
        }
        var rotulo = c as Label;
        if (rotulo == null) continue;
        rotulo.Width = Math.Max(240, vistaW - 260);
        if (rotulo.Name == "fixoDescModConhecido") rotulo.Top = 38;
        if (rotulo.Name == "fixoStatusModConhecido")
          rotulo.Top = linhaH - 30;
      }
      ym += linhaH + 10;
    }
    var nota = FilhoNomeRec(p, "fixoNotaAtualizador");
    if (nota != null)
      nota.Bounds = new Rectangle(0, Math.Min(ym + 2, vistaH - notaH),
        vistaW, notaH);
    // ----- vista Catalogo de sites -----
    int sitesW = vistaW >= 1500
      ? Limitar((int)(vistaW * 0.22), 340, 480)
      : Limitar((int)(vistaW * 0.34), 290, 380);
    var tituloSites = FilhoNomeRec(p, "fixoTituloSites");
    if (tituloSites != null)
      tituloSites.Bounds = new Rectangle(0, 0, sitesW, 32);
    var linhasSites = FilhosNomeRec(p, "linhaSiteMod");
    int siteH = linhasSites.Count > 0
      ? Limitar((vistaH - 40) / linhasSites.Count - 8, 54, 92) : 64;
    int ys = 40;
    foreach (var linha in linhasSites) {
      linha.Bounds = new Rectangle(0, ys, sitesW, siteH);
      foreach (Control c in linha.Controls) {
        var botao = c as BotaoPilula;
        if (botao != null) {
          botao.Bounds = new Rectangle(sitesW - 118, (siteH - 38) / 2,
            104, 38);
          continue;
        }
        var rotulo = c as Label;
        if (rotulo == null) continue;
        if (rotulo.Name == "fixoNomeSite")
          rotulo.Bounds = new Rectangle(16, 6, sitesW - 146, 26);
        else if (rotulo.Name == "fixoDescSite")
          rotulo.Bounds = new Rectangle(16, 32, sitesW - 146,
            Math.Max(20, siteH - 36));
      }
      ys += siteH + 8;
    }
    int listaX = sitesW + Limitar((int)(vistaW * 0.02), 20, 44);
    int listaCatalogoW = vistaW - listaX;
    if (botaoOrdemRecentes != null)
      botaoOrdemRecentes.Bounds = new Rectangle(listaX, 0, 200, 46);
    if (botaoOrdemBaixados != null)
      botaoOrdemBaixados.Bounds = new Rectangle(listaX + 216, 0, 200, 46);
    if (rotuloCatalogoStatus != null)
      rotuloCatalogoStatus.Bounds = new Rectangle(listaX, 54,
        listaCatalogoW, 28);
    if (painelCatalogoLista != null) {
      painelCatalogoLista.Bounds = new Rectangle(listaX, 86,
        listaCatalogoW, Math.Max(240, vistaH - 86));
      LayoutCatalogoCards();
    }
    p.AutoScrollMinSize = new Size(0, paginaH);
  }
  System.Windows.Forms.Timer relogioEscala;
  protected override void OnResize(EventArgs e) {
    base.OnResize(e);
    if (relogioEscala == null) return;
    relogioEscala.Stop();
    relogioEscala.Start();
  }
  protected override void OnFormClosing(FormClosingEventArgs e) {
    try {
      Rectangle r = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
      Config.Janela = r.X + "," + r.Y + "," + r.Width + "," + r.Height + "," +
        (WindowState == FormWindowState.Maximized ? "1" : "0");
      Config.Salvar();
    } catch { }
    base.OnFormClosing(e);
  }

  public Launcher() {
    Config.Carregar();
    string ordemSalva = Config.ExtraDe("ordem", "");
    if (ordemSalva != "") {
      var novaOrdem = new List<int>();
      foreach (string nomeOrdem in ordemSalva.Split(',')) {
        int idx = Array.IndexOf(Nomes, nomeOrdem.Trim());
        if (idx >= 0 && !novaOrdem.Contains(idx)) novaOrdem.Add(idx);
      }
      for (int i = 0; i < Nomes.Length; i++) if (!novaOrdem.Contains(i)) novaOrdem.Add(i);
      if (novaOrdem.Count == Nomes.Length) ordemCards = novaOrdem;
    }
    Text = "GTA 6 - Meus Ports v" + VersaoLauncher.Atual;
    ClientSize = new Size(1280, 800);
    FormBorderStyle = FormBorderStyle.Sizable;
    MaximizeBox = true;
    MinimizeBox = true;
    MinimumSize = new Size(860, 540);
    StartPosition = FormStartPosition.CenterScreen;
    BackColor = Tema.Fundo;
    AutoScaleMode = AutoScaleMode.None;
    try {
      string ico = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "vi.ico");
      if (File.Exists(ico)) Icon = new Icon(ico);
    } catch { }

    // sidebar
    var sidebar = new Panel();
    barraLateral = sidebar;
    sidebar.Location = new Point(0, 0);
    sidebar.Size = new Size(236, 800);
    sidebar.BackColor = Tema.Sidebar;
    Controls.Add(sidebar);
    var logo = new Label();
    logoVi = logo;
    logo.Text = "VI";
    logo.Font = new Font("Segoe UI", 44, FontStyle.Bold);
    logo.ForeColor = Tema.Dourado;
    logo.BackColor = Color.Transparent;
    logo.Location = new Point(24, 16);
    logo.AutoSize = false;
    logo.Size = new Size(140, 72);
    sidebar.Controls.Add(logo);
    rotuloGta = Rotulo(sidebar, "GTA 6 · PORTS", 28, 94, 10, true, Tema.Texto);
    Rotulo(sidebar, "launcher do Marcio", 28, 118, 9.5f, false, Tema.Suave);
    string[] itens = { "Jogar", "Gráficos", "Atualizações", "Save", "Pastas", "Mods" };
    for (int i = 0; i < 6; i++) {
      int indice = i;
      var nav = new NavItem(itens[i]);
      nav.Location = new Point(20, 162 + i * 56);
      nav.Click += (s, e) => MostrarPagina(indice);
      sidebar.Controls.Add(nav);
      navs[i] = nav;
    }
    Rotulo(sidebar, "Launcher v" + VersaoLauncher.Atual, 28, 622, 9.5f,
      true, Tema.Dourado).Name = "versaoLauncher";
    botaoAtualizarLauncher = new BotaoPilula();
    botaoAtualizarLauncher.Name = "atualizarLauncher";
    botaoAtualizarLauncher.CorFundo = Tema.Roxo;
    botaoAtualizarLauncher.Size = new Size(196, 46);
    botaoAtualizarLauncher.Location = new Point(20, 650);
    botaoAtualizarLauncher.Click += (s, e) => ClicarAtualizarLauncher();
    sidebar.Controls.Add(botaoAtualizarLauncher);
    AtualizarBotaoLauncher();
    Rotulo(sidebar, "RX 7800 XT · AMD", 28, 716, 9.5f, true, Tema.Suave);
    Rotulo(sidebar, "meta: 30 FPS + FG 2× = 60", 28, 738, 9, false, Tema.Suave);
    Rotulo(sidebar, "", 28, 760, 9, true, Tema.Dourado).Name = "progressoSidebar";

    // faixa rosa/roxa no topo do conteudo
    var faixa = new Panel();
    faixaTopo = faixa;
    faixa.Location = new Point(236, 0);
    faixa.Size = new Size(1044, 5);
    faixa.BackColor = Tema.Rosa;
    Controls.Add(faixa);

    paginas[0] = PaginaJogar();
    paginas[1] = PaginaGraficos();
    paginas[2] = PaginaAtualizacoes();
    paginas[3] = PaginaSave();
    paginas[4] = PaginaPastas();
    paginas[5] = PaginaMods();
    foreach (var pagina in paginas) {
      pagina.Location = new Point(236, 5);
      pagina.Size = new Size(1044, 716);
      Controls.Add(pagina);
    }
    logBox = new TextBox();
    logBox.Multiline = true;
    logBox.ReadOnly = true;
    logBox.ScrollBars = ScrollBars.Vertical;
    logBox.Location = new Point(236, 724);
    logBox.Size = new Size(1044, 76);
    logBox.BackColor = Color.FromArgb(10, 10, 13);
    logBox.ForeColor = Tema.Suave;
    logBox.BorderStyle = BorderStyle.None;
    logBox.Font = new Font("Consolas", 9);
    Controls.Add(logBox);
    MostrarPagina(0);
    relogioEscala = new System.Windows.Forms.Timer();
    relogioEscala.Interval = 120;
    relogioEscala.Tick += (s, e) => { relogioEscala.Stop(); AplicarEscala(); };
    // restaura tamanho/posicao da ultima vez
    string[] argsTeste = Environment.GetCommandLineArgs();
    bool tamanhoForcado = false;
    foreach (string a in argsTeste) {
      if (a.StartsWith("--tamanho=")) {
        var mt = Regex.Match(a, @"(\d+)x(\d+)");
        int tw, th;
        if (mt.Success && int.TryParse(mt.Groups[1].Value, out tw) &&
            int.TryParse(mt.Groups[2].Value, out th)) {
          StartPosition = FormStartPosition.CenterScreen;
          ClientSize = new Size(tw, th);
          tamanhoForcado = true;
        }
      }
    }
    try {
      string[] partes = Config.Janela.Split(',');
      if (partes.Length == 5) {
        var r = new Rectangle(int.Parse(partes[0]), int.Parse(partes[1]),
          int.Parse(partes[2]), int.Parse(partes[3]));
        if (!tamanhoForcado && r.Width >= MinimumSize.Width && r.Height >= MinimumSize.Height &&
            Screen.FromRectangle(r).WorkingArea.IntersectsWith(r)) {
          StartPosition = FormStartPosition.Manual;
          Bounds = r;
          if (partes[4] == "1") WindowState = FormWindowState.Maximized;
        }
      }
    } catch { }
    string prepararTeste = null;
    foreach (string a in argsTeste) {
      if (a.StartsWith("--preparar=")) prepararTeste = a.Substring(11);
      if (a.StartsWith("--testar-morto=")) testarMorto = a.Substring(15);
      if (a.StartsWith("--versao-simulada="))
        VersaoLauncher.Simulada = a.Substring(18);
      if (a.StartsWith("--maximizado")) WindowState = FormWindowState.Maximized;
      if (a.StartsWith("--pagina=")) {
        var mp = Regex.Match(a, @"(\d+)");
        int pg;
        if (mp.Success && int.TryParse(mp.Groups[1].Value, out pg) && pg >= 0 && pg < 6) MostrarPagina(pg);
      }
    }
    AplicarEscala();
    RegistrarHistorico();
    MostrarFps();
    OrdenarCardsPorDesempenho();
    AplicarEscala();
    EstimarTempoDosLogs();
    AtualizarCardsInfo();
    FotografarSaves();
    Shown += (s2, e2) => {
      if (!Util.JogoAberto() && Config.ExtraDe("testeSave", "") != "")
        ResolverTesteSave(true);
      VerificarSavePendente();
      if (!Util.JogoAberto())
        foreach (string nomeCanario in Ativos())
          VerificarCanario(nomeCanario, false);
      new Thread(VerificarAtualizacoes).Start();
      new Thread(BuscarPortWatch).Start();
      new Thread(ConferirDriver).Start();
      new Thread(GarantirTarefaAvisos).Start();
      // auto-update: confere se ha launcher novo (botao acende se houver)
      VerificarLauncher(null);
    };
    foreach (string a in argsTeste)
      if (a == "--atualizado")
        Shown += (s, e) => MessageBox.Show(
          "Launcher atualizado para a v" + VersaoLauncher.Atual + ".",
          "Atualizar o launcher");
    foreach (string a in argsTeste)
      if (a == "--atualizar-launcher-agora")
        Shown += (s, e) => VerificarLauncher(() => {
          if (launcherNovaVersao != null)
            new Thread(BaixarEInstalarLauncher).Start();
        });
    bool jogoEstavaAberto = Util.JogoAberto();
    if (jogoEstavaAberto) AoAbrirJogo();
    var relogio = new System.Windows.Forms.Timer();
    relogio.Interval = 5000;
    relogio.Tick += (s, e) => {
      bool aberto = Util.JogoAberto();
      bool estava = jogoEstavaAberto;
      // atualiza o estado ANTES de tratar: durante um dialogo modal o
      // timer continua disparando e nao pode reentrar no fechamento
      jogoEstavaAberto = aberto;
      if (!estava && aberto) AoAbrirJogo();
      if (estava && !aberto) AoFecharJogo();
    };
    relogio.Start();
    if (prepararTeste != null && Array.IndexOf(Nomes, prepararTeste) >= 0) {
      string alvo = prepararTeste;
      Shown += (s, e) => { MostrarPagina(2); PrepararShaders(alvo, false); };
    }
    foreach (string a in argsTeste) {
      if (a == "--comparar") Shown += (s, e) => {
        try { Comparador(); } catch (Exception ex) {
          File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
            "erro-teste.txt"), ex.ToString());
        }
      };
      if (a.StartsWith("--detalhe=")) {
        string alvo = a.Substring(10).Replace("_", " ");
        Shown += (s, e) => {
          try { DetalhePort(alvo); } catch (Exception ex) {
            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
              "erro-teste.txt"), ex.ToString());
          }
        };
      }
      if (a.StartsWith("--traduzir=")) {
        string alvo = a.Substring(11).Replace("_", " ");
        Shown += (s, e) => TraduzirErro(alvo, false);
      }
      if (a == "--fila-shaders") Shown += (s, e) => { MostrarPagina(2); CompilarShadersTodos(); };
    }
    var resumoVersoes = new List<string>();
    foreach (string nomeAtivo in Ativos())
      resumoVersoes.Add(nomeAtivo + " " + VersaoDe(nomeAtivo));
    Log("Launcher v" + VersaoLauncher.Atual + " pronto (" + Ativos().Count + " ports). " +
      string.Join(" · ", resumoVersoes.ToArray()));
  }
  [System.Runtime.InteropServices.DllImport("user32.dll")]
  static extern bool SetProcessDPIAware();
  [STAThread]
  static void Main() {
    try { SetProcessDPIAware(); } catch { }
    Application.EnableVisualStyles();
    Application.SetCompatibleTextRenderingDefault(false);
    foreach (string a in Environment.GetCommandLineArgs()) {
      if (a == "--checar-versoes") { ChecadorVersoes.Rodar(); return; }
      if (a.StartsWith("--versao-simulada="))
        VersaoLauncher.Simulada = a.Substring(18);
      if (a == "--verificar-launcher-texto") {
        // sem janela: grava resultado-update.txt ao lado do exe (teste)
        string resultado;
        try {
          string vn, nt, ue, uh;
          resultado = ConsultarReleaseLauncherEstatico(
            out vn, out nt, out ue, out uh);
        } catch (Exception ex) {
          resultado = "ERRO: " + ex.Message;
        }
        try {
          File.WriteAllText(Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "resultado-update.txt"),
            resultado);
        } catch { }
        return;
      }
      if (a.StartsWith("--traduzir-texto=")) {
        // sem janela: grava tradutor-ultima.txt ao lado do exe (teste)
        try {
          Config.Carregar();
          int causas;
          string texto = MontarTraducao(
            a.Substring(17).Replace("_", " "), out causas);
          File.WriteAllText(Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "tradutor-ultima.txt"),
            texto ?? "Nenhum log encontrado.");
        } catch (Exception ex) {
          try {
            File.WriteAllText(Path.Combine(
              AppDomain.CurrentDomain.BaseDirectory, "erro-teste.txt"),
              ex.ToString());
          } catch { }
        }
        return;
      }
    }
    // v1.3.5: print do catalogo fora da tela (--v135-print=WxH, com
    // --pagina=5 --vista-mods=2): janela em -12000,-12000 p/ nao
    // aparecer na tela do Marcio, espera a lista/capas e desenha num
    // bitmap p/ conferencia de layout maximizado e janela menor.
    foreach (string a in Environment.GetCommandLineArgs()) {
      if (!a.StartsWith("--v135-print=")) continue;
      try {
        var mt = Regex.Match(a, @"(\d+)x(\d+)");
        int tw = int.Parse(mt.Groups[1].Value);
        int th = int.Parse(mt.Groups[2].Value);
        Config.Carregar();
        var launcherPrint = new Launcher();
        launcherPrint.StartPosition = FormStartPosition.Manual;
        launcherPrint.Location = new Point(-12000, -12000);
        launcherPrint.ClientSize = new Size(tw, th);
        launcherPrint.MostrarPagina(5);
        launcherPrint.Show();
        launcherPrint.AplicarEscala();
        for (int i = 0; i < 300; i++) {
          Application.DoEvents();
          Thread.Sleep(100);
          int cards = launcherPrint.painelCatalogoLista == null ? 0
            : launcherPrint.painelCatalogoLista.Controls.Count;
          if (cards > 0 && i > 60) break;
        }
        Application.DoEvents();
        launcherPrint.AplicarEscala();
        Application.DoEvents();
        using (var bmp = new Bitmap(tw, th)) {
          launcherPrint.DrawToBitmap(bmp, new Rectangle(0, 0, tw, th));
          bmp.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
            "v135-print-" + tw + "x" + th + ".png"),
            System.Drawing.Imaging.ImageFormat.Png);
        }
        launcherPrint.Close();
      } catch (Exception ex) {
        try { File.WriteAllText(Path.Combine(
          AppDomain.CurrentDomain.BaseDirectory, "erro-teste.txt"),
          ex.ToString()); } catch { }
      }
      return;
    }
    // v1.3.5 teste sem janela (--v135-texto): catalogo com capa e
    // descricao nas duas ordens, gravando v135-teste.txt.
    foreach (string a in Environment.GetCommandLineArgs()) {
      if (a != "--v135-texto") continue;
      var sb135 = new StringBuilder();
      try {
        Config.Carregar();
        foreach (bool baixados in new[] { true, false }) {
          var lista = BuscarCatalogoGtaviMods(baixados);
          int comCapa = 0;
          foreach (var item in lista)
            if (item.Length > 4 && item[4] != "") comCapa++;
          sb135.AppendLine("catalogo " +
            (baixados ? "mais baixados" : "mais recentes") + ": " +
            lista.Count + " mods, " + comCapa + " com capa");
          for (int n = 0; n < Math.Min(5, lista.Count); n++)
            sb135.AppendLine("  " + lista[n][0] + " | downloads " +
              lista[n][2] + " | capa " +
              (lista[n].Length > 4 ? lista[n][4] : "") +
              " | desc " + lista[n][1]);
        }
        sb135.AppendLine("PRONTO v135");
      } catch (Exception ex) {
        sb135.AppendLine("ERRO: " + ex);
      }
      try {
        File.WriteAllText(Path.Combine(
          AppDomain.CurrentDomain.BaseDirectory, "v135-teste.txt"),
          sb135.ToString(), new UTF8Encoding(false));
      } catch { }
      return;
    }
    // print isolado da aba Mods (--v133-print=<vista>): desenha a
    // janela num bitmap sem mostrar na tela (conferencia de layout)
    foreach (string a in Environment.GetCommandLineArgs()) {
      if (!a.StartsWith("--v133-print=")) continue;
      try {
        Config.Carregar();
        var launcherPrint = new Launcher();
        launcherPrint.ClientSize = new Size(1280, 800);
        launcherPrint.MostrarPagina(5);
        launcherPrint.Show();
        for (int i = 0; i < 90; i++) {
          Application.DoEvents();
          Thread.Sleep(100);
        }
        using (var bmp = new Bitmap(1280, 800)) {
          launcherPrint.DrawToBitmap(bmp, new Rectangle(0, 0, 1280, 800));
          bmp.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
            "v133-print-" + a.Substring(13) + ".png"),
            System.Drawing.Imaging.ImageFormat.Png);
        }
        launcherPrint.Close();
      } catch (Exception ex) {
        try { File.WriteAllText(Path.Combine(
          AppDomain.CurrentDomain.BaseDirectory, "erro-teste.txt"),
          ex.ToString()); } catch { }
      }
      return;
    }
    // teste sem janela da v1.3.3 (--v133-texto): atualizador de mods
    // (fontes oficiais, ports com cada mod) e catalogo gtavimods nas
    // duas ordens, gravando v133-teste.txt sem abrir janela nem
    // baixar/instalar mod nenhum.
    foreach (string a in Environment.GetCommandLineArgs()) {
      if (a != "--v133-texto") continue;
      var sb133 = new StringBuilder();
      try {
        Config.Carregar();
        var launcher133 = new Launcher();
        launcher133.VerificarMods(false);
        foreach (var mod in ModsConhecidos)
          sb133.AppendLine(mod.Nome + ": " +
            launcher133.TextoStatusMod(mod) + " | update=" +
            launcher133.ModTemUpdate(mod));
        foreach (bool baixados in new[] { true, false }) {
          var lista = BuscarCatalogoGtaviMods(baixados);
          sb133.AppendLine("catalogo " +
            (baixados ? "mais baixados" : "mais recentes") + ": " +
            lista.Count + " mods");
          for (int n = 0; n < Math.Min(5, lista.Count); n++)
            sb133.AppendLine("  " + lista[n][0] + " | downloads " +
              lista[n][2] + " | " + lista[n][3]);
        }
        sb133.AppendLine("sites no catalogo: " + SitesMods.Length);
        sb133.AppendLine("PRONTO v133");
      } catch (Exception ex) {
        sb133.AppendLine("ERRO: " + ex);
      }
      try {
        File.WriteAllText(Path.Combine(
          AppDomain.CurrentDomain.BaseDirectory, "v133-teste.txt"),
          sb133.ToString(), new UTF8Encoding(false));
      } catch { }
      return;
    }
    // teste sem janela da v1.3.2 (--v132-texto): FPS do WingVIn
    // lido do log real (speed_log), historico e engasgos.
    foreach (string a in Environment.GetCommandLineArgs()) {
      if (a != "--v132-texto") continue;
      var sb132 = new StringBuilder();
      try {
        Config.Carregar();
        var launcher132 = new Launcher();
        launcher132.RegistrarHistorico();
        foreach (string logW in LogsDoPort("WingVIn")) {
          sb132.AppendLine("log: " + logW + " existe=" + File.Exists(logW));
          foreach (string[] ses in Util.FpsSessoes(logW))
            sb132.AppendLine("sessao: " + string.Join("|", ses));
        }
        sb132.AppendLine("hist:WingVIn=" +
          Config.ExtraDe("hist:WingVIn", ""));
        sb132.AppendLine("fpsver:WingVIn=" +
          Config.ExtraDe("fpsver:WingVIn", ""));
        sb132.AppendLine("engasgos: " + launcher132.TextoEngasgos("WingVIn"));
        sb132.AppendLine("versao WingVIn: " + launcher132.VersaoWingVIn());
      } catch (Exception ex) {
        sb132.AppendLine("ERRO: " + ex.Message);
      }
      try {
        File.WriteAllText(Path.Combine(
          AppDomain.CurrentDomain.BaseDirectory, "v132-teste.txt"),
          sb132.ToString(), new UTF8Encoding(false));
      } catch { }
      return;
    }
    // teste sem janela da v1.3.1 (--v131-texto): progresso do save
    // e assinaturas (falso conflito) gravando v131-teste.txt.
    foreach (string a in Environment.GetCommandLineArgs()) {
      if (a != "--v131-texto") continue;
      var sb131 = new StringBuilder();
      try {
        Config.Carregar();
        var launcher131 = new Launcher();
        sb131.AppendLine("progresso: " + launcher131.TextoProgressoSave());
        var pastas131 = launcher131.PastasSave();
        var assin131 = new Dictionary<string, string>();
        foreach (var kv in pastas131) {
          assin131[kv.Key] = launcher131.AssinaturaSave(kv.Value);
          string[] prog131 = launcher131.LerProgressoSave(kv.Value);
          sb131.AppendLine(kv.Key + " assinatura " + assin131[kv.Key] +
            " progresso " + (prog131 == null ? "sem leitura"
              : prog131[0] + "% " + prog131[1] + " " + prog131[2]));
        }
        var nomes131 = new List<string>(assin131.Keys);
        var grupos131 = AgruparPorAssinatura(nomes131, assin131);
        sb131.AppendLine("grupos de conteudo distinto: " + grupos131.Count);
        foreach (var g in grupos131)
          sb131.AppendLine("grupo " + g.Key + ": " +
            string.Join(", ", g.Value.ToArray()));
        // simulacao do print dele: 9 ports mesmo conteudo = 1 grupo
        var simNomes = new List<string> { "Bogdy", "Coroq", "Clancy" };
        var simAssin = new Dictionary<string, string> {
          { "Bogdy", "abc" }, { "Coroq", "abc" }, { "Clancy", "abc" } };
        sb131.AppendLine("simulacao identicos: " +
          AgruparPorAssinatura(simNomes, simAssin).Count +
          " grupo (esperado 1)");
        simAssin["Clancy"] = "xyz";
        sb131.AppendLine("simulacao diferentes: " +
          AgruparPorAssinatura(simNomes, simAssin).Count +
          " grupos (esperado 2)");
      } catch (Exception ex) {
        sb131.AppendLine("ERRO: " + ex.Message);
      }
      try {
        File.WriteAllText(Path.Combine(
          AppDomain.CurrentDomain.BaseDirectory, "v131-teste.txt"),
          sb131.ToString());
      } catch { }
      return;
    }
    // teste sem janela da v1.3.0 (--v130-texto): prova catalogo,
    // engasgos, health-check, canario, protecao, export e diagnostico
    // gravando v130-teste.txt ao lado do exe, sem abrir janela.
    foreach (string a in Environment.GetCommandLineArgs()) {
      if (a != "--v130-texto") continue;
      var sbTeste = new StringBuilder();
      try {
        Config.Carregar();
        var launcherTeste = new Launcher();
        launcherTeste.CarregarCatalogoMods();
        sbTeste.AppendLine("catalogo: " + launcherTeste.catalogoOrigem +
          " (" + launcherTeste.catalogoFontes.Count + " ports)");
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
          "v130-teste.txt"), sbTeste.ToString(), new UTF8Encoding(false));
        foreach (string nome in launcherTeste.Ativos()) {
          string eng = launcherTeste.TextoEngasgos(nome);
          string saude = launcherTeste.VerificarSaudePort(nome);
          sbTeste.AppendLine(nome + " " + launcherTeste.VersaoDe(nome) +
            " | engasgos: " + (eng == "" ? "sem medicao" : eng) +
            " | health: " + (saude == "" ? "OK" : saude));
          File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
            "v130-teste.txt"), sbTeste.ToString(), new UTF8Encoding(false));
        }
        var candidatos = launcherTeste.CandidatosCanario("Bogdy");
        sbTeste.AppendLine("canario Bogdy: " + candidatos.Count +
          " candidatos" + (candidatos.Count > 0
            ? "; primeiro: [" + candidatos[0][0] + "] " + candidatos[0][1] +
              " (" + candidatos[0][2] + ")" : ""));
        sbTeste.AppendLine("save suspeito vazio: " +
          SaveSuspeito(0, 0, 1000000, 12) + " (esperado True)");
        sbTeste.AppendLine("save suspeito metade: " +
          SaveSuspeito(100000, 3, 1000000, 12) + " (esperado True)");
        sbTeste.AppendLine("save suspeito normal: " +
          SaveSuspeito(1100000, 12, 1000000, 12) + " (esperado False)");
        Config.Extra["fixado:Bogdy"] = "teste";
        sbTeste.AppendLine("fixado logica: " + launcherTeste.Fixado("Bogdy") +
          " (esperado True)");
        Config.Extra.Remove("fixado:Bogdy");
        string exportado = launcherTeste.ExportarConfigTexto();
        sbTeste.AppendLine("export: " + exportado.Split('\n').Length +
          " linhas, cabecalho ok: " +
          exportado.StartsWith("GTA6-PORTS-CONFIG"));
        try {
          launcherTeste.ImportarConfigTexto("lixo");
          sbTeste.AppendLine("import invalido: NAO rejeitou (ruim)");
        } catch { sbTeste.AppendLine("import invalido: rejeitado (esperado)"); }
        string diag = launcherTeste.GerarDiagnostico();
        string perfil = Environment.GetFolderPath(
          Environment.SpecialFolder.UserProfile);
        sbTeste.AppendLine("diagnostico: " + diag.Length +
          " caracteres, sem caminho pessoal: " +
          (perfil == "" || !diag.Contains(perfil)) +
          ", sem token: " + !diag.ToLower().Contains("token"));
        sbTeste.AppendLine("PRONTO v130");
      } catch (Exception ex) {
        sbTeste.AppendLine("ERRO: " + ex);
      }
      try {
        File.WriteAllText(Path.Combine(
          AppDomain.CurrentDomain.BaseDirectory, "v130-teste.txt"),
          sbTeste.ToString(), new UTF8Encoding(false));
      } catch { }
      return;
    }
    // limpa o exe antigo renomeado (auto-update ou instalacao com o
    // launcher aberto); o nome segue o do proprio exe
    try {
      string pastaExe = AppDomain.CurrentDomain.BaseDirectory;
      string nomeExe = Path.GetFileNameWithoutExtension(
        Application.ExecutablePath);
      foreach (string cand in new[] {
          Path.Combine(pastaExe, nomeExe + "-antigo.exe"),
          Path.Combine(pastaExe, "GTA6-Ports-antigo.exe") })
        if (File.Exists(cand)) File.Delete(cand);
    } catch { }
    Application.Run(new Launcher());
  }
}


// Modo sem janela (--checar-versoes): a tarefa agendada do Windows roda
// isto a cada 6 horas e avisa no Windows se saiu versao nova de algum
// port (incluindo prerelease), sem repetir o aviso da mesma versao.
static class ChecadorVersoes {
  public static void Rodar() {
    try {
      Config.Carregar();
      if (Config.ExtraDe("avisos", "ligado") != "ligado") return;
      var fontes = new Dictionary<string, string[]> {
        { "Bogdy", new[] { "https://victorybogdy.xyz/git/api/v1/repos/victory-bogdy/victory-bogdy/releases?limit=15" } },
        { "vodka-continued", new[] {
          "https://git.gtahub.st/api/v1/repos/ClemEsBot1/vodka-continued/releases?limit=10" } },
        { "Suspect", new[] {
          "https://api.github.com/repos/DKSus17/Suspect/releases?per_page=10" } },
        { "Darner", new[] {
          "https://git.gtahub.st/api/v1/repos/TrustNo1/Darner/releases?limit=10" } },
        { "WingVIn", new[] {
          "https://git.gtahub.st/api/v1/repos/wingvindev/WingVIn/releases?limit=10" } },
        { "mandy", new[] {
          "https://git.getmandy.ch/api/v1/repos/Mandy/Mandy/releases?limit=10",
          "https://api.github.com/repos/MandyFR/mandy/releases?per_page=10" } },
        { "larp-more-better", new[] {
          "https://api.github.com/repos/larp-more-better/larp-more-better/releases?per_page=10",
          "https://git.gtahub.st/api/v1/repos/larp-more-better/larp-more-better/releases?limit=10" } },
        { "Coroq", new[] {
          "https://git.gtahub.st/api/v1/repos/InternalEXE/coroq/releases?limit=10" } },
        { "Clancy", new[] { "https://api.github.com/repos/ka1qux/clancy-larp/releases?per_page=10" } },
        { "ReVive", new[] {
          "https://api.github.com/repos/VictoryX-dev/Revive/releases?per_page=10" } }
      };
      var avisos = new List<string>();
      string ocultosSalvo;
      var ocultos = Config.Extra.TryGetValue("ocultos", out ocultosSalvo)
        ? new List<string>(ocultosSalvo.Split(','))
        : new List<string>();
      // fontes em paralelo (25/12/2026): sequencial, 11 ports com
      // timeout de 20s podiam segurar a checagem por minutos se um
      // site estivesse lento; agora o teto e o da fonte mais lenta
      var fios = new List<Thread>();
      foreach (var kv in fontes) {
        if (ocultos.Contains(kv.Key)) continue;
        string nomePort = kv.Key;
        string[] urlsPort = kv.Value;
        var fio = new Thread(() => {
          string instalada = VersaoInstalada(nomePort);
          if (instalada == "?") return;
          string maisNova = null;
          foreach (string url in urlsPort) {
            try {
              string json = Util.BaixarTexto(url);
              foreach (Match m in Regex.Matches(json,
                  "\"tag_name\"\\s*:\\s*\"(?:[A-Za-z][\\w-]*?-)?v?([\\d]+(?:\\.[\\d]+)*(?:-[\\w.]+)?)\"")) {
                int fim = json.IndexOf("\"tag_name\"", m.Index + 10);
                string trecho = fim > 0
                  ? json.Substring(m.Index, fim - m.Index) : json.Substring(m.Index);
                if (Regex.IsMatch(trecho, "\"draft\"\\s*:\\s*true")) continue;
                // Bogdy: pula release do launcher dele e a NVIDIA;
                // vale a do motor AMD (v3.x)
                string cabeca = trecho.Substring(0,
                  Math.Min(90, trecho.Length));
                if (cabeca.Contains("launcher") ||
                    cabeca.Contains("nvidia")) continue;
                maisNova = m.Groups[1].Value;
                break;
              }
            } catch { }
            if (maisNova != null) break;
          }
          if (maisNova == null) return;
          lock (avisos) {
            if (Comparar(maisNova, instalada) > 0 &&
                Config.ExtraDe("notif:" + nomePort, "") != maisNova) {
              avisos.Add(nomePort + " " + maisNova +
                " (instalada: " + instalada + ")");
              Config.Extra["notif:" + nomePort] = maisNova;
            }
          }
        });
        fios.Add(fio);
        fio.Start();
      }
      foreach (var fio in fios) fio.Join();
      avisos.Sort();
      if (avisos.Count == 0) return;
      try { Config.Salvar(); } catch { }
      using (var form = new Form())
      using (var icone = new NotifyIcon()) {
        form.ShowInTaskbar = false;
        form.WindowState = FormWindowState.Minimized;
        try {
          string ico = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "vi.ico");
          if (File.Exists(ico)) icone.Icon = new Icon(ico);
        } catch { }
        icone.Visible = true;
        icone.BalloonTipTitle = "GTA 6 - Ports: versão nova!";
        icone.BalloonTipText = string.Join("\r\n", avisos.ToArray()) +
          "\r\nAbra o launcher e clique em Atualizar todos os ports.";
        icone.ShowBalloonTip(15000);
        var relogio = new System.Windows.Forms.Timer();
        relogio.Interval = 16000;
        relogio.Tick += (s, e) => { relogio.Stop(); form.Close(); };
        relogio.Start();
        Application.Run(form);
        icone.Visible = false;
      }
    } catch { }
  }
  static string VersaoInstalada(string nome) {
    try {
      if (nome == "Clancy")
        return File.ReadAllText(Caminhos.ClancyDir + @"\VERSION").Trim();
      if (nome == "Bogdy") {
        foreach (string arq in new[] { "deluxe.json", "LEEME.md", "README.md" }) {
          try {
            string t = File.ReadAllText(Caminhos.BogdyDir + "\\" + arq);
            var m = Regex.Match(t, arq == "deluxe.json"
              ? "\"version\"\\s*:\\s*\"([\\d]+(?:\\.[\\d]+)*(?:-[\\w.]+)?)\""
              : @"Bogdy V?([\d]+(?:\.[\d]+)*(?:-[\w.]+)?)");
            if (m.Success) return m.Groups[1].Value;
          } catch { }
        }
        return "?";
      }
      if (nome == "vodka-continued" || nome == "Suspect" ||
          nome == "WingVIn" || nome == "mandy" ||
          nome == "larp-more-better") {
        string pastaV = nome == "vodka-continued" ? Caminhos.VodkaContDir
          : nome == "Suspect" ? Caminhos.SuspectDir
          : nome == "WingVIn" ? Caminhos.WingVInDir
          : nome == "mandy" ? Caminhos.MandyDir : Caminhos.LmbDir;
        string arquivoV = pastaV + @"\VERSION.txt";
        if (File.Exists(arquivoV))
          return File.ReadAllText(arquivoV).Trim();
        if (nome != "larp-more-better") return "?";
      }
      if (nome == "larp-more-better") {
        string t = File.ReadAllText(Caminhos.LmbDir + @"\bin\BUILD.txt");
        var m = Regex.Match(t, @"version=([\w.-]+)");
        return m.Success ? m.Groups[1].Value : "?";
      }
      if (nome == "DarlingLucia") {
        string v = FileVersionInfo.GetVersionInfo(
          Caminhos.DarlingDir + @"\DarlingLucia Launcher.exe").FileVersion;
        return string.IsNullOrEmpty(v) ? "?" : v.Trim();
      }
      if (nome == "Kelvaroq") {
        var m = Regex.Match(File.ReadAllText(
          Caminhos.KelvaroqDir + @"\RELEASE_NOTES.md"), @"Kelvaroq\s+([\w.-]+)");
        return m.Success ? m.Groups[1].Value : "?";
      }
      if (nome == "LarpCity") {
        var m = Regex.Match(File.ReadAllText(
          Caminhos.LarpCityDir + @"\BUILD.txt"), @"LarpCity\s+v([\w.-]+)");
        return m.Success ? m.Groups[1].Value.Replace("amd-", "") : "?";
      }
      if (nome == "Coroq") {
        var m = Regex.Match(File.ReadAllText(
          Caminhos.CoroqDir + @"\RELEASE_NOTES.md"), @"Coroq\s+([\w.-]+)");
        return m.Success ? m.Groups[1].Value : "?";
      }
      if (nome == "Yotikz") {
        var m = Regex.Match(File.ReadAllText(
          Caminhos.YotikzDir + @"\README.md"), @"What's new in v([\w.-]+)");
        return m.Success ? m.Groups[1].Value : "?";
      }
      if (nome == "Darner" || nome == "ReVive") {
        string pastaVersao = nome == "Darner" ? Caminhos.DarnerDir : Caminhos.ReviveDir;
        return File.ReadAllText(pastaVersao + @"\VERSION.txt").Trim();
      }
      string pasta = Caminhos.VodkaDir;
      foreach (string l in File.ReadAllLines(pasta + @"\CHANGELOG.md")) {
        var m = Regex.Match(l, @"^##\s+([\d]+(?:\.[\d]+)*(?:-[\w.]+)?)");
        if (m.Success) {
          string salvo = Config.ExtraDe("upd:" + nome, "");
          string v = salvo.Split('|')[0];
          if (v.Split('-')[0] == m.Groups[1].Value.Split('-')[0] && v.Contains("-"))
            return v;
          // upd: nao fica em Extra; tenta AtualizadoSalvo
          string salvo2;
          if (Config.AtualizadoSalvo.TryGetValue(nome, out salvo2)) {
            string v2 = salvo2.Split('|')[0];
            if (v2.Split('-')[0] == m.Groups[1].Value.Split('-')[0] && v2.Contains("-"))
              return v2;
          }
          return m.Groups[1].Value;
        }
      }
    } catch { }
    return "?";
  }
  static int Comparar(string a, string b) {
    a = (a ?? "").Trim().TrimStart('v'); b = (b ?? "").Trim().TrimStart('v');
    if (a.StartsWith("dev-")) a = a.Substring(4);
    if (b.StartsWith("dev-")) b = b.Substring(4);
    string[] pa = a.Split(new[] { '-' }, 2), pb = b.Split(new[] { '-' }, 2);
    string[] ca = pa[0].Split('.'), cb = pb[0].Split('.');
    int n = Math.Max(ca.Length, cb.Length);
    for (int i = 0; i < n; i++) {
      int xi = 0, yi = 0;
      if (i < ca.Length) int.TryParse(ca[i], out xi);
      if (i < cb.Length) int.TryParse(cb[i], out yi);
      if (xi != yi) return xi > yi ? 1 : -1;
    }
    string sa = pa.Length > 1 ? pa[1] : "", sb = pb.Length > 1 ? pb[1] : "";
    if (sa == sb) return 0;
    if (sa == "") return 1;
    if (sb == "") return -1;
    return string.Compare(sa, sb, StringComparison.OrdinalIgnoreCase);
  }
}
