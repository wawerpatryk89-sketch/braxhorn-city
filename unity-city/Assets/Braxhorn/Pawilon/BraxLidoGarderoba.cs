using UnityEngine;

namespace Braxhorn.Lido
{
    // Paleta z działu sportowego G1, bez kopiowania map materiałów do pawilonu.
    [RequireComponent(typeof(BraxLido), typeof(BraxPromenadaKlient))]
    [DisallowMultipleComponent]
    public sealed class BraxLidoGarderoba : MonoBehaviour
    {
        public Color czerwony, bialy, niebieski;
        static readonly int Wstawki = Shader.PropertyToID("_BraxSportTrim");
        readonly string[] nazwy = { "Oryginalne", "Czerwone", "Białe", "Niebieskie" };
        BraxLido lido;
        BraxGymPlayer gracz;
        SkinnedMeshRenderer skora;
        MaterialPropertyBlock blok;
        string kabina;
        long wersja;
        int wybor;

        void OnEnable()
        {
            lido = GetComponent<BraxLido>();
            lido.Garderoba = this;
            BraxPromenadaKlient.ZmianaStroju += Otworz;
        }
        void OnDisable()
        {
            BraxPromenadaKlient.ZmianaStroju -= Otworz;
            if (lido && lido.Garderoba == this) lido.Garderoba = null;
            Zamknij();
        }
        internal void Zamknij()
        {
            gracz = null;
            skora = null;
            kabina = null;
        }
        Color Barwa(int i) => i == 1 ? czerwony : i == 2 ? bialy : i == 3 ? niebieski : Color.clear;
        void Otworz(BraxGymPlayer p, string id)
        {
            if (!p || !lido || !lido.WPrzebieralni(p.transform, id, out long v)) return;
            Zamknij();
            var r = p.visual ? p.visual.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            var m = r ? r.sharedMaterial : null;
            if (!m || !m.shader || m.shader.name != "Braxhorn/HeroPremium" || !m.HasProperty(Wstawki))
            {
                BraxChampionsGry.Pokaz("Ten strój nie ma wymiennych wstawek.");
                return;
            }
            gracz = p;
            skora = r;
            kabina = id;
            wersja = v;
            if (blok == null) blok = new MaterialPropertyBlock();
            skora.GetPropertyBlock(blok);
            var barwa = blok.GetVector(Wstawki);
            wybor = 0;
            for (int i = 1; i < nazwy.Length; i++)
                if (barwa == (Vector4)Barwa(i)) wybor = i;
        }
        internal bool Otwarta()
        {
            if (gracz && gracz == BraxChampionsGry.Gracz && !gracz.Martwy && !gracz.Wstrzymany &&
                !gracz.seat && !gracz.vessel && !gracz.championsCar && !gracz.Swimming &&
                skora && gracz.visual && skora.transform.IsChildOf(gracz.visual) &&
                lido.WPrzebieralni(gracz.transform, kabina, out long v) && wersja == v) return true;
            Zamknij();
            return false;
        }
        internal string Nazwa => nazwy[wybor];
        internal void Dalej(int krok) => wybor = (wybor + nazwy.Length + krok) % nazwy.Length;
        internal bool Zastosuj()
        {
            if (!Otwarta()) return false;
            // Tylko renderer grającego. Wybór przeżywa wyjście z pawilonu i jego wyładowanie.
            skora.GetPropertyBlock(blok);
            blok.SetVector(Wstawki, Barwa(wybor));
            skora.SetPropertyBlock(blok);
            Zamknij();
            return true;
        }
    }
}
