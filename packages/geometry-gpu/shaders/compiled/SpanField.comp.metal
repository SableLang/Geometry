// SpanField.comp: MSL 3.2, function main0, workgroup 8 x 8 x 1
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

struct SpanFieldPushConstants
{
    int width;
    int depth;
    int firstX;
    int firstZ;
    int columns;
    int rows;
    int oldWidth;
    int oldDepth;
    int alongZ;
};

struct sourceBlock
{
    float source[1];
};

struct spansBlock
{
    uint spans[1];
};

struct targetBlock
{
    float target[1];
};

struct spvDescriptorSetBuffer0
{
    device sourceBlock* source [[id(0)]];
    device spansBlock* spans [[id(1)]];
    device targetBlock* target [[id(2)]];
};

static inline __attribute__((always_inline))
void Main(uint3 id, constant SpanFieldPushConstants& spanFieldPushConstants, device sourceBlock& source, device spansBlock& spans, device targetBlock& target)
{
    uint3 id_1 = id;
    if ((int(id_1.x) >= spanFieldPushConstants.columns) || (int(id_1.y) >= spanFieldPushConstants.rows))
    {
        return;
    }
    int x = int(uint(spanFieldPushConstants.firstX) + uint(int(id_1.x)));
    int z = int(uint(spanFieldPushConstants.firstZ) + uint(int(id_1.y)));
    int span = int(uint(x) * uint(3));
    if (spanFieldPushConstants.alongZ != 0)
    {
        span = int(uint(z) * uint(3));
    }
    int first = int(spans.spans[span]);
    int count = int(spans.spans[int(uint(span) + uint(1))]);
    int shares = int(spans.spans[int(uint(span) + uint(2))]);
    float sum = 0.0;
    int at = 0;
    while (at < count)
    {
        int old = int(uint(int(uint(z) * uint(spanFieldPushConstants.oldWidth))) + uint(clamp(int(uint(first) + uint(at)), 0, int(uint(spanFieldPushConstants.oldWidth) - uint(1)))));
        if (spanFieldPushConstants.alongZ != 0)
        {
            old = int(uint(int(uint(clamp(int(uint(first) + uint(at)), 0, int(uint(spanFieldPushConstants.oldDepth) - uint(1)))) * uint(spanFieldPushConstants.oldWidth))) + uint(x));
        }
        sum = spvFAdd(sum, spvFMul(source.source[old], as_type<float>(spans.spans[int(uint(shares) + uint(at))])));
        at = int(uint(at) + uint(1));
    }
    target.target[int(uint(int(uint(z) * uint(spanFieldPushConstants.width))) + uint(x))] = sum;
}

kernel void main0(device spvDescriptorSetBuffer0& spvDescriptorSet0 [[buffer(0)]], constant SpanFieldPushConstants& spanFieldPushConstants [[buffer(8)]], uint3 gl_GlobalInvocationID [[thread_position_in_grid]], uint3 spvDispatchBase [[grid_origin]])
{
    spvDispatchBase /= uint3(8, 8, 1);
    gl_GlobalInvocationID += spvDispatchBase * uint3(8, 8, 1);
    Main(gl_GlobalInvocationID, spanFieldPushConstants, (*spvDescriptorSet0.source), (*spvDescriptorSet0.spans), (*spvDescriptorSet0.target));
}

