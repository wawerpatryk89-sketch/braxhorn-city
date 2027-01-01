using UnityEngine;

namespace Osiedle
{
    /// <summary>Gracz z widokiem z oczu: chodzenie, używanie rzeczy, podnoszenie, siadanie i rower.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class Gracz : MonoBehaviour
    {
        public Camera kamera;
        public float chod = 2.4f, bieg = 5.2f, skok = 1.0f, czulosc = 2.0f, zasieg = 2.4f;
        public Light latarka;

        CharacterController kk;
        float pochylenie, predkoscY, wysokosc = 1.8f;
        Rekwizyt trzymany;
        Interakcja cel;
        RaycastHit trafienie;
        GUIStyle styl;

        // siedzenie / leżenie
        Transform miejsce; Vector3 miejscePoz; float miejsceOczy; bool lezy; Vector3 powrot;
        public Hustawka Hustawka { get; private set; }
        public Rower Rower { get; private set; }
        public bool Siedzi { get { return miejsce != null; } }

        void Awake()
        {
            kk = GetComponent<CharacterController>();
            if (kamera == null) kamera = GetComponentInChildren<Camera>();
        }

        void Start() { Kursor(true); }

        static void Kursor(bool gra)
        {
            Cursor.lockState = gra ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !gra;
        }

        void Update()
        {
            if (Wejscie.Kursor) Kursor(Cursor.lockState != CursorLockMode.Locked);
            bool gra = Cursor.lockState == CursorLockMode.Locked;
            if (!gra && Wejscie.Rzut) { Kursor(true); return; }
            if (gra) Rozgladanie();
            if (latarka != null && Wejscie.Latarka) latarka.enabled = !latarka.enabled;

            if (Rower != null) { if (Wejscie.Uzyj) Zsiadz(); return; }
            if (Siedzi)
            {
                transform.position = miejsce.TransformPoint(miejscePoz);
                if (Wejscie.Uzyj || Wejscie.Skok) Wstan();
                return;
            }
            Ruch();
            Celowanie();
            if (Wejscie.Uzyj)
            {
                if (trzymany != null) Pusc(0f);
                else if (cel != null) cel.Uzyj(this, trafienie);
            }
            if (trzymany != null && Wejscie.Rzut) Pusc(7f);
        }

        void Rozgladanie()
        {
            Vector2 m = Wejscie.Mysz * czulosc;
            pochylenie = Mathf.Clamp(pochylenie - m.y, -88f, 88f);
            transform.Rotate(0f, m.x, 0f, Space.World);
            kamera.transform.localRotation = Quaternion.Euler(pochylenie, 0f, 0f);
        }

        void Ruch()
        {
            Vector2 w = Wejscie.Ruch;
            Vector3 v = transform.right * w.x + transform.forward * w.y;
            if (v.sqrMagnitude > 1f) v.Normalize();
            bool kuca = Wejscie.Kucnij;
            float docelowa = kuca ? 1.1f : 1.8f;
            if (docelowa > wysokosc && Physics.SphereCast(transform.position + Vector3.up * (wysokosc - 0.3f), 0.25f, Vector3.up, out _, docelowa - wysokosc + 0.05f)) docelowa = wysokosc;
            wysokosc = Mathf.MoveTowards(wysokosc, docelowa, Time.deltaTime * 4f);
            kk.height = wysokosc; kk.center = Vector3.up * (wysokosc * 0.5f);
            kamera.transform.localPosition = Vector3.up * (wysokosc - 0.13f);
            if (kk.isGrounded) { predkoscY = -2f; if (Wejscie.Skok) predkoscY = Mathf.Sqrt(2f * 9.81f * skok); }
            else predkoscY -= 9.81f * Time.deltaTime;
            float s = kuca ? chod * 0.5f : Wejscie.Bieg ? bieg : chod;
            kk.Move((v * s + Vector3.up * predkoscY) * Time.deltaTime);
            if (transform.position.y < -20f) { kk.enabled = false; transform.position = Vector3.up * 2f; kk.enabled = true; }
        }

        void Celowanie()
        {
            cel = null;
            var p = new Ray(kamera.transform.position, kamera.transform.forward);
            if (trzymany == null && Physics.Raycast(p, out trafienie, zasieg, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                cel = trafienie.collider.GetComponentInParent<Interakcja>();
        }

        void FixedUpdate()
        {
            if (trzymany != null) trzymany.Trzymaj(kamera.transform.position + kamera.transform.forward * (0.75f + trzymany.Rozmiar), kamera.transform.rotation);
        }

        void OnControllerColliderHit(ControllerColliderHit h)
        {
            Rigidbody r = h.collider.attachedRigidbody;
            if (r != null && !r.isKinematic && h.moveDirection.y > -0.3f) r.AddForceAtPosition(h.moveDirection * 2.5f, h.point, ForceMode.Impulse);
        }

        public void Podnies(Rekwizyt r) { trzymany = r; r.Zlap(this); }

        void Pusc(float sila) { trzymany.Pusc(kamera.transform.forward * sila); trzymany = null; }

        public void Usiadz(Transform gdzie, Vector3 punktSwiat, Vector3 przod, bool lezenie, Hustawka h = null)
        {
            powrot = transform.position; kk.enabled = false; lezy = lezenie; Hustawka = h;
            miejsce = gdzie; miejscePoz = gdzie.InverseTransformPoint(punktSwiat);
            przod.y = 0f; if (przod.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(przod);
            pochylenie = lezenie ? -35f : 5f;
            miejsceOczy = lezenie ? 0.18f : 0.72f;
            kamera.transform.localPosition = Vector3.up * miejsceOczy;
            kamera.transform.localRotation = Quaternion.Euler(pochylenie, 0f, 0f);
            transform.position = punktSwiat;
        }

        void Wstan()
        {
            miejsce = null; Hustawka = null; lezy = false;
            transform.position = powrot + Vector3.up * 0.03f; kk.enabled = true; predkoscY = 0f;
        }

        public void WsiadzNaRower(Rower r)
        {
            Rower = r; kk.enabled = false; kamera.transform.localPosition = Vector3.zero;
        }

        void Zsiadz()
        {
            Vector3 p = Rower.Zsiadz(); Rower = null;
            transform.position = p; transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f); kk.enabled = true; predkoscY = 0f;
        }

        void OnGUI()
        {
            if (styl == null) styl = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            styl.fontSize = Mathf.Max(14, Screen.height / 48);
            float x = Screen.width * 0.5f, y = Screen.height * 0.5f;
            GUI.color = new Color(1f, 1f, 1f, 0.75f);
            GUI.DrawTexture(new Rect(x - 2, y - 2, 4, 4), Texture2D.whiteTexture);
            string t = null;
            if (Rower != null) t = "W/S – jedź, A/D – skręt, E – zsiądź";
            else if (Siedzi) t = Hustawka != null ? "W/S – bujaj się, E – zejdź" : lezy ? "E – wstań z łóżka" : "E – wstań";
            else if (trzymany != null) t = "E – odłóż, lewy przycisk myszy – rzuć";
            else if (cel != null) t = "E – " + cel.Podpowiedz;
            if (string.IsNullOrEmpty(t)) return;
            var r = new Rect(x - 400, y + Screen.height * 0.10f, 800, 40);
            GUI.color = new Color(0f, 0f, 0f, 0.7f); GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), t, styl);
            GUI.color = Color.white; GUI.Label(r, t, styl);
        }
    }
}
