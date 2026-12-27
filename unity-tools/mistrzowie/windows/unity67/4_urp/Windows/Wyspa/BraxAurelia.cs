using UnityEngine;

/// <summary>Aurelia: kwiat przy jaskini Koro. Oddycha turkusowym światłem, nocą widać ją z daleka. Zrywanie i leczenie dochodzi razem z misją.</summary>
public sealed class BraxAurelia : MonoBehaviour
{
    public Light pylek; public float moc = 2.2f; void Update() { if (!pylek) return; bool noc = Natura.Godzina < 6.6f || Natura.Godzina > 18.8f; pylek.intensity = moc * (noc ? 1.6f : .55f) * (1f + .16f * Mathf.Sin(Time.time * 2.1f)); }
}
