// OBRAZ NA KOMPUTERZE (właściciel 22.12.2026: „jak najbardziej realistyczne”): cienie w zakamarkach i ostrzejszy detal.
// Bez poświaty i bez zmiany barw: obowiązuje zasada kolorów właściciela z 31.10 („bez tintu, bez bloomu”).
Shader "Hidden/Braxhorn/ObrazPC"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _CameraDepthTexture, _AO; float _BraxGamma; float4 _MainTex_TexelSize, _Kat, _Krok, _Param;      // _Param: promień (m), –, siła cieni, ostrość
    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uvG : TEXCOORD1; };      // uvG: głębia i cienie (przy wygładzaniu krawędzi obraz kamery bywa odwrócony)
    v2f vert(appdata_img v)
    {
        v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = o.uvG = v.texcoord;
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0) o.uvG.y = 1 - o.uvG.y;
        #endif
        return o;
    }
    float glebia(float2 uv) { return LinearEyeDepth(tex2Dlod(_CameraDepthTexture, float4(uv, 0, 0)).r); }
    float3 miejsce(float2 uv, float z) { return float3((uv * 2 - 1) * _Kat.xy, 1) * z; }
    // jasność z ekranu USTAWIENIA (50 = bez zmian); 0 = nieustawiona
    half3 jasnosc(half3 c) { return _BraxGamma > 0 && abs(_BraxGamma - 1) > .001 ? pow(max(c, 0), _BraxGamma) : c; }
    float szum(float2 p) { return frac(52.9829189 * frac(dot(p, float2(.06711056, .00583715)))); }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass // 0: zakamarki (pół rozdzielczości): x = zasłonięcie, y = głębia
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4 frag(v2f i) : SV_Target
            {
                float z = glebia(i.uvG); if (z > 140) return float4(1, z, 0, 1);
                float2 e = _Kat.zw; float3 c = miejsce(i.uvG, z);
                float zl = glebia(i.uvG - float2(e.x, 0)), zp = glebia(i.uvG + float2(e.x, 0)), zd = glebia(i.uvG - float2(0, e.y)), zg = glebia(i.uvG + float2(0, e.y));
                float3 dx = abs(zl - z) < abs(zp - z) ? c - miejsce(i.uvG - float2(e.x, 0), zl) : miejsce(i.uvG + float2(e.x, 0), zp) - c;
                float3 dy = abs(zd - z) < abs(zg - z) ? c - miejsce(i.uvG - float2(0, e.y), zd) : miejsce(i.uvG + float2(0, e.y), zg) - c;
                float3 n = normalize(cross(dy, dx)); if (dot(n, c) > 0) n = -n;
                float r = _Param.x, pr = clamp(r / (z * _Kat.y) * .5, 3 * e.y, .22), obr = szum(i.pos.xy) * 6.2831853, s = 0;
                float proporcja = _Kat.y / _Kat.x;
                for (int k = 0; k < 14; k++)
                {
                    float t = (k + .5) / 14, a = obr + k * 2.3999632; float2 u = i.uvG + float2(cos(a) * proporcja, sin(a)) * sqrt(t) * pr;
                    if (any(u < 0) || any(u > 1)) continue;
                    float3 v = miejsce(u, glebia(u)) - c; float d2 = dot(v, v), nv = dot(v, n);
                    s += max(0, nv - .012 * z * .1 - .012) / (d2 + .02) * saturate(1.6 - d2 / (r * r));
                }
                float ao = saturate(1 - s * r * .046); return float4(lerp(ao, 1, saturate((z - 60) / 80)), z, 0, 1);
            }
            ENDCG
        }
        Pass // 1: wygładzenie zakamarków bez przechodzenia przez krawędzie
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4 frag(v2f i) : SV_Target
            {
                float2 c = tex2Dlod(_MainTex, float4(i.uv, 0, 0)).rg; float s = c.r * .22, w = .22; const float g[4] = { .22, .19, .13, .07 };
                for (int k = 1; k < 4; k++) for (int q = -1; q <= 1; q += 2) { float2 t = tex2Dlod(_MainTex, float4(i.uv + _Krok.xy * k * q, 0, 0)).rg; float a = g[k] * saturate(1 - abs(t.g - c.g) / (.06 * c.g + .05)); s += t.r * a; w += a; }
                return float4(s / w, c.g, 0, 1);
            }
            ENDCG
        }
        Pass // 2: całość
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            half4 frag(v2f i) : SV_Target
            {
                half4 s = tex2D(_MainTex, i.uv); float2 e = _MainTex_TexelSize.xy; half3 c = max(s.rgb, 0);
                half3 l = tex2D(_MainTex, i.uv - float2(e.x, 0)).rgb, p = tex2D(_MainTex, i.uv + float2(e.x, 0)).rgb, d = tex2D(_MainTex, i.uv - float2(0, e.y)).rgb, g = tex2D(_MainTex, i.uv + float2(0, e.y)).rgb;
                half3 mn = min(c, min(min(l, p), min(d, g))), mx = max(c, max(max(l, p), max(d, g))); c = clamp(c + (c * 4 - l - p - d - g) * _Param.w, mn, mx);      // ostrość bez obwódek
                half ao = tex2D(_AO, i.uvG).r, jas = dot(c, half3(.2126, .7152, .0722)); c *= lerp(1, ao, _Param.z * saturate(1.5 - jas));
                return half4(jasnosc(c), s.a);
            }
            ENDCG
        }
        Pass // 3: sama jasność
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f i) : SV_Target { half4 s = tex2D(_MainTex, i.uv); return half4(jasnosc(s.rgb), s.a); }
            ENDCG
        }
    }
    Fallback Off
}
