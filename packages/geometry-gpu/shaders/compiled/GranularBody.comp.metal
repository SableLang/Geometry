// GranularBody.comp: MSL 3.2, function main0, workgroup 8 x 8 x 1
#pragma clang diagnostic ignored "-Wunused-variable"
#pragma clang diagnostic ignored "-Wmissing-prototypes"

#include <metal_stdlib>
#include <simd/simd.h>
#include <metal_atomic>

using namespace metal;

struct GranularBodyPushConstants
{
    int stage;
    int count;
    int blocksX;
    int blocksY;
    int blocksZ;
    uint _step;
    int pose;
    int movers;
    float enough;
    float h;
    float lowX;
    float lowY;
    float lowZ;
    float dt;
    float density;
    float mu;
    float lambda;
    float sine;
    float pull;
    float hold;
    float crush;
    float hardening;
    float gravityX;
    float gravityY;
    float gravityZ;
};

struct wallsBlock
{
    float walls[1];
};

struct shapesBlock
{
    float shapes[1];
};

struct posesBlock
{
    float poses[1];
};

struct grainsBlock
{
    float grains[1];
};

struct nodesBlock
{
    int nodes[1];
};

struct blocksBlock
{
    uint blocks[1];
};

struct listBlock
{
    uint list[1];
};

struct groupsBlock
{
    uint groups[1];
};

struct spvDescriptorSetBuffer0
{
    device wallsBlock* walls [[id(0)]];
    device shapesBlock* shapes [[id(1)]];
    device posesBlock* poses [[id(2)]];
    device grainsBlock* grains [[id(3)]];
    device nodesBlock* nodes [[id(4)]];
    device blocksBlock* blocks [[id(5)]];
    device listBlock* list [[id(6)]];
    device groupsBlock* groups [[id(7)]];
};

static inline __attribute__((always_inline))
float3 Slide(float3 v, float3 outward, float friction)
{
    float3 v_1 = v;
    float3 outward_1 = outward;
    float friction_1 = friction;
    float into = dot(v_1, outward_1);
    if (friction_1 < 0.0)
    {
        return float3(0.0);
    }
    if (into >= 0.0)
    {
        return v_1;
    }
    float3 along = v_1 - (outward_1 * float3(into));
    float speed = length(along);
    if ((speed <= ((-into) * friction_1)) || (speed < 9.999999717180685365747194737196e-10))
    {
        return float3(0.0);
    }
    return along * float3(1.0 + ((into * friction_1) / speed));
}

static inline __attribute__((always_inline))
int3 Block(int at, constant GranularBodyPushConstants& granularBodyPushConstants)
{
    int at_1 = at;
    int _149 = at_1 / granularBodyPushConstants.blocksX;
    return int3(at_1 - ((at_1 / granularBodyPushConstants.blocksX) * granularBodyPushConstants.blocksX), _149 - ((_149 / granularBodyPushConstants.blocksY) * granularBodyPushConstants.blocksY), at_1 / int(uint(granularBodyPushConstants.blocksX) * uint(granularBodyPushConstants.blocksY)));
}

static inline __attribute__((always_inline))
float3 Low(constant GranularBodyPushConstants& granularBodyPushConstants)
{
    return float3(granularBodyPushConstants.lowX, granularBodyPushConstants.lowY, granularBodyPushConstants.lowZ);
}

static inline __attribute__((always_inline))
float3 Turned(float3 v, float x, float y, float z, float w)
{
    float3 v_1 = v;
    float x_1 = x;
    float y_1 = y;
    float z_1 = z;
    float w_1 = w;
    float3 axis = float3(x_1, y_1, z_1);
    float3 t = cross(axis, v_1) * float3(2.0);
    return (v_1 + (t * float3(w_1))) + cross(axis, t);
}

static inline __attribute__((always_inline))
float Shape(int one, float3 place, device shapesBlock& shapes)
{
    int one_1 = one;
    float3 place_1 = place;
    float3 at = (place_1 - float3(shapes.shapes[int(uint(one_1) + uint(1))], shapes.shapes[int(uint(one_1) + uint(2))], shapes.shapes[int(uint(one_1) + uint(3))])) * float3(shapes.shapes[int(uint(one_1) + uint(4))]);
    int wide = int(shapes.shapes[int(uint(one_1) + uint(5))]);
    int high = int(shapes.shapes[int(uint(one_1) + uint(6))]);
    int deep = int(shapes.shapes[int(uint(one_1) + uint(7))]);
    if (!((((((at.x >= 0.0) && (at.y >= 0.0)) && (at.z >= 0.0)) && (at.x < float(int(uint(wide) - uint(1))))) && (at.y < float(int(uint(high) - uint(1))))) && (at.z < float(int(uint(deep) - uint(1))))))
    {
        return 1000000000.0;
    }
    int x = int(at.x);
    int y = int(at.y);
    int z = int(at.z);
    float fx = at.x - float(x);
    float fy = at.y - float(y);
    float fz = at.z - float(z);
    int first = int(uint(int(uint(int(uint(int(uint(int(shapes.shapes[int(uint(one_1) + uint(8))])) * uint(4096))) + uint(int(shapes.shapes[int(uint(one_1) + uint(9))])))) + uint(int(uint(int(uint(int(uint(z) * uint(high))) + uint(y))) * uint(wide))))) + uint(x));
    int slab = int(uint(wide) * uint(high));
    float a = mix(mix(shapes.shapes[first], shapes.shapes[int(uint(first) + uint(1))], fx), mix(shapes.shapes[int(uint(first) + uint(wide))], shapes.shapes[int(uint(int(uint(first) + uint(wide))) + uint(1))], fx), fy);
    float b = mix(mix(shapes.shapes[int(uint(first) + uint(slab))], shapes.shapes[int(uint(int(uint(first) + uint(slab))) + uint(1))], fx), mix(shapes.shapes[int(uint(int(uint(first) + uint(slab))) + uint(wide))], shapes.shapes[int(uint(int(uint(int(uint(first) + uint(slab))) + uint(wide))) + uint(1))], fx), fy);
    return mix(a, b, fz);
}

static inline __attribute__((always_inline))
float3 Pushed(float3 velocity, float3 place, constant GranularBodyPushConstants& granularBodyPushConstants, device shapesBlock& shapes, device posesBlock& poses)
{
    float3 velocity_1 = velocity;
    float3 place_1 = place;
    float3 v = velocity_1;
    int mover = 0;
    while (mover < granularBodyPushConstants.movers)
    {
        int one = int(uint(mover) * uint(10));
        int now = int(uint(granularBodyPushConstants.pose) + uint(int(uint(mover) * uint(20))));
        float3 own = Turned(place_1 - float3(poses.poses[now], poses.poses[int(uint(now) + uint(1))], poses.poses[int(uint(now) + uint(2))]), poses.poses[int(uint(now) + uint(3))], poses.poses[int(uint(now) + uint(4))], poses.poses[int(uint(now) + uint(5))], poses.poses[int(uint(now) + uint(6))]);
        if (Shape(one, own, shapes) < 0.0)
        {
            float e = granularBodyPushConstants.h * 0.5;
            float3 away = float3(Shape(one, own + float3(e, 0.0, 0.0), shapes) - Shape(one, own - float3(e, 0.0, 0.0), shapes), Shape(one, own + float3(0.0, e, 0.0), shapes) - Shape(one, own - float3(0.0, e, 0.0), shapes), Shape(one, own + float3(0.0, 0.0, e), shapes) - Shape(one, own - float3(0.0, 0.0, e), shapes));
            float size = length(away);
            if ((size > 9.999999717180685365747194737196e-10) && (size < 100000000.0))
            {
                away /= float3(size);
            }
            else
            {
                away = float3(0.0, 1.0, 0.0);
            }
            float3 outward = Turned(away, -poses.poses[int(uint(now) + uint(3))], -poses.poses[int(uint(now) + uint(4))], -poses.poses[int(uint(now) + uint(5))], poses.poses[int(uint(now) + uint(6))]);
            float3 next = float3(poses.poses[int(uint(now) + uint(7))], poses.poses[int(uint(now) + uint(8))], poses.poses[int(uint(now) + uint(9))]) + Turned(own, poses.poses[int(uint(now) + uint(10))], poses.poses[int(uint(now) + uint(11))], poses.poses[int(uint(now) + uint(12))], poses.poses[int(uint(now) + uint(13))]);
            float3 speed = (next - place_1) / float3(granularBodyPushConstants.dt);
            v = speed + Slide(v - speed, outward, shapes.shapes[one]);
        }
        mover = int(uint(mover) + uint(1));
    }
    return v;
}

static inline __attribute__((always_inline))
void Move(int block, int at, constant GranularBodyPushConstants& granularBodyPushConstants, device wallsBlock& walls, device shapesBlock& shapes, device posesBlock& poses, device nodesBlock& nodes)
{
    int block_1 = block;
    int at_1 = at;
    int to = int(uint(int(uint(int(uint(block_1) * uint(64))) + uint(at_1))) * uint(4));
    int mass = nodes.nodes[int(uint(to) + uint(3))];
    if (mass <= 0)
    {
        return;
    }
    float3 v = float3(float(nodes.nodes[to]), float(nodes.nodes[int(uint(to) + uint(1))]), float(nodes.nodes[int(uint(to) + uint(2))])) * float3((granularBodyPushConstants.h / granularBodyPushConstants.dt) / float(mass));
    v += (float3(granularBodyPushConstants.gravityX, granularBodyPushConstants.gravityY, granularBodyPushConstants.gravityZ) * float3(granularBodyPushConstants.dt));
    int wall = int(uint(int(uint(int(uint(block_1) * uint(64))) + uint(at_1))) * uint(5));
    if (walls.walls[wall] < (granularBodyPushConstants.h * 0.001000000047497451305389404296875))
    {
        v = Slide(v, float3(walls.walls[int(uint(wall) + uint(1))], walls.walls[int(uint(wall) + uint(2))], walls.walls[int(uint(wall) + uint(3))]), walls.walls[int(uint(wall) + uint(4))]);
    }
    int3 corner = Block(block_1, granularBodyPushConstants);
    int x = int(uint(int(uint(corner.x) * uint(4))) + uint(at_1 - ((at_1 / 4) * 4)));
    int _957 = at_1 / 4;
    int y = int(uint(int(uint(corner.y) * uint(4))) + uint(_957 - ((_957 / 4) * 4)));
    int z = int(uint(int(uint(corner.z) * uint(4))) + uint(at_1 / 16));
    if (granularBodyPushConstants.movers > 0)
    {
        v = Pushed(v, Low(granularBodyPushConstants) + (float3(float(x), float(y), float(z)) * float3(granularBodyPushConstants.h)), granularBodyPushConstants, shapes, poses);
    }
    if (x < 3)
    {
        v.x = fast::max(v.x, 0.0);
    }
    if (y < 3)
    {
        v = float3(0.0);
    }
    if (z < 3)
    {
        v.z = fast::max(v.z, 0.0);
    }
    if (x > int(uint(int(uint(granularBodyPushConstants.blocksX) * uint(4))) - uint(6)))
    {
        v.x = fast::min(v.x, 0.0);
    }
    if (y > int(uint(int(uint(granularBodyPushConstants.blocksY) * uint(4))) - uint(6)))
    {
        v.y = fast::min(v.y, 0.0);
    }
    if (z > int(uint(int(uint(granularBodyPushConstants.blocksZ) * uint(4))) - uint(6)))
    {
        v.z = fast::min(v.z, 0.0);
    }
    nodes.nodes[to] = as_type<int>(v.x);
    nodes.nodes[int(uint(to) + uint(1))] = as_type<int>(v.y);
    nodes.nodes[int(uint(to) + uint(2))] = as_type<int>(v.z);
}

static inline __attribute__((always_inline))
bool Inside(int3 at, constant GranularBodyPushConstants& granularBodyPushConstants)
{
    int3 at_1 = at;
    return (((((at_1.x >= 0) && (at_1.y >= 0)) && (at_1.z >= 0)) && (at_1.x < granularBodyPushConstants.blocksX)) && (at_1.y < granularBodyPushConstants.blocksY)) && (at_1.z < granularBodyPushConstants.blocksZ);
}

static inline __attribute__((always_inline))
void List(int block, constant GranularBodyPushConstants& granularBodyPushConstants, device blocksBlock& blocks, device listBlock& list, device groupsBlock& groups)
{
    int block_1 = block;
    int3 corner = Block(block_1, granularBodyPushConstants);
    int each_limit = 7;
    for (int each = 0; each <= each_limit; each = int(uint(each) + uint(1)))
    {
        int _1157 = each / 2;
        int3 there = int3(uint3(corner) - uint3(int3(each - ((each / 2) * 2), _1157 - ((_1157 / 2) * 2), each / 4)));
        if (Inside(there, granularBodyPushConstants))
        {
            int at = int(uint(int(uint(int(uint(int(uint(int(uint(there.z) * uint(granularBodyPushConstants.blocksY))) + uint(there.y))) * uint(granularBodyPushConstants.blocksX))) + uint(there.x))) * uint(5));
            bool and_ = blocks.blocks[int(uint(at) + uint(4))] == granularBodyPushConstants._step;
            if (and_)
            {
                and_ = blocks.blocks[int(uint(at) + uint(3))] < 2u;
            }
            if (and_)
            {
                uint _1232 = atomic_fetch_add_explicit((device atomic_uint*)&list.list[0], 1u, memory_order_relaxed);
                int slot = int(_1232);
                list.list[int(uint(slot) + uint(2))] = uint(block_1);
                uint _1251 = atomic_fetch_max_explicit((device atomic_uint*)&groups.groups[1], uint(int(uint(slot / 1024) + uint(1))), memory_order_relaxed);
                return;
            }
        }
    }
}

static inline __attribute__((always_inline))
float Speed(int block, int3 corner, constant GranularBodyPushConstants& granularBodyPushConstants, device posesBlock& poses, device blocksBlock& blocks)
{
    int block_1 = block;
    int3 corner_1 = corner;
    float most = as_type<float>(blocks.blocks[int(uint(block_1) * uint(5))]);
    int mover = 0;
    while (mover < granularBodyPushConstants.movers)
    {
        int now = int(uint(granularBodyPushConstants.pose) + uint(int(uint(mover) * uint(20))));
        float reach = poses.poses[int(uint(now) + uint(17))];
        float3 middle = Low(granularBodyPushConstants) + (((float3(float(corner_1.x), float(corner_1.y), float(corner_1.z)) * float3(4.0)) + float3(2.0)) * float3(granularBodyPushConstants.h));
        bool and_ = reach > 0.0;
        if (and_)
        {
            and_ = length(middle - float3(poses.poses[int(uint(now) + uint(14))], poses.poses[int(uint(now) + uint(15))], poses.poses[int(uint(now) + uint(16))])) < reach;
        }
        if (and_)
        {
            return fast::max(most, (4.5 * granularBodyPushConstants.h) * granularBodyPushConstants.h);
        }
        mover = int(uint(mover) + uint(1));
    }
    return most;
}

static inline __attribute__((always_inline))
void Rest(int block, constant GranularBodyPushConstants& granularBodyPushConstants, device posesBlock& poses, device blocksBlock& blocks)
{
    int block_1 = block;
    int3 corner = Block(block_1, granularBodyPushConstants);
    float most = 0.0;
    bool isInside = true;
    int each_limit = 26;
    for (int each = 0; each <= each_limit; each = int(uint(each) + uint(1)))
    {
        int _1416 = each / 3;
        int3 there = int3(uint3(corner) + uint3(int3(int(uint(each - ((each / 3) * 3)) - uint(1)), int(uint(_1416 - ((_1416 / 3) * 3)) - uint(1)), int(uint(each / 9) - uint(1)))));
        if (Inside(there, granularBodyPushConstants))
        {
            int at = int(uint(int(uint(int(uint(int(uint(there.z) * uint(granularBodyPushConstants.blocksY))) + uint(there.y))) * uint(granularBodyPushConstants.blocksX))) + uint(there.x));
            if (granularBodyPushConstants.stage == 8)
            {
                most = fast::max(most, Speed(at, there, granularBodyPushConstants, poses, blocks));
            }
            else
            {
                if (blocks.blocks[int(uint(int(uint(at) * uint(5))) + uint(2))] == 0u)
                {
                    isInside = false;
                }
            }
        }
    }
    int at_1 = int(uint(block_1) * uint(5));
    if (granularBodyPushConstants.stage == 9)
    {
        uint nap = blocks.blocks[int(uint(at_1) + uint(2))];
        if ((nap > 0u) && isInside)
        {
            nap = 2u;
        }
        blocks.blocks[int(uint(at_1) + uint(3))] = nap;
        blocks.blocks[at_1] = 0u;
        return;
    }
    float slow = (0.25 * granularBodyPushConstants.h) * granularBodyPushConstants.h;
    bool or_ = most > (slow * 9.0);
    if (!or_)
    {
        bool and_ = most > slow;
        if (and_)
        {
            and_ = blocks.blocks[int(uint(at_1) + uint(2))] == 0u;
        }
        or_ = and_;
    }
    if (or_)
    {
        blocks.blocks[int(uint(at_1) + uint(1))] = 0u;
        blocks.blocks[int(uint(at_1) + uint(2))] = 0u;
    }
    else
    {
        if (blocks.blocks[int(uint(at_1) + uint(2))] == 0u)
        {
            blocks.blocks[int(uint(at_1) + uint(1))]++;
            if (float(blocks.blocks[int(uint(at_1) + uint(1))]) >= granularBodyPushConstants.enough)
            {
                blocks.blocks[int(uint(at_1) + uint(2))] = 1u;
            }
        }
    }
}

static inline __attribute__((always_inline))
float3 Load(int at, device grainsBlock& grains)
{
    int at_1 = at;
    return float3(grains.grains[at_1], grains.grains[int(uint(at_1) + uint(1))], grains.grains[int(uint(at_1) + uint(2))]);
}

static inline __attribute__((always_inline))
int Key(float3 place, constant GranularBodyPushConstants& granularBodyPushConstants)
{
    float3 place_1 = place;
    float3 cell = ((place_1 - Low(granularBodyPushConstants)) / float3(granularBodyPushConstants.h)) - float3(0.5);
    return int(uint(int(uint(int(uint(int(uint(int(cell.z) / 4) * uint(granularBodyPushConstants.blocksY))) + uint(int(cell.y) / 4))) * uint(granularBodyPushConstants.blocksX))) + uint(int(cell.x) / 4));
}

static inline __attribute__((always_inline))
float3 Weights(float far)
{
    float far_1 = far;
    float a = 1.5 - far_1;
    float b = far_1 - 1.0;
    float c = far_1 - 0.5;
    return float3((0.5 * a) * a, 0.75 - (b * b), (0.5 * c) * c);
}

static inline __attribute__((always_inline))
float Unit()
{
    return 4194304.0;
}

static inline __attribute__((always_inline))
int Node(int x, int y, int z, constant GranularBodyPushConstants& granularBodyPushConstants)
{
    int x_1 = x;
    int y_1 = y;
    int z_1 = z;
    return int(uint(int(uint(int(uint(int(uint(int(uint(int(uint(int(uint(z_1 / 4) * uint(granularBodyPushConstants.blocksY))) + uint(y_1 / 4))) * uint(granularBodyPushConstants.blocksX))) + uint(x_1 / 4))) * uint(64))) + uint(int(uint(int(uint(int(uint(z_1 - ((z_1 / 4) * 4)) * uint(4))) + uint(y_1 - ((y_1 / 4) * 4)))) * uint(4))))) + uint(x_1 - ((x_1 / 4) * 4)));
}

static inline __attribute__((always_inline))
void Scatter(int grain, constant GranularBodyPushConstants& granularBodyPushConstants, device grainsBlock& grains, device nodesBlock& nodes, device blocksBlock& blocks)
{
    int grain_1 = grain;
    float3 place = Load(grain_1, grains);
    if (blocks.blocks[int(uint(int(uint(Key(place, granularBodyPushConstants)) * uint(5))) + uint(3))] >= 2u)
    {
        return;
    }
    float3 c1 = Load(int(uint(grain_1) + uint(6)), grains);
    float3 c2 = Load(int(uint(grain_1) + uint(9)), grains);
    float3 c3 = Load(int(uint(grain_1) + uint(12)), grains);
    float3 s = Load(int(uint(grain_1) + uint(21)), grains);
    float3 t = Load(int(uint(grain_1) + uint(24)), grains);
    float power = (((((s.x * c1.x) + (s.y * c2.y)) + (s.z * c3.z)) + (t.x * (c1.y + c2.x))) + (t.y * (c1.z + c3.x))) + (t.z * (c2.z + c3.y));
    float size = ((abs(s.x) + abs(s.y)) + abs(s.z)) + 0.001000000047497451305389404296875;
    float scale = (((-granularBodyPushConstants.dt) * 4.0) / ((granularBodyPushConstants.h * granularBodyPushConstants.h) * granularBodyPushConstants.density)) * (1.0 + (0.0500000007450580596923828125 * fast::clamp(power / (size * 0.5), -1.0, 1.0)));
    float3 q1 = c1 + (float3(s.x, t.x, t.y) * float3(scale));
    float3 q2 = c2 + (float3(t.x, s.y, t.z) * float3(scale));
    float3 q3 = c3 + (float3(t.y, t.z, s.z) * float3(scale));
    float3 cell = (place - Low(granularBodyPushConstants)) / float3(granularBodyPushConstants.h);
    int x = int(cell.x - 0.5);
    int y = int(cell.y - 0.5);
    int z = int(cell.z - 0.5);
    float3 far = cell - float3(float(x), float(y), float(z));
    float3 wx = Weights(far.x);
    float3 wy = Weights(far.y);
    float3 wz = Weights(far.z);
    float over = granularBodyPushConstants.dt / granularBodyPushConstants.h;
    float3 v = Load(int(uint(grain_1) + uint(3)), grains);
    int k_limit = 2;
    for (int k = 0; k <= k_limit; k = int(uint(k) + uint(1)))
    {
        int j_limit = 2;
        for (int j = 0; j <= j_limit; j = int(uint(j) + uint(1)))
        {
            int i_limit = 2;
            for (int i = 0; i <= i_limit; i = int(uint(i) + uint(1)))
            {
                float3 off = (float3(float(i), float(j), float(k)) - far) * float3(granularBodyPushConstants.h);
                float share = ((wx[i] * wy[j]) * wz[k]) * Unit();
                float3 moved = (v + float3(dot(q1, off), dot(q2, off), dot(q3, off))) * float3(over * share);
                int to = int(uint(Node(int(uint(x) + uint(i)), int(uint(y) + uint(j)), int(uint(z) + uint(k)), granularBodyPushConstants)) * uint(4));
                int _2129 = atomic_fetch_add_explicit((device atomic_int*)&nodes.nodes[to], int(rint(moved.x)), memory_order_relaxed);
                int _2140 = atomic_fetch_add_explicit((device atomic_int*)&nodes.nodes[int(uint(to) + uint(1))], int(rint(moved.y)), memory_order_relaxed);
                int _2151 = atomic_fetch_add_explicit((device atomic_int*)&nodes.nodes[int(uint(to) + uint(2))], int(rint(moved.z)), memory_order_relaxed);
                int _2161 = atomic_fetch_add_explicit((device atomic_int*)&nodes.nodes[int(uint(to) + uint(3))], int(rint(share)), memory_order_relaxed);
            }
        }
    }
}

static inline __attribute__((always_inline))
void Store(int at, float3 value, device grainsBlock& grains)
{
    int at_1 = at;
    float3 value_1 = value;
    grains.grains[at_1] = value_1.x;
    grains.grains[int(uint(at_1) + uint(1))] = value_1.y;
    grains.grains[int(uint(at_1) + uint(2))] = value_1.z;
}

static inline __attribute__((always_inline))
float3 Turn(float a, float b, float off)
{
    float a_1 = a;
    float b_1 = b;
    float off_1 = off;
    if (abs(off_1) < 9.9999999600419720025001879548654e-13)
    {
        return float3(1.0, 0.0, 0.0);
    }
    float share = (b_1 - a_1) / (2.0 * off_1);
    float tangent = 1.0 / (abs(share) + sqrt((share * share) + 1.0));
    if (share < 0.0)
    {
        tangent = -tangent;
    }
    float cosine = 1.0 / sqrt((tangent * tangent) + 1.0);
    return float3(cosine, cosine * tangent, tangent);
}

static inline __attribute__((always_inline))
float Log(float x)
{
    float x_1 = x;
    if ((x_1 > 0.60000002384185791015625) && (x_1 < 1.60000002384185791015625))
    {
        float s = (x_1 - 1.0) / (x_1 + 1.0);
        float t = s * s;
        return (2.0 * s) * (1.0 + (t * (0.3333333432674407958984375 + (t * (0.20000000298023223876953125 + (t * (0.142857134342193603515625 + (t * (0.111111111938953399658203125 + (t * 0.0909090936183929443359375))))))))));
    }
    return log(x_1);
}

static inline __attribute__((always_inline))
float HalfLog(float x)
{
    float x_1 = x;
    return 0.5 * Log(fast::max(x_1, 9.9999999747524270787835121154785e-07));
}

static inline __attribute__((always_inline))
void Join(int at, float3 value, float3 x, float3 y, float3 z, device grainsBlock& grains)
{
    int at_1 = at;
    float3 value_1 = value;
    float3 x_1 = x;
    float3 y_1 = y;
    float3 z_1 = z;
    float3 a = x_1 * float3(value_1.x);
    float3 b = y_1 * float3(value_1.y);
    float3 c = z_1 * float3(value_1.z);
    grains.grains[at_1] = ((a.x * x_1.x) + (b.x * y_1.x)) + (c.x * z_1.x);
    grains.grains[int(uint(at_1) + uint(1))] = ((a.y * x_1.y) + (b.y * y_1.y)) + (c.y * z_1.y);
    grains.grains[int(uint(at_1) + uint(2))] = ((a.z * x_1.z) + (b.z * y_1.z)) + (c.z * z_1.z);
    grains.grains[int(uint(at_1) + uint(3))] = ((a.x * x_1.y) + (b.x * y_1.y)) + (c.x * z_1.y);
    grains.grains[int(uint(at_1) + uint(4))] = ((a.x * x_1.z) + (b.x * y_1.z)) + (c.x * z_1.z);
    grains.grains[int(uint(at_1) + uint(5))] = ((a.y * x_1.z) + (b.y * y_1.z)) + (c.y * z_1.z);
}

static inline __attribute__((always_inline))
void Yield(int grain, float3 c1, float3 c2, float3 c3, constant GranularBodyPushConstants& granularBodyPushConstants, device grainsBlock& grains)
{
    int grain_1 = grain;
    float3 c1_1 = c1;
    float3 c2_1 = c2;
    float3 c3_1 = c3;
    float3 f1 = float3(1.0 + (c1_1.x * granularBodyPushConstants.dt), c1_1.y * granularBodyPushConstants.dt, c1_1.z * granularBodyPushConstants.dt);
    float3 f2 = float3(c2_1.x * granularBodyPushConstants.dt, 1.0 + (c2_1.y * granularBodyPushConstants.dt), c2_1.z * granularBodyPushConstants.dt);
    float3 f3 = float3(c3_1.x * granularBodyPushConstants.dt, c3_1.y * granularBodyPushConstants.dt, 1.0 + (c3_1.z * granularBodyPushConstants.dt));
    int s = int(uint(grain_1) + uint(15));
    float3 b1 = float3(grains.grains[s], grains.grains[int(uint(s) + uint(3))], grains.grains[int(uint(s) + uint(4))]);
    float3 b2 = float3(grains.grains[int(uint(s) + uint(3))], grains.grains[int(uint(s) + uint(1))], grains.grains[int(uint(s) + uint(5))]);
    float3 b3 = float3(grains.grains[int(uint(s) + uint(4))], grains.grains[int(uint(s) + uint(5))], grains.grains[int(uint(s) + uint(2))]);
    float3 t1 = ((b1 * float3(f1.x)) + (b2 * float3(f1.y))) + (b3 * float3(f1.z));
    float3 t2 = ((b1 * float3(f2.x)) + (b2 * float3(f2.y))) + (b3 * float3(f2.z));
    float3 t3 = ((b1 * float3(f3.x)) + (b2 * float3(f3.y))) + (b3 * float3(f3.z));
    float3 straight = float3(dot(t1, f1), dot(t2, f2), dot(t3, f3));
    float3 aside = float3(dot(t1, f2), dot(t1, f3), dot(t2, f3));
    float a = straight.x;
    float b = straight.y;
    float c = straight.z;
    float d = aside.x;
    float e = aside.y;
    float f = aside.z;
    float3 x = float3(1.0, 0.0, 0.0);
    float3 y = float3(0.0, 1.0, 0.0);
    float3 z = float3(0.0, 0.0, 1.0);
    int turn = 0;
    while ((turn < 4) && (((abs(d) + abs(e)) + abs(f)) >= 9.999999717180685365747194737196e-10))
    {
        float3 by = Turn(a, b, d);
        a -= (by.z * d);
        b += (by.z * d);
        d = 0.0;
        float kept = e;
        e = (by.x * e) - (by.y * f);
        f = (by.y * kept) + (by.x * f);
        float3 way = x;
        x = (x * float3(by.x)) - (y * float3(by.y));
        y = (way * float3(by.y)) + (y * float3(by.x));
        by = Turn(a, c, e);
        a -= (by.z * e);
        c += (by.z * e);
        e = 0.0;
        kept = d;
        d = (by.x * d) - (by.y * f);
        f = (by.y * kept) + (by.x * f);
        way = x;
        x = (x * float3(by.x)) - (z * float3(by.y));
        z = (way * float3(by.y)) + (z * float3(by.x));
        by = Turn(b, c, f);
        b -= (by.z * f);
        c += (by.z * f);
        f = 0.0;
        kept = d;
        d = (by.x * d) - (by.y * e);
        e = (by.y * kept) + (by.x * e);
        way = y;
        y = (y * float3(by.x)) - (z * float3(by.y));
        z = (way * float3(by.y)) + (z * float3(by.x));
        turn = int(uint(turn) + uint(1));
    }
    float3 strain = float3(HalfLog(a), HalfLog(b), HalfLog(c));
    float sum = (strain.x + strain.y) + strain.z;
    float pressed = grains.grains[int(uint(grain_1) + uint(27))];
    bool isChanged = false;
    if ((sum >= granularBodyPushConstants.pull) || ((sum >= 0.0) && (pressed > 0.0)))
    {
        grains.grains[int(uint(grain_1) + uint(27))] = pressed + sum;
        int at_limit = 11;
        for (int at = 0; at <= at_limit; at = int(uint(at) + uint(1)))
        {
            grains.grains[int(uint(s) + uint(at))] = 0.0;
        }
        grains.grains[s] = 1.0;
        grains.grains[int(uint(s) + uint(1))] = 1.0;
        grains.grains[int(uint(s) + uint(2))] = 1.0;
        return;
    }
    if ((pressed > 0.0) && (sum < 0.0))
    {
        float less = fast::min(pressed, -sum);
        pressed -= less;
        strain += (float3(1.0) * float3(less / 3.0));
        sum += less;
        isChanged = true;
    }
    if (granularBodyPushConstants.crush >= 0.0)
    {
        float bears = (-granularBodyPushConstants.crush) * exp(fast::clamp((-pressed) * granularBodyPushConstants.hardening, -2.0, 6.0));
        if (sum < bears)
        {
            pressed = (pressed + sum) - bears;
            strain += (float3(1.0) * float3((bears - sum) / 3.0));
            sum = bears;
            isChanged = true;
        }
    }
    float3 own = strain - (float3(1.0) * float3(sum / 3.0));
    float most = fast::max(own.x, fast::max(own.y, own.z));
    float least = fast::min(own.x, fast::min(own.y, own.z));
    float shear = (2.0 * granularBodyPushConstants.mu) * ((most - least) + ((most + least) * granularBodyPushConstants.sine));
    float bears_1 = (((2.0 * (granularBodyPushConstants.lambda + (granularBodyPushConstants.mu * 0.666666686534881591796875))) * (granularBodyPushConstants.pull - sum)) * granularBodyPushConstants.sine) + granularBodyPushConstants.hold;
    if (shear > bears_1)
    {
        strain = (float3(1.0) * float3(sum / 3.0)) + (own * float3(bears_1 / shear));
        isChanged = true;
    }
    grains.grains[int(uint(grain_1) + uint(27))] = pressed;
    Join(int(uint(grain_1) + uint(21)), (strain * float3(2.0 * granularBodyPushConstants.mu)) + (float3(1.0) * float3(granularBodyPushConstants.lambda * ((strain.x + strain.y) + strain.z))), x, y, z, grains);
    if (isChanged)
    {
        Join(s, float3(exp(2.0 * strain.x), exp(2.0 * strain.y), exp(2.0 * strain.z)), x, y, z, grains);
    }
    else
    {
        Store(s, straight, grains);
        Store(int(uint(s) + uint(3)), aside, grains);
    }
}

static inline __attribute__((always_inline))
void Gather(int grain, constant GranularBodyPushConstants& granularBodyPushConstants, device wallsBlock& walls, device grainsBlock& grains, device nodesBlock& nodes, device blocksBlock& blocks)
{
    int grain_1 = grain;
    float3 place = Load(grain_1, grains);
    int key = Key(place, granularBodyPushConstants);
    if (blocks.blocks[int(uint(int(uint(key) * uint(5))) + uint(3))] > 0u)
    {
        blocks.blocks[int(uint(int(uint(key) * uint(5))) + uint(4))] = granularBodyPushConstants._step + 1u;
        return;
    }
    float3 cell = (place - Low(granularBodyPushConstants)) / float3(granularBodyPushConstants.h);
    int x = int(cell.x - 0.5);
    int y = int(cell.y - 0.5);
    int z = int(cell.z - 0.5);
    float3 far = cell - float3(float(x), float(y), float(z));
    float3 wx = Weights(far.x);
    float3 wy = Weights(far.y);
    float3 wz = Weights(far.z);
    float3 v = float3(0.0);
    float3 c1 = float3(0.0);
    float3 c2 = float3(0.0);
    float3 c3 = float3(0.0);
    int k_limit = 2;
    for (int k = 0; k <= k_limit; k = int(uint(k) + uint(1)))
    {
        int j_limit = 2;
        for (int j = 0; j <= j_limit; j = int(uint(j) + uint(1)))
        {
            int i_limit = 2;
            for (int i = 0; i <= i_limit; i = int(uint(i) + uint(1)))
            {
                int from = int(uint(Node(int(uint(x) + uint(i)), int(uint(y) + uint(j)), int(uint(z) + uint(k)), granularBodyPushConstants)) * uint(4));
                float3 one = float3(as_type<float>(nodes.nodes[from]), as_type<float>(nodes.nodes[int(uint(from) + uint(1))]), as_type<float>(nodes.nodes[int(uint(from) + uint(2))])) * float3((wx[i] * wy[j]) * wz[k]);
                float3 off = (float3(float(i), float(j), float(k)) - far) * float3(4.0 / granularBodyPushConstants.h);
                v += one;
                c1 += (off * float3(one.x));
                c2 += (off * float3(one.y));
                c3 += (off * float3(one.z));
            }
        }
    }
    float fastest = (0.89999997615814208984375 * granularBodyPushConstants.h) / granularBodyPushConstants.dt;
    float speed = length(v);
    if (speed > fastest)
    {
        v *= float3(fastest / speed);
    }
    float3 way = v * float3(granularBodyPushConstants.dt);
    if (walls.walls[int(uint(int(uint(int(uint(int(uint(granularBodyPushConstants.blocksX) * uint(granularBodyPushConstants.blocksY))) * uint(granularBodyPushConstants.blocksZ))) * uint(320))) + uint(key))] > 0.0)
    {
        float3 target = ((place + way) - Low(granularBodyPushConstants)) / float3(granularBodyPushConstants.h);
        int tx = int(target.x);
        int ty = int(target.y);
        int tz = int(target.z);
        float3 share = target - float3(float(tx), float(ty), float(tz));
        float near = 0.0;
        float3 away = float3(0.0);
        int each_limit = 7;
        for (int each = 0; each <= each_limit; each = int(uint(each) + uint(1)))
        {
            int a = each - ((each / 2) * 2);
            int _3555 = each / 2;
            int b = _3555 - ((_3555 / 2) * 2);
            int c = each / 4;
            float part = (abs(float(int(uint(1) - uint(a))) - share.x) * abs(float(int(uint(1) - uint(b))) - share.y)) * abs(float(int(uint(1) - uint(c))) - share.z);
            int wall = int(uint(Node(int(uint(tx) + uint(a)), int(uint(ty) + uint(b)), int(uint(tz) + uint(c)), granularBodyPushConstants)) * uint(5));
            near += (walls.walls[wall] * part);
            away += (float3(walls.walls[int(uint(wall) + uint(1))], walls.walls[int(uint(wall) + uint(2))], walls.walls[int(uint(wall) + uint(3))]) * float3(part));
        }
        if ((near < 0.0) && (dot(away, away) > 0.00999999977648258209228515625))
        {
            float3 outer = fast::normalize(away);
            float friction = walls.walls[int(uint(int(uint(Node(int(target.x + 0.5), int(target.y + 0.5), int(target.z + 0.5), granularBodyPushConstants)) * uint(5))) + uint(4))];
            v = Slide(v, outer, friction);
            way = (v * float3(granularBodyPushConstants.dt)) + (outer * float3(fast::min(-near, 0.0199999995529651641845703125 * granularBodyPushConstants.h)));
        }
    }
    float3 highest = Low(granularBodyPushConstants) + (float3(float(int(uint(int(uint(granularBodyPushConstants.blocksX) * uint(4))) - uint(5))), float(int(uint(int(uint(granularBodyPushConstants.blocksY) * uint(4))) - uint(5))), float(int(uint(int(uint(granularBodyPushConstants.blocksZ) * uint(4))) - uint(5)))) * float3(granularBodyPushConstants.h));
    float3 next = fast::min(fast::max(place + way, Low(granularBodyPushConstants) + (float3(2.5) * float3(granularBodyPushConstants.h))), highest);
    Store(grain_1, next, grains);
    Store(int(uint(grain_1) + uint(3)), v, grains);
    Store(int(uint(grain_1) + uint(6)), c1, grains);
    Store(int(uint(grain_1) + uint(9)), c2, grains);
    Store(int(uint(grain_1) + uint(12)), c3, grains);
    blocks.blocks[int(uint(int(uint(Key(next, granularBodyPushConstants)) * uint(5))) + uint(4))] = granularBodyPushConstants._step + 1u;
    Yield(grain_1, c1, c2, c3, granularBodyPushConstants, grains);
}

static inline __attribute__((always_inline))
void Main(uint3 id, uint3 group, uint index, constant GranularBodyPushConstants& granularBodyPushConstants, device wallsBlock& walls, device shapesBlock& shapes, device posesBlock& poses, device grainsBlock& grains, device nodesBlock& nodes, device blocksBlock& blocks, device listBlock& list, device groupsBlock& groups)
{
    uint3 id_1 = id;
    uint3 group_1 = group;
    uint index_1 = index;
    if (granularBodyPushConstants.stage == 0)
    {
        if ((id_1.x == 0u) && (id_1.y == 0u))
        {
            list.list[0] = 0u;
            groups.groups[0] = 1024u;
            groups.groups[1] = 0u;
            groups.groups[2] = 1u;
        }
        return;
    }
    if ((granularBodyPushConstants.stage == 4) || (granularBodyPushConstants.stage == 6))
    {
        int slot = int(uint(int(uint(int(group_1.y)) * uint(1024))) + uint(int(group_1.x)));
        if (slot < int(list.list[0]))
        {
            int block = int(list.list[int(uint(slot) + uint(2))]);
            if (granularBodyPushConstants.stage == 4)
            {
                Move(block, int(index_1), granularBodyPushConstants, walls, shapes, poses, nodes);
            }
            else
            {
                int each_limit = 3;
                for (int each = 0; each <= each_limit; each = int(uint(each) + uint(1)))
                {
                    nodes.nodes[int(uint(int(uint(int(uint(int(uint(block) * uint(64))) + uint(int(index_1)))) * uint(4))) + uint(each))] = 0;
                }
            }
        }
        return;
    }
    int at = int(uint(int(uint(int(id_1.y)) * uint(2048))) + uint(int(id_1.x)));
    if (((granularBodyPushConstants.stage == 2) || (granularBodyPushConstants.stage == 8)) || (granularBodyPushConstants.stage == 9))
    {
        if (at < int(uint(int(uint(granularBodyPushConstants.blocksX) * uint(granularBodyPushConstants.blocksY))) * uint(granularBodyPushConstants.blocksZ)))
        {
            if (granularBodyPushConstants.stage == 2)
            {
                List(at, granularBodyPushConstants, blocks, list, groups);
            }
            else
            {
                Rest(at, granularBodyPushConstants, poses, blocks);
            }
        }
        return;
    }
    if (at >= granularBodyPushConstants.count)
    {
        return;
    }
    int grain = int(uint(at) * uint(28));
    if (granularBodyPushConstants.stage == 3)
    {
        Scatter(grain, granularBodyPushConstants, grains, nodes, blocks);
    }
    else
    {
        if (granularBodyPushConstants.stage == 5)
        {
            Gather(grain, granularBodyPushConstants, walls, grains, nodes, blocks);
        }
        else
        {
            int key = int(uint(Key(Load(grain, grains), granularBodyPushConstants)) * uint(5));
            if (granularBodyPushConstants.stage == 1)
            {
                blocks.blocks[int(uint(key) + uint(4))] = granularBodyPushConstants._step;
            }
            else
            {
                if (granularBodyPushConstants.stage == 7)
                {
                    float3 v = Load(int(uint(grain) + uint(3)), grains);
                    uint _4057 = atomic_fetch_max_explicit((device atomic_uint*)&blocks.blocks[key], as_type<uint>(dot(v, v)), memory_order_relaxed);
                }
                else
                {
                    if (blocks.blocks[int(uint(key) + uint(3))] > 0u)
                    {
                        int each_1_limit = 14;
                        for (int each_1 = 3; each_1 <= each_1_limit; each_1 = int(uint(each_1) + uint(1)))
                        {
                            grains.grains[int(uint(grain) + uint(each_1))] = 0.0;
                        }
                    }
                    else
                    {
                        uint _4092 = atomic_fetch_max_explicit((device atomic_uint*)&list.list[1], granularBodyPushConstants._step, memory_order_relaxed);
                    }
                }
            }
        }
    }
}

kernel void main0(device spvDescriptorSetBuffer0& spvDescriptorSet0 [[buffer(0)]], constant GranularBodyPushConstants& granularBodyPushConstants [[buffer(8)]], uint3 gl_GlobalInvocationID [[thread_position_in_grid]], uint3 gl_WorkGroupID [[threadgroup_position_in_grid]], uint gl_LocalInvocationIndex [[thread_index_in_threadgroup]], uint3 spvDispatchBase [[grid_origin]])
{
    spvDispatchBase /= uint3(8, 8, 1);
    gl_GlobalInvocationID += spvDispatchBase * uint3(8, 8, 1);
    gl_WorkGroupID += spvDispatchBase;
    Main(gl_GlobalInvocationID, gl_WorkGroupID, gl_LocalInvocationIndex, granularBodyPushConstants, (*spvDescriptorSet0.walls), (*spvDescriptorSet0.shapes), (*spvDescriptorSet0.poses), (*spvDescriptorSet0.grains), (*spvDescriptorSet0.nodes), (*spvDescriptorSet0.blocks), (*spvDescriptorSet0.list), (*spvDescriptorSet0.groups));
}

