"""Coverage of camp route endpoints and group handoff. Unity still checks actual paths."""
from pathlib import Path
import math
import re
import unittest


ASSETS = Path(__file__).resolve().parents[3] / "unity-city/Assets"


def part(src, start, end):
    return "".join(src.split(start, 1)[1].split(end, 1)[0].split())


class CampTransitions(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        def source(path):
            return (ASSETS / path).read_text(encoding="utf-8")
        cls.director = source("Oboz/BraxObozTrenerDzien.cs")
        cls.group = source("Oboz/BraxObozLigaDzien.cs")
        cls.circuit = source("Oboz/BraxObozLigaZajecia.cs")
        cls.editor = source("Editor/Oboz/BraxObozTrainingSetup.cs")
        cls.review = source("Editor/Oboz/BraxObozDayReview.cs")

    def test_review_can_find_every_prescribed_player_station(self):
        schedule = (ASSETS / "Oboz/BraxObozHarmonogram.cs").read_text(encoding="utf-8")
        daily = part(schedule, "P[,] StacjeGracza", "};")
        tasks = re.findall(r"P\.(\w+)", daily)
        self.assertEqual(len(tasks), 5 * 4)
        resolvers = part(self.review, "static IBraxInterakcja FindInput(", "static void ValidateDay(")
        for task in set(tasks):
            self.assertRegex(resolvers, r"(?:task==|return)P\." + task + r"\b")
        drive = part(self.review, "static void DriveDay()", "static void ValidateDay(")
        for call in ("activeInput.Kontekst(", "activeInput.Wykonaj(", "BraxObozBieznia.KrokKontroli(",
                     "BraxObozCwiczenie.KrokKontroli(", "BraxMinigra.CiosKontroli(", "bag.Unik(bag.KierunekUniku)"):
            self.assertIn(call, drive)
        for bypass in ("TravelTo(", "ZapiszProbe(", ".Wynik(", ".Zmierz(", "oczekiwanyUnik"):
            self.assertNotIn(bypass, drive)

    def test_review_uses_the_same_taps_and_dodge_cue_as_the_player(self):
        def src(name):
            return (ASSETS / ("Oboz/" + name + ".cs")).read_text(encoding="utf-8")
        pads = part(src("BraxMinigra"), "public static bool CiosKontroli()", "#endif")
        self.assertIn("instancja.WybierzCios(instancja.kombo[instancja.krok])", pads)
        self.assertNotIn(".OcenCios(", pads)
        self.assertNotIn(".Uderz(", pads)
        bag = "".join(src("BraxObozWahadlo").split())
        self.assertIn("KierunekUniku=>GotowyDoUniku?oczekiwanyUnik:0", bag)
        self.assertIn('"UNIKL",h,kierunek<0))Unik(-1)', bag)
        self.assertIn('"UNIKP",h,kierunek>0))Unik(1)', bag)
        belt = src("BraxObozBieznia")
        driver = part(belt, "public static void KrokKontroli(", "#endif")
        self.assertIn("active.NacisnijKrok(active.rytm.NastepnaStrona)", driver)
        self.assertIn("active.matchedSeconds>=10f", driver)
        self.assertIn("Mathf.FloorToInt(100f*matchedSeconds)", belt)
        exercise = part(src("BraxObozCwiczenie"), "public static void KrokKontroli(", "#endif")
        for step in ("PrzechwytLiny(e.NastepnaLewa)", "NacisnijDrazek(!e.opuszczaDrazek)",
                     "SkoczNaSkakance()", "ProsbaKoncaSkakanki()"):
            self.assertIn(step, exercise)

    def test_race_recording_includes_approach_and_entire_heat(self):
        shot = part(self.director, "public string UjecieFilmu", "#endif")
        self.assertIn('if(scenaDnia==Scena.DoBiegu||scenaDnia==Scena.Bieg)return"03_Start_"+(seriaBiegu+1);', shot)
        self.assertNotIn("UjecieStartu", shot)
        finish = part(self.director, "case Scena.Bieg:", "case Scena.DoStolu:")
        self.assertLess(finish.index("if(BraxObozWyscig.Trwa)break;"), finish.index("UkonczylProbe("))
        self.assertLess(finish.index("UkonczylProbe("), finish.index("Etap(Scena.Swobodnie)"))

    def test_automatic_recording_keeps_one_race_and_bounded_audio(self):
        src = (ASSETS / "Editor/Oboz/BraxObozFilm.cs").read_text(encoding="utf-8")
        batch = part(src, "internal static void ReviewFrame(", "internal static void AbortReview")
        self.assertIn("camera.Render()", batch)
        self.assertIn("finally{camera.targetTexture=old;RenderTexture.active=previous;}", batch)
        self.assertIn('segment=="03_Bieg"&&heatMask!=7', src)
        self.assertIn("apad=whole_len={sampleCount},atrim=end_sample={sampleCount}", src)
        self.assertNotIn("apad -shortest", src)
        self.assertLess(src.index('if(!Successful(mux,'), src.index('File.Move('))
        self.assertIn('destination=Path.Combine(folder,"Niepelne")', src)
        self.assertIn('Path.Combine(destination,prefix+".mp4")', src)
        self.assertIn('if(!offline)offline=AudioRenderer.Start()', src)
        self.assertIn('BraxObozFilm.PrepareReviewAudio()', self.review)

    def test_day_is_stopped_at_alarm_before_a_second_briefing(self):
        transition = part(self.review, "if (transitionDay > 0)", "if (dayScopeDone ||")
        self.assertIn('DirectorStage()=="SenPoranny"&&nextAlarm&&nextAlarm.isPlaying', transition)
        self.assertLess(transition.index("ValidateDay(d)"),transition.index("BeginCameraFixture()"))
        fixture = part(self.review, "static void BeginCameraFixture()", "static Day CurrentDay()")
        self.assertLess(fixture.index("coach.enabled=false;"),fixture.index("player.TravelTo(assemblyPoint)"))
        self.assertNotIn("ZakonczPoranek(", self.review)

    def test_dawn_lamp_is_released_after_camera_ownership(self):
        src = (ASSETS / "Oboz/BraxObozLocalLight.cs").read_text(encoding="utf-8")
        self.assertLess(src.index("if(sterowanieFilmu)return;"),src.index("source.intensity=cel"))
        self.assertIn("punkt.sterowanieFilmu=true;", self.director)
        self.assertIn("oprawaDomku.sterowanieFilmu=false;", self.director)
        self.assertIn("d.dawnCabinIntensity>=1.65f", self.review)
        self.assertIn("d.eveningPathLights>0 && d.fireIntensity>0f", self.review)

    def test_station_arrival_and_avoidance_use_the_actual_body(self):
        walk = part(self.circuit, "bool IdzTrasa(", "bool PrzygotujCwiczenie(")
        self.assertIn("Mathf.MoveTowards(state.tempoDojscia", walk)
        self.assertIn("WolnyKrokDojscia(i,bok", walk)
        self.assertIn("WolnyKrokDojscia(i,-bok", walk)
        self.assertIn("body.Move(", walk)
        self.assertNotIn("ZapiszProbe(", walk)
        self.assertNotIn("actor.position=", walk)
        self.assertIn("ZadanieDoPrzypomnienia(", self.director)

    def test_meal_and_fire_reservations_follow_whole_group_acquisition(self):
        for start, end, acquire in (
            ("bool RozpocznijPodejscieDoPosilku(", "public static Vector3 PunktPoPosilku", "RozpocznijDrogiDnia(paths,q,doStolu:true)"),
            ("bool PodejdzDoOgniska()", "bool IdzTreneraDoOgniska(", "RozpocznijDojscie(p,q)"),
        ):
            block = part(self.director, start, end)
            taken = block.index("if(!LigaDnia." + acquire + ")returnfalse;")
            self.assertLess(block.index("!m||!m.miejsce||!m.wyjscie"), taken)
            self.assertLess(taken, block.index("Rezerwuj("))
            self.assertLess(taken, block.index("poraDnia.Ustaw("))
        take = part(self.group, "public bool PrzejmijSceneDnia()", "public void OddajSceneDnia()")
        self.assertLess(take.index("for(intj=0;j<i;j++)OddajPoBiegu(j)"), take.index("ScenaDnia=true"))

    def test_dining_queue_uses_existing_waiting_positions_and_doorway_order(self):
        arrival = part(self.director, "bool RozpocznijPodejscieDoPosilku(", "static void SkretDoLawy(")
        departure = part(self.director, "bool WyjscieZeStolowki()", "void OtwierajDrzwiDlaGrupy(")
        for route in (arrival, departure):
            self.assertIn("PunktPoPosilku(m.podejscie,i)", route)
            self.assertIn("SkretDoLawy(m,outvaros,outvarskret)", route)
        self.assertIn("miejsce,m.podejscie.position,m.prog.position,m.wewnatrz.position,os,skret,m.wyjscie.position", arrival)
        self.assertIn("skret,os,m.wewnatrz.position,m.prog.position,m.podejscie.position,koniec", departure)
        self.assertIn("odStolu:true", departure)
        walk = part(self.group, "public bool KrokDojscia(", "public void SpoczynekGrupy(")
        self.assertIn("odcinekDnia[i]==1&&odcinekDnia[i-1]<4", walk)
        self.assertIn("odcinekDnia[i]==0&&odcinekDnia[i+1]<3", walk)
        self.assertIn("OdcinekDomku(i)||powrotDoLozek||WStolowce(i)", walk)
        sidestep = part(self.circuit, "public bool PodejdzDoBiegu(", "bool WolnyKrokDojscia(")
        self.assertIn("blocked&&blokuje>=0&&step.sqrMagnitude>1e-10f", sidestep)
        self.assertIn("ScenaDnia&&!OdcinekDomku(i)&&!WStolowce(i)&&state.bezPostepu>=.05f", sidestep)
        self.assertIn("!WolnyKrokDojscia(i,obejscie,", sidestep)

    def test_front_bench_turn_clears_open_leaf_and_bench_even_with_arrival_tolerance(self):
        # Coordinates in metres from build_oboz_service_models.py and CanteenPlaces.
        turn = part(self.director, "static void SkretDoLawy(", "public static Vector3 PunktPoPosilku(")
        offset = float(re.search(r"Mathf.Max\(0f,([.0-9]+)f\*K-", turn).group(1))
        corner = float(re.search(r"skret=os\+doLawy\*\(([.0-9]+)f\*K", turn).group(1))
        step = "".join(self.circuit.split())
        tolerance = float(re.search(r"promienCelu=pieszo\?([.0-9]+)f", step).group(1))
        radius = float(re.search(r"floatradius=([.0-9]+)f\*K", step).group(1))
        margin = radius + tolerance
        door_tip = -4.50 - .02 + .90
        bench_front = -1.80 - .93 - .21
        final_z = -1.80 - .93 - .70
        self.assertLess(final_z - door_tip, radius)
        z = max(-4.50 + offset, final_z)
        for seat_x in (-3.708, -1.692, 1.692, 2.70, 3.708):
            x = math.copysign(corner, seat_x)
            self.assertGreater(z - door_tip, margin)
            self.assertGreater(bench_front - z, margin)
            self.assertGreater(abs(x) - .50, margin)
            self.assertGreater(abs(seat_x), abs(x))

    def test_referee_from_arena_two_has_time_to_reach_the_campfire_and_reset_heading(self):
        src = "".join(self.director.split())
        speed = float(re.search(r"MarszTrenera=([.0-9]+)f", src).group(1))
        normal = float(re.search(r"LimitPrzejscia=([.0-9]+)f", src).group(1))
        # Arena 2 at (44, -74). The referee stands beyond the 5 m mat + 1.4 m.
        judge = (44, -74 - 5 - 1.4)
        arch = (-67 + 2.411, -7 + 5.821)
        finish = (-67 + 1.646, -7 + 3.973)
        seconds = (math.dist(judge, arch) + math.dist(arch, finish)) / speed
        self.assertGreater(seconds, normal)
        self.assertIn("Mathf.Min(d.magnitude,MarszTrenera*K*dt)", src)
        self.assertIn("Mathf.Max(LimitPrzejscia,droga/(MarszTrenera*K)+9f)", src)
        self.assertIn("if(limitDoOgniska<=0f)", src)
        self.assertIn("limitDoOgniska=LimitMarszu(transform.position,zakretyTrenera,zakretTrenera,", src)
        self.assertIn("scenaDnia==Scena.DoOgniska?Mathf.Max(LimitPrzejscia,limitDoOgniska):LimitPrzejscia", src)
        self.assertIn("CzyPrzejscie()&&czasSceny>limit", src)
        night = part(self.director, "case Scena.Zasypianie:", "string wynik=BraxObozPlan.Sen()")
        self.assertIn("Quaternion.RotateTowards(transform.rotation,domObrot,", night)
        self.assertIn("wDomu=Quaternion.Angle(transform.rotation,domObrot)", night)
        self.assertIn("if(!leza||!wDomu", night)

    def test_retries_expire_without_claiming_the_checkpoint(self):
        free = part(self.director, "void SwobodnyDzien(", "bool DrogaZDomkow()")
        self.assertIn("if(czasWejscia>0f&&Time.time<ponowienieDnia){OdliczStart(dt);return;}", free)
        self.assertIn("if(!RozpocznijPodejscieDoPosilku(typ))PonowPrzejscie(dt)", free)
        self.assertIn("if(!PodejdzDoOgniska())PonowPrzejscie(dt)", free)
        retry = part(self.director, "void PonowPrzejscie(", "bool MoznaPodjac()")
        for rule in ("ponowienieDnia=Time.time+.5f", "if(czasWejscia>=5f)OddajPoBledzie()",
                     "wznowEtap=true"):
            self.assertIn(rule, retry)
        self.assertLess(retry.index("ZwolnijDzien();"), retry.index("lozkaDnia=null"))
        for skip in ("ZjedzPosilek(", "ZakonczOgnisko(", "ZatwierdzDzien(", "BraxObozPlan.Sen("):
            self.assertNotIn(skip, retry)
        released = part(self.director, "void OddajMiejscaDnia()", "bool NowyDzien()")
        self.assertIn("p.Key.enabled=p.Value", released)
        self.assertIn("LigaDnia.OddajSceneDnia()", released)
        self.assertIn("OddajMiejscaDnia();", released)

    def test_navigation_uses_the_actual_individual_assembly_endpoints(self):
        self.assertIn("WyznaczSzereg(trener,T.N,out p,out q)", self.group)
        self.assertIn("BraxObozLiga.WyznaczSzereg(", self.editor)
        self.assertIn("int slot=bed.domek*2+bed.numer", self.editor)
        self.assertIn("assigned.Add(slot)", self.editor)
        self.assertIn("points.Add(row[slot])", self.editor)
        self.assertIn("morning.Count!=40", self.editor)
        self.assertIn("night.Count!=30", self.editor)
        self.assertIn('Read<Vector3[]>(league, "celeDnia")', self.review)
        self.assertIn("arrivals[i] - day.assemblyTargets[i]", self.review)
        self.assertIn("d.assemblyTargets.Length == 10 && d.assemblyArrivals.Length == 10", self.review)

    def test_bag_endpoint_needs_the_same_floor_in_game_and_editor(self):
        self.assertIn("if(!PodejscieDoWorka(bag,out var at))continue", self.circuit)
        self.assertIn("BraxObozLiga.PodejscieDoWorka(bag,out var podejscie)", self.editor)
        self.assertIn("bag.transform.position-Vector3.up*bag.dol+Vector3.back*1.05f*K", self.circuit)
        self.assertIn("bagRoutes.Count!=14", self.editor)
        self.assertIn('floor?null:"NoFloor"', self.editor)
        routes = part(self.editor, "foreach(var route in evening.Concat(morning)", "finally{if(instance.valid)")
        self.assertIn(".Concat(bagRoutes)", routes)
        self.assertLess(routes.index("if(route.status!=null)"), routes.index("NavMesh.SamplePosition"))
        self.assertIn("NavMesh.SamplePosition(route.end,outvarb,.65f*K", routes)
        self.assertIn("Mathf.Abs(b.position.y-route.end.y)<.4f*K", routes)
