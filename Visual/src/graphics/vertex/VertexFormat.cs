using SDL3;

namespace GlimmerWorks.Visual.Graphics.Vertex;

public record struct VertexFormat(SDL.GPUVertexElementFormat Format, int Size)
{
}