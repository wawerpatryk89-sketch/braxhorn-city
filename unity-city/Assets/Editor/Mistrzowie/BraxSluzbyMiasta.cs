using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static partial class BraxClaudeOsiedle
{
    // Środki za ladami recepcji. W obu modelach posadzka jest 15 cm nad poziomem działki.
    static Vector3 DyzurnyMM => new Vector3(351.6f, .31f, 425f) * K;
    static Vector3 MedykMM => new Vector3(285f, .31f, 591f) * K;

    public static void ObsadzPatrol(Transform parent, BraxChampionsCar car)
    {
        if (rep == null) rep = new Report();
        if (!LadujRocketbox() || rbPostacie.Count(p => p.nazwa.StartsWith("Police_")) < 2 ||
            !rbPostacie.Any(p => p.nazwa.StartsWith("Medical_")))
            throw new InvalidOperationException("SŁUŻBY: brak postaci Osiedla");
        var rnd = new System.Random(935);
        var patrol = car.gameObject.AddComponent<BraxPatrolMiasta>();
        patrol.skala = K; patrol.rozstaw = car.wheelbase / K;
        patrol.kola = car.rollingWheels;
        patrol.kierownica = car.kierownicaModelu;
        var lod = car.GetComponentsInChildren<Transform>(true).Single(t => t.name == "LOD1 policja_bx10002");
        var wezly = lod.GetComponentsInChildren<Transform>(true);
        patrol.dalekie = new[] { "Wheel FL", "Wheel FR", "Wheel RL", "Wheel RR" }.Select(n => wezly.Single(t => t.name == n)).ToArray();
        var fotel = car.driverSeat;
        patrol.kierowca = Siedzacy(RolaPolicja, fotel, "PATROL | policjant za kierownicą", fotel.position,
            fotel.forward, rnd, new[] { "sit_table_breathe_01" }, wAucie: true);
        if (!patrol.kierowca) throw new InvalidOperationException("SŁUŻBY: brak kierowcy patrolu");
        patrol.kierowca.korektaRak = 16f;
        foreach (var col in patrol.kierowca.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
        foreach (var rb in patrol.kierowca.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
        var drugi = rbPostacie.First(p => p.nazwa.StartsWith("Police_") && patrol.kierowca.anim.gameObject.name != p.nazwa);
        patrol.dyzurny = NowyMieszkaniec(RolaPolicja, parent, "KOMISARIAT | policjant", DyzurnyMM, 90f, rnd, KlipyPostoj, wymus: drugi);
        patrol.medyk = NowyMieszkaniec(RolaMedyk, parent, "SZPITAL | medyk", MedykMM, 0f, rnd, KlipyPostoj);
        if (!patrol.dyzurny || !patrol.medyk) throw new InvalidOperationException("SŁUŻBY: brak obsady w recepcjach");
        patrol.dyzurny.obsluga = patrol.medyk.obsluga = true;
        var audio = car.engineAudioAnchor.gameObject.AddComponent<AudioSource>();
        audio.clip = car.engineIdleClip; audio.spatialBlend = 1f; audio.loop = true; audio.playOnAwake = true;
        audio.rolloffMode = AudioRolloffMode.Linear; audio.minDistance = 3f * K; audio.maxDistance = 38f * K;
        audio.volume = .32f; patrol.silnik = audio;
        Object.DestroyImmediate(car);
    }

    public static void SprawdzSluzby(Scene scene)
    {
        var roots = scene.GetRootGameObjects();
        var p = roots.SelectMany(o => o.GetComponentsInChildren<BraxPatrolMiasta>(true)).Single();
        if (!p.enabled || !p.kierowca || !p.kierowca.wAucie || !p.kierowca.transform.IsChildOf(p.transform) ||
            !p.dyzurny || !p.medyk || !p.kierownica || !p.silnik || !p.silnik.clip ||
            p.kola.Length != 4 || p.dalekie.Length != 4 || p.kola.Concat(p.dalekie).Any(t => !t))
            throw new InvalidOperationException("SŁUŻBY: niepełna obsada lub wyposażenie");
        if (Vector3.Distance(p.dyzurny.transform.position, DyzurnyMM) > .02f * K ||
            Vector3.Distance(p.medyk.transform.position, MedykMM) > .02f * K)
            throw new InvalidOperationException("SŁUŻBY: obsada poza recepcjami X400 lub Z650");
        var pojazdy = roots.SelectMany(o => o.GetComponentsInChildren<Transform>(true))
            .Where(t => t.name.StartsWith(BraxChampionsPojazdyMiasta.Prefix, StringComparison.Ordinal)).ToArray();
        bool NaParkinguSluzb(BraxChampionsPojazdyMiasta.Pojazd v) => !v.patrol &&
            (v.plik.StartsWith("policja_") || v.plik.StartsWith("spkp_") || v.plik.StartsWith("ambulans_"));
        var zaparkowane = BraxChampionsPojazdyMiasta.Pojazdy.Where(NaParkinguSluzb).ToArray();
        if (zaparkowane.Count(v => v.plik.StartsWith("policja_")) != 2 || zaparkowane.Count(v => v.plik.StartsWith("spkp_")) != 2
            || zaparkowane.Count(v => v.plik.StartsWith("ambulans_")) != 2)
            throw new InvalidOperationException("SŁUŻBY: niepełna flota przy X400 lub Z650");
        foreach (var v in BraxChampionsPojazdyMiasta.Pojazdy)
        {
            var t = pojazdy.Single(a => a.name.StartsWith(BraxChampionsPojazdyMiasta.Prefix + v.nazwa + " |", StringComparison.Ordinal));
            if (Mathf.Abs(t.position.x / K - v.x) > .1f || Mathf.Abs(t.position.z / K - v.z) > .1f)
                throw new InvalidOperationException("SŁUŻBY: błędne miejsce " + t.name);
            if (!NaParkinguSluzb(v)) continue;
            var car = t.GetComponent<BraxChampionsCar>();
            var box = t.GetComponent<BoxCollider>();
            if (v.plik == "spkp_bx10003" && (!car || !car.tylkoSPKP || !car.busSPKP || !car.busSPKP.Gotowy
                || car.busSPKP.autoSPKP != car || car.busSPKP.drzwi.Any(d => !d || d.childCount != 11)
                || car.busSPKP.fotele.Any(f => !f || !f.IsChildOf(t))))
                throw new InvalidOperationException("SŁUŻBY: niepełny bus SPKP " + t.name);
            if (!car || !car.doorHinge || !car.kierownicaModelu || !box || box.size.z > 9f*K || box.size.x > 3.2f*K
                || Mathf.Abs(t.position.y - .16f * K) > .02f)
                throw new InvalidOperationException("SŁUŻBY: wyposażenie lub obrys poza stanowiskiem " + t.name);
        }
        Debug.Log("MISTRZOWIE_SLUZBY_OK dwa kombi, patrol z kierowcą, dwa SPKP, dwie karetki, taxi, policjant i medyk");
    }
}
