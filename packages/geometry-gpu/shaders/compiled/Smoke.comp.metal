// Smoke.comp: MSL 3.2, function main0, workgroup 8 x 8 x 1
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

struct SmokePushConstants
{
    int stage;
    int first;
    int count;
    int slots;
    int near;
    int rough;
    int weights;
    float open;
    int a;
    int b;
    int c;
    int d;
    int axis;
    int kinds;
    float dt;
    float time;
    float h;
    float p0;
    float p1;
    float p2;
    float p3;
    float p4;
    float p5;
    float p6;
    float p7;
};

struct tablesBlock
{
    int tables[1];
};

struct givenBlock
{
    float given[1];
};

struct wallsBlock
{
    float walls[1];
};

struct coversBlock
{
    float covers[1];
};

struct carriedBlock
{
    float carried[1];
};

struct cellsBlock
{
    float cells[1];
};

struct pressedBlock
{
    float pressed[1];
};

struct factsBlock
{
    float facts[1];
};

struct spvDescriptorSetBuffer0
{
    device tablesBlock* tables [[id(0)]];
    device givenBlock* given [[id(1)]];
    device wallsBlock* walls [[id(2)]];
    device coversBlock* covers [[id(3)]];
    device carriedBlock* carried [[id(4)]];
    device cellsBlock* cells [[id(5)]];
    device pressedBlock* pressed [[id(6)]];
    device factsBlock* facts [[id(7)]];
};

static inline __attribute__((always_inline))
void All(constant SmokePushConstants& smokePushConstants, device factsBlock& facts)
{
    float made = 0.0;
    int at_limit = smokePushConstants.slots;
    for (int at = 0; at < at_limit; at = int(uint(at) + uint(1)))
    {
        float value = facts.facts[int(uint(128) + uint(int(uint(at) * uint(2))))];
        made = (smokePushConstants.a == 3) ? fast::max(made, value) : (made + value);
    }
    if (smokePushConstants.a == 0)
    {
        facts.facts[0] = made;
    }
    else
    {
        if (smokePushConstants.a == 1)
        {
            bool and_ = made > 0.0;
            if (and_)
            {
                and_ = facts.facts[0] > 0.0;
            }
            float cond;
            if (and_)
            {
                cond = facts.facts[0] / made;
            }
            else
            {
                cond = 0.0;
            }
            facts.facts[1] = cond;
        }
        else
        {
            if (smokePushConstants.a == 2)
            {
                float cond_1;
                if (facts.facts[0] > 0.0)
                {
                    cond_1 = made / facts.facts[0];
                }
                else
                {
                    cond_1 = 0.0;
                }
                facts.facts[2] = cond_1;
                facts.facts[0] = made;
            }
            else
            {
                facts.facts[smokePushConstants.b] = made;
            }
        }
    }
}

static inline __attribute__((always_inline))
int Parts(constant SmokePushConstants& smokePushConstants)
{
    return int(uint(128) + uint(int(uint(smokePushConstants.slots) * uint(2))));
}

static inline __attribute__((always_inline))
void Fold(int block, constant SmokePushConstants& smokePushConstants, device factsBlock& facts)
{
    int block_1 = block;
    int from = int(uint(Parts(smokePushConstants)) + uint(int(uint(block_1) * uint(128))));
    float made = 0.0;
    int bits = 0;
    int at_limit = 64;
    for (int at = 0; at < at_limit; at = int(uint(at) + uint(1)))
    {
        float value = facts.facts[int(uint(from) + uint(int(uint(at) * uint(2))))];
        made = (smokePushConstants.a == 0) ? (made + value) : fast::max(made, value);
        if (smokePushConstants.a == 2)
        {
            bits |= int(facts.facts[int(uint(int(uint(from) + uint(int(uint(at) * uint(2))))) + uint(1))]);
        }
    }
    facts.facts[int(uint(128) + uint(int(uint(block_1) * uint(2))))] = made;
    if (smokePushConstants.a == 2)
    {
        facts.facts[int(uint(int(uint(128) + uint(int(uint(block_1) * uint(2))))) + uint(1))] = float(bits);
    }
}

static inline __attribute__((always_inline))
int Wind()
{
    return 19;
}

static inline __attribute__((always_inline))
float WindOf(int which, device givenBlock& given)
{
    int which_1 = which;
    return given.given[int(uint(Wind()) + uint(which_1))];
}

static inline __attribute__((always_inline))
int Place(int cell, int channel, int of)
{
    int cell_1 = cell;
    int channel_1 = channel;
    int of_1 = of;
    return int(uint(int(uint(int(uint(int(uint(cell_1 / 4096) * uint(of_1))) + uint(channel_1))) * uint(4096))) + uint(cell_1 - ((cell_1 / 4096) * 4096)));
}

static inline __attribute__((always_inline))
float Flow(int cell, int which, int part, constant SmokePushConstants& smokePushConstants, device givenBlock& given, device cellsBlock& cells)
{
    int cell_1 = cell;
    int which_1 = which;
    int part_1 = part;
    if (cell_1 < 0)
    {
        return WindOf(part_1, given);
    }
    return cells.cells[Place(cell_1, int(uint(int(uint(which_1) * uint(3))) + uint(part_1)), int(uint(7) + uint(smokePushConstants.kinds)))];
}

static inline __attribute__((always_inline))
float Stuff(int cell, int kind, constant SmokePushConstants& smokePushConstants, device cellsBlock& cells)
{
    int cell_1 = cell;
    int kind_1 = kind;
    if (cell_1 < 0)
    {
        return 0.0;
    }
    return cells.cells[Place(cell_1, int(uint(6) + uint(kind_1)), int(uint(7) + uint(smokePushConstants.kinds)))];
}

static inline __attribute__((always_inline))
int3 Cell(int at)
{
    int at_1 = at;
    int _459 = at_1 / 16;
    return int3(at_1 - ((at_1 / 16) * 16), _459 - ((_459 / 16) * 16), at_1 / 256);
}

static inline __attribute__((always_inline))
int Sides(int3 at, int about)
{
    int3 at_1 = at;
    int about_1 = about;
    int _541 = int(uint(int(uint(int(uint(int(uint(int(uint(int(uint(64) + uint(int(at_1.x < about_1)))) + uint((at_1.x >= int(uint(16) - uint(about_1))) ? 2 : 0))) + uint((at_1.y < about_1) ? 4 : 0))) + uint((at_1.y >= int(uint(16) - uint(about_1))) ? 8 : 0))) + uint((at_1.z < about_1) ? 16 : 0))) + uint((at_1.z >= int(uint(16) - uint(about_1))) ? 32 : 0));
    return _541;
}

static inline __attribute__((always_inline))
void Row(int block, int part, constant SmokePushConstants& smokePushConstants, device givenBlock& given, device cellsBlock& cells, device pressedBlock& pressed, device factsBlock& facts)
{
    int block_1 = block;
    int part_1 = part;
    int from = int(uint(int(uint(block_1) * uint(4096))) + uint(int(uint(part_1) * uint(64))));
    int to = int(uint(Parts(smokePushConstants)) + uint(int(uint(int(uint(int(uint(block_1) * uint(64))) + uint(part_1))) * uint(2))));
    if (smokePushConstants.stage == 17)
    {
        float sum = 0.0;
        int at_limit = 64;
        for (int at = 0; at < at_limit; at = int(uint(at) + uint(1)))
        {
            sum += (pressed.pressed[int(uint(int(uint(smokePushConstants.a) + uint(from))) + uint(at))] * pressed.pressed[int(uint(int(uint(smokePushConstants.b) + uint(from))) + uint(at))]);
        }
        facts.facts[to] = sum;
        return;
    }
    if (smokePushConstants.stage == 18)
    {
        float most = 0.0;
        int at_1_limit = 64;
        for (int at_1 = 0; at_1 < at_1_limit; at_1 = int(uint(at_1) + uint(1)))
        {
            most = fast::max(most, abs(pressed.pressed[int(uint(int(uint(smokePushConstants.a) + uint(from))) + uint(at_1))]));
        }
        facts.facts[to] = most;
        return;
    }
    float fastest = 0.0;
    int bits = 0;
    int at_2_limit = 64;
    for (int at_2 = 0; at_2 < at_2_limit; at_2 = int(uint(at_2) + uint(1)))
    {
        int cell = int(uint(from) + uint(at_2));
        fastest = fast::max(fastest, fast::max(abs(Flow(cell, 0, 0, smokePushConstants, given, cells)), fast::max(abs(Flow(cell, 0, 1, smokePushConstants, given, cells)), abs(Flow(cell, 0, 2, smokePushConstants, given, cells)))));
        bool or_2 = Stuff(cell, 0, smokePushConstants, cells) > 9.9999997473787516355514526367188e-05;
        if (!or_2)
        {
            or_2 = Stuff(cell, 1, smokePushConstants, cells) > 9.9999997473787516355514526367188e-05;
        }
        bool or_1 = or_2;
        if (!or_1)
        {
            or_1 = Stuff(cell, 2, smokePushConstants, cells) > 0.5;
        }
        bool or_ = or_1;
        if (!or_)
        {
            or_ = Stuff(cell, 3, smokePushConstants, cells) > 0.001000000047497451305389404296875;
        }
        if (or_)
        {
            int3 place = Cell(cell - ((cell / 4096) * 4096));
            bits = (bits | Sides(place, 5)) | int(uint(Sides(place, 9)) * uint(128));
        }
    }
    facts.facts[to] = fastest;
    facts.facts[int(uint(to) + uint(1))] = float(bits);
}

static inline __attribute__((always_inline))
int3 Way(int which)
{
    int which_1 = which;
    if (which_1 == 0)
    {
        return int3(1, 0, 0);
    }
    if (which_1 == 1)
    {
        return int3(0, 1, 0);
    }
    return int3(0, 0, 1);
}

static inline __attribute__((always_inline))
int Find(int block, int3 at, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables)
{
    int block_1 = block;
    int3 at_1 = at;
    int x = int(uint(at_1.x) + uint(16)) / 16;
    int y = int(uint(at_1.y) + uint(16)) / 16;
    int z = int(uint(at_1.z) + uint(16)) / 16;
    int there = block_1;
    int side = int(uint(int(uint(int(uint(z) * uint(9))) + uint(int(uint(y) * uint(3))))) + uint(x));
    if (side != 13)
    {
        there = tables.tables[int(uint(int(uint(smokePushConstants.near) + uint(int(uint(block_1) * uint(27))))) + uint(side))];
        if (there < 0)
        {
            return int(0u - uint(1));
        }
    }
    int _890 = int(uint(at_1.z) + uint(16));
    int _903 = int(uint(at_1.y) + uint(16));
    int _924 = int(uint(at_1.x) + uint(16));
    return int(uint(int(uint(int(uint(there) * uint(4096))) + uint(int(uint(int(uint(int(uint(_890 - ((_890 / 16) * 16)) * uint(16))) + uint(_903 - ((_903 / 16) * 16)))) * uint(16))))) + uint(_924 - ((_924 / 16) * 16)));
}

static inline __attribute__((always_inline))
float Share(int cell, int part, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device wallsBlock& walls)
{
    int cell_1 = cell;
    int part_1 = part;
    if (cell_1 < 0)
    {
        return 1.0;
    }
    int own = tables.tables[int(uint(int(uint(smokePushConstants.slots) * uint(27))) + uint(cell_1 / 4096))];
    if (own < 0)
    {
        return 1.0;
    }
    return walls.walls[int(uint(int(uint(int(uint(int(uint(own) * uint(7))) + uint(part_1))) * uint(4096))) + uint(cell_1 - ((cell_1 / 4096) * 4096)))];
}

static inline __attribute__((always_inline))
float Push(int block, int cell, int3 at, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device givenBlock& given, device wallsBlock& walls, device cellsBlock& cells)
{
    int block_1 = block;
    int cell_1 = cell;
    int3 at_1 = at;
    if (cell_1 >= 0)
    {
        return ((Flow(cell_1, 0, smokePushConstants.axis, smokePushConstants, given, cells) * smokePushConstants.dt) / smokePushConstants.h) * Share(cell_1, smokePushConstants.axis, smokePushConstants, tables, walls);
    }
    int3 way = Way(smokePushConstants.axis);
    int far = (smokePushConstants.axis == 0) ? at_1.x : ((smokePushConstants.axis == 1) ? at_1.y : at_1.z);
    int side = int(uint(13) + uint(int(uint((smokePushConstants.axis == 0) ? 1 : ((smokePushConstants.axis == 1) ? 3 : 9)) * uint((far < 0) ? int(0u - uint(1)) : int(far > 15)))));
    bool and_ = side != 13;
    if (and_)
    {
        and_ = tables.tables[int(uint(int(uint(smokePushConstants.near) + uint(int(uint(block_1) * uint(27))))) + uint(side))] < 0;
    }
    if (and_)
    {
        int last = Find(block_1, int3(uint3(at_1) + uint3(int3(uint3(way) * uint3(int3((far < 0) ? int(0u - uint(far)) : int(uint(15) - uint(far))))))), smokePushConstants, tables);
        if (last >= 0)
        {
            return ((Flow(last, 0, smokePushConstants.axis, smokePushConstants, given, cells) * smokePushConstants.dt) / smokePushConstants.h) * Share(last, smokePushConstants.axis, smokePushConstants, tables, walls);
        }
    }
    return (WindOf(smokePushConstants.axis, given) * smokePushConstants.dt) / smokePushConstants.h;
}

static inline __attribute__((always_inline))
int Channels(constant SmokePushConstants& smokePushConstants)
{
    return int(uint(7) + uint(smokePushConstants.kinds));
}

static inline __attribute__((always_inline))
float Carried(int cell, int channel, float outside, constant SmokePushConstants& smokePushConstants, device carriedBlock& carried)
{
    int cell_1 = cell;
    int channel_1 = channel;
    float outside_1 = outside;
    if (cell_1 < 0)
    {
        return outside_1;
    }
    return carried.carried[int(uint(smokePushConstants.a) + uint(Place(cell_1, channel_1, Channels(smokePushConstants))))];
}

static inline __attribute__((always_inline))
float Slope(float before, float after)
{
    float before_1 = before;
    float after_1 = after;
    if ((before_1 * after_1) <= 0.0)
    {
        return 0.0;
    }
    float size = fast::min(abs(before_1 + after_1) * 0.5, fast::min(abs(before_1), abs(after_1)) * 2.0);
    return (before_1 > 0.0) ? size : (-size);
}

static inline __attribute__((always_inline))
float Flush(float value)
{
    float value_1 = value;
    return (abs(value_1) > 1.0000000036274937255387218471014e-15) ? value_1 : 0.0;
}

static inline __attribute__((always_inline))
void Carry(spvUnsafeArray<int, 5> there, spvUnsafeArray<float, 4> raw, int part, int from, int to, int airAt, constant SmokePushConstants& smokePushConstants, device givenBlock& given, device carriedBlock& carried)
{
    spvUnsafeArray<int, 5> there_1 = there;
    spvUnsafeArray<float, 4> raw_1 = raw;
    int part_1 = part;
    int from_1 = from;
    int to_1 = to;
    int airAt_1 = airAt;
    spvUnsafeArray<float, 5> air;
    air[0] = Carried(there_1[0], airAt_1, 1.0, smokePushConstants, carried);
    air[1] = Carried(there_1[1], airAt_1, 1.0, smokePushConstants, carried);
    air[2] = Carried(there_1[2], airAt_1, 1.0, smokePushConstants, carried);
    air[3] = Carried(there_1[3], airAt_1, 1.0, smokePushConstants, carried);
    air[4] = Carried(there_1[4], airAt_1, 1.0, smokePushConstants, carried);
    float less = fast::min((air[1] * 0.949999988079071044921875) / fast::max(fast::max(raw_1[1], 0.0) - fast::min(raw_1[0], 0.0), 9.9999996826552253889678874634872e-21), 1.0);
    float same = fast::min((air[2] * 0.949999988079071044921875) / fast::max(fast::max(raw_1[2], 0.0) - fast::min(raw_1[1], 0.0), 9.9999996826552253889678874634872e-21), 1.0);
    float more = fast::min((air[3] * 0.949999988079071044921875) / fast::max(fast::max(raw_1[3], 0.0) - fast::min(raw_1[2], 0.0), 9.9999996826552253889678874634872e-21), 1.0);
    float low = raw_1[1] * ((raw_1[1] > 0.0) ? less : same);
    float high = raw_1[2] * ((raw_1[2] > 0.0) ? same : more);
    float cond;
    if (low > 0.0)
    {
        cond = 0.5 * (1.0 - (low / air[1]));
    }
    else
    {
        cond = (-0.5) * (1.0 + (low / air[2]));
    }
    float lowLead = cond;
    float cond_1;
    if (high > 0.0)
    {
        cond_1 = 0.5 * (1.0 - (high / air[2]));
    }
    else
    {
        cond_1 = (-0.5) * (1.0 + (high / air[3]));
    }
    float highLead = cond_1;
    int own = there_1[2];
    int channel_limit = to_1;
    float cond_2;
    float cond_3;
    float cond_4;
    for (int channel = from_1; channel < channel_limit; channel = int(uint(channel) + uint(1)))
    {
        if (part_1 >= 0)
        {
            cond_2 = WindOf(part_1, given);
        }
        else
        {
            cond_2 = 0.0;
        }
        float outside = cond_2;
        float amount = Carried(own, channel, 0.0, smokePushConstants, carried);
        float v0 = Carried(there_1[0], channel, outside, smokePushConstants, carried) / air[0];
        float v1 = Carried(there_1[1], channel, outside, smokePushConstants, carried) / air[1];
        float v2 = amount / air[2];
        float v3 = Carried(there_1[3], channel, outside, smokePushConstants, carried) / air[3];
        float v4 = Carried(there_1[4], channel, outside, smokePushConstants, carried) / air[4];
        if (low > 0.0)
        {
            cond_3 = v1 + (Slope(v1 - v0, v2 - v1) * lowLead);
        }
        else
        {
            cond_3 = v2 + (Slope(v2 - v1, v3 - v2) * lowLead);
        }
        float into = low * cond_3;
        if (high > 0.0)
        {
            cond_4 = v2 + (Slope(v2 - v1, v3 - v2) * highLead);
        }
        else
        {
            cond_4 = v3 + (Slope(v3 - v2, v4 - v3) * highLead);
        }
        float from2 = high * cond_4;
        carried.carried[int(uint(smokePushConstants.b) + uint(Place(own, channel, Channels(smokePushConstants))))] = Flush(amount + (into - from2));
    }
    carried.carried[int(uint(smokePushConstants.b) + uint(Place(own, airAt_1, Channels(smokePushConstants))))] = air[2] + (low - high);
}

static inline __attribute__((always_inline))
void CarryAll(int block, int cell, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device givenBlock& given, device wallsBlock& walls, device carriedBlock& carried, device cellsBlock& cells)
{
    int block_1 = block;
    int cell_1 = cell;
    int3 at = Cell(cell_1);
    int3 way = Way(smokePushConstants.axis);
    spvUnsafeArray<int, 5> there;
    there[0] = Find(block_1, int3(uint3(at) - uint3(int3(uint3(way) * uint3(int3(2))))), smokePushConstants, tables);
    there[1] = Find(block_1, int3(uint3(at) - uint3(way)), smokePushConstants, tables);
    there[2] = int(uint(int(uint(block_1) * uint(4096))) + uint(cell_1));
    there[3] = Find(block_1, int3(uint3(at) + uint3(way)), smokePushConstants, tables);
    there[4] = Find(block_1, int3(uint3(at) + uint3(int3(uint3(way) * uint3(int3(2))))), smokePushConstants, tables);
    spvUnsafeArray<float, 4> push;
    push[0] = Push(block_1, there[1], int3(uint3(at) - uint3(way)), smokePushConstants, tables, given, walls, cells);
    push[1] = Push(block_1, there[2], at, smokePushConstants, tables, given, walls, cells);
    push[2] = Push(block_1, there[3], int3(uint3(at) + uint3(way)), smokePushConstants, tables, given, walls, cells);
    push[3] = Push(block_1, there[4], int3(uint3(at) + uint3(int3(uint3(way) * uint3(int3(2))))), smokePushConstants, tables, given, walls, cells);
    Carry(there, push, int(0u - uint(1)), 6, int(uint(6) + uint(smokePushConstants.kinds)), int(uint(6) + uint(smokePushConstants.kinds)), smokePushConstants, given, carried);
    int part_limit = 3;
    spvUnsafeArray<float, 4> raw;
    for (int part = 0; part < part_limit; part = int(uint(part) + uint(1)))
    {
        if (part == smokePushConstants.axis)
        {
            raw[0] = (push[0] + Push(block_1, there[0], int3(uint3(at) - uint3(int3(uint3(way) * uint3(int3(2))))), smokePushConstants, tables, given, walls, cells)) * 0.5;
            raw[1] = (push[1] + push[0]) * 0.5;
            raw[2] = (push[2] + push[1]) * 0.5;
            raw[3] = (push[3] + push[2]) * 0.5;
        }
        else
        {
            int3 back = int3(uint3(at) - uint3(Way(part)));
            raw[0] = (push[0] + Push(block_1, Find(block_1, int3(uint3(back) - uint3(way)), smokePushConstants, tables), int3(uint3(back) - uint3(way)), smokePushConstants, tables, given, walls, cells)) * 0.5;
            raw[1] = (push[1] + Push(block_1, Find(block_1, back, smokePushConstants, tables), back, smokePushConstants, tables, given, walls, cells)) * 0.5;
            raw[2] = (push[2] + Push(block_1, Find(block_1, int3(uint3(back) + uint3(way)), smokePushConstants, tables), int3(uint3(back) + uint3(way)), smokePushConstants, tables, given, walls, cells)) * 0.5;
            raw[3] = (push[3] + Push(block_1, Find(block_1, int3(uint3(back) + uint3(int3(uint3(way) * uint3(int3(2))))), smokePushConstants, tables), int3(uint3(back) + uint3(int3(uint3(way) * uint3(int3(2))))), smokePushConstants, tables, given, walls, cells)) * 0.5;
        }
        Carry(there, raw, part, part, int(uint(part) + uint(1)), int(uint(3) + uint(part)), smokePushConstants, given, carried);
    }
}

static inline __attribute__((always_inline))
float Openness(int cell, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device wallsBlock& walls)
{
    int cell_1 = cell;
    int own = tables.tables[int(uint(int(uint(smokePushConstants.slots) * uint(27))) + uint(cell_1 / 4096))];
    float cond;
    if (own < 0)
    {
        cond = 1.0;
    }
    else
    {
        cond = walls.walls[int(uint(int(uint(int(uint(int(uint(own) * uint(7))) + uint(6))) * uint(4096))) + uint(cell_1 - ((cell_1 / 4096) * 4096)))];
    }
    return cond;
}

static inline __attribute__((always_inline))
float3 Corner(int block, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables)
{
    int block_1 = block;
    return float3(float(tables.tables[int(uint(smokePushConstants.c) + uint(int(uint(block_1) * uint(3))))]), float(tables.tables[int(uint(int(uint(smokePushConstants.c) + uint(int(uint(block_1) * uint(3))))) + uint(1))]), float(tables.tables[int(uint(int(uint(smokePushConstants.c) + uint(int(uint(block_1) * uint(3))))) + uint(2))]));
}

static inline __attribute__((always_inline))
float Lattice(int which, int x, int y, int z, device givenBlock& given)
{
    int which_1 = which;
    int x_1 = x;
    int y_1 = y;
    int z_1 = z;
    return given.given[int(uint(int(uint(32) + uint(int(uint(int(uint(int(uint(int(uint(int(uint(which_1) * uint(32))) + uint(z_1))) * uint(32))) + uint(y_1))) * uint(32))))) + uint(x_1))];
}

static inline __attribute__((always_inline))
float Stirred(float3 place, int which, device givenBlock& given)
{
    float3 place_1 = place;
    int which_1 = which;
    float3 low = floor(place_1);
    float3 far = place_1 - low;
    float3 share = (far * far) * (float3(3.0) - (far * float3(2.0)));
    int x = int(low.x) & 31;
    int y = int(low.y) & 31;
    int z = int(low.z) & 31;
    int i = int(uint(x) + uint(1)) & 31;
    int j = int(uint(y) + uint(1)) & 31;
    int k = int(uint(z) + uint(1)) & 31;
    float near2 = mix(mix(Lattice(which_1, x, y, z, given), Lattice(which_1, i, y, z, given), share.x), mix(Lattice(which_1, x, j, z, given), Lattice(which_1, i, j, z, given), share.x), share.y);
    float far2 = mix(mix(Lattice(which_1, x, y, k, given), Lattice(which_1, i, y, k, given), share.x), mix(Lattice(which_1, x, j, k, given), Lattice(which_1, i, j, k, given), share.x), share.y);
    return mix(near2, far2, share.z);
}

static inline __attribute__((always_inline))
int Hottest()
{
    return 14;
}

static inline __attribute__((always_inline))
void Pour(int entry, int cell, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device givenBlock& given, device wallsBlock& walls, device coversBlock& covers, device cellsBlock& cells)
{
    int entry_1 = entry;
    int cell_1 = cell;
    int block = tables.tables[int(uint(smokePushConstants.a) + uint(entry_1))];
    if (block < 0)
    {
        return;
    }
    float share = covers.covers[int(uint(int(uint(int(uint(smokePushConstants.b) + uint(entry_1))) * uint(4096))) + uint(cell_1))] * Openness(int(uint(int(uint(block) * uint(4096))) + uint(cell_1)), smokePushConstants, tables, walls);
    if (share <= 0.0)
    {
        return;
    }
    if (smokePushConstants.p4 > 0.0)
    {
        int3 at = Cell(cell_1);
        float scale = as_type<float>(smokePushConstants.d);
        float3 place = ((Corner(block, smokePushConstants, tables) + float3(0.5, float(at.y) + 0.5, float(at.z) + 0.5)) * float3(scale)) + float3(float(at.x) * scale, smokePushConstants.time * 5.0, smokePushConstants.time * 7.0);
        float lump = (Stirred(place, 0, given) * 2.0) + 0.5;
        share *= (1.0 - ((1.0 - fast::clamp(lump, 0.0, 1.0)) * smokePushConstants.p4));
    }
    int from = int(uint(int(uint(block) * uint(4096))) + uint(cell_1));
    int of = int(uint(7) + uint(smokePushConstants.kinds));
    float smoke = share * smokePushConstants.p0;
    cells.cells[Place(from, 6, of)] += smoke;
    cells.cells[Place(from, 7, of)] += (share * smokePushConstants.p1);
    cells.cells[Place(from, 8, of)] = fast::max(cells.cells[Place(from, 8, of)], fast::min(share * smokePushConstants.p2, given.given[Hottest()]));
    cells.cells[Place(from, int(uint(6) + uint(smokePushConstants.kinds)), of)] += (share * smokePushConstants.p3);
    if (smokePushConstants.kinds > 4)
    {
        cells.cells[Place(from, 10, of)] += (smoke * smokePushConstants.p5);
        cells.cells[Place(from, 11, of)] += (smoke * smokePushConstants.p6);
        cells.cells[Place(from, 12, of)] += (smoke * smokePushConstants.p7);
    }
}

static inline __attribute__((always_inline))
int Burning()
{
    return 9;
}

static inline __attribute__((always_inline))
int Ignition()
{
    return 8;
}

static inline __attribute__((always_inline))
int Fading()
{
    return 4;
}

static inline __attribute__((always_inline))
int Soot()
{
    return 11;
}

static inline __attribute__((always_inline))
int BurningHeat()
{
    return 10;
}

static inline __attribute__((always_inline))
int Mixing()
{
    return 3;
}

static inline __attribute__((always_inline))
int Cooling()
{
    return 2;
}

static inline __attribute__((always_inline))
int FlameTime()
{
    return 13;
}

static inline __attribute__((always_inline))
int Expansion()
{
    return 12;
}

static inline __attribute__((always_inline))
void Burn(int cell, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device givenBlock& given, device wallsBlock& walls, device cellsBlock& cells)
{
    int cell_1 = cell;
    int of = int(uint(7) + uint(smokePushConstants.kinds));
    float most = given.given[Burning()] * smokePushConstants.dt;
    float heat = cells.cells[Place(cell_1, 8, of)];
    float fuel = cells.cells[Place(cell_1, 7, of)];
    float burned = (heat >= given.given[Ignition()]) ? fast::min(fuel, most) : 0.0;
    float thinner = 1.0 / (1.0 + (given.given[Fading()] * smokePushConstants.dt));
    cells.cells[Place(cell_1, 7, of)] = fuel - burned;
    cells.cells[Place(cell_1, 6, of)] = (cells.cells[Place(cell_1, 6, of)] + (burned * given.given[Soot()])) * thinner;
    int part_limit = smokePushConstants.kinds;
    for (int part = 4; part < part_limit; part = int(uint(part) + uint(1)))
    {
        cells.cells[Place(cell_1, int(uint(6) + uint(part)), of)] = (cells.cells[Place(cell_1, int(uint(6) + uint(part)), of)] + ((burned * given.given[Soot()]) * 0.02999999932944774627685546875)) * thinner;
    }
    float hot = fast::min(heat + (burned * given.given[BurningHeat()]), given.given[Hottest()]);
    float glow = hot * 0.001000000047497451305389404296875;
    cells.cells[Place(cell_1, 8, of)] = (hot / (1.0 + (given.given[Mixing()] * smokePushConstants.dt))) / (1.0 + (((glow * glow) * glow) * ((given.given[Cooling()] * smokePushConstants.dt) * 0.001000000047497451305389404296875)));
    float lit = fast::min(burned * (4.0 / fast::max(most, 9.999999717180685365747194737196e-10)), 1.0);
    cells.cells[Place(cell_1, 9, of)] = fast::max(cells.cells[Place(cell_1, 9, of)] - (smokePushConstants.dt / given.given[FlameTime()]), lit);
    cells.cells[Place(cell_1, int(uint(6) + uint(smokePushConstants.kinds)), of)] += ((burned * Openness(cell_1, smokePushConstants, tables, walls)) * (given.given[Expansion()] / smokePushConstants.dt));
}

static inline __attribute__((always_inline))
float Middle(int block, int3 at, int part, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device givenBlock& given, device cellsBlock& cells)
{
    int block_1 = block;
    int3 at_1 = at;
    int part_1 = part;
    return (Flow(Find(block_1, at_1, smokePushConstants, tables), 0, part_1, smokePushConstants, given, cells) + Flow(Find(block_1, int3(uint3(at_1) + uint3(Way(part_1))), smokePushConstants, tables), 0, part_1, smokePushConstants, given, cells)) * 0.5;
}

static inline __attribute__((always_inline))
void Turns(int block, int cell, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device givenBlock& given, device carriedBlock& carried, device cellsBlock& cells)
{
    int block_1 = block;
    int cell_1 = cell;
    int3 at = Cell(cell_1);
    int3 x = int3(1, 0, 0);
    int3 y = int3(0, 1, 0);
    int3 z = int3(0, 0, 1);
    float half_ = 0.5 / smokePushConstants.h;
    float3 turn = float3(((Middle(block_1, int3(uint3(at) + uint3(y)), 2, smokePushConstants, tables, given, cells) - Middle(block_1, int3(uint3(at) - uint3(y)), 2, smokePushConstants, tables, given, cells)) - (Middle(block_1, int3(uint3(at) + uint3(z)), 1, smokePushConstants, tables, given, cells) - Middle(block_1, int3(uint3(at) - uint3(z)), 1, smokePushConstants, tables, given, cells))) * half_, ((Middle(block_1, int3(uint3(at) + uint3(z)), 0, smokePushConstants, tables, given, cells) - Middle(block_1, int3(uint3(at) - uint3(z)), 0, smokePushConstants, tables, given, cells)) - (Middle(block_1, int3(uint3(at) + uint3(x)), 2, smokePushConstants, tables, given, cells) - Middle(block_1, int3(uint3(at) - uint3(x)), 2, smokePushConstants, tables, given, cells))) * half_, ((Middle(block_1, int3(uint3(at) + uint3(x)), 1, smokePushConstants, tables, given, cells) - Middle(block_1, int3(uint3(at) - uint3(x)), 1, smokePushConstants, tables, given, cells)) - (Middle(block_1, int3(uint3(at) + uint3(y)), 0, smokePushConstants, tables, given, cells) - Middle(block_1, int3(uint3(at) - uint3(y)), 0, smokePushConstants, tables, given, cells))) * half_);
    int to = int(uint(int(uint(smokePushConstants.a) + uint(int(uint(int(uint(block_1) * uint(4))) * uint(4096))))) + uint(cell_1));
    carried.carried[to] = turn.x;
    carried.carried[int(uint(to) + uint(4096))] = turn.y;
    carried.carried[int(uint(to) + uint(8192))] = turn.z;
    carried.carried[int(uint(to) + uint(12288))] = length(turn);
}

static inline __attribute__((always_inline))
int TurbulenceSize()
{
    return 7;
}

static inline __attribute__((always_inline))
int Swirl()
{
    return 5;
}

static inline __attribute__((always_inline))
int Weight()
{
    return 1;
}

static inline __attribute__((always_inline))
int Rise()
{
    return 0;
}

static inline __attribute__((always_inline))
int Gravity()
{
    return 16;
}

static inline __attribute__((always_inline))
int Turbulence()
{
    return 6;
}

static inline __attribute__((always_inline))
float Turn(int cell, int channel, constant SmokePushConstants& smokePushConstants, device carriedBlock& carried)
{
    int cell_1 = cell;
    int channel_1 = channel;
    if (cell_1 < 0)
    {
        return 0.0;
    }
    return carried.carried[int(uint(smokePushConstants.a) + uint(Place(cell_1, channel_1, 4)))];
}

static inline __attribute__((always_inline))
float Curl(int block, int3 at, int part, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device carriedBlock& carried)
{
    int block_1 = block;
    int3 at_1 = at;
    int part_1 = part;
    int cell = Find(block_1, at_1, smokePushConstants, tables);
    if (cell < 0)
    {
        return 0.0;
    }
    float3 way = float3(Turn(Find(block_1, int3(uint3(at_1) + uint3(int3(1, 0, 0))), smokePushConstants, tables), 3, smokePushConstants, carried) - Turn(Find(block_1, int3(uint3(at_1) - uint3(int3(1, 0, 0))), smokePushConstants, tables), 3, smokePushConstants, carried), Turn(Find(block_1, int3(uint3(at_1) + uint3(int3(0, 1, 0))), smokePushConstants, tables), 3, smokePushConstants, carried) - Turn(Find(block_1, int3(uint3(at_1) - uint3(int3(0, 1, 0))), smokePushConstants, tables), 3, smokePushConstants, carried), Turn(Find(block_1, int3(uint3(at_1) + uint3(int3(0, 0, 1))), smokePushConstants, tables), 3, smokePushConstants, carried) - Turn(Find(block_1, int3(uint3(at_1) - uint3(int3(0, 0, 1))), smokePushConstants, tables), 3, smokePushConstants, carried));
    float3 push = cross(way, float3(Turn(cell, 0, smokePushConstants, carried), Turn(cell, 1, smokePushConstants, carried), Turn(cell, 2, smokePushConstants, carried))) / float3(length(way) + 9.9999999747524270787835121154785e-07);
    return (part_1 == 0) ? push.x : ((part_1 == 1) ? push.y : push.z);
}

static inline __attribute__((always_inline))
int Fastest()
{
    return 15;
}

static inline __attribute__((always_inline))
void Force(int block, int cell, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device givenBlock& given, device carriedBlock& carried, device cellsBlock& cells)
{
    int block_1 = block;
    int cell_1 = cell;
    int3 at = Cell(cell_1);
    int own = int(uint(int(uint(block_1) * uint(4096))) + uint(cell_1));
    float scale = smokePushConstants.h / given.given[TurbulenceSize()];
    float curling = ((given.given[Swirl()] * 10.0) * smokePushConstants.dt) * smokePushConstants.h;
    int part_limit = 3;
    for (int part = 0; part < part_limit; part = int(uint(part) + uint(1)))
    {
        int before = Find(block_1, int3(uint3(at) - uint3(Way(part))), smokePushConstants, tables);
        float thick = (Stuff(own, 0, smokePushConstants, cells) + Stuff(before, 0, smokePushConstants, cells)) * 0.5;
        float hot = (Stuff(own, 2, smokePushConstants, cells) + Stuff(before, 2, smokePushConstants, cells)) * 0.5;
        float speed = Flow(own, 0, part, smokePushConstants, given, cells) + ((((fast::min(thick, 100.0) * given.given[Weight()]) - (hot * (given.given[Rise()] / 293.0))) * given.given[int(uint(Gravity()) + uint(part))]) * smokePushConstants.dt);
        float there = fast::min((thick * 4.0) + (hot * 0.004999999888241291046142578125), 1.0);
        if ((given.given[Turbulence()] > 0.0) && (there > 0.0))
        {
            float3 line = Corner(block_1, smokePushConstants, tables) + float3(0.0, float(at.y), float(at.z));
            float3 place = (line * float3(scale)) + (float3(0.310000002384185791015625, 0.769999980926513671875, 1.2999999523162841796875) * float3(smokePushConstants.time * 0.699999988079071044921875));
            float3 along = float3(float(at.x) * scale, 0.0, 0.0);
            speed += (((there * (Stirred(place + along, part, given) + (Stirred((place * float3(2.099999904632568359375)) + (along * float3(2.099999904632568359375)), part, given) * 0.5))) * given.given[Turbulence()]) * smokePushConstants.dt);
        }
        if (curling > 0.0)
        {
            speed += (((Curl(block_1, at, part, smokePushConstants, tables, carried) + Curl(block_1, int3(uint3(at) - uint3(Way(part))), part, smokePushConstants, tables, carried)) * 0.5) * curling);
        }
        cells.cells[Place(own, int(uint(3) + uint(part)), int(uint(7) + uint(smokePushConstants.kinds)))] = fast::clamp(speed, -given.given[Fastest()], given.given[Fastest()]);
    }
}

static inline __attribute__((always_inline))
float WallFlow(int cell, int part, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device wallsBlock& walls)
{
    int cell_1 = cell;
    int part_1 = part;
    int own = tables.tables[int(uint(int(uint(smokePushConstants.slots) * uint(27))) + uint(cell_1 / 4096))];
    if (own < 0)
    {
        return 0.0;
    }
    return walls.walls[int(uint(int(uint(int(uint(int(uint(int(uint(own) * uint(7))) + uint(3))) + uint(part_1))) * uint(4096))) + uint(cell_1 - ((cell_1 / 4096) * 4096)))];
}

static inline __attribute__((always_inline))
float Through(int cell, int part, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device givenBlock& given, device wallsBlock& walls, device cellsBlock& cells)
{
    int cell_1 = cell;
    int part_1 = part;
    if (cell_1 < 0)
    {
        return 0.0;
    }
    float share = Share(cell_1, part_1, smokePushConstants, tables, walls);
    float speed = Flow(cell_1, 1, part_1, smokePushConstants, given, cells);
    float cond;
    if (share < 1.0)
    {
        cond = (speed * share) + (WallFlow(cell_1, part_1, smokePushConstants, tables, walls) * (1.0 - share));
    }
    else
    {
        cond = speed;
    }
    return cond;
}

static inline __attribute__((always_inline))
float Over(int block, int cell, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device givenBlock& given)
{
    int block_1 = block;
    int cell_1 = cell;
    int own = tables.tables[int(uint(smokePushConstants.rough) + uint(block_1))];
    float cond;
    if (own < 0)
    {
        cond = 1.0 / (smokePushConstants.open * 6.0);
    }
    else
    {
        cond = given.given[int(uint(int(uint(int(uint(smokePushConstants.weights) + uint(int(uint(own) * uint(32768))))) + uint(28672))) + uint(cell_1))];
    }
    return cond;
}

static inline __attribute__((always_inline))
float Vector(int from, int cell, device pressedBlock& pressed)
{
    int from_1 = from;
    int cell_1 = cell;
    float cond;
    if (cell_1 < 0)
    {
        cond = 0.0;
    }
    else
    {
        cond = pressed.pressed[int(uint(from_1) + uint(cell_1))];
    }
    return cond;
}

static inline __attribute__((always_inline))
float2 Applied(int block, int cell, int from, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device givenBlock& given, device pressedBlock& pressed)
{
    int block_1 = block;
    int cell_1 = cell;
    int from_1 = from;
    int3 at = Cell(cell_1);
    float x0 = Vector(from_1, Find(block_1, int3(uint3(at) - uint3(int3(1, 0, 0))), smokePushConstants, tables), pressed);
    float x1 = Vector(from_1, Find(block_1, int3(uint3(at) + uint3(int3(1, 0, 0))), smokePushConstants, tables), pressed);
    float y0 = Vector(from_1, Find(block_1, int3(uint3(at) - uint3(int3(0, 1, 0))), smokePushConstants, tables), pressed);
    float y1 = Vector(from_1, Find(block_1, int3(uint3(at) + uint3(int3(0, 1, 0))), smokePushConstants, tables), pressed);
    float z0 = Vector(from_1, Find(block_1, int3(uint3(at) - uint3(int3(0, 0, 1))), smokePushConstants, tables), pressed);
    float z1 = Vector(from_1, Find(block_1, int3(uint3(at) + uint3(int3(0, 0, 1))), smokePushConstants, tables), pressed);
    float middle = pressed.pressed[int(uint(int(uint(from_1) + uint(int(uint(block_1) * uint(4096))))) + uint(cell_1))];
    int own = tables.tables[int(uint(smokePushConstants.rough) + uint(block_1))];
    if (own < 0)
    {
        return float2(((middle * 6.0) - (((x0 + x1) + (y0 + y1)) + (z0 + z1))) * smokePushConstants.open, 1.0 / (smokePushConstants.open * 6.0));
    }
    int w = int(uint(int(uint(smokePushConstants.weights) + uint(int(uint(own) * uint(32768))))) + uint(cell_1));
    float about = (((((given.given[w] * x0) + (given.given[int(uint(w) + uint(4096))] * x1)) + (given.given[int(uint(w) + uint(8192))] * y0)) + (given.given[int(uint(w) + uint(12288))] * y1)) + (given.given[int(uint(w) + uint(16384))] * z0)) + (given.given[int(uint(w) + uint(20480))] * z1);
    return float2((given.given[int(uint(w) + uint(24576))] * middle) - about, given.given[int(uint(w) + uint(28672))]);
}

static inline __attribute__((always_inline))
float Gathered(int block, int cell, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device pressedBlock& pressed)
{
    int block_1 = block;
    int cell_1 = cell;
    int3 at = Cell(cell_1);
    int fine = tables.tables[int(uint(int(uint(int(uint(int(uint(smokePushConstants.d) + uint(int(uint(block_1) * uint(8))))) + uint(int(uint(at.z / 8) * uint(4))))) + uint(int(uint(at.y / 8) * uint(2))))) + uint(at.x / 8))];
    if (fine < 0)
    {
        return 0.0;
    }
    int from = int(uint(int(uint(int(uint(smokePushConstants.a) + uint(int(uint(fine) * uint(4096))))) + uint(int(uint(int(uint(int(uint(int(uint(at.z - ((at.z / 8) * 8)) * uint(2))) * uint(16))) + uint(int(uint(at.y - ((at.y / 8) * 8)) * uint(2))))) * uint(16))))) + uint(int(uint(at.x - ((at.x / 8) * 8)) * uint(2))));
    return (((pressed.pressed[from] + pressed.pressed[int(uint(from) + uint(1))]) + (pressed.pressed[int(uint(from) + uint(16))] + pressed.pressed[int(uint(from) + uint(17))])) + (pressed.pressed[int(uint(from) + uint(256))] + pressed.pressed[int(uint(from) + uint(257))])) + (pressed.pressed[int(uint(from) + uint(272))] + pressed.pressed[int(uint(from) + uint(273))]);
}

static inline __attribute__((always_inline))
void Main(uint3 id, constant SmokePushConstants& smokePushConstants, device tablesBlock& tables, device givenBlock& given, device wallsBlock& walls, device coversBlock& covers, device carriedBlock& carried, device cellsBlock& cells, device pressedBlock& pressed, device factsBlock& facts)
{
    uint3 id_1 = id;
    int number = int(uint(int(uint(int(id_1.y)) * uint(2048))) + uint(int(id_1.x)));
    if (smokePushConstants.stage == 20)
    {
        if (number == 0)
        {
            All(smokePushConstants, facts);
        }
        return;
    }
    if (smokePushConstants.stage == 19)
    {
        if (number < smokePushConstants.count)
        {
            Fold(int(uint(smokePushConstants.first) + uint(number)), smokePushConstants, facts);
        }
        return;
    }
    if (((smokePushConstants.stage == 17) || (smokePushConstants.stage == 18)) || (smokePushConstants.stage == 24))
    {
        if (number < int(uint(smokePushConstants.count) * uint(64)))
        {
            Row(int(uint(smokePushConstants.first) + uint(number / 64)), number - ((number / 64) * 64), smokePushConstants, given, cells, pressed, facts);
        }
        return;
    }
    if (number >= int(uint(smokePushConstants.count) * uint(4096)))
    {
        return;
    }
    int block = int(uint(smokePushConstants.first) + uint(number / 4096));
    int cell = number - ((number / 4096) * 4096);
    int own = int(uint(int(uint(block) * uint(4096))) + uint(cell));
    int of = int(uint(7) + uint(smokePushConstants.kinds));
    if (smokePushConstants.stage == 0)
    {
        int old = tables.tables[int(uint(smokePushConstants.d) + uint(block))];
        int part_limit = int(uint(3) + uint(smokePushConstants.kinds));
        float cond;
        float cond_1;
        for (int part = 0; part < part_limit; part = int(uint(part) + uint(1)))
        {
            int from = (part < 3) ? part : int(uint(part) + uint(3));
            if (old < 0)
            {
                if (part < 3)
                {
                    cond_1 = WindOf(part, given);
                }
                else
                {
                    cond_1 = 0.0;
                }
                cond = cond_1;
            }
            else
            {
                cond = cells.cells[Place(int(uint(int(uint(old) * uint(4096))) + uint(cell)), from, of)];
            }
            carried.carried[Place(own, part, int(uint(4) + uint(smokePushConstants.kinds)))] = cond;
        }
        float cond_2;
        if (old < 0)
        {
            cond_2 = 0.0;
        }
        else
        {
            cond_2 = pressed.pressed[int(uint(int(uint(smokePushConstants.b) + uint(int(uint(old) * uint(4096))))) + uint(cell))];
        }
        carried.carried[Place(own, int(uint(3) + uint(smokePushConstants.kinds)), int(uint(4) + uint(smokePushConstants.kinds)))] = cond_2;
    }
    else
    {
        if (smokePushConstants.stage == 1)
        {
            int part_1_limit = int(uint(3) + uint(smokePushConstants.kinds));
            for (int part_1 = 0; part_1 < part_1_limit; part_1 = int(uint(part_1) + uint(1)))
            {
                cells.cells[Place(own, (part_1 < 3) ? part_1 : int(uint(part_1) + uint(3)), of)] = carried.carried[Place(own, part_1, int(uint(4) + uint(smokePushConstants.kinds)))];
            }
            pressed.pressed[int(uint(smokePushConstants.b) + uint(own))] = carried.carried[Place(own, int(uint(3) + uint(smokePushConstants.kinds)), int(uint(4) + uint(smokePushConstants.kinds)))];
        }
        else
        {
            if (smokePushConstants.stage == 2)
            {
                int part_2_limit = 3;
                for (int part_2 = 0; part_2 < part_2_limit; part_2 = int(uint(part_2) + uint(1)))
                {
                    cells.cells[Place(own, part_2, of)] *= smokePushConstants.p0;
                    carried.carried[int(uint(smokePushConstants.a) + uint(Place(own, part_2, of)))] = cells.cells[Place(own, part_2, of)];
                    carried.carried[int(uint(smokePushConstants.a) + uint(Place(own, int(uint(3) + uint(part_2)), of)))] = 1.0;
                }
                int kind_limit = smokePushConstants.kinds;
                for (int kind = 0; kind < kind_limit; kind = int(uint(kind) + uint(1)))
                {
                    carried.carried[int(uint(smokePushConstants.a) + uint(Place(own, int(uint(6) + uint(kind)), of)))] = Stuff(own, kind, smokePushConstants, cells);
                }
                carried.carried[int(uint(smokePushConstants.a) + uint(Place(own, int(uint(6) + uint(smokePushConstants.kinds)), of)))] = 1.0;
            }
            else
            {
                if (smokePushConstants.stage == 3)
                {
                    CarryAll(block, cell, smokePushConstants, tables, given, walls, carried, cells);
                }
                else
                {
                    if (smokePushConstants.stage == 4)
                    {
                        int part_3_limit = 3;
                        for (int part_3 = 0; part_3 < part_3_limit; part_3 = int(uint(part_3) + uint(1)))
                        {
                            cells.cells[Place(own, part_3, of)] = carried.carried[int(uint(smokePushConstants.a) + uint(Place(own, part_3, of)))] / carried.carried[int(uint(smokePushConstants.a) + uint(Place(own, int(uint(3) + uint(part_3)), of)))];
                        }
                        float air = carried.carried[int(uint(smokePushConstants.a) + uint(Place(own, int(uint(6) + uint(smokePushConstants.kinds)), of)))];
                        int kind_1_limit = smokePushConstants.kinds;
                        for (int kind_1 = 0; kind_1 < kind_1_limit; kind_1 = int(uint(kind_1) + uint(1)))
                        {
                            float value = carried.carried[int(uint(smokePushConstants.a) + uint(Place(own, int(uint(6) + uint(kind_1)), of)))];
                            cells.cells[Place(own, int(uint(6) + uint(kind_1)), of)] = fast::max(((kind_1 == 2) || (kind_1 == 3)) ? (value / air) : value, 0.0);
                        }
                        cells.cells[Place(own, int(uint(6) + uint(smokePushConstants.kinds)), of)] = 0.0;
                    }
                    else
                    {
                        if (smokePushConstants.stage == 5)
                        {
                            Pour(block, cell, smokePushConstants, tables, given, walls, covers, cells);
                        }
                        else
                        {
                            if (smokePushConstants.stage == 6)
                            {
                                Burn(own, smokePushConstants, tables, given, walls, cells);
                            }
                            else
                            {
                                if (smokePushConstants.stage == 7)
                                {
                                    Turns(block, cell, smokePushConstants, tables, given, carried, cells);
                                }
                                else
                                {
                                    if (smokePushConstants.stage == 8)
                                    {
                                        Force(block, cell, smokePushConstants, tables, given, carried, cells);
                                    }
                                    else
                                    {
                                        if (smokePushConstants.stage == 9)
                                        {
                                            int there = tables.tables[int(uint(smokePushConstants.a) + uint(block))];
                                            float cond_3;
                                            if (there < 0)
                                            {
                                                cond_3 = 0.0;
                                            }
                                            else
                                            {
                                                cond_3 = covers.covers[int(uint(int(uint(int(uint(smokePushConstants.b) + uint(block))) * uint(4096))) + uint(cell))];
                                            }
                                            float share = cond_3;
                                            if (share > 0.0)
                                            {
                                                int to = int(uint(int(uint(there) * uint(4096))) + uint(cell));
                                                cells.cells[Place(to, 3, of)] = mix(cells.cells[Place(to, 3, of)], smokePushConstants.p0, share);
                                                cells.cells[Place(to, 4, of)] = mix(cells.cells[Place(to, 4, of)], smokePushConstants.p1, share);
                                                cells.cells[Place(to, 5, of)] = mix(cells.cells[Place(to, 5, of)], smokePushConstants.p2, share);
                                            }
                                        }
                                        else
                                        {
                                            if (smokePushConstants.stage == 10)
                                            {
                                                int3 at = Cell(cell);
                                                float made = cells.cells[Place(own, int(uint(6) + uint(smokePushConstants.kinds)), of)] * smokePushConstants.h;
                                                made -= (Through(Find(block, int3(uint3(at) + uint3(int3(1, 0, 0))), smokePushConstants, tables), 0, smokePushConstants, tables, given, walls, cells) - Through(own, 0, smokePushConstants, tables, given, walls, cells));
                                                made -= (Through(Find(block, int3(uint3(at) + uint3(int3(0, 1, 0))), smokePushConstants, tables), 1, smokePushConstants, tables, given, walls, cells) - Through(own, 1, smokePushConstants, tables, given, walls, cells));
                                                made -= (Through(Find(block, int3(uint3(at) + uint3(int3(0, 0, 1))), smokePushConstants, tables), 2, smokePushConstants, tables, given, walls, cells) - Through(own, 2, smokePushConstants, tables, given, walls, cells));
                                                pressed.pressed[int(uint(smokePushConstants.c) + uint(own))] = made;
                                            }
                                            else
                                            {
                                                if (smokePushConstants.stage == 11)
                                                {
                                                    pressed.pressed[int(uint(smokePushConstants.c) + uint(own))] = (pressed.pressed[int(uint(smokePushConstants.b) + uint(own))] * Over(block, cell, smokePushConstants, tables, given)) * 0.85000002384185791015625;
                                                }
                                                else
                                                {
                                                    if (smokePushConstants.stage == 12)
                                                    {
                                                        float2 made_1 = Applied(block, cell, smokePushConstants.a, smokePushConstants, tables, given, pressed);
                                                        pressed.pressed[int(uint(smokePushConstants.c) + uint(own))] = (made_1.y > 0.0) ? made_1.x : 0.0;
                                                    }
                                                    else
                                                    {
                                                        if (smokePushConstants.stage == 13)
                                                        {
                                                            float2 made_2 = Applied(block, cell, smokePushConstants.a, smokePushConstants, tables, given, pressed);
                                                            float cond_4;
                                                            if (made_2.y > 0.0)
                                                            {
                                                                cond_4 = pressed.pressed[int(uint(smokePushConstants.b) + uint(own))] - made_2.x;
                                                            }
                                                            else
                                                            {
                                                                cond_4 = 0.0;
                                                            }
                                                            pressed.pressed[int(uint(smokePushConstants.c) + uint(own))] = cond_4;
                                                        }
                                                        else
                                                        {
                                                            if (smokePushConstants.stage == 14)
                                                            {
                                                                float2 made_3 = Applied(block, cell, smokePushConstants.a, smokePushConstants, tables, given, pressed);
                                                                pressed.pressed[int(uint(smokePushConstants.c) + uint(own))] = pressed.pressed[int(uint(smokePushConstants.a) + uint(own))] + (((pressed.pressed[int(uint(smokePushConstants.b) + uint(own))] - made_3.x) * made_3.y) * 0.85000002384185791015625);
                                                            }
                                                            else
                                                            {
                                                                if (smokePushConstants.stage == 15)
                                                                {
                                                                    pressed.pressed[int(uint(smokePushConstants.c) + uint(own))] = Gathered(block, cell, smokePushConstants, tables, pressed);
                                                                }
                                                                else
                                                                {
                                                                    if (smokePushConstants.stage == 16)
                                                                    {
                                                                        int3 at_1 = Cell(cell);
                                                                        if (Over(block, cell, smokePushConstants, tables, given) > 0.0)
                                                                        {
                                                                            pressed.pressed[int(uint(smokePushConstants.c) + uint(own))] += pressed.pressed[int(uint(int(uint(int(uint(smokePushConstants.a) + uint(tables.tables[int(uint(smokePushConstants.d) + uint(block))]))) + uint(int(uint(int(uint(int(uint(at_1.z / 2) * uint(16))) + uint(at_1.y / 2))) * uint(16))))) + uint(at_1.x / 2))];
                                                                        }
                                                                    }
                                                                    else
                                                                    {
                                                                        if (smokePushConstants.stage == 21)
                                                                        {
                                                                            pressed.pressed[int(uint(smokePushConstants.c) + uint(own))] += ((pressed.pressed[int(uint(smokePushConstants.a) + uint(own))] * facts.facts[1]) * smokePushConstants.p0);
                                                                        }
                                                                        else
                                                                        {
                                                                            if (smokePushConstants.stage == 22)
                                                                            {
                                                                                pressed.pressed[int(uint(smokePushConstants.c) + uint(own))] = pressed.pressed[int(uint(smokePushConstants.a) + uint(own))] + (pressed.pressed[int(uint(smokePushConstants.c) + uint(own))] * facts.facts[2]);
                                                                            }
                                                                            else
                                                                            {
                                                                                if (smokePushConstants.stage == 23)
                                                                                {
                                                                                    int3 at_2 = Cell(cell);
                                                                                    float here = pressed.pressed[int(uint(smokePushConstants.a) + uint(own))];
                                                                                    int part_4_limit = 3;
                                                                                    float cond_5;
                                                                                    for (int part_4 = 0; part_4 < part_4_limit; part_4 = int(uint(part_4) + uint(1)))
                                                                                    {
                                                                                        float speed = Flow(own, 1, part_4, smokePushConstants, given, cells) - (here - Vector(smokePushConstants.a, Find(block, int3(uint3(at_2) - uint3(Way(part_4))), smokePushConstants, tables), pressed));
                                                                                        if (Share(own, part_4, smokePushConstants, tables, walls) > 0.0)
                                                                                        {
                                                                                            cond_5 = speed;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            cond_5 = WallFlow(own, part_4, smokePushConstants, tables, walls);
                                                                                        }
                                                                                        cells.cells[Place(own, part_4, of)] = cond_5;
                                                                                    }
                                                                                }
                                                                                else
                                                                                {
                                                                                    if (smokePushConstants.stage == 25)
                                                                                    {
                                                                                        pressed.pressed[int(uint(smokePushConstants.c) + uint(own))] = pressed.pressed[int(uint(smokePushConstants.a) + uint(own))];
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}

kernel void main0(device spvDescriptorSetBuffer0& spvDescriptorSet0 [[buffer(0)]], constant SmokePushConstants& smokePushConstants [[buffer(8)]], uint3 gl_GlobalInvocationID [[thread_position_in_grid]], uint3 spvDispatchBase [[grid_origin]])
{
    spvDispatchBase /= uint3(8, 8, 1);
    gl_GlobalInvocationID += spvDispatchBase * uint3(8, 8, 1);
    Main(gl_GlobalInvocationID, smokePushConstants, (*spvDescriptorSet0.tables), (*spvDescriptorSet0.given), (*spvDescriptorSet0.walls), (*spvDescriptorSet0.covers), (*spvDescriptorSet0.carried), (*spvDescriptorSet0.cells), (*spvDescriptorSet0.pressed), (*spvDescriptorSet0.facts));
}

