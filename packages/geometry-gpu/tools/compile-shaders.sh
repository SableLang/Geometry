#!/bin/sh
# Compiles every kernel of shaders/ into shaders/compiled, for Vulkan and for Metal.
# Metal's needs SPIRV-Cross's C library (libspirv-cross-c-shared); with --spirv, only
# Vulkan's are made, which is what CI compares. RAVEN names another compiler than the
# one package.sb pins.
set -eu
cd "$(dirname "$0")/.."
raven=${RAVEN:-sable raven}
for kernel in shaders/*.rvn; do
    $raven compile --deny-warnings --target spirv "$kernel" shaders/compiled
    if [ "${1:-}" != "--spirv" ]; then
        $raven compile --deny-warnings --target metal "$kernel" shaders/compiled
    fi
done
