// Tylko wektory ruchu najbliższych roślin (BraxWarstwaWody, przebieg „BRAX ruch roślin”).
Shader "Braxhorn/WyspaRoslinaRuch"
{
    Properties
    {
        [MainTexture] _MainTex ("Kolor", 2D) = "white" {}
        [MainColor] _Color ("Odcień", Color) = (1,1,1,1)
        _BumpMap ("Relief (RGB)", 2D) = "gray" {}
        _Orm ("Zaciemnienie, szorstkość, metal", 2D) = "white" {}
        _Relief ("Jest relief", Float) = 0
        _Cutoff ("Próg wycięcia", Range(0,1)) = .4
        _AlphaClip ("Wycinanie", Float) = 0
        _Szorstkosc ("Szorstkość", Range(0,1)) = .8
        _Przeswit ("Światło przez liść", Range(0,2)) = .6
        _Kula ("Korona jak bryła", Range(0,1)) = 0
        _Srodek ("Środek korony (xyz), promień (w)", Vector) = (0,1,0,1)
        _Wiatr ("Pień, gałęzie, liść, wysokość", Vector) = (.02,.03,.02,5)
        _Trawa ("Trawa", Float) = 0
        _Pien ("Gruby pień: promień, który się nie rusza (m)", Float) = 0
        _Mech ("Mech na korze i skale", Range(0,1)) = 0
        [NoScaleOffset] _DetalK ("Ziarno skały: kolor", 2D) = "gray" {}
        [NoScaleOffset] _DetalN ("Ziarno skały: relief", 2D) = "gray" {}
        _Detal ("Ziarno skały z bliska", Range(0,1)) = 0
        _Cull ("Strony", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull [_Cull]
        Pass
        {
            Name "Ruch" Tags { "LightMode"="BraxRuch" }
            ZWrite Off ZTest LEqual ColorMask RG
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex RuchVert
            #pragma fragment RuchFrag
            #define BRAX_POSREDNIO 1
            #define MM_RUCH
            #include "Assets/Windows/URP/Powierzchnie/P_Wyspa_Roslina.hlsl"
            ENDHLSL
        }
    }
}
