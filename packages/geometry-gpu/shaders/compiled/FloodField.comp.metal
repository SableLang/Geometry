// FloodField.comp: MSL 3.2, function main0, workgroup 8 x 8 x 1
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

struct FloodFieldPushConstants
{
    int width;
    int depth;
    int firstX;
    int firstZ;
    int columns;
    int rows;
    int stage;
    int jump;
    float edge;
    float spacing;
};

struct sourceBlock
{
    uint source[1];
};

struct targetBlock
{
    uint target[1];
};

struct spvDescriptorSetBuffer0
{
    device sourceBlock* source [[id(0)]];
    device targetBlock* target [[id(1)]];
};

static inline __attribute__((always_inline))
int Square(int x, int z, int other, constant FloodFieldPushConstants& floodFieldPushConstants)
{
    int x_1 = x;
    int z_1 = z;
    int other_1 = other;
    int dx = int(uint(x_1) - uint(other_1 - ((other_1 / floodFieldPushConstants.width) * floodFieldPushConstants.width)));
    int dz = int(uint(z_1) - uint(other_1 / floodFieldPushConstants.width));
    return int(uint(int(uint(dx) * uint(dx))) + uint(int(uint(dz) * uint(dz))));
}

static inline __attribute__((always_inline))
void Main(uint3 id, constant FloodFieldPushConstants& floodFieldPushConstants, device sourceBlock& source, device targetBlock& target)
{
    uint3 id_1 = id;
    if ((int(id_1.x) >= floodFieldPushConstants.columns) || (int(id_1.y) >= floodFieldPushConstants.rows))
    {
        return;
    }
    int x = int(uint(floodFieldPushConstants.firstX) + uint(int(id_1.x)));
    int z = int(uint(floodFieldPushConstants.firstZ) + uint(int(id_1.y)));
    int at = int(uint(int(uint(z) * uint(floodFieldPushConstants.width))) + uint(x));
    uint none = 2147483647u;
    if (floodFieldPushConstants.stage == 0)
    {
        uint word = none;
        if (as_type<float>(source.source[at]) >= floodFieldPushConstants.edge)
        {
            word = 4294967295u;
        }
        target.target[at] = word;
        return;
    }
    uint own = source.source[at];
    uint kind = own & 2147483648u;
    uint best = own & none;
    if (floodFieldPushConstants.stage == 2)
    {
        float far = as_type<float>(2139095040u);
        if (best != none)
        {
            far = spvFMul(sqrt(float(Square(x, z, int(best), floodFieldPushConstants))), floodFieldPushConstants.spacing);
        }
        if (kind != 0u)
        {
            far = -far;
        }
        target.target[at] = as_type<uint>(far);
        return;
    }
    int least = 2147483647;
    if (best != none)
    {
        least = Square(x, z, int(best), floodFieldPushConstants);
    }
    int _229 = int(0u - uint(1));
    int dz_limit = 1;
    for (int dz = _229; dz <= dz_limit; dz = int(uint(dz) + uint(1)))
    {
        int _240 = int(0u - uint(1));
        int dx_limit = 1;
        for (int dx = _240; dx <= dx_limit; dx = int(uint(dx) + uint(1)))
        {
            int otherX = int(uint(x) + uint(int(uint(dx) * uint(floodFieldPushConstants.jump))));
            int otherZ = int(uint(z) + uint(int(uint(dz) * uint(floodFieldPushConstants.jump))));
            if ((((((dx == 0) && (dz == 0)) || (otherX < 0)) || (otherZ < 0)) || (otherX >= floodFieldPushConstants.width)) || (otherZ >= floodFieldPushConstants.depth))
            {
                continue;
            }
            int there = int(uint(int(uint(otherZ) * uint(floodFieldPushConstants.width))) + uint(otherX));
            uint word_1 = source.source[there];
            uint found = word_1 & none;
            if ((word_1 & 2147483648u) != kind)
            {
                found = uint(there);
            }
            if (found != none)
            {
                int square = Square(x, z, int(found), floodFieldPushConstants);
                if ((square < least) || ((square == least) && (found < best)))
                {
                    least = square;
                    best = found;
                }
            }
        }
    }
    target.target[at] = kind | best;
}

kernel void main0(device spvDescriptorSetBuffer0& spvDescriptorSet0 [[buffer(0)]], constant FloodFieldPushConstants& floodFieldPushConstants [[buffer(8)]], uint3 gl_GlobalInvocationID [[thread_position_in_grid]], uint3 spvDispatchBase [[grid_origin]])
{
    spvDispatchBase /= uint3(8, 8, 1);
    gl_GlobalInvocationID += spvDispatchBase * uint3(8, 8, 1);
    Main(gl_GlobalInvocationID, floodFieldPushConstants, (*spvDescriptorSet0.source), (*spvDescriptorSet0.target));
}

