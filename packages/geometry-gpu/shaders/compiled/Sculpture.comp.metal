// Sculpture.comp: MSL 3.2, function main0, workgroup 8 x 8 x 1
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

struct SculpturePushConstants
{
    int stage;
    int begin;
    int count;
    int sizeX;
    int sizeY;
    int sizeZ;
    int firstX;
    int firstY;
    int firstZ;
    float h;
    float band;
    int at;
    int other;
};

struct workBlock
{
    int work[1];
};

struct brushesBlock
{
    float brushes[1];
};

struct statesBlock
{
    int states[1];
};

struct samplesBlock
{
    float samples[1];
};

struct rowsBlock
{
    uint rows[1];
};

struct cellsBlock
{
    uint cells[1];
};

struct resultsBlock
{
    uint results[1];
};

struct cornersBlock
{
    float corners[1];
};

struct indicesBlock
{
    uint indices[1];
};

struct CellValues
{
    float4 low;
    float4 high;
};

struct spvDescriptorSetBuffer0
{
    device workBlock* work [[id(0)]];
    device brushesBlock* brushes [[id(1)]];
    device statesBlock* states [[id(2)]];
    device samplesBlock* samples [[id(3)]];
    device rowsBlock* rows [[id(4)]];
    device cellsBlock* cells [[id(5)]];
    device resultsBlock* results [[id(6)]];
    device cornersBlock* corners [[id(7)]];
    device indicesBlock* indices [[id(8)]];
};

static inline __attribute__((always_inline))
int3 Block(int block, constant SculpturePushConstants& sculpturePushConstants)
{
    int block_1 = block;
    int _93 = block_1 / sculpturePushConstants.sizeX;
    return int3(block_1 - ((block_1 / sculpturePushConstants.sizeX) * sculpturePushConstants.sizeX), _93 - ((_93 / sculpturePushConstants.sizeY) * sculpturePushConstants.sizeY), block_1 / int(uint(sculpturePushConstants.sizeX) * uint(sculpturePushConstants.sizeY)));
}

static inline __attribute__((always_inline))
void Brush(int edit, int _sample, constant SculpturePushConstants& sculpturePushConstants, device workBlock& work, device brushesBlock& brushes, device samplesBlock& samples, device resultsBlock& results)
{
    int edit_1 = edit;
    int _sample_1 = _sample;
    int entry = int(uint(sculpturePushConstants.at) + uint(int(uint(edit_1) * uint(5))));
    int3 corner = Block(work.work[entry], sculpturePushConstants);
    int to = int(uint(int(uint(work.work[int(uint(entry) + uint(1))]) * uint(4096))) + uint(_sample_1));
    int _191 = _sample_1 / 16;
    int3 local = int3(_sample_1 - ((_sample_1 / 16) * 16), _191 - ((_191 / 16) * 16), _sample_1 / 256);
    bool isFirst = (((corner.x == 0) && (local.x == 0)) || ((corner.y == 0) && (local.y == 0))) || ((corner.z == 0) && (local.z == 0));
    float value = samples.samples[to];
    if (work.work[int(uint(entry) + uint(2))] == int(0u - uint(1)))
    {
        value = sculpturePushConstants.band;
    }
    else
    {
        if (work.work[int(uint(entry) + uint(2))] == int(0u - uint(2)))
        {
            value = -sculpturePushConstants.band;
        }
    }
    if (isFirst)
    {
        value = fast::max(value, sculpturePushConstants.h * 0.001000000047497451305389404296875);
    }
    int3 cell = int3(uint3(int3(uint3(int3(uint3(int3(sculpturePushConstants.firstX, sculpturePushConstants.firstY, sculpturePushConstants.firstZ)) + uint3(corner))) * uint3(int3(16)))) + uint3(local));
    float3 place = float3(float(cell.x), float(cell.y), float(cell.z)) * float3(sculpturePushConstants.h);
    int _321 = int(uint(work.work[int(uint(entry) + uint(4))]) - uint(1));
    bool _324 = 0 <= _321;
    int number = 0;
    int number_limit = _321;
    bool number_more = _324;
    for (; number_more; number_more = number < number_limit, number = int(uint(number) + uint(1)))
    {
        int brush = int(uint(work.work[int(uint(work.work[int(uint(entry) + uint(3))]) + uint(number))]) * uint(12));
        float3 far = place - float3(brushes.brushes[brush], brushes.brushes[int(uint(brush) + uint(1))], brushes.brushes[int(uint(brush) + uint(2))]);
        float3 axis = float3(brushes.brushes[int(uint(brush) + uint(3))], brushes.brushes[int(uint(brush) + uint(4))], brushes.brushes[int(uint(brush) + uint(5))]);
        float3 t = cross(axis, far) * float3(2.0);
        float3 own = (far + (t * float3(brushes.brushes[int(uint(brush) + uint(6))]))) + cross(axis, t);
        float3 off = abs(own) - float3(brushes.brushes[int(uint(brush) + uint(7))], brushes.brushes[int(uint(brush) + uint(8))], brushes.brushes[int(uint(brush) + uint(9))]);
        float _distance = (length(fast::max(off, float3(0.0))) + fast::min(fast::max(off.x, fast::max(off.y, off.z)), 0.0)) - brushes.brushes[int(uint(brush) + uint(10))];
        float kind = brushes.brushes[int(uint(brush) + uint(11))];
        float _sign = 1.0;
        if (kind < 0.0)
        {
            _sign = -1.0;
        }
        float soft = abs(kind) - 1.0;
        float old = value * _sign;
        float least = fast::min(old, _distance);
        if (soft > 0.0)
        {
            float near = fast::max(1.0 - (abs(old - _distance) / (soft * sculpturePushConstants.h)), 0.0);
            least -= ((((near * near) * soft) * sculpturePushConstants.h) * 0.25);
        }
        value = fast::clamp(least * _sign, -sculpturePushConstants.band, sculpturePushConstants.band);
        if (isFirst)
        {
            value = fast::max(value, sculpturePushConstants.h * 0.001000000047497451305389404296875);
        }
    }
    samples.samples[to] = value;
    uint flags = 0u;
    if (value > (-sculpturePushConstants.band))
    {
        flags = 1u;
    }
    if (value < sculpturePushConstants.band)
    {
        flags |= 2u;
    }
    uint _560 = atomic_fetch_or_explicit((device atomic_uint*)&results.results[edit_1], flags, memory_order_relaxed);
}

static inline __attribute__((always_inline))
float Kept(int3 p, constant SculpturePushConstants& sculpturePushConstants, device statesBlock& states, device samplesBlock& samples)
{
    int3 p_1 = p;
    int state = states.states[int(uint(int(uint(int(uint(int(uint(p_1.z / 16) * uint(sculpturePushConstants.sizeY))) + uint(p_1.y / 16))) * uint(sculpturePushConstants.sizeX))) + uint(p_1.x / 16))];
    if (state < 0)
    {
        if (state == int(0u - uint(2)))
        {
            return -sculpturePushConstants.band;
        }
        return sculpturePushConstants.band;
    }
    return samples.samples[int(uint(int(uint(int(uint(state) * uint(4096))) + uint(int(uint(int(uint(int(uint(p_1.z - ((p_1.z / 16) * 16)) * uint(16))) + uint(p_1.y - ((p_1.y / 16) * 16)))) * uint(16))))) + uint(p_1.x - ((p_1.x / 16) * 16)))];
}

static inline __attribute__((always_inline))
float Sample(int3 p, constant SculpturePushConstants& sculpturePushConstants, device statesBlock& states, device samplesBlock& samples)
{
    int3 p_1 = p;
    if (((p_1.x < 0) || (p_1.y < 0)) || (p_1.z < 0))
    {
        return sculpturePushConstants.band;
    }
    int3 q = min(p_1, int3(int(uint(int(uint(sculpturePushConstants.sizeX) * uint(16))) - uint(1)), int(uint(int(uint(sculpturePushConstants.sizeY) * uint(16))) - uint(1)), int(uint(int(uint(sculpturePushConstants.sizeZ) * uint(16))) - uint(1))));
    float kept = Kept(q, sculpturePushConstants, states, samples);
    if (((q.x != p_1.x) || (q.y != p_1.y)) || (q.z != p_1.z))
    {
        return fast::max(kept, sculpturePushConstants.h * 0.001000000047497451305389404296875);
    }
    return kept;
}

static inline __attribute__((always_inline))
float4 Side(int3 p, constant SculpturePushConstants& sculpturePushConstants, device statesBlock& states, device samplesBlock& samples)
{
    int3 p_1 = p;
    return float4(Sample(p_1, sculpturePushConstants, states, samples), Sample(int3(uint3(p_1) + uint3(int3(0, 1, 0))), sculpturePushConstants, states, samples), Sample(int3(uint3(p_1) + uint3(int3(0, 0, 1))), sculpturePushConstants, states, samples), Sample(int3(uint3(p_1) + uint3(int3(0, 1, 1))), sculpturePushConstants, states, samples));
}

static inline __attribute__((always_inline))
float Value(CellValues v, int corner)
{
    CellValues v_1 = v;
    int corner_1 = corner;
    if (corner_1 < 4)
    {
        return v_1.low[corner_1];
    }
    return v_1.high[int(uint(corner_1) - uint(4))];
}

static inline __attribute__((always_inline))
int Inside(CellValues v)
{
    CellValues v_1 = v;
    int bits = 0;
    int corner_limit = 7;
    for (int corner = 0; corner <= corner_limit; corner = int(uint(corner) + uint(1)))
    {
        if (Value(v_1, corner) < 0.0)
        {
            bits |= int(uint(1) << uint(corner));
        }
    }
    return bits;
}

static inline __attribute__((always_inline))
int From(int edge)
{
    int edge_1 = edge;
    int number = edge_1 - ((edge_1 / 4) * 4);
    if (edge_1 < 4)
    {
        return int(uint(number) * uint(2));
    }
    if (edge_1 < 8)
    {
        return int(uint(number - ((number / 2) * 2)) + uint(int(uint(number / 2) * uint(4))));
    }
    return number;
}

static inline __attribute__((always_inline))
int Owned(int3 local)
{
    int3 local_1 = local;
    int bits = 0;
    int edge_limit = 11;
    for (int edge = 0; edge <= edge_limit; edge = int(uint(edge) + uint(1)))
    {
        int from = From(edge);
        int _881 = from / 2;
        int3 start = int3(uint3(local_1) + uint3(int3(from - ((from / 2) * 2), _881 - ((_881 / 2) * 2), from / 4)));
        if ((((((start.x >= 0) && (start.y >= 0)) && (start.z >= 0)) && (start.x < 16)) && (start.y < 16)) && (start.z < 16))
        {
            bits |= int(uint(1) << uint(edge));
        }
    }
    return bits;
}

static inline __attribute__((always_inline))
int To(int edge)
{
    int edge_1 = edge;
    return int(uint(From(edge_1)) + uint(int(uint(1) << uint(edge_1 / 4))));
}

static inline __attribute__((always_inline))
int Cut(int inside)
{
    int inside_1 = inside;
    int bits = 0;
    int edge_limit = 11;
    for (int edge = 0; edge <= edge_limit; edge = int(uint(edge) + uint(1)))
    {
        if (((inside_1 >> From(edge)) & 1) != ((inside_1 >> To(edge)) & 1))
        {
            bits |= int(uint(1) << uint(edge));
        }
    }
    return bits;
}

static inline __attribute__((always_inline))
int FaceCorner(int face, int number)
{
    int face_1 = face;
    int number_1 = number;
    int _all = 17952;
    if (face_1 == 1)
    {
        _all = 22321;
    }
    else
    {
        if (face_1 == 2)
        {
            _all = 17680;
        }
        else
        {
            if (face_1 == 3)
            {
                _all = 26418;
            }
            else
            {
                if (face_1 == 4)
                {
                    _all = 8976;
                }
                else
                {
                    if (face_1 == 5)
                    {
                        _all = 26452;
                    }
                }
            }
        }
    }
    return (_all >> int(uint(number_1) * uint(4))) & 15;
}

static inline __attribute__((always_inline))
int FaceEdge(int face, int number)
{
    int face_1 = face;
    int number_1 = number;
    int _all = 34468;
    if (face_1 == 1)
    {
        _all = 38837;
    }
    else
    {
        if (face_1 == 2)
        {
            _all = 33424;
        }
        else
        {
            if (face_1 == 3)
            {
                _all = 41905;
            }
            else
            {
                if (face_1 == 4)
                {
                    _all = 16720;
                }
                else
                {
                    if (face_1 == 5)
                    {
                        _all = 25458;
                    }
                }
            }
        }
    }
    return (_all >> int(uint(number_1) * uint(4))) & 15;
}

static inline __attribute__((always_inline))
int2 Lines(CellValues v, int inside, int face)
{
    CellValues v_1 = v;
    int inside_1 = inside;
    int face_1 = face;
    int cut = 0;
    int count = 0;
    int number_limit = 3;
    for (int number = 0; number <= number_limit; number = int(uint(number) + uint(1)))
    {
        int one = (inside_1 >> FaceCorner(face_1, number)) & 1;
        int _1115 = int(uint(number) + uint(1));
        int two = (inside_1 >> FaceCorner(face_1, _1115 - ((_1115 / 4) * 4))) & 1;
        if (one != two)
        {
            cut |= int(uint(1) << uint(FaceEdge(face_1, number)));
            count = int(uint(count) + uint(1));
        }
    }
    if (count < 4)
    {
        return int2(cut, 0);
    }
    float a = Value(v_1, FaceCorner(face_1, 0));
    float b = Value(v_1, FaceCorner(face_1, 1));
    float c = Value(v_1, FaceCorner(face_1, 2));
    float d = Value(v_1, FaceCorner(face_1, 3));
    int e0 = int(uint(1) << uint(FaceEdge(face_1, 0)));
    int e1 = int(uint(1) << uint(FaceEdge(face_1, 1)));
    int e2 = int(uint(1) << uint(FaceEdge(face_1, 2)));
    int e3 = int(uint(1) << uint(FaceEdge(face_1, 3)));
    if ((a * c) > (b * d))
    {
        return int2(e0 | e1, e2 | e3);
    }
    return int2(e3 | e0, e1 | e2);
}

static inline __attribute__((always_inline))
int Sheet(CellValues v, int inside, int start)
{
    CellValues v_1 = v;
    int inside_1 = inside;
    int start_1 = start;
    int2 lines0 = Lines(v_1, inside_1, 0);
    spvUnsafeArray<int, 6> one;
    one[0] = lines0.x;
    spvUnsafeArray<int, 6> two;
    two[0] = lines0.y;
    int2 lines1 = Lines(v_1, inside_1, 1);
    one[1] = lines1.x;
    two[1] = lines1.y;
    int2 lines2 = Lines(v_1, inside_1, 2);
    one[2] = lines2.x;
    two[2] = lines2.y;
    int2 lines3 = Lines(v_1, inside_1, 3);
    one[3] = lines3.x;
    two[3] = lines3.y;
    int2 lines4 = Lines(v_1, inside_1, 4);
    one[4] = lines4.x;
    two[4] = lines4.y;
    int2 lines5 = Lines(v_1, inside_1, 5);
    one[5] = lines5.x;
    two[5] = lines5.y;
    int sheet = start_1;
    int turn_limit = 5;
    for (int turn = 0; turn <= turn_limit; turn = int(uint(turn) + uint(1)))
    {
        int before = sheet;
        int face_limit = 5;
        for (int face = 0; face <= face_limit; face = int(uint(face) + uint(1)))
        {
            if ((sheet & one[face]) != 0)
            {
                sheet |= one[face];
            }
            if ((sheet & two[face]) != 0)
            {
                sheet |= two[face];
            }
        }
        if (sheet == before)
        {
            return sheet;
        }
    }
    return sheet;
}

static inline __attribute__((always_inline))
float3 Place(CellValues v, int edge)
{
    CellValues v_1 = v;
    int edge_1 = edge;
    int from = From(edge_1);
    float a = Value(v_1, from);
    float share = a / (a - Value(v_1, To(edge_1)));
    int _1380 = from / 2;
    float3 place = float3(float(from - ((from / 2) * 2)), float(_1380 - ((_1380 / 2) * 2)), float(from / 4));
    if (edge_1 < 4)
    {
        place.x = share;
    }
    else
    {
        if (edge_1 < 8)
        {
            place.y = share;
        }
        else
        {
            place.z = share;
        }
    }
    return place;
}

static inline __attribute__((always_inline))
float3 Middle(CellValues v, int edges)
{
    CellValues v_1 = v;
    int edges_1 = edges;
    float3 sum = float3(0.0);
    float count = 0.0;
    int edge_limit = 11;
    for (int edge = 0; edge <= edge_limit; edge = int(uint(edge) + uint(1)))
    {
        if ((edges_1 & int(uint(1) << uint(edge))) != 0)
        {
            sum += Place(v_1, edge);
            count += 1.0;
        }
    }
    return sum / float3(count);
}

static inline __attribute__((always_inline))
void Write(int to, int3 p, CellValues v, float3 place, int name, constant SculpturePushConstants& sculpturePushConstants, device cornersBlock& corners)
{
    int to_1 = to;
    int3 p_1 = p;
    CellValues v_1 = v;
    float3 place_1 = place;
    int name_1 = name;
    float3 low = float3(float(int(uint(int(uint(sculpturePushConstants.firstX) * uint(16))) + uint(p_1.x))), float(int(uint(int(uint(sculpturePushConstants.firstY) * uint(16))) + uint(p_1.y))), float(int(uint(int(uint(sculpturePushConstants.firstZ) * uint(16))) + uint(p_1.z))));
    float x = mix(mix(v_1.low.y - v_1.low.x, v_1.low.w - v_1.low.z, place_1.y), mix(v_1.high.y - v_1.high.x, v_1.high.w - v_1.high.z, place_1.y), place_1.z);
    float y = mix(mix(v_1.low.z - v_1.low.x, v_1.low.w - v_1.low.y, place_1.x), mix(v_1.high.z - v_1.high.x, v_1.high.w - v_1.high.y, place_1.x), place_1.z);
    float z = mix(mix(v_1.high.x - v_1.low.x, v_1.high.y - v_1.low.y, place_1.x), mix(v_1.high.z - v_1.low.z, v_1.high.w - v_1.low.w, place_1.x), place_1.y);
    float3 _out = float3(x, y, z);
    float size = length(_out);
    if (size > 0.0)
    {
        _out /= float3(size);
    }
    else
    {
        _out = float3(0.0, 1.0, 0.0);
    }
    float3 there = (low + place_1) * float3(sculpturePushConstants.h);
    corners.corners[to_1] = there.x;
    corners.corners[int(uint(to_1) + uint(1))] = there.y;
    corners.corners[int(uint(to_1) + uint(2))] = there.z;
    corners.corners[int(uint(to_1) + uint(3))] = float(name_1);
    corners.corners[int(uint(to_1) + uint(4))] = _out.x;
    corners.corners[int(uint(to_1) + uint(5))] = _out.y;
    corners.corners[int(uint(to_1) + uint(6))] = _out.z;
    corners.corners[int(uint(to_1) + uint(7))] = 0.0;
}

static inline __attribute__((always_inline))
int3 Beyond(int face)
{
    int face_1 = face;
    int _step = int(uint(int(uint(face_1 - ((face_1 / 2) * 2)) * uint(2))) - uint(1));
    if (face_1 < 2)
    {
        return int3(_step, 0, 0);
    }
    if (face_1 < 4)
    {
        return int3(0, _step, 0);
    }
    return int3(0, 0, _step);
}

static inline __attribute__((always_inline))
CellValues Values(int3 p, constant SculpturePushConstants& sculpturePushConstants, device statesBlock& states, device samplesBlock& samples)
{
    int3 p_1 = p;
    CellValues made;
    made.low = float4(Sample(p_1, sculpturePushConstants, states, samples), Sample(int3(uint3(p_1) + uint3(int3(1, 0, 0))), sculpturePushConstants, states, samples), Sample(int3(uint3(p_1) + uint3(int3(0, 1, 0))), sculpturePushConstants, states, samples), Sample(int3(uint3(p_1) + uint3(int3(1, 1, 0))), sculpturePushConstants, states, samples));
    made.high = float4(Sample(int3(uint3(p_1) + uint3(int3(0, 0, 1))), sculpturePushConstants, states, samples), Sample(int3(uint3(p_1) + uint3(int3(1, 0, 1))), sculpturePushConstants, states, samples), Sample(int3(uint3(p_1) + uint3(int3(0, 1, 1))), sculpturePushConstants, states, samples), Sample(int3(uint3(p_1) + uint3(int3(1))), sculpturePushConstants, states, samples));
    return made;
}

static inline __attribute__((always_inline))
bool IsDouble(int3 p, CellValues v, int inside, int face, constant SculpturePushConstants& sculpturePushConstants, device statesBlock& states, device samplesBlock& samples)
{
    int3 p_1 = p;
    CellValues v_1 = v;
    int inside_1 = inside;
    int face_1 = face;
    int2 lines = Lines(v_1, inside_1, face_1);
    bool or_ = lines.y == 0;
    if (!or_)
    {
        or_ = (Sheet(v_1, inside_1, lines.x) & lines.y) == 0;
    }
    if (or_)
    {
        return false;
    }
    CellValues next = Values(int3(uint3(p_1) + uint3(Beyond(face_1))), sculpturePushConstants, states, samples);
    int there = Inside(next);
    int2 others = Lines(next, there, face_1 ^ 1);
    return (Sheet(next, there, others.x) & others.y) != 0;
}

static inline __attribute__((always_inline))
int Corners(int3 p, CellValues v, int3 local, int want, int axis, int to, constant SculpturePushConstants& sculpturePushConstants, device statesBlock& states, device samplesBlock& samples, device cornersBlock& corners)
{
    int3 p_1 = p;
    CellValues v_1 = v;
    int3 local_1 = local;
    int want_1 = want;
    int axis_1 = axis;
    int to_1 = to;
    int inside = Inside(v_1);
    if ((inside == 0) || (inside == 255))
    {
        return 0;
    }
    int owned = Owned(local_1);
    int left = Cut(inside);
    int number = 0;
    int part = 0;
    int cell = int(uint(int(uint(int(uint(int(uint(int(uint(int(uint(int(uint(local_1.z) + uint(1))) * uint(17))) + uint(local_1.y))) + uint(1))) * uint(17))) + uint(local_1.x))) + uint(1));
    while (left != 0)
    {
        int sheet = Sheet(v_1, inside, left & int(0u - uint(left)));
        left &= (~sheet);
        if ((sheet & owned) != 0)
        {
            if ((axis_1 < 0) && ((sheet & want_1) != 0))
            {
                return number;
            }
            if (to_1 >= 0)
            {
                Write(int(uint(int(uint(to_1) + uint(number))) * uint(8)), p_1, v_1, Middle(v_1, sheet), int(uint(int(uint(cell) * uint(32))) + uint(part)), sculpturePushConstants, corners);
            }
            number = int(uint(number) + uint(1));
        }
        part = int(uint(part) + uint(1));
    }
    int way_limit = 2;
    for (int way = 0; way <= way_limit; way = int(uint(way) + uint(1)))
    {
        int face = int(uint(int(uint(way) * uint(2))) + uint(1));
        int2 lines = Lines(v_1, inside, face);
        bool and_ = lines.y != 0;
        if (and_)
        {
            and_ = IsDouble(p_1, v_1, inside, face, sculpturePushConstants, states, samples);
        }
        if (and_)
        {
            int first = int(uint(1) << uint(FaceEdge(face, 0)));
            int one = lines.x;
            int two = lines.y;
            if ((one & first) == 0)
            {
                one = lines.y;
                two = lines.x;
            }
            if ((one & owned) != 0)
            {
                if ((axis_1 == way) && ((one & want_1) != 0))
                {
                    return number;
                }
                if (to_1 >= 0)
                {
                    Write(int(uint(int(uint(to_1) + uint(number))) * uint(8)), p_1, v_1, Middle(v_1, one), int(uint(int(uint(int(uint(cell) * uint(32))) + uint(8))) + uint(int(uint(way) * uint(4)))), sculpturePushConstants, corners);
                }
                number = int(uint(number) + uint(1));
            }
            if ((two & owned) != 0)
            {
                if ((axis_1 == way) && ((two & want_1) != 0))
                {
                    return number;
                }
                if (to_1 >= 0)
                {
                    Write(int(uint(int(uint(to_1) + uint(number))) * uint(8)), p_1, v_1, Middle(v_1, two), int(uint(int(uint(int(uint(cell) * uint(32))) + uint(9))) + uint(int(uint(way) * uint(4)))), sculpturePushConstants, corners);
                }
                number = int(uint(number) + uint(1));
            }
        }
    }
    return number;
}

static inline __attribute__((always_inline))
int Round(int number)
{
    int number_1 = number;
    spvUnsafeArray<int, 12> _all;
    _all[0] = 512;
    _all[1] = 1042;
    _all[2] = 822;
    _all[3] = 1316;
    _all[4] = 1088;
    _all[5] = 100;
    _all[6] = 1397;
    _all[7] = 337;
    _all[8] = 128;
    _all[9] = 657;
    _all[10] = 435;
    _all[11] = 930;
    return _all[number_1];
}

static inline __attribute__((always_inline))
int First(int piece, int3 local, device rowsBlock& rows, device cellsBlock& cells)
{
    int piece_1 = piece;
    int3 local_1 = local;
    int row = int(uint(int(uint(int(uint(int(uint(local_1.z) + uint(1))) * uint(17))) + uint(local_1.y))) + uint(1));
    return int(rows.rows[int(uint(int(uint(int(uint(piece_1) * uint(289))) + uint(row))) * uint(2))] + cells.cells[int(uint(int(uint(int(uint(int(uint(int(uint(piece_1) * uint(289))) + uint(row))) * uint(17))) + uint(local_1.x))) + uint(1))]);
}

static inline __attribute__((always_inline))
int Face(int3 p, int3 local, int axis, bool isInside, int piece, int to, constant SculpturePushConstants& sculpturePushConstants, device statesBlock& states, device samplesBlock& samples, device rowsBlock& rows, device cellsBlock& cells, device cornersBlock& corners, device indicesBlock& indices)
{
    int3 p_1 = p;
    int3 local_1 = local;
    int axis_1 = axis;
    bool isInside_1 = isInside;
    int piece_1 = piece;
    int to_1 = to;
    spvUnsafeArray<int, 8> loop;
    loop[0] = 0;
    loop[1] = 0;
    loop[2] = 0;
    loop[3] = 0;
    loop[4] = 0;
    loop[5] = 0;
    loop[6] = 0;
    loop[7] = 0;
    int size = 0;
    int middle = int(0u - uint(1));
    int turn_limit = 3;
    for (int turn = 0; turn <= turn_limit; turn = int(uint(turn) + uint(1)))
    {
        int _round = Round(int(uint(int(uint(axis_1) * uint(4))) + uint(turn)));
        int3 off = int3(_round & 1, (_round >> 1) & 1, (_round >> 2) & 1);
        int edge = (_round >> 4) & 15;
        int face = _round >> 8;
        int3 here = int3(uint3(p_1) - uint3(off));
        CellValues v = Values(here, sculpturePushConstants, states, samples);
        if (to_1 >= 0)
        {
            int _2376 = First(piece_1, int3(uint3(local_1) - uint3(off)), rows, cells);
            int _2395 = Corners(here, v, int3(uint3(local_1) - uint3(off)), int(uint(1) << uint(edge)), int(0u - uint(1)), int(0u - uint(1)), sculpturePushConstants, states, samples, corners);
            loop[size] = int(uint(_2376) + uint(_2395));
        }
        size = int(uint(size) + uint(1));
        int inside = Inside(v);
        if (IsDouble(here, v, inside, face, sculpturePushConstants, states, samples))
        {
            middle = size;
            if (to_1 >= 0)
            {
                int3 lower = off;
                int own = edge;
                if ((face - ((face / 2) * 2)) == 0)
                {
                    int _2438 = int(uint(turn) + uint(1));
                    int next = Round(int(uint(int(uint(axis_1) * uint(4))) + uint(_2438 - ((_2438 / 4) * 4))));
                    lower = int3(next & 1, (next >> 1) & 1, (next >> 2) & 1);
                    own = (next >> 4) & 15;
                }
                int _2467 = First(piece_1, int3(uint3(local_1) - uint3(lower)), rows, cells);
                CellValues _2480 = Values(int3(uint3(p_1) - uint3(lower)), sculpturePushConstants, states, samples);
                int _2496 = Corners(int3(uint3(p_1) - uint3(lower)), _2480, int3(uint3(local_1) - uint3(lower)), int(uint(1) << uint(own)), face / 2, int(0u - uint(1)), sculpturePushConstants, states, samples, corners);
                loop[size] = int(uint(_2467) + uint(_2496));
            }
            size = int(uint(size) + uint(1));
        }
    }
    if (to_1 >= 0)
    {
        int start = max(middle, 0);
        int _2522 = int(uint(size) - uint(2));
        bool _2525 = 1 <= _2522;
        int number = 1;
        int number_limit = _2522;
        bool number_more = _2525;
        for (; number_more; number_more = number < number_limit, number = int(uint(number) + uint(1)))
        {
            int _2537 = int(uint(start) + uint(number));
            int a = loop[_2537 - ((_2537 / size) * size)];
            int _2553 = int(uint(int(uint(start) + uint(number))) + uint(1));
            int b = loop[_2553 - ((_2553 / size) * size)];
            if (!isInside_1)
            {
                int kept = a;
                a = b;
                b = kept;
            }
            int index = int(uint(to_1) + uint(int(uint(int(uint(number) - uint(1))) * uint(3))));
            indices.indices[index] = uint(loop[start]);
            indices.indices[int(uint(index) + uint(1))] = uint(a);
            indices.indices[int(uint(index) + uint(2))] = uint(b);
        }
    }
    return int(uint(size) - uint(2));
}

static inline __attribute__((always_inline))
void Row(int number, constant SculpturePushConstants& sculpturePushConstants, device workBlock& work, device statesBlock& states, device samplesBlock& samples, device rowsBlock& rows, device cellsBlock& cells, device cornersBlock& corners, device indicesBlock& indices)
{
    int number_1 = number;
    int piece = number_1 / 289;
    int _2644 = number_1 - ((number_1 / 289) * 289);
    int y = int(uint(_2644 - ((_2644 / 17) * 17)) - uint(1));
    int z = int(uint((number_1 - ((number_1 / 289) * 289)) / 17) - uint(1));
    int3 low = int3(uint3(Block(work.work[int(uint(sculpturePushConstants.at) + uint(int(uint(piece) * uint(3))))], sculpturePushConstants)) * uint3(int3(16)));
    bool isOwn = (y >= 0) && (z >= 0);
    int points = 0;
    int triangles = 0;
    int firstCorner = int(uint(work.work[int(uint(int(uint(sculpturePushConstants.at) + uint(int(uint(piece) * uint(3))))) + uint(1))]) + uint(int(rows.rows[int(uint(number_1) * uint(2))])));
    int firstIndex = int(uint(work.work[int(uint(int(uint(sculpturePushConstants.at) + uint(int(uint(piece) * uint(3))))) + uint(2))]) + uint(int(uint(int(rows.rows[int(uint(int(uint(number_1) * uint(2))) + uint(1))])) * uint(3))));
    float4 after = Side(int3(uint3(low) + uint3(int3(int(0u - uint(1)), y, z))), sculpturePushConstants, states, samples);
    int _2765 = int(0u - uint(1));
    int x_limit = 15;
    CellValues v;
    for (int x = _2765; x <= x_limit; x = int(uint(x) + uint(1)))
    {
        int3 local = int3(x, y, z);
        int3 p = int3(uint3(low) + uint3(local));
        float4 before = after;
        after = Side(int3(uint3(p) + uint3(int3(1, 0, 0))), sculpturePushConstants, states, samples);
        v.low = float4(before.x, after.x, before.y, after.y);
        v.high = float4(before.z, after.z, before.w, after.w);
        if (sculpturePushConstants.stage == 2)
        {
            cells.cells[int(uint(int(uint(int(uint(number_1) * uint(17))) + uint(x))) + uint(1))] = uint(points);
            int _2845 = Corners(p, v, local, 0, int(0u - uint(1)), int(0u - uint(1)), sculpturePushConstants, states, samples, corners);
            points = int(uint(points) + uint(_2845));
        }
        else
        {
            if (sculpturePushConstants.stage == 4)
            {
                int _2868 = Corners(p, v, local, 0, int(0u - uint(1)), int(uint(firstCorner) + uint(points)), sculpturePushConstants, states, samples, corners);
                points = int(uint(points) + uint(_2868));
            }
        }
        if (((sculpturePushConstants.stage != 4) && isOwn) && (x >= 0))
        {
            bool isInside = before.x < 0.0;
            int axis_limit = 2;
            for (int axis = 0; axis <= axis_limit; axis = int(uint(axis) + uint(1)))
            {
                if ((Value(v, int(uint(1) << uint(axis))) < 0.0) != isInside)
                {
                    if (sculpturePushConstants.stage == 2)
                    {
                        int _2920 = Face(p, local, axis, isInside, piece, int(0u - uint(1)), sculpturePushConstants, states, samples, rows, cells, corners, indices);
                        triangles = int(uint(triangles) + uint(_2920));
                    }
                    else
                    {
                        int _2941 = Face(p, local, axis, isInside, piece, int(uint(firstIndex) + uint(int(uint(triangles) * uint(3)))), sculpturePushConstants, states, samples, rows, cells, corners, indices);
                        triangles = int(uint(triangles) + uint(_2941));
                    }
                }
            }
        }
    }
    if (sculpturePushConstants.stage == 2)
    {
        rows.rows[int(uint(number_1) * uint(2))] = uint(points);
        rows.rows[int(uint(int(uint(number_1) * uint(2))) + uint(1))] = uint(triangles);
    }
}

static inline __attribute__((always_inline))
void Main(uint3 id, constant SculpturePushConstants& sculpturePushConstants, device workBlock& work, device brushesBlock& brushes, device statesBlock& states, device samplesBlock& samples, device rowsBlock& rows, device cellsBlock& cells, device resultsBlock& results, device cornersBlock& corners, device indicesBlock& indices)
{
    uint3 id_1 = id;
    int number = int(uint(int(uint(sculpturePushConstants.begin) + uint(int(uint(int(id_1.y)) * uint(2048))))) + uint(int(id_1.x)));
    if (sculpturePushConstants.stage == 0)
    {
        if (number < sculpturePushConstants.count)
        {
            states.states[work.work[int(uint(sculpturePushConstants.at) + uint(int(uint(number) * uint(2))))]] = work.work[int(uint(int(uint(sculpturePushConstants.at) + uint(int(uint(number) * uint(2))))) + uint(1))];
        }
        if (number < sculpturePushConstants.other)
        {
            results.results[number] = 0u;
        }
        return;
    }
    if (number >= sculpturePushConstants.count)
    {
        return;
    }
    if (sculpturePushConstants.stage == 1)
    {
        Brush(number / 4096, number - ((number / 4096) * 4096), sculpturePushConstants, work, brushes, samples, results);
    }
    else
    {
        if (sculpturePushConstants.stage == 3)
        {
            uint points = 0u;
            uint triangles = 0u;
            int row_limit = 288;
            for (int row = 0; row <= row_limit; row = int(uint(row) + uint(1)))
            {
                int one = int(uint(int(uint(int(uint(number) * uint(289))) + uint(row))) * uint(2));
                uint a = rows.rows[one];
                uint b = rows.rows[int(uint(one) + uint(1))];
                rows.rows[one] = points;
                rows.rows[int(uint(one) + uint(1))] = triangles;
                points += a;
                triangles += b;
            }
            results.results[int(uint(sculpturePushConstants.other) + uint(int(uint(number) * uint(2))))] = points;
            results.results[int(uint(int(uint(sculpturePushConstants.other) + uint(int(uint(number) * uint(2))))) + uint(1))] = triangles * 3u;
        }
        else
        {
            Row(number, sculpturePushConstants, work, states, samples, rows, cells, corners, indices);
        }
    }
}

kernel void main0(device spvDescriptorSetBuffer0& spvDescriptorSet0 [[buffer(0)]], constant SculpturePushConstants& sculpturePushConstants [[buffer(8)]], uint3 gl_GlobalInvocationID [[thread_position_in_grid]], uint3 spvDispatchBase [[grid_origin]])
{
    spvDispatchBase /= uint3(8, 8, 1);
    gl_GlobalInvocationID += spvDispatchBase * uint3(8, 8, 1);
    Main(gl_GlobalInvocationID, sculpturePushConstants, (*spvDescriptorSet0.work), (*spvDescriptorSet0.brushes), (*spvDescriptorSet0.states), (*spvDescriptorSet0.samples), (*spvDescriptorSet0.rows), (*spvDescriptorSet0.cells), (*spvDescriptorSet0.results), (*spvDescriptorSet0.corners), (*spvDescriptorSet0.indices));
}

