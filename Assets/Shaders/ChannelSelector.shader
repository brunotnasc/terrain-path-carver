Shader "Custom/ChannelSelector" {
    Properties {
        _MainTex ("Texture", 2D) = "white" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _Channels;
    float _MakeGrayscale;

    struct VertexData {
        float4 vertex : POSITION;
        float2 uv : TEXCOORD0;
    };

    struct Interpolators {
        float4 pos : SV_POSITION;
        float2 uv : TEXCOORD0;
    };

    Interpolators VertexProgram (VertexData v) {
        Interpolators i;
        i.pos = UnityObjectToClipPos(v.vertex);
        i.uv = v.uv;
        return i;
    }
    ENDCG
    
    SubShader {
        Blend SrcAlpha OneMinusSrcAlpha

        Pass {
            CGPROGRAM
            #pragma vertex VertexProgram
            #pragma fragment FragmentProgram

            float4 FragmentProgram (Interpolators i) : SV_Target
            {
                float4 col = tex2D(_MainTex, i.uv) * _Channels;

                if(_MakeGrayscale)
                {
                    float value = (col.x + col.y + col.z + col.w) / (_Channels.x + _Channels.y + _Channels.z + _Channels.w);
                    return float4(value, value, value, 1);
                }

                if(!any(_Channels.rgb)) col = float4(col.a, col.a, col.a, 1);
                else if(!_Channels.a) col = float4(col.rgb, 1);
                return col;
            }
            
            ENDCG
        }
    }
}