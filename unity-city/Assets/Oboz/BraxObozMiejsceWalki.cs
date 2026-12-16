using UnityEngine;

/// <summary>
/// OBÓZ — miejsce walki z Nyxą: ring, oktagon albo arena. Obiekt stoi na środku maty / podłoża; lokalne +X = linia
/// walki (jak ekran Areny), kamera patrzy z lokalnego −Z. Wejście do środka daje AKCJĘ „TRENING / SPARING / TURNIEJ
/// Z NYXĄ” — rodzaj walki wynika z planu obozu (BraxObozPlan), w walce można go zmienić.
/// </summary>
public sealed class BraxObozMiejsceWalki : MonoBehaviour, IBraxInterakcja
{
    public string nazwa = "RING";
    public float polowa = 3.6f;              // połowa używalnej linii walki (jednostki świata)
    public Vector2 obszar = new Vector2(3.8f, 3.8f);   // połowa obszaru AKCJI w lokalnym X/Z
    public bool turniejowa;
    public BraxObozWejscieRingu wejscie;
    public BraxObozWalka walka;
    public BraxGymPlayer gracz;

    // Metres in the shared duel simulation must be identical on both
    // axes, also when a venue inherits a scaled or sheared transform.
    internal Transform RamaWalki(string label)
    {
        var root = new GameObject(label).transform;
        var parent = transform;
        while (parent)
        {
            Vector3 scale = parent.localScale;
            if (scale.x <= .0001f || !Mathf.Approximately(scale.x, scale.y) ||
                !Mathf.Approximately(scale.x, scale.z)) break;
            parent = parent.parent;
        }
        if (!parent && transform.lossyScale.x > .0001f)
        {
            root.SetParent(transform, false);
            root.localScale = Vector3.one * (BraxObozWalka.K / transform.lossyScale.x);
        }
        else
        {
            // Static venues. Both fight controllers own and dispose of this root.
            if (root.gameObject.scene != gameObject.scene)
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject, gameObject.scene);
            root.SetPositionAndRotation(transform.position, transform.rotation);
            root.localScale = Vector3.one * BraxObozWalka.K;
        }
        return root;
    }

    // Try the actual landing first, then adjacent spots on the same level.
    // Never snap to the top of a rope, to a stair rail or through the deck.
    internal bool Zejscie(out Vector3 p, out float yaw)
    {
        p = default; yaw = 0f;
        if (!wejscie || !wejscie.przed) return false;
        Vector3 start = wejscie.przed.position;
        var outward = Vector3.ProjectOnPlane(start - transform.position, Vector3.up).normalized;
        if (outward.sqrMagnitude < .9f) return false;
        float k = BraxObozWalka.K;
        Vector3 side = Vector3.Cross(Vector3.up, outward);
        for (int row = 0; row < 3; row++)
        for (int col = 0; col < 3; col++)
        {
            var candidate = start + (outward * row + side * (col == 2 ? -1 : col)) * (.78f * k);
            if (!BraxObozLiga.Wolne(ref candidate)) continue;
            if (walka && walka.liga && walka.liga.ZajeteZejscie(candidate)) continue;
            p = candidate + Vector3.up * .04f;
            yaw = Quaternion.LookRotation(outward).eulerAngles.y;
            return true;
        }
        return false;
    }

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); }

    public bool Wewnatrz(Vector3 p, float zapas = 0f)
    {
        var l = transform.InverseTransformPoint(p);
        return Mathf.Abs(l.x) < obszar.x + zapas && Mathf.Abs(l.z) < obszar.y + zapas && l.y > -2.5f && l.y < 3.5f;
    }

    public string Kontekst(Vector3 p)
    {
        if (!walka || !gracz || !gracz.ready || gracz.Paused || walka.Aktywna || BraxMinigra.Trwa || BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa || BraxObozBieznia.Trwa || !Wewnatrz(p)) return "";
        return walka.Napis(this);
    }

    public bool Wykonaj(Vector3 p)
    {
        if (string.IsNullOrEmpty(Kontekst(p))) return false;
        return walka.Rozpocznij(this, walka.RodzajDla(this));
    }
}
