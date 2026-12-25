using Vulcan;
using Vulcan.Direct3D;
using Vulcan.Graphics;

namespace Assembler.Test;

public sealed class RenderResources : IDisposable
{
    public const int MaxBones = 64;

    public IShader VertexShader { get; }
    public IShader FragmentShader { get; }
    public IShader TranslucentFragmentShader { get; }

    public IVertexLayout VertexLayout { get; }

    public IRasterizerState OpaqueRasterizer { get; }
    public IRasterizerState TranslucentRasterizer { get; }

    public IDepthStencilState OpaqueDepthState { get; }
    public IDepthStencilState TranslucentDepthState { get; }

    public IBlendState OpaqueBlendState { get; }
    public IBlendState AlphaBlendState { get; }

    public IPipeline OpaquePipeline { get; }
    public IPipeline TranslucentPipeline { get; }

    public IBuffer ConstantBuffer { get; }
    public ISampler Sampler { get; }

    public RenderResources(IGraphicsDevice device)
    {
        const string shaderSource = """
        struct VSInput
        {
            float3 Position    : POSITION;
            float3 Normal      : NORMAL;
            float4 BoneIndices : BONEINDICES;
            float4 BoneWeights : BONEWEIGHTS;
        };

        struct VSOutput
        {
            float4 Position : SV_Position;
            float3 Normal   : NORMAL;
        };

        cbuffer FrameData : register(b0)
        {
            row_major matrix MVP;
            row_major matrix Bones[64];
        };

        VSOutput VSMain(VSInput input)
        {
            VSOutput output;

            float totalWeight = input.BoneWeights.x + input.BoneWeights.y + input.BoneWeights.z + input.BoneWeights.w;

            float4 skinnedPos;
            float3 skinnedNormal;

            if (totalWeight > 0.0001)
            {
                uint4 idx = (uint4)input.BoneIndices;

                row_major matrix skinMatrix =
                    Bones[idx.x] * input.BoneWeights.x +
                    Bones[idx.y] * input.BoneWeights.y +
                    Bones[idx.z] * input.BoneWeights.z +
                    Bones[idx.w] * input.BoneWeights.w;

                skinnedPos = mul(float4(input.Position, 1.0), skinMatrix);
                skinnedNormal = mul(input.Normal, (float3x3)skinMatrix);
            }
            else
            {
                skinnedPos = float4(input.Position, 1.0);
                skinnedNormal = input.Normal;
            }

            output.Position = mul(skinnedPos, MVP);
            output.Normal = normalize(skinnedNormal);
            return output;
        }

        float4 PSMain(VSOutput input) : SV_Target
        {
            float3 lightDir = normalize(float3(0.4, 0.7, 0.8));
            float NdotL = dot(normalize(input.Normal), lightDir);

            // Crisp 2-tone anime cel shading + soft rim
            float cel = smoothstep(-0.05, 0.05, NdotL);
            float3 baseColor = float3(0.84, 0.82, 0.88);
            float3 shadowColor = float3(0.62, 0.60, 0.70);

            float3 color = lerp(shadowColor, baseColor, cel);
            return float4(color, 1.0);
        }

        float4 PSMainTranslucent(VSOutput input) : SV_Target
        {
            return float4(0.75, 0.75, 0.82, 0.5);
        }
        """;

        var vertexShaderCode = Shaders.CompileShader(shaderSource, "VSMain", "vs_5_0");
        var fragmentShaderCode = Shaders.CompileShader(shaderSource, "PSMain", "ps_5_0");
        var translucentFragmentShaderCode = Shaders.CompileShader(shaderSource, "PSMainTranslucent", "ps_5_0");

        VertexShader = device.CreateShader(new()
        {
            Code = vertexShaderCode,
            Stage = ShaderStage.Vertex,
            EntryPoint = "VSMain"
        });

        FragmentShader = device.CreateShader(new()
        {
            Code = fragmentShaderCode,
            Stage = ShaderStage.Fragment,
            EntryPoint = "PSMain"
        });

        TranslucentFragmentShader = device.CreateShader(new()
        {
            Code = translucentFragmentShaderCode,
            Stage = ShaderStage.Fragment,
            EntryPoint = "PSMainTranslucent"
        });

        VertexLayout = device.CreateVertexLayout(new()
        {
            VertexShader = VertexShader,
            Elements = new VertexElement[]
            {
                new()
                {
                    Semantic = "POSITION",
                    Location = 0,
                    Format = TextureFormat.R32G32B32Float,
                    Offset = 0
                },
                new()
                {
                    Semantic = "NORMAL",
                    Location = 0,
                    Format = TextureFormat.R32G32B32Float,
                    Offset = 12
                },
                new()
                {
                    Semantic = "BONEINDICES",
                    Location = 0,
                    Format = TextureFormat.R32G32B32A32Float,
                    Offset = 24
                },
                new()
                {
                    Semantic = "BONEWEIGHTS",
                    Location = 0,
                    Format = TextureFormat.R32G32B32A32Float,
                    Offset = 40
                }
            }
        });

        OpaqueRasterizer = device.CreateRasterizerState(new()
        {
            CullMode = CullMode.None,
            FrontFace = FrontFace.CounterClockwise,
            FillMode = FillMode.Solid,
            DepthClipEnable = true,
            ScissorEnable = true
        });

        OpaqueDepthState = device.CreateDepthStencilState(new()
        {
            DepthTestEnable = true,
            DepthWriteEnable = true,
            DepthCompare = CompareOperation.Less
        });

        OpaqueBlendState = device.CreateBlendState(new()
        {
            Enable = false
        });

        OpaquePipeline = device.CreatePipeline(new()
        {
            VertexShader = VertexShader,
            FragmentShader = FragmentShader,
            VertexLayout = VertexLayout,
            PrimitiveTopology = PrimitiveTopology.TriangleList,
            Rasterizer = OpaqueRasterizer,
            DepthStencil = OpaqueDepthState,
            Blend = OpaqueBlendState
        });

        AlphaBlendState = device.CreateBlendState(new()
        {
            Enable = true,
            SourceColor = BlendFactor.SourceAlpha,
            DestinationColor = BlendFactor.InverseSourceAlpha,
            ColorOperation = BlendOperation.Add,
            SourceAlpha = BlendFactor.One,
            DestinationAlpha = BlendFactor.InverseSourceAlpha,
            AlphaOperation = BlendOperation.Add
        });

        TranslucentRasterizer = device.CreateRasterizerState(new()
        {
            CullMode = CullMode.Back,
            FrontFace = FrontFace.CounterClockwise,
            FillMode = FillMode.Solid,
            DepthClipEnable = true,
            ScissorEnable = true
        });

        TranslucentDepthState = device.CreateDepthStencilState(new()
        {
            DepthTestEnable = true,
            DepthWriteEnable = false,
            DepthCompare = CompareOperation.Less
        });

        TranslucentPipeline = device.CreatePipeline(new()
        {
            VertexShader = VertexShader,
            FragmentShader = TranslucentFragmentShader,
            VertexLayout = VertexLayout,
            PrimitiveTopology = PrimitiveTopology.TriangleList,
            Rasterizer = TranslucentRasterizer,
            DepthStencil = TranslucentDepthState,
            Blend = AlphaBlendState
        });

        ConstantBuffer = device.CreateBuffer(new()
        {
            Size = 64 + (MaxBones * 64), // 4160 bytes (MVP + 64 bone matrices)
            Usage = BufferUsage.Uniform,
            MemoryUsage = MemoryUsage.Upload
        });

        Sampler = device.CreateSampler(new()
        {
            MinFilter = Filter.Nearest,
            MagFilter = Filter.Nearest,
            MipmapFilter = Filter.Nearest,
            AddressU = AddressMode.Repeat,
            AddressV = AddressMode.Repeat,
            AddressW = AddressMode.Repeat,
            MipLodBias = 0,
            MinLod = 0,
            MaxLod = float.MaxValue
        });
    }

    public void Dispose()
    {
        TranslucentPipeline.Dispose();
        OpaquePipeline.Dispose();

        TranslucentDepthState.Dispose();
        OpaqueDepthState.Dispose();

        AlphaBlendState.Dispose();
        OpaqueBlendState.Dispose();

        TranslucentRasterizer.Dispose();
        OpaqueRasterizer.Dispose();

        VertexLayout.Dispose();

        TranslucentFragmentShader.Dispose();
        FragmentShader.Dispose();
        VertexShader.Dispose();

        ConstantBuffer.Dispose();
        Sampler.Dispose();
    }
}