// WaterErosion.comp: MSL 3.2, function main0, workgroup 8 x 8 x 1
#pragma clang diagnostic ignored "-Wmissing-prototypes"
#pragma clang diagnostic ignored "-Wmissing-braces"

#include <metal_stdlib>
#include <simd/simd.h>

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

struct WaterErosionPushConstants
{
    int width;
    int depth;
    int stage;
    int bedCount;
    float spacing;
    float seconds;
    float carrying;
    float pickup;
    float settling;
    float sedimentHardness;
    float debrisHardness;
    float force;
};

struct liftsBlock
{
    float lifts[1];
};

struct bedsBlock
{
    float beds[1];
};

struct keptBlock
{
    float kept[1];
};

struct stateBlock
{
    float state[1];
};

struct pipesBlock
{
    float pipes[1];
};

struct surfaceBlock
{
    float surface[1];
};

struct movedBlock
{
    float moved[1];
};

struct spvDescriptorSetBuffer0
{
    device liftsBlock* lifts [[id(0)]];
    device bedsBlock* beds [[id(1)]];
    device keptBlock* kept [[id(2)]];
    device stateBlock* state [[id(3)]];
    device pipesBlock* pipes [[id(4)]];
    device surfaceBlock* surface [[id(5)]];
    device movedBlock* moved [[id(6)]];
};

static inline __attribute__((always_inline))
void Level(int at, int count, device keptBlock& kept, device stateBlock& state, device surfaceBlock& surface)
{
    int at_1 = at;
    int count_1 = count;
    float ground = spvFAdd(spvFAdd(spvFSub(kept.kept[at_1], state.state[at_1]), state.state[int(uint(count_1) + uint(at_1))]), state.state[int(uint(int(uint(2) * uint(count_1))) + uint(at_1))]);
    surface.surface[at_1] = ground;
    surface.surface[int(uint(count_1) + uint(at_1))] = spvFAdd(ground, state.state[int(uint(int(uint(3) * uint(count_1))) + uint(at_1))]);
}

static inline __attribute__((always_inline))
int WayX(int way)
{
    int way_1 = way;
    return int(uint((33350 >> int(uint(way_1) * uint(2))) & 3) - uint(1));
}

static inline __attribute__((always_inline))
int WayZ(int way)
{
    int way_1 = way;
    return int(uint((2585 >> int(uint(way_1) * uint(2))) & 3) - uint(1));
}

static inline __attribute__((always_inline))
int Held(int x, int z, constant WaterErosionPushConstants& waterErosionPushConstants)
{
    int x_1 = x;
    int z_1 = z;
    return int(uint(int(uint(clamp(z_1, 0, int(uint(waterErosionPushConstants.depth) - uint(1)))) * uint(waterErosionPushConstants.width))) + uint(clamp(x_1, 0, int(uint(waterErosionPushConstants.width) - uint(1)))));
}

static inline __attribute__((always_inline))
bool IsInside(int x, int z, constant WaterErosionPushConstants& waterErosionPushConstants)
{
    int x_1 = x;
    int z_1 = z;
    return (((x_1 >= 0) && (z_1 >= 0)) && (x_1 < waterErosionPushConstants.width)) && (z_1 < waterErosionPushConstants.depth);
}

static inline __attribute__((always_inline))
float Near(int way)
{
    int way_1 = way;
    if (way_1 < 4)
    {
        return 1.0;
    }
    return 0.707106769084930419921875;
}

static inline __attribute__((always_inline))
void Run(int x, int z, int at, int count, constant WaterErosionPushConstants& waterErosionPushConstants, device stateBlock& state, device pipesBlock& pipes, device surfaceBlock& surface)
{
    int x_1 = x;
    int z_1 = z;
    int at_1 = at;
    int count_1 = count;
    float one = spvFMul(waterErosionPushConstants.spacing, waterErosionPushConstants.spacing);
    float most = one / spvFMul(9.0, waterErosionPushConstants.seconds);
    float own = surface.surface[int(uint(count_1) + uint(at_1))];
    float water = state.state[int(uint(int(uint(3) * uint(count_1))) + uint(at_1))];
    float push = spvFMul(fast::min(water, 2.0), spvFMul(spvFMul(waterErosionPushConstants.seconds, 9.81000041961669921875), 0.4142135679721832275390625));
    float slowed = 1.0 / spvFAdd(1.0, spvFMul(0.300000011920928955078125, waterErosionPushConstants.seconds) / sqrt(fast::max(water, 9.9999999747524270787835121154785e-07)));
    spvUnsafeArray<float, 8> _308 = spvUnsafeArray<float, 8>({ 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0 });
    spvUnsafeArray<float, 8> held = _308;
    float total = 0.0;
    int way_limit = 7;
    for (int way = 0; way <= way_limit; way = int(uint(way) + uint(1)))
    {
        int nearX = int(uint(x_1) + uint(WayX(way)));
        int nearZ = int(uint(z_1) + uint(WayZ(way)));
        int near = Held(nearX, nearZ, waterErosionPushConstants);
        float level0 = surface.surface[near];
        if (IsInside(nearX, nearZ, waterErosionPushConstants))
        {
            level0 = surface.surface[int(uint(count_1) + uint(near))];
        }
        float fall = spvFSub(own, level0);
        float running = spvFMul(spvFAdd(pipes.pipes[int(uint(int(uint(way) * uint(count_1))) + uint(at_1))], spvFMul(spvFMul(push, fall), Near(way))), slowed);
        held[way] = fast::max(fast::min(running, spvFMul(fall, most)), 0.0);
        total = spvFAdd(total, held[way]);
    }
    float share = fast::min(spvFMul(water, one / waterErosionPushConstants.seconds) / fast::max(total, 9.9999999600419720025001879548654e-13), 1.0);
    int way_1_limit = 7;
    for (int way_1 = 0; way_1 <= way_1_limit; way_1 = int(uint(way_1) + uint(1)))
    {
        pipes.pipes[int(uint(int(uint(way_1) * uint(count_1))) + uint(at_1))] = spvFMul(held[way_1], share);
    }
}

static inline __attribute__((always_inline))
float Thickness(int at, int count, device stateBlock& state)
{
    int at_1 = at;
    int count_1 = count;
    float water = state.state[int(uint(int(uint(3) * uint(count_1))) + uint(at_1))];
    if (water > 9.999999717180685365747194737196e-10)
    {
        return state.state[int(uint(int(uint(4) * uint(count_1))) + uint(at_1))] / water;
    }
    return 0.0;
}

static inline __attribute__((always_inline))
int Back(int way)
{
    int way_1 = way;
    return (way_1 & 4) | (int(uint(way_1) + uint(2)) & 3);
}

static inline __attribute__((always_inline))
void Carry(int x, int z, int at, int count, constant WaterErosionPushConstants& waterErosionPushConstants, device keptBlock& kept, device stateBlock& state, device pipesBlock& pipes, device movedBlock& moved)
{
    int x_1 = x;
    int z_1 = z;
    int at_1 = at;
    int count_1 = count;
    float share = waterErosionPushConstants.seconds / spvFMul(waterErosionPushConstants.spacing, waterErosionPushConstants.spacing);
    float own = Thickness(at_1, count_1, state);
    float water = 0.0;
    float load = 0.0;
    float east = 0.0;
    float south = 0.0;
    int way_limit = 7;
    for (int way = 0; way <= way_limit; way = int(uint(way) + uint(1)))
    {
        int dx = WayX(way);
        int dz = WayZ(way);
        float away = pipes.pipes[int(uint(int(uint(way) * uint(count_1))) + uint(at_1))];
        float near = 0.0;
        float thick = 0.0;
        if (IsInside(int(uint(x_1) + uint(dx)), int(uint(z_1) + uint(dz)), waterErosionPushConstants))
        {
            int there = int(uint(int(uint(int(uint(int(uint(z_1) + uint(dz))) * uint(waterErosionPushConstants.width))) + uint(x_1))) + uint(dx));
            near = pipes.pipes[int(uint(int(uint(Back(way)) * uint(count_1))) + uint(there))];
            thick = Thickness(there, count_1, state);
        }
        water = spvFSub(spvFAdd(water, near), away);
        load = spvFSub(spvFAdd(load, spvFMul(near, thick)), spvFMul(away, own));
        float net = spvFMul(spvFSub(away, near), Near(way));
        east = spvFAdd(east, spvFMul(net, float(dx)));
        south = spvFAdd(south, spvFMul(net, float(dz)));
    }
    moved.moved[at_1] = fast::max(spvFAdd(spvFAdd(state.state[int(uint(int(uint(3) * uint(count_1))) + uint(at_1))], spvFMul(water, share)), spvFMul(kept.kept[int(uint(int(uint(2) * uint(count_1))) + uint(at_1))], waterErosionPushConstants.seconds)), 0.0);
    moved.moved[int(uint(count_1) + uint(at_1))] = fast::max(spvFAdd(state.state[int(uint(int(uint(4) * uint(count_1))) + uint(at_1))], spvFMul(load, share)), 0.0);
    moved.moved[int(uint(int(uint(2) * uint(count_1))) + uint(at_1))] = spvFMul(sqrt(spvFAdd(spvFMul(east, east), spvFMul(south, south))), 0.5 / spvFMul(spvFMul(2.0, 0.4142135679721832275390625), waterErosionPushConstants.spacing));
}

static inline __attribute__((always_inline))
void Wear(int x, int z, int at, int count, constant WaterErosionPushConstants& waterErosionPushConstants, device keptBlock& kept, device stateBlock& state, device pipesBlock& pipes, device surfaceBlock& surface, device movedBlock& moved)
{
    int x_1 = x;
    int z_1 = z;
    int at_1 = at;
    int count_1 = count;
    float own = surface.surface[at_1];
    float level0 = surface.surface[int(uint(count_1) + uint(at_1))];
    float steep = 0.0;
    float falling = 0.0;
    float lowest = own;
    float highest = own;
    float left = 0.0;
    int way_limit = 7;
    for (int way = 0; way <= way_limit; way = int(uint(way) + uint(1)))
    {
        int nearX = int(uint(x_1) + uint(WayX(way)));
        int nearZ = int(uint(z_1) + uint(WayZ(way)));
        int there = Held(nearX, nearZ, waterErosionPushConstants);
        float near = surface.surface[there];
        float wet = near;
        if (IsInside(nearX, nearZ, waterErosionPushConstants))
        {
            wet = surface.surface[int(uint(count_1) + uint(there))];
        }
        else
        {
            left = spvFAdd(left, pipes.pipes[int(uint(int(uint(way) * uint(count_1))) + uint(at_1))]);
        }
        steep = fast::max(steep, spvFMul(spvFSub(own, near), Near(way) / waterErosionPushConstants.spacing));
        falling = fast::max(falling, spvFMul(spvFSub(level0, wet), Near(way) / waterErosionPushConstants.spacing));
        lowest = fast::min(lowest, near);
        highest = fast::max(highest, near);
    }
    float open = kept.kept[int(uint(int(uint(5) * uint(count_1))) + uint(at_1))];
    state.state[int(uint(int(uint(5) * uint(count_1))) + uint(at_1))] = spvFAdd(spvFAdd(state.state[int(uint(int(uint(5) * uint(count_1))) + uint(at_1))], spvFMul(spvFMul(left, Thickness(at_1, count_1, state)), waterErosionPushConstants.seconds / spvFMul(waterErosionPushConstants.spacing, waterErosionPushConstants.spacing))), spvFMul(moved.moved[int(uint(count_1) + uint(at_1))], spvFSub(1.0, open)));
    float water = spvFMul(moved.moved[at_1], open);
    float load = spvFMul(moved.moved[int(uint(count_1) + uint(at_1))], open);
    float running = moved.moved[int(uint(int(uint(2) * uint(count_1))) + uint(at_1))];
    float strength = kept.kept[int(uint(int(uint(4) * uint(count_1))) + uint(at_1))];
    float gathered = spvFMul(sqrt(running), fast::min(sqrt(spvFMul(running, 1.0 / 0.02999999932944774627685546875)), 1.0));
    float room = spvFMul(spvFMul(spvFMul(fast::min(fast::min(steep, falling), 1.0), gathered), strength), spvFMul(spvFMul(waterErosionPushConstants.carrying, 100.0), waterErosionPushConstants.force));
    float want = spvFMul(fast::max(spvFSub(room, load), 0.0), waterErosionPushConstants.pickup);
    float deep = fast::min(spvFMul(spvFSub(own, lowest), 0.4000000059604644775390625), spvFMul(water, 5.0));
    float sediment = state.state[int(uint(count_1) + uint(at_1))];
    float debris = state.state[int(uint(int(uint(2) * uint(count_1))) + uint(at_1))];
    float fromSediment = fast::min(fast::min(fast::min(want / waterErosionPushConstants.sedimentHardness, sediment), deep), room);
    float rest = fast::max(spvFSub(want, spvFMul(fromSediment, waterErosionPushConstants.sedimentHardness)), 0.0);
    float fromDebris = fast::min(fast::min(fast::min(rest / waterErosionPushConstants.debrisHardness, debris), spvFSub(deep, fromSediment)), fast::max(spvFSub(spvFSub(room, load), fromSediment), 0.0));
    float last = fast::max(spvFSub(rest, spvFMul(fromDebris, waterErosionPushConstants.debrisHardness)), 0.0);
    float fromRock = fast::min(fast::min(spvFMul(last, kept.kept[int(uint(count_1) + uint(at_1))]), spvFSub(spvFSub(deep, fromSediment), fromDebris)), fast::max(spvFSub(spvFSub(spvFSub(room, load), fromSediment), fromDebris), 0.0));
    float dropped = fast::min(fast::min(spvFMul(fast::max(spvFSub(load, room), 0.0), waterErosionPushConstants.settling), spvFAdd(spvFSub(highest, own), spvFMul(0.00999999977648258209228515625, waterErosionPushConstants.spacing))), spvFMul(water, 0.0500000007450580596923828125));
    state.state[at_1] = spvFAdd(state.state[at_1], fromRock);
    state.state[int(uint(count_1) + uint(at_1))] = spvFAdd(spvFSub(sediment, fromSediment), dropped);
    state.state[int(uint(int(uint(2) * uint(count_1))) + uint(at_1))] = spvFSub(debris, fromDebris);
    state.state[int(uint(int(uint(3) * uint(count_1))) + uint(at_1))] = water;
    state.state[int(uint(int(uint(4) * uint(count_1))) + uint(at_1))] = spvFSub(spvFAdd(spvFAdd(spvFAdd(load, fromSediment), fromDebris), fromRock), dropped);
}

static inline __attribute__((always_inline))
float Far(int way)
{
    int way_1 = way;
    if (way_1 < 4)
    {
        return 1.0;
    }
    return 1.41421353816986083984375;
}

static inline __attribute__((always_inline))
void Leave(int x, int z, int at, int count, constant WaterErosionPushConstants& waterErosionPushConstants, device keptBlock& kept, device stateBlock& state, device surfaceBlock& surface, device movedBlock& moved)
{
    int x_1 = x;
    int z_1 = z;
    int at_1 = at;
    int count_1 = count;
    float own = surface.surface[at_1];
    float bank = kept.kept[int(uint(int(uint(3) * uint(count_1))) + uint(at_1))];
    float total = 0.0;
    int way_limit = 7;
    for (int way = 0; way <= way_limit; way = int(uint(way) + uint(1)))
    {
        int nearX = int(uint(x_1) + uint(WayX(way)));
        int nearZ = int(uint(z_1) + uint(WayZ(way)));
        if (IsInside(nearX, nearZ, waterErosionPushConstants))
        {
            int there = int(uint(int(uint(nearZ) * uint(waterErosionPushConstants.width))) + uint(nearX));
            total = spvFAdd(total, spvFMul(fast::max(spvFSub(spvFSub(own, surface.surface[there]), spvFMul(bank, Far(way))), 0.0), kept.kept[int(uint(int(uint(5) * uint(count_1))) + uint(there))]));
        }
    }
    float gone = spvFMul(spvFMul(total, 0.0625), fast::min(kept.kept[int(uint(int(uint(4) * uint(count_1))) + uint(at_1))], 1.0));
    moved.moved[at_1] = gone;
    moved.moved[int(uint(count_1) + uint(at_1))] = fast::min(state.state[int(uint(count_1) + uint(at_1))] / fast::max(gone, 9.9999999600419720025001879548654e-13), 1.0);
}

static inline __attribute__((always_inline))
void Slide(int x, int z, int at, int count, constant WaterErosionPushConstants& waterErosionPushConstants, device keptBlock& kept, device stateBlock& state, device surfaceBlock& surface, device movedBlock& moved)
{
    int x_1 = x;
    int z_1 = z;
    int at_1 = at;
    int count_1 = count;
    float own = surface.surface[at_1];
    float open = kept.kept[int(uint(int(uint(5) * uint(count_1))) + uint(at_1))];
    float fine = 0.0;
    float coarse = 0.0;
    int way_limit = 7;
    for (int way = 0; way <= way_limit; way = int(uint(way) + uint(1)))
    {
        int nearX = int(uint(x_1) + uint(WayX(way)));
        int nearZ = int(uint(z_1) + uint(WayZ(way)));
        if (IsInside(nearX, nearZ, waterErosionPushConstants))
        {
            int there = int(uint(int(uint(nearZ) * uint(waterErosionPushConstants.width))) + uint(nearX));
            float coming = spvFMul(spvFMul(spvFMul(fast::max(spvFSub(spvFSub(surface.surface[there], own), spvFMul(kept.kept[int(uint(int(uint(3) * uint(count_1))) + uint(there))], Far(way))), 0.0), open), 0.0625), fast::min(kept.kept[int(uint(int(uint(4) * uint(count_1))) + uint(there))], 1.0));
            float part = moved.moved[int(uint(count_1) + uint(there))];
            fine = spvFAdd(fine, spvFMul(coming, part));
            coarse = spvFAdd(coarse, spvFMul(coming, spvFSub(1.0, part)));
        }
    }
    float gone = moved.moved[at_1];
    float part_1 = moved.moved[int(uint(count_1) + uint(at_1))];
    float debris = state.state[int(uint(int(uint(2) * uint(count_1))) + uint(at_1))];
    float loose = spvFMul(gone, spvFSub(1.0, part_1));
    float fromDebris = fast::min(loose, debris);
    state.state[at_1] = spvFAdd(state.state[at_1], spvFSub(loose, fromDebris));
    state.state[int(uint(count_1) + uint(at_1))] = fast::max(spvFAdd(spvFSub(state.state[int(uint(count_1) + uint(at_1))], spvFMul(gone, part_1)), fine), 0.0);
    state.state[int(uint(int(uint(2) * uint(count_1))) + uint(at_1))] = spvFAdd(spvFSub(debris, fromDebris), coarse);
}

static inline __attribute__((always_inline))
float RockHeight(int x, int z, constant WaterErosionPushConstants& waterErosionPushConstants, device keptBlock& kept, device stateBlock& state)
{
    int x_1 = x;
    int z_1 = z;
    int at = int(uint(int(uint(clamp(z_1, 0, int(uint(waterErosionPushConstants.depth) - uint(1)))) * uint(waterErosionPushConstants.width))) + uint(clamp(x_1, 0, int(uint(waterErosionPushConstants.width) - uint(1)))));
    return spvFSub(kept.kept[at], state.state[at]);
}

static inline __attribute__((always_inline))
void Harden(int x, int z, int at, int count, constant WaterErosionPushConstants& waterErosionPushConstants, device liftsBlock& lifts, device bedsBlock& beds, device keptBlock& kept, device stateBlock& state)
{
    int x_1 = x;
    int z_1 = z;
    int at_1 = at;
    int count_1 = count;
    float side = ((x_1 == 0) || (x_1 == int(uint(waterErosionPushConstants.width) - uint(1)))) ? 0.5 : 0.25;
    float end = ((z_1 == 0) || (z_1 == int(uint(waterErosionPushConstants.depth) - uint(1)))) ? 0.5 : 0.25;
    float reach = spvFAdd(spvFMul(abs(spvFSub(RockHeight(int(uint(x_1) + uint(1)), z_1, waterErosionPushConstants, kept, state), RockHeight(int(uint(x_1) - uint(1)), z_1, waterErosionPushConstants, kept, state))), side), spvFMul(abs(spvFSub(RockHeight(x_1, int(uint(z_1) + uint(1)), waterErosionPushConstants, kept, state), RockHeight(x_1, int(uint(z_1) - uint(1)), waterErosionPushConstants, kept, state))), end));
    float low = spvFSub(spvFSub(spvFSub(kept.kept[at_1], state.state[at_1]), lifts.lifts[at_1]), reach);
    float whole = beds.beds[waterErosionPushConstants.bedCount];
    float from = spvFSub(low, spvFMul(floor(low / whole), whole));
    int bed = int(uint(waterErosionPushConstants.bedCount) - uint(1));
    int _1716 = int(uint(waterErosionPushConstants.bedCount) - uint(1));
    bool _1719 = 1 <= _1716;
    int each = 1;
    int each_limit = _1716;
    bool each_more = _1719;
    for (; each_more; each_more = each < each_limit, each = int(uint(each) + uint(1)))
    {
        if (from < beds.beds[each])
        {
            bed = int(uint(each) - uint(1));
            break;
        }
    }
    float _all = fast::min(spvFMul(reach, 2.0), whole);
    float left = _all;
    float part = fast::min(spvFSub(beds.beds[int(uint(bed) + uint(1))], from), left);
    if (part >= left)
    {
        kept.kept[int(uint(count_1) + uint(at_1))] = lifts.lifts[int(uint(count_1) + uint(at_1))] / beds.beds[int(uint(int(uint(waterErosionPushConstants.bedCount) + uint(1))) + uint(bed))];
        return;
    }
    float sum = 0.0;
    bool _1800 = 0 <= waterErosionPushConstants.bedCount;
    int each_1 = 0;
    int each_1_limit = waterErosionPushConstants.bedCount;
    bool each_1_more = _1800;
    for (; each_1_more; each_1_more = each_1 < each_1_limit, each_1 = int(uint(each_1) + uint(1)))
    {
        sum = spvFAdd(sum, spvFMul(fast::max(part, 0.0), log(beds.beds[int(uint(int(uint(waterErosionPushConstants.bedCount) + uint(1))) + uint(bed))])));
        left = spvFSub(left, part);
        if (left <= 0.0)
        {
            break;
        }
        bed = (int(uint(bed) + uint(1)) == waterErosionPushConstants.bedCount) ? 0 : int(uint(bed) + uint(1));
        part = fast::min(spvFSub(beds.beds[int(uint(bed) + uint(1))], beds.beds[bed]), left);
    }
    kept.kept[int(uint(count_1) + uint(at_1))] = spvFMul(lifts.lifts[int(uint(count_1) + uint(at_1))], exp((-sum) / _all));
}

static inline __attribute__((always_inline))
void Main(uint3 id, constant WaterErosionPushConstants& waterErosionPushConstants, device liftsBlock& lifts, device bedsBlock& beds, device keptBlock& kept, device stateBlock& state, device pipesBlock& pipes, device surfaceBlock& surface, device movedBlock& moved)
{
    uint3 id_1 = id;
    int x = int(id_1.x);
    int z = int(id_1.y);
    if ((x >= waterErosionPushConstants.width) || (z >= waterErosionPushConstants.depth))
    {
        return;
    }
    int at = int(uint(int(uint(z) * uint(waterErosionPushConstants.width))) + uint(x));
    int count = int(uint(waterErosionPushConstants.width) * uint(waterErosionPushConstants.depth));
    switch (waterErosionPushConstants.stage)
    {
        case 0:
        {
            Level(at, count, kept, state, surface);
            break;
        }
        case 1:
        {
            Run(x, z, at, count, waterErosionPushConstants, state, pipes, surface);
            break;
        }
        case 2:
        {
            Carry(x, z, at, count, waterErosionPushConstants, kept, state, pipes, moved);
            break;
        }
        case 3:
        {
            Wear(x, z, at, count, waterErosionPushConstants, kept, state, pipes, surface, moved);
            break;
        }
        case 4:
        {
            Leave(x, z, at, count, waterErosionPushConstants, kept, state, surface, moved);
            break;
        }
        case 5:
        {
            Slide(x, z, at, count, waterErosionPushConstants, kept, state, surface, moved);
            break;
        }
        default:
        {
            Harden(x, z, at, count, waterErosionPushConstants, lifts, beds, kept, state);
            break;
        }
    }
}

kernel void main0(device spvDescriptorSetBuffer0& spvDescriptorSet0 [[buffer(0)]], constant WaterErosionPushConstants& waterErosionPushConstants [[buffer(8)]], uint3 gl_GlobalInvocationID [[thread_position_in_grid]], uint3 spvDispatchBase [[grid_origin]])
{
    spvDispatchBase /= uint3(8, 8, 1);
    gl_GlobalInvocationID += spvDispatchBase * uint3(8, 8, 1);
    Main(gl_GlobalInvocationID, waterErosionPushConstants, (*spvDescriptorSet0.lifts), (*spvDescriptorSet0.beds), (*spvDescriptorSet0.kept), (*spvDescriptorSet0.state), (*spvDescriptorSet0.pipes), (*spvDescriptorSet0.surface), (*spvDescriptorSet0.moved));
}

