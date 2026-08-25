# Native C API

Engine-agnostic analog + BEMT plant. Body axes: `+X` right, `+Y` up, `+Z` forward. Moments in N·m.

```
cmake -S native -B native/build
cmake --build native/build
./native/build/ialas_smoke
```

Header: `include/ialas/ialas.h`.
