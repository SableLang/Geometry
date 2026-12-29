// BakeRays.comp: MSL 3.2, function main0, workgroup 8 x 8 x 1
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

struct BakeRaysPushConstants
{
    int stage;
    int begin;
    int count;
    int directions;
    int samples;
    int falloff;
    int facing;
    int backs;
    int flags;
    float bias0;
    float minimum;
    float reach;
    float across;
    float ground;
    int wide;
    int high;
    float lowX;
    float lowY;
    float lowZ;
    float cellX;
    float cellY;
    float cellZ;
    float needed;
};

struct treesBlock
{
    int trees[1];
};

struct waysBlock
{
    float ways[1];
};

struct askedBlock
{
    float asked[1];
};

struct answersBlock
{
    float answers[1];
};

struct spvDescriptorSetBuffer0
{
    device treesBlock* trees [[id(0)]];
    device waysBlock* ways [[id(1)]];
    device askedBlock* asked [[id(2)]];
    device answersBlock* answers [[id(3)]];
};

static inline __attribute__((always_inline))
float Inverse(float d)
{
    float d_1 = d;
    if (abs(d_1) <= 1.0000000031710768509710513471353e-30)
    {
        return 1000000015047466219876688855040.0;
    }
    return 1.0 / d_1;
}

static inline __attribute__((always_inline))
float Upper(float origin, float d)
{
    float origin_1 = origin;
    float d_1 = d;
    if (abs(d_1) <= 1.0000000031710768509710513471353e-30)
    {
        return origin_1 - fast::max(abs(origin_1) * 2.0000000233721948461607098579407e-07, 1.0000000031710768509710513471353e-28);
    }
    return origin_1;
}

static inline __attribute__((always_inline))
float Strike(int block, int slot, float3 origin, float3 way, float limit, int side, device treesBlock& trees)
{
    int block_1 = block;
    int slot_1 = slot;
    float3 origin_1 = origin;
    float3 way_1 = way;
    float limit_1 = limit;
    int side_1 = side;
    int at = int(uint(block_1) + uint(slot_1));
    if (trees.trees[int(uint(at) + uint(36))] < 0)
    {
        return -1.0;
    }
    float3 a = float3(as_type<float>(trees.trees[at]), as_type<float>(trees.trees[int(uint(at) + uint(4))]), as_type<float>(trees.trees[int(uint(at) + uint(8))]));
    float3 one = float3(as_type<float>(trees.trees[int(uint(at) + uint(12))]), as_type<float>(trees.trees[int(uint(at) + uint(16))]), as_type<float>(trees.trees[int(uint(at) + uint(20))]));
    float3 two = float3(as_type<float>(trees.trees[int(uint(at) + uint(24))]), as_type<float>(trees.trees[int(uint(at) + uint(28))]), as_type<float>(trees.trees[int(uint(at) + uint(32))]));
    float3 sideways = cross(way_1, two);
    float determinant = dot(one, sideways);
    if (abs(determinant) <= ((9.9999999747524270787835121154785e-07 * length(one)) * length(sideways)))
    {
        return -1.0;
    }
    if (((side_1 == 1) && (determinant < 0.0)) || ((side_1 == 2) && (determinant > 0.0)))
    {
        return -1.0;
    }
    float _inverse = 1.0 / determinant;
    float3 off = origin_1 - a;
    float u = dot(off, sideways) * _inverse;
    if ((u < (-9.9999997473787516355514526367188e-06)) || (u > 1.000010013580322265625))
    {
        return -1.0;
    }
    float3 along = cross(off, one);
    float v = dot(way_1, along) * _inverse;
    if ((v < (-9.9999997473787516355514526367188e-06)) || ((u + v) > 1.000010013580322265625))
    {
        return -1.0;
    }
    float _distance = dot(two, along) * _inverse;
    if ((!((_distance > 0.0) && (_distance < limit_1))) || ((_distance * length(way_1)) <= (9.9999999747524270787835121154785e-07 * length(one))))
    {
        return -1.0;
    }
    return _distance;
}

static inline __attribute__((always_inline))
float4 Four(int at, device treesBlock& trees)
{
    int at_1 = at;
    return float4(as_type<float>(trees.trees[at_1]), as_type<float>(trees.trees[int(uint(at_1) + uint(1))]), as_type<float>(trees.trees[int(uint(at_1) + uint(2))]), as_type<float>(trees.trees[int(uint(at_1) + uint(3))]));
}

static inline __attribute__((always_inline))
float Cast(int tree, float3 origin, float3 way, int side, bool isAny, device treesBlock& trees)
{
    int tree_1 = tree;
    float3 origin_1 = origin;
    float3 way_1 = way;
    int side_1 = side;
    bool isAny_1 = isAny;
    int nodes = trees.trees[int(uint(tree_1) * uint(2))];
    int blocks = trees.trees[int(uint(int(uint(tree_1) * uint(2))) + uint(1))];
    if (nodes < 0)
    {
        return 2.0;
    }
    float3 _inverse = float3(Inverse(way_1.x), Inverse(way_1.y), Inverse(way_1.z));
    float3 upper = float3(Upper(origin_1.x, way_1.x), Upper(origin_1.y, way_1.y), Upper(origin_1.z, way_1.z));
    spvUnsafeArray<int, 64> child;
    child[0] = 0;
    spvUnsafeArray<float, 64> entry;
    entry[0] = 0.0;
    int depth = 1;
    float nearest = 1.0;
    float found = 2.0;
    while (depth > 0)
    {
        depth = int(uint(depth) - uint(1));
        int now = child[depth];
        if (entry[depth] > nearest)
        {
            continue;
        }
        if (now < 0)
        {
            int block = int(uint(blocks) + uint(int(uint(~now) * uint(40))));
            int slot_limit = 3;
            for (int slot = 0; slot <= slot_limit; slot = int(uint(slot) + uint(1)))
            {
                float _distance = Strike(block, slot, origin_1, way_1, nearest, side_1, trees);
                if (_distance > 0.0)
                {
                    if (isAny_1)
                    {
                        return _distance;
                    }
                    nearest = _distance;
                    found = _distance;
                    int at = int(uint(block) + uint(slot));
                    float3 one = float3(as_type<float>(trees.trees[int(uint(at) + uint(12))]), as_type<float>(trees.trees[int(uint(at) + uint(16))]), as_type<float>(trees.trees[int(uint(at) + uint(20))]));
                    float3 two = float3(as_type<float>(trees.trees[int(uint(at) + uint(24))]), as_type<float>(trees.trees[int(uint(at) + uint(28))]), as_type<float>(trees.trees[int(uint(at) + uint(32))]));
                    if (dot(one, cross(way_1, two)) < 0.0)
                    {
                        found = -_distance;
                    }
                }
            }
            continue;
        }
        int node = int(uint(nodes) + uint(int(uint(now) * uint(28))));
        float4 lowX = (Four(node, trees) - float4(origin_1.x)) * float4(_inverse.x);
        float4 highX = (Four(int(uint(node) + uint(12)), trees) - float4(upper.x)) * float4(_inverse.x);
        float4 lowY = (Four(int(uint(node) + uint(4)), trees) - float4(origin_1.y)) * float4(_inverse.y);
        float4 highY = (Four(int(uint(node) + uint(16)), trees) - float4(upper.y)) * float4(_inverse.y);
        float4 lowZ = (Four(int(uint(node) + uint(8)), trees) - float4(origin_1.z)) * float4(_inverse.z);
        float4 highZ = (Four(int(uint(node) + uint(20)), trees) - float4(upper.z)) * float4(_inverse.z);
        float4 near = fast::max(fast::max(fast::max(fast::min(lowX, highX), fast::min(lowY, highY)), fast::min(lowZ, highZ)), float4(0.0));
        float4 far = fast::min(fast::min(fast::max(lowX, highX), fast::max(lowY, highY)), fast::max(lowZ, highZ));
        int from = depth;
        int slot_1_limit = 3;
        for (int slot_1 = 0; slot_1 <= slot_1_limit; slot_1 = int(uint(slot_1) + uint(1)))
        {
            int next = trees.trees[int(uint(int(uint(node) + uint(24))) + uint(slot_1))];
            float enter = near[slot_1];
            bool and_ = next != 2147483647;
            if (and_)
            {
                and_ = enter <= far[slot_1];
            }
            if (and_ && (enter <= nearest))
            {
                int at_1 = depth;
                depth = int(uint(depth) + uint(1));
                for (;;)
                {
                    bool and_1 = at_1 > from;
                    if (and_1)
                    {
                        and_1 = entry[int(uint(at_1) - uint(1))] < enter;
                    }
                    if (and_1)
                    {
                        entry[at_1] = entry[int(uint(at_1) - uint(1))];
                        child[at_1] = child[int(uint(at_1) - uint(1))];
                        at_1 = int(uint(at_1) - uint(1));
                        continue;
                    }
                    else
                    {
                        break;
                    }
                }
                entry[at_1] = enter;
                child[at_1] = next;
            }
        }
    }
    return found;
}

static inline __attribute__((always_inline))
float Blocked(int tree, float3 origin, float3 way, constant BakeRaysPushConstants& bakeRaysPushConstants, device treesBlock& trees)
{
    int tree_1 = tree;
    float3 origin_1 = origin;
    float3 way_1 = way;
    float span = bakeRaysPushConstants.reach - bakeRaysPushConstants.minimum;
    if (span <= 0.0)
    {
        return 0.0;
    }
    float hit = abs(Cast(tree_1, origin_1 + (way_1 * float3(bakeRaysPushConstants.minimum)), way_1 * float3(span), bakeRaysPushConstants.facing, bakeRaysPushConstants.falloff == 0, trees));
    float _distance = -1.0;
    if (hit < 1.0)
    {
        if (bakeRaysPushConstants.falloff == 0)
        {
            return 1.0;
        }
        _distance = bakeRaysPushConstants.minimum + (hit * span);
    }
    if ((((bakeRaysPushConstants.flags & 2) != 0) && (way_1.y < 0.0)) && (origin_1.y > bakeRaysPushConstants.ground))
    {
        float down = (origin_1.y - bakeRaysPushConstants.ground) / (-way_1.y);
        if (((down >= bakeRaysPushConstants.minimum) && (down < bakeRaysPushConstants.reach)) && ((_distance < 0.0) || (down < _distance)))
        {
            _distance = down;
        }
    }
    if (_distance < 0.0)
    {
        return 0.0;
    }
    float near = 1.0 - fast::clamp(_distance / bakeRaysPushConstants.reach, 0.0, 1.0);
    if (bakeRaysPushConstants.falloff == 1)
    {
        return near;
    }
    if (bakeRaysPushConstants.falloff == 2)
    {
        return (near * near) * (3.0 - (2.0 * near));
    }
    return 1.0;
}

static inline __attribute__((always_inline))
void Hemisphere(int number, constant BakeRaysPushConstants& bakeRaysPushConstants, device treesBlock& trees, device waysBlock& ways, device askedBlock& asked, device answersBlock& answers)
{
    int number_1 = number;
    int at = int(uint(number_1) * uint(10));
    float3 point = float3(asked.asked[at], asked.asked[int(uint(at) + uint(1))], asked.asked[int(uint(at) + uint(2))]);
    float3 normal = float3(asked.asked[int(uint(at) + uint(3))], asked.asked[int(uint(at) + uint(4))], asked.asked[int(uint(at) + uint(5))]);
    int tree = int(asked.asked[int(uint(at) + uint(9))]);
    float _sign = 1.0;
    if (as_type<int>(asked.asked[int(uint(at) + uint(5))]) < 0)
    {
        _sign = -1.0;
    }
    float a = (-1.0) / (_sign + normal.z);
    float b = (normal.x * normal.y) * a;
    float3 one = float3(1.0 + (((_sign * normal.x) * normal.x) * a), _sign * b, (-_sign) * normal.x);
    float3 two = float3(b, _sign + ((normal.y * normal.y) * a), -normal.y);
    float3 x = (one * float3(asked.asked[int(uint(at) + uint(6))])) + (two * float3(asked.asked[int(uint(at) + uint(7))]));
    float3 y = (two * float3(asked.asked[int(uint(at) + uint(6))])) - (one * float3(asked.asked[int(uint(at) + uint(7))]));
    float3 open = float3(0.0);
    float clear = 0.0;
    float enclosed = 0.0;
    int way = int(asked.asked[int(uint(at) + uint(8))]);
    while (way < bakeRaysPushConstants.directions)
    {
        float3 local = float3(ways.ways[int(uint(way) * uint(4))], ways.ways[int(uint(int(uint(way) * uint(4))) + uint(1))], ways.ways[int(uint(int(uint(way) * uint(4))) + uint(2))]);
        float3 direction = ((x * float3(local.x)) + (y * float3(local.y))) + (normal * float3(local.z));
        float part = 1.0 - Blocked(tree, point + (normal * float3(bakeRaysPushConstants.bias0)), direction, bakeRaysPushConstants, trees);
        clear += part;
        open += (direction * float3(part));
        if (((bakeRaysPushConstants.flags & 1) != 0) && (bakeRaysPushConstants.reach > 0.0))
        {
            float3 inward = direction - (normal * float3(2.0 * local.z));
            float3 origin = point - (normal * float3(bakeRaysPushConstants.bias0));
            float hit = abs(Cast(tree, origin, inward * float3(bakeRaysPushConstants.reach), bakeRaysPushConstants.backs, false, trees));
            if (hit < 1.0)
            {
                enclosed += hit;
            }
            else
            {
                bool and_ = bakeRaysPushConstants.across > bakeRaysPushConstants.reach;
                if (and_)
                {
                    and_ = abs(Cast(tree, origin, inward * float3(bakeRaysPushConstants.across), bakeRaysPushConstants.backs, true, trees)) < 1.0;
                }
                if (and_)
                {
                    enclosed += 1.0;
                }
            }
        }
        way = int(uint(way) + uint(bakeRaysPushConstants.samples));
    }
    int to = int(uint(number_1) * uint(5));
    answers.answers[to] = open.x;
    answers.answers[int(uint(to) + uint(1))] = open.y;
    answers.answers[int(uint(to) + uint(2))] = open.z;
    answers.answers[int(uint(to) + uint(3))] = clear;
    answers.answers[int(uint(to) + uint(4))] = enclosed;
}

static inline __attribute__((always_inline))
float3 OnTriangle(float3 p, float3 a, float3 ab, float3 ac)
{
    float3 p_1 = p;
    float3 a_1 = a;
    float3 ab_1 = ab;
    float3 ac_1 = ac;
    float3 ap = p_1 - a_1;
    float d1 = dot(ab_1, ap);
    float d2 = dot(ac_1, ap);
    if ((d1 <= 0.0) && (d2 <= 0.0))
    {
        return a_1;
    }
    float3 bp = ap - ab_1;
    float d3 = dot(ab_1, bp);
    float d4 = dot(ac_1, bp);
    if ((d3 >= 0.0) && (d4 <= d3))
    {
        return a_1 + ab_1;
    }
    float vc = (d1 * d4) - (d3 * d2);
    if (((vc <= 0.0) && (d1 >= 0.0)) && (d3 <= 0.0))
    {
        return a_1 + (ab_1 * float3(d1 / (d1 - d3)));
    }
    float3 cp = ap - ac_1;
    float d5 = dot(ab_1, cp);
    float d6 = dot(ac_1, cp);
    if ((d6 >= 0.0) && (d5 <= d6))
    {
        return a_1 + ac_1;
    }
    float vb = (d5 * d2) - (d1 * d6);
    if (((vb <= 0.0) && (d2 >= 0.0)) && (d6 <= 0.0))
    {
        return a_1 + (ac_1 * float3(d2 / (d2 - d6)));
    }
    float va = (d3 * d6) - (d5 * d4);
    if (((va <= 0.0) && ((d4 - d3) >= 0.0)) && ((d5 - d6) >= 0.0))
    {
        return (a_1 + ab_1) + ((ac_1 - ab_1) * float3((d4 - d3) / ((d4 - d3) + (d5 - d6))));
    }
    float whole = 1.0 / ((va + vb) + vc);
    return (a_1 + (ab_1 * float3(vb * whole))) + (ac_1 * float3(vc * whole));
}

static inline __attribute__((always_inline))
float Nearest(float3 p, device treesBlock& trees)
{
    float3 p_1 = p;
    int nodes = trees.trees[0];
    int blocks = trees.trees[1];
    spvUnsafeArray<int, 64> child;
    child[0] = 0;
    spvUnsafeArray<float, 64> entry;
    entry[0] = 0.0;
    int depth = 1;
    float bound = 9.9999996802856924650656260769173e+37;
    while (depth > 0)
    {
        depth = int(uint(depth) - uint(1));
        int now = child[depth];
        if (entry[depth] >= bound)
        {
            continue;
        }
        if (now < 0)
        {
            int block = int(uint(blocks) + uint(int(uint(~now) * uint(40))));
            int slot_limit = 3;
            for (int slot = 0; slot <= slot_limit; slot = int(uint(slot) + uint(1)))
            {
                int at = int(uint(block) + uint(slot));
                if (trees.trees[int(uint(at) + uint(36))] >= 0)
                {
                    float3 a = float3(as_type<float>(trees.trees[at]), as_type<float>(trees.trees[int(uint(at) + uint(4))]), as_type<float>(trees.trees[int(uint(at) + uint(8))]));
                    float3 one = float3(as_type<float>(trees.trees[int(uint(at) + uint(12))]), as_type<float>(trees.trees[int(uint(at) + uint(16))]), as_type<float>(trees.trees[int(uint(at) + uint(20))]));
                    float3 two = float3(as_type<float>(trees.trees[int(uint(at) + uint(24))]), as_type<float>(trees.trees[int(uint(at) + uint(28))]), as_type<float>(trees.trees[int(uint(at) + uint(32))]));
                    float3 off = OnTriangle(p_1, a, one, two) - p_1;
                    float far = dot(off, off);
                    if (far < bound)
                    {
                        bound = far;
                    }
                }
            }
            continue;
        }
        int node = int(uint(nodes) + uint(int(uint(now) * uint(28))));
        float4 zero = float4(0.0);
        float4 dx = fast::max(fast::max(Four(node, trees) - float4(p_1.x), float4(p_1.x, p_1.x, p_1.x, p_1.x) - Four(int(uint(node) + uint(12)), trees)), zero);
        float4 dy = fast::max(fast::max(Four(int(uint(node) + uint(4)), trees) - float4(p_1.y), float4(p_1.y, p_1.y, p_1.y, p_1.y) - Four(int(uint(node) + uint(16)), trees)), zero);
        float4 dz = fast::max(fast::max(Four(int(uint(node) + uint(8)), trees) - float4(p_1.z), float4(p_1.z, p_1.z, p_1.z, p_1.z) - Four(int(uint(node) + uint(20)), trees)), zero);
        float4 squared = ((dx * dx) + (dy * dy)) + (dz * dz);
        int from = depth;
        int slot_1_limit = 3;
        for (int slot_1 = 0; slot_1 <= slot_1_limit; slot_1 = int(uint(slot_1) + uint(1)))
        {
            int next = trees.trees[int(uint(int(uint(node) + uint(24))) + uint(slot_1))];
            float enter = squared[slot_1];
            if ((next != 2147483647) && (enter < bound))
            {
                int at_1 = depth;
                depth = int(uint(depth) + uint(1));
                for (;;)
                {
                    bool and_ = at_1 > from;
                    if (and_)
                    {
                        and_ = entry[int(uint(at_1) - uint(1))] < enter;
                    }
                    if (and_)
                    {
                        entry[at_1] = entry[int(uint(at_1) - uint(1))];
                        child[at_1] = child[int(uint(at_1) - uint(1))];
                        at_1 = int(uint(at_1) - uint(1));
                        continue;
                    }
                    else
                    {
                        break;
                    }
                }
                entry[at_1] = enter;
                child[at_1] = next;
            }
        }
    }
    return bound;
}

static inline __attribute__((always_inline))
void Distance(int number, constant BakeRaysPushConstants& bakeRaysPushConstants, device treesBlock& trees, device waysBlock& ways, device answersBlock& answers)
{
    int number_1 = number;
    int _1942 = number_1 / bakeRaysPushConstants.wide;
    float3 place = float3(bakeRaysPushConstants.lowX, bakeRaysPushConstants.lowY, bakeRaysPushConstants.lowZ) + (float3(bakeRaysPushConstants.cellX, bakeRaysPushConstants.cellY, bakeRaysPushConstants.cellZ) * float3(float(number_1 - ((number_1 / bakeRaysPushConstants.wide) * bakeRaysPushConstants.wide)), float(_1942 - ((_1942 / bakeRaysPushConstants.high) * bakeRaysPushConstants.high)), float(number_1 / int(uint(bakeRaysPushConstants.wide) * uint(bakeRaysPushConstants.high)))));
    float _distance = sqrt(Nearest(place, trees));
    int behind = 0;
    int way = 0;
    while (((way < bakeRaysPushConstants.directions) && (float(behind) < bakeRaysPushConstants.needed)) && (float(int(uint(int(uint(behind) + uint(bakeRaysPushConstants.directions))) - uint(way))) >= bakeRaysPushConstants.needed))
    {
        float hit = Cast(0, place, float3(ways.ways[int(uint(way) * uint(4))], ways.ways[int(uint(int(uint(way) * uint(4))) + uint(1))], ways.ways[int(uint(int(uint(way) * uint(4))) + uint(2))]) * float3(bakeRaysPushConstants.across), 0, false, trees);
        if (hit < 0.0)
        {
            behind = int(uint(behind) + uint(1));
        }
        way = int(uint(way) + uint(1));
    }
    if (float(behind) >= bakeRaysPushConstants.needed)
    {
        _distance = -_distance;
    }
    answers.answers[number_1] = _distance;
}

static inline __attribute__((always_inline))
void Main(uint3 id, constant BakeRaysPushConstants& bakeRaysPushConstants, device treesBlock& trees, device waysBlock& ways, device askedBlock& asked, device answersBlock& answers)
{
    uint3 id_1 = id;
    int number = int(uint(int(uint(bakeRaysPushConstants.begin) + uint(int(uint(int(id_1.y)) * uint(2048))))) + uint(int(id_1.x)));
    if (number >= bakeRaysPushConstants.count)
    {
        return;
    }
    if (bakeRaysPushConstants.stage == 0)
    {
        Hemisphere(number, bakeRaysPushConstants, trees, ways, asked, answers);
    }
    else
    {
        Distance(number, bakeRaysPushConstants, trees, ways, answers);
    }
}

kernel void main0(device spvDescriptorSetBuffer0& spvDescriptorSet0 [[buffer(0)]], constant BakeRaysPushConstants& bakeRaysPushConstants [[buffer(8)]], uint3 gl_GlobalInvocationID [[thread_position_in_grid]], uint3 spvDispatchBase [[grid_origin]])
{
    spvDispatchBase /= uint3(8, 8, 1);
    gl_GlobalInvocationID += spvDispatchBase * uint3(8, 8, 1);
    Main(gl_GlobalInvocationID, bakeRaysPushConstants, (*spvDescriptorSet0.trees), (*spvDescriptorSet0.ways), (*spvDescriptorSet0.asked), (*spvDescriptorSet0.answers));
}

