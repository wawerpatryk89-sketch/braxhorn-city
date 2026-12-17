using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEngine;
using W = BraxWnetrzaKit;

// MIASTO MISTRZÓW / KASYNO WAWER, owner 13.12.2026.
// VIP liquor cabinet -> coded entrance -> continuous stairs behind B1 -> private club at B2.
// All dimensions here are NOMINAL metres. CasinoHall applies K once, after W.Zapisz.
public static partial class BraxChampionsCasinoT11
{
    public const float PrivateDoorX0 = -31.8f, PrivateDoorX1 = -30.4f, PrivateSlide = 1.65f;
    public const float PrivateFloor = -8.6f, PrivateHeight = 3.2f;
    public const float PrivateX0 = -36f, PrivateX1 = -25f, PrivateZ0 = 16.7f, PrivateZ1 = 26.7f;
    public const float ShaftX0 = -32f, ShaftX1 = -28.6f, ShaftZ0 = 29.25f, ShaftZ1 = 36.93f;
    public const float FlightZ0 = 30.85f, FlightZ1 = 35.33f, FlightWidth = 1.4f;
    public const int PrivateFlights = 3, PrivateSteps = 16;
    const float PrivateDoorH = 2.4f, PrivateTread = .28f;
    // Cut wall openings to the underside of each slab. Only marble owns the walking surface.
    const float PrivateVipSlab = .10f, PrivateLandingSlab = .14f, PrivateStepSlab = .055f;
    const string PrivateSource = "Assets/Source/Mistrzowie/CasinoT11/PrivateClub";

    // Split EVERY rear wall finish and collider. Never put a transparent/invisible box across the entrance.
    static void PrivateRearPanel(Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool solid)
    {
        PrivateOpening(x0, x1, y0, y1, PrivateDoorX0, PrivateDoorX1, VpY - PrivateVipSlab, VpY + PrivateDoorH,
            (a, b, c, d) => W.MM(m, a, b, c, d, z0, z1, solid));
    }
    static void PrivateOpening(float x0, float x1, float y0, float y1, float dx0, float dx1, float dy0, float dy1,
        Action<float, float, float, float> emit)
    {
        float a = Mathf.Max(x0, dx0), b = Mathf.Min(x1, dx1), c = Mathf.Max(y0, dy0), d = Mathf.Min(y1, dy1);
        if (a >= b || c >= d) { emit(x0, x1, y0, y1); return; }
        if (x0 < a) emit(x0, a, y0, y1);
        if (b < x1) emit(b, x1, y0, y1);
        if (y0 < c) emit(a, b, y0, c);
        if (d < y1) emit(a, b, d, y1);
    }
    static void PrivateRearFacade(Transform parent, string name, Material m, float x0, float x1,
        float y0, float y1, float z0, float z1, bool solid)
    {
        int n = 0;
        PrivateOpening(x0, x1, y0, y1, PrivateDoorX0, PrivateDoorX1, VpY - PrivateVipSlab, VpY + PrivateDoorH,
            (a, b, c, d) => B(parent, name + " | private opening " + (++n), m,
                (a + b) * .5f, (c + d) * .5f, (z0 + z1) * .5f, b - a, d - c, z1 - z0, solid, true));
    }
    static void PrivateApron()
    {
        void Slab(string label, float x0, float x1, float z0, float z1)
            => B(shell, "T11 stone plot apron north | " + label, paving,
                (x0 + x1) * .5f, .18f, (z0 + z1) * .5f, x1 - x0, .055f, z1 - z0, true, true);
        Slab("west", -59.8f, ShaftX0, 29f, 49.75f);
        Slab("east", ShaftX1, 59.8f, 29f, 49.75f);
        Slab("south", ShaftX0, ShaftX1, 29f, ShaftZ0);
        Slab("north", ShaftX0, ShaftX1, ShaftZ1, 49.75f);
    }
    static Transform PrivatePoint(Transform parent, string name, Vector3 p)
    {
        var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = p; return t;
    }

    // Called while the hall frame is still identity; the stationary controller's origin must stay at zero.
    public static void PrivateAccess(Transform hall, Transform shelf, Bounds closed, Material metal, Material black, Material glow)
    {
        var go = new GameObject("T11 VIP | panel kodowy i wyjście od środka"); go.transform.SetParent(hall, false);
        var motor = go.AddComponent<BraxChampionsSzafa>();
        motor.zawias = shelf; motor.przesuw = Vector3.right * PrivateSlide;
        motor.punkty = new Transform[0];                // no old AKCJA interaction may bypass the PIN
        motor.komunikat = "";
        var access = go.AddComponent<BraxChampionsPrivateAccess>(); access.drzwi = motor;
        access.panel = PrivatePoint(go.transform, "Panel PIN", new Vector3(-32.7775f, VpY + 1.20f, 25.94f));
        access.wyjscie = PrivatePoint(go.transform, "Wyjście bez kodu", new Vector3(-31.7775f, VpY + 1.20f, 28.80f));
        access.oko = PrivatePoint(go.transform, "Kamera panelu", new Vector3(-32.04f, VpY + 1.29f, 25.94f));
        access.celKamery = access.panel;
        var open = closed; open.center += Vector3.right * PrivateSlide; closed.Encapsulate(open);
        access.obszarRuchu = closed;
        var keys = new BraxChampionsMeshBatch();
        void Keypad(Vector3 centre, bool inside)
        {
            keys.RoundedBox(metal, centre, new Vector3(.045f, .32f, .22f), .015f, Quaternion.identity, 2);
            keys.Box(black, centre + Vector3.right * .026f, new Vector3(.008f, .27f, .18f), Quaternion.identity);
            keys.Box(glow, centre + new Vector3(.032f, .092f, 0f), new Vector3(.009f, .032f, .14f), Quaternion.identity);
            if (inside)
            {
                keys.RoundedBox(metal, centre + Vector3.right * .037f, new Vector3(.02f, .13f, .13f), .018f, Quaternion.identity, 2);
                return;
            }
            for (int i = 0; i < 12; i++)
            {
                var p = centre + new Vector3(.037f, .035f - i / 3 * .048f, -.055f + i % 3 * .055f);
                keys.RoundedBox(metal, p, new Vector3(.015f, .036f, .042f), .006f, Quaternion.identity, 1);
                string digit = i < 9 ? (i + 1).ToString() : i == 9 ? "C" : i == 10 ? "0" : "X";
                BraxChampionsLetters3D.Text(keys, black, black, digit, p + new Vector3(.009f, -.009f, 0f), 90f, .019f, .0015f, .10f);
            }
        }
        Keypad(access.panel.localPosition, false); Keypad(access.wyjscie.localPosition, true);
        keys.Build(hall, "T11 VIP | fizyczne panele dostępu", BraxChampionsKasynoSprzet.Out + "/Meshes", false, 1f);
    }

    static void PrivateStairs(Material marble, Material wall, Material metal, Material light)
    {
        float top = VpY + 2.65f, bottom = PrivateFloor - .20f;
        // The shaft starts 9 cm behind the B1 retaining wall (its north face is z=29.16).
        W.MM(wall, ShaftX0, ShaftX0 + .20f, bottom, top, ShaftZ0, ShaftZ1, true);
        W.MM(wall, ShaftX1 - .20f, ShaftX1, bottom, top, ShaftZ0, ShaftZ1, true);
        W.MM(wall, ShaftX0 + .20f, ShaftX1 - .20f, bottom, top, ShaftZ1 - .20f, ShaftZ1, true);
        W.MM(wall, ShaftX0, ShaftX1, top, top + .16f, ShaftZ0, ShaftZ1, true);
        // South shaft wall has two different openings: VIP at the top, B2 return corridor at the bottom.
        PrivateOpening(ShaftX0 + .20f, -30.3f, bottom, top, PrivateDoorX0, PrivateDoorX1, VpY - PrivateVipSlab, VpY + PrivateDoorH,
            (a, b, c, d) => W.MM(wall, a, b, c, d, ShaftZ0, ShaftZ0 + .20f, true));
        PrivateOpening(-30.3f, ShaftX1 - .20f, bottom, top, -30.2f, -28.8f, PrivateFloor - PrivateLandingSlab, PrivateFloor + 2.75f,
            (a, b, c, d) => W.MM(wall, a, b, c, d, ShaftZ0, ShaftZ0 + .20f, true));
        // Divider ends at the landings so the player can make both turns.
        W.MM(wall, -30.4f, -30.2f, bottom, top, FlightZ0, FlightZ1, true);
        W.MM(marble, PrivateDoorX0, PrivateDoorX1, VpY - PrivateVipSlab, VpY, VpZ1, FlightZ0, true);
        W.MM(wall, -32f, -31.8f, VpY, top, 27.35f, ShaftZ0, true);
        W.MM(wall, -30.4f, -30.2f, VpY, top, 27.35f, FlightZ0, true);
        W.MM(wall, -32f, -30.2f, top, top + .16f, 27.35f, ShaftZ0, true);
        // B2 passage below the garage slab and the lowest intermediate landing.
        W.MM(marble, -30.2f, -28.8f, PrivateFloor - PrivateLandingSlab, PrivateFloor, PrivateZ1, FlightZ1, true);
        foreach (float x in new[] { -30.4f, -28.8f })
            W.MM(wall, x, x + .20f, PrivateFloor, PrivateFloor + PrivateHeight, PrivateZ1, ShaftZ0, true);
        W.MM(wall, -30.2f, -28.8f, PrivateFloor + PrivateHeight, PrivateFloor + PrivateHeight + .12f, PrivateZ1, ShaftZ0, true);

        float drop = (VpY - PrivateFloor) / PrivateFlights, rise = drop / PrivateSteps;
        // Close only the side of the B2 return corridor beneath the south landing.
        // The second turn above this wall and the full 1.40 m return path stay free.
        float lowerLandingSoffit = VpY - (PrivateFlights - 1) * drop - PrivateLandingSlab;
        W.MM(wall, -30.4f, -30.2f, PrivateFloor, lowerLandingSoffit,
            ShaftZ0 + .20f, FlightZ0, true);
        for (int f = 0; f < PrivateFlights; f++)
        {
            bool north = f % 2 == 0; float x = north ? -31.1f : -29.5f;
            float startY = VpY - f * drop, endY = startY - drop;
            float startZ = north ? FlightZ0 : FlightZ1, endZ = north ? FlightZ1 : FlightZ0;
            for (int i = 0; i < PrivateSteps; i++)
            {
                float za = startZ + (north ? 1f : -1f) * i * PrivateTread;
                float zb = za + (north ? 1f : -1f) * PrivateTread;
                float y = startY - (i + 1) * rise;
                // A riser ends against the underside of the tread or landing above it.
                float upperSlab = i == 0 ? (f == 0 ? PrivateVipSlab : PrivateLandingSlab) : PrivateStepSlab;
                float riserTop = startY - i * rise - upperSlab;
                W.MM(marble, x - .70f, x + .70f, y - PrivateStepSlab, y, Mathf.Min(za, zb), Mathf.Max(za, zb));
                W.MM(wall, x - .70f, x + .70f, y, riserTop, za - .012f, za + .012f);
                W.Rura(metal, new Vector3(x - .66f, y + .003f, za), new Vector3(x + .66f, y + .003f, za), .008f, 6);
            }
            W.Rampa(new Vector3(x, startY, startZ), new Vector3(x, endY, endZ), FlightWidth);
            float lz0 = north ? FlightZ1 : ShaftZ0 + .20f, lz1 = north ? ShaftZ1 - .20f : FlightZ0;
            W.MM(marble, -31.8f, -28.8f, endY - PrivateLandingSlab, endY, lz0, lz1, true);
            foreach (float side in new[] { -.64f, .64f })
                W.Rura(metal, new Vector3(x + side, startY + .92f, startZ), new Vector3(x + side, endY + .92f, endZ), .024f, 10);
            W.Lampa("T11 prywatne schody | światło spocznika", new Vector3(-30.3f, endY + 2.30f, (lz0 + lz1) * .5f), .85f, 4f * K, new Color(1f, .77f, .45f));
            W.MM(light, -31.72f, -31.69f, endY + .28f, endY + .34f, lz0 + .15f, lz1 - .15f);
        }
        // The upper landing is a corridor, not an open edge into the next flight.
        W.Lampa("T11 VIP | dyskretne światło przejścia", new Vector3(-31.1f, VpY + 2.25f, 29.35f), .65f, 3.5f * K, new Color(1f, .78f, .45f));
    }

    static void PrivateClub(Transform hall, Material marble, Material walnut, Material metal, Material light)
    {
        var room = PrivatePoint(hall, "T11 B2 | Braxhorn: heaven on earth", Vector3.zero);
        W.Grupa = room; W.Wnetrze = true;
        PrivateStairs(marble, walnut, metal, light);
        var velvet = BraxChampionsFoundation.Fotoskan("t11_private_burgundy_velvet", "velour_velvet", .40f,
            new Color(.30f, .018f, .045f), BraxChampionsFoundation.MeanVelvet);
        BraxChampionsInteriorLight.Apply(velvet, BraxChampionsInteriorLight.Walls);
        float y = PrivateFloor, ceilingY = y + PrivateHeight;
        W.MM(marble, PrivateX0, PrivateX1, y - .16f, y, PrivateZ0, PrivateZ1, true);
        W.MM(walnut, PrivateX0, PrivateX0 + .20f, y, ceilingY, PrivateZ0, PrivateZ1, true);
        W.MM(walnut, PrivateX1 - .20f, PrivateX1, y, ceilingY, PrivateZ0, PrivateZ1, true);
        W.MM(walnut, PrivateX0 + .20f, PrivateX1 - .20f, y, ceilingY, PrivateZ0, PrivateZ0 + .20f, true);
        PrivateOpening(PrivateX0 + .20f, PrivateX1 - .20f, y, ceilingY, -30.2f, -28.8f, y, y + 2.75f,
            (a, b, c, d) => W.MM(walnut, a, b, c, d, PrivateZ1 - .20f, PrivateZ1, true));
        W.MM(walnut, PrivateX0, PrivateX1, ceilingY, ceilingY + .12f, PrivateZ0, PrivateZ1, true);
        foreach (float z in new[] { PrivateZ0 + .23f, PrivateZ1 - .23f })
        {
            // Rear wall trims also leave the full exit aperture clear.
            PrivateOpening(PrivateX0 + .20f, PrivateX1 - .20f, y + .08f, y + .11f,
                z > 25f ? -30.2f : 100f, z > 25f ? -28.8f : 101f, y, y + 2.75f,
                (a, b, c, d) => W.MM(metal, a, b, c, d, z - .008f, z + .008f));
            W.MM(metal, PrivateX0 + .25f, PrivateX1 - .25f, ceilingY - .17f, ceilingY - .14f, z - .008f, z + .008f);
            W.MM(light, PrivateX0 + .35f, PrivateX1 - .35f, ceilingY - .13f, ceilingY - .115f, z + .03f, z + .055f);
        }
        foreach (float x in new[] { PrivateX0 + .23f, PrivateX1 - .23f })
        {
            W.MM(metal, x - .008f, x + .008f, y + .08f, y + .11f, PrivateZ0 + .20f, PrivateZ1 - .20f);
            W.MM(metal, x - .008f, x + .008f, ceilingY - .17f, ceilingY - .14f, PrivateZ0 + .20f, PrivateZ1 - .20f);
            for (float z = 17.45f; z < 26f; z += 1.50f)
                W.MM(velvet, x - .012f, x + .012f, y + .45f, ceilingY - .42f, z - .55f, z + .55f);
        }
        // Burgundy inset behind the U booth; the gold 3D lettering has an actual 4 cm body and bevel.
        W.MM(velvet, -33.20f, -27.80f, y + .30f, ceilingY - .35f, 16.903f, 16.930f);
        W.MM(metal, -33.22f, -27.78f, y + .27f, y + .30f, 16.903f, 16.940f);
        BraxChampionsFoundation.Optional("T11 napis Braxhorn: heaven on earth", () => PrivateSign(room, metal));
        BraxChampionsFoundation.Optional("T11 loża, bar i scena B2", () => BraxChampionsKasynoSprzet.PrivateClubFurniture(room, y));
        foreach (var p in new[] { new Vector3(-30.5f, y + 2.75f, 20.25f), new Vector3(-34.4f, y + 2.75f, 22.20f), new Vector3(-26.5f, y + 2.75f, 23.8f) })
            W.Lampa("T11 B2 | bursztynowe światło", p, 1.10f, 6f * K, new Color(1f, .72f, .43f));
        W.Lampa("T11 B2 | scena bordo", new Vector3(-30.5f, y + 2.80f, 24.3f), 1.00f, 4f * K, new Color(1f, .12f, .18f));
        W.Grupa = hall;
        Debug.Log("T11_PRIVATE_CLUB B2=-8.6 stairs=3x16 continuous=true doorWidth=1.4 slide=1.65 PIN=8_digits sign=Braxhorn:_heaven_on_earth furniture=owner_asset_slots");
    }

    [Serializable] sealed class PrivateSignFile { public string label; public BraxChampionsFoundation.MeshData[] meshes; }
    static void PrivateSign(Transform parent, Material material)
    {
        string path = PrivateSource + "/HeavenOnEarthSign.bytes";
        if (!File.Exists(path)) { BraxBuildQuality.Warn("DO POPRAWKI T11_PRIVATE_SIGN_MISSING " + path); return; }
        PrivateSignFile data;
        using (var stream = File.OpenRead(path)) using (var zip = new GZipStream(stream, CompressionMode.Decompress))
        using (var reader = new StreamReader(zip)) data = JsonUtility.FromJson<PrivateSignFile>(reader.ReadToEnd());
        if (data == null || data.label != "Braxhorn: heaven on earth" || data.meshes == null)
            throw new InvalidDataException("T11 private sign must preserve the owner's exact text.");
        var letters = new BraxChampionsMeshBatch();
        var at = new Vector3(-30.5f, PrivateFloor + 1.98f, 16.955f);
        foreach (var part in data.meshes)
        {
            var p = part.positions; var t = part.triangles;
            Vector3 V(int i) => at + new Vector3(p[3 * i], p[3 * i + 1], p[3 * i + 2]);
            for (int i = 0; i + 2 < t.Length; i += 3) letters.Triangle(material, V(t[i]), V(t[i + 1]), V(t[i + 2]));
        }
        letters.Build(parent, "Braxhorn: heaven on earth | złote lite litery 3D", BraxChampionsKasynoSprzet.Out + "/Meshes", false, 1f);
    }
}
