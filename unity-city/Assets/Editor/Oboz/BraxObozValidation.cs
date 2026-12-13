using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Explicitly distinguishes source checks from Play Mode and owner approval.
public static class BraxObozValidation
{
    [Serializable] public sealed class Report
    {
        public string kind = "editor-preflight";
        public bool passed, unityRuntimeVerified;
        public bool structuralPassed;
        public string[] structuralErrors, sourceIssues;
        public string[] errors, manualChecks;
    }
    public static Report Check(BraxObozSceneInfo scene)
    {
        var errors = new List<string>();
        if (PlayerSettings.colorSpace != ColorSpace.Linear) errors.Add("Wymagana przestrzeń kolorów Linear");
        if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline) errors.Add("Obóz wymaga Built-in RP");
        if (!scene) errors.Add("Nie ma kompletnej sceny obozu");
        else
        {
            // 1.12 (właściciel): gracz = BRAX z Areny, partnerka = NYXA z Areny, bez Moniki i bez NPC.
            var zawodnik = scene.player ? scene.player.GetComponent<BraxObozZawodnik>() : null;
            if (!zawodnik || !zawodnik.postac || zawodnik.postac.id != "BRAX" || !zawodnik.poza || !zawodnik.ramka)
                errors.Add("Graczem musi być Brax z Areny (BraxObozZawodnik + postać BRAX)");
            else if (zawodnik.postac.actions == null || zawodnik.postac.actions.Length < 190) errors.Add("Brax z Areny: niepełny zestaw akcji");
            var nyxy = scene.GetComponentsInChildren<BraxObozNyxa>(true);
            if (nyxy.Length != 1 || !nyxy[0].postac || nyxy[0].postac.id != "NYXA" || !nyxy[0].dom || !nyxy[0].walka)
                errors.Add("Wymagana jedna Nyxa z Areny z miejscem walki");
            var walki = scene.GetComponentsInChildren<BraxObozWalka>(true);
            if (walki.Length != 1 || !walki[0].brax || !walki[0].nyxa || !walki[0].gracz) errors.Add("Brak walki Areny (BraxObozWalka)");
            var miejsca = scene.GetComponentsInChildren<BraxObozMiejsceWalki>(true);
            if (miejsca.Length < 3 || miejsca.Count(m => m.turniejowa) != 1) errors.Add("Wymagane miejsca walki z jedną areną turniejową");
            if (scene.GetComponentsInChildren<BraxObozPrzyciski>(true).Length != 1 || scene.GetComponentsInChildren<BraxObozPlanHud>(true).Length != 1)
                errors.Add("Brak przycisków walki Areny albo planu obozu");
            var liga=scene.GetComponent<BraxObozLiga>();
            if(!liga||liga.dane==null||liga.dane.Length!=10||liga.modele==null||liga.modele.Length!=10||
                liga.dane.Where(d=>d).Select(d=>d.id).Distinct().Count()!=10||liga.dane.Any(d=>!d||d.id=="BOSS"||!BraxLigaTabela.Id.Contains(d.id)))
                errors.Add("Liga obozu wymaga dokładnie dziesięciu wskazanych zawodników, bez Bossa");
            var tablice=scene.GetComponentsInChildren<BraxObozTablica>(true);
            if(tablice.Length!=1||tablice.Any(b=>!b.ekran||!b.gracz||!b.liga||b.pola==null||b.pola.Length!=50||
                b.pola.Any(p=>!p)||!b.termin||!b.stopka||!b.liderDnia||!b.liderTygodnia))
                errors.Add("Tablica wyników wymaga ekranu 16:9, dziesięciu pełnych wierszy i połączenia z Ligą");
            var actual = UnityEngine.Object.FindObjectsByType<BraxObozNpc>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(n => n.gameObject.scene == scene.gameObject.scene).ToArray();
            if (actual.Length != 0 || scene.npcs.Length != 0) errors.Add("W obozie nie może być starych NPC (decyzja właściciela 1.12)");
            if (scene.bags.Length != 14 || scene.bags.Any(b => !b) || scene.bags.Distinct().Count() != 14) errors.Add("Wymagane 14 różnych worków (10 pod dachem + 4 w pawilonie)");
            if (scene.coveredBags.Length != 14 || scene.coveredBags.Any(b => !b) || scene.coveredBags.Distinct().Count() != 14) errors.Add("Wymagane 14 różnych worków pod zadaszeniem");
            foreach (var b in scene.coveredBags) if (b && !scene.bags.Any(x => x && x.transform == b)) errors.Add("Zadaszony worek nie należy do grupy worków obozu");
            if (scene.cabinDoors.Length != 4 || scene.cabinDoors.Distinct().Count() != 4 || scene.cabinDoors.Any(d => !d || d.leaves == null || d.leaves.Length == 0)) errors.Add("Cztery domki potrzebują różnych działających drzwi");
            if (scene.arenas.Length != 3 || scene.arenas.Any(a => !a)) errors.Add("Wymagane dwa ringi i oktagon");
            // Obowiązkowe zaplecze sanitarne: rzeczywiste kabiny i wyposażenie,
            // osobne od modeli sauny i pryszniców otrzymanych od właściciela.
            var sanitary=scene.GetComponentsInChildren<Transform>(true)
                .Where(t=>t.name=="BRAXHORN — WC / ŁAŹNIA / UMYWALNIA").ToArray();
            if(sanitary.Length!=1) errors.Add("W obozie brakuje osobnych sanitariatów");
            var toilets=scene.GetComponentsInChildren<BraxSeat>(true).Count(s=>s.label=="TOALETA");
            if(toilets!=2) errors.Add("Wymagane dwie fizyczne kabiny WC");
            // Four cabin field sinks are separate functional fixtures.
            // Count ONLY the two sinks/toilets/showers inside the actual
            // WC/LAZNIA block; otherwise healthy cabins trigger false FAIL.
            var sanitaryControls=sanitary.Length==1
                ? sanitary[0].GetComponentsInChildren<BraxObozFacility>(true)
                : Array.Empty<BraxObozFacility>();
            var showerControls=sanitaryControls.Count(f=>f.kind==BraxObozFacility.Kind.Shower && f.effect);
            if(showerControls<2) errors.Add("Brakuje dwóch działających pryszniców w łaźni");
            foreach(var cabin in sanitaryControls.Where(f=>f.kind==BraxObozFacility.Kind.Shower))
                if(!cabin.effect || cabin.effect.main.playOnAwake ||
                    Vector3.Dot(cabin.effect.transform.forward,Vector3.down)<.99f ||
                    cabin.effect.GetComponentsInChildren<ParticleSystem>(true).Length!=2)
                    errors.Add("Łaźnia · sprawdź kierunek wody, zawór i rozbryzg");
            var meals=scene.GetComponentsInChildren<BraxObozPosilek>(true);
            if(meals.Length!=1 || meals.Any(m=>!m.gracz || m.miejsca==null || m.sztucce==null ||
                m.miejsca.Length!=24 || m.sztucce.Length!=24 || !m.szablon || !m.pustyTalerz || !m.pustaSzklanka ||
                !m.obsluga || !m.obsluga.krok || !m.obsluga.postoj || !m.nyxa ||
                m.dania==null || m.dania.Length!=5 || m.napoje==null || m.napoje.Length!=4 ||
                m.dania.Concat(m.napoje).Any(p=>p==null||!p.model||!p.miniatura||p.wysokosc<=0) ||
                m.miejsca.Any(s=>!s||s.lie) || m.sztucce.Any(t=>!t) || m.sztucce.Distinct().Count()!=24))
                errors.Add("Stołówka · sprawdź 24 miejsca, widelce, kartę i obsługę zamówień");
            if(sanitaryControls.Count(f=>f.kind==BraxObozFacility.Kind.Toilet)!=2)
                errors.Add("Dwa WC muszą posiadać działające przyciski spłukiwania");
            if(sanitaryControls.Count(f=>f.kind==BraxObozFacility.Kind.Sink && f.effect)!=2)
                errors.Add("Dwie umywalki muszą posiadać działające krany");
            var wcDoors=scene.GetComponentsInChildren<BraxCityDoor>(true)
                .Where(d=>!string.IsNullOrEmpty(d.id)&&d.id.StartsWith("oboz-wc-",StringComparison.Ordinal)).ToArray();
            if(wcDoors.Length!=2||wcDoors.Any(d=>d.leaves==null||d.leaves.Length!=1||!d.leaves[0]))
                errors.Add("Dwie kabiny WC muszą mieć oddzielne ruchome drzwi");
            var stations=scene.GetComponentsInChildren<BraxObozTrainingStation>(true);
            // 30.11: plac zadań (BraxObozNowe) dokłada swoje stanowiska — liczą się osobno, ale też muszą mieć gracza.
            if(stations.Count(s=>!s.placZadan)!=13||stations.Any(s=>!s.player))
                errors.Add("Wymagane 7 stanowisk plenerowych, osobny tor skrzyń i 5 stanowisk siłowni");
            int placZadan=stations.Count(s=>s.placZadan);
            if(placZadan!=0&&placZadan!=9)errors.Add("Plac zadań: "+placZadan+" stanowisk zamiast 9");
            var buses=scene.GetComponentsInChildren<Transform>(true).Where(t=>t.name==BraxObozParkedBus.Name).ToArray();
            if(buses.Length!=1||!BraxObozParkedBus.Equipped(buses[0])||!buses[0].GetComponent<BoxCollider>()||buses[0].GetComponentsInChildren<BraxAutobus>(true).Length!=0)
                errors.Add("Wymagany jeden zaparkowany autobus z kolizją, bez sterownika jazdy");
            var gates=scene.GetComponentsInChildren<BraxObozSlidingGate>(true);
            if(gates.Length!=2||gates.Any(g=>!g.leaf||!g.player))errors.Add("Brama i furtka muszą mieć skrzydło oraz gracza");
            if(scene.GetComponentsInChildren<Transform>(true).Any(t=>t.name.Contains("Gym_Mesh_")||t.name.Contains("źródłowa salka")))errors.Add("Stara siłownia nadal jest w obozie");
        }
        var structuralErrors = errors.ToArray();
        var sourceIssues = new List<string>();
        // Owner's four real cabins, original gym and tyre stations must be
        // present independently in the resulting Unity scene. A missing
        // mesh is reported for device review, never hidden behind a green
        // source preflight or used to abort an otherwise buildable APK.
        if (scene)
        {
            var nodes = scene.GetComponentsInChildren<Transform>(true);
            for (int i = 1; i <= 4; i++)
            {
                string cabinName = "Domek " + i;
                var cabins = nodes.Where(t => t.name == cabinName).ToArray();
                if (cabins.Length != 1)
                {
                    sourceIssues.Add(cabinName + ": brak dokładnie jednego domku w scenie");
                    continue;
                }
                var items = cabins[0].GetComponentsInChildren<Transform>(true);
                int beds = items.Count(t => t.name.StartsWith("ORYGINAŁ IKEA IDANAS — łóżko jednoosobowe ", StringComparison.Ordinal));
                int lockers = items.Count(t => t.name == "Właściciel / oryginalny metal_cabinet_low_poly.glb");
                int kitchens = items.Count(t => t.name == "ANEKS POLOWY — oryginalne źródłowe modele kuchni");
                int sinks = items.Count(t => t.name.StartsWith("Zlew polowy z oryginalną baterią", StringComparison.Ordinal));
                int bins = items.Count(t => t.name == "Kosz metalowy na odpady — 3D z otwartym wnętrzem");
                if (beds != 2 || lockers != 2 || kitchens != 1 || sinks != 1 || bins != 1)
                    sourceIssues.Add(cabinName + ": wyposażenie do oceny: IDANAS=" + beds +
                        "/2 szafki=" + lockers + "/2 aneks=" + kitchens + "/1 zlew=" + sinks + "/1 kosz=" + bins + "/1");
                foreach (var model in items.Where(t => t.name.StartsWith("ORYGINAŁ IKEA IDANAS — łóżko jednoosobowe ", StringComparison.Ordinal)))
                    if (!model.GetComponentsInChildren<Renderer>(true).Any(r => r && r.enabled))
                        sourceIssues.Add(cabinName + ": oryginalne łóżko nie ma aktywnej geometrii");
            }
            int gyms = nodes.Count(t => t.name == "BRAXHORN · SIŁOWNIA 3D WŁAŚCICIELA");
            int tyres = nodes.Count(t => t.name == "Właściciel / oryginalny OwnerExtras/tractor_tire.glb");
            if (gyms != 1) sourceIssues.Add("Siłownia: wymagany jeden obszar gym_environment FBX, znaleziono " + gyms);
            var originalEquipment=nodes.Select(t=>t.GetComponent<BraxObozEquipmentGeometry>()).Where(e=>e).ToArray();
            var originalParts=originalEquipment.SelectMany(e=>e.sourceParts??Array.Empty<string>()).ToArray();
            foreach(string part in new[]{"treadmill","exercise_bike","dumbbell_1","kettlebell_1"})
            {
                var model=nodes.FirstOrDefault(t=>t.name=="BRAXHORN · "+part);
                bool complete=model && model.GetComponentInChildren<MeshCollider>() &&
                    model.GetComponentsInChildren<MeshFilter>().Any(f=>f.sharedMesh && f.sharedMesh.vertexCount>0);
                if(complete && part=="treadmill")complete=model.GetComponent<BraxObozBieznia>();
                if(complete && part=="exercise_bike")complete=model.GetComponent<BraxObozTrainingStation>() &&
                    model.GetComponent<BraxObozTrainingStation>().Naped;
                if(!complete && !originalParts.Contains(part))sourceIssues.Add("Siłownia: brak kompletnego urządzenia / "+part);
            }
            foreach(string part in new[]{"weight_bench","barbell_bar",
                "weight_rack","pull_up_rack","parallel_bars_1","yoga_mat_1"})
                if(!originalParts.Contains(part))sourceIssues.Add("Siłownia: brak oryginalnej części gym_environment FBX / "+part);
            if (tyres != 2) sourceIssues.Add("Trening opon: wymagane dwa oryginalne tractor_tire GLB, znaleziono " + tyres);
        }
        // Postacie obozu pochodzą z eksportu Areny (Brax, Nyxa) — stary manifest siedmiu postaci FBX nie dotyczy sceny.
        errors.AddRange(sourceIssues);
        return new Report { passed = errors.Count == 0, errors = errors.ToArray(), unityRuntimeVerified = false,
            structuralPassed = structuralErrors.Length == 0, structuralErrors = structuralErrors, sourceIssues = sourceIssues.ToArray(),
            manualChecks = new[] { "Brax z Areny: chód, bieg, wszystkie ciosy, trafienia w worki", "Nyxa: trening (7 trybów), sparing, turniej", "Plan dnia: bieg, worki, technika, siła, sparing, sen", "Kamera z boku w ringu / hali / arenie leśnej", "Przyciski walki palcem (wielodotyk)", "Przejście przez każde wejście", "APK na Motoroli, podpis, aktualizacja i zachowanie zapisu", "Wygląd zaakceptowany przez właściciela" } };
    }
    [MenuItem("BRAXHORN/Obóz/Sprawdź przygotowanie sceny (bez APK)")]
    public static void Run()
    {
        var report = Check(UnityEngine.Object.FindFirstObjectByType<BraxObozSceneInfo>());
        Directory.CreateDirectory(BraxObozCharacters.Generated);
        File.WriteAllText(BraxObozCharacters.Generated + "/preflight.json", JsonUtility.ToJson(report, true));
        if (!report.passed) Debug.LogError("BRAXHORN_OBOZ niegotowy: " + string.Join("; ", report.errors));
        else Debug.Log("BRAXHORN_OBOZ preflight OK; Play Mode/telefon NIEZWERYFIKOWANE");
    }
}
