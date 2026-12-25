using System.Collections; using System.IO; using UnityEngine;
public class Zdjecia : MonoBehaviour
{
    struct U { public string n; public float zegar; public int pogoda; public float czekaj; public Vector3 p, k; }
    IEnumerator Start()
    {
        Application.runInBackground = true; Application.targetFrameRate = -1; var ul = new Vector3(2f, 2.4f, -60f); var gora = new Vector3(-70f, 45f, -160f); string o = Path.Combine(Application.dataPath, "..", "zdjecia"); Directory.CreateDirectory(o);
        var pl = new Vector3(3130f, .6f, 9f); var wo = new Vector3(3130f, -.45f, -4f); var l = new[] { new U { n="20_plaza", zegar=1500, pogoda=0, czekaj=14, p=pl, k=new Vector3(9,176,0) }, new U { n="21_z_wody", zegar=-1, pogoda=-1, czekaj=3, p=wo, k=new Vector3(4,184,0) }, new U { n="22_z_wody2", zegar=-1, pogoda=-1, czekaj=2, p=wo, k=new Vector3(4,150,0) }, new U { n="23_plaza_wzdluz", zegar=-1, pogoda=-1, czekaj=3, p=pl, k=new Vector3(12,110,0) },
            new U { n="01_dzien_ulica", zegar=1800, pogoda=0, czekaj=10, p=ul, k=new Vector3(2,1,0) }, new U { n="02_dzien_niebo", zegar=1500, pogoda=-1, czekaj=2, p=ul, k=new Vector3(-22,-150,0) }, new U { n="03_dzien_niebo_po_20s", zegar=-1, pogoda=-1, czekaj=20, p=ul, k=new Vector3(-22,-150,0) },
            new U { n="04_zachod", zegar=3480, pogoda=-1, czekaj=3, p=gora, k=new Vector3(6,216,0) }, new U { n="05_noc_ulica", zegar=4200, pogoda=0, czekaj=8, p=ul, k=new Vector3(2,1,0) }, new U { n="06_noc_ksiezyc", zegar=4200, pogoda=-1, czekaj=2, p=ul, k=new Vector3(-45,28,0) }, new U { n="07_noc_z_gory", zegar=4200, pogoda=-1, czekaj=2, p=gora, k=new Vector3(14,25,0) },
            new U { n="08_noc_ulewa", zegar=4100, pogoda=3, czekaj=62, p=ul, k=new Vector3(6,1,0) }, new U { n="09_dzien_ulewa", zegar=1800, pogoda=3, czekaj=10, p=ul, k=new Vector3(4,1,0) }, new U { n="10_dzien_ulewa_gora", zegar=1800, pogoda=-1, czekaj=2, p=gora, k=new Vector3(8,25,0) }, new U { n="11_mokro_po_deszczu", zegar=3700, pogoda=0, czekaj=34, p=ul, k=new Vector3(8,1,0) } };
        while (Time.timeSinceLevelLoad < 3) yield return null;
        foreach (var u in l)
        {
            if (u.zegar >= 0) BraxChampionsNiebo.UstawZegar = u.zegar; if (u.pogoda >= 0) BraxPogodaMM.Ustaw((BraxPogodaMM.Stan)u.pogoda); transform.SetPositionAndRotation(u.p, Quaternion.Euler(u.k)); int f0 = Time.frameCount; float t0 = Time.realtimeSinceStartup;
            yield return new WaitForSeconds(u.czekaj); for (int i = 0; i < 40; i++) yield return null; yield return new WaitForEndOfFrame(); var x = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(o, u.n + ".jpg"), x.EncodeToJPG(88)); Destroy(x);
            Debug.Log($"PROBA {u.n} moc {BraxNocMM.Moc:0.00} zach {BraxPogodaMM.Zachmurzenie:0.00} deszcz {BraxPogodaMM.Deszcz:0.00} mokro {BraxPogodaMM.Mokro:0.00} dach {BraxPogodaMM.PodDachem} klatka {(Time.realtimeSinceStartup - t0) / (Time.frameCount - f0) * 1000:0} ms");
        }
        Debug.Log("PROBA KONIEC"); Application.Quit();
    }
}
