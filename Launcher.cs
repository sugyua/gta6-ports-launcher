// GTA 6 - Ports: launcher proprio do Marcio (v3 - visual novo)
// Abre os 6 ports, mexe nas configuracoes de grafico, verifica/baixa
// atualizacoes das fontes oficiais, sincroniza o save e mostra FPS.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

// Config propria do launcher: launcher-config.json ao lado do exe.
// Guarda a pasta do jogo e de cada port; padroes = instalacao do Marcio.
static class Config {
  public static Dictionary<string, string> Pastas = new Dictionary<string, string> {
    { "jogo", @"D:\Games\GTA6" },
    { "Clancy", @"D:\Games\GTA6\clancy" },
    { "Bogdy", @"D:\Games\GTA6\Bogd" },
    { "VODKA-RDNA", @"D:\Games\GTA6\vodka" },
    { "larp-amd", @"D:\Games\GTA6\larp-amd" },
    { "VODKA (OG)", @"D:\Games\GTA6\vodka-og" },
    { "larp-more-better", @"D:\Games\GTA6\larp-more-better" }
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
  public static string LarpDir { get { return Config.Pastas["larp-amd"]; } }
  public static string VodkaOgDir { get { return Config.Pastas["VODKA (OG)"]; } }
  public static string LmbDir { get { return Config.Pastas["larp-more-better"]; } }
  public static string ClancyIni { get { return ClancyDir + @"\launcher.ini"; } }
  public static string ClancySettings { get { return ClancyDir + @"\data\7952987A\settings.ini"; } }
  public static string VodkaJson { get { return AppData + @"\app.vglalala.vodka-rdna\launcher-config.json"; } }
  public static string VodkaSettings { get { return JogoDir + @"\data\7952987A\settings.ini"; } }
  public static string BogdySettings { get { return LocalAppData + @"\VIctoryBogdy\data\7952987A\settings.ini"; } }
  public static string LarpOptions { get { return LarpDir + @"\options.ini"; } }
  public static string VodkaOgJson { get { return AppData + @"\app.skuza.vodka\launcher-config.json"; } }
  public static string VodkaOgSettings { get { return VodkaOgDir + @"\data\7952987A\settings.ini"; } }
  public static string LmbToml { get { return LmbDir + @"\lmb.toml"; } }
}

static class Util {
  public static bool JogoAberto() {
    string[] nomes = { "game_scarlett_master", "clancy", "vodka", "victory-amd", "larp", "larp-launcher", "vodka-launcher" };
    foreach (string n in nomes) {
      try { if (Process.GetProcessesByName(n).Length > 0) return true; } catch { }
    }
    return false;
  }
  public static void Backup(string arquivo) {
    if (!File.Exists(arquivo)) return;
    string bak = arquivo + ".bak-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
    File.Copy(arquivo, bak, true);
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
  public static string BaixarTexto(string url) {
    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
    using (var wc = new WebClient()) {
      wc.Headers.Add("User-Agent", "GTA6-Ports-Launcher");
      wc.Headers.Add("Accept", "application/vnd.github+json");
      return wc.DownloadString(url);
    }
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
  public static double? FpsMediano(string log) {
    try {
      if (!File.Exists(log)) return null;
      string txt;
      using (var fs = File.OpenRead(log)) {
        long inicio = Math.Max(0, fs.Length - 4 * 1024 * 1024);
        fs.Seek(inicio, SeekOrigin.Begin);
        using (var sr = new StreamReader(fs)) txt = sr.ReadToEnd();
      }
      txt = Regex.Replace(txt, "\x1b\\[[0-9;]*m", "");
      var valores = new List<double>();
      foreach (Match m in Regex.Matches(txt, @"([\d.]+) fps,[^\n]*?(\d+) draws")) {
        int draws = int.Parse(m.Groups[2].Value);
        if (draws > 3000) valores.Add(double.Parse(m.Groups[1].Value,
          System.Globalization.CultureInfo.InvariantCulture));
      }
      if (valores.Count < 5) return null;
      valores.Sort();
      return valores[valores.Count / 2];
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
    Color c = !Enabled ? Color.FromArgb(60, 60, 74)
      : pressionado ? ControlPaint.Dark(CorFundo, 0.15f)
      : hover ? ControlPaint.Light(CorFundo, 0.18f) : CorFundo;
    using (var caminho = Tema.Arredondado(r, Height / 2))
    using (var pincel = new System.Drawing.Drawing2D.LinearGradientBrush(r, c,
        ControlPaint.Dark(c, 0.25f), 90f)) {
      g.FillPath(pincel, caminho);
    }
    var cor = Enabled ? CorTexto : Tema.Suave;
    TextRenderer.DrawText(g, Text, Font, r, cor,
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
    float escala = Height / 48f;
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

// card de port com arte em gradiente
class CardPort : Control {
  public string Nome, Sub, Versao, Selo, FpsTexto, DataFps, AtualizadoTexto;
  public Color Cor1, Cor2;
  public BotaoPilula BotaoJogar;
  bool hover;
  public CardPort() {
    SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
      ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    Size = new Size(316, 260);
    BotaoJogar = new BotaoPilula();
    BotaoJogar.Text = "▶  JOGAR";
    BotaoJogar.Size = new Size(118, 42);
    BotaoJogar.Location = new Point(20, 212);
    Controls.Add(BotaoJogar);
  }
  protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); }
  protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics;
    Tema.Suavizar(g);
    g.Clear(Tema.Fundo);
    float e2 = Math.Min(Width / 316f, Height / 260f);
    var r = new Rectangle(0, 0, Width - 1, Height - 1);
    using (var caminho = Tema.Arredondado(r, (int)(10 * e2))) {
      using (var pincel = new SolidBrush(hover ? Tema.CartaoHover : Tema.Cartao))
        g.FillPath(pincel, caminho);
      var arte = new Rectangle(0, 0, Width - 1, (int)(106 * e2));
      g.SetClip(caminho);
      using (var pincel = new System.Drawing.Drawing2D.LinearGradientBrush(arte, Cor1, Cor2, 35f))
        g.FillRectangle(pincel, arte);
      using (var pincel = new SolidBrush(Color.FromArgb(70, 255, 255, 255)))
        g.FillEllipse(pincel, Width - 118 * e2, 14 * e2, 76 * e2, 76 * e2);
      using (var caneta = new Pen(Color.FromArgb(60, 255, 255, 255), 2 * e2))
        for (int i = 0; i < 4; i++)
          g.DrawLine(caneta, 0, (78 + i * 11) * e2, Width, (62 + i * 11) * e2);
      using (var fonte = new Font("Segoe UI", 54 * e2, FontStyle.Bold))
      using (var pincel = new SolidBrush(Color.FromArgb(52, 255, 255, 255)))
        g.DrawString("VI", fonte, pincel, 14 * e2, 8 * e2);
      g.ResetClip();
      using (var caneta = new Pen(hover ? Tema.Dourado : Tema.Borda, hover ? 2 : 1))
        g.DrawPath(caneta, caminho);
    }
    if (!string.IsNullOrEmpty(Selo)) {
      using (var fonte = Tema.F(8.5f * e2, true)) {
        var tam = g.MeasureString(Selo, fonte);
        var rs = new RectangleF(Width - tam.Width - 28 * e2, 14 * e2,
          tam.Width + 16 * e2, 22 * e2);
        using (var caminho = Tema.Arredondado(Rectangle.Round(rs), (int)(11 * e2)))
        using (var pincel = new SolidBrush(Color.FromArgb(190, 20, 18, 24)))
          g.FillPath(pincel, caminho);
        using (var pincel = new SolidBrush(Tema.Dourado))
        using (var formato = new StringFormat()) {
          formato.Alignment = StringAlignment.Center;
          formato.LineAlignment = StringAlignment.Center;
          g.DrawString(Selo, fonte, pincel, rs, formato);
        }
      }
    }
    Texto(g, Nome, 17, true, Tema.Texto, 20, 112, 276, 34, e2, false);
    Texto(g, "versão " + Versao + (string.IsNullOrEmpty(DataFps) ? "" : "  ·  medido em " + DataFps),
      10, true, Tema.Dourado, 20, 146, 276, 22, e2, false);
    Texto(g, Sub, 9.5f, false, Tema.Suave, 20, 168, 276, 20, e2, false);
    if (!string.IsNullOrEmpty(AtualizadoTexto))
      Texto(g, AtualizadoTexto, 9, false, Tema.Suave, 20, 188, 276, 20, e2, false);
    if (!string.IsNullOrEmpty(FpsTexto))
      Texto(g, FpsTexto, 10, true, Tema.Texto, 146, 220, 154, 26, e2, true);
  }
  static void Texto(Graphics g, string texto, float tamanho, bool negrito, Color cor,
      float x, float y, float largura, float altura, float escala, bool direita) {
    using (var fonte = Tema.F(tamanho * escala, negrito))
    using (var pincel = new SolidBrush(cor))
    using (var formato = new StringFormat()) {
      formato.LineAlignment = StringAlignment.Center;
      if (direita) formato.Alignment = StringAlignment.Far;
      formato.Trimming = StringTrimming.EllipsisCharacter;
      formato.FormatFlags = StringFormatFlags.NoWrap;
      g.DrawString(texto, fonte, pincel,
        new RectangleF(x * escala, y * escala, largura * escala, altura * escala), formato);
    }
  }
}

class Launcher : Form {
  static readonly string[] Nomes = { "Clancy", "Bogdy", "VODKA-RDNA", "larp-amd", "VODKA (OG)", "larp-more-better" };
  CardPort[] cards = new CardPort[6];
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

    string VersaoClancy() {
    try { return File.ReadAllText(Caminhos.ClancyDir + @"\VERSION").Trim(); } catch { return "?"; }
  }
  string VersaoVodka() {
    try {
      foreach (string l in File.ReadAllLines(Caminhos.VodkaDir + @"\CHANGELOG.md")) {
        var m = Regex.Match(l, @"^##\s+([\d.]+)");
        if (m.Success) return m.Groups[1].Value;
      }
    } catch { }
    return "?";
  }
  string VersaoBogdy() {
    try {
      string t = File.ReadAllText(Caminhos.BogdyDir + @"\README.md");
      var m = Regex.Match(t, @"Bogdy V([\d.]+)");
      if (m.Success) return m.Groups[1].Value;
    } catch { }
    return "?";
  }
  string VersaoLarp() {
    try {
      string t = File.ReadAllText(Caminhos.LarpDir + @"\BUILD.txt");
      var m = Regex.Match(t, @"tag amd-([\d.]+)");
      if (m.Success) return m.Groups[1].Value;
    } catch { }
    return "?";
  }
  string VersaoVodkaOg() {
    try {
      foreach (string l in File.ReadAllLines(Caminhos.VodkaOgDir + @"\CHANGELOG.md")) {
        var m = Regex.Match(l, @"^##\s+([\d.]+)");
        if (m.Success) return m.Groups[1].Value;
      }
    } catch { }
    return "?";
  }
  string VersaoLmb() {
    try {
      string t = File.ReadAllText(Caminhos.LmbDir + @"\bin\BUILD.txt");
      var m = Regex.Match(t, @"version=([\w.-]+)");
      if (m.Success) return m.Groups[1].Value;
    } catch { }
    return "?";
  }
  string[] Versoes() { return new[] { VersaoClancy(), VersaoBogdy(), VersaoVodka(), VersaoLarp(), VersaoVodkaOg(), VersaoLmb() }; }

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
  void Log(string msg) {
    if (InvokeRequired) { BeginInvoke(new Action<string>(Log), msg); return; }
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
    Rotulo(p, titulo, 36, 26, 24, true, Tema.Texto);
    Rotulo(p, sub, 38, 74, 10.5f, false, Tema.Suave);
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
  // "2.7" e "2.7.0" sao a mesma versao
  static bool MesmaVersao(string a, string b) {
    if (a == b) return true;
    string[] pa = a.Split('.'), pb = b.Split('.');
    int n = Math.Max(pa.Length, pb.Length);
    for (int i = 0; i < n; i++) {
      string x = i < pa.Length ? pa[i] : "0";
      string y = i < pb.Length ? pb[i] : "0";
      int xi, yi;
      if (int.TryParse(x, out xi) && int.TryParse(y, out yi)) { if (xi != yi) return false; }
      else if (x != y) return false;
    }
    return true;
  }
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

  // ---------- pagina Jogar ----------
  Panel PaginaJogar() {
    var p = new Panel();
    p.BackColor = Tema.Fundo;
    TituloPagina(p, "Jogar", "Seis ports, um save. Escolha e entre em Leonida.");
    var atualizarTodos = new BotaoPilula();
    atualizarTodos.Text = "⟳  Atualizar todos os ports";
    atualizarTodos.CorFundo = Tema.Roxo;
    atualizarTodos.Size = new Size(300, 46);
    atualizarTodos.Location = new Point(708, 30);
    atualizarTodos.Click += (s, e) => AtualizarTodos();
    p.Controls.Add(atualizarTodos);
    string[] subs = {
      "o mais rápido medido no seu PC",
      "carregamento rápido · menu F1",
      "Prepare Shaders após atualizar",
      "feito para AMD · F9 / F10",
      "AMD experimental · FSR",
      "build única RX 6000+ · F10 / F9"
    };
    string[] selos = { "MAIS RÁPIDO", "TOP 4 · PORTWATCH", "TOP 5 · PORTWATCH",
      "AMD", "TOP 2 · PORTWATCH", "TOP 3 · PORTWATCH" };
    Color[,] cores = {
      { Color.FromArgb(124, 58, 237), Color.FromArgb(255, 45, 120) },
      { Color.FromArgb(255, 122, 26), Color.FromArgb(214, 40, 57) },
      { Color.FromArgb(13, 148, 136), Color.FromArgb(45, 129, 255) },
      { Color.FromArgb(220, 38, 38), Color.FromArgb(124, 58, 237) },
      { Color.FromArgb(45, 129, 255), Color.FromArgb(0, 200, 220) },
      { Color.FromArgb(16, 185, 129), Color.FromArgb(232, 190, 84) }
    };
    EventHandler[] cliques = {
      (s, e) => Abrir(Caminhos.ClancyDir + @"\Clancy Launcher.exe", Caminhos.ClancyDir, ""),
      (s, e) => Abrir("cmd.exe", Caminhos.BogdyDir, @"/c """ + Caminhos.BogdyDir + @"\ABRIR-BOGDY.cmd"""),
      (s, e) => Abrir(Caminhos.VodkaDir + @"\vodka-launcher.exe", Caminhos.VodkaDir, ""),
      (s, e) => Abrir("cmd.exe", Caminhos.LarpDir, @"/c """ + Caminhos.LarpDir + @"\series-s.cmd"""),
      (s, e) => Abrir(Caminhos.VodkaOgDir + @"\vodka-launcher.exe", Caminhos.VodkaOgDir, ""),
      (s, e) => Abrir(Caminhos.LmbDir + @"\larp-launcher.exe", Caminhos.LmbDir, "")
    };
    string[] versoes = Versoes();
    for (int i = 0; i < 6; i++) {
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
        if (salvo != null) card.AtualizadoTexto = FormatarAtualizado(salvo);
        else if (nomePort == "larp-amd") {
          // sem fonte oficial: data local da instalacao (BUILD.txt)
          string build = Caminhos.LarpDir + @"\BUILD.txt";
          DateTime quando = File.Exists(build) ? File.GetLastWriteTime(build)
            : Directory.GetLastWriteTime(Caminhos.LarpDir);
          Config.AtualizadoSalvo[nomePort] = versoes[i] + "|" + quando.ToString("yyyy-MM-dd HH:mm");
          try { Config.Salvar(); } catch { }
          card.AtualizadoTexto = FormatarAtualizado(Config.AtualizadoSalvo[nomePort]);
        } else card.AtualizadoTexto = "verificando data da atualização...";
      }
      if (instalado) {
        card.BotaoJogar.Text = "▶  JOGAR";
        card.BotaoJogar.AoClicar = () => cliques[indicePort](null, EventArgs.Empty);
      } else if (nomePort == "larp-amd") {
        card.BotaoJogar.Text = "Sem fonte oficial";
        card.BotaoJogar.CorFundo = Color.FromArgb(60, 60, 74);
        card.BotaoJogar.AoClicar = () => MessageBox.Show(
          "O larp-amd saiu do GitHub por DMCA e nao tem fonte oficial ativa.\r\n" +
          "Por seguranca, o launcher nao baixa ele automaticamente de espelhos.",
          "GTA 6 - Ports");
      } else {
        card.BotaoJogar.Text = "⬇  BAIXAR";
        card.BotaoJogar.CorFundo = Tema.Roxo;
        card.BotaoJogar.AoClicar = () => BaixarPort(nomePort);
      }
      cards[i] = card;
      p.Controls.Add(card);
    }
    var fps = new BotaoPilula();
    fps.Text = "Recalcular FPS dos logs";
    fps.CorFundo = Color.FromArgb(36, 37, 44);
    fps.Size = new Size(260, 42);
    fps.Location = new Point(36, 662);
    fps.Click += (s, e) => MostrarFps();
    p.Controls.Add(fps);
    Rotulo(p, "Média do mundo aberto nos logs de cada port, salva no launcher.",
      316, 674, 9.5f, false, Tema.Suave);
    return p;
  }
  void MostrarFps() {
    string bogdyLog = null;
    try {
      var logs = Directory.GetFiles(Caminhos.LocalAppData + @"\VIctoryBogdy\amd-preload-v1\logs", "*-runtime.log");
      Array.Sort(logs, (x, y) => File.GetLastWriteTime(y).CompareTo(File.GetLastWriteTime(x)));
      foreach (string l in logs) {
        if (Util.FpsMediano(l).HasValue) { bogdyLog = l; break; }
      }
    } catch { }
    string[] arquivosLog = {
      Caminhos.ClancyDir + @"\logs\play.log",
      bogdyLog,
      Caminhos.AppData + @"\app.vglalala.vodka-rdna\logs\launcher.log",
      Caminhos.LarpDir + @"\logs\play.log",
      Caminhos.AppData + @"\app.skuza.vodka\logs\launcher.log",
      Caminhos.LmbDir + @"\logs\play.log"
    };
    bool mudou = false;
    for (int i = 0; i < 6; i++) {
      double? fps = arquivosLog[i] == null ? null : Util.FpsMediano(arquivosLog[i]);
      if (fps.HasValue) {
        string valor = fps.Value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        string data = File.GetLastWriteTime(arquivosLog[i]).ToString("dd/MM");
        string salvo = valor + "|" + data;
        if (!Config.FpsSalvo.ContainsKey(Nomes[i]) || Config.FpsSalvo[Nomes[i]] != salvo) {
          Config.FpsSalvo[Nomes[i]] = salvo;
          mudou = true;
        }
        cards[i].FpsTexto = "Média: " + valor.Replace(".", ",") + " FPS"; cards[i].DataFps = data;
      } else if (Config.FpsSalvo.ContainsKey(Nomes[i])) {
        string[] partes = Config.FpsSalvo[Nomes[i]].Split('|');
        cards[i].FpsTexto = "Média: " + partes[0].Replace(".", ",") + " FPS"; cards[i].DataFps = partes[1];
      } else {
        cards[i].FpsTexto = "sem medição ainda";
      }
      cards[i].Invalidate();
    }
    if (mudou) { try { Config.Salvar(); } catch { } }
  }

  List<Campo> DefinirCampos(string port) {
    var lista = new List<Campo>();
    string[] resolucoes = { "1920x1080", "2560x1440", "3440x1440" };
    string[] densidades = { "25%", "35%", "50%", "75%", "100%" };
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
      lista.Add(new Campo("Ultrawide", Caminhos.VodkaJson, "ultrawide", new[] { "true", "false" }) { Json = true, JsonBool = true });
      lista.Add(new Campo("VSync", Caminhos.VodkaJson, "vsync", new[] { "true", "false" }) { Json = true, JsonBool = true });
      lista.Add(new Campo("Upscaler", Caminhos.VodkaSettings, "upscaler", new[] { "fsr", "xess" }));
      lista.Add(new Campo("Versao do FSR", Caminhos.VodkaSettings, "fsr_version", new[] { "4", "3.1" }));
      lista.Add(new Campo("Gerador (FSR/XeSS)", Caminhos.VodkaSettings, "frame_generator", new[] { "fsr", "xess" }));
      lista.Add(new Campo("Geracao de quadros", Caminhos.VodkaSettings, "frame_generation", new[] { "off", "2x" }));
      lista.Add(new Campo("Pedestres", Caminhos.VodkaSettings, "crowd_density", densidades));
      lista.Add(new Campo("Transito", Caminhos.VodkaSettings, "traffic_density", densidades));
      lista.Add(new Campo("Distancia de desenho", Caminhos.VodkaSettings, "draw_scale", densidades));
    } else if (port == "VODKA (OG)") {
      lista.Add(new Campo("Console", Caminhos.VodkaOgJson, "console", new[] { "series-s", "series-x" }) { Json = true });
      lista.Add(new Campo("Resolucao", Caminhos.VodkaOgJson, "resolution",
        new[] { "default", "1920x1080", "2560x1440", "3440x1440" }) { Json = true });
      lista.Add(new Campo("Ultrawide", Caminhos.VodkaOgJson, "ultrawide", new[] { "true", "false" }) { Json = true, JsonBool = true });
      lista.Add(new Campo("VSync", Caminhos.VodkaOgJson, "vsync", new[] { "true", "false" }) { Json = true, JsonBool = true });
      lista.Add(new Campo("Upscaler", Caminhos.VodkaOgSettings, "upscaler", new[] { "fsr", "xess" }));
      lista.Add(new Campo("Gerador (FSR/XeSS)", Caminhos.VodkaOgSettings, "frame_generator", new[] { "fsr", "xess" }));
      lista.Add(new Campo("Geracao de quadros", Caminhos.VodkaOgSettings, "frame_generation", new[] { "off", "2x" }));
      lista.Add(new Campo("Pedestres", Caminhos.VodkaOgSettings, "crowd_density", densidades));
      lista.Add(new Campo("Transito", Caminhos.VodkaOgSettings, "traffic_density", densidades));
      lista.Add(new Campo("Distancia de desenho", Caminhos.VodkaOgSettings, "draw_scale", densidades));
    } else if (port == "larp-more-better") {
      lista.Add(new Campo("Console", Caminhos.LmbToml, "console", new[] { "series-s", "series-x" }) { Toml = true });
      lista.Add(new Campo("Resolucao", Caminhos.LmbToml, "resolution",
        new[] { "match_monitor", "1920x1080", "2560x1440", "3440x1440" }) { Toml = true });
      lista.Add(new Campo("Upscaler", Caminhos.LmbToml, "upscaler", new[] { "fsr", "xess", "off" }) { Toml = true });
      lista.Add(new Campo("Modo do upscaler", Caminhos.LmbToml, "upscaler_mode",
        new[] { "ultra quality", "quality", "balanced", "performance", "ultra performance" }) { Toml = true });
      lista.Add(new Campo("Gerador (FSR/XeSS)", Caminhos.LmbToml, "frame_generator", new[] { "fsr", "xess", "off" }) { Toml = true });
      lista.Add(new Campo("Geracao de quadros", Caminhos.LmbToml, "frame_generation", new[] { "off", "2x" }) { Toml = true });
    } else {
      lista.Add(new Campo("Limite de FPS", Caminhos.LarpOptions, "frame_rate", new[] { "default", "30", "40", "60" }));
      lista.Add(new Campo("Versao do FSR FG", Caminhos.LarpOptions, "fsr_fg_version", new[] { "default", "3.1", "4.0" }));
      lista.Add(new Campo("Nucleos de CPU", Caminhos.LarpOptions, "cpu_cores", new[] { "fast", "free", "title" }));
      lista.Add(new Campo("Espera de pipeline", Caminhos.LarpOptions, "pipeline_wait", new[] { "full", "8", "16" }));
    }
    return lista;
  }

  // ---------- pagina Graficos ----------
  Panel PaginaGraficos() {
    var p = new Panel();
    p.BackColor = Tema.Fundo;
    TituloPagina(p, "Gráficos", "Direto nos arquivos de cada port, com backup ao salvar.");
    int y = 112;
    foreach (string port in Nomes) {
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
    foreach (string port in Nomes) {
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
      if (port == "larp-amd")
        Rotulo(painel, "Upscaler e geração de quadros ficam no menu F10 dentro do jogo (escolha FSR lá).",
          28, cy + 8, 9.5f, false, Tema.Suave);
      if (port == "VODKA (OG)" || port == "larp-more-better")
        Rotulo(painel, "FSR: este port não tem seletor de versão; usa a do runtime dele (a mais nova que ele traz).",
          28, cy + 8, 9.5f, false, Tema.Suave);
    }
    var salvar = new BotaoPilula();
    salvar.Text = "Salvar configurações";
    salvar.Size = new Size(280, 48);
    salvar.Location = new Point(282, 648);
    salvar.Click += (s, e) => SalvarGraficos();
    p.Controls.Add(salvar);
    MostrarPainelGrafico("Clancy");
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
    var arquivos = new HashSet<string>();
    foreach (Campo c in camposPorPort[portGraficoAtual]) arquivos.Add(c.Arquivo);
    foreach (string a in arquivos) Util.Backup(a);
    foreach (Campo c in camposPorPort[portGraficoAtual]) c.Salvar();
    Log("Configuracoes do " + portGraficoAtual + " salvas (backup guardado).");
    MessageBox.Show("Configuracoes do " + portGraficoAtual + " salvas.\r\nBackup da config antiga guardado ao lado do arquivo.", "GTA 6 - Ports");
  }

  // ---------- pagina Atualizacoes ----------
  Panel PaginaAtualizacoes() {
    var p = new Panel();
    p.BackColor = Tema.Fundo;
    TituloPagina(p, "Atualizações", "Fontes oficiais, sem navegador. Save, mods e configs preservados.");
    string[] versoes = Versoes();
    for (int i = 0; i < 6; i++) {
      string nome = Nomes[i];
      var linha = new Panel();
      linha.Location = new Point(36, 108 + i * 76);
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
      if (nome == "Clancy" || nome == "larp-more-better") {
        bs.Text = "Shaders na 1ª abertura";
        bs.CorFundo = Color.FromArgb(60, 60, 74);
        bs.AoClicar = () => MessageBox.Show(
          "O " + nome + " não tem um modo oficial de preparar os shaders antes de jogar.\r\n" +
          "Ele compila na primeira abertura de cada versão (demora, uma vez só) e depois abre rápido.",
          "GTA 6 - Ports");
      } else {
        bs.Text = "Preparar shaders";
        bs.CorFundo = Tema.Roxo;
        bs.AoClicar = () => PrepararShaders(nome);
      }
      linha.Controls.Add(bs);
    }
    var verificar = new BotaoPilula();
    verificar.Text = "Verificar atualizações";
    verificar.Size = new Size(300, 50);
    verificar.Location = new Point(36, 576);
    verificar.Click += (s, e) => new Thread(VerificarAtualizacoes).Start();
    p.Controls.Add(verificar);
    Rotulo(p, "larp-amd: sem fonte oficial ativa (saiu do GitHub por DMCA) — verificação só informativa.",
      360, 592, 9.5f, false, Tema.Suave);
    return p;
  }

    // devolve {versao, urlZip, urlHash, publicadoEmIso} da release mais nova
  string[] ReleaseGithub(string repo, string padraoZip) {
    string json = Util.BaixarTexto("https://api.github.com/repos/" + repo + "/releases/latest");
    string tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
    string publicado = Regex.Match(json, "\"published_at\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
    string zip = "", hash = "";
    foreach (Match m in Regex.Matches(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"")) {
      string url = m.Groups[1].Value;
      string nome = url.Substring(url.LastIndexOf('/') + 1);
      if (Regex.IsMatch(nome, padraoZip)) zip = url;
      if (nome.EndsWith(".sha256") || nome == "SHA256SUMS.txt") hash = url;
    }
    return new[] { tag.TrimStart('v'), zip, hash, publicado };
  }
  string[] ReleaseBogdy() {
    string json = Util.BaixarTexto(
      "https://git.victorybogdy.com/api/v1/repos/victory-bogdy/victory-bogdy/releases?limit=10");
    // primeira release vX.Y.Z (pula as do launcher)
    foreach (Match m in Regex.Matches(json, "\"tag_name\"\\s*:\\s*\"(v[\\d.]+)\"")) {
      string tag = m.Groups[1].Value;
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
      partes.Sort();
      string publicado = Regex.Match(trecho, "\"published_at\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
      return new[] { tag.TrimStart('v'), string.Join("|", partes.ToArray()), hash, publicado };
    }
    return new[] { "?", "", "", "" };
  }
  string[] ReleaseLmb() {
    string json = Util.BaixarTexto(
      "https://git.gtahub.st/api/v1/repos/larp-more-better/larp-more-better/releases?limit=1");
    string tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
    string publicado = Regex.Match(json, "\"published_at\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
    var partes = new List<string>();
    string hash = "";
    foreach (Match u in Regex.Matches(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"")) {
      string url = u.Groups[1].Value;
      if (url.Contains(".zip.00")) partes.Add(url);
      if (url.EndsWith(".SHA256SUMS.txt")) hash = url;
    }
    partes.Sort();
    return new[] { tag.TrimStart('v'), string.Join("|", partes.ToArray()), hash, publicado };
  }
  void VerificarAtualizacoes() {
    try {
      Log("Verificando atualizacoes nas fontes oficiais...");
      var fontes = new Dictionary<string, Func<string[]>> {
        { "Clancy", () => ReleaseGithub("ka1qux/clancy-larp", @"^Clancy-[\d.]+\.zip$") },
        { "Bogdy", ReleaseBogdy },
        { "VODKA-RDNA", () => ReleaseGithub("VGLALALA/vodka-rdna", @"^vodka-rdna-win64\.zip$") },
        { "VODKA (OG)", () => ReleaseGithub("skuza-oss/vodka", @"^vodka-win64\.zip$") },
        { "larp-more-better", ReleaseLmb }
      };
      string[] nomes = { "Clancy", "Bogdy", "VODKA-RDNA", "VODKA (OG)", "larp-more-better" };
      string[] instaladas = { VersaoClancy(), VersaoBogdy(), VersaoVodka(), VersaoVodkaOg(), VersaoLmb() };
      for (int i = 0; i < 5; i++) {
        string nome = nomes[i];
        try {
          string[] rel = fontes[nome]();
          infoUpdate[nome] = rel;
          bool nova = !MesmaVersao(rel[0], instaladas[i]) && rel[1] != "";
          // data da versao instalada: se ela e a mais nova, a fonte diz quando saiu
          if (MesmaVersao(rel[0], instaladas[i]) && rel.Length > 3 && rel[3] != "")
            RegistrarAtualizado(nome, instaladas[i], rel[3]);
          BeginInvoke(new Action(() => MostrarAtualizadoNoCard(nome, instaladas[i])));
          BeginInvoke(new Action(() => {
            rotuloUpdate[nome].Text = "instalada: " + instaladas[i] + "   mais nova: " + rel[0] +
              (nova ? "  (tem atualizacao!)" : "  (atualizado)");
            rotuloUpdate[nome].ForeColor = nova ? Tema.Dourado : Tema.Suave;
            botaoUpdate[nome].Enabled = nova; botaoUpdate[nome].Invalidate();
            if (nova) {
              int indiceCard = Array.IndexOf(Nomes, nome);
              string faltandoCard2;
              if (indiceCard >= 0 && PastaOk(nome, out faltandoCard2)) {
                cards[indiceCard].BotaoJogar.Text = "⬇  ATUALIZAR";
                cards[indiceCard].BotaoJogar.CorFundo = Tema.Roxo;
                cards[indiceCard].BotaoJogar.AoClicar = () => AtualizarPort(nome);
                cards[indiceCard].BotaoJogar.Invalidate();
              }
            }
          }));
          Log(nome + ": instalada " + instaladas[i] + ", mais nova " + rel[0]);
        } catch (Exception ex) {
          Log(nome + ": nao consegui verificar (" + ex.Message + ")");
          string instalada = instaladas[i];
          BeginInvoke(new Action(() => MostrarAtualizadoNoCard(nome, instalada)));
        }
      }
      BeginInvoke(new Action(() =>
        rotuloUpdate["larp-amd"].Text = "instalada: " + VersaoLarp() + "   (sem fonte oficial)"));
      Log("Verificacao pronta.");
    } catch (Exception ex) {
      Log("Erro na verificacao: " + ex.Message);
    }
  }
  // dispara o mecanismo oficial de preparar shaders do proprio port,
  // numa janela de terminal visivel com o progresso dele
  void PrepararShaders(string nome) {
    if (Util.JogoAberto()) {
      MessageBox.Show("O jogo esta aberto. Feche o jogo antes de preparar os shaders.", "GTA 6 - Ports");
      return;
    }
    string faltando;
    if (!PastaOk(nome, out faltando)) {
      MessageBox.Show("O " + nome + " nao esta instalado (falta " + faltando + ").", "GTA 6 - Ports");
      return;
    }
    var resposta = MessageBox.Show(
      "Preparar os shaders do " + nome + " agora?\r\n\r\n" +
      "Isso usa o mecanismo oficial do proprio port, sem abrir o jogo. " +
      "Pode demorar vários minutos e o PC fica bem ocupado; só precisa uma vez " +
      "por versão do port e do driver da placa. O progresso aparece na janela que vai abrir.",
      "Preparar shaders - " + nome, MessageBoxButtons.YesNo, MessageBoxIcon.Information);
    if (resposta != DialogResult.Yes) return;
    try {
      var psi = new ProcessStartInfo();
      psi.UseShellExecute = true;
      if (nome == "Bogdy") {
        // PREPARAR.cmd oficial do Bogdy; pwsh portatil da pasta dele entra no PATH
        psi.FileName = "cmd.exe";
        psi.Arguments = "/c set PATH=" + Caminhos.BogdyDir + "\\pwsh;%PATH% && \"" +
          Caminhos.BogdyDir + "\\PREPARAR.cmd\" && pause";
        psi.WorkingDirectory = Caminhos.BogdyDir;
      } else {
        string exe = nome == "larp-amd" ? Caminhos.LarpDir + "\\bin\\larp.exe"
          : nome == "VODKA (OG)" ? Caminhos.VodkaOgDir + "\\vodka.exe"
          : Caminhos.VodkaDir + "\\vodka.exe";
        psi.FileName = "cmd.exe";
        psi.Arguments = "/c \"" + exe + "\" prepare-shaders \"" + Caminhos.JogoDir +
          "\" --pipelines && pause";
        psi.WorkingDirectory = Path.GetDirectoryName(exe);
      }
      Process.Start(psi);
      Log(nome + ": preparando shaders pelo mecanismo oficial do port (janela de progresso aberta).");
    } catch (Exception ex) {
      MessageBox.Show("Nao consegui iniciar a preparacao: " + ex.Message, "GTA 6 - Ports");
    }
  }
  void AtualizarPort(string nome) {
    if (Util.JogoAberto()) {
      MessageBox.Show("O jogo esta aberto. Feche o jogo antes de atualizar.", "GTA 6 - Ports");
      return;
    }
    if (!infoUpdate.ContainsKey(nome)) return;
    botaoUpdate[nome].Enabled = false; botaoUpdate[nome].Invalidate();
    new Thread(() => {
      try {
        InstalarAtualizacao(nome, infoUpdate[nome]);
        BeginInvoke(new Action(() => RecarregarPaginas()));
      } catch (Exception ex) { Log(nome + ": ERRO na atualizacao - " + ex.Message); }
    }).Start();
  }
  void InstalarAtualizacao(string nome, string[] rel) {
    string versao = rel[0];
    string pasta = nome == "Clancy" ? Caminhos.ClancyDir
      : nome == "Bogdy" ? Caminhos.BogdyDir
      : nome == "VODKA (OG)" ? Caminhos.VodkaOgDir
      : nome == "larp-more-better" ? Caminhos.LmbDir : Caminhos.VodkaDir;
    string temp = Path.Combine(Path.GetTempPath(), "gta6-update-" + nome);
    if (Directory.Exists(temp)) Directory.Delete(temp, true);
    Directory.CreateDirectory(temp);
    string zip = Path.Combine(temp, "pacote.zip");
    Log(nome + ": baixando versao " + versao + "...");
    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
    using (var wc = new WebClient()) {
      wc.Headers.Add("User-Agent", "GTA6-Ports-Launcher");
      if (rel[1].Contains("|")) {
        // Bogdy: ZIP em partes, junta na ordem
        using (var saida = File.Create(zip)) {
          foreach (string parte in rel[1].Split('|')) {
            Log(nome + ": baixando parte " + parte.Substring(parte.LastIndexOf('/') + 1));
            byte[] dados = wc.DownloadData(parte);
            saida.Write(dados, 0, dados.Length);
          }
        }
      } else {
        wc.DownloadFile(rel[1], zip);
      }
    }
    if (rel[2] != "") {
      Log(nome + ": conferindo assinatura SHA-256...");
      string esperado = Util.BaixarTexto(rel[2]).ToLower();
      string calculado = Util.Sha256(zip);
      if (!esperado.Contains(calculado))
        throw new Exception("assinatura nao bate, atualizacao cancelada por seguranca");
      Log(nome + ": assinatura confere.");
    }
    // preserva save, mods e configs
    string[] preservar = nome == "Clancy"
      ? new[] { "mods", "data", "launcher.ini", "backups" }
      : nome == "Bogdy"
      ? new[] { "mods", "data", "ABRIR-BOGDY.cmd", "pwsh", "game-folder.txt" }
      : nome == "larp-more-better"
      ? new[] { "data", "lmb.toml" }
      : nome == "VODKA (OG)"
      ? new[] { "mods", "data" }
      : new[] { "mods", "mods-src" };
    string guarda = Path.Combine(temp, "preservar");
    Directory.CreateDirectory(guarda);
    foreach (string item in preservar) {
      string origem = Path.Combine(pasta, item);
      if (Directory.Exists(origem)) Util.CopiarPasta(origem, Path.Combine(guarda, item));
      else if (File.Exists(origem)) File.Copy(origem, Path.Combine(guarda, item), true);
    }
    if (Directory.Exists(pasta) && Directory.GetFiles(pasta).Length > 0) {
      string backup = pasta + "-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
      Log(nome + ": backup em " + backup);
      Util.CopiarPasta(pasta, backup);
    }
    Directory.CreateDirectory(pasta);
    Log(nome + ": instalando...");
    using (var arquivo = ZipFile.OpenRead(zip)) {
      foreach (var entrada in arquivo.Entries) {
        if (entrada.FullName.EndsWith("/")) continue;
        string nomeEntrada = entrada.FullName;
        if (nome == "larp-more-better") {
          int barra = nomeEntrada.IndexOf('/');
          if (barra > 0) nomeEntrada = nomeEntrada.Substring(barra + 1);
          if (nomeEntrada == "") continue;
        }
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
    // restaura preservados (mods do Bogdy: mantem os do Marcio por cima)
    foreach (string item in preservar) {
      string origem = Path.Combine(guarda, item);
      string destino = Path.Combine(pasta, item);
      if (Directory.Exists(origem)) Util.CopiarPasta(origem, destino);
      else if (File.Exists(origem)) File.Copy(origem, destino, true);
    }
    RegistrarAtualizado(nome, versao, rel.Length > 3 ? rel[3] : "");
    Log(nome + ": atualizado para " + versao + "! Save, mods e configs preservados.");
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
      "e para a pasta save-mestre, sempre com backup antes de trocar.",
      32, 66, 11, false, Tema.Suave);
    var b = new BotaoPilula();
    b.Text = "Sincronizar save agora";
    b.Size = new Size(320, 52);
    b.Location = new Point(32, 148);
    b.Click += (s, e) => new Thread(SincronizarSave).Start();
    caixa.Controls.Add(b);
    return p;
  }

    void SincronizarSave() {
    try {
      if (Util.JogoAberto()) { Log("Save: feche o jogo antes de sincronizar."); return; }
      var pastas = new Dictionary<string, string> {
        { "Clancy", Caminhos.ClancyDir + @"\data\7952987A\saves" },
        { "Bogdy", Caminhos.LocalAppData + @"\VIctoryBogdy\data\7952987A\saves" },
        { "VODKA", Caminhos.JogoDir + @"\data\7952987A\saves" },
        { "larp-amd", Caminhos.LarpDir + @"\data\7952987A\saves" },
        { "VODKA (OG)", Caminhos.VodkaOgDir + @"\data\7952987A\saves" },
        { "larp-more-better", Caminhos.LmbDir + @"\data\7952987A\saves" },
        { "save-mestre", Caminhos.JogoDir + @"\save-mestre\7952987A\saves" }
      };
      string fonteNome = null, fontePasta = null;
      DateTime maisNovo = DateTime.MinValue;
      foreach (var kv in pastas) {
        if (!Directory.Exists(kv.Value)) continue;
        foreach (string f in Directory.GetFiles(kv.Value, "*", SearchOption.AllDirectories)) {
          var t = File.GetLastWriteTime(f);
          if (t > maisNovo) { maisNovo = t; fonteNome = kv.Key; fontePasta = kv.Value; }
        }
      }
      if (fontePasta == null) { Log("Save: nenhum save encontrado."); return; }
      Log("Save mais novo: " + fonteNome + " (" + maisNovo.ToString("dd/MM HH:mm") + ")");
      string carimbo = DateTime.Now.ToString("yyyyMMdd-HHmmss");
      foreach (var kv in pastas) {
        if (kv.Value == fontePasta) continue;
        if (Directory.Exists(kv.Value))
          Util.CopiarPasta(kv.Value, kv.Value + "-backup-" + carimbo);
        Util.CopiarPasta(fontePasta, kv.Value);
        Log("Save copiado para " + kv.Key);
      }
      Log("Save sincronizado em todos os ports.");
    } catch (Exception ex) { Log("Save: ERRO - " + ex.Message); }
  }



  // verifica e atualiza todos os ports instalados, em sequencia
  void AtualizarTodos() {
    if (Util.JogoAberto()) {
      MessageBox.Show("O jogo esta aberto. Feche o jogo antes de atualizar.", "GTA 6 - Ports");
      return;
    }
    new Thread(() => {
      var atualizados = new List<string>();
      var atuais = new List<string>();
      var falhas = new List<string>();
      Log("Atualizar todos: verificando nas fontes oficiais...");
      var fontes = new Dictionary<string, Func<string[]>> {
        { "Clancy", () => ReleaseGithub("ka1qux/clancy-larp", @"^Clancy-[\d.]+\.zip$") },
        { "Bogdy", ReleaseBogdy },
        { "VODKA-RDNA", () => ReleaseGithub("VGLALALA/vodka-rdna", @"^vodka-rdna-win64\.zip$") },
        { "VODKA (OG)", () => ReleaseGithub("skuza-oss/vodka", @"^vodka-win64\.zip$") },
        { "larp-more-better", ReleaseLmb }
      };
      string[] instaladas = Versoes();
      for (int i = 0; i < Nomes.Length; i++) {
        string nome = Nomes[i];
        string faltando;
        if (!PastaOk(nome, out faltando)) {
          Log("Atualizar todos: " + nome + " nao instalado, pulado (use o botao Baixar no card).");
          continue;
        }
        if (nome == "larp-amd") {
          Log("Atualizar todos: larp-amd sem fonte oficial ativa, pulado.");
          atuais.Add(nome + " (sem fonte oficial)");
          continue;
        }
        try {
          string[] rel = fontes[nome]();
          infoUpdate[nome] = rel;
          if (MesmaVersao(rel[0], instaladas[i]) || rel[1] == "") {
            if (MesmaVersao(rel[0], instaladas[i]) && rel.Length > 3 && rel[3] != "")
              RegistrarAtualizado(nome, instaladas[i], rel[3]);
            Log("Atualizar todos: " + nome + " ja esta na " + instaladas[i] + ".");
            atuais.Add(nome + " " + instaladas[i]);
          } else {
            Log("Atualizar todos: " + nome + " " + instaladas[i] + " -> " + rel[0] + ", baixando...");
            InstalarAtualizacao(nome, rel);
            atualizados.Add(nome + " " + rel[0]);
          }
        } catch (Exception ex) {
          Log("Atualizar todos: " + nome + " FALHOU - " + ex.Message);
          falhas.Add(nome + ": " + ex.Message);
        }
      }
      string resumo = "Atualizados: " + (atualizados.Count == 0 ? "nenhum" : string.Join(", ", atualizados.ToArray())) +
        "\r\nJa atuais: " + (atuais.Count == 0 ? "nenhum" : string.Join(", ", atuais.ToArray())) +
        "\r\nFalhas: " + (falhas.Count == 0 ? "nenhuma" : string.Join("; ", falhas.ToArray()));
      Log("Atualizar todos pronto. " + resumo.Replace("\r\n", " | "));
      BeginInvoke(new Action(() => {
        RecarregarPaginas();
        if (atualizados.Count == 0 && falhas.Count == 0)
          MessageBox.Show("Todos os ports já estão atualizados", "Atualizar todos os ports");
        else
          MessageBox.Show(resumo, "Atualizar todos os ports");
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
        string[] rel;
        if (nome == "Clancy") rel = ReleaseGithub("ka1qux/clancy-larp", @"^Clancy-[\d.]+\.zip$");
        else if (nome == "Bogdy") rel = ReleaseBogdy();
        else if (nome == "VODKA-RDNA") rel = ReleaseGithub("VGLALALA/vodka-rdna", @"^vodka-rdna-win64\.zip$");
        else if (nome == "VODKA (OG)") rel = ReleaseGithub("skuza-oss/vodka", @"^vodka-win64\.zip$");
        else rel = ReleaseLmb();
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
        BeginInvoke(new Action(() => { RecarregarPaginas(); VerificarTudo(); }));
      } catch (Exception ex) {
        Log(nome + ": ERRO ao baixar - " + ex.Message);
        BeginInvoke(new Action(() => RecarregarPaginas()));
      }
    }).Start();
  }

  // ---------- pagina Pastas ----------
  Dictionary<string, Label> rotuloPasta = new Dictionary<string, Label>();
  Dictionary<string, Label> statusPasta = new Dictionary<string, Label>();
  static readonly string[] ChavesPastas = { "jogo", "Clancy", "Bogdy", "VODKA-RDNA", "larp-amd", "VODKA (OG)", "larp-more-better" };
  static readonly string[] TitulosPastas = { "Pasta do jogo (arquivos originais)", "Clancy", "Bogdy", "VODKA-RDNA", "larp-amd", "VODKA (OG)", "larp-more-better" };

  string[] Essenciais(string chave) {
    string d = Config.Pastas[chave];
    if (chave == "jogo") return new[] {
      Path.Combine(d, "game_scarlett_master.exe"), Path.Combine(d, "pack"), Path.Combine(d, "audio.rpf") };
    if (chave == "Clancy") return new[] {
      Path.Combine(d, "Clancy Launcher.exe"), Path.Combine(d, "launcher.ini") };
    if (chave == "Bogdy") return new[] {
      Path.Combine(d, "victory-amd.exe"), Path.Combine(d, "ABRIR-BOGDY.cmd") };
    if (chave == "larp-amd") return new[] {
      Path.Combine(d, @"bin\larp.exe"), Path.Combine(d, "series-s.cmd") };
    if (chave == "larp-more-better") return new[] {
      Path.Combine(d, "larp-launcher.exe"), Path.Combine(d, "lmb.toml") };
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
      if (Directory.Exists(Caminhos.BogdyDir)) { Util.Backup(bogdyTxt); File.WriteAllText(bogdyTxt, nova); }
      string larpTxt = Path.Combine(Caminhos.LarpDir, "game-dir.txt");
      if (Directory.Exists(Caminhos.LarpDir)) { Util.Backup(larpTxt); File.WriteAllText(larpTxt, nova); }
      if (File.Exists(Caminhos.ClancyIni)) {
        Util.Backup(Caminhos.ClancyIni);
        Util.EscreverIni(Caminhos.ClancyIni, "game_dir", nova);
      }
      foreach (string json in new[] { Caminhos.VodkaJson, Caminhos.VodkaOgJson }) {
        if (File.Exists(json)) {
          Util.Backup(json);
          Util.EscreverJson(json, "gameDir", nova.Replace("\\", "\\\\"), false);
        }
      }
      if (File.Exists(Caminhos.LmbToml)) {
        Util.Backup(Caminhos.LmbToml);
        string txt = File.ReadAllText(Caminhos.LmbToml);
        txt = Regex.Replace(txt, @"(?m)^game_dir\s*=.*$", "game_dir = '" + nova + "'");
        File.WriteAllText(Caminhos.LmbToml, txt, new UTF8Encoding(false));
      }
      Log("Pastas: referencia do jogo atualizada nos ports (backups guardados).");
    } catch (Exception ex) {
      Log("Pastas: erro ao atualizar configs dos ports - " + ex.Message);
    }
  }
  void RecarregarPaginas() {
    int atual = 0;
    for (int i = 0; i < paginas.Length; i++) if (paginas[i].Visible) atual = i;
    var novas = new Panel[] { PaginaJogar(), PaginaGraficos(), PaginaAtualizacoes(), PaginaSave(), paginas[4], paginas[5] };
    for (int i = 0; i < 4; i++) {
      Controls.Remove(paginas[i]);
      paginas[i].Dispose();
      paginas[i] = novas[i];
      paginas[i].Location = new Point(236, 5);
      paginas[i].Size = new Size(1044, 716);
      Controls.Add(paginas[i]);
    }
    MostrarPagina(atual);
    AplicarEscala();
    MostrarFps();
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
      Rotulo(linha, TitulosPastas[i], 24, 8, 12, true, Tema.Texto);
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
    verificar.Size = new Size(260, 50);
    verificar.Location = new Point(36, 620);
    verificar.Click += (s, e) => VerificarTudo();
    p.Controls.Add(verificar);
    Rotulo(p, "Trocar a pasta do jogo atualiza a referência nas configs dos ports, com backup.",
      320, 636, 9.5f, false, Tema.Suave);
    return p;
  }

  // ---------- pagina Mods ----------
  string portModsAtual = "Clancy";
  Panel painelListaMods;
  Dictionary<string, NavItem> botoesPortMods = new Dictionary<string, NavItem>();

  string PastaMods(string port) {
    return Path.Combine(Config.Pastas[port], "mods");
  }
  bool PortTemMods(string port) {
    return port != "larp-amd" && port != "larp-more-better";
  }
  Panel PaginaMods() {
    var p = new Panel();
    p.BackColor = Tema.Fundo;
    TituloPagina(p, "Mods", "Ligar e desligar renomeando para .off.");
    int y = 112;
    foreach (string port in Nomes) {
      string nome = port;
      var item = new NavItem(nome);
      item.Size = new Size(210, 44);
      item.Location = new Point(36, y);
      item.BackColor = Tema.Fundo;
      item.Click += (s, e) => MostrarMods(nome);
      p.Controls.Add(item);
      botoesPortMods[nome] = item;
      y += 52;
    }
    painelListaMods = new Panel();
    painelListaMods.Location = new Point(282, 108);
    painelListaMods.Size = new Size(720, 500);
    painelListaMods.BackColor = Tema.Cartao;
    painelListaMods.AutoScroll = true;
    p.Controls.Add(painelListaMods);
    var adicionar = new BotaoPilula();
    adicionar.Text = "Adicionar mod (.dll/.asi)";
    adicionar.Size = new Size(300, 48);
    adicionar.Location = new Point(282, 628);
    adicionar.Click += (s, e) => AdicionarMod();
    p.Controls.Add(adicionar);
    var abrirPasta = new BotaoPilula();
    abrirPasta.Text = "Abrir pasta de mods";
    abrirPasta.CorFundo = Color.FromArgb(36, 37, 44);
    abrirPasta.Size = new Size(260, 48);
    abrirPasta.Location = new Point(600, 628);
    abrirPasta.Click += (s, e) => {
      string pasta = PastaMods(portModsAtual);
      Directory.CreateDirectory(pasta);
      Abrir("explorer.exe", pasta, "\"" + pasta + "\"");
    };
    p.Controls.Add(abrirPasta);
    MostrarMods("Clancy");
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

  // layout desenhado em 1280x800; escala proporcional ao tamanho da janela
  Dictionary<Control, Rectangle> limitesOriginais = new Dictionary<Control, Rectangle>();
  Dictionary<Control, float> fontesOriginais = new Dictionary<Control, float>();
  void CapturarOriginais(Control pai) {
    foreach (Control c in pai.Controls) {
      if (!limitesOriginais.ContainsKey(c)) {
        limitesOriginais[c] = c.Bounds;
        fontesOriginais[c] = c.Font.Size;
      }
      CapturarOriginais(c);
    }
  }
  void AplicarEscala() {
    CapturarOriginais(this);
    float escala = Math.Min(ClientSize.Width / 1280f, ClientSize.Height / 800f);
    if (escala <= 0) return;
    int ox = (int)((ClientSize.Width - 1280 * escala) / 2);
    int oy = (int)((ClientSize.Height - 800 * escala) / 2);
    var mortos = new List<Control>();
    SuspendLayout();
    foreach (var kv in limitesOriginais) {
      Control c = kv.Key;
      if (c.IsDisposed) { mortos.Add(c); continue; }
      Rectangle o = kv.Value;
      int x = (int)(o.X * escala), y = (int)(o.Y * escala);
      if (c.Parent == this) { x += ox; y += oy; }
      c.Bounds = new Rectangle(x, y,
        Math.Max(1, (int)(o.Width * escala)), Math.Max(1, (int)(o.Height * escala)));
      float tam = fontesOriginais[c] * escala;
      if (Math.Abs(c.Font.Size - tam) > 0.1f)
        c.Font = new Font(c.Font.FontFamily, tam, c.Font.Style);
    }
    foreach (Control c in mortos) { limitesOriginais.Remove(c); fontesOriginais.Remove(c); }
    ResumeLayout();
    Invalidate(true);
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
    Text = "GTA 6 - Meus Ports";
    ClientSize = new Size(1280, 800);
    FormBorderStyle = FormBorderStyle.Sizable;
    MaximizeBox = true;
    MinimizeBox = true;
    MinimumSize = new Size(900, 560);
    StartPosition = FormStartPosition.CenterScreen;
    BackColor = Tema.Fundo;
    AutoScaleMode = AutoScaleMode.None;
    try {
      string ico = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "vi.ico");
      if (File.Exists(ico)) Icon = new Icon(ico);
    } catch { }

    // sidebar
    var sidebar = new Panel();
    sidebar.Location = new Point(0, 0);
    sidebar.Size = new Size(236, 800);
    sidebar.BackColor = Tema.Sidebar;
    Controls.Add(sidebar);
    var logo = new Label();
    logo.Text = "VI";
    logo.Font = new Font("Segoe UI", 44, FontStyle.Bold);
    logo.ForeColor = Tema.Dourado;
    logo.BackColor = Color.Transparent;
    logo.Location = new Point(24, 16);
    logo.AutoSize = false;
    logo.Size = new Size(140, 72);
    sidebar.Controls.Add(logo);
    Rotulo(sidebar, "GTA 6 · PORTS", 28, 94, 10, true, Tema.Texto);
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
    Rotulo(sidebar, "RX 7800 XT · AMD", 28, 716, 9.5f, true, Tema.Suave);
    Rotulo(sidebar, "meta: 30 FPS + FG 2× = 60", 28, 738, 9, false, Tema.Suave);

    // faixa rosa/roxa no topo do conteudo
    var faixa = new Panel();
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
    try {
      string[] partes = Config.Janela.Split(',');
      if (partes.Length == 5) {
        var r = new Rectangle(int.Parse(partes[0]), int.Parse(partes[1]),
          int.Parse(partes[2]), int.Parse(partes[3]));
        if (r.Width >= MinimumSize.Width && r.Height >= MinimumSize.Height &&
            Screen.FromRectangle(r).WorkingArea.IntersectsWith(r)) {
          StartPosition = FormStartPosition.Manual;
          Bounds = r;
          if (partes[4] == "1") WindowState = FormWindowState.Maximized;
        }
      }
    } catch { }
    AplicarEscala();
    MostrarFps();
    new Thread(VerificarAtualizacoes).Start();
    bool jogoEstavaAberto = Util.JogoAberto();
    var relogio = new System.Windows.Forms.Timer();
    relogio.Interval = 10000;
    relogio.Tick += (s, e) => {
      bool aberto = Util.JogoAberto();
      if (jogoEstavaAberto && !aberto) { MostrarFps(); Log("Jogo fechou: FPS medio recalculado dos logs."); }
      jogoEstavaAberto = aberto;
    };
    relogio.Start();
    Log("Launcher pronto. Clancy " + VersaoClancy() + " · Bogdy " + VersaoBogdy() +
      " · VODKA-RDNA " + VersaoVodka() + " · larp-amd " + VersaoLarp() +
      " · VODKA OG " + VersaoVodkaOg() + " · larp-more-better " + VersaoLmb());
  }
  [STAThread]
  static void Main() { Application.EnableVisualStyles(); Application.Run(new Launcher()); }
}
