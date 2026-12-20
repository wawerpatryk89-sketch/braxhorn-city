namespace Braxhorn.Wawer {
 internal static class BarNapisy {
    internal static string Przy(float t){
        if(t>=0.8f && t<4.7273f) return "Leon  ·  Dobry wieczór, witamy w kasynie Wawer. Tu przy ladzie są jeszcze dwa wolne miejsca.";
        if(t>=5.0869f && t<9.0591f) return "Bruno  ·  Leon, a powiesz w końcu, co tak pięknie pachnie na drugim końcu sali?";
        if(t>=9.4187f && t<14.7471f) return "Leon  ·  Świeża pomarańcza. Właśnie kończę zachód słońca. Spróbuj, tylko zostaw mi trochę do dekoracji.";
        if(t>=15.1067f && t<19.9974f) return "Bruno  ·  A więc to ty zabrałeś ostatnią pomarańczę! A ja przeszukałem już trzy lodówki.";
        if(t>=20.357f && t<23.9808f) return "Leon  ·  Zajrzyj pod blat, po twojej lewej. Zostawiłem ci tam cały koszyk.";
        if(t>=24.3404f && t<29.7905f) return "Bruno  ·  O, jest. Dobra, to ja zrobię szmaragd. Wolisz z miętą czy z bazylią?";
        if(t>=30.1501f && t<32.8287f) return "Leon  ·  Z miętą. I daj trochę mniej syropu niż wczoraj.";
        if(t>=33.1883f && t<36.7972f) return "Bruno  ·  No wiesz co? Wczoraj sam prosiłeś o podwójną porcję.";
        if(t>=37.1568f && t<41.4983f) return "Leon  ·  A pamiętasz, dla kogo? Dla tego gościa, który potem oddał mi pełną szklankę.";
        if(t>=41.8579f && t<48.6402f) return "Bruno  ·  No dobrze, przekonałeś mnie. Lód, limonka, świeża mięta. Teraz tylko porządnie wstrząsnąć.";
        if(t>=48.9998f && t<52.9361f) return "Leon  ·  A dla państwa? Możemy też przygotować każdy z naszych koktajli bez alkoholu.";
        if(t>=53.2957f && t<58.7f) return "Bruno  ·  Karta leży na blacie. Jeśli macie ochotę na coś spoza karty, chętnie coś wymyślimy.";
        return "";
    }
 }
}
