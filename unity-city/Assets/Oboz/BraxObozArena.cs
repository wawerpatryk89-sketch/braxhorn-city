using UnityEngine;

// Serialized ring dimensions shared by the construction and navigation tools.
// The single runtime interaction and session belong to the camp fight.
public sealed class BraxObozArena : MonoBehaviour
{
    public string label = "SPARING";
    public Vector2 halfSize = new Vector2(4.5f, 4.5f);
    public BraxObozMiejsceWalki miejsce;
    public bool Active => miejsce && miejsce.walka && miejsce.walka.MiejsceTeraz==miejsce;
}
