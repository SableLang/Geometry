// NearCover.comp: MSL 3.2, function main0, workgroup 8 x 8 x 1
#pragma clang diagnostic ignored "-Wunused-variable"
#pragma clang diagnostic ignored "-Wmissing-prototypes"

#include <metal_stdlib>
#include <simd/simd.h>
#include <metal_atomic>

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

struct NearCoverPushConstants
{
    int width;
    int depth;
    int stage;
    int turn;
    int firstX;
    int firstZ;
    uint key;
    int kindCount;
    int room;
    int isVaried;
    float side;
    float density;
    float reach;
    float thinsFrom;
    float viewerX;
    float viewerZ;
    int groundWidth;
    int groundDepth;
    int groundX;
    int groundZ;
    float originX;
    float originZ;
    float spacing;
};

struct groundBlock
{
    float ground[1];
};

struct densitiesBlock
{
    float densities[1];
};

struct kindsBlock
{
    uint kinds[1];
};

struct cellsBlock
{
    uint cells[1];
};

struct thingsBlock
{
    float things[1];
};

struct drawsBlock
{
    uint draws[1];
};

struct spvDescriptorSetBuffer0
{
    device groundBlock* ground [[id(0)]];
    device densitiesBlock* densities [[id(1)]];
    device kindsBlock* kinds [[id(2)]];
    device cellsBlock* cells [[id(3)]];
    device thingsBlock* things [[id(4)]];
    device drawsBlock* draws [[id(5)]];
};

static inline __attribute__((always_inline))
uint Mixed(uint value)
{
    uint value_1 = value;
    uint h = value_1;
    h = (h ^ (h >> uint(16))) * 2146121005u;
    h = (h ^ (h >> uint(15))) * 2221713035u;
    return h ^ (h >> uint(16));
}

static inline __attribute__((always_inline))
uint Hash(int x, int z, constant NearCoverPushConstants& nearCoverPushConstants)
{
    int x_1 = x;
    int z_1 = z;
    return Mixed(Mixed((uint(x_1) * 2654435761u) ^ nearCoverPushConstants.key) + (uint(z_1) * 2246822519u));
}

static inline __attribute__((always_inline))
float Unit(uint hash, uint use)
{
    uint hash_1 = hash;
    uint use_1 = use;
    return spvFMul(float(Mixed(hash_1 + (use_1 * 2654435769u)) >> uint(8)), 5.9604644775390625e-08);
}

static inline __attribute__((always_inline))
int Kind(uint hash, constant NearCoverPushConstants& nearCoverPushConstants, device kindsBlock& kinds)
{
    uint hash_1 = hash;
    float choice = Unit(hash_1, 4u);
    int kind = 0;
    for (;;)
    {
        bool and_ = kind < int(uint(nearCoverPushConstants.kindCount) - uint(1));
        if (and_)
        {
            and_ = !(choice < as_type<float>(kinds.kinds[int(uint(kind) * uint(9))]));
        }
        if (and_)
        {
            kind = int(uint(kind) + uint(1));
            continue;
        }
        else
        {
            break;
        }
    }
    return kind;
}

static inline __attribute__((always_inline))
float Scale(uint hash, int kind, device kindsBlock& kinds)
{
    uint hash_1 = hash;
    int kind_1 = kind;
    return spvFAdd(as_type<float>(kinds.kinds[int(uint(int(uint(kind_1) * uint(9))) + uint(2))]), spvFMul(as_type<float>(kinds.kinds[int(uint(int(uint(kind_1) * uint(9))) + uint(3))]), Unit(hash_1, 5u)));
}

static inline __attribute__((always_inline))
float2 Place(int x, int z, float inX, float inZ, constant NearCoverPushConstants& nearCoverPushConstants)
{
    int x_1 = x;
    int z_1 = z;
    float inX_1 = inX;
    float inZ_1 = inZ;
    float atX = spvFMul(spvFAdd(float(x_1), inX_1), nearCoverPushConstants.side);
    float atZ = spvFMul(spvFAdd(float(z_1), inZ_1), nearCoverPushConstants.side);
    return float2(spvFSub(spvFSub(atX, nearCoverPushConstants.originX) / nearCoverPushConstants.spacing, float(nearCoverPushConstants.groundX)), spvFSub(spvFSub(atZ, nearCoverPushConstants.originZ) / nearCoverPushConstants.spacing, float(nearCoverPushConstants.groundZ)));
}

static inline __attribute__((always_inline))
float4 Ground(float2 place, constant NearCoverPushConstants& nearCoverPushConstants, device groundBlock& ground, device densitiesBlock& densities)
{
    float2 place_1 = place;
    int column = int(place_1.x);
    int row = int(place_1.y);
    float across = spvFSub(place_1.x, float(column));
    float along = spvFSub(place_1.y, float(row));
    int at = int(uint(int(uint(row) * uint(nearCoverPushConstants.groundWidth))) + uint(column));
    float a = ground.ground[at];
    float b = ground.ground[int(uint(at) + uint(1))];
    float c = ground.ground[int(uint(at) + uint(nearCoverPushConstants.groundWidth))];
    float d = ground.ground[int(uint(int(uint(at) + uint(nearCoverPushConstants.groundWidth))) + uint(1))];
    float near = spvFAdd(a, spvFMul(spvFSub(b, a), across));
    float far = spvFAdd(c, spvFMul(spvFSub(d, c), across));
    float share = nearCoverPushConstants.density;
    if (nearCoverPushConstants.isVaried != 0)
    {
        float here = spvFAdd(densities.densities[at], spvFMul(spvFSub(densities.densities[int(uint(at) + uint(1))], densities.densities[at]), across));
        float there = spvFAdd(densities.densities[int(uint(at) + uint(nearCoverPushConstants.groundWidth))], spvFMul(spvFSub(densities.densities[int(uint(int(uint(at) + uint(nearCoverPushConstants.groundWidth))) + uint(1))], densities.densities[int(uint(at) + uint(nearCoverPushConstants.groundWidth))]), across));
        share = spvFMul(share, spvFAdd(here, spvFMul(spvFSub(there, here), along)));
    }
    float slopeX = spvFAdd(spvFMul(spvFSub(b, a), spvFSub(1.0, along)), spvFMul(spvFSub(d, c), along)) / nearCoverPushConstants.spacing;
    return float4(spvFAdd(near, spvFMul(spvFSub(far, near), along)), slopeX, spvFSub(far, near) / nearCoverPushConstants.spacing, share);
}

static inline __attribute__((always_inline))
void Propose(int x, int z, constant NearCoverPushConstants& nearCoverPushConstants, device groundBlock& ground, device densitiesBlock& densities, device kindsBlock& kinds, device cellsBlock& cells)
{
    int x_1 = x;
    int z_1 = z;
    int at = int(uint(int(uint(int(uint(z_1) * uint(nearCoverPushConstants.width))) + uint(x_1))) * uint(6));
    uint hash = Hash(int(uint(nearCoverPushConstants.firstX) + uint(x_1)), int(uint(nearCoverPushConstants.firstZ) + uint(z_1)), nearCoverPushConstants);
    int kind = Kind(hash, nearCoverPushConstants, kinds);
    float inX = Unit(hash, 1u);
    float inZ = Unit(hash, 2u);
    cells.cells[at] = as_type<uint>(inX);
    cells.cells[int(uint(at) + uint(1))] = as_type<uint>(inZ);
    cells.cells[int(uint(at) + uint(2))] = as_type<uint>(spvFMul(as_type<float>(kinds.kinds[int(uint(int(uint(kind) * uint(9))) + uint(1))]), Scale(hash, kind, kinds)));
    cells.cells[int(uint(at) + uint(3))] = Mixed(hash + 1013904242u);
    cells.cells[int(uint(at) + uint(4))] = 0u;
    float2 place = Place(int(uint(nearCoverPushConstants.firstX) + uint(x_1)), int(uint(nearCoverPushConstants.firstZ) + uint(z_1)), inX, inZ, nearCoverPushConstants);
    if ((((place.x >= 0.0) && (place.y >= 0.0)) && (place.x < float(int(uint(nearCoverPushConstants.groundWidth) - uint(1))))) && (place.y < float(int(uint(nearCoverPushConstants.groundDepth) - uint(1)))))
    {
        float4 here = Ground(place, nearCoverPushConstants, ground, densities);
        float steep = spvFAdd(spvFMul(here.y, here.y), spvFMul(here.z, here.z));
        bool and_1 = abs(here.x) < 1000000015047466219876688855040.0;
        if (and_1)
        {
            and_1 = steep <= as_type<float>(kinds.kinds[int(uint(int(uint(kind) * uint(9))) + uint(4))]);
        }
        bool and_ = and_1;
        if (and_)
        {
            and_ = Unit(hash, 7u) < here.w;
        }
        if (and_)
        {
            cells.cells[int(uint(at) + uint(4))] = 1u;
        }
    }
}

static inline __attribute__((always_inline))
void Settle(int x, int z, constant NearCoverPushConstants& nearCoverPushConstants, device cellsBlock& cells)
{
    int x_1 = x;
    int z_1 = z;
    int at = int(uint(int(uint(int(uint(z_1) * uint(nearCoverPushConstants.width))) + uint(x_1))) * uint(6));
    int now = int(uint(4) + uint(nearCoverPushConstants.turn));
    int next = int(uint(5) - uint(nearCoverPushConstants.turn));
    uint state = cells.cells[int(uint(at) + uint(now))];
    if (state != 1u)
    {
        cells.cells[int(uint(at) + uint(next))] = state;
        return;
    }
    state = 2u;
    uint rank = cells.cells[int(uint(at) + uint(3))];
    int _747 = int(0u - uint(1));
    int dz_limit = 1;
    for (int dz = _747; dz <= dz_limit; dz = int(uint(dz) + uint(1)))
    {
        int _758 = int(0u - uint(1));
        int dx_limit = 1;
        for (int dx = _758; dx <= dx_limit; dx = int(uint(dx) + uint(1)))
        {
            if (((((((dx != 0) || (dz != 0)) && (int(uint(x_1) + uint(dx)) >= 0)) && (int(uint(x_1) + uint(dx)) < nearCoverPushConstants.width)) && (int(uint(z_1) + uint(dz)) >= 0)) && (int(uint(z_1) + uint(dz)) < nearCoverPushConstants.depth)) && (state != 0u))
            {
                int other = int(uint(int(uint(int(uint(int(uint(int(uint(z_1) + uint(dz))) * uint(nearCoverPushConstants.width))) + uint(x_1))) + uint(dx))) * uint(6));
                uint there = cells.cells[int(uint(other) + uint(now))];
                if (there != 0u)
                {
                    float across = spvFMul(spvFAdd(float(dx), spvFSub(as_type<float>(cells.cells[other]), as_type<float>(cells.cells[at]))), nearCoverPushConstants.side);
                    float along = spvFMul(spvFAdd(float(dz), spvFSub(as_type<float>(cells.cells[int(uint(other) + uint(1))]), as_type<float>(cells.cells[int(uint(at) + uint(1))]))), nearCoverPushConstants.side);
                    float apart = spvFAdd(as_type<float>(cells.cells[int(uint(at) + uint(2))]), as_type<float>(cells.cells[int(uint(other) + uint(2))]));
                    if (spvFAdd(spvFMul(across, across), spvFMul(along, along)) < spvFMul(apart, apart))
                    {
                        uint second = cells.cells[int(uint(other) + uint(3))];
                        if (there == 2u)
                        {
                            state = 0u;
                        }
                        else
                        {
                            if ((second > rank) || ((second == rank) && ((dz > 0) || ((dz == 0) && (dx > 0)))))
                            {
                                state = 1u;
                            }
                        }
                    }
                }
            }
        }
    }
    cells.cells[int(uint(at) + uint(next))] = state;
}

static inline __attribute__((always_inline))
void Draw(int x, int z, constant NearCoverPushConstants& nearCoverPushConstants, device groundBlock& ground, device densitiesBlock& densities, device kindsBlock& kinds, device cellsBlock& cells, device thingsBlock& things, device drawsBlock& draws)
{
    int x_1 = x;
    int z_1 = z;
    int at = int(uint(int(uint(int(uint(z_1) * uint(nearCoverPushConstants.width))) + uint(x_1))) * uint(6));
    if (cells.cells[int(uint(int(uint(at) + uint(4))) + uint(nearCoverPushConstants.turn))] != 2u)
    {
        return;
    }
    uint hash = Hash(int(uint(nearCoverPushConstants.firstX) + uint(x_1)), int(uint(nearCoverPushConstants.firstZ) + uint(z_1)), nearCoverPushConstants);
    float inX = as_type<float>(cells.cells[at]);
    float inZ = as_type<float>(cells.cells[int(uint(at) + uint(1))]);
    float atX = spvFMul(spvFAdd(float(int(uint(nearCoverPushConstants.firstX) + uint(x_1))), inX), nearCoverPushConstants.side);
    float atZ = spvFMul(spvFAdd(float(int(uint(nearCoverPushConstants.firstZ) + uint(z_1))), inZ), nearCoverPushConstants.side);
    float farX = spvFSub(atX, nearCoverPushConstants.viewerX);
    float farZ = spvFSub(atZ, nearCoverPushConstants.viewerZ);
    float far = sqrt(spvFAdd(spvFMul(farX, farX), spvFMul(farZ, farZ)));
    bool or_ = !(far < nearCoverPushConstants.reach);
    if (!or_)
    {
        bool and_ = far > nearCoverPushConstants.thinsFrom;
        if (and_)
        {
            and_ = !(spvFMul(Unit(hash, 3u), spvFSub(nearCoverPushConstants.reach, nearCoverPushConstants.thinsFrom)) < spvFSub(nearCoverPushConstants.reach, far));
        }
        or_ = and_;
    }
    if (or_)
    {
        return;
    }
    int kind = Kind(hash, nearCoverPushConstants, kinds);
    float4 here = Ground(Place(int(uint(nearCoverPushConstants.firstX) + uint(x_1)), int(uint(nearCoverPushConstants.firstZ) + uint(z_1)), inX, inZ, nearCoverPushConstants), nearCoverPushConstants, ground, densities);
    float lean = as_type<float>(kinds.kinds[int(uint(int(uint(kind) * uint(9))) + uint(5))]);
    float steep = spvFAdd(spvFMul(here.y, here.y), spvFMul(here.z, here.z));
    float up = 1.0 / sqrt(spvFAdd(1.0, spvFMul(spvFMul(steep, lean), lean)));
    uint _1196 = atomic_fetch_add_explicit((device atomic_uint*)&draws.draws[int(uint(int(uint(kind) * uint(5))) + uint(1))], 1u, memory_order_relaxed);
    int slot = int(uint(int(uint(int(uint(kind) * uint(nearCoverPushConstants.room))) + uint(int(_1196)))) * uint(8));
    things.things[slot] = atX;
    things.things[int(uint(slot) + uint(1))] = here.x;
    things.things[int(uint(slot) + uint(2))] = atZ;
    things.things[int(uint(slot) + uint(3))] = Scale(hash, kind, kinds);
    things.things[int(uint(slot) + uint(4))] = spvFMul(spvFMul(-here.y, lean), up);
    things.things[int(uint(slot) + uint(5))] = up;
    things.things[int(uint(slot) + uint(6))] = spvFMul(spvFMul(-here.z, lean), up);
    things.things[int(uint(slot) + uint(7))] = spvFMul(Unit(hash, 6u), 6.283185482025146484375);
}

static inline __attribute__((always_inline))
void Main(uint3 id, constant NearCoverPushConstants& nearCoverPushConstants, device groundBlock& ground, device densitiesBlock& densities, device kindsBlock& kinds, device cellsBlock& cells, device thingsBlock& things, device drawsBlock& draws)
{
    uint3 id_1 = id;
    int x = int(id_1.x);
    int z = int(id_1.y);
    if ((x >= nearCoverPushConstants.width) || (z >= nearCoverPushConstants.depth))
    {
        return;
    }
    if (nearCoverPushConstants.stage == 0)
    {
        if ((x == 0) && (z == 0))
        {
            int _1322 = int(uint(nearCoverPushConstants.kindCount) - uint(1));
            bool _1325 = 0 <= _1322;
            int kind = 0;
            int kind_limit = _1322;
            bool kind_more = _1325;
            for (; kind_more; kind_more = kind < kind_limit, kind = int(uint(kind) + uint(1)))
            {
                draws.draws[int(uint(kind) * uint(5))] = kinds.kinds[int(uint(int(uint(kind) * uint(9))) + uint(6))];
                draws.draws[int(uint(int(uint(kind) * uint(5))) + uint(1))] = 0u;
                draws.draws[int(uint(int(uint(kind) * uint(5))) + uint(2))] = kinds.kinds[int(uint(int(uint(kind) * uint(9))) + uint(7))];
                draws.draws[int(uint(int(uint(kind) * uint(5))) + uint(3))] = kinds.kinds[int(uint(int(uint(kind) * uint(9))) + uint(8))];
                draws.draws[int(uint(int(uint(kind) * uint(5))) + uint(4))] = 0u;
            }
        }
        Propose(x, z, nearCoverPushConstants, ground, densities, kinds, cells);
    }
    else
    {
        if (nearCoverPushConstants.stage == 1)
        {
            Settle(x, z, nearCoverPushConstants, cells);
        }
        else
        {
            Draw(x, z, nearCoverPushConstants, ground, densities, kinds, cells, things, draws);
        }
    }
}

kernel void main0(device spvDescriptorSetBuffer0& spvDescriptorSet0 [[buffer(0)]], constant NearCoverPushConstants& nearCoverPushConstants [[buffer(8)]], uint3 gl_GlobalInvocationID [[thread_position_in_grid]], uint3 spvDispatchBase [[grid_origin]])
{
    spvDispatchBase /= uint3(8, 8, 1);
    gl_GlobalInvocationID += spvDispatchBase * uint3(8, 8, 1);
    Main(gl_GlobalInvocationID, nearCoverPushConstants, (*spvDescriptorSet0.ground), (*spvDescriptorSet0.densities), (*spvDescriptorSet0.kinds), (*spvDescriptorSet0.cells), (*spvDescriptorSet0.things), (*spvDescriptorSet0.draws));
}

