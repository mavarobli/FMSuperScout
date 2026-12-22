namespace FMSuperScout;

/// <summary>
/// Layout-zelfcheck: bepaalt na een scan of de uitgelezen data klopt, zonder vooraf te weten
/// of de geheugenindeling van deze FM-patch gelijk is gebleven. Draait na elke scan (de
/// uitkomst staat altijd in diagnostics.txt), maar telt alleen bij een patch die nog niet in
/// <see cref="Fields.VerifiedMinors"/> staat: slaagt alles, dan meldt de dump
/// <c>versionCheck: "auto"</c> en toont de app een rustige grijze regel in plaats van de
/// amber versiewaarschuwing. Ontwerp goedgekeurd door Mark op 22-12-2026.
///
/// Elk criterium toetst een ander deel van de layout: de class-offsets (A, B), het spelerblok
/// (C, F, H), het persoonsblok (D, E, E2, G), de contract- en clubketen (H, H2, I), de manager-class (J)
/// en het stafblok (C, K). Losse ruis op een verschoven offset geeft bij C ~50% en bij F2/F3
/// geen verschil tussen posities, dus de drempels laten ruime marge. Gemeten op FM 27.2.1
/// (66.891 spelers) en een FM 26.3-save van 10 seizoenen: zie de waarden per criterium.
///
/// Niet gedekt (risico op een vals "ok"): twee attributen met dezelfde spreiding die van plek
/// wisselen, transfer-/huurflags, de dealtabel, voorkeursbaan, geslachtsbit en de absolute
/// schaal van geldbedragen. Daarom blijft "auto" een tussenstatus tot de patch is nagemeten.
///
/// Getest 22-12-2026 op een live 27.2.1-save, telkens met één bewust verschoven pin: CA/PA,
/// attributen, posities, voornaam, nationaliteit, geboortedatum, loon, einddatum, waarde,
/// contractpointer, functie, manager-, staf- en spelerklasse gaven elk "failed". Andersom:
/// een scan terwijl FM verwerkt (doorspelen, opslaan) kan namen en nationaliteiten even
/// onleesbaar maken; E, E2 en J zakken dan ook bij een goede layout. Dat valt de veilige kant
/// op (amber), en een nieuwe scan met FM in rust geeft weer "auto".
/// </summary>
internal static class SelfCheck
{
    // Geen record: records genereren NullableAttribute-gebruik (zie Fields.With).
    internal sealed class Result
    {
        public readonly string Id, What, Value, Need;
        public readonly bool Ok;
        public Result(string id, string what, string value, string need, bool ok)
        { Id = id; What = what; Value = value; Need = need; Ok = ok; }
    }

    internal static List<Result> Run(ICollection<Person> players, ICollection<Person> staff,
        long playerSeen, long playerPass, long staffSeen, long staffPass, string managerName, int gameYear)
    {
        var r = new List<Result>();
        void Add(string id, string what, string value, string need, bool ok) => r.Add(new Result(id, what, value, need, ok));
        static string Pct(double f) => double.IsNaN(f) ? "-" : $"{f * 100:0.0}%";
        static double Frac(ICollection<Person> c, Func<Person, bool> pred) => c.Count == 0 ? double.NaN : (double)c.Count(pred) / c.Count;
        static bool AtLeast(double f, double min) => !double.IsNaN(f) && f >= min;

        // A. Omvang (27.2: 66.891 / 37.177; 26.3: 59.309 / 34.144).
        Add("A_volume", "spelers / staf gevonden", $"{players.Count} / {staff.Count}", "≥ 2000 / ≥ 500",
            players.Count >= 2000 && staff.Count >= 500);

        // B. Klasse-herkenning: van de objecten op de gepinde speler- en stafklasse (met geldige
        // UID) haalt vrijwel elk de CA/PA-filter (27.2: 99,98% / 99,95%). Een verschoven
        // class-offset of CA/PA-veld zakt hier naar bijna 0.
        double bP = playerSeen > 0 ? (double)playerPass / playerSeen : double.NaN;
        double bS = staffSeen > 0 ? (double)staffPass / staffSeen : double.NaN;
        Add("B_classes", "speler-/stafklasse haalt CA/PA-filter", $"{Pct(bP)} / {Pct(bS)}", "≥ 90% / ≥ 90%",
            AtLeast(bP, 0.90) && AtLeast(bS, 0.90));

        // C. PA ≥ CA (27.2 en 26.3: 100%).
        double cP = Frac(players, p => p.Pa >= p.Ca), cS = Frac(staff, p => p.Pa >= p.Ca);
        Add("C_pa_ge_ca", "PA ≥ CA (spelers / staf)", $"{Pct(cP)} / {Pct(cS)}", "≥ 98% / ≥ 98%",
            AtLeast(cP, 0.98) && AtLeast(cS, 0.98));

        // D. Leeftijd (27.2: 99,5%; 26.3: 100%).
        double d = Frac(players, p => p.Age is >= 15 and <= 40);
        Add("D_age", "spelers 15-40 jaar", Pct(d), "≥ 95%", AtLeast(d, 0.95));

        // E. Naam, nationaliteit, lengte (27.2: 99,3 / 100 / 100%).
        double eN = Frac(players, p => p.Name is { Length: >= 2 });
        double eNat = Frac(players, p => p.Nat is { Count: > 0 });
        double eH = Frac(players, p => p.Height is >= 150 and <= 210);
        Add("E_identity", "naam / nationaliteit / lengte 150-210", $"{Pct(eN)} / {Pct(eNat)} / {Pct(eH)}",
            "≥ 95% / ≥ 95% / ≥ 97%", AtLeast(eN, 0.95) && AtLeast(eNat, 0.95) && AtLeast(eH, 0.97));

        // E2. Naamvelden op hun plek. Een verschoven voornaam-offset blijft leesbaar maar pakt
        // de achternaam ("Sottin Sottin"): in de test met PERO_FIRST_NAME+8 zakte het aandeel
        // unieke namen van 93% naar 59%. 27.2: 0,0% dubbel, 92,8% uniek; 26.3: 0,03% / 96,5%.
        double e2D = Frac(players, p => p.Name is { } nm && nm.Split(' ') is { Length: >= 2 } w && w[0] == w[^1]);
        double e2U = players.Count == 0 ? double.NaN
            : (double)players.Select(p => p.Name).Distinct(StringComparer.Ordinal).Count() / players.Count;
        Add("E2_names", "dubbele naam (\"X X\") / unieke namen", $"{Pct(e2D)} / {Pct(e2U)}", "≤ 5% / ≥ 75%",
            !double.IsNaN(e2D) && e2D <= 0.05 && AtLeast(e2U, 0.75));

        // F1. Attributen binnen 1-20 (27.2: 99,97%; 26.3: 99,43%). Attr() klemt naar 0..20,
        // dus 0 = buiten bereik of leeg.
        int attrCount = Fields.PlayerAttrs.Length + Fields.PlayerHiddenAttrs.Length;
        int attrNeed = attrCount - 7;   // 52 → 45
        double f1 = Frac(players, p => p.Attrs.Values.Count(v => v >= 1) >= attrNeed);
        Add("F1_attrs", $"≥ {attrNeed} van {attrCount} attributen in 1-20", Pct(f1), "≥ 97%", AtLeast(f1, 0.97));

        // F2/F3. Attribuutprofiel per positie: toetst posities én attribuutvolgorde samen.
        static string Main(Person p) => p.PosArr.Count > 0 ? p.PosArr[0] : null;
        static double Mean(List<Person> g, string k) => g.Count == 0 ? double.NaN : g.Average(p => (double)p.Attrs.GetValueOrDefault(k));
        var gk = players.Where(p => Main(p) == "GK").ToList();
        var outf = players.Where(p => Main(p) is { } m && m != "GK").ToList();
        var dc = players.Where(p => Main(p) == "DC").ToList();
        var st = players.Where(p => Main(p) == "ST").ToList();
        double gkH = Mean(gk, "Handling"), ofH = Mean(outf, "Handling");
        // 27.2: 11,6 tegen 2,1; 26.3: 11,1 tegen 2,1.
        Add("F2_gk_profile", "keepers: gem. Handling tegen veldspelers", $"{gkH:0.0} / {ofH:0.0} (n={gk.Count})",
            "≥ 8 en ≥ 3×, n ≥ 50", gk.Count >= 50 && outf.Count >= 50 && gkH >= 8 && gkH >= 3 * ofH);
        double dcT = Mean(dc, "Tackling"), stT = Mean(st, "Tackling"), dcF = Mean(dc, "Finishing"), stF = Mean(st, "Finishing");
        // 27.2: Tackling 12,0 tegen 4,6; Finishing 12,2 tegen 4,7.
        Add("F3_dc_st_profile", "DC tegen ST: Tackling / Finishing",
            $"{dcT:0.0}-{stT:0.0} / {stF:0.0}-{dcF:0.0} (n={dc.Count}/{st.Count})", "verschil ≥ 3, n ≥ 50",
            dc.Count >= 50 && st.Count >= 50 && dcT >= stT + 3 && stF >= dcF + 3);

        // G. Persoonlijkheid (rauw 1-20; 27.2 en 26.3: 100%).
        double g = Frac(players, p => p.Ambition > 0 && p.Loyalty > 0 && p.Professionalism > 0 && p.Pressure > 0);
        Add("G_personality", "persoonlijkheid in 1-20", Pct(g), "≥ 97%", AtLeast(g, 0.97));

        // H. Contract en geld: samenhang met CA (rangcorrelatie). Losse fracties (loon > 0,
        // geldige einddatum) zakten op een save van 10 seizoenen naar 70% en zijn dus te
        // gevoelig. 27.2: 0,77 / 0,87 / 0,58; 26.3: 0,84 / 0,92 / 0,72.
        double hW = Spearman(players.Where(p => p.Wage > 0).Select(p => ((double)p.Ca, (double)p.Wage)).ToList());
        double hR = Spearman(players.Where(p => p.WorldRep > 0).Select(p => ((double)p.Ca, (double)p.WorldRep)).ToList());
        double hV = Spearman(players.Where(p => p.Value > 0).Select(p => ((double)p.Ca, (double)p.Value)).ToList());
        Add("H_money_rep", "rangcorrelatie CA~loon / CA~wereldrep. / CA~waarde", $"{hW:0.00} / {hR:0.00} / {hV:0.00}",
            "≥ 0,50 / ≥ 0,60 / ≥ 0,40", hW >= 0.50 && hR >= 0.60 && hV >= 0.40);

        // H2. Einddatum contract bij spelers met club én loon (zonder loon is er vaak geen
        // contract). 27.2: 99,99%, 26.3: 99,7% binnen [jaar-1, jaar+10]. In de test met
        // CON_EXPIRY+4 (een ander datumveld) zakte dit naar 13%.
        var paid = players.Where(p => !string.IsNullOrEmpty(p.Club) && p.Wage > 0).ToList();
        double h2 = paid.Count < 500 ? double.NaN : (double)paid.Count(p =>
            p.Expires is { Length: >= 4 } ex && int.TryParse(ex.AsSpan(0, 4), out int y) && y >= gameYear - 1 && y <= gameYear + 10) / paid.Count;
        Add("H2_expiry", "einddatum contract binnen 10 jaar (spelers met loon)", Pct(h2), "≥ 90%", AtLeast(h2, 0.90));

        // I. Club-keten (27.2: 91,7%; 26.3: 89,2%).
        double i = Frac(players, p => !string.IsNullOrEmpty(p.Club));
        Add("I_club", "spelers met club", Pct(i), "≥ 75%", AtLeast(i, 0.75));

        // J. Menselijke manager (HUMAN_MANAGER_OFFSET; verschoof van FM26 naar FM27).
        Add("J_manager", "menselijke manager gevonden", string.IsNullOrEmpty(managerName) ? "nee" : "ja", "ja",
            !string.IsNullOrEmpty(managerName));

        // K. Stafblok: functie uit het contract (27.2 en 26.3: 100%), en bij staf met club een
        // gespreide verdeling: de grootste functie is 19% (27.2) / 15% (26.3). In de test met
        // CON_JOB+1 kreeg alle staf dezelfde functie.
        double k = Frac(staff, p => p.Job != null);
        var clubStaff = staff.Where(p => !string.IsNullOrEmpty(p.Club) && p.Job != null).ToList();
        double kTop = clubStaff.Count < 200 ? double.NaN
            : (double)clubStaff.GroupBy(p => p.Job).Max(gr => gr.Count()) / clubStaff.Count;
        Add("K_staff_job", "staf met functie / grootste functie bij staf met club", $"{Pct(k)} / {Pct(kTop)}", "≥ 90% / ≤ 50%",
            AtLeast(k, 0.90) && !double.IsNaN(kTop) && kTop <= 0.50);

        return r;
    }

    /// <summary>Spearman-rangcorrelatie met gemiddelde rangen bij gelijke waarden; NaN bij &lt; 500 paren.</summary>
    internal static double Spearman(List<(double x, double y)> pairs)
    {
        int n = pairs.Count;
        if (n < 500) return double.NaN;
        double[] rx = Ranks(pairs.Select(p => p.x).ToArray()), ry = Ranks(pairs.Select(p => p.y).ToArray());
        double mx = rx.Average(), my = ry.Average(), sxy = 0, sx = 0, sy = 0;
        for (int i = 0; i < n; i++)
        {
            double dx = rx[i] - mx, dy = ry[i] - my;
            sxy += dx * dy; sx += dx * dx; sy += dy * dy;
        }
        return sx > 0 && sy > 0 ? sxy / System.Math.Sqrt(sx * sy) : double.NaN;
    }

    private static double[] Ranks(double[] v)
    {
        var idx = Enumerable.Range(0, v.Length).OrderBy(i => v[i]).ToArray();
        var r = new double[v.Length];
        for (int i = 0; i < idx.Length;)
        {
            int j = i;
            while (j < idx.Length && v[idx[j]] == v[idx[i]]) j++;
            double avg = (i + j - 1) / 2.0;
            for (int t = i; t < j; t++) r[idx[t]] = avg;
            i = j;
        }
        return r;
    }
}
