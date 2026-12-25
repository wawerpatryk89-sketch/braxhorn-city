using UnityEngine;
public class BraxStart : MonoBehaviour { }
public class BraxGymPlayer : MonoBehaviour { public CharacterController body; public bool Wstrzymany => false; public BraxChampionsCar championsCar; }
public static class BraxChampionsGry { public static BraxGymPlayer Gracz => null; }
public class BraxPojazdyMM : MonoBehaviour { public class Woz { public Transform t; public float dl, szer; } public static BraxPojazdyMM Jest => null; public Woz[] wozy = new Woz[0]; }
public static class BraxGrafika { public enum Tryb { Niska, Srednia, Wysoka } public static Tryb Aktualny => Tryb.Wysoka; }
