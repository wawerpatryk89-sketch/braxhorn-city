using System;
using System.IO;
using System.Linq;
using UnityEngine;

public static class BraxNovaMusicBuild
{
    public static void Attach(BraxGymPlayer player)
    {
        if (!player || !player.cityWorld || player.cityWorld.area != "city" ||
            !player.cityWorld.points.Any(p => p.id == "club_dance"))
            throw new InvalidOperationException("NOVA audio requires the actual city and its original club anchor");
        const string path = "Assets/StreamingAssets/NOVA/IndustrialPulseClub.mp3";
        if (!File.Exists(path) || new FileInfo(path).Length < 100000)
            throw new InvalidOperationException("Owner-approved trimmed Industrial Pulse is missing: " + path);
        if (UnityEngine.Object.FindObjectsByType<BraxNovaMusic>(FindObjectsSortMode.None).Length != 0)
            throw new InvalidOperationException("Duplicate NOVA music controller");
        var anchor = player.cityWorld.points.Single(p => p.id == "club_dance");
        var speakers = new GameObject("NOVA approved Industrial Pulse venue audio");
        speakers.transform.position = anchor.position + Vector3.up * 2.6f;
        var source = speakers.AddComponent<AudioSource>();
        source.playOnAwake = false; source.loop = true; source.volume = 0;
        source.spatialBlend = .65f; source.dopplerLevel = 0;
        source.rolloffMode = AudioRolloffMode.Linear;
        // 10.12 (właściciel: „ma być głośniej”): pełna głośność do 10 m od źródła (cały parkiet i DJ), cichnie do 30 m
        source.minDistance = 10; source.maxDistance = 30;
        var music = player.gameObject.AddComponent<BraxNovaMusic>();
        music.player = player; music.venueSource = source; music.volume = .85f;   // 10.12: głośniej (było .55)
        // 10.12: membrany kolumn BRAXHORN AUDIO w NOVA (BraxMiastoNova.KolumnyAudio) pracują w rytm tej muzyki
        int membr = 0;
        foreach (var mb in UnityEngine.Object.FindObjectsByType<BraxMembrany>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (mb && mb.grupa == "nova") { mb.zrodlo = source; membr++; }
        // Coordinates are Unity metres, from the preserved club floor/entry.
        // The doorstep and nearby street receive a quiet doorway spill;
        // Nutrition, Tower and the basement are not in the music zones.
        // 10.12 (właściciel: „na DJ-ce nie słychać muzyki w ogóle”): stara strefa sali (z 41–56, x 31–56) była z czasu starego
        // klubu — po przebudowie 9.11 sala sięga z 61.4 (podest DJ z 56.6–60.2), więc DJ i tył sali były POZA strefą = cisza.
        // Teraz strefa = cała sala NOVA (BraxMiastoNova: x 32.6–51.4, z 41.8–61.4, sufit 4.55) od wejścia (z 41.0, styk z przedsionkiem).
        music.hall = new Bounds(new Vector3(42f, 2.15f, 51.2f), new Vector3(18.8f, 4.9f, 20.4f));
        music.vestibule = new Bounds(new Vector3(42, 1.6f, 39.5f), new Vector3(4.6f, 3.8f, 7));
        music.doorway = new Vector3(42, .15f, 36.08f);
        music.entranceOutside = new Bounds(new Vector3(42, 1.6f, 29.04f), new Vector3(28, 3.8f, 14.08f));
        music.klatka = BraxRegionBraxFlat.KlatkaObszar;            // 9.12: impreza słyszalna na klatce i w mieszkaniu Braxa (stłumiona)
        music.mieszkanie = BraxRegionBraxFlat.MieszkanieObszar;
        Debug.Log("NOVA_APPROVED_OWNER_MUSIC_ATTACHED originalPlayerSourceUnchanged=true automaticDoorwayApproach=true continuousParty=true hall=" + music.hall + " membrany=" + membr);
    }
}
