using System.Globalization;
using System.Net;
using System.Text;
using DenNaesteFerie;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var dansk = CultureInfo.GetCultureInfo("da-DK");
var tidszone = TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Copenhagen", out var tz) ? tz : TimeZoneInfo.Local;

DateTime NuIDanmark() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tidszone);

// "lørdag d. 19. december 2026"
string Dato(DateOnly d) => d.ToString("dddd 'd.' d. MMMM yyyy", dansk);

// Tidspunktet hvor ferien starter (kl. 00:00 dansk tid på første feriedag) som UTC
DateTime StartUtc(Ferie f) =>
    TimeZoneInfo.ConvertTimeToUtc(f.Start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), tidszone);

// ---- Forsiden ----
app.MapGet("/", () =>
{
    var nu = NuIDanmark();
    var idag = DateOnly.FromDateTime(nu);
    var nuvaerende = FerieKalender.NuvaerendeFerie(idag);
    var naeste = FerieKalender.NaesteFerie(idag);
    var dageTil = (int)(StartUtc(naeste) - DateTime.UtcNow).TotalDays;
    var startMs = new DateTimeOffset(StartUtc(naeste)).ToUnixTimeMilliseconds();
    string H(string s) => WebUtility.HtmlEncode(s);

    var html = new StringBuilder();
    html.Append($$"""
        <!doctype html>
        <html lang="da">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <title>Den næste ferie</title>
          <style>
            :root { --bg:#f4f7fb; --kort:#fff; --tekst:#1d2433; --svag:#5b6475; --accent:#e4572e; --linje:#e3e8ef; }
            @media (prefers-color-scheme: dark) {
              :root { --bg:#12151c; --kort:#1c212b; --tekst:#e9edf3; --svag:#9aa3b2; --accent:#ff7a50; --linje:#2c3340; }
            }
            * { box-sizing: border-box; }
            body { margin:0; font-family: system-ui, -apple-system, "Segoe UI", sans-serif; background:var(--bg); color:var(--tekst); }
            main { max-width: 640px; margin: 0 auto; padding: 40px 16px; }
            .kort { background:var(--kort); border:1px solid var(--linje); border-radius:16px; padding:28px; margin-bottom:20px; }
            .lille { color:var(--svag); font-size: .95rem; margin:0; }
            h1 { font-size: 2.4rem; margin: 6px 0 12px; color:var(--accent); }
            .dato { font-size: 1.25rem; margin: 0 0 6px; }
            .nedtaelling { display:flex; gap:10px; margin:22px 0 8px; flex-wrap:wrap; }
            .nedtaelling div { flex:1; min-width:70px; text-align:center; background:var(--bg); border-radius:12px; padding:12px 4px; }
            .nedtaelling b { display:block; font-size:2rem; font-variant-numeric: tabular-nums; }
            .nedtaelling span { color:var(--svag); font-size:.85rem; }
            .nu { border-color: var(--accent); }
            table { width:100%; border-collapse: collapse; }
            td { padding: 9px 0; border-bottom: 1px solid var(--linje); vertical-align: top; }
            td:last-child { text-align:right; color:var(--svag); }
            tr:last-child td { border-bottom: none; }
            h2 { font-size: 1.1rem; margin: 0 0 10px; }
            footer { color:var(--svag); font-size:.8rem; text-align:center; }
          </style>
        </head>
        <body>
        <main>
        """);

    if (nuvaerende is not null)
    {
        html.Append($"""
            <div class="kort nu">
              <p class="lille">Du har ferie lige nu 🎉</p>
              <h1>{H(nuvaerende.Navn)}</h1>
              <p class="dato">Ferien slutter {H(Dato(nuvaerende.Slut))}.</p>
              <p class="lille">Første skoledag er {H(Dato(nuvaerende.FoersteSkoledag))}.</p>
            </div>
            """);
    }

    html.Append($"""
        <div class="kort">
          <p class="lille">{(nuvaerende is null ? "Den næste ferie er" : "Ferien efter denne er")}</p>
          <h1>{H(naeste.Navn)}</h1>
          <p class="dato">Starter <b>{H(Dato(naeste.Start))}</b> kl. 00:00</p>
          <p class="lille">Slutter {H(Dato(naeste.Slut))} ({naeste.AntalDage} {(naeste.AntalDage == 1 ? "dag" : "dage")}).
             Sidste skoledag er {H(Dato(naeste.SidsteSkoledag))}.</p>
          <div class="nedtaelling" id="ned" data-start="{startMs}">
            <div><b id="d">{dageTil}</b><span>dage</span></div>
            <div><b id="t">–</b><span>timer</span></div>
            <div><b id="m">–</b><span>min</span></div>
            <div><b id="s">–</b><span>sek</span></div>
          </div>
        </div>

        <div class="kort">
          <h2>Kommende ferier</h2>
          <table>
        """);

    foreach (var f in FerieKalender.KommendeFerier(idag).Where(f => f.Start > idag).Take(8))
    {
        var periode = f.Start == f.Slut
            ? f.Start.ToString("ddd d. MMM yyyy", dansk)
            : $"{f.Start.ToString("ddd d. MMM", dansk)} – {f.Slut.ToString("ddd d. MMM yyyy", dansk)}";
        html.Append($"<tr><td>{H(f.Navn)}</td><td>{H(periode)}</td></tr>");
    }

    html.Append($$"""
          </table>
        </div>
        <footer>Datoerne følger det typiske mønster for danske skoleferier og kan afvige lidt i din kommune.</footer>
        </main>
        <script>
          const el = document.getElementById('ned');
          const start = Number(el.dataset.start);
          const pad = n => String(n).padStart(2, '0');
          function opdater() {
            let rest = Math.max(0, Math.floor((start - Date.now()) / 1000));
            if (rest === 0) { location.reload(); return; }
            document.getElementById('d').textContent = Math.floor(rest / 86400);
            document.getElementById('t').textContent = pad(Math.floor(rest % 86400 / 3600));
            document.getElementById('m').textContent = pad(Math.floor(rest % 3600 / 60));
            document.getElementById('s').textContent = pad(rest % 60);
          }
          opdater();
          setInterval(opdater, 1000);
        </script>
        </body>
        </html>
        """);

    return Results.Content(html.ToString(), "text/html; charset=utf-8");
});

// ---- Simpelt JSON-API ----
app.MapGet("/api/naeste-ferie", () =>
{
    var idag = DateOnly.FromDateTime(NuIDanmark());
    var f = FerieKalender.NaesteFerie(idag);
    return new
    {
        navn = f.Navn,
        start = f.Start,
        slut = f.Slut,
        startTidspunktUtc = StartUtc(f),
        sidsteSkoledag = f.SidsteSkoledag,
        dageTil = f.Start.DayNumber - idag.DayNumber,
    };
});

app.Run();
