# Den næste ferie

En lille hjemmeside skrevet i C# (ASP.NET Core) der viser hvornår den næste skoleferie starter –
hvilken ferie det er, hvilken dag og hvilket tidspunkt – med en nedtælling.

## Kør den

Kræver [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
cd DenNaesteFerie
dotnet run
```

Åbn derefter http://localhost:5000 i din browser.

Der findes også et JSON-endpoint: `http://localhost:5000/api/naeste-ferie`

## Filer

- `DenNaesteFerie/FerieKalender.cs` – beregner ferierne (vinter, påske, Kr. himmelfart, pinse,
  grundlovsdag, sommer, efterår og jul) ud fra det typiske mønster for danske skoler.
  Påsken beregnes automatisk, så siden virker for alle år.
- `DenNaesteFerie/Program.cs` – webserveren og HTML-siden.

Følger din kommune et andet mønster, kan reglerne rettes i `FerieKalender.FerierForAar`.
