// BlurField.comp: MSL 3.2, function main0, workgroup 8 x 8 x 1
#pragma clang diagnostic ignored "-Wmissing-prototypes"

#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

struct BlurFieldPushConstants
{
    int width;
    int depth;
    int firstX;
    int firstZ;
    int columns;
    int rows;
    int reach;
    int alongZ;
};

struct sourceBlock
{
    float source[1];
};

struct bellBlock
{
    float bell[1];
};

struct targetBlock
{
    float target[1];
};

struct spvDescriptorSetBuffer0
{
    device sourceBlock* source [[id(0)]];
    device bellBlock* bell [[id(1)]];
    device targetBlock* target [[id(2)]];
};

static inline __attribute__((always_inline))
void Main(uint3 id, constant BlurFieldPushConstants& blurFieldPushConstants, device sourceBlock& source, device bellBlock& bell, device targetBlock& target)
{
    uint3 id_1 = id;
    if ((int(id_1.x) >= blurFieldPushConstants.columns) || (int(id_1.y) >= blurFieldPushConstants.rows))
    {
        return;
    }
    int x = int(uint(blurFieldPushConstants.firstX) + uint(int(id_1.x)));
    int z = int(uint(blurFieldPushConstants.firstZ) + uint(int(id_1.y)));
    float sum = source.source[int(uint(int(uint(z) * uint(blurFieldPushConstants.width))) + uint(x))] * bell.bell[0];
    if (blurFieldPushConstants.alongZ != 0)
    {
        bool _114 = 1 <= blurFieldPushConstants.reach;
        int at = 1;
        int at_limit = blurFieldPushConstants.reach;
        bool at_more = _114;
        for (; at_more; at_more = at < at_limit, at = int(uint(at) + uint(1)))
        {
            sum += ((source.source[int(uint(int(uint(max(int(uint(z) - uint(at)), 0)) * uint(blurFieldPushConstants.width))) + uint(x))] + source.source[int(uint(int(uint(min(int(uint(z) + uint(at)), int(uint(blurFieldPushConstants.depth) - uint(1)))) * uint(blurFieldPushConstants.width))) + uint(x))]) * bell.bell[at]);
        }
    }
    else
    {
        bool _186 = 1 <= blurFieldPushConstants.reach;
        int at_1 = 1;
        int at_1_limit = blurFieldPushConstants.reach;
        bool at_1_more = _186;
        for (; at_1_more; at_1_more = at_1 < at_1_limit, at_1 = int(uint(at_1) + uint(1)))
        {
            sum += ((source.source[int(uint(int(uint(z) * uint(blurFieldPushConstants.width))) + uint(max(int(uint(x) - uint(at_1)), 0)))] + source.source[int(uint(int(uint(z) * uint(blurFieldPushConstants.width))) + uint(min(int(uint(x) + uint(at_1)), int(uint(blurFieldPushConstants.width) - uint(1)))))]) * bell.bell[at_1]);
        }
    }
    target.target[int(uint(int(uint(z) * uint(blurFieldPushConstants.width))) + uint(x))] = sum;
}

kernel void main0(device spvDescriptorSetBuffer0& spvDescriptorSet0 [[buffer(0)]], constant BlurFieldPushConstants& blurFieldPushConstants [[buffer(8)]], uint3 gl_GlobalInvocationID [[thread_position_in_grid]], uint3 spvDispatchBase [[grid_origin]])
{
    spvDispatchBase /= uint3(8, 8, 1);
    gl_GlobalInvocationID += spvDispatchBase * uint3(8, 8, 1);
    Main(gl_GlobalInvocationID, blurFieldPushConstants, (*spvDescriptorSet0.source), (*spvDescriptorSet0.bell), (*spvDescriptorSet0.target));
}

