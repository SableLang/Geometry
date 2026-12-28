// ErosionRefine.comp: MSL 3.2, function main0, workgroup 8 x 8 x 1
#pragma clang diagnostic ignored "-Wmissing-prototypes"

#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

template<typename T>
[[clang::optnone]] T spvFMul(T l, T r)
{
    return fma(l, r, T(0));
}

template<typename T, int Cols, int Rows>
[[clang::optnone]] vec<T, Cols> spvFMulVectorMatrix(vec<T, Rows> v, matrix<T, Cols, Rows> m)
{
    vec<T, Cols> res = vec<T, Cols>(0);
    for (uint i = Rows; i > 0; --i)
    {
        vec<T, Cols> tmp(0);
        for (uint j = 0; j < Cols; ++j)
        {
            tmp[j] = m[j][i - 1];
        }
        res = fma(tmp, vec<T, Cols>(v[i - 1]), res);
    }
    return res;
}

template<typename T, int Cols, int Rows>
[[clang::optnone]] vec<T, Rows> spvFMulMatrixVector(matrix<T, Cols, Rows> m, vec<T, Cols> v)
{
    vec<T, Rows> res = vec<T, Rows>(0);
    for (uint i = Cols; i > 0; --i)
    {
        res = fma(m[i - 1], vec<T, Rows>(v[i - 1]), res);
    }
    return res;
}

template<typename T, int LCols, int LRows, int RCols, int RRows>
[[clang::optnone]] matrix<T, RCols, LRows> spvFMulMatrixMatrix(matrix<T, LCols, LRows> l, matrix<T, RCols, RRows> r)
{
    matrix<T, RCols, LRows> res;
    for (uint i = 0; i < RCols; i++)
    {
        vec<T, RCols> tmp(0);
        for (uint j = 0; j < LCols; j++)
        {
            tmp = fma(vec<T, RCols>(r[i][j]), l[j], tmp);
        }
        res[i] = tmp;
    }
    return res;
}

template<typename T>
[[clang::optnone]] T spvFAdd(T l, T r)
{
    return fma(T(1), l, r);
}

template<typename T>
[[clang::optnone]] T spvFSub(T l, T r)
{
    return fma(T(-1), r, l);
}

struct ErosionRefinePushConstants
{
    int width;
    int depth;
    int toWidth;
    int toDepth;
    int times;
    int stage;
};

struct stateBlock
{
    float state[1];
};

struct pipesBlock
{
    float pipes[1];
};

struct keptBlock
{
    float kept[1];
};

struct toStateBlock
{
    uint toState[1];
};

struct toPipesBlock
{
    float toPipes[1];
};

struct spvDescriptorSetBuffer0
{
    device stateBlock* state [[id(0)]];
    device pipesBlock* pipes [[id(1)]];
    device keptBlock* kept [[id(2)]];
    device toStateBlock* toState [[id(3)]];
    device toPipesBlock* toPipes [[id(4)]];
};

static inline __attribute__((always_inline))
float Mixed(float a, float b, float c, float d, float x, float z)
{
    float a_1 = a;
    float b_1 = b;
    float c_1 = c;
    float d_1 = d;
    float x_1 = x;
    float z_1 = z;
    float upper = spvFAdd(a_1, spvFMul(spvFSub(b_1, a_1), x_1));
    float lower = spvFAdd(c_1, spvFMul(spvFSub(d_1, c_1), x_1));
    return spvFAdd(upper, spvFMul(spvFSub(lower, upper), z_1));
}

static inline __attribute__((always_inline))
void Main(uint3 id, constant ErosionRefinePushConstants& erosionRefinePushConstants, device stateBlock& state, device pipesBlock& pipes, device keptBlock& kept, device toStateBlock& toState, device toPipesBlock& toPipes)
{
    uint3 id_1 = id;
    int x = int(id_1.x);
    int z = int(id_1.y);
    if ((x >= erosionRefinePushConstants.toWidth) || (z >= erosionRefinePushConstants.toDepth))
    {
        return;
    }
    int at = int(uint(int(uint(z) * uint(erosionRefinePushConstants.toWidth))) + uint(x));
    int toCount = int(uint(erosionRefinePushConstants.toWidth) * uint(erosionRefinePushConstants.toDepth));
    int count = int(uint(erosionRefinePushConstants.width) * uint(erosionRefinePushConstants.depth));
    int left = min((x / erosionRefinePushConstants.times), int(uint(erosionRefinePushConstants.width) - uint(1)));
    int upper = min((z / erosionRefinePushConstants.times), int(uint(erosionRefinePushConstants.depth) - uint(1)));
    int right = min(int(uint(left) + uint(1)), int(uint(erosionRefinePushConstants.width) - uint(1)));
    int lower = min(int(uint(upper) + uint(1)), int(uint(erosionRefinePushConstants.depth) - uint(1)));
    float alongX = float(int(uint(x) - uint(int(uint(x / erosionRefinePushConstants.times) * uint(erosionRefinePushConstants.times))))) / float(erosionRefinePushConstants.times);
    float alongZ = float(int(uint(z) - uint(int(uint(z / erosionRefinePushConstants.times) * uint(erosionRefinePushConstants.times))))) / float(erosionRefinePushConstants.times);
    int a = int(uint(int(uint(upper) * uint(erosionRefinePushConstants.width))) + uint(left));
    int b = int(uint(int(uint(upper) * uint(erosionRefinePushConstants.width))) + uint(right));
    int c = int(uint(int(uint(lower) * uint(erosionRefinePushConstants.width))) + uint(left));
    int d = int(uint(int(uint(lower) * uint(erosionRefinePushConstants.width))) + uint(right));
    if (erosionRefinePushConstants.stage == 1)
    {
        uint bits = 2143289344u;
        if (kept.kept[int(uint(int(uint(5) * uint(toCount))) + uint(at))] > 0.0)
        {
            float cut = Mixed(state.state[a], state.state[b], state.state[c], state.state[d], alongX, alongZ);
            float sediment = Mixed(state.state[int(uint(count) + uint(a))], state.state[int(uint(count) + uint(b))], state.state[int(uint(count) + uint(c))], state.state[int(uint(count) + uint(d))], alongX, alongZ);
            float debris = Mixed(state.state[int(uint(int(uint(2) * uint(count))) + uint(a))], state.state[int(uint(int(uint(2) * uint(count))) + uint(b))], state.state[int(uint(int(uint(2) * uint(count))) + uint(c))], state.state[int(uint(int(uint(2) * uint(count))) + uint(d))], alongX, alongZ);
            bits = as_type<uint>(spvFAdd(kept.kept[at], spvFSub(spvFAdd(sediment, debris), cut)));
        }
        toState.toState[at] = bits;
        return;
    }
    int plane_limit = 4;
    for (int plane = 0; plane <= plane_limit; plane = int(uint(plane) + uint(1)))
    {
        int from = int(uint(plane) * uint(count));
        toState.toState[int(uint(int(uint(plane) * uint(toCount))) + uint(at))] = as_type<uint>(Mixed(state.state[int(uint(from) + uint(a))], state.state[int(uint(from) + uint(b))], state.state[int(uint(from) + uint(c))], state.state[int(uint(from) + uint(d))], alongX, alongZ));
    }
    toState.toState[int(uint(int(uint(5) * uint(toCount))) + uint(at))] = 0u;
    int way_limit = 7;
    for (int way = 0; way <= way_limit; way = int(uint(way) + uint(1)))
    {
        int from_1 = int(uint(way) * uint(count));
        toPipes.toPipes[int(uint(int(uint(way) * uint(toCount))) + uint(at))] = Mixed(pipes.pipes[int(uint(from_1) + uint(a))], pipes.pipes[int(uint(from_1) + uint(b))], pipes.pipes[int(uint(from_1) + uint(c))], pipes.pipes[int(uint(from_1) + uint(d))], alongX, alongZ) / float(erosionRefinePushConstants.times);
    }
}

kernel void main0(device spvDescriptorSetBuffer0& spvDescriptorSet0 [[buffer(0)]], constant ErosionRefinePushConstants& erosionRefinePushConstants [[buffer(8)]], uint3 gl_GlobalInvocationID [[thread_position_in_grid]], uint3 spvDispatchBase [[grid_origin]])
{
    spvDispatchBase /= uint3(8, 8, 1);
    gl_GlobalInvocationID += spvDispatchBase * uint3(8, 8, 1);
    Main(gl_GlobalInvocationID, erosionRefinePushConstants, (*spvDescriptorSet0.state), (*spvDescriptorSet0.pipes), (*spvDescriptorSet0.kept), (*spvDescriptorSet0.toState), (*spvDescriptorSet0.toPipes));
}

