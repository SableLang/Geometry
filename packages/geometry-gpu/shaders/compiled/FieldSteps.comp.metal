// FieldSteps.comp: MSL 3.2, function main0, workgroup 8 x 8 x 1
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

struct FieldStepsPushConstants
{
    int width;
    int depth;
    int firstX;
    int firstZ;
    int columns;
    int rows;
    int gridX;
    int gridZ;
    float originX;
    float originZ;
    float spacing;
    int count;
    int result;
};

struct wordsBlock
{
    uint words[1];
};

struct oneBlock
{
    float one[1];
};

struct twoBlock
{
    float two[1];
};

struct threeBlock
{
    float three[1];
};

struct fourBlock
{
    float four[1];
};

struct targetBlock
{
    float target[1];
};

struct spvDescriptorSetBuffer0
{
    device wordsBlock* words [[id(0)]];
    device oneBlock* one [[id(1)]];
    device twoBlock* two [[id(2)]];
    device threeBlock* three [[id(3)]];
    device fourBlock* four [[id(4)]];
    device targetBlock* target [[id(5)]];
};

static inline __attribute__((always_inline))
float Number(int at, device wordsBlock& words)
{
    int at_1 = at;
    return as_type<float>(words.words[at_1]);
}

static inline __attribute__((always_inline))
float Tap(int source, int x, int z, constant FieldStepsPushConstants& fieldStepsPushConstants, device oneBlock& one, device twoBlock& two, device threeBlock& three, device fourBlock& four)
{
    int source_1 = source;
    int x_1 = x;
    int z_1 = z;
    int at = int(uint(int(uint(clamp(z_1, 0, int(uint(fieldStepsPushConstants.depth) - uint(1)))) * uint(fieldStepsPushConstants.width))) + uint(clamp(x_1, 0, int(uint(fieldStepsPushConstants.width) - uint(1)))));
    if (source_1 == 0)
    {
        return one.one[at];
    }
    if (source_1 == 1)
    {
        return two.two[at];
    }
    if (source_1 == 2)
    {
        return three.three[at];
    }
    return four.four[at];
}

static inline __attribute__((always_inline))
float Held(float x)
{
    float x_1 = x;
    if (abs(x_1) < 1000000000.0)
    {
        return x_1;
    }
    return 0.0;
}

static inline __attribute__((always_inline))
uint Wrapped(int cell, int repeats)
{
    int cell_1 = cell;
    int repeats_1 = repeats;
    if (repeats_1 == 0)
    {
        return uint(cell_1);
    }
    if (cell_1 >= 0)
    {
        return uint(cell_1 - ((cell_1 / repeats_1) * repeats_1));
    }
    int _185 = int(0u - uint(int(uint(cell_1) + uint(1))));
    return uint(int(uint(int(uint(repeats_1) - uint(1))) - uint(_185 - ((_185 / repeats_1) * repeats_1))));
}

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
uint Hash(uint x, uint z, uint key)
{
    uint x_1 = x;
    uint z_1 = z;
    uint key_1 = key;
    return Mixed(Mixed((x_1 * 2654435761u) ^ key_1) + (z_1 * 2246822519u));
}

static inline __attribute__((always_inline))
float Signed(uint hash)
{
    uint hash_1 = hash;
    return spvFSub(spvFMul(float(hash_1 >> uint(8)), 1.1920928955078125e-07), 1.0);
}

static inline __attribute__((always_inline))
float2 Direction(uint hash)
{
    uint hash_1 = hash;
    float t = Signed(hash_1);
    float x = spvFSub(spvFMul(abs(t), 2.0), 1.0);
    float z = spvFSub(1.0, abs(x));
    if (t < 0.0)
    {
        z = -z;
    }
    float scale = 1.0 / sqrt(spvFAdd(spvFMul(x, x), spvFMul(z, z)));
    return float2(spvFMul(x, scale), spvFMul(z, scale));
}

static inline __attribute__((always_inline))
float Share(float t)
{
    float t_1 = t;
    return spvFMul(spvFMul(spvFMul(t_1, t_1), t_1), spvFAdd(spvFMul(t_1, spvFSub(spvFMul(t_1, 6.0), 15.0)), 10.0));
}

static inline __attribute__((always_inline))
float Mix(float a, float b, float share)
{
    float a_1 = a;
    float b_1 = b;
    float share_1 = share;
    return spvFAdd(a_1, spvFMul(spvFSub(b_1, a_1), share_1));
}

static inline __attribute__((always_inline))
float Rise(float t)
{
    float t_1 = t;
    return spvFMul(spvFMul(spvFMul(t_1, t_1), spvFAdd(spvFMul(t_1, spvFSub(t_1, 2.0)), 1.0)), 30.0);
}

static inline __attribute__((always_inline))
float3 Perlin(float px, float pz, uint key, int repeats)
{
    float px_1 = px;
    float pz_1 = pz;
    uint key_1 = key;
    int repeats_1 = repeats;
    float x = Held(px_1);
    float z = Held(pz_1);
    float cx = floor(x);
    float cz = floor(z);
    float fx = spvFSub(x, cx);
    float fz = spvFSub(z, cz);
    uint x0 = Wrapped(int(cx), repeats_1);
    uint x1 = Wrapped(int(uint(int(cx)) + uint(1)), repeats_1);
    uint z0 = Wrapped(int(cz), repeats_1);
    uint z1 = Wrapped(int(uint(int(cz)) + uint(1)), repeats_1);
    float2 a = Direction(Hash(x0, z0, key_1));
    float2 b = Direction(Hash(x1, z0, key_1));
    float2 c = Direction(Hash(x0, z1, key_1));
    float2 d = Direction(Hash(x1, z1, key_1));
    float gx = spvFSub(fx, 1.0);
    float gz = spvFSub(fz, 1.0);
    float na = spvFAdd(spvFMul(a.x, fx), spvFMul(a.y, fz));
    float nb = spvFAdd(spvFMul(b.x, gx), spvFMul(b.y, fz));
    float nc = spvFAdd(spvFMul(c.x, fx), spvFMul(c.y, gz));
    float nd = spvFAdd(spvFMul(d.x, gx), spvFMul(d.y, gz));
    float u = Share(fx);
    float v = Share(fz);
    float near = Mix(na, nb, u);
    float far = Mix(nc, nd, u);
    float root = 1.41421353816986083984375;
    return float3(fast::clamp(spvFMul(Mix(near, far, v), root), -1.0, 1.0), spvFMul(spvFAdd(Mix(Mix(a.x, b.x, u), Mix(c.x, d.x, u), v), spvFMul(Rise(fx), Mix(spvFSub(nb, na), spvFSub(nd, nc), v))), root), spvFMul(spvFAdd(Mix(Mix(a.y, b.y, u), Mix(c.y, d.y, u), v), spvFMul(Rise(fz), spvFSub(far, near))), root));
}

static inline __attribute__((always_inline))
float3 Corner(float x, float z, int ix, int iz, uint key)
{
    float x_1 = x;
    float z_1 = z;
    int ix_1 = ix;
    int iz_1 = iz;
    uint key_1 = key;
    float2 g = Direction(Hash(uint(ix_1), uint(iz_1), key_1));
    float t = fast::max(spvFSub(spvFSub(0.5, spvFMul(x_1, x_1)), spvFMul(z_1, z_1)), 0.0);
    float square = spvFMul(t, t);
    float along = spvFAdd(spvFMul(g.x, x_1), spvFMul(g.y, z_1));
    float fall = spvFMul(spvFMul(spvFMul(square, t), along), 8.0);
    float fourth = spvFMul(square, square);
    return float3(spvFMul(fourth, along), spvFSub(spvFMul(fourth, g.x), spvFMul(fall, x_1)), spvFSub(spvFMul(fourth, g.y), spvFMul(fall, z_1)));
}

static inline __attribute__((always_inline))
float3 Simplex(float px, float pz, uint key)
{
    float px_1 = px;
    float pz_1 = pz;
    uint key_1 = key;
    float x = Held(px_1);
    float z = Held(pz_1);
    float skew = spvFMul(spvFAdd(x, z), 0.3660254180431365966796875);
    float cx = floor(spvFAdd(x, skew));
    float cz = floor(spvFAdd(z, skew));
    float back = spvFMul(spvFAdd(cx, cz), 0.211324870586395263671875);
    float ax = spvFAdd(spvFSub(x, cx), back);
    float az = spvFAdd(spvFSub(z, cz), back);
    int mx = 0;
    if (az < ax)
    {
        mx = 1;
    }
    int mz = int(uint(1) - uint(mx));
    int ix = int(cx);
    int iz = int(cz);
    float3 sum = Corner(ax, az, ix, iz, key_1);
    sum = spvFAdd(sum, Corner(spvFAdd(spvFSub(ax, float(mx)), 0.211324870586395263671875), spvFAdd(spvFSub(az, float(mz)), 0.211324870586395263671875), int(uint(ix) + uint(mx)), int(uint(iz) + uint(mz)), key_1));
    sum = spvFAdd(sum, Corner(spvFSub(ax, 0.57735025882720947265625), spvFSub(az, 0.57735025882720947265625), int(uint(ix) + uint(1)), int(uint(iz) + uint(1)), key_1));
    return float3(fast::clamp(spvFMul(sum.x, 99.2043304443359375), -1.0, 1.0), spvFMul(sum.y, 99.2043304443359375), spvFMul(sum.z, 99.2043304443359375));
}

static inline __attribute__((always_inline))
float3 Value(float px, float pz, uint key, int repeats)
{
    float px_1 = px;
    float pz_1 = pz;
    uint key_1 = key;
    int repeats_1 = repeats;
    float x = Held(px_1);
    float z = Held(pz_1);
    float cx = floor(x);
    float cz = floor(z);
    uint x0 = Wrapped(int(cx), repeats_1);
    uint x1 = Wrapped(int(uint(int(cx)) + uint(1)), repeats_1);
    uint z0 = Wrapped(int(cz), repeats_1);
    uint z1 = Wrapped(int(uint(int(cz)) + uint(1)), repeats_1);
    float a = Signed(Hash(x0, z0, key_1));
    float b = Signed(Hash(x1, z0, key_1));
    float c = Signed(Hash(x0, z1, key_1));
    float d = Signed(Hash(x1, z1, key_1));
    float u = Share(spvFSub(x, cx));
    float v = Share(spvFSub(z, cz));
    float near = Mix(a, b, u);
    float far = Mix(c, d, u);
    return float3(fast::clamp(Mix(near, far, v), -1.0, 1.0), spvFMul(Rise(spvFSub(x, cx)), Mix(spvFSub(b, a), spvFSub(d, c), v)), spvFMul(Rise(spvFSub(z, cz)), spvFSub(far, near)));
}

static inline __attribute__((always_inline))
float3 Cellular(float px, float pz, uint key, int repeats, float nearest, float second)
{
    float px_1 = px;
    float pz_1 = pz;
    uint key_1 = key;
    int repeats_1 = repeats;
    float nearest_1 = nearest;
    float second_1 = second;
    float x = Held(px_1);
    float z = Held(pz_1);
    float cx = floor(x);
    float cz = floor(z);
    float fx = spvFSub(x, cx);
    float fz = spvFSub(z, cz);
    float one = 1000000015047466219876688855040.0;
    float two = 1000000015047466219876688855040.0;
    float2 first = float2(0.0);
    float2 other = float2(0.0);
    float gap = spvFAdd(fast::min(fast::min(fx, spvFSub(1.0, fx)), fast::min(fz, spvFSub(1.0, fz))), 1.0);
    int ring = 1;
    while (ring <= 2)
    {
        int _955 = int(0u - uint(ring));
        bool _959 = _955 <= ring;
        int dz = _955;
        int dz_limit = ring;
        bool dz_more = _959;
        for (; dz_more; dz_more = dz < dz_limit, dz = int(uint(dz) + uint(1)))
        {
            int _969 = int(0u - uint(ring));
            bool _973 = _969 <= ring;
            int dx = _969;
            int dx_limit = ring;
            bool dx_more = _973;
            for (; dx_more; dx_more = dx < dx_limit, dx = int(uint(dx) + uint(1)))
            {
                if (((ring == 2) && (abs(dx) != 2)) && (abs(dz) != 2))
                {
                    continue;
                }
                uint h = Hash(Wrapped(int(uint(int(cx)) + uint(dx)), repeats_1), Wrapped(int(uint(int(cz)) + uint(dz)), repeats_1), key_1);
                float ox = spvFSub(spvFSub(fx, float(dx)), spvFMul(float(h >> uint(16)), 1.52587890625e-05));
                float oz = spvFSub(spvFSub(fz, float(dz)), spvFMul(float(h & 65535u), 1.52587890625e-05));
                float square = spvFAdd(spvFMul(ox, ox), spvFMul(oz, oz));
                if (square < one)
                {
                    two = one;
                    other = first;
                    one = square;
                    first = float2(ox, oz);
                }
                else
                {
                    if (square < two)
                    {
                        two = square;
                        other = float2(ox, oz);
                    }
                }
            }
        }
        if (!(spvFSub(two, spvFMul(gap, gap)) > 0.0))
        {
            break;
        }
        ring = int(uint(ring) + uint(1));
    }
    float rootOne = sqrt(one);
    float rootTwo = sqrt(two);
    float a = nearest_1 / fast::max(rootOne, 9.9999996826552253889678874634872e-21);
    float b = second_1 / fast::max(rootTwo, 9.9999996826552253889678874634872e-21);
    return float3(fast::clamp(spvFSub(spvFAdd(spvFMul(rootOne, nearest_1), spvFMul(rootTwo, second_1)), 1.0), -1.0, 1.0), spvFAdd(spvFMul(first.x, a), spvFMul(other.x, b)), spvFAdd(spvFMul(first.y, a), spvFMul(other.y, b)));
}

static inline __attribute__((always_inline))
float3 Octave(int at, int kind, float x, float z, device wordsBlock& words)
{
    int at_1 = at;
    int kind_1 = kind;
    float x_1 = x;
    float z_1 = z;
    float px = spvFAdd(spvFAdd(spvFMul(x_1, Number(at_1, words)), spvFMul(z_1, Number(int(uint(at_1) + uint(1)), words))), Number(int(uint(at_1) + uint(4)), words));
    float pz = spvFAdd(spvFAdd(spvFMul(x_1, Number(int(uint(at_1) + uint(2)), words)), spvFMul(z_1, Number(int(uint(at_1) + uint(3)), words))), Number(int(uint(at_1) + uint(5)), words));
    uint key = words.words[int(uint(at_1) + uint(7))];
    int repeats = int(words.words[int(uint(at_1) + uint(8))]);
    if (kind_1 == 0)
    {
        return Perlin(px, pz, key, repeats);
    }
    if (kind_1 == 1)
    {
        return Simplex(px, pz, key);
    }
    if (kind_1 == 2)
    {
        return Value(px, pz, key, repeats);
    }
    if (kind_1 == 3)
    {
        return Cellular(px, pz, key, repeats, 2.0 / 1.41421353816986083984375, 0.0);
    }
    if (kind_1 == 4)
    {
        return Cellular(px, pz, key, repeats, 0.0, 2.0 / 1.5811388492584228515625);
    }
    return Cellular(px, pz, key, repeats, (-2.0) / 1.5811388492584228515625, 2.0 / 1.5811388492584228515625);
}

static inline __attribute__((always_inline))
float Noise(int start, float atX, float atZ, device wordsBlock& words)
{
    int start_1 = start;
    float atX_1 = atX;
    float atZ_1 = atZ;
    int kind = int(words.words[start_1]);
    int style = int(words.words[int(uint(start_1) + uint(1))]);
    int octaves = int(words.words[int(uint(start_1) + uint(2))]);
    float slopeDamping = Number(int(uint(start_1) + uint(4)), words);
    float heightDamping = Number(int(uint(start_1) + uint(5)), words);
    float x = atX_1;
    float z = atZ_1;
    if (words.words[int(uint(start_1) + uint(3))] != 0u)
    {
        int a = int(uint(int(uint(start_1) + uint(6))) + uint(int(uint(octaves) * uint(9))));
        x = spvFAdd(atX_1, spvFMul(Octave(a, 0, atX_1, atZ_1, words).x, Number(int(uint(a) + uint(6)), words)));
        z = spvFAdd(atZ_1, spvFMul(Octave(int(uint(a) + uint(9)), 0, atX_1, atZ_1, words).x, Number(int(uint(a) + uint(15)), words)));
    }
    float3 sum = float3(0.0);
    float weight = 1.0;
    int octave = 0;
    while (octave < octaves)
    {
        int at = int(uint(int(uint(start_1) + uint(6))) + uint(int(uint(octave) * uint(9))));
        float3 part = Octave(at, kind, x, z, words);
        if (style != 0)
        {
            float up = -1.0;
            if (style == 2)
            {
                up = 1.0;
            }
            float twice = spvFMul(2.0, up);
            if (part.x < 0.0)
            {
                twice = -twice;
            }
            part = float3(spvFSub(spvFMul(part.x, twice), up), spvFMul(part.y, twice), spvFMul(part.z, twice));
        }
        float strength = Number(int(uint(at) + uint(6)), words);
        float riseX = spvFAdd(spvFMul(part.y, Number(at, words)), spvFMul(part.z, Number(int(uint(at) + uint(2)), words)));
        float riseZ = spvFAdd(spvFMul(part.y, Number(int(uint(at) + uint(1)), words)), spvFMul(part.z, Number(int(uint(at) + uint(3)), words)));
        sum = spvFAdd(sum, float3(spvFMul(spvFMul(part.x, weight), strength), spvFMul(spvFMul(riseX, weight), strength), spvFMul(spvFMul(riseZ, weight), strength)));
        weight = 1.0;
        if (slopeDamping > 0.0)
        {
            weight = 1.0 / spvFAdd(1.0, spvFMul(spvFAdd(spvFMul(sum.y, sum.y), spvFMul(sum.z, sum.z)), slopeDamping));
        }
        if (heightDamping > 0.0)
        {
            weight = spvFMul(weight, spvFSub(1.0, spvFMul(spvFSub(1.0, sum.x), heightDamping)));
        }
        octave = int(uint(octave) + uint(1));
    }
    return sum.x;
}

static inline __attribute__((always_inline))
float Curve(float x, int at, int points, bool isEased, device wordsBlock& words)
{
    float x_1 = x;
    int at_1 = at;
    int points_1 = points;
    bool isEased_1 = isEased;
    if (points_1 == 0)
    {
        return x_1;
    }
    int low = 0;
    int high = points_1;
    while (low < high)
    {
        int middle = int(uint(low) + uint(high)) / 2;
        if (Number(int(uint(at_1) + uint(int(uint(middle) * uint(2)))), words) > x_1)
        {
            high = middle;
        }
        else
        {
            low = int(uint(middle) + uint(1));
        }
    }
    if (low == 0)
    {
        return Number(int(uint(at_1) + uint(1)), words);
    }
    int from = int(uint(at_1) + uint(int(uint(int(uint(low) - uint(1))) * uint(2))));
    if (low == points_1)
    {
        return Number(int(uint(from) + uint(1)), words);
    }
    float share = spvFSub(x_1, Number(from, words)) / spvFSub(Number(int(uint(from) + uint(2)), words), Number(from, words));
    if (isEased_1)
    {
        share = spvFMul(spvFMul(share, share), spvFSub(3.0, spvFMul(2.0, share)));
    }
    return spvFAdd(Number(int(uint(from) + uint(1)), words), spvFMul(spvFSub(Number(int(uint(from) + uint(3)), words), Number(int(uint(from) + uint(1)), words)), share));
}

static inline __attribute__((always_inline))
float2 Gradient(int source, int x, int z, constant FieldStepsPushConstants& fieldStepsPushConstants, device oneBlock& one, device twoBlock& two, device threeBlock& three, device fourBlock& four)
{
    int source_1 = source;
    int x_1 = x;
    int z_1 = z;
    int left = max(int(uint(x_1) - uint(1)), 0);
    int right = min(int(uint(x_1) + uint(1)), int(uint(fieldStepsPushConstants.width) - uint(1)));
    int back = max(int(uint(z_1) - uint(1)), 0);
    int front = min(int(uint(z_1) + uint(1)), int(uint(fieldStepsPushConstants.depth) - uint(1)));
    float2 rise = float2(0.0);
    if (right > left)
    {
        rise.x = spvFSub(Tap(source_1, right, z_1, fieldStepsPushConstants, one, two, three, four), Tap(source_1, left, z_1, fieldStepsPushConstants, one, two, three, four)) / spvFMul(float(int(uint(right) - uint(left))), fieldStepsPushConstants.spacing);
    }
    if (front > back)
    {
        rise.y = spvFSub(Tap(source_1, x_1, front, fieldStepsPushConstants, one, two, three, four), Tap(source_1, x_1, back, fieldStepsPushConstants, one, two, three, four)) / spvFMul(float(int(uint(front) - uint(back))), fieldStepsPushConstants.spacing);
    }
    return rise;
}

static inline __attribute__((always_inline))
float Bend(int source, int x, int z, bool isAcross, constant FieldStepsPushConstants& fieldStepsPushConstants, device oneBlock& one, device twoBlock& two, device threeBlock& three, device fourBlock& four)
{
    int source_1 = source;
    int x_1 = x;
    int z_1 = z;
    bool isAcross_1 = isAcross;
    float middle = Tap(source_1, x_1, z_1, fieldStepsPushConstants, one, two, three, four);
    float left = Tap(source_1, int(uint(x_1) - uint(1)), z_1, fieldStepsPushConstants, one, two, three, four);
    float right = Tap(source_1, int(uint(x_1) + uint(1)), z_1, fieldStepsPushConstants, one, two, three, four);
    float back = Tap(source_1, x_1, int(uint(z_1) - uint(1)), fieldStepsPushConstants, one, two, three, four);
    float front = Tap(source_1, x_1, int(uint(z_1) + uint(1)), fieldStepsPushConstants, one, two, three, four);
    float p = spvFSub(right, left) / spvFMul(2.0, fieldStepsPushConstants.spacing);
    float q = spvFSub(front, back) / spvFMul(2.0, fieldStepsPushConstants.spacing);
    float r = spvFSub(spvFSub(right, middle), spvFSub(middle, left)) / spvFMul(fieldStepsPushConstants.spacing, fieldStepsPushConstants.spacing);
    float t = spvFSub(spvFSub(front, middle), spvFSub(middle, back)) / spvFMul(fieldStepsPushConstants.spacing, fieldStepsPushConstants.spacing);
    float far = spvFSub(Tap(source_1, int(uint(x_1) + uint(1)), int(uint(z_1) + uint(1)), fieldStepsPushConstants, one, two, three, four), Tap(source_1, int(uint(x_1) - uint(1)), int(uint(z_1) + uint(1)), fieldStepsPushConstants, one, two, three, four));
    float near = spvFSub(Tap(source_1, int(uint(x_1) + uint(1)), int(uint(z_1) - uint(1)), fieldStepsPushConstants, one, two, three, four), Tap(source_1, int(uint(x_1) - uint(1)), int(uint(z_1) - uint(1)), fieldStepsPushConstants, one, two, three, four));
    float s = spvFSub(far, near) / spvFMul(spvFMul(4.0, fieldStepsPushConstants.spacing), fieldStepsPushConstants.spacing);
    float steep = spvFAdd(spvFMul(p, p), spvFMul(q, q));
    if (!(steep > 9.9999999600419720025001879548654e-13))
    {
        return spvFMul(-spvFAdd(r, t), 0.5);
    }
    float root = sqrt(spvFAdd(1.0, steep));
    float twist = spvFMul(spvFMul(spvFMul(2.0, s), p), q);
    if (isAcross_1)
    {
        return (-spvFAdd(spvFSub(spvFMul(spvFMul(r, q), q), twist), spvFMul(spvFMul(t, p), p))) / spvFMul(steep, root);
    }
    return (-spvFAdd(spvFAdd(spvFMul(spvFMul(r, p), p), twist), spvFMul(spvFMul(t, q), q))) / spvFMul(spvFMul(steep, spvFAdd(1.0, steep)), root);
}

static inline __attribute__((always_inline))
float Sky(int source, int x, int z, int start, int ways, bool isHorizon, constant FieldStepsPushConstants& fieldStepsPushConstants, device wordsBlock& words, device oneBlock& one, device twoBlock& two, device threeBlock& three, device fourBlock& four)
{
    int source_1 = source;
    int x_1 = x;
    int z_1 = z;
    int start_1 = start;
    int ways_1 = ways;
    bool isHorizon_1 = isHorizon;
    float from = Tap(source_1, x_1, z_1, fieldStepsPushConstants, one, two, three, four);
    float sum = 0.0;
    int at = start_1;
    int way = 0;
    while (way < ways_1)
    {
        int steps = int(words.words[at]);
        at = int(uint(at) + uint(1));
        float seen = 0.0;
        bool isSeen = false;
        int _step = 0;
        while (_step < steps)
        {
            int nearX = int(uint(x_1) + uint(int(words.words[at])));
            int nearZ = int(uint(z_1) + uint(int(words.words[int(uint(at) + uint(1))])));
            float shareX = Number(int(uint(at) + uint(2)), words);
            float shareZ = Number(int(uint(at) + uint(3)), words);
            int farX = nearX;
            int farZ = nearZ;
            if (shareX > 0.0)
            {
                farX = int(uint(nearX) + uint(1));
            }
            if (shareZ > 0.0)
            {
                farZ = int(uint(nearZ) + uint(1));
            }
            if ((((nearX >= 0) && (nearZ >= 0)) && (farX < fieldStepsPushConstants.width)) && (farZ < fieldStepsPushConstants.depth))
            {
                float a = Tap(source_1, nearX, nearZ, fieldStepsPushConstants, one, two, three, four);
                float c = Tap(source_1, nearX, farZ, fieldStepsPushConstants, one, two, three, four);
                float near = spvFAdd(a, spvFMul(spvFSub(Tap(source_1, farX, nearZ, fieldStepsPushConstants, one, two, three, four), a), shareX));
                float far = spvFAdd(c, spvFMul(spvFSub(Tap(source_1, farX, farZ, fieldStepsPushConstants, one, two, three, four), c), shareX));
                float rise = spvFMul(spvFSub(spvFAdd(near, spvFMul(spvFSub(far, near), shareZ)), from), Number(int(uint(at) + uint(4)), words));
                if ((!isSeen) || (rise > seen))
                {
                    seen = rise;
                    isSeen = true;
                }
            }
            at = int(uint(at) + uint(5));
            _step = int(uint(_step) + uint(1));
        }
        if (isHorizon_1)
        {
            return seen;
        }
        float up = fast::max(seen, 0.0);
        sum = spvFAdd(sum, 1.0 / spvFAdd(1.0, spvFMul(up, up)));
        way = int(uint(way) + uint(1));
    }
    return sum / float(ways_1);
}

static inline __attribute__((always_inline))
float Spline(float a, float b, float c, float d, float t)
{
    float a_1 = a;
    float b_1 = b;
    float c_1 = c;
    float d_1 = d;
    float t_1 = t;
    if (t_1 == 0.0)
    {
        return b_1;
    }
    float inner = spvFMul(t_1, spvFSub(spvFAdd(spvFMul(3.0, spvFSub(b_1, c_1)), d_1), a_1));
    return spvFAdd(b_1, spvFMul(spvFMul(0.5, t_1), spvFAdd(spvFSub(c_1, a_1), spvFMul(t_1, spvFAdd(spvFSub(spvFAdd(spvFSub(spvFMul(2.0, a_1), spvFMul(5.0, b_1)), spvFMul(4.0, c_1)), d_1), inner)))));
}

static inline __attribute__((always_inline))
float Row(int source, int x, int z, float share, constant FieldStepsPushConstants& fieldStepsPushConstants, device oneBlock& one, device twoBlock& two, device threeBlock& three, device fourBlock& four)
{
    int source_1 = source;
    int x_1 = x;
    int z_1 = z;
    float share_1 = share;
    return Spline(Tap(source_1, int(uint(x_1) - uint(1)), z_1, fieldStepsPushConstants, one, two, three, four), Tap(source_1, x_1, z_1, fieldStepsPushConstants, one, two, three, four), Tap(source_1, int(uint(x_1) + uint(1)), z_1, fieldStepsPushConstants, one, two, three, four), Tap(source_1, int(uint(x_1) + uint(2)), z_1, fieldStepsPushConstants, one, two, three, four), share_1);
}

static inline __attribute__((always_inline))
float Smooth(int source, float atX, float atZ, constant FieldStepsPushConstants& fieldStepsPushConstants, device oneBlock& one, device twoBlock& two, device threeBlock& three, device fourBlock& four)
{
    int source_1 = source;
    float atX_1 = atX;
    float atZ_1 = atZ;
    float placeX = fast::clamp(spvFSub(atX_1, fieldStepsPushConstants.originX) / fieldStepsPushConstants.spacing, -1000000000.0, 1000000000.0);
    float placeZ = fast::clamp(spvFSub(atZ_1, fieldStepsPushConstants.originZ) / fieldStepsPushConstants.spacing, -1000000000.0, 1000000000.0);
    int x = int(uint(int(floor(placeX))) - uint(fieldStepsPushConstants.gridX));
    int z = int(uint(int(floor(placeZ))) - uint(fieldStepsPushConstants.gridZ));
    float shareX = spvFSub(placeX, floor(placeX));
    float shareZ = spvFSub(placeZ, floor(placeZ));
    return Spline(Row(source_1, x, int(uint(z) - uint(1)), shareX, fieldStepsPushConstants, one, two, three, four), Row(source_1, x, z, shareX, fieldStepsPushConstants, one, two, three, four), Row(source_1, x, int(uint(z) + uint(1)), shareX, fieldStepsPushConstants, one, two, three, four), Row(source_1, x, int(uint(z) + uint(2)), shareX, fieldStepsPushConstants, one, two, three, four), shareZ);
}

static inline __attribute__((always_inline))
void Main(uint3 id, constant FieldStepsPushConstants& fieldStepsPushConstants, device wordsBlock& words, device oneBlock& one, device twoBlock& two, device threeBlock& three, device fourBlock& four, device targetBlock& target)
{
    uint3 id_1 = id;
    if ((int(id_1.x) >= fieldStepsPushConstants.columns) || (int(id_1.y) >= fieldStepsPushConstants.rows))
    {
        return;
    }
    int x = int(uint(fieldStepsPushConstants.firstX) + uint(int(id_1.x)));
    int z = int(uint(fieldStepsPushConstants.firstZ) + uint(int(id_1.y)));
    float atX = spvFAdd(fieldStepsPushConstants.originX, spvFMul(float(int(uint(fieldStepsPushConstants.gridX) + uint(x))), fieldStepsPushConstants.spacing));
    float atZ = spvFAdd(fieldStepsPushConstants.originZ, spvFMul(float(int(uint(fieldStepsPushConstants.gridZ) + uint(z))), fieldStepsPushConstants.spacing));
    spvUnsafeArray<float, 12> _2510 = spvUnsafeArray<float, 12>({ 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0 });
    spvUnsafeArray<float, 12> values = _2510;
    int _step = 0;
    while (_step < fieldStepsPushConstants.count)
    {
        int at = int(uint(_step) * uint(8));
        int a = int(words.words[int(uint(at) + uint(2))]);
        int b = int(words.words[int(uint(at) + uint(3))]);
        int c = int(words.words[int(uint(at) + uint(4))]);
        float p = Number(int(uint(at) + uint(5)), words);
        float q = Number(int(uint(at) + uint(6)), words);
        int more = int(words.words[int(uint(at) + uint(7))]);
        float made = 0.0;
        switch (int(words.words[at]))
        {
            case 0:
            {
                made = Tap(a, x, z, fieldStepsPushConstants, one, two, three, four);
                break;
            }
            case 1:
            {
                made = p;
                break;
            }
            case 2:
            {
                made = Noise(more, atX, atZ, words);
                break;
            }
            case 3:
            {
                made = spvFMul(spvFAdd(values[a], q), p);
                break;
            }
            case 4:
            {
                made = Curve(values[a], more, b, c != 0, words);
                break;
            }
            case 5:
            {
                if (p == q)
                {
                    if (values[a] >= q)
                    {
                        made = 1.0;
                    }
                }
                else
                {
                    made = fast::clamp(spvFSub(values[a], p) / spvFSub(q, p), 0.0, 1.0);
                }
                made = spvFMul(spvFMul(made, made), spvFSub(3.0, spvFMul(2.0, made)));
                break;
            }
            case 6:
            {
                made = fast::min(values[a], values[b]);
                break;
            }
            case 7:
            {
                made = fast::max(values[a], values[b]);
                break;
            }
            case 8:
            {
                made = spvFMul(values[a], values[b]);
                break;
            }
            case 9:
            {
                made = spvFAdd(values[a], values[b]);
                break;
            }
            case 10:
            {
                float near = 0.0;
                if (p > 0.0)
                {
                    near = fast::max(spvFSub(1.0, abs(spvFSub(values[a], values[b])) / p), 0.0);
                }
                float fillet = spvFMul(spvFMul(spvFMul(near, near), fast::max(p, 0.0)), 0.25);
                made = spvFSub(fast::min(values[a], values[b]), fillet);
                if (c != 0)
                {
                    made = spvFAdd(fast::max(values[a], values[b]), fillet);
                }
                break;
            }
            case 11:
            {
                float share = fast::clamp(values[c], 0.0, 1.0);
                made = values[a];
                if (share == 1.0)
                {
                    made = values[b];
                }
                else
                {
                    if (share > 0.0)
                    {
                        made = spvFAdd(values[a], spvFMul(spvFSub(values[b], values[a]), share));
                    }
                }
                break;
            }
            case 12:
            {
                float2 slope = Gradient(a, x, z, fieldStepsPushConstants, one, two, three, four);
                made = sqrt(spvFAdd(spvFMul(slope.x, slope.x), spvFMul(slope.y, slope.y)));
                break;
            }
            case 13:
            {
                float2 rise = Gradient(a, x, z, fieldStepsPushConstants, one, two, three, four);
                float steep = sqrt(spvFAdd(spvFMul(rise.x, rise.x), spvFMul(rise.y, rise.y)));
                if (steep > 0.0)
                {
                    made = (-spvFAdd(spvFMul(rise.x, p), spvFMul(rise.y, q))) / steep;
                }
                break;
            }
            case 14:
            {
                made = Bend(a, x, z, b != 0, fieldStepsPushConstants, one, two, three, four);
                break;
            }
            case 15:
            {
                made = Sky(a, x, z, more, b, c != 0, fieldStepsPushConstants, words, one, two, three, four);
                break;
            }
            case 16:
            {
                made = Smooth(a, spvFAdd(atX, spvFMul(values[b], p)), spvFAdd(atZ, spvFMul(values[c], p)), fieldStepsPushConstants, one, two, three, four);
                break;
            }
            default:
            {
                break;
            }
        }
        values[int(words.words[int(uint(at) + uint(1))])] = made;
        _step = int(uint(_step) + uint(1));
    }
    target.target[int(uint(int(uint(z) * uint(fieldStepsPushConstants.width))) + uint(x))] = values[fieldStepsPushConstants.result];
}

kernel void main0(device spvDescriptorSetBuffer0& spvDescriptorSet0 [[buffer(0)]], constant FieldStepsPushConstants& fieldStepsPushConstants [[buffer(8)]], uint3 gl_GlobalInvocationID [[thread_position_in_grid]], uint3 spvDispatchBase [[grid_origin]])
{
    spvDispatchBase /= uint3(8, 8, 1);
    gl_GlobalInvocationID += spvDispatchBase * uint3(8, 8, 1);
    Main(gl_GlobalInvocationID, fieldStepsPushConstants, (*spvDescriptorSet0.words), (*spvDescriptorSet0.one), (*spvDescriptorSet0.two), (*spvDescriptorSet0.three), (*spvDescriptorSet0.four), (*spvDescriptorSet0.target));
}

