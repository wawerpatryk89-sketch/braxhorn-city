using UnityEngine;

namespace Braxhorn.Paliwa
{
    // Stan usług należy do obsługiwanego samochodu. Koszyk pozostaje przy kasie.
    public sealed class BraxStanStacji : MonoBehaviour
    {
        public int tank=1200,charge=1100,pressure=180,wash=12,cabin=9;
        public string fuel="";
        public void Wczytaj(BraxhornTill t)
        {
            t.tank=tank;t.charge=charge;t.pressure=pressure;t.wash=wash;t.cabin=cabin;t.fuel=fuel;
        }
        public void Zapisz(BraxhornTill t)
        {
            tank=t.tank;charge=t.charge;pressure=t.pressure;wash=t.wash;cabin=t.cabin;fuel=t.fuel;
        }
    }
}
