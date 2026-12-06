// BRAXHORN MIASTO MISTRZÓW — ryby i płaszczki rafy (właściciel 5.12: "w morzu rafy koralowe ... ryby powinny pływać",
// "niektórym rybom trzeba dodać ruch i płaszczkę też mam bez ruchu"). Ruch z kodu, nie nowa animacja szkieletu: siatka ryby
// stoi głową w +z (BraxChampionsRafaBuild ją tak piecze), a shader wygina ją falą biegnącą od głowy do ogona (ogon najmocniej),
// płaszczce faluje skrzydła (końce najmocniej). Każda sztuka ma własną stałą fazę ruchu, także podczas przemieszczania się ławicy. Rysowane instancjami
// (BraxChampionsRafa), bez cieni; mgła wody jak cały świat pod wodą.
Shader "Braxhorn/ChampionsRyba"
{
    Properties
    {
        _MainTex ("Kolor (z modelu)", 2D) = "white" {}
        _Color ("Odcień (z modelu)", Color) = (1,1,1,1)
        _Gloss ("Gładkość", Range(0,1)) = .45
        _Metal ("Metaliczność", Range(0,1)) = 0
        _Cutoff ("Próg alfa (0 = bez)", Range(0,1)) = 0
        _Tryb ("0 ryba (ogon), 1 płaszczka (skrzydła)", Float) = 0
        _Dl ("Długość ciała wzdłuż z (j.)", Float) = 1
        _Szer ("Pół rozpiętości (j.)", Float) = .5
        _Amp ("Wychylenie (część długości / rozpiętości)", Float) = .1
        _Czest ("Uderzenia (rad/s)", Float) = 9
        _Fale ("Fale na długości ciała", Float) = .9
        [PerRendererData] _FazaRuchu ("Faza ogona", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        LOD 200
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard vertex:vert alphatest:_Cutoff noforwardadd nolightmap nodynlightmap nodirlightmap nometa exclude_path:deferred exclude_path:prepass
        #pragma multi_compile_instancing
        #pragma target 3.0
        sampler2D _MainTex; fixed4 _Color; half _Gloss, _Metal;
        float _Tryb, _Dl, _Szer, _Amp, _Czest, _Fale;
        UNITY_INSTANCING_BUFFER_START(Ryby)
            UNITY_DEFINE_INSTANCED_PROP(float, _FazaRuchu)
        UNITY_INSTANCING_BUFFER_END(Ryby)
        struct Input { float2 uv_MainTex; };

        void vert(inout appdata_full v)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            float faza = UNITY_ACCESS_INSTANCED_PROP(Ryby, _FazaRuchu);
            float z = v.vertex.z / max(_Dl, 1e-4);                  // +.5 the head .. -.5 the tail
            float fala = sin(_Time.y * _Czest + faza - z * 6.2832 * _Fale);
            if (_Tryb < .5)
            {
                float t = saturate(.5 - z);                          // 0 at the head, 1 at the tail
                v.vertex.x += fala * _Amp * _Dl * (.12 + .88 * t * t);
            }
            else
            {
                float s = saturate(abs(v.vertex.x) / max(_Szer, 1e-4));
                v.vertex.y += fala * _Amp * _Szer * s * s;
            }
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb; o.Alpha = c.a; o.Metallic = _Metal; o.Smoothness = _Gloss; o.Occlusion = 1;
        }
        ENDCG
    }
    FallBack Off
}
