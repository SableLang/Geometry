// LooseGround.comp: MSL 3.2, function main0, workgroup 8 x 8 x 1
#pragma clang diagnostic ignored "-Wunused-variable"
#pragma clang diagnostic ignored "-Wmissing-prototypes"
#pragma clang diagnostic ignored "-Wmissing-braces"

#include <metal_stdlib>
#include <simd/simd.h>
#include <metal_atomic>

using namespace metal;

template<typename T, size_t Num>
struct spvUnsafeArray
{
    T elements[Num ? Num : 1];
    
    thread T& operator [] (size_t pos) thread
    {
        return elements[pos];
    }
    constexpr const thread T& operator [] (size_t pos) const thread
    {
        return elements[pos];
    }
    
    device T& operator [] (size_t pos) device
    {
        return elements[pos];
    }
    constexpr const device T& operator [] (size_t pos) const device
    {
        return elements[pos];
    }
    
    constexpr const constant T& operator [] (size_t pos) const constant
    {
        return elements[pos];
    }
    
    threadgroup T& operator [] (size_t pos) threadgroup
    {
        return elements[pos];
    }
    constexpr const threadgroup T& operator [] (size_t pos) const threadgroup
    {
        return elements[pos];
    }
};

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

struct LooseGroundPushConstants
{
    int width;
    int depth;
    int stage;
    float angle;
    float slack;
    float piece;
};

struct firmBlock
{
    float firm[1];
};

struct looseBlock
{
    float loose[1];
};

struct betweenBlock
{
    float between[1];
};

struct slidBlock
{
    uint slid[1];
};

struct spvDescriptorSetBuffer0
{
    device firmBlock* firm [[id(0)]];
    device looseBlock* loose [[id(1)]];
    device betweenBlock* between [[id(2)]];
    device slidBlock* slid [[id(3)]];
};

static inline __attribute__((always_inline))
int WayX(int way)
{
    int way_1 = way;
    spvUnsafeArray<int, 16> _69 = spvUnsafeArray<int, 16>({ 1, 0, int(0u - uint(1)), 0, 1, int(0u - uint(1)), int(0u - uint(1)), 1, 2, 1, int(0u - uint(1)), int(0u - uint(2)), int(0u - uint(2)), int(0u - uint(1)), 1, 2 });
    spvUnsafeArray<int, 16> ways = _69;
    return ways[way_1];
}

static inline __attribute__((always_inline))
int WayZ(int way)
{
    int way_1 = way;
    spvUnsafeArray<int, 16> _98 = spvUnsafeArray<int, 16>({ 0, 1, 0, int(0u - uint(1)), 1, 1, int(0u - uint(1)), int(0u - uint(1)), 1, 2, 2, 1, int(0u - uint(1)), int(0u - uint(2)), int(0u - uint(2)), int(0u - uint(1)) });
    spvUnsafeArray<int, 16> ways = _98;
    return ways[way_1];
}

static inline __attribute__((always_inline))
float Height(int x, int z, constant LooseGroundPushConstants& looseGroundPushConstants, device betweenBlock& between)
{
    int x_1 = x;
    int z_1 = z;
    if ((((x_1 < 0) || (z_1 < 0)) || (x_1 >= looseGroundPushConstants.width)) || (z_1 >= looseGroundPushConstants.depth))
    {
        return 9999999848243207295109594873856.0;
    }
    return between.between[int(uint(int(uint(z_1) * uint(looseGroundPushConstants.width))) + uint(x_1))];
}

static inline __attribute__((always_inline))
float Far(int way)
{
    int way_1 = way;
    if (way_1 < 4)
    {
        return 1.0;
    }
    if (way_1 < 8)
    {
        return 1.41421353816986083984375;
    }
    return 2.2360680103302001953125;
}

static inline __attribute__((always_inline))
float Sliding(float fall, float far, constant LooseGroundPushConstants& looseGroundPushConstants)
{
    float fall_1 = fall;
    float far_1 = far;
    float excess = spvFSub(fall_1, spvFMul(looseGroundPushConstants.angle, far_1));
    if ((!(excess > spvFMul(looseGroundPushConstants.slack, far_1))) || (excess >= 1000000015047466219876688855040.0))
    {
        return 0.0;
    }
    float amount = spvFMul(excess, 0.0579999983310699462890625);
    if (looseGroundPushConstants.piece > 0.0)
    {
        return spvFMul(floor(spvFMul(amount, 1.0 / looseGroundPushConstants.piece)), looseGroundPushConstants.piece);
    }
    return amount;
}

static inline __attribute__((always_inline))
void Main(uint3 id, constant LooseGroundPushConstants& looseGroundPushConstants, device firmBlock& firm, device looseBlock& loose, device betweenBlock& between, device slidBlock& slid)
{
    uint3 id_1 = id;
    int x = int(id_1.x);
    int z = int(id_1.y);
    if ((x >= looseGroundPushConstants.width) || (z >= looseGroundPushConstants.depth))
    {
        return;
    }
    int at = int(uint(int(uint(z) * uint(looseGroundPushConstants.width))) + uint(x));
    int count = int(uint(looseGroundPushConstants.width) * uint(looseGroundPushConstants.depth));
    if (looseGroundPushConstants.stage == 0)
    {
        between.between[at] = spvFAdd(firm.firm[at], loose.loose[at]);
        return;
    }
    float own = between.between[at];
    float there = loose.loose[at];
    if (looseGroundPushConstants.stage == 1)
    {
        float total = 0.0;
        if (there > 0.0)
        {
            int way_limit = 15;
            for (int way = 0; way <= way_limit; way = int(uint(way) + uint(1)))
            {
                total = spvFAdd(total, Sliding(spvFSub(own, Height(int(uint(x) + uint(WayX(way))), int(uint(z) + uint(WayZ(way))), looseGroundPushConstants, between)), Far(way), looseGroundPushConstants));
            }
        }
        between.between[int(uint(count) + uint(at))] = fast::min(there / fast::max(total, 9.9999996826552253889678874634872e-21), 1.0);
        return;
    }
    float part = between.between[int(uint(count) + uint(at))];
    float change = 0.0;
    int way_1_limit = 15;
    for (int way_1 = 0; way_1 <= way_1_limit; way_1 = int(uint(way_1) + uint(1)))
    {
        int nearX = int(uint(x) + uint(WayX(way_1)));
        int nearZ = int(uint(z) + uint(WayZ(way_1)));
        if ((((nearX >= 0) && (nearZ >= 0)) && (nearX < looseGroundPushConstants.width)) && (nearZ < looseGroundPushConstants.depth))
        {
            int near = int(uint(int(uint(nearZ) * uint(looseGroundPushConstants.width))) + uint(nearX));
            float fall = spvFSub(between.between[near], own);
            change = spvFSub(spvFAdd(change, spvFMul(Sliding(fall, Far(way_1), looseGroundPushConstants), between.between[int(uint(count) + uint(near))])), spvFMul(Sliding(-fall, Far(way_1), looseGroundPushConstants), part));
        }
    }
    float after = fast::max(spvFAdd(there, change), 0.0);
    if (after != there)
    {
        loose.loose[at] = after;
        uint _455 = atomic_fetch_max_explicit((device atomic_uint*)&slid.slid[0], 1u, memory_order_relaxed);
    }
}

kernel void main0(device spvDescriptorSetBuffer0& spvDescriptorSet0 [[buffer(0)]], constant LooseGroundPushConstants& looseGroundPushConstants [[buffer(8)]], uint3 gl_GlobalInvocationID [[thread_position_in_grid]], uint3 spvDispatchBase [[grid_origin]])
{
    spvDispatchBase /= uint3(8, 8, 1);
    gl_GlobalInvocationID += spvDispatchBase * uint3(8, 8, 1);
    Main(gl_GlobalInvocationID, looseGroundPushConstants, (*spvDescriptorSet0.firm), (*spvDescriptorSet0.loose), (*spvDescriptorSet0.between), (*spvDescriptorSet0.slid));
}

