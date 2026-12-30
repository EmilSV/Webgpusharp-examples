using System.Text;
using WebGpuSharp;
using static Setup.SetupWebGPU;

const int WIDTH = 600;
const int HEIGHT = 600;

return Run("Hello Triangle", WIDTH, HEIGHT, async runContext =>
{
    var instance = runContext.GetInstance();
    var surface = runContext.GetSurface();

    const string TriangleVertShaderSource =
    """
    @vertex
    fn main(
    @builtin(vertex_index) VertexIndex : u32
    ) -> @builtin(position) vec4f {
    var pos = array<vec2f, 3>(
        vec2(0.0, 0.5),
        vec2(-0.5, -0.5),
        vec2(0.5, -0.5)
    );

    return vec4f(pos[VertexIndex], 0.0, 1.0);
    }
    """;

    const string RedFragShaderSource =
    """
    @fragment
    fn main() -> @location(0) vec4f {
    return vec4(1.0, 0.0, 0.0, 1.0);
    }
    """;


    var adapter = (await instance.RequestAdapterAsync(new()
    {
        CompatibleSurface = surface
    }))!;

    var device = (await adapter.RequestDeviceAsync(new()
    {
        UncapturedErrorCallback = (_, type, message) =>
        {
            var messageString = Encoding.UTF8.GetString(message);
            Console.Error.WriteLine($"Uncaptured error: {type} {messageString}");
        },
        DeviceLostCallback = (_, reason, message) =>
        {
            var messageString = Encoding.UTF8.GetString(message);
            Console.Error.WriteLine($"Device lost: {reason} {messageString}");
        },
    }))!;

    var queue = device.GetQueue()!;
    var surfaceCapabilities = surface.GetCapabilities(adapter)!;
    var surfaceFormat = surfaceCapabilities.Formats[0];

    surface.Configure(new()
    {
        Width = WIDTH,
        Height = HEIGHT,
        Usage = TextureUsage.RenderAttachment,
        Format = surfaceFormat,
        Device = device,
        PresentMode = PresentMode.Fifo,
        AlphaMode = CompositeAlphaMode.Auto,
    });


    var pipeline = await device.CreateRenderPipelineAsync(new()
    {
        Layout = null, // Auto-layout
        Vertex = new VertexState()
        {
            Module = device.CreateShaderModuleWGSL(new()
            {
                Code = TriangleVertShaderSource
            }),
        },
        Fragment = new FragmentState()
        {
            Module = device.CreateShaderModuleWGSL(new()
            {
                Code = RedFragShaderSource
            }),
            Targets = [
                new()
                {
                    Format = surfaceFormat
                }
          ]
        },
        Primitive = new()
        {
            Topology = PrimitiveTopology.TriangleList,
        },
    })!;

    runContext.OnFrame += () =>
    {
        var commandEncoder = device.CreateCommandEncoder(new());
        var texture = surface.GetCurrentTexture().Texture!;
        var textureView = texture.CreateView()!;

        var passEncoder = commandEncoder.BeginRenderPass(new()
        {
            ColorAttachments = [
                new()
                {
                    View = textureView,
                    LoadOp = LoadOp.Clear,
                    StoreOp = StoreOp.Store,
                    ClearValue = new(0, 0, 0, 0),
                }
            ],
        });

        passEncoder.SetPipeline(pipeline);
        passEncoder.Draw(3);
        passEncoder.End();

        queue.Submit([commandEncoder.Finish()]);

        if (!OperatingSystem.IsBrowser())
        {
            surface.Present();
        }
    };
});