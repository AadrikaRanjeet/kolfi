Shader "Atmosphere/Torch" {
  Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} _FlameOnly ("Flame only", Float) = 0 }
  SubShader {
    Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
    Cull Off ZWrite Off Lighting Off
    Pass {
      Blend SrcAlpha OneMinusSrcAlpha
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      sampler2D _MainTex; float _FlameOnly;
      struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
      struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 local : TEXCOORD1; };
      v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; o.uv = v.uv; o.local = v.vertex.xy; return o; }
      fixed4 frag(v2f i) : SV_Target {
        fixed4 c = tex2D(_MainTex, i.uv) * i.color;
        float fade = smoothstep(0, 0.3, 0.5 - abs(i.local.x)) * smoothstep(0, 0.6, 1 - abs(i.local.y));
        float flame = step(0.72, c.r) * step(0.3, c.r - c.b);
        c.a *= lerp(fade, flame, _FlameOnly);
        return c;
      }
      ENDCG
    }
  }
}
