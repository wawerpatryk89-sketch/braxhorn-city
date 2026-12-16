"""OBÓZ — trener (właściciel 2.12.2026, 01:08–01:19): paczka z prywatnego szkicu i narzędzie nakładania animacji Mixamo.

Pliki trenera są prywatne (nie ma ich w gicie ani w CI), więc tu pilnowane są: rachunki instalatora na sztucznych
danych, zapis metody nakładania i raport pomiarów z 2.12.
"""
import hashlib
import importlib.util
import json
import struct
import sys
import tempfile
import unittest
import zipfile
from pathlib import Path

R = Path(__file__).resolve().parents[3]
A = R / "unity-tools/oboz/animacje"
spec = importlib.util.spec_from_file_location("owner_trainer_assets", R / "unity-tools/oboz/owner_trainer_assets.py")
T = importlib.util.module_from_spec(spec)
sys.modules["owner_trainer_assets"] = T
spec.loader.exec_module(T)


def png(w, h, tresc=b"x"):
    return T.PNG + struct.pack(">I", 13) + b"IHDR" + struct.pack(">II", w, h) + b"\x08\x06\x00\x00\x00" + b"\0\0\0\0" + tresc + b"\0\0\0\0IEND\xaeB`\x82"


def fbx_z_teksturami(rozmiary=None):
    d = b"Kaydara FBX Binary  \x00"
    for i, (n, (w, h)) in enumerate((rozmiary or T.TEKSTURY).items()):
        d += b"Video::" + n.encode() + b"\x00RelativeFilename\x00" + n.encode() + b"\x00Content\x00" + png(w, h, bytes([65 + i]) * 40)
    return d + b"Geometry"


class Paczka(unittest.TestCase):
    def test_spis_28_plikow_bez_powtorzen(self):
        s = T.spis()
        self.assertEqual(len(s), 28)
        self.assertEqual(len(T.KLIPY), len(set(T.KLIPY)), "powtórzony klip")
        self.assertIn("Model/" + T.MODEL, s)
        for k in ("Idle", "Talk", "Point", "Shout", "FirmInstruction", "Clap", "Disappointed", "Walk"):
            self.assertTrue(any(x.startswith("TrainerCamp_" + k + "_") for x in T.KLIPY), k)

    def test_tekstury_z_fbx_bez_zmiany_bajtow(self):
        t = T.tekstury_z_fbx(fbx_z_teksturami())
        self.assertEqual(set(t), set(T.TEKSTURY))
        for i, n in enumerate(T.TEKSTURY):
            self.assertEqual(t[n], png(2048, 2048, bytes([65 + i]) * 40), n)

    def test_zly_rozmiar_albo_brak_tekstury_zatrzymuje(self):
        zle = dict(T.TEKSTURY); zle["trainer_character_3d_model_normal.png"] = (1024, 1024)
        with self.assertRaises(ValueError):
            T.tekstury_z_fbx(fbx_z_teksturami(zle))
        bez = dict(T.TEKSTURY); del bez["trainer_character_3d_model_metallic.png"]
        with self.assertRaises(ValueError):
            T.tekstury_z_fbx(fbx_z_teksturami(bez))

    def test_obca_paczka_nie_jest_instalowana(self):
        with tempfile.TemporaryDirectory() as tmp:
            z = Path(tmp) / T.NAME
            with zipfile.ZipFile(z, "w") as f:
                f.writestr("Model/" + T.MODEL, fbx_z_teksturami())
            with self.assertRaises(ValueError):
                T.zainstaluj(z, Path(tmp) / "cel")
            self.assertFalse((Path(tmp) / "cel").exists(), "nic nie może zostać zapisane przed sprawdzeniem SHA")

    def test_meta_ma_staly_guid(self):
        with tempfile.TemporaryDirectory() as tmp:
            p = Path(tmp) / "a.fbx"; p.write_bytes(b"x")
            T.meta(p, "animations/trener/a.fbx"); pierwszy = Path(str(p) + ".meta").read_text()
            T.meta(p, "animations/trener/a.fbx")
            self.assertEqual(pierwszy, Path(str(p) + ".meta").read_text())
            self.assertIn(hashlib.md5(b"braxhorn-oboz-trener:animations/trener/a.fbx").hexdigest(), pierwszy)

    def test_prywatne_pliki_poza_gitem_i_trener_wymagany_przed_unity(self):
        n = (R / "unity-tools/oboz/owner_trainer_assets.py").read_text("utf-8")
        self.assertIn("unity-city/Assets/Source/Prywatne/Oboz", n)
        self.assertIn('if not wydanie.get("draft")', n)
        self.assertIn("BRAXHORN_OBOZ_TRENER_BRAK", n)
        from unittest.mock import patch
        with tempfile.TemporaryDirectory() as folder, patch.object(T, "KOPIA_V4", Path(folder)/"missing.zip"), patch.object(T, "zasob", return_value=None):
            for mode in ("restore", "preflight"):
                with patch("sys.argv", ["trainer", mode]):
                    self.assertEqual(T.main(), 2)
        with patch.object(T, "zasob", side_effect=AssertionError("network")), patch("sys.argv", ["trainer","preflight"]):
            self.assertEqual(T.main(), 0)
        ignor = (R / ".gitignore").read_text("utf-8") + (R / "unity-city/.gitignore").read_text("utf-8") if (R / "unity-city/.gitignore").exists() else (R / ".gitignore").read_text("utf-8")
        self.assertIn("Assets/Source/Prywatne", ignor)


class NakladanieMixamo(unittest.TestCase):
    def setUp(self):
        self.h = (A / "naloz_mixamo.html").read_text("utf-8")

    def test_ruch_jest_przenoszony_a_nie_kopiowany(self):
        h = self.h
        self.assertIn("Q_model(t) = Q_klip(t) · T_klip⁻¹ · T_model", h)
        self.assertIn("wq(k.m[n]).multiply(k.T[n].clone().invert()).multiply(C.T[n])", h)
        # poza T obu szkieletów: ręce ±X, nogi −Y
        self.assertIn("[s+'Arm',s+'ForeArm',[x,0,0]]", h)
        self.assertIn("[s+'UpLeg',s+'Leg',[0,-1,0]]", h)
        # żadnych ścieżek pozycji ani skali z klipu na kościach modelu — tylko biodra, przeliczone do wymiarów modelu
        self.assertEqual(h.count(".position.copy("), 2, "pozycję wolno ustawić tylko biodrom (i przy przywracaniu spoczynku klipu)")
        self.assertIn("C.m.Hips.position.copy(C.m.Hips.parent.worldToLocal(ps))", h)
        self.assertNotIn("new THREE.AnimationMixer(model)", h, "klip nie może być odtwarzany wprost na modelu")

    def test_pomiary_obejmuja_dlugosci_kosci_podloze_i_blokade_ciala(self):
        for s in ("dlugoscKosciMm", "kierunekKonczynSt", "podeszwaNadPodlozemCm", "rekaWCieleCm", "getVertexPosition", "ZASADA_BEZ_PRZENIKANIA_POSTACI_20261201"):
            self.assertIn(s, self.h)

    def test_odsuniecie_rak_sprawdza_kazdy_krok_i_nie_udaje_gotowego(self):
        h = self.h
        self.assertIn("rr.clone().cross(d.n)", h)                       # obrót wokół r × n
        self.assertIn("if(n.gl<d.gl-1e-5) d=n; else { r.quaternion.copy(przed)", h)   # krok pogarszający jest cofany
        self.assertIn("bezWygladzaniaCm", h)
        self.assertIn("poCm", h)
        r = (A / "README.md").read_text("utf-8")
        self.assertIn("W TOKU, próg 0,5 cm NIE jest jeszcze spełniony", r)

    def test_raport_trenera_z_2_grudnia(self):
        p = json.loads((A / "trener_pomiary_20261202.json").read_text("utf-8"))
        self.assertEqual(set(p), set(T.KLIPY))
        for k, v in p.items():
            self.assertLessEqual(v["dlugoscKosciMm"], .01, k)          # kości nie są rozciągane
            self.assertLessEqual(v["kierunekKonczynSt"], .1, k)        # kończyny tam, gdzie w klipie
            self.assertEqual(v["wspolne"], 65, k)
            self.assertAlmostEqual(v["podeszwaNadPodlozemCm"][0], 0, delta=.05, msg=k)
        # uczciwy stan: blokada ciała NIE jest jeszcze spełniona — test pilnuje, żeby README tego nie ukrywał
        zle = sorted(k for k, v in p.items() if max(v["rekaWCieleCm"]) > .5)
        r = (A / "README.md").read_text("utf-8")
        self.assertIn("ręka w ciele ponad próg w %d z 27 klipów" % len(zle), r)
        self.assertIn("Nie był jeszcze\n  uruchomiony dla trenera", r)



U = R / "unity-city/Assets"


class TrenerWObozie(unittest.TestCase):
    """Kod trenera w Unity (właściciel 2.12, 01:08 i 01:43). Kompilację i ruch pokaże dopiero build."""

    def setUp(self):
        self.t = (U / "Oboz/BraxObozTrener.cs").read_text("utf-8") + (U / "Oboz/BraxObozKwestie.cs").read_text("utf-8")
        self.b = (U / "Editor/Oboz/BraxObozTrenerBudowa.cs").read_text("utf-8")
        self.c = (U / "Editor/Oboz/BraxObozCharacters.cs").read_text("utf-8")

    def test_trzy_polecenia_sprawdzane_z_prawdziwych_zdarzen(self):
        t = self.t
        self.assertIn('public enum Zadanie { Worki, Tarcze, Sparing }', t)
        for zdarzenie in ("BraxWorek.TrafionyPrzezGracza += Worek", "BraxMinigra.Rozpoczeta += MinigraStart", "BraxMinigra.Cios += Cios",
                          "BraxMinigra.Zakonczona += MinigraKoniec", "BraxObozWalka.Koniec += WalkaKoniec"):
            self.assertIn(zdarzenie, t)
            self.assertIn(zdarzenie.replace("+=", "-="), t, "każde zdarzenie musi być odpięte w OnDisable")
        for slowa in ("BRAX, NYXA — NA WORKI!", "BRAX, NYXA — NA TARCZE!", "BRAX, NYXA — DO RINGU! SPARING", "NIE TO ĆWICZENIE, BRAX!",
                      "RUSZ SIĘ, BRAX!", "TRENER: OCENA "):
            self.assertIn(slowa, t)
        w = (U / "Oboz/BraxObozWalka.cs").read_text("utf-8")
        self.assertIn("public static event System.Action<Rodzaj, int> Koniec;", w)
        self.assertIn("if (Koniec != null) Koniec(rodzaj, remis ? -1 : wygrana ? 0 : 1);", w)

    def test_ocena_1_do_6(self):
        t = self.t
        self.assertIn("int o = 6 - Mathf.Max(0, bledy) - Mathf.Max(0, ponaglenia);", t)
        self.assertIn("return Mathf.Clamp(o, 1, 6);", t)
        self.assertIn("powtorka = o <= 2; if (!powtorka) kolejne++;", t)      # ocena 1–2 = to samo jeszcze raz

        def ocena(z, bledy, pon, czas=0, cel=1, kto=0):                        # ten sam rachunek co w C#
            o = 6 - max(0, bledy) - max(0, pon)
            if z == "worki": o -= (czas > 90) + (czas > 150)
            elif z == "tarcze": o -= (cel < .75) + (cel < .5)
            elif kto == 1: o -= 1
            return min(6, max(1, o))
        self.assertEqual(ocena("worki", 0, 0, 60), 6)
        self.assertEqual(ocena("worki", 1, 1, 160), 2)
        self.assertEqual(ocena("tarcze", 0, 0, cel=.6), 5)
        self.assertEqual(ocena("tarcze", 0, 0, cel=.4), 4)
        self.assertEqual(ocena("sparing", 0, 0, kto=1), 5)
        self.assertEqual(ocena("sparing", 4, 4), 1)
        self.assertIn("WorkiSzybko = 90f, WorkiWolno = 150f", t)
        self.assertIn("if (celnosc < .75f) o--; if (celnosc < .5f) o--;", t)

    def test_trener_nie_chodzi_i_nie_jest_starym_npc(self):
        self.assertNotIn("BraxObozNpc", self.t.replace("///", ""))
        self.assertNotIn(".Move(", self.t)
        # 2.12.2026, 04:14 (właściciel: „trener jako sędzia na sparingu”): trener przestawia się TYLKO do ringu na start walki
        # i z powrotem na swoje miejsce poza kadrem — nie chodzi przez przedmioty.
        import re
        przestawienia = re.findall(r"transform\.position = ([A-Za-z]+)", self.t)
        self.assertEqual(sorted(przestawienia), ["MiejsceSedziego", "domTrenera"])
        self.assertIn("root.AddComponent<CapsuleCollider>()", self.b)             # gracz nie przejdzie przez trenera
        self.assertIn("Physics.CheckCapsule(", self.b)                            # trener nie staje w przedmiocie

    def test_trener_jest_wymagany_do_odprawy_calej_ligi(self):
        a = (U / "Editor/Oboz/BraxObozActors.cs").read_text("utf-8")
        self.assertIn('BraxObozTrenerBudowa.Postaw(info, player, walka, K);', a)
        self.assertIn('if(!info.GetComponentInChildren<BraxObozTrener>(true))', a)
        self.assertIn('throw new InvalidOperationException("OBÓZ · brak trenera do obowiązkowej odprawy")', a)
        self.assertNotIn('OBOZ_TRENER_POMINIETY', a)
        self.assertIn("OBOZ_TRENER_BRAK", self.b)
        self.assertIn('case "trener":', (U / "Editor/Oboz/BraxObozPbrPack.cs").read_text("utf-8"))
        self.assertIn('requiredClips ?? new[] { "Idle", "CombatIdle", "Walk", "Run", "Punch", "Kick", "Jump", "GettingUp", "HeadHit" }', self.c)
        self.assertIn('BraxObozCharacters.CreateCached(spec, k, false, new[] { "Idle" })', self.b)
        y = (R / ".github/workflows/oboz-unity-build.yml").read_text("utf-8")
        self.assertEqual(y.count("python3 unity-tools/oboz/owner_trainer_assets.py restore"), 2)
        for skrypt in ("Oboz/BraxObozTrener.cs", "Editor/Oboz/BraxObozTrenerBudowa.cs"):
            self.assertTrue((U / (skrypt + ".meta")).exists(), skrypt)

    def test_klipy_i_rozstaw_ramion_zgodne_z_pomiarem(self):
        import re
        klipy = re.search(r'Klipy = \{ ([^}]*) \}', self.b).group(1).replace('"', "").split(", ")
        pliki = re.findall(r'"([A-Za-z0-9]+_[0-9a-f]{12})"', re.search(r'Pliki = \{([^}]*)\}', self.b, re.S).group(1))
        rozstaw = [float(x.rstrip("f")) for x in re.search(r'RozstawRamion = \{ ([^}]*) \}', self.b).group(1).split(", ")]
        measured=["Idle", "Talk", "Talk2", "Point", "Point2", "Shout", "Wave", "Wave2"]
        self.assertEqual(klipy, measured+["Walk","PunchDemo"])
        self.assertEqual(len(klipy), len(pliki)); self.assertEqual(len(klipy), len(rozstaw))
        pom = json.loads((A / "trener_test_rozstaw_20261202.json").read_text("utf-8"))
        for n, p, r in zip(klipy, pliki, rozstaw):
            self.assertTrue(p.startswith(n + "_"), (n, p))
            self.assertIn("TrainerCamp_" + p, T.KLIPY)
            if n in measured:
                v = pom["TrainerCamp_" + p]
                self.assertEqual(v["rozstawRamionSt"], r, n)
                self.assertEqual(v["rekaWCieleCm"], [0, 0], n)
                self.assertLessEqual(v["dlugoscKosciMm"], .01, n)
            else:
                # Walking and the intervention are newly required. They are
                # original V4 takes, not measured by the older eight-clip audit.
                # Verify provenance without inventing penetration measurements.
                with zipfile.ZipFile(R / "unity-tools/oboz/trener/BRAXHORN_CAMP_TRENER_MIMIKA_V4.zip") as pack:
                    clip=pack.read("Animacje/TrainerCamp_"+p+".fbx")
                self.assertEqual(hashlib.sha256(clip).hexdigest()[:12],p.rsplit("_",1)[1])
                self.assertTrue(clip.startswith(b"Kaydara FBX Binary"))
        director=(U / "Oboz/BraxObozTrenerDzien.cs").read_text("utf-8")
        intervention=(U / "Oboz/BraxObozTrenerInterwencja.cs").read_text("utf-8")
        self.assertIn('if(klipy["Walk"]==null)',director)
        self.assertIn('if(klipy["PunchDemo"]==null)',intervention)

    def test_rozstaw_ramion_ten_sam_wzor_w_narzedziu_i_w_unity(self):
        h = (A / "naloz_mixamo.html").read_text("utf-8")
        self.assertIn("gora.clone().negate().cross(bok)", h)
        self.assertIn("Vector3 dol = -(d * Vector3.up), bok = d * r.bokLewy;", self.c)
        self.assertIn("Quaternion.AngleAxis(stopnie, Vector3.Cross(dol, bok).normalized) * r.lewe.rotation", self.c)
        self.assertIn("Quaternion.AngleAxis(stopnie, Vector3.Cross(dol, -bok).normalized) * r.prawe.rotation", self.c)
        self.assertIn("if (rozstaw != null) RozstawRamion(rozstaw, spec.armSpace);", self.c)

    def test_audyt_sceny_liczy_siedem_murali(self):
        s = (U / "Editor/Oboz/BraxObozSceneAudit.cs").read_text("utf-8")
        self.assertIn("internal const int ExpectedMurals=7;", s)
        e = (U / "Editor/Oboz/BraxObozEnvironment.cs").read_text("utf-8")
        import re
        self.assertEqual(len(re.findall(r"CabinMural\(cabin[1-4],", e)) + e.count("OriginalMural(pavilion,") + e.count("OriginalMural(gym,"), 7)



class GwizdekTrenera(unittest.TestCase):
    """Właściciel 2.12, 02:21: drugi gwizdek w dłoni, gwizdek na piersi i model bez zmian."""

    def test_drugi_gwizdek_bez_zmiany_modelu(self):
        g = (A / "trener_gwizdek.js").read_text("utf-8")
        self.assertIn("Model trenera NIE jest zmieniany", g)
        self.assertNotIn("g.setAttribute('position'", g)        # żadnej przeróbki siatki trenera
        self.assertNotIn("CanvasTexture", g)                    # ani jego tekstury
        self.assertIn("glowa.y+.005&&P[i*3+1]<glowa.y+.07", g)  # usta szukane pod daszkiem czapki
        self.assertIn("for(let j=1;j<=3;j++){ const a=kn(pal+j); if(a) ustawSwiat(a, K4().setFromAxisAngle(os_,", g)   # jedna oś zgięcia na palec
        self.assertIn("window.GWIZD_POMIAR", g)
        r = (A / "README.md").read_text("utf-8")
        self.assertIn("w grze jeszcze nie ma", r)

    def test_ruch_reki_jak_czlowiek_nie_robot(self):
        # właściciel 2.12, 02:33: „ręka mu jak robot idzie”; 02:35: „bark ucieka”
        g = (A / "trener_gwizdek.js").read_text("utf-8")
        self.assertIn("const b0=E0.clone().sub(S).normalize()", g)                 # start: łokieć tam, gdzie był w klipie
        self.assertIn("if(u<.12) return -.035*Math.sin(Math.PI*u/.12)", g)         # zamach
        self.assertIn("wr=wPoz(x-.07)", g)                                         # dłoń obraca się po ramieniu
        self.assertIn("K4().setFromAxisAngle(u,sila*Math.atan2(fp.clone().cross(gp).dot(u),fp.dot(gp)))", g)   # łokieć = zawias
        self.assertIn("obroc(BARK,pK,-9*wc-2.5*wd)", g)                            # bark idzie w górę z ręką
        self.assertIn("const kolys=x=>", g)                                        # kołysanie po opuszczeniu
        self.assertIn("K.najglebiej(2)", g)                                        # blokada ciała w każdej klatce ruchu
        r = (A / "README.md").read_text("utf-8")
        self.assertIn("ręka w ciele do 0,9 cm (próg 0,5 — jeszcze\n  nie spełniony", r)    # uczciwy stan pomiaru



class StandardWygladuPostaci(unittest.TestCase):
    """ZASADY 6.1 (właściciel 18.11: „żadnych błysków świecących”; 2.12.2026, 02:46: „co dotyczy każdej postaci… zero
    błyszczenia”): połysk 0,00, metaliczność 0, faktura ×1,3 — ustawienie „6 bez odblasku” z pokoju prób."""

    def test_brax_i_nyxa_w_obozie(self):
        # shader Areny jest kopią 1:1 (pilnuje go suma SHA-256) — standard siedzi w shaderze obozu, podmienianym w scenie
        s = (U / "Oboz/ObozPostacAreny.shader").read_text("utf-8")
        self.assertIn('Shader "Braxhorn/Oboz Postac Areny"', s)
        ak = (U / "Editor/Oboz/BraxObozActors.cs").read_text("utf-8")
        self.assertIn('mats[i] = new Material(mats[i]) { shader = standard,', ak)
        self.assertIn('"BRAX_POSTAC obóz: " + nazwa + " — materiałów BEZ standardu: " + bezStandardu', ak)
        for deklaracja in ('_Gladkosc ("Polysk (standard gry: 0)", Range(0,1)) = 0', '_MetalMnoznik ("Metalicznosc (standard gry: 0)", Range(0,1)) = 0',
                           '_SilaNormalnych ("Faktura, mapa normalnych (standard gry: 1.3)", Range(0,2)) = 1.3'):
            self.assertIn(deklaracja, s)
        # ZASADY 6.2: pokrętła muszą być UŻYTE w liczeniu światła, nie tylko zadeklarowane
        self.assertIn("o.Metallic = packed.r * _MetalMnoznik;", s)
        self.assertIn("o.Smoothness = packed.a * _Gladkosc;", s)
        self.assertIn("n.xy *= _SilaNormalnych;", s)
        self.assertNotIn("o.Smoothness = packed.a;", s)

    def test_trener(self):
        c = (U / "Editor/Oboz/BraxObozCharacters.cs").read_text("utf-8")
        i = c.index('else if (c.id == "trener")')
        blok = c[i:i + 700]
        for ustawienie in ('mat.SetFloat("_MetallicScale", 0f);', 'mat.SetFloat("_RoughnessFloor", 1f);', 'mat.SetFloat("_BumpScale", 1.3f);'):
            self.assertIn(ustawienie, blok)
        sh = (U / "Oboz/ObozCharacter.shader").read_text("utf-8")
        self.assertEqual(sh.count("max(.96,_RoughnessFloor)"), 2)       # podłoga szorstkości 1 daje gładkość dokładnie 0
        self.assertNotIn("_RoughnessFloor,.96)", sh)

    def test_podglad_z_narzedzia_tez_bez_polysku(self):
        h = (A / "naloz_mixamo.html").read_text("utf-8")
        self.assertIn("if(m.specular) m.specular.set(0,0,0); if('shininess' in m) m.shininess=0;", h)


if __name__ == "__main__":
    unittest.main()
