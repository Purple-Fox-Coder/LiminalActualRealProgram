Shader "Portal/Screen"
{
	SubShader
	{
		Tags {
			"RenderType" = "Opaque"
			"RenderPipeline" = "UniversalPipeline"
		}

		Pass
		{
			Cull Off

			HLSLPROGRAM
			#pragma vertex vertexMain
			#pragma fragment fragmentMain
			#pragma multi_compile_instancing
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			TEXTURE2D(_portal_texture_left);
			TEXTURE2D(_portal_texture_right);
			SAMPLER(sampler_portal_texture_left);

			struct VertexInput {
				float4 object_position : POSITION;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct VertexOutput {
				float4 clip_position : SV_POSITION;
				float4 screen_position : TEXCOORD0;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			VertexOutput vertexMain(const VertexInput input) {
				VertexOutput output;

				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
				output.clip_position = TransformObjectToHClip(input.object_position.xyz);
				output.screen_position = ComputeScreenPos(output.clip_position);
				return output;
			}

			half4 fragmentMain(const VertexOutput input) : SV_Target {
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
				
				const float2 screen_uv =
					input.screen_position.xy / input.screen_position.w;

				if (unity_StereoEyeIndex == 0)
					return SAMPLE_TEXTURE2D(
						_portal_texture_left,
						sampler_portal_texture_left,
						screen_uv);
				return SAMPLE_TEXTURE2D(
					_portal_texture_right,
					sampler_portal_texture_left,
					screen_uv);
			}
			ENDHLSL
		}
	}
}
