using System.Globalization;

namespace DenNaesteFerie;

/// <summary>
/// En ferie (eller fridag) med første og sidste feriedag (begge inklusive).
/// </summary>
public record Ferie(string Navn, DateOnly Start, DateOnly Slut)
{
    /// <summary>Sidste skoledag før ferien (sidste hverdag før Start).</summary>
    public DateOnly SidsteSkoledag
    {
        get
        {
            var dag = Start.AddDays(-1);
            while (dag.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                dag = dag.AddDays(-1);
            return dag;
        }
    }

    /// <summary>Første skoledag efter ferien.</summary>
    public DateOnly FoersteSkoledag
    {
        get
        {
            var dag = Slut.AddDays(1);
            while (dag.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                dag = dag.AddDays(1);
            return dag;
        }
    }

    public int AntalDage => Slut.DayNumber - Start.DayNumber + 1;
}

/// <summary>
/// Beregner danske skoleferier ud fra det mønster, de fleste kommuner følger
/// (bl.a. Københavns Kommune). Datoerne kan afvige lidt fra kommune til kommune.
/// </summary>
public static class FerieKalender
{
    public static IReadOnlyList<Ferie> FerierForAar(int aar)
    {
        var paaske = Paaskedag(aar);
        var ferier = new List<Ferie>
        {
            // Vinterferie: hele uge 7 inkl. weekenden før og efter
            UgeFerie("Vinterferie", aar, 7),

            // Påskeferie: lørdag før palmesøndag til og med 2. påskedag
            new("Påskeferie", paaske.AddDays(-8), paaske.AddDays(1)),

            // Kristi himmelfartsdag (torsdag) + fredag + weekend
            new("Kristi himmelfart", paaske.AddDays(39), paaske.AddDays(42)),

            // Pinse: lørdag til og med 2. pinsedag
            new("Pinseferie", paaske.AddDays(48), paaske.AddDays(50)),
        };

        // Grundlovsdag (5. juni) – kun relevant hvis den falder på en hverdag
        var grundlovsdag = new DateOnly(aar, 6, 5);
        if (grundlovsdag.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            ferier.Add(new("Grundlovsdag", grundlovsdag, grundlovsdag));

        // Sommerferie: fra sidste lørdag i juni og 6 uger frem (slutter en søndag)
        var sommerStart = SidsteUgedagIMaaned(aar, 6, DayOfWeek.Saturday);
        ferier.Add(new("Sommerferie", sommerStart, sommerStart.AddDays(43)));

        // Efterårsferie: hele uge 42 inkl. weekenden før og efter
        ferier.Add(UgeFerie("Efterårsferie", aar, 42));

        // Juleferie: fra lørdagen før juleaften (eller d. 23. hvis det er en lørdag)
        // til og med 1. januar – forlænges til søndag, hvis 2. januar er fre/lør/søn
        var juleStart = new DateOnly(aar, 12, 23);
        while (juleStart.DayOfWeek != DayOfWeek.Saturday)
            juleStart = juleStart.AddDays(-1);

        var juleSlut = new DateOnly(aar + 1, 1, 1);
        var andenJanuar = juleSlut.AddDays(1);
        if (andenJanuar.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            juleSlut = andenJanuar;
            while (juleSlut.DayOfWeek != DayOfWeek.Sunday)
                juleSlut = juleSlut.AddDays(1);
        }
        ferier.Add(new("Juleferie", juleStart, juleSlut));

        return ferier.OrderBy(f => f.Start).ToList();
    }

    /// <summary>Alle ferier der ikke er slut endnu (den igangværende ferie kommer med først).</summary>
    public static IEnumerable<Ferie> KommendeFerier(DateOnly idag)
    {
        // Start et år tilbage, så en juleferie der krydser nytår kommer med
        for (var aar = idag.Year - 1; ; aar++)
            foreach (var ferie in FerierForAar(aar))
                if (ferie.Slut >= idag)
                    yield return ferie;
    }

    /// <summary>Den ferie man har lige nu, eller null.</summary>
    public static Ferie? NuvaerendeFerie(DateOnly idag) =>
        KommendeFerier(idag).First() is var f && f.Start <= idag ? f : null;

    /// <summary>Den næste ferie, der ikke er startet endnu.</summary>
    public static Ferie NaesteFerie(DateOnly idag) =>
        KommendeFerier(idag).First(f => f.Start > idag);

    private static Ferie UgeFerie(string navn, int aar, int uge)
    {
        var mandag = DateOnly.FromDateTime(ISOWeek.ToDateTime(aar, uge, DayOfWeek.Monday));
        return new Ferie(navn, mandag.AddDays(-2), mandag.AddDays(6));
    }

    private static DateOnly SidsteUgedagIMaaned(int aar, int maaned, DayOfWeek ugedag)
    {
        var dag = new DateOnly(aar, maaned, DateTime.DaysInMonth(aar, maaned));
        while (dag.DayOfWeek != ugedag)
            dag = dag.AddDays(-1);
        return dag;
    }

    /// <summary>Påskedag (gregoriansk) beregnet med "Anonymous Gregorian algorithm".</summary>
    public static DateOnly Paaskedag(int aar)
    {
        int a = aar % 19, b = aar / 100, c = aar % 100;
        int d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
        int h = (19 * a + b - d - g + 15) % 30;
        int i = c / 4, k = c % 4;
        int l = (32 + 2 * e + 2 * i - h - k) % 7;
        int m = (a + 11 * h + 22 * l) / 451;
        int maaned = (h + l - 7 * m + 114) / 31;
        int dag = (h + l - 7 * m + 114) % 31 + 1;
        return new DateOnly(aar, maaned, dag);
    }
}
